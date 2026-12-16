using System.Diagnostics;

namespace Strata.Simulation;

[Flags]
public enum CountryStop { None = 0, Target = 1, Shortage = 2, SelectedEvent = 4, Integrity = 8, Manual = 16, Storage = 32 }
public enum CountryEvent { None, Departure, Death, Spoilage, MethodLost }
public sealed record CountryPlan(int Target, bool Shortage, CountryEvent Watch);
public sealed record CountryCopy(int Version, string Id, int Sequence, CountryPlan Plan,
    string History, HistoryReading? Last, CountryStop Reasons, string Trigger);

public sealed class CountryRunner
{
    public const string Kind = "country-checkpoint";
    private readonly Action<CountryCopy> publish;
    private readonly Func<TimeSpan> clock;
    private readonly Func<HistoryReading, bool> validate;
    private readonly LongHistory run;
    private string id;
    private TimeSpan savedAt;
    private CountryCopy? pending;
    private bool retried;
    public int Sequence { get; private set; }
    public int Year => run.State.Year;
    public int VerifiedYear { get; private set; }
    public string Snapshot => run.Save();
    public string Land => run.State.Land;
    public CountryPlan Plan { get; private set; }
    public HistoryReading? Last { get; private set; }
    public CountryStop Reasons { get; private set; }
    public string Notice { get; private set; } = "";
    public bool Inspecting { get; private set; }
    public bool Running => !Inspecting && Reasons == CountryStop.None;

    public CountryRunner(LongHistory history, CountryPlan plan, string identity, Action<CountryCopy> publish,
        Func<TimeSpan>? elapsed = null, Func<HistoryReading, bool>? validate = null)
    {
        if (!Guid.TryParseExact(identity, "N", out _) || !Enum.IsDefined(plan.Watch) ||
            plan.Target < history.State.Year || plan.Target > 400)
            throw new ArgumentException("Provide a run identifier and target through year 400.");
        run = LongHistory.Open(history.Save());
        Plan = plan;
        id = identity;
        this.publish = publish;
        var timer = Stopwatch.StartNew();
        clock = elapsed ?? (() => timer.Elapsed);
        this.validate = validate ?? (_ => true);
        savedAt = clock();
        VerifiedYear = Year;
        if (plan.Target == Year) Reasons = CountryStop.Target;
    }

    public static CountryRunner Recover(CountryCopy copy, Action<CountryCopy> publish, Func<TimeSpan>? elapsed = null,
        bool inspect = false)
    {
        if (copy is not { Version: 1, Sequence: > 0 and < int.MaxValue, Plan: not null, History: not null } ||
            (copy.Reasons & ~(CountryStop.Target | CountryStop.Shortage | CountryStop.SelectedEvent | CountryStop.Manual)) != 0 ||
            !(copy.Trigger switch
            {
                "stop" => copy.Reasons != CountryStop.None && !copy.Reasons.HasFlag(CountryStop.Manual),
                "manual pause" => copy.Reasons == CountryStop.Manual,
                "five years" or "15 minutes" => copy.Reasons == CountryStop.None,
                _ => false
            }))
            throw new InvalidDataException("Unverified checkpoint.");
        var history = LongHistory.Open(copy.History);
        if ((copy.Last?.Year ?? 0) != history.State.Year || (copy.Last == null) != (history.State.Year == 0) ||
            copy.Last != null && (copy.Last.Population != history.State.Districts.Sum(c => (long)c.People) ||
            copy.Last.Stock != history.State.Districts.Sum(c => c.Grain) ||
            copy.Last.Methods != history.State.Districts.Count(c => c.Specialists > 0)) ||
            // A newly resumed plan may be paused before its first step. Only a stop evaluated the new plan.
            copy.Trigger == "stop" && copy.Reasons.HasFlag(CountryStop.Shortage) != (copy.Plan.Shortage && copy.Last?.Hunger > 0) ||
            copy.Reasons.HasFlag(CountryStop.SelectedEvent) && copy.Plan.Watch == CountryEvent.None ||
            copy.Reasons.HasFlag(CountryStop.Target) != (history.State.Year == copy.Plan.Target))
            throw new InvalidDataException("Checkpoint position differs.");
        return new(history, copy.Plan, copy.Id, publish, elapsed) {
            Sequence = copy.Sequence, Last = copy.Last, Reasons = copy.Reasons, Inspecting = inspect,
            Notice = $"Verified {copy.Trigger} · #{copy.Sequence}"
        };
    }

