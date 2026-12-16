'use strict';
const {test}=require('node:test');
const assert=require('node:assert/strict');
const P=require('./planet.js');
const center={lat:42,lon:-102}, world=P.create(5062);

test('replaying the same seed after inspecting another area reproduces all fields',()=>{
  const a=P.grid(world,2,center,96);
  P.grid(world,1,{lat:-24,lon:112},96);
  assert.deepEqual(a,P.grid(P.create(5062),2,center,96));
  assert.notDeepEqual(a.data.height,P.grid(P.create(5063),2,center,96).data.height);
});

test('a seam or a pole has only one geology',()=>{
  for(const lat of [-80,-33,0,68]) assert.deepEqual(world.sample(lat,-180),world.sample(lat,180));
  for(const lat of [-90,90]) assert.deepEqual(world.sample(lat,-73),world.sample(lat,128));
});

test('the local projections preserve sites even at poles and across the dateline',()=>{
  for(const c of [center,{lat:-90,lon:100},{lat:86,lon:179.5},{lat:0,lon:-179.9}]) {
    for(const level of [1,2]) {
      assert.deepEqual(P.project(level,c,.5,.5),c);
      for(const [u,v] of [[0,0],[.75,.31],[1,1]]) {
        const pt=P.project(level,c,u,v);
        const inv=P.position(level,c,pt);
        assert.ok(Math.abs(inv.u-u)<1e-9 && Math.abs(inv.v-v)<1e-9);
        const query=world.sample(pt.lat,pt.lon);
        for(const other of [0,1,2]) {
          const xy=P.position(other,c,pt);
          const round=P.project(other,c,xy.u,xy.v);
          assert.deepEqual(world.sample(round.lat,round.lon),query);
        }
      }
    }
  }
});

test('exported cells agree with direct samples at each scale',()=>{
  for(const level of [0,1,2]) {
    const frame=P.grid(world,level,center,48);
    const data=JSON.parse(P.serialize(world,frame));
    assert.equal(data.version,P.VERSION);
    assert.equal(data.seed,world.seed);
    assert.equal(data.widthKm,P.widths[level]);
    for(let i=0;i<48*24;i+=17) {
      const pt=P.project(level,center,(i%48+.5)/48,(Math.floor(i/48)+.5)/24);
      const query=world.sample(pt.lat,pt.lon);
      for(const field of Object.keys(query)) assert.equal(data.data[field][i],Number(query[field]));
      assert.ok(data.settings[query.setting] && data.rocks[query.rock] && data.cores[query.core]);
    }
  }
  assert.throws(()=>P.grid(world,0,center,3),/positive and even/);
});

test('named example sites match actual geology and sample distinct territories',()=>{
  const choices=world.sites();
  assert.deepEqual(choices,P.create(5062).sites());
  const signatures=new Set();
  for(const [setting,pt] of choices) {
    assert.equal(world.sample(pt.lat,pt.lon).setting,setting);
    const area=P.grid(world,2,pt,72);
    signatures.add([area.min,area.max,area.land].join('/'));
  }
  assert.ok(choices.size>=9);
  assert.equal(signatures.size,choices.size);
});

test('zooming in around old plate junctions leaves continuous terrain',()=>{
  for(const lat of [37,40,41,44,45]) {
    let last=world.sample(lat,-115).height;
    for(let i=1;i<=3200;i++) {
      const next=world.sample(lat,-115+i*.005).height;
      assert.ok(Math.abs(last-next)<300);
      last=next;
    }
  }
});

test('planet survey across 40 seeds',t=>{
  const fractions=[];
  for(let seed=0;seed<40;seed++) {
    const w=P.create(seed);
    const frame=P.grid(w,0,{lat:0,lon:0},224);
    fractions.push(frame.land);
    assert.ok(frame.land>.25 && frame.land<.35);
    assert.equal(new Set(frame.data.plate).size,w.plateCount);
    assert.equal(new Set(frame.data.setting).size,P.settings.length);
    assert.equal(new Set(frame.data.rock).size,P.rocks.length);
  }
  const mean=fractions.reduce((a,b)=>a+b)/fractions.length;
  t.diagnostic('Land fraction (min, mean, max) '+[Math.min(...fractions),mean,Math.max(...fractions)].map(n=>n.toFixed(4)).join(', '));
});
