'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const Farm=require('./farming'),G=require('./generations');
const land=require('./edrin-rift.json'),c=require('./country').forGenerations(land);
const data=(changes={},n=1)=>Object.fromEntries(Object.entries({
  temp:170,range:60,rain:1300,aquifer:80,fresh:1,soil:3,soilDepth:120,
  flood:0,slope:1,food:75,pasture:30,water:0,...changes
}).map(([k,v])=>[k,Array(n).fill(v)]));
const total=bin=>Object.values(bin).reduce((a,b)=>a+b,0);
test('depth, slope, summer, floodplain and moisture constrain productive uses',()=>{
  const cool=Farm.suitability(data({temp:70,rain:1640,soil:4}),0);
  assert.ok(cool.Oats>cool.Barley&&!cool.Wheat&&!cool.Millet);
  const dry=data({temp:250,rain:540,soil:2}),warm=Farm.suitability(dry,0);
  assert.ok(warm.Millet>warm.Wheat&&!warm.Oats&&!warm.Rye);
  assert.ok(Farm.weather(dry,0,'Millet',.35)>Farm.weather(dry,0,'Wheat',.35));
  assert.equal(Farm.weather(dry,0,'Beans',1),1);
  assert.ok(Farm.suitability(data({food:35}),0).Wheat<Farm.suitability(data(),0).Wheat);
  assert.deepEqual(Object.keys(Farm.suitability(data({soil:5,flood:80}),0)),['Dairy']);
  assert.equal(Farm.suitability(data({soilDepth:35}),0).Wheat,undefined);
  for(const bad of [{slope:42},{water:1},{water:2},{soil:0},{temp:-20}])
    assert.deepEqual(Farm.suitability(data(bad),0),{});
});
function demo(n,changes,staff) {
  const cells=Array.from({length:n},(_,i)=>i);
  const country={region:{width:10,data:data(changes,n),sites:[{id:'v',catchment:{land:cells}}]},
    settlements:[{cell:0}],allowed:cells.map(()=>1)};
  const m={id:'v',fieldShare:1,stock:{food:100},foodPlan:{producers:staff},weather:{factor:1},rations:staff};
  const people=Array.from({length:staff},(_,i)=>({id:'p'+i,house:'h'+i,job:'Farmer'}));
  const sow=year=>{Farm.plant(country,{year},m,people,0);return m.farm.fields[0];};
  return {m,sow,people,country};
}
test('crowding caps production, repeated cereals exhaust the soil and a fallow restores it',()=>{
  const {m,sow,people}=demo(1,{temp:70,pasture:0},4);
  const field=sow(26),first=field.base;
  assert.equal(field.workers.length,4);
  assert.equal(first,field.rate/2);
  people.reverse();
  assert.ok(sow(27).base<first);
  assert.equal(field.tenure.length,1);
  sow(28);
  const spent=field.fertility;
  assert.equal(sow(29).crop,'Fallow');
  assert.ok(field.fertility>spent);
  assert.deepEqual(m.farm.assign,{});
  people.forEach(q=>q.house='new');
  assert.equal(sow(30).tenure.at(-1).year,30);
});
test('surplus pays for gradual orchard establishment on suitable ground',()=>{
  const {sow,m}=demo(14,{soil:6,temp:190,rain:1620},14);
  m.stock.food=10;sow(26);
  const orchards=()=>Object.values(m.farm.fields).filter(h=>h.trees);
  assert.equal(orchards().length,0);
  m.stock.food=100;sow(27);
  assert.equal(orchards().length,1);
  const orchard=orchards()[0],young=orchard.base;
  for(let year=28;year<=31;year++) sow(year);
  assert.equal(orchard.crop,'Fruit');
  assert.ok(orchard.base>young*5);
  assert.equal(orchards().length,1);
});
test('food cargo carries actual produce and is received once, with integer losses',()=>{
  const market=(id,bins)=>({id,farm:{bins,eaten:{},lost:{},sold:{},received:{}},log:{used:{food:0},waste:{food:0}}});
  const a=market('a',{Oats:9,Rye:5}),b=market('b',{});
  const s={markets:[a,b],arrivals:[],cargo:[{g:'food',from:'a',to:'b',qty:8}]};
  Farm.settle(s);
  assert.deepEqual(s.cargo[0].contents,{Oats:5,Rye:3});
  assert.equal(total(a.farm.bins),6);assert.equal(total(b.farm.bins),0);
  s.arrivals=s.cargo;s.cargo=[];b.log.used.food=3;b.log.waste.food=1;
  Farm.settle(s);
  assert.deepEqual(b.farm.received,a.farm.sold);
  assert.equal(total(b.farm.bins),4);
});
test('local drought changes food supply on the same ground and save resumes deterministically',()=>{
  const s=G.start(c);G.enable(s);G.year(c,s);G.check(c,s);
  const cropLeaders=new Set(s.markets.map(m=>Object.keys(m.farm.made).sort((a,b)=>m.farm.made[b]-m.farm.made[a])[0]));
  assert.ok(cropLeaders.size>=4);
  const replay=JSON.parse(JSON.stringify(s)),dry=structuredClone(s);
  G.schedule(dry,{kind:'drought',site:s.markets[0].id,year:27,strength:90});
  for(const q of [s,replay,dry]) {G.year(c,q);G.check(c,q);}
  assert.deepEqual(replay.markets.map(m=>m.farm),s.markets.map(m=>m.farm));
  const a=s.markets[0],b=dry.markets[0];
  assert.ok(b.year.food<a.year.food*.6);
  assert.ok(b.year.hunger>a.year.hunger||b.year.imports>a.year.imports);
  a.farm.bins.Wheat=(a.farm.bins.Wheat||0)+1;
  assert.throws(()=>G.check(c,s),/farm accounts/);
});
test('older saves can resume with unlabeled stores and food already on the road',()=>{
  const s=G.start(c);G.enable(s);G.year(c,s);
  for(const m of s.markets) delete m.farm;
  for(const load of s.cargo) delete load.contents;
  G.check(c,s);G.year(c,s);G.check(c,s);
  assert.ok(s.markets.some(m=>m.farm.opening.Provisions>0));
});
