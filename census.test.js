'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const Census=require('./census');
function fixture() {
  const ages=[4,14,15,16,24,30,45,65,66,70];
  const jobs=['Child','Child','Farmer','Farmer','Stoneworker','Carrier','Archivist','Merchant','Elder','Elder'];
  const people=ages.map((age,i)=>({id:i,sex:i%2?'F':'M',born:100-age,job:jobs[i],
    house:i===9?'unit-2':'unit-1',site:i<2?'A':'B',purse:i===3?9:1}));
  const markets=[{id:'A',civic:{tier:0},year:{food:3,eaten:1,spent:0}},
    {id:'B',civic:{tier:1},year:{food:3,eaten:8,spent:10}}];
  const series=[{year:98,population:6},{year:99,population:8,births:2,deaths:0},
    {year:100,population:10,births:3,deaths:1,hunger:1,eaten:9,untreated:2,tools:4}];
  return {year:100,people,markets,life:{series}};
}
test('current homes, age, work and coins come from residents without mutating the register',()=>{
  const s=fixture(),before=structuredClone(s),r=Census.analyse(s,50);
  assert.deepEqual(s,before);
  assert.equal(r.density,.2);assert.equal(r.medianAge,27);
  assert.deepEqual([r.youth,r.workingAge,r.seniors,r.dependency],[2,6,2,400/6]);
  assert.deepEqual(r.cohorts.map(c=>c.male+c.female),[1,1,3,1,2,2]);
  assert.deepEqual(r.sizes,{1:1,2:1,7:1});
  assert.equal(r.unattended,2);assert.equal(r.crowdedPct,100/3);
  assert.deepEqual([r.workers,r.productionPct,r.servicePct,r.farmerPct],[6,50,50,200/6]);
  assert.deepEqual([r.urbanPct,r.foodGapPct,r.buyingPct,r.topPursePct],[80,80,80,50]);
});
test('rates use adjacent census intervals and preceding population, while shortfalls use the current year only',()=>{
  const s=fixture(),r=Census.analyse(s);
  assert.deepEqual([r.years,r.personYears,r.birthRate,r.deathRate],[2,16,5000/16,1000/16]);
  assert.deepEqual([r.missingFood,r.missingFoodPct,r.untreated,r.missingTools],[1,10,2,4]);
  s.life.series[0].year=95;
  assert.equal(Census.analyse(s).years,1);
  s.life.series=Array.from({length:15},(_,i)=>({year:86+i,population:10,births:1,deaths:1}));
  assert.equal(Census.analyse(s).years,10);
});
test('legacy, zero-denominator and extinct cases return null for unavailable metrics',()=>{
  const s=fixture();
  delete s.markets[0].civic;delete s.people[0].purse;
  const r=Census.analyse(s);
  assert.deepEqual([r.density,r.urbanPct,r.topPursePct],[null,null,null]);
  const extinct=Census.analyse({year:30,markets:[],people:[],life:{series:[{year:30,population:0}]}});
  for(const key of ['medianAge','meanHousehold','crowdedPct','dependency','farmerPct','birthRate','missingFoodPct'])
    assert.equal(extinct[key],null);
  assert.throws(()=>Census.analyse(s,0),/positive/);
  s.year++;assert.throws(()=>Census.analyse(s),/completed/);
});
