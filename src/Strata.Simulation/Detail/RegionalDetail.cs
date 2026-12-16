using System.Collections.Immutable;
using System.Text.Json;
using Strata.Contracts;

namespace Strata.Simulation;

public enum Fidelity { Maximum, Balanced, Lightweight, Custom }
public enum RegionalLayer { People, Animals, Vegetation, Markets, Water, History }
public sealed record ReviewInterval(RegionalLayer Layer, int Days, int MemoryDays, int PlanDays,
    string Reconsider, int EvaluationsPerMonth);
public sealed record RegionProfile(Fidelity Mode, ImmutableArray<ReviewInterval> Rules)
{
    public static RegionProfile Preview(Fidelity mode, params int[] custom)
    {
        int[] intervals = mode switch {
            Fidelity.Maximum => [1, 1, 1, 1, 1, 1],
            Fidelity.Balanced => [1, 3, 7, 2, 1, 7],
            Fidelity.Lightweight => [7, 14, 30, 7, 7, 30],
            Fidelity.Custom => custom,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        if (intervals is not { Length: 6 } || intervals.Any(i => i is < 1 or > 30))
            throw new ArgumentException("Enter six review intervals from 1 to 30 days.");
        string[] triggers = ["arrival", "forage depleted", "dry ground", "delivery or debt", "flow change", "delivery"];
        return new(mode, [.. intervals.Select((days, i) => new ReviewInterval((RegionalLayer)i, days,
            Math.Max(2, 30 / days), days * 2, triggers[i], (30 + days - 1) / days))]);
    }
}

public sealed record CarrierView(string Carrier, int Day, int Elapsed, string Custody, string Owner,
    int Cargo, int Paid, int Debt, int Receipts, string District, string Detail);
public sealed record RegionReading(int Day, RegionalLayer Layer, int Value, int PlannedThrough, string Trigger);

// The grouped district references a live carrier. No projection owns a second
// inventory, clock, witness list or transaction stream.
public sealed class RegionalDetail
{
    private readonly Shipment lot;
    private readonly int residents;
    private readonly List<RegionReading> memory = [];
    private int animals, vegetation, water;
    private int grazing, regrowth;
    public RegionProfile Profile { get; private set; } = RegionProfile.Preview(Fidelity.Maximum);
    public string Variant { get; private set; } = "Maximum fidelity";
    public int? FirstEffect { get; private set; }
    public IReadOnlyList<RegionReading> Memory => memory.AsReadOnly();
    public string ShipmentSave => lot.Save();
    public int Day => lot.Day;
    public int Evaluations { get; private set; }

    public RegionalDetail(PresentInput present, Shipment fresh)
    {
        if (Settlements.Open(present.MarketSave).Freight.Save() != fresh.Save())
            throw new ArgumentException("Use the matching shipment.");
        lot = Shipment.Open(fresh.Save());
        residents = present.Residents;
        var natural = present.NaturalSave == "" ? null : JsonSerializer.Deserialize<NaturalCheckpoint>(present.NaturalSave);
        animals = natural?.State.Prey ?? 0;
        vegetation = natural?.State.Forest ?? 0;
        water = present.Water;
        Review(true, false);
    }

    public CarrierView Inspect(bool detailed, bool lowGraphics = false)
    {
        string district = lot.InTransit ? "Passage" : lot.Custodian;
        string detail = !detailed ? "Grouped market · one tracked lot" :
            lowGraphics ? $"Cargo {lot.Cargo} · due to {lot.Destination}" : lot.Report;
        int? departure = lot.Journal.FirstOrDefault(e => e.Reason == "external dispatch")?.Day;
        int end = lot.Journal.FirstOrDefault(e => e.Reason is "delivery" or "failed delivery")?.Day ?? lot.Day;
        return new(lot.Carrier, lot.Day, end - (departure ?? end), lot.Custodian, lot.Title, lot.Cargo,
            lot.PaidCosts, lot.Debt, lot.Receipts, district, detail);
    }

    public RegionalDetail Fork(RegionProfile choice, string label)
    {
        if (string.IsNullOrWhiteSpace(label) || label == Variant) throw new ArgumentException("Choose a new variant name.");
        var checkedProfile = RegionProfile.Preview(choice.Mode, choice.Rules.Select(r => r.Days).ToArray());
        return new(this, checkedProfile, label);
    }

    private RegionalDetail(RegionalDetail parent, RegionProfile choice, string label)
    {
        lot = Shipment.Open(parent.ShipmentSave);
        residents = parent.residents;
        animals = parent.animals;
        vegetation = parent.vegetation;
        water = parent.water;
        grazing = parent.grazing;
        regrowth = parent.regrowth;
        Evaluations = parent.Evaluations;
        memory.AddRange(parent.memory);
        Profile = choice;
        Variant = label;
        if (!parent.Profile.Rules.SequenceEqual(choice.Rules)) FirstEffect = lot.Day + 1;
    }

    public void Advance(int days, int batch = 1)
    {
        if (days < 1 || days > 360 - lot.Day || batch is not (1 or 4 or 16))
            throw new ArgumentException("Choose a valid speed and stop by market day 360.");
        int target = lot.Day + days;
        while (lot.Day < target)
        {
            int boundary = Math.Min(target, lot.Day + batch);
            while (lot.Day < boundary)
            {
                int receipts = lot.Receipts;
                if (!lot.Advance(1)) throw new InvalidOperationException(lot.Error);
                vegetation = Math.Clamp(vegetation + regrowth - grazing, 0, 1000);
                if (vegetation == 0 && animals > 0) animals--;
                Review(false, receipts != lot.Receipts);
                if (lot.Pending?.Held == true) return;
            }
        }
    }

    private void Review(bool initial, bool delivered)
    {
        foreach (var rule in Profile.Rules)
        {
            bool urgent = rule.Layer switch {
                RegionalLayer.People or RegionalLayer.History => delivered,
                RegionalLayer.Markets => delivered || lot.Pending != null,
                RegionalLayer.Animals => vegetation == 0,
                RegionalLayer.Vegetation => water == 0,
                RegionalLayer.Water => water != lot.DownstreamWater,
                _ => false
            };
            var previous = memory.LastOrDefault(m => m.Layer == rule.Layer);
            if (!initial && !urgent && previous != null && lot.Day - previous.Day < rule.Days) continue;
            if (rule.Layer == RegionalLayer.Water) water = lot.DownstreamWater;
            if (rule.Layer == RegionalLayer.Animals) grazing = Math.Min(vegetation, animals / 20);
            if (rule.Layer == RegionalLayer.Vegetation) regrowth = water > 0 && vegetation < 990 ? 2 : 0;
            int value = rule.Layer switch {
                RegionalLayer.People => residents, RegionalLayer.Animals => animals,
                RegionalLayer.Vegetation => vegetation, RegionalLayer.Markets => lot.Cargo,
                RegionalLayer.Water => water, _ => lot.Receipts
            };
            memory.RemoveAll(m => m.Layer == rule.Layer && lot.Day - m.Day >= rule.MemoryDays);
            memory.Add(new(lot.Day, rule.Layer, value, lot.Day + rule.PlanDays,
                initial ? "opening" : urgent ? rule.Reconsider : "scheduled"));
            Evaluations++;
        }
    }
}
