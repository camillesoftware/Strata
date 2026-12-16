'use strict';
const {test} = require('node:test');
const assert = require('node:assert/strict');
const {survey, distance, probes} = require('./study-land-use');
const land = require('../edrin-rift.json');

test('distance uses survey centres and does not wrap across rows', () => {
  assert.equal(distance(0, 1), 1);
  assert.equal(distance(0, 3*land.width + 4), 5);
  assert(distance(land.width-1,land.width) > 390);
});

test('controlled eligibility probes isolate slope, depth, flooding and water access', () => {
  const p = probes();
  assert.deepEqual(p.moderate,p.base);
  assert.deepEqual(p.hillside,['Fruit','Dairy']);
  assert.deepEqual(p.steep,['Dairy']);
  assert(!p.shallow.includes('Wheat') && p.shallow.includes('Barley'));
  assert(p.flooded.includes('Wheat') && !p.flooded.includes('Fruit'));
  assert.deepEqual(p.dryFar,['Millet','Dairy']);
  assert(p.dryNear.includes('Wheat'));
  assert.deepEqual(p.wetterFar,p.base);
});

test('all annual farm totals and site references reconcile with the recorded timeline', () => {
  const {summary, view} = survey();
  assert.equal(view.towns.length,56);
  assert.equal(summary.cells,2724);
  assert.equal(summary.stats.worked,149587);
  assert.equal(summary.stats.beyond2,93598);
  assert.equal(summary.stats.shared,0);
  assert.equal(Object.values(summary.crops).reduce((a,b)=>a+b,0),summary.stats.worked);
  assert(view.towns.every(t=>t.years.length === 160));
  const h = view.towns.find(t=>t.name === 'Heatherwood');
  assert.equal(h.years[0].area,450000);
  assert.equal(h.years[0].harvest,1177);
  assert.equal(h.years[0].plots.length,16);
  assert.deepEqual(h.years[0].plots.find(p=>p[0] === 42929), [42929,'Fruit',15000,6,2]);
  assert.equal(h.years[0].plots.filter(p=>p[0]!==h.home).length,15);
  assert(view.towns.every(t=>t.grid.every(g=>distance(g.i,t.home)<=4)));
});
