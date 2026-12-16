'use strict';

// Read-only scale model for the village viewer. One survey cell identifies
// the location of a holding. Only the workers' share of it is cultivated.
const assert = require('node:assert/strict');
const {rations} = require('../livelihood');
const areaPerShare = crop => crop === 'Dairy' ? 30000 :
  crop === 'Fruit' || crop === 'Untended' ? 7500 : 15000;
const area = (crop, share, workers) =>
  Math.round(areaPerShare(crop) * Math.min(2, workers * share));
const annual = (s, market, people) => 12 * (market.rations ?? rations(s, people));
const sum = (items, key) => items.reduce((n, item) => n + item[key], 0);

// Livelihood rounds monthly consumption once per town. Allocate the annual
// total in proportion to age weights, breaking equal remainders by house id.
function householdDemand(s, residents) {
  if (!residents.length) return 0;
  const {site, house} = residents[0];
  assert(residents.every(p => p.site === site && p.house === house), 'Expected one household');
  const people = s.people.filter(p => p.site === site);
  const market = s.markets.find(m => m.id === site);
  const demand = annual(s, market, people);
  const houses = new Map();
  for (const p of people) {
    const age = s.year - p.born;
    const weight = age < 6 ? 45 : age < 13 ? 70 : 100;
    houses.set(p.house, (houses.get(p.house) || 0) + weight);
  }
  const total = [...houses.values()].reduce((a, b) => a + b, 0);
  const allocations = [...houses].map(([id, weight]) => ({
    id, qty: Math.floor(demand * weight / total), remainder: demand * weight % total
  })).sort((a, b) => b.remainder - a.remainder || (a.id < b.id ? -1 : a.id > b.id ? 1 : 0));
  const extra = demand - sum(allocations, 'qty');
  const rank = allocations.findIndex(a => a.id === house);
  assert(rank >= 0, 'Unknown household');
  return allocations[rank].qty + Number(rank < extra);
}

function holding(h, share) {
  const Workers = h.workers.length;
  // Idle plots retain no previous staffing in the save. Show the estimated
  // two-person strip with no current workers, using the town's land limit.
  const resting = h.crop === 'Fallow' || h.crop === 'Untended';
  assert(resting ? !Workers && !h.yield : Workers > 0, 'Invalid holding labour or harvest');
  return {Cell: h.cell, Crop: h.crop, House: h.house, Workers,
    Area: area(h.crop, share, resting ? 2 : Workers), Harvest: h.yield};
}

// Earlier markets recorded the food total and the staff but no crop or
// tenancy. Split a farmer-only total into two-worker strips proportionally.
function inferredPlots(workers, share, food) {
  const plots = [];
  let assigned = 0;
  for (let i = 0; i < workers; i += 2) {
    const Workers = Math.min(2, workers - i);
    const cumulative = Math.round(food * (i + Workers) / workers);
    plots.push({Cell: -1, Crop: 'Mixed', House: '', Workers,
      Area: area('Mixed', share, Workers), Harvest: cumulative - assigned});
    assigned = cumulative;
  }
  return plots;
}

function farmland(country, s, id) {
  const m = s.markets.find(m => m.id === id);
  const people = s.people.filter(p => p.site === id);
  const Demand = m ? annual(s, m, people) : 0;
  const {food: Food = 0, imports: Imports = 0, exports: Exports = 0} = m?.year || {};
  const empty = {Source: 'None', Demand, Food, Imports, Exports, Harvest: 0,
    Worked: 0, Resting: 0, Needed: Demand ? -1 : 0, Plots: []};
  if (!m?.year || !Number.isFinite(m.fieldShare)) return empty;
  assert(m.fieldShare >= 0 && m.fieldShare <= 1, 'Invalid market land share');
  let Plots, Source;
  if (m.farm?.fields) {
    const land = country.region.sites.find(site => site.id === id).catchment.land;
    Source = 'Holdings';
    Plots = Object.values(m.farm.fields).map(h => {
      assert(country.allowed[h.cell] && land.includes(h.cell), 'Holding outside catchment');
      return holding(h, m.fieldShare);
    });
    const {Fish = 0, Forage = 0} = m.farm.made;
    assert.equal(sum(Plots, 'Harvest') + Fish + Forage, Food, 'Unbalanced market food');
  } else {
    const workers = people.filter(p => p.job === 'Farmer').length;
    const wild = people.some(p => p.job === 'Fisher' || p.job === 'Forager');
    // No field-food breakdown survives in a mixed legacy account.
    if (!workers || wild) return empty;
    Source = 'Estimate';
    Plots = inferredPlots(workers, m.fieldShare, Food);
  }
  const Harvest = sum(Plots, 'Harvest');
  const Worked = sum(Plots.filter(p => p.Workers > 0), 'Area');
  const Resting = sum(Plots, 'Area') - Worked;
  const required = Math.max(0, Demand - (Food - Harvest));
  const Needed = !required ? 0 : Harvest && Worked ? Math.ceil(required * Worked / Harvest) : -1;
  return {Source, Demand, Food, Imports, Exports, Harvest, Worked, Resting, Needed, Plots};
}

module.exports = {farmland, householdDemand};
