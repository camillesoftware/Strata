'use strict';
const assert=require('node:assert/strict');
const test=require('node:test');
const P=require('./planet.js');
const T=require('./territory.js');
const E=require('./ecology.js');
const world=P.create(5062), center=world.sites().get(5);
const t=T.build(world,center), d=t.data;

test('water balance includes outside catchments, erosion and sediment',()=>{
  const {input,output,ready}=T.validate(t);
  assert.ok(ready && input>0);
  assert.equal(input,output);
  assert.ok(d.inflow.some(x=>x>0));
  assert.ok(d.cut.some(x=>x>0));
  assert.ok(d.silt.some(x=>x>0));
  const done=new Uint8Array(d.down.length);
  for(let i=0;i<done.length;i++) {
    let j=i;
    const path=[];
    while(j>=0&&done[j]!==2) {
      assert.notEqual(done[j],1,'drainage cycle');
      done[j]=1;path.push(j);j=d.down[j];
    }
    for(const cell of path) done[cell]=2;
  }
  for(let i=0;i<80000;i+=193) {
    const pt=T.position(t.center,i);
    assert.equal(world.sample(pt.lat,pt.lon).height,d.height[i]+d.cut[i]-d.silt[i]);
  }
});

test('bedrock columns, habitat and finite stock have physical support',()=>{
  const stocks=new Set(d.mineral);
  assert.ok(stocks.size>=4);
  for(let i=0;i<80000;i++) {
    const column=E.column(d,i);
    assert.equal(column[0].top,0);
    assert.equal(column.find(l=>l.rock!==-1).rock,d.rock[i]);
    assert.equal(column.at(-1).top,d.silt[i]+d.cover[i]);
    if(d.cave[i]) assert.equal(d.rock[i],4);
    if([1,2].includes(d.water[i])) {
      assert.equal(d.food[i]+d.cost[i]+d.timber[i]+d.stock[i],0);
    }
    if(d.mineral[i]) assert.ok(d.stock[i]>0);
  }
});

test('candidates have food, construction material and water, with no double allocation of land',()=>{
  assert.ok(t.sites.length>10);
  const claimed=new Set();
  for(const site of t.sites) {
    const {cell,source,catchment:a}=site;
    assert.ok(d.water[source]>=2 && d.fresh[cell]<=2 && d.flood[cell]<=60);
    assert.ok(a.food>=360 && a.wood+a.stone>=600);
    assert.equal(a.food,a.land.reduce((sum,i)=>sum+d.food[i],0));
    for(const i of a.land) {
      assert.ok(!claimed.has(i));
      claimed.add(i);
    }
  }
});

test('paths are contiguous, include crossings and have reproducible walking costs',()=>{
  assert.ok(t.routes.length>5 && t.routes.some(r=>r.crossings.length));
  for(const r of t.routes) {
    const time=r.path.slice(1).reduce((sum,j,k)=>{
      const i=r.path[k];
      assert.ok(Math.abs(i%400-j%400)<=1 && Math.abs((i/400|0)-(j/400|0))<=1);
      assert.ok(d.cost[i]>0 && d.cost[j]>0);
      return sum+T.step(d,i,j);
    },0);
    assert.equal(time,r.minutes);
  }
});

test('snapshot survives reload and is independent of later runs',()=>{
  const text=T.serialize(t), pristine=T.load(text);
  assert.equal(T.serialize(pristine),text);
  assert.throws(()=>pristine.sites.push(null),TypeError);
  assert.throws(()=>{pristine.data.stock[3]=12;},TypeError);
  assert.throws(()=>{pristine.routes[0].path[0]=0;},TypeError);
  assert.equal(T.serialize(T.build(P.create(5062),{...center,lat:center.lat+1e-13})),text);
  const broken=JSON.parse(text);
  broken.data.flow[0]++;
  assert.throws(()=>T.validate(broken),/Flow mismatch/);
  assert.throws(()=>T.build(world,{lat:91,lon:0}),/Invalid territory center/);
});

test('open sea is not assigned a fictional starting population',()=>{
  const sea=T.build(world,world.sites().get(0));
  assert.equal(sea.sites.length,0);
  assert.equal(sea.start,null);
  assert.equal(T.validate(sea).ready,false);
});

test('contrasting territories retain climate and resource differences',()=>{
  const dry=T.build(world,world.sites().get(9));
  const sum=a=>a.reduce((x,y)=>x+y,0);
  assert.ok(sum(d.rain)>sum(dry.data.rain)*2);
  assert.ok(sum(d.timber)>sum(dry.data.timber));
  assert.notEqual(dry.id,t.id);
  assert.notDeepEqual(dry.routes,t.routes);
});
