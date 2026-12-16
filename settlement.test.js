'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const H=require('./settlement.js');
const T=require('./territory.js');
const land=T.load(require('node:fs').readFileSync('edrin-rift.json','utf8'));
const frames=H.run(land);

test('repeatable first arrivals, no state or knowledge from the future',()=>{
  assert.equal(H.population(frames[0]),0);
  assert.deepEqual(frames[0].events,[]);
  assert.deepEqual(H.run(land),frames);
  for(const s of frames) {
    assert.ok(s.events.every(e=>e.year<=s.year));
    assert.ok(s.people.every(p=>p.born<=s.year&&(!p.died||p.died<=s.year)));
    assert.ok(s.towns.every(t=>t.founded<=s.year&&(!t.closed||t.closed<=s.year)));
    assert.equal(new Set(s.events.map(e=>e.id)).size,s.events.length);
  }
  assert.deepEqual(H.run(land,6),frames.slice(0,7));
});

test('headcounts reconcile with arrivals, departures, births and deaths',()=>{
  for(const s of frames) {
    const deltas=s.events.map(e=>({arrival:e.count,leave:-e.count,birth:1,death:-1})[e.kind]||0);
    assert.equal(H.population(s),deltas.reduce((a,b)=>a+b,0));
    const towns=s.towns.filter(t=>!t.closed);
    assert.equal(new Set(towns.map(t=>t.site)).size,towns.length);
    const people=towns.flatMap(t=>H.residents(s,t.site));
    assert.equal(people.length,H.population(s));
    assert.equal(new Set(people.map(p=>p.id)).size,people.length);
    for(const p of s.people) for(const id of p.parents) {
      const parent=s.people.find(q=>q.id===id);
      assert.ok(parent && parent.born<p.born && (!parent.died||parent.died>=p.born));
    }
  }
});

test('each food ledger balances, including provisions carried on a move',()=>{
  for(const s of frames) for(const t of s.towns) {
    const l=t.ledger;
    if(!l || l.year!==s.year) continue;
    assert.equal(l.opening+l.produced,l.eaten+l.spoiled+l.lost+l.closing+(l.travelFood||0));
    assert.ok(t.food>=0&&l.eaten>=0&&l.eaten<=l.demand);
    assert.equal(t.food,l.closing);
  }
});

test('migration follows a surveyed corridor and transfers the same survivors',()=>{
  const s=frames.at(-1);
  const moves=s.events.filter(e=>e.kind==='move');
  assert.ok(moves.length>0);
  for(const e of moves) {
    const r=land.routes.find(r=>[r.from,r.to].includes(e.site)&&[r.from,r.to].includes(e.destination));
    assert.ok(r&&e.destination!==e.site);
    assert.equal(Math.ceil(r.minutes/480),e.options[0].days);
    const before=frames[e.year-1], after=frames[e.year];
    assert.ok(after.towns.some(t=>t.site===e.site&&t.closed===e.year));
    assert.ok(after.towns.some(t=>t.site===e.destination&&t.founded===e.year));
    for(const p of H.residents(before,e.site)) {
      const q=after.people.find(x=>x.id===p.id);
      assert.ok(q.died===e.year||q.site===e.destination);
    }
  }
});

test('a saved year resumes exactly and a local crop failure does not change the reference',()=>{
  const save=JSON.stringify(frames[4]);
  const state=JSON.parse(save);
  const failure=H.advance(land,state,{failedSite:state.towns[0].site});
  assert.notDeepEqual(failure,frames[5]);
  assert.deepEqual(failure.towns[1],frames[5].towns[1]);
  assert.equal(JSON.stringify(state),save);
  let replay=state;
  for(let y=5;y<=25;y++) replay=H.advance(land,replay);
  assert.deepEqual(replay,frames.at(-1));
  assert.throws(()=>H.advance(land,{...state,world:'another territory'}));
  assert.throws(()=>H.run(land,-1));
  assert.throws(()=>H.initial({...land,start:null}));
});

test('no overlapping towns even when only two camps are connected',()=>{
  const route=land.routes[0];
  const tiny={...land,routes:[route],sites:land.sites.filter(t=>[route.from,route.to].includes(t.id))};
  for(const s of H.run(tiny)) {
    const places=s.towns.filter(t=>!t.closed).map(t=>t.site);
    assert.equal(places.length,new Set(places).size);
  }
});
