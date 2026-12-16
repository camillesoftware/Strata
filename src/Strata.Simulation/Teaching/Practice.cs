using System.Collections.Immutable;
using Strata.Core;

namespace Strata.Simulation;

public enum StudyRoute { Workshop, Instruction, VerifiedExperiment, Certificate, Idle }
public enum Achievement { None, Original, Teaching }

public sealed record SkillMonth(StudyRoute Route, decimal Aptitude = 1, decimal Quality = 1,
    bool Feedback = false, bool Harder = false, bool Success = true, decimal Decay = 0,
    Achievement Achievement = Achievement.None, string Evidence = "", bool Demonstrated = false);

public sealed record SkillBook(string Person, string Home, string Specialty = "Glaze", decimal Score = 0,
    int Months = 0, int Lessons = 0, int Experiments = 0, bool Result = false, int HardMonths = 0,
    decimal Credit = 0)
{
    public ImmutableArray<string> Evidence { get; init; } = [];
    public bool Master => Score >= 90 && Months >= 120 && (Lessons >= 36 || Experiments >= 36) && Result;
    public string Standing => Master ? "Master" :
        $"Needs{(Score < 90 ? " skill 90" : "")}{(Months < 120 ? " ten years" : "")}" +
        $"{(Lessons < 36 && Experiments < 36 ? " 36 lessons or verified trials" : "")}{(!Result ? " demonstration" : "")}";
}

public sealed record StudyEntry(SkillBook Book, decimal Change, int Cost, string Reason);

public static partial class Teaching
{
    public static StudyEntry Practice(SkillBook book, SkillMonth task)
    {
        if (task.Aptitude is < 0.75m or > 1.25m || task.Quality is < 0 or > 2 || task.Decay is < 0 or > 100 ||
            !Enum.IsDefined(task.Route) || !Enum.IsDefined(task.Achievement))
            throw new ArgumentOutOfRangeException(nameof(task));
        StudyEntry Finish(SkillBook next, decimal gain, int cost, string reason)
        {
            var score = Math.Clamp(next.Score + gain, 0, 100);
            return new(next with { Score = score }, score - book.Score, cost, reason);
        }
        if (task.Route == StudyRoute.Certificate) return Finish(book, 0, 0, "Copied credential");
        if (task.Route == StudyRoute.Idle) return Finish(book, -task.Decay, 0, "Idle decay");
        bool experiment = task.Route == StudyRoute.VerifiedExperiment;
        bool lesson = task.Route == StudyRoute.Instruction;
        int cost = experiment ? 3 : lesson ? 2 : 1;
        if (!task.Success) return Finish(book, 0, cost, "Failed work");
        var next = book with {
            Months = book.Months + 1, Lessons = book.Lessons + (lesson ? 1 : 0),
            Experiments = book.Experiments + (experiment ? 1 : 0), Result = book.Result || task.Demonstrated
        };
        decimal scale = task.Aptitude * task.Quality;
        if (book.Score < 40) return Finish(next, scale, cost, "Relevant work");
        if (book.Score < 70)
            return lesson || task.Feedback ? Finish(next, scale / 2, cost, "Feedback")
                : Finish(next, 0, cost, "Needs feedback");
        if (book.Score < 90)
        {
            if (!task.Harder) return Finish(next, 0, cost, "Needs harder work");
            next = next with { HardMonths = book.HardMonths + 1, Credit = book.Credit + scale / 4 };
            if (next.HardMonths < 4) return Finish(next, 0, cost, $"Hard project {next.HardMonths}/4");
            return Finish(next with { HardMonths = 0, Credit = 0 }, Math.Min(90 - book.Score, next.Credit), cost, "Hard project complete");
        }
        if (task.Achievement == Achievement.None || string.IsNullOrWhiteSpace(task.Evidence) ||
            book.Evidence.Contains(task.Evidence))
            return Finish(next, 0, cost, "Needs new original work or teaching evidence");
        return Finish(next with { Evidence = book.Evidence.Add(task.Evidence) }, Math.Min(1m, scale), cost, $"{task.Achievement} · {task.Evidence}");
    }

    public sealed record Count(int Seed, int Ore, int Agriculture, int Year, int Residents, int Masters,
        int Places, int Surplus, int StudentMonths, bool Method)
    {
        public int ProjectMonths { get; init; }
        public int Admissions { get; init; }
        public int PortionsUsed => StudentMonths * 2 - ProjectMonths;
    }
    public enum Band { Village, Intermediate, City }
    public enum Intake { SingleCohort, Annual }

    public static string Report(IEnumerable<Count> observations, Band band)
    {
        var counts = observations.Where(c => band == (c.Residents < 300 ? Band.Village :
            c.Residents < 2000 ? Band.Intermediate : Band.City)).ToArray();
        long people = counts.Sum(c => (long)c.Residents);
        if (people == 0) return $"{band} · insufficient evidence";
        long masters = counts.Sum(c => (long)c.Masters);
        decimal share = 100m * masters / people;
        string target = band switch {
            Band.Village => masters * 300 < people ? "below 1/300" : "outside target",
            Band.City => share is >= 0.8m and <= 1.2m ? "within 0.8–1.2%" : "outside target",
            _ => "no target"
        };
        return FormattableString.Invariant($"{band} · {masters}/{people} ({share:F3}%) · {target}");
    }

