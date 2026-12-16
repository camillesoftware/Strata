'use strict';
// Regenerate independent examples with node tools/export-village-atlas.js.
// --verify compares bytes without writing. Neither input history is advanced in place.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const Generations = require('../generations');
const Country = require('../country');
const Village = require('../village');
const Archive = require('../archive');
const {farmland, householdDemand} = require('./village-farmland');
const land = require('../edrin-rift.json');
const foundations = require('../edrin-villages-25.json');
const output = path.join(__dirname, '../clients/godot/edrin_villages.json');

function label(value) {
  assert(typeof value === 'string' && value.trim().length > 0, 'Missing atlas label');
  return value;
}
function integer(n, low, high) {
  assert(Number.isInteger(n) && n >= low && n <= high, `Invalid integer ${n} for [${low},${high}]`);
  return n;
}
function unique(seen, id) {
  assert(!seen.has(id), `Duplicate ${id}`);
  seen.add(id);
}
const tile = n => integer(n, 0, 72 * 36 - 1);

function district(d, year, ids, households, records) {
  assert.deepEqual(d.grid, [72, 36]);
  assert.equal(d.metres, 2);
  const occupied = new Set(), edges = new Set();
  function rect(b) {
    integer(b.x, 0, 71); integer(b.y, 0, 35);
    integer(b.w, 1, 72 - b.x); integer(b.h, 1, 36 - b.y);
    for (const t of Village.footprint(b)) unique(occupied, tile(t));
    return [b.x, b.y, b.w, b.h];
  }
  const Buildings = d.blocks.map(b => {
    unique(ids, label(b.id));
    const [X, Y, W, H] = rect(b);
    const Door = b.door == null ? -1 : tile(b.door);
    if (Door !== -1) {
      const x = Door % 72, y = Math.floor(Door / 72);
      assert.equal(Math.max(0, X-x, x-X-W+1) + Math.max(0, Y-y, y-Y-H+1), 1, b.id);
    }
    assert.equal(typeof b.occupied, 'boolean');
    const family = b.kind === 'Home' && b.occupied ? households.get(b.house) : undefined;
    const Residents = family?.names || [];
    if (Residents.length) households.delete(b.house);
    const Records = records.get(b.id) || [];
    records.delete(b.id);
    return {Id:b.id, Name:label(b.house || b.name || b.kind), Kind:label(b.kind),
      Material:label(b.material), X, Y, W, H, Door, Built:integer(b.built, 0, year),
      Condition:integer(b.condition, 0, 100), Occupied:b.occupied, Residents, Records, Demand:family?.demand || 0};
  });
  const Gardens = d.gardens.map(rect);
  const Paths = Object.values(d.ways).map(({a, b}) => {
    tile(a); tile(b);
    assert.equal(Math.max(Math.abs(a%72-b%72), Math.abs(Math.floor(a/72)-Math.floor(b/72))), 1);
    unique(edges, Math.min(a,b)*2592 + Math.max(a,b));
    return [a, b];
  });
  return {Name:label(d.name || 'Old centre'), Form:label(d.form || 'Storehouse plan'), Buildings, Paths, Gardens};
}

function snapshot(country, s, year, report = true) {
  assert.equal(s.year, year);
  assert.equal(s.world, land.id);
  Generations.check(country, s);
  const names = new Map(s.markets.map(m => [m.id, m.name]));
  const writers = new Map(s.people.map(p => [p.id, p.name]));
  const writer = id => label(writers.get(id) || s.life.dead[id]?.name);
  const ids = new Set(), cells = new Set(), districts = new Set();
  const Towns = Object.entries(s.villages).map(([id, plan]) => {
    const market = s.markets.find(m => m.id === id);
    // Closed settlements can still have inspectable ruins, despite having no market.
    const ruin = foundations.towns.find(t => t.site === id && t.closed && t.closed <= foundations.year);
    const Name = label(market?.name || ruin?.name);
    const Cell = integer(plan.cell, 0, land.width * land.rows - 1);
    unique(cells, Cell);
    assert.equal(plan.site, id);
    const households = new Map(), records = new Map();
    const residents = s.people.filter(p => p.site === id);
    assert.equal(residents.length, market?.n || 0);
    for (const p of residents) {
      if (!households.has(p.house)) households.set(p.house, {names:[], members:[]});
      const family = households.get(p.house);
      family.names.push(`${label(p.name)} · ${integer(s.year-p.born, 0, 1000)} · ${label(p.job)}`);
      family.members.push(p);
    }
    for (const family of households.values()) family.demand = householdDemand(s, family.members);
    for (const p of Archive.pages(s, id)) {
      const copy = p.copied === null ? '' : ` · Copied ${p.copied} by ${writer(p.copiedBy)}`;
      const source = `Year ${p.year} · ${label(names.get(p.site))} · ${writer(p.author)}${copy} · ${p.condition}% intact`;
      if (!records.has(p.building)) records.set(p.building, []);
      records.get(p.building).push(`${source}\n${p.title} · ${p.text}`);
    }
    const Districts = Village.plans(plan).map(d => {
      unique(districts, label(d.site));
      return district(d, year, ids, households, records);
    }).filter(d => d.Buildings.length || d.Paths.length || d.Gardens.length);
    assert.equal(households.size, 0, `Unplaced residents in ${Name}`);
    assert.equal(records.size, 0, `Unplaced records in ${Name}`);
    return {Name, Cell, Population:residents.length, Districts, Farm:farmland(country, s, id)};
  });
  const blocks = Towns.flatMap(t => t.Districts.flatMap(d => d.Buildings));
  const people = blocks.reduce((n,b) => n+b.Residents.length, 0);
  const entries = blocks.reduce((n,b) => n+b.Records.length, 0);
  assert.equal(people, s.people.length);
  assert.equal(entries, s.archive.originals + s.archive.copies - s.archive.lost);
  if (report) console.log(`Y${year} · ${Towns.length} towns, ${districts.size} districts, ${blocks.length} buildings, ${people} residents, ${entries} records`);
  return {Year:year, Towns};
}

assert.equal(land.seed, 5062);
assert.equal(foundations.world, land.id);
function founding() {
  const country = Country.forGenerations(land);
  const first = Generations.start(country);
  Generations.enable(first);
  Generations.year(country, first);
  return {country, first, seed:land.seed};
}

module.exports = {founding, snapshot};
if (require.main === module) {
  const {country, first} = founding();
  const years = [snapshot(country, first, 26), snapshot(country, require('../edrin-hamlets-185.json'), 185),
    snapshot(country, require('../edrin-farms-185.json'), 185)];
  const data = JSON.stringify({Seed:land.seed, Years:years});
  if (process.argv.includes('--verify')) {
    assert(fs.readFileSync(output, 'utf8') === data, 'Village atlas differs from its example histories');
  } else {
    fs.writeFileSync(output, data, 'utf8');
  }
  console.log(`${output} · ${Buffer.byteLength(data)} bytes`);
}
