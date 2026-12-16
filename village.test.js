'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const V=require('./village.js');
const H=require('./settlement.js');
const land=require('./edrin-rift.json');
const frames=H.run(land);
const west='cell-17610';

test('building plots are established on arrival and every household has a home',()=>{
  assert.deepEqual(frames[0].villages,{});
  for(const s of frames) {
    for(const p of Object.values(s.villages)) {
      const occupants=H.residents(s,p.site);
      const houses=p.blocks.filter(b=>b.kind==='Home'&&b.occupied);
      assert.ok(p.form&&Number.isInteger(p.focus));
      assert.ok(!p.blocks.some(b=>b.kind==='Storehouse'));
      assert.equal(houses.length>0,occupants.length>0);
      assert.deepEqual(new Set(houses.map(b=>b.house)),new Set(occupants.map(a=>a.house)));
      assert.equal(p.established,s.towns.find(t=>t.site===p.site).founded);
      assert.ok(p.blocks.every(b=>b.built<=s.year));
    }
  }
});

test('all doors and active exits share connected paths clear of walls and gardens',()=>{
  for(const s of frames) for(const p of Object.values(s.villages)) {
    const cells=p.blocks.concat(p.gardens).flatMap(V.footprint);
    const occupied=new Set(cells);
    assert.equal(cells.length,occupied.size);
    const paths=new Map();
    for(const r of Object.values(p.ways)) {
      assert.ok(r.first<=r.last&&r.last<=s.year);
      assert.ok(!occupied.has(r.a)&&!occupied.has(r.b));
      const dx=r.a%72-r.b%72,dy=(r.a/72|0)-(r.b/72|0);
      assert.ok(Math.max(Math.abs(dx),Math.abs(dy))===1);
      if(dx&&dy) assert.ok(!occupied.has(r.b+dx)&&!occupied.has(r.b+dy*72));
      if(r.last===s.year) {
        paths.set(r.a,[...(paths.get(r.a)||[]),r.b]);
        paths.set(r.b,[...(paths.get(r.b)||[]),r.a]);
      }
    }
    const reachable=new Set([p.focus]);
    for(const i of reachable) for(const j of paths.get(i)||[]) reachable.add(j);
    for(const b of p.blocks) {
      assert.ok(!occupied.has(b.door));
      if(b.occupied) assert.ok(reachable.has(b.door));
    }
    for(const e of p.exits) if(e.kind!=='Road'&&p.blocks.some(b=>b.occupied)) assert.ok(reachable.has(e.tile));
  }
});

test('a road gains a travel advantage while a disused route survives',()=>{
  const s=frames[25], first=frames[1];
  assert.deepEqual(first.roads,{});
  const road=Object.values(s.roads).find(r=>r.wear>=55);
  const route=land.routes.find(r=>V.key(r)===V.key(road));
  assert.ok(V.minutes(s,route)<V.minutes(first,route));
  assert.ok(road.improved[0]>road.first);
  const trace=Object.values(s.roads).find(r=>!r.wear);
  assert.ok(trace.last<25);
  const old=land.routes.find(r=>V.key(r)===V.key(trace));
  assert.ok(V.minutes(s,old)<old.minutes);
  assert.ok(s.villages[trace.from].exits.some(e=>e.to===trace.to));
});

test('Westbank retains old foundations and lanes through decay and reoccupation',()=>{
  const before=frames[1].villages[west], after=frames[25].villages[west];
  assert.equal(before.blocks.filter(b=>b.kind==='Home').length,8);
  assert.deepEqual(after.blocks.map(V.footprint),before.blocks.map(V.footprint));
  assert.deepEqual(after.gardens,before.gardens);
  assert.ok(after.blocks.every(b=>b.vacant===(b.house==='Rowan-4'?5:6)&&b.condition===0));
  assert.equal(frames[5].villages[west].blocks.filter(b=>b.vacant).length,1);
  assert.ok(Object.keys(before.ways).every(k=>after.ways[k].first===1));
  const s=structuredClone(frames[25]);
  s.year++;
  const p=V.build(land,s,west,[{house:'Test'}]);
  const restored=p.blocks.find(b=>b.house==='Test');
  assert.equal(restored.built,1);
  assert.equal(restored.repaired,26);
  assert.equal(restored.previous[0].house,before.blocks.find(b=>b.id===restored.id).house);
  assert.equal(after.blocks[1].condition,0);
});

