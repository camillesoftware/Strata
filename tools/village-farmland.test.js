'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const {farmland, householdDemand} = require('./village-farmland');
const G = require('../generations');
const country = require('../country').forGenerations(require('../edrin-rift.json'));
const hamlets = require('../edrin-hamlets-185.json');
const farms = require('../edrin-farms-185.json');
const first = G.start(country);
G.enable(first);
G.year(country, first);

test('all three examples reconcile annual household demand, farm labour, land and food', () => {
  const crops = new Set();
  for (const s of [first, hamlets, farms]) {
    const before = JSON.stringify(s);
    for (const id of Object.keys(s.villages)) {
      const f = farmland(country, s, id);
      const residents = s.people.filter(p => p.site === id);
      const houses = new Set(residents.map(p => p.house));
      const portions = [...houses].map(h => householdDemand(s, residents.filter(p => p.house === h)));
      assert.equal(portions.reduce((a, b) => a + b, 0), f.Demand);
      const m = s.markets.find(m => m.id === id);
      if (!m) {
        assert.equal(f.Source, 'None');
        assert.deepEqual(f.Plots, []);
        continue;
      }
      assert.equal(f.Demand, 12 * m.rations);
      assert.equal(f.Food, m.year.food);
      assert.equal(f.Harvest, f.Food - (m.farm?.made.Fish || 0) - (m.farm?.made.Forage || 0));
      assert.equal(f.Plots.reduce((n, p) => n + p.Harvest, 0), f.Harvest);
      assert.equal(f.Plots.reduce((n, p) => n + p.Area, 0), f.Worked + f.Resting);
      for (const p of f.Plots) {
        crops.add(p.Crop);
        assert(Number.isSafeInteger(p.Area) && p.Area > 0 && p.Area <= 1000000);
        if (m.farm) {
          const h = m.farm.fields[p.Cell];
          assert.equal(p.Harvest, h.yield);
          assert.equal(p.Workers, h.workers.length);
          assert.equal(p.House, h.house);
        }
      }
    }
    assert.equal(JSON.stringify(s), before);
  }
  for (const crop of ['Wheat', 'Oats', 'Millet', 'Beans', 'Dairy', 'Fruit', 'Fallow', 'Untended'])
    assert(crops.has(crop));
});

test('Heatherwood uses its own ledger in each independent example', () => {
  const id = first.markets.find(m => m.name === 'Heatherwood').id;
  const young = farmland(country, first, id);
  const legacy = farmland(country, hamlets, id);
  const later = farmland(country, farms, id);
  assert.equal(young.Source, 'Holdings');
  assert.equal(young.Harvest, 1177);
  assert.equal(young.Worked, 450000);
  assert.equal(young.Needed, 224809);
  assert.equal(young.Demand, 588);
  assert.equal(legacy.Source, 'Estimate');
  assert.equal(legacy.Harvest, 2309);
  assert(legacy.Plots.length > 0 && legacy.Plots.every(p => p.Cell === -1 && !p.House && p.Crop === 'Mixed'));
  assert.equal(later.Source, 'Holdings');
  assert.equal(later.Harvest, 1353);
  assert.equal(later.Resting, 160524);
  assert.equal(later.Plots.length, 43);
});

test('Cedarfield drought changes yield and land needed without resizing the sown land', () => {
  const normal = structuredClone(first), dry = structuredClone(first);
  const id = normal.markets.find(m => m.name === 'Cedarfield').id;
  G.schedule(dry, {kind: 'drought', site: id, year: 27, strength: 90});
  for (const s of [normal, dry]) G.year(country, s);
  const a = farmland(country, normal, id), b = farmland(country, dry, id);
  assert.equal(a.Worked, b.Worked);
  assert.equal(a.Resting, b.Resting);
  assert.equal(a.Demand, b.Demand);
  assert.equal(a.Harvest, 1368);
  assert.equal(b.Harvest, 136);
  assert.equal(b.Imports, 412);
  assert(b.Needed > 10 * a.Needed);
  assert(b.Needed > b.Worked && a.Needed < a.Worked);
});

test('unproductive land, wild foods, idle ground and incomplete ledgers stay distinct', () => {
  const c = {region: {sites: [{id: 'a', catchment: {land: [0, 1]}}]}, allowed: [1, 1]};
  const fields = [
    {cell: 0, crop: 'Wheat', house: 'H', workers: [1, 2, 3], yield: 0},
    {cell: 1, crop: 'Fallow', house: 'H', workers: [], yield: 0}
  ];
  const m = {id: 'a', rations: 4, fieldShare: 1, year: {food: 12, imports: 36},
    farm: {fields, made: {Fish: 8, Forage: 4}}};
  const s = {people: [], markets: [m]};
  let f = farmland(c, s, 'a');
  assert.equal(f.Worked, 30000);
  assert.equal(f.Resting, 30000);
  assert.equal(f.Harvest, 0);
  assert.equal(f.Needed, -1);
  fields[0].yield = 24;
  m.year.food += 24;
  f = farmland(c, s, 'a');
  assert.equal(f.Needed, 45000);
  m.year.food++;
  assert.throws(() => farmland(c, s, 'a'), /Unbalanced/);
  delete m.farm;
  s.people = [{site: 'a', job: 'Farmer'}, {site: 'a', job: 'Fisher'}];
  assert.equal(farmland(c, s, 'a').Source, 'None');
  assert.equal(farmland(c, s, 'missing').Worked, 0);
  assert.equal(householdDemand(s, []), 0);
});
