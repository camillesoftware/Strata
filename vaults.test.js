'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const F=require('./families');
const Vaults=require('./vaults');

function resident(id,fields={}) {
  return {id,name:id,born:985,site:'market9',job:'Archivist',talent:{craft:95,travel:99},efficiency:1,parents:[],...fields};
}
function fixture() {
  const s={realm:{},year:999,life:{history:31,dead:{},log:[]},
    people:[resident('mage6',{level:83,born:958}),resident('scholar')],
    markets:[{id:'market9',name:'Oakford',construction:0,rations:20,stock:{boards:24,food:50}}],
    villages:{market9:{blocks:[{id:'store9',kind:'Storehouse',condition:70}]}}};
  assert.ok(F.roll(s,'vault ambition',s.people[0].id)<.21);
  Vaults.open(s);
  return s;
}
function advance(s,year) {
  while(s.year<year) {
    s.year++;s.markets[0].construction=0;
    for(const p of s.people) p.efficiency=1;
    Vaults.year({},s);Vaults.check(s);
  }
  return s;
}
function die(s,id) {
  const [p]=s.people.splice(s.people.findIndex(p=>p.id===id),1);
  s.life.dead[id]={...p,died:s.year+1};
}

test('a vault stays under its founding home in a ward when the occupants change',()=>{
  const s=fixture(),plan=s.villages.market9;
  const home={id:'ward-home-2',kind:'Home',house:'Mage',condition:87};
  Object.assign(plan,{form:'row',site:'market9',blocks:[],wards:[
    {site:'ward0',blocks:[]},
    {site:'ward1',blocks:[{id:'ward-home-1',kind:'Home',house:'Other',condition:100},home]}]});
  advance(s,1000);
  assert.equal(s.vaults.sites.length,0);
  s.people[0].house='Mage';
  advance(s,1001);
  const [v]=s.vaults.sites;
  assert.equal(v.building,home.id);
  assert.equal(v.house,'Mage');
  home.house='New family';
  Vaults.check(s);
  plan.wards[1].blocks.pop();
  assert.throws(()=>Vaults.check(s),/Invalid vault/);
});

test('a founder pays for a connected underground plan and leaves a single sealed artifact',()=>{
  const s=fixture(),m=s.markets[0];
  advance(s,1000);
  const [v]=s.vaults.sites;
  assert.equal(v.building,'store9');
  assert.equal(v.stonework,3);
  assert.equal(m.construction,3);
  assert.ok(s.people[0].efficiency<1);
  const rest=m.stock.boards;m.stock.boards=0;
  advance(s,1001);
  assert.equal(v.stonework,3);
  assert.equal(s.vaults.artifacts.length,0);
  m.stock.boards=rest;
  const resumed=JSON.parse(JSON.stringify(s));
  advance(s,1010);advance(resumed,1010);
  assert.deepEqual(resumed,s);
  assert.equal(s.vaults.artifacts.length,1);
  assert.equal(s.vaults.artifacts[0].owner,null);
  assert.equal(24-m.stock.boards,v.rooms.length);
  const {dist,path}=Vaults.routes(v);
  assert.ok(dist.every(Number.isFinite));
  assert.equal(path[0],0);assert.equal(path.at(-1),v.chamber);
  assert.equal(Math.max(...dist),dist[v.chamber]);
  for(const [a,b] of v.links) {
    const x=v.rooms[a],y=v.rooms[b];
    assert.equal(Math.abs(x.x-y.x)/14+Math.abs(x.y-y.y)/12,1);
    assert.ok(x.built<=y.built);
  }
});

test('an interrupted excavation survives with a plan and no relic',()=>{
  const s=advance(fixture(),1000);
  die(s,'mage6');advance(s,1020);
  assert.equal(s.vaults.sites[0].abandoned,1001);
  assert.equal(s.vaults.artifacts.length,0);
  assert.equal(s.markets[0].stock.boards,21);
  assert.ok(s.life.log.some(e=>e.kind==='forsaken'));
});

test('blocked rooms require a real repair before recovery, inheritance and return',()=>{
  const s=advance(fixture(),1010),[v]=s.vaults.sites,[a]=s.vaults.artifacts;
  die(s,'mage6');
  v.rooms[0].blocked=1010;
  assert.equal(Vaults.routes(v).path.length,0);
  const timber=s.markets[0].stock.boards;
  advance(s,1015);
  assert.ok(v.repairs.some(r=>r.room===0));
  assert.equal(s.markets[0].stock.boards,timber-2);
  assert.equal(a.owner,null);
  advance(s,1019);
  assert.equal(a.owner,'scholar');
  assert.ok(s.people[0].efficiency>1);
  s.people.push(resident('child',{born:1001,parents:['scholar']}));
  die(s,'scholar');advance(s,1020);
  assert.equal(a.owner,'child');
  die(s,'child');advance(s,1021);
  assert.equal(a.owner,null);
  assert.deepEqual(a.history.map(e=>e.kind),['entombed','recovered','bequest','returned']);
  assert.equal(s.vaults.artifacts.length,1);
});

test('untrusted saves cannot duplicate the relic or substitute an unrecorded bearer',()=>{
  const s=advance(fixture(),1006);
  assert.throws(()=>Vaults.check({...s,vaults:{version:2}}),/version/);
  s.vaults.artifacts.push(structuredClone(s.vaults.artifacts[0]));
  assert.throws(()=>Vaults.check(s),/duplicate/);
  s.vaults.artifacts.pop();
  s.vaults.artifacts[0].owner='scholar';
  assert.throws(()=>Vaults.check(s),/bearer mismatch/);
  s.vaults.artifacts[0].owner=null;
  s.vaults.sites[0].links=[];
  assert.throws(()=>Vaults.check(s),/Invalid vault/);
});

test('legacy and low-magic scenarios do not manufacture historical dungeons',()=>{
  const s=fixture();delete s.realm;delete s.vaults;
  Vaults.open(s);advance(s,1003);
  assert.equal(s.vaults,undefined);
  s.realm={};s.people[0].level=60;
  advance(s,1016);
  assert.equal(s.vaults.sites.length,0);
});
