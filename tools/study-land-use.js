'use strict';
// Read annual observations and their original site survey. Never advance a world.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const timeline = require('./export-village-timeline');
const land = require('../edrin-rift.json');
const Country = require('../country');
const Farming = require('../farming');
const {width, cellKm, data: d} = land;
const xy = i => [i % width, Math.floor(i / width)];
function distance(i, j) {
  const [a,b] = xy(i), [x,y] = xy(j);
  return Math.hypot(a-x, b-y) * cellKm;
}

// Single-variable probes of today's rules, holding even correlated inputs fixed.
// Eligibility only. These are synthetic patches, not predictions for Edrin.
function probes() {
  const base = {soil:3, soilDepth:110, water:0, temp:180, range:60,
    slope:2, flood:0, pasture:55, rain:1000, fresh:1, aquifer:20, food:65};
  const cases = {base, moderate:{slope:9}, hillside:{slope:15}, steep:{slope:25},
    shallow:{soilDepth:30}, flooded:{flood:50}, dryNear:{rain:320},
    dryFar:{rain:320,fresh:4}, wetterFar:{rain:1000,fresh:4}};
  return Object.fromEntries(Object.entries(cases).map(([name, change]) => {
    const patch = Object.fromEntries(Object.entries({...base,...change}).map(([k,v]) => [k,[v]]));
    return [name, Object.keys(Farming.suitability(patch,0))];
  }));
}

function survey() {
  const c = Country.forGenerations(land);
  const sites = new Map(c.region.sites.map(s => [s.cell, s.catchment.land.filter(i => c.allowed[i])]));
  const read = timeline.open(fs.readFileSync(timeline.output));
  const ground = new Set(), used = new Set(), towns = new Map(), crops = {};
  const stats = {worked:0, outside:0, beyond2:0, farWater:0, totalKm:0, maxHa:0, shared:0};
  const eligible = new Map();
  for (const cells of sites.values()) for (const i of cells) {
    ground.add(i);
    eligible.set(i, Object.keys(Farming.suitability(d,i)));
  }
  for (let year = timeline.start; year <= timeline.end; year++) {
    const page = JSON.parse(read(year));
    assert.equal(page.Year,year);
    assert.equal(page.Towns.length,sites.size);
    const occupied = new Map();
    for (const t of page.Towns) {
      const home = t.Cell, cells = sites.get(home), f = t.Farm;
      if (!towns.has(home)) {
        towns.set(home,{name:t.Name,home,grid:cells.map(i => ({
          i, height:d.height[i], rain:d.rain[i], slope:d.slope[i], depth:d.soilDepth[i],
          soil:land.legend.soils[d.soil[i]], water:d.water[i], fresh:d.fresh[i],
          flood:d.flood[i], fit:eligible.get(i)
        })),years:[]});
      }
      const town = towns.get(home);
      assert.equal(town.years.length, year - timeline.start);
      assert.equal(town.name,t.Name);
      let area = 0, harvest = 0;
      const plots = f.Plots.map(p => {
        const i = p.Cell, k = p.Crop;
        assert(cells.includes(i));
        if (p.Workers) {
          assert(eligible.get(i).includes(k), 'Unexpected crop in '+year+' cell '+i+' '+k);
          const km = distance(home,i);
          stats.worked++;
          stats.totalKm += km;
          stats.outside += Number(home !== i);
          stats.beyond2 += Number(km > 2);
          stats.farWater += Number(d.fresh[i] >= 3);
          crops[k] = (crops[k] || 0) + 1;
          used.add(i);
          if (occupied.has(i)) stats.shared++;
          occupied.set(i, (occupied.get(i) || 0) + p.Area);
          stats.maxHa = Math.max(stats.maxHa,occupied.get(i)/10000);
          area += p.Area;
        }
        harvest += p.Harvest;
        return [i,k,p.Area,p.Harvest,p.Workers];
      });
      assert.equal(area,f.Worked);
      assert.equal(harvest,f.Harvest);
      town.years.push({plots,area,harvest});
    }
  }
  function rangesOf(cells) {
    const ranges = {};
    for (const f of ['slope','rain','soilDepth','fresh','flood']) {
      let lo = Infinity, hi = -Infinity;
      for (const i of cells) {
        lo = Math.min(lo,d[f][i]);
        hi = Math.max(hi,d[f][i]);
      }
      ranges[f] = [lo,hi];
    }
    return ranges;
  }
  const region = Array.from(d.water.keys()).filter(i=>d.water[i] !== 1 && d.water[i] !== 2);
  const eligibleByCrop = Object.fromEntries(Object.keys(Farming.crops)
    .map(k=>[k,[...eligible.values()].filter(v=>v.includes(k)).length]));
  const summary = {sites:towns.size, years:timeline.end-timeline.start+1, cells:ground.size,
    ranges:rangesOf(ground), region:{cells:region.length,ranges:rangesOf(region)},
    eligibleByCrop, noUse:[...eligible.values()].filter(v=>!v.length).length,
    everWorked:used.size, stats, crops, probes:probes()};
  const view = {start:timeline.start, width, cellKm, water:land.legend.water,
    towns:[...towns.values()].sort((a,b)=>a.name.localeCompare(b.name,'en'))};
  return {summary, view};
}

if (require.main === module) {
  const args = process.argv.slice(2);
  assert(args.length === 0 || (args.length === 2 && args[0] === '--html' && /\.html$/i.test(args[1])),
    'Usage: node tools/study-land-use.js [--html new-file.html]');
  const {summary,view} = survey();
  console.log(JSON.stringify(summary,null,2));
  if (args.length) {
    const template = fs.readFileSync(path.join(__dirname,'land-use-view.html'),'utf8');
    const json = JSON.stringify(view).replace(/</g,'\\u003c');
    fs.writeFileSync(args[1],template.replace('/* SURVEY */ null',()=>json),{flag:'wx'});
  }
}
module.exports = {survey, distance, probes};