test('replaying the original census preserves people and travel, and existing plans stay intact',()=>{
  const legacy=require('./edrin-year-25.json');
  const saved=require('./edrin-villages-25.json');
  const reconstructed=H.restore(land,legacy);
  assert.deepEqual(reconstructed.people,saved.people);
  assert.deepEqual(reconstructed.roads,saved.roads);
  assert.deepEqual(H.advance(land,legacy),H.advance(land,reconstructed));
  assert.deepEqual(H.restore(land,saved),saved);
  assert.equal(H.advance(land,saved).villages[west].blocks[0].kind,'Storehouse');
  assert.equal(legacy.version,1);
});

test('a new country has distinct farm, green and street plans with attached crofts',()=>{
  const c=require('./country').prepare(land,frames[25]);
  const plans=c.settlements.map(m=>c.initial.villages[m.id]);
  const count=p=>p.blocks.filter(b=>b.kind==='Home').length;
  assert.ok(plans.some(p=>count(p)<=3));
  assert.ok(plans.some(p=>count(p)>=14));
  assert.ok(plans.some(p=>p.form==='Croft row'&&p.gardens.length>=4));
  assert.ok(plans.some(p=>p.green));
  assert.ok(plans.some(p=>p.yards&&count(p)<=4&&p.blocks.some(b=>b.longhouse)));
  assert.ok(plans.some(p=>p.blocks.some(b=>b.kind==='Barn')));
  for(const p of plans) {
    assert.ok(!p.blocks.some(b=>b.kind==='Storehouse'));
    for(const q of [...p.gardens,...p.blocks.filter(b=>b.kind==='Barn')])
      assert.ok(p.blocks.some(b=>b.kind==='Home'&&b.id===q.holding));
    const all=p.blocks.concat(p.gardens,p.green||[]).flatMap(V.footprint);
    assert.equal(all.length,new Set(all).size);
    const old=JSON.stringify(p.blocks),trace=new Set(Object.values(p.ways).flatMap(e=>[e.a,e.b]));
    const copy=structuredClone(p);
    const b=V.place(copy,'Later',55);
    if(b) {
      assert.ok(!V.footprint(b).some(tile=>trace.has(tile)||all.includes(tile)));
      assert.equal(JSON.stringify(copy.blocks.slice(0,-1)),old);
    }
  }
});

test('a paid outlying hamlet shares its parent market and has a connected lane in both directions',()=>{
  const c=require('./country').prepare(land,frames[25]),G=require('./generations');
  const s=G.start(c);G.enable(s);G.year(c,s);G.check(c,s);
  const outlying=Object.values(s.villages).flatMap(p=>p.wards||[]).filter(d=>d.outlying);
  assert.ok(outlying.length);
  for(const d of outlying) {
    const root=s.villages[d.parent],m=s.markets.find(m=>m.id===root.site);
    assert.ok(s.life.log.some(e=>e.kind==='district'&&e.district===d.site&&e.cost===4));
    assert.ok(m.construction>=9);
    assert.ok(d.blocks.some(b=>b.kind==='Home'&&s.people.some(q=>q.site===m.id&&q.house===b.house)));
    for(const [from,to] of [[d,root],[root,d]]) {
      const gate=from.exits.find(g=>g.kind==='District'&&g.to===to.site);
      assert.ok(Object.values(from.ways).some(e=>e.a===gate.tile||e.b===gate.tile));
    }
  }
});
