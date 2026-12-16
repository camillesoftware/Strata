using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Strata.Simulation;

public static partial class Founders
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };
    public static string Describe(FounderScenario plan) => JsonSerializer.Serialize(plan, Json);
    public static FounderScenario Parse(string text) => JsonSerializer.Deserialize<FounderScenario>(text, Json)
        ?? throw new InvalidDataException("Enter a scenario.");

    private static void Need([DoesNotReturnIf(false)] bool valid, string message)
    {
        if (!valid) throw new InvalidDataException(message);
    }

    private static bool Label(string? s) => !string.IsNullOrWhiteSpace(s) && s.Length <= 80 && !s.Any(char.IsControl);

    // Stable per-slot noise. Adding an override never shifts later people's draws.
    private static uint Draw(uint seed, int trial, int group, int home, int member, int field)
    {
        uint n = seed;
        foreach (int k in new[] { trial, group, home, member, field })
        {
            n = unchecked((n ^ (uint)k) * 0x9e3779b1u);
            n ^= n >> 16;
        }
        return n;
    }

    private static FounderHome[] Roster(Wave w, int group, uint seed, int trial, HashSet<string> ids)
    {
        Need(Label(w.Name) && Label(w.From) && Label(w.Language) && Label(w.Claim) &&
            Label(w.Institution) && Label(w.Belief), "Supply a group name, source, language, claim, institution and belief.");
        Need(w.Homes is >= 0 and <= 100 && w.Size is >= 1 and <= 12, "Choose 0–100 households of 1–12 people.");
        Need(w.SeedLots is >= 0 and <= 10000 && w.Animals is >= 0 and <= 10000 &&
            w.Tools is >= 0 and <= 10000 && w.Capacity is >= 0 and <= 10000000 &&
            w.SourceReserve is >= 0 and <= 10000000, "Check cargo, route capacity and reserve bounds.");
        Need(w.Homes > 0 || (w.SeedLots + w.Animals + w.Tools == 0), "Unaccompanied cargo needs a carrier.");
        Need(w.Source == ArrivalSource.Neighbour || w.SourceReserve == 0, "Only a named neighbour retains a source reserve.");
        Need(Enum.IsDefined(w.Skill) && Enum.IsDefined(w.OnClosure), "Unknown skill or crossing rule.");
        CheckStores(w.FoodDays, w.DutyHours, w.Debt);
        HomePin[] pins = w.Pins ?? [];
        Need(pins.All(p => p != null && p.Slot >= 1 && p.Slot <= w.Homes) &&
            pins.DistinctBy(p => p.Slot).Count() == pins.Length, "Duplicate or missing household slot.");
        var result = new FounderHome[w.Homes];
        for (int i = 1; i <= w.Homes; i++)
        {
            var h = w.Home(i);
            PersonPin[] pinsHere = h.People ?? [];
            int count = w.Authored ? pinsHere.Length : w.Size;
            Need(count is >= 1 and <= 12 && pinsHere.All(p => p != null && p.Slot >= 1 && p.Slot <= count) &&
                pinsHere.DistinctBy(p => p.Slot).Count() == pinsHere.Length, "Give each household member a unique consecutive slot starting at 1.");
            int days = h.FoodDays ?? w.FoodDays, duty = h.DutyHours ?? w.DutyHours, debt = h.Debt ?? w.Debt;
            CheckStores(days, duty, debt);
            Need(Label(h.Language ?? w.Language) && Label(h.Claim ?? w.Claim) && Label(h.Institution ?? w.Institution),
                "Supply a household language, claim and institution.");
            string home = $"{w.Name}/{i}";
            var people = new FounderPerson[count];
            for (int j = 1; j <= count; j++)
            {
                var p = pinsHere.FirstOrDefault(pin => pin.Slot == j) ?? new(j);
                if (w.Authored)
                    Need(p is { Id: not null, Age: not null, Sex: not null, Health: not null, Parent: not null,
                        Aptitude: not null, Skill: not null }, $"Complete the exact roster for {home}. Use an empty parent for unknown.");
                int Roll(int field, int max) => (int)(Draw(seed, trial, group, i, j, field) % max);
                string id = p.Id ?? $"{home}/{j}";
                Need(Label(id) && ids.Add(id), $"Duplicate residence or invalid person ID {id}.");
                int age = p.Age ?? (j > 2 ? Roll(0, 11) : 26 + Roll(0, 22));
                string parent = p.Parent ?? (j > 2 ? people[0].Id : "");
                int health = p.Health ?? 65 + Roll(1, 36), aptitude = p.Aptitude ?? 20 + Roll(2, 81);
                string sex = p.Sex ?? (Roll(3, 2) == 0 ? "F" : "M");
                Need(age is >= 0 and <= 110 && health is >= 1 and <= 100 && aptitude is >= 0 and <= 100 &&
                    Label(sex) && Label(p.Language ?? w.Language) && Label(p.Belief ?? w.Belief) &&
                    Enum.IsDefined(p.Skill ?? w.Skill), $"Check age, health, aptitude, sex, skill, language and belief for {id}.");
                people[j - 1] = new(id, age, sex, health, parent, aptitude, p.Language ?? h.Language ?? w.Language,
                    p.Skill ?? (age < 15 ? Calling.Care : w.Skill), p.Belief ?? w.Belief,
                    w.Authored ? "authored" : pinsHere.Contains(p) ? "pinned over sample" : "sampled");
            }
            int Share(int total) => total / w.Homes + (i <= total % w.Homes ? 1 : 0);
            result[i - 1] = new(home, people, days * count, Share(w.SeedLots), Share(w.Animals), Share(w.Tools),
                duty, debt, h.Claim ?? w.Claim, h.Institution ?? w.Institution, pins.Contains(h) ? "household overrides" : "group");
        }
        var byId = result.SelectMany(h => h.People).ToDictionary(p => p.Id);
        foreach (var p in byId.Values)
            Need(p.Parent == "" || byId.TryGetValue(p.Parent, out var kin) && kin.Age - p.Age >= 16,
                $"Impossible or missing parent for {p.Id}. Allow 15 years at conception or leave parent empty.");
        return result;
    }

    private static void CheckStores(int days, int hours, int debt) =>
        Need(days is >= 0 and <= 3650 && hours is >= 0 and <= 8 && debt is >= 0 and <= 1000000,
            "Set 0–3650 food days, 0–8 duty hours and 0–1000000 debt units.");
}
