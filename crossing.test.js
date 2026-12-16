'use strict';
const assert = require('node:assert/strict');
const test = require('node:test');
const P = require('./planet.js');
const T = require('./territory.js');
const C = require('./crossing.js');
const world = P.create(5062);
const t = T.build(world, {lat:-8, lon:-126.75});

test('coarse samples suggest a connection, fine samples touch diagonally only', () => {
  const [coarse,fine] = C.samples(t);
  assert.deepEqual(coarse.heights, [16,52]);
  assert.deepEqual(fine.heights, [-4,359,-178,142,14,-26,-61,-277]);
  assert.equal(coarse.linked,true);
  assert.equal(fine.linked,false);
});

test('both directions blocked, distinct from an impassable endpoint', () => {
  for (const [a,b,n] of [[29000,51000,31799],[51000,29000,28528]]) {
    const result = C.walk(t,a,b);
    assert.equal(result.state,'blocked');
    assert.equal(result.reached,n);
    assert.equal(result.barrier,32200);
    assert.equal(t.data.height[result.barrier],-6);
  }
  assert.equal(C.walk(t,29000,32200).state,'inaccessible');
  for(const id of [-1,80000,4.2,NaN]) assert.throws(()=>C.walk(t,id,1),/cell/i);
});

test('confirmed corridor, each step legal, matches the recorded travel time', () => {
  const route = t.routes.find(r=>r.from==='cell-11220' && r.to==='cell-6474');
  const result = C.walk(t,11220,6474);
  assert.equal(result.state,'passable');
  assert.equal(result.path.length,55);
  assert.equal(result.minutes,1375);
  assert.equal(result.minutes,route.minutes);
  assert.equal(result.path[0],11220);
  assert.equal(result.path.at(-1),6474);
  let sum=0;
  for(let i=1;i<result.path.length;i++) {
    const cost=T.step(t.data,result.path[i-1],result.path[i]);
    assert.ok(cost>0);
    sum+=cost;
  }
  assert.equal(sum,1375);
  assert.deepEqual(C.walk(t,11220,11220).path,[11220]);
});

test('inspecting immutable land and proposing a different center never edits the source',()=>{
  const text=T.serialize(t), loaded=T.load(text);
  C.walk(loaded,29000,51000);
  assert.equal(loaded.id,'1/5062/-8/-126.75');
  assert.equal(T.build(world,{lat:-8,lon:-126.25}).id,'1/5062/-8/-126.25');
  assert.equal(T.serialize(loaded),text);
});

test('isolated open sea is a valid physical survey with no settlement start',()=>{
  const empty=T.build(world,world.sites().get(0));
  assert.equal(empty.sites.length,0);
  assert.equal(T.validate(T.load(T.serialize(empty))).ready,false);
  assert.throws(()=>T.build(world,{lat:91,lon:0}),/Invalid territory center/);
});