    private sealed record Student(int Id, decimal Aptitude, SkillBook Book, bool Independent = false);

    private static bool LostStudent(int seed, int year, int id)
    {
        // Keep the first 4096 identities on their original draws. Further
        // intakes get their own block of 30 years instead of reusing those draws.
        int draw = id % 4096 + (year + id / 4096 * 30) * 4096;
        return new WorldRandom(unchecked((uint)(seed * 131071 + draw))).Next() < .006;
    }

    // Keep the original trial available for paired comparison. This experiment
    // has no saved state. Its learner rules are the same as the workshop's.
    public static IEnumerable<Count> Census(int seed, int residents, int ore, int agriculture) =>
        Census(seed, residents, ore, agriculture, Intake.Annual);

    public static IEnumerable<Count> Census(int seed, int residents, int ore, int agriculture,
        Intake intake)
    {
        if (residents < 0 || residents > 100_000 || ore is < 0 or > 100 || agriculture is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(residents));
        if (!Enum.IsDefined(intake)) throw new ArgumentOutOfRangeException(nameof(intake));
        var weather = new WorldRandom((uint)seed);
        var founders = new WorldRandom((uint)seed ^ 0x2aa945f7);
        bool annual = intake == Intake.Annual;
        // Like the settlement school, reserve three specialist posts for ordinary
        // work before staffing formal lessons. A site has a tutor and a workbench.
        int specialists = residents / 50;
        int posts = Math.Max(0, specialists - (annual ? 3 : 0));
        var staffMortality = new WorldRandom((uint)seed ^ 0x74bb13f5);
        int instructors = posts;
        int sites = residents * ore / 3000;
        var roll = new List<Student>();
        int serial = 0;
        for (int year = 1; year <= 30; year++)
        {
            int food = residents * agriculture / 100 * (80 + (int)(weather.Next() * 41)) / 100;
            if (annual)
            {
                for (int i = instructors; i > 0; i--)
                    if (staffMortality.Next() < .006) instructors--;
                roll.RemoveAll(p => LostStudent(seed, year, p.Id));
            }
            // A surviving graduate can fill a vacant post and still appears
            // just once on the roll. Losing a place pauses the youngest pupil.
            int teachers = Math.Min(posts, instructors + roll.Count(p => p.Book.Master));
            int places = Math.Min(teachers, sites);
            // Successful harder projects can be practised independently. Move
            // senior pupils to free benches at the annual staffing review.
            int benches = sites - roll.Count(p => p.Independent && !p.Book.Master);
            if (annual)
                for (int i = 0; i < roll.Count && benches > 0; i++)
                {
                    var p = roll[i];
                    if (!p.Independent && p.Book is { Master: false, Score: >= 70, Lessons: >= 36 })
                    {
                        roll[i] = p with { Independent = true };
                        benches--;
                    }
                }
            int supervised = roll.Count(p => !p.Book.Master && !p.Independent);
            int admissions = annual || year == 1
                ? Math.Max(0, Math.Min(places - supervised, residents - roll.Count - specialists)) : 0;
            for (int i = 0; i < admissions; i++)
            {
                decimal aptitude = (75 + (int)(founders.Next() * 51)) / 100m;
                roll.Add(new(serial, aptitude, new SkillBook($"pupil-{serial}", "home")));
                serial++;
            }

            if (!annual) roll.RemoveAll(p => LostStudent(seed, year, p.Id));
            int remaining = food, months = 0, projects = 0, free = places;
            // The original fixed intake gave priority to the last pupil on
            // the list. Under annual intake, finish existing commitments first.
            for (int n = 0; n < roll.Count; n++)
            {
                int i = annual ? n : roll.Count - 1 - n;
                var student = roll[i];
                if (student.Book.Master) continue;
                bool project = student.Independent;
                if (!project && free == 0) continue;
                if (!project) free--;
                int portions = project ? 1 : 2;
                var book = student.Book;
                for (int m = 0; m < 12 && remaining >= portions && !book.Master; m++)
                {
                    book = Practice(book, new(project ? StudyRoute.Workshop : StudyRoute.Instruction,
                        student.Aptitude, Harder: true, Demonstrated: book.Months >= 119)).Book;
                    remaining -= portions;
                    months++;
                    if (project) projects++;
                }
                roll[i] = student with { Book = book };
            }
            yield return new(seed, ore, agriculture, year, residents, roll.Count(p => p.Book.Master),
                places, food, months, instructors > 0 || roll.Any(p => p.Book.Result))
                { ProjectMonths = projects, Admissions = admissions };
        }
    }
}
