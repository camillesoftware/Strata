'use strict';
const {test} = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const {open, output, start, end} = require('./export-village-timeline');
const data = fs.readFileSync(output);
const read = open(data);

test('timeline rejects invalid directories, truncated years and corrupted observations', () => {
  const damaged = Buffer.from(data);
  damaged.write('INVALID', 0);
  assert.throws(() => open(damaged));
  data.copy(damaged, 0, 0, 8);
  damaged.writeInt32LE(data.readInt32LE(20), 24);
  assert.throws(() => open(damaged));
  assert.throws(() => open(data.subarray(0, 20)));
  assert.throws(() => open(data.subarray(0, -1)));
  data.copy(damaged, 24, 24, 28);
  damaged[data.readInt32LE(24)-8] ^= 1; // Break year 26's gzip CRC in memory.
  const readDamaged = open(damaged);
  assert.throws(() => readDamaged(start));
  assert(readDamaged(end).equals(read(end)));
  for (const year of [start-1,end+1,start+.5]) assert.throws(() => read(year));
});

test('forward and backward reads preserve founding data and track a home by plot ID', () => {
  const first = read(start);
  assert.deepEqual(JSON.parse(first), require('../clients/godot/edrin_villages.json').Years[0]);
  const heatherwood = year => JSON.parse(read(year)).Towns.find(t=>t.Cell === 42130);
  const home = year => heatherwood(year).Districts.flatMap(d=>d.Buildings).find(b=>b.Id === 'cell-42130-plot-0');
  assert.equal(heatherwood(26).Population, 56);
  assert.equal(heatherwood(27).Population, 60);
  assert.equal(heatherwood(185).Population, 158);
  assert.equal(home(185).Built, 26);
  assert.notDeepEqual(home(185).Residents, home(26).Residents);
  assert(read(start).equals(first));
});

test('all annual pages balance and contain no future buildings, accounts or copies', () => {
  const cells = JSON.parse(read(start)).Towns.map(t=>t.Cell).sort((a,b)=>a-b);
  assert.equal(cells.length, 56);
  assert.equal(end-start+1, 160);
  for (let year=start; year<=end; ++year) {
    const page = JSON.parse(read(year));
    assert.equal(page.Year, year);
    assert.deepEqual(page.Towns.map(t=>t.Cell).sort((a,b)=>a-b), cells);
    for (const t of page.Towns) {
      let people = 0, food = 0;
      assert(t.Districts.length > 0);
      for (const d of t.Districts) for (const b of d.Buildings) {
        assert(b.Built <= year);
        people += b.Residents.length;
        food += b.Demand;
        for (const entry of b.Records) {
          const heading = entry.split('\n',1)[0];
          assert(Number(/^Year (\d+)/.exec(heading)?.[1]) <= year, heading);
          if (heading.includes('Copied')) assert(Number(/Copied (\d+)/.exec(heading)?.[1]) <= year, heading);
        }
      }
      assert.equal(people, t.Population);
      assert.equal(food, t.Farm.Demand);
      assert.equal(t.Farm.Plots.reduce((sum,p)=>sum+p.Harvest,0), t.Farm.Harvest);
      assert.equal(t.Farm.Plots.reduce((sum,p)=>sum+p.Area,0), t.Farm.Worked+t.Farm.Resting);
      assert(t.Farm.Plots.every(p=>p.Area>0));
    }
  }
});
