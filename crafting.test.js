'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const Crafting=require('./crafting'),E=require('./economy');
const goods=()=>Object.fromEntries(E.goods.map(g=>[g,0]));

function fixture(job='Sawyer',skill=80) {
  const post={id:'shop-a',trade:job,built:21,condition:90};
  const worker={id:'maker',job,site:'east',talent:{craft:65},skills:{[job]:skill},experience:10,efficiency:1};
  function market(id) {
    const stock={...goods(),food:120,pine:10,oak:10,iron:10,boards:6,cloth:5,tools:8};
    return {id,name:id,stock,cash:20,roles:[],n:0,sites:{},rations:1,storage:90,needs:{...goods(),boards:6,tools:6},
      log:{opening:{...stock},received:goods(),made:goods(),used:goods(),waste:goods(),sent:goods(),sales:0,spent:0,cash:20}};
  }
  const m=market('east');
  m.n=1;m.sites[job]=post;m.roles.push(job);
  const s={year:27,realm:{},arrivals:[],life:{history:31,dead:{},log:[]},money:40,markets:[m,market('west')],
    people:[worker],villages:{east:{blocks:[post]},west:{blocks:[]}}};
  Crafting.open(s);
  return {s,m,worker};
}

// Supply the state immediately after a successful Economy.produce batch.
function batch(s,m,worker) {
  const [g,amount,inputs]=E.recipes[worker.job];
  const record={job:worker.job,person:worker.id,building:'shop-a',good:g,qty:amount*2,inputs:{}};
  for(const [k,v] of Object.entries(inputs)) {
    record.inputs[k]=v*2;m.log.used[k]+=v*2;m.stock[k]-=v*2;
  }
  m.stock[g]+=record.qty;m.log.made[g]+=record.qty;
  Crafting.product(s,m,worker,record);
  return record;
}

test('a fixture uses one fresh batch and real finishing stock, with delivered and pooled inputs',()=>{
  const {s,m,worker}=fixture();
  s.arrivals=[{id:5,from:'west',to:'east',g:'pine',qty:1}];
  m.log.received.pine++;m.stock.pine++;
  Crafting.year(null,s);
  const r=batch(s,m,worker),item=s.craft.sites.east[0];
  assert.equal(item.name,'Raised grain bins');
  assert.deepEqual(item.materials,[{good:'pine',qty:1,from:'west',shipment:5},{good:'pine',qty:1,from:'east'},
    {good:'cloth',qty:1,from:'east'}]);
  assert.equal(item.maker,worker.id);
  assert.equal(item.active,false);
  assert.equal(m.log.made.boards,3);
  assert.equal(m.log.used.pine,4);
  assert.equal(m.log.used.cloth,1);
  assert.equal(r.fitted,3);
  assert.equal(r.qty,3);
  assert.equal(r.installation,item.id);
  const before=JSON.stringify(s);
  Crafting.product(s,m,worker,r);
  assert.equal(JSON.stringify(s),before);
  Crafting.finish(s);Crafting.check(s);E.check(s);
  s.year++;Crafting.year(null,s);
  assert.equal(m.storage,90+item.amount);
  assert.equal(item.active,true);
  Crafting.finish(s);
  assert.ok(item.condition<100);
});

test('a successor repairs the original maker’s work and eventually replaces it, preserving the old record',()=>{
  const {s,m,worker}=fixture();
  Crafting.year(null,s);batch(s,m,worker);Crafting.finish(s);
  const original=s.craft.sites.east[0];
  const next={...worker,id:'successor'};
  s.people=[next];s.life.dead[worker.id]=worker;
  for(let i=0;i<50&&s.craft.totals.replaced===0;i++) {
    s.year++;m.storage=90;
    Crafting.year(null,s);
    if(s.craft.orders['shop-a']) {
      m.stock.pine+=4;m.log.received.pine+=4;
      batch(s,m,next);
    }
    Crafting.finish(s);Crafting.check(s);E.check(s);
  }
  assert.deepEqual(s.craft.totals,{made:2,repaired:2,replaced:1});
  assert.equal(original.repairs,2);
  assert.equal(original.lastRepair.person,next.id);
  assert.equal(s.craft.sites.east[0].maker,next.id);
  assert.equal(s.life.log.at(-1).previous,original.id);
  assert.notEqual(s.craft.sites.east[0].id,original.id);
});

test('workshop efficiency reflects artisan skill and survives a JSON round trip',()=>{
  function fitted(skill) {
    const {s,m,worker}=fixture('Weaver',skill);
    m.stock.wool=m.log.opening.wool=10;
    Crafting.year(null,s);batch(s,m,worker);Crafting.finish(s);
    E.check(s);Crafting.check(s);
    const copy=JSON.parse(JSON.stringify(s));
    for(const state of [s,copy]) {state.year++;Crafting.year(null,state);}
    assert.deepEqual(copy,s);
    return worker.efficiency;
  }
  const novice=fitted(0);
  assert.ok(novice>1);assert.ok(fitted(95)>novice);
});

test('fuels, emergency reserves and damaged workshops take priority over commissions',()=>{
  const {s,m,worker}=fixture();
  m.stock.cloth=m.log.opening.cloth=1;
  Crafting.year(null,s);
  assert.equal(batch(s,m,worker).qty,6);
  assert.equal(m.stock.cloth,1);
  assert.equal(s.craft.sites.east.length,0);
  m.sites.Sawyer.condition=20;
  Crafting.finish(s);s.year++;Crafting.year(null,s);
  assert.deepEqual(s.craft.orders,{});
  E.check(s);
});

test('smiths cannot divert replacement stone sets or break their material ledger',()=>{
  const {s,m,worker}=fixture('Toolsmith');
  m.pairs=8;
  Crafting.year(null,s);
  const stone={building:'shop-a',job:'Toolsmith',good:'tools',qty:2,inputs:{oak:1},stone:true};
  Crafting.product(s,m,worker,stone);
  assert.equal(s.craft.sites.east.length,0);
  const r=batch(s,m,worker);
  assert.equal(r.qty,3);
  assert.equal(m.stock.tools,11);
  assert.equal(m.pairs,8);
  E.check(s);
});

test('legacy histories stay untouched and duplicate installations are rejected',()=>{
  const {s,m,worker}=fixture();
  const legacy={};
  Crafting.open(legacy);Crafting.year(null,legacy);Crafting.product(legacy,m,worker,{});Crafting.finish(legacy);
  assert.deepEqual(legacy,{});
  Crafting.year(null,s);batch(s,m,worker);
  s.craft.sites.east.push({...s.craft.sites.east[0]});
  assert.throws(()=>Crafting.check(s),/Invalid workshop fixture/);
});