    public void Resume(CountryPlan plan)
    {
        if (Running || (Reasons & (CountryStop.Integrity | CountryStop.Storage)) != 0 || plan.Target <= Year ||
            plan.Target > 400 || !Enum.IsDefined(plan.Watch)) throw new InvalidOperationException("Recover a verified copy or choose a later target.");
        // Never publish a newly inspected continuation over its source or a damaged later file.
        if (Inspecting)
        {
            id = Guid.NewGuid().ToString("N");
            Sequence = 0;
            Inspecting = false;
            Notice = $"New continuation from year {Year}";
        }
        Plan = plan;
        Reasons = CountryStop.None;
        savedAt = clock();
    }

    public void Pump(int years = 1)
    {
        if (years < 0) throw new ArgumentOutOfRangeException(nameof(years));
        if (!Running) return;
        if (clock() - savedAt >= TimeSpan.FromMinutes(15)) Save("15 minutes");
        for (int i = 0; i < years && Running; i++)
        {
            int methods = run.State.Districts.Count(d => d.Specialists > 0);
            try
            {
                var result = run.Step();
                Last = result;
                if (Year >= Plan.Target) Reasons |= CountryStop.Target;
                if (Plan.Shortage && result.Hunger > 0) Reasons |= CountryStop.Shortage;
                if (Plan.Watch switch {
                    CountryEvent.Departure => result.Departures > 0, CountryEvent.Death => result.Deaths > 0,
                    CountryEvent.Spoilage => result.Spoiled > 0, CountryEvent.MethodLost => result.Methods < methods, _ => false
                }) Reasons |= CountryStop.SelectedEvent;
                if (!validate(result) || result.Population != run.State.Districts.Sum(c => (long)c.People) ||
                    result.Stock != run.State.Districts.Sum(c => c.Grain))
                    throw new InvalidDataException("Country validation failed.");
            }
            catch (Exception ex) when (ex is InvalidDataException or OverflowException or ArgumentException)
            {
                Reasons |= CountryStop.Integrity;
                Notice = ex.Message;
                return;
            }
            if (!Running) Save("stop");
            else if (Year - VerifiedYear >= 5) Save("five years");
            else if (clock() - savedAt >= TimeSpan.FromMinutes(15)) Save("15 minutes");
        }
    }

    public void Pause()
    {
        if (!Running) return;
        Reasons = CountryStop.Manual;
        Save("manual pause");
    }

    private void Save(string trigger)
    {
        pending = new(1, id, Sequence + 1, Plan, run.Save(), Last, Reasons, trigger);
        retried = false;
        Publish();
    }

    public void Retry()
    {
        if (pending == null || retried || !Reasons.HasFlag(CountryStop.Storage))
            throw new InvalidOperationException("No retry remains. Recover the last verified copy.");
        retried = true;
        Publish();
    }

    private void Publish()
    {
        var copy = pending!;
        try
        {
            publish(copy);
            Sequence = copy.Sequence;
            VerifiedYear = Year;
            Reasons = copy.Reasons;
            savedAt = clock();
            Notice = $"Saved {copy.Trigger} · #{Sequence}";
            pending = null;
        }
        catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException or NotSupportedException)
        {
            Reasons |= CountryStop.Integrity;
            pending = null;
            Notice = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Reasons |= CountryStop.Storage;
            Notice = ex.Message;
        }
    }
}
