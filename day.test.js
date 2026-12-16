'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const Day=require('./day'),Village=require('./village');
const door=x=>72*10+x;
function plan(site,cell) {
  const building=(x,kind,fields={})=>({id:site+'-'+x,x:x-1,y:7,w:3,h:3,door:door(x),kind,condition:100,occupied:true,...fields});
  const ways=Object.fromEntries(Array.from({length:29},(_,i)=>[i,{a:door(i+1),b:door(i+2),wear:100}]));
  return {site,cell,regionWidth:400,metres:2,ways,gardens:[],blocks:[
    building(10,'Storehouse'),building(4,'Home',{house:site+'-A'}),building(15,'Home',{house:site+'-B'})],
    exits:[{kind:'Water',tile:door(2)},{kind:'Fields',tile:door(26)},{kind:'District',tile:door(29),to:site==='centre'?'ward':'centre'}]};
}
function fixture() {
  const centre=plan('centre',1023),ward=plan('ward',1024);
  centre.wards=[ward];ward.name='East ward';
  centre.blocks.push({x:19,y:7,w:3,h:3,id:'w1',kind:'Apothecary',trade:'Apothecary',door:door(20),condition:100,occupied:true});
  centre.exits.push({kind:'Road',tile:door(30),to:'other'});
  const people=['Farmer','Apothecary','Child','Carrier'].map((job,i)=>({
    id:'p'+i,name:'Resident '+i,job,site:'centre',born:job==='Child'?89:72,house:['centre-A','centre-B','ward-A','ward-B'][i]
  }));
  Object.assign(people[2],{mentor:'p1',study:'Apothecary'});
  return {people,year:101,villages:{centre},markets:[{id:'centre',work:[{person:'p1',building:'w1'}],sick:[]}],
    roads:{r:{from:'other',to:'centre'}},cargo:[{from:'centre',carrier:'p3',path:['r']}]};
}

test('without a storehouse, work uses actual facilities and never the first unrelated home',()=>{
  const s=fixture(),centre=s.villages.centre;
  for(const d of Village.plans(centre)) {
    d.form='row';d.focus=door(10);d.blocks.shift();
  }
  for(const p of ['p1','p2']) {
    const day=Day.schedule(s,'centre',p);
    assert.equal(Day.at(day,600).step.building,'w1');
    assert.ok(!day.steps.some(q=>q.building==='centre-4'||/storehouse/.test(q.label)));
  }
  assert.equal(Day.at(Day.schedule(s,'centre','p3'),500).step.tile,centre.focus);
  for(const [x,kind] of [[10,'Barn'],[24,'Granary']]) {
    centre.blocks.push({id:kind,x:x-1,y:7,w:3,h:3,door:door(x),kind,condition:90});
  }
  const farmer=Day.schedule(s,'centre','p0');
  assert.equal(Day.at(farmer,455).step.building,'Barn');
  assert.equal(Day.at(farmer,1010).step.building,'Granary');
  centre.blocks.find(b=>b.kind==='Barn').holding='centre-15';
  assert.ok(!Day.schedule(s,'centre','p0').steps.some(q=>q.building==='Barn'));
  centre.blocks=[];
  assert.equal(Day.schedule(s,'centre','p0'),null);
  assert.deepEqual(Day.residents(s,'centre'),[]);
});

test('farmers walk recorded lanes to the fields without advancing the simulation',()=>{
  const s=fixture(),before=JSON.stringify(s),day=Day.schedule(s,'centre','p0');
  assert.deepEqual(Day.residents(s,'centre').map(q=>q.id),['p0','p1']);
  assert.equal(day.person,'p0');assert.equal(day.site,'centre');
  assert.equal(Day.at(day,0).step.building,'centre-4');
  assert.equal(Day.at(day,500).step.gate,'Fields');
  assert.equal(Day.at(day,500).x,undefined);
  assert.equal(Day.at(day,1440).step.building,'centre-4');
  const steps=day.steps;
  for(const [i,q] of steps.entries()) {
    assert.ok(q.end>q.start);
    if(i>0) assert.equal(q.start,steps[i-1].end);
    if(q.kind!=='walk') continue;
    const pos=Day.at(day,(q.start+q.end)/2);
    assert.ok(pos.x>=1&&pos.x<=30.5&&pos.y===10.5);
    for(let j=1;j<q.tiles.length;j++) assert.equal(Math.abs(q.tiles[j]-q.tiles[j-1]),1);
  }
  assert.ok(!steps.some(q=>q.kind==='gap'));
  assert.equal(JSON.stringify(s),before);
});

test('apprentices reach the same workshop as their mentor through connected ward gates',()=>{
  const s=fixture();
  assert.deepEqual(Day.residents(s,'centre','ward').map(q=>q.id),['p2','p3']);
  const apprentice=Day.schedule(s,'centre','p2'),mentor=Day.schedule(s,'centre','p1');
  const cross=apprentice.steps.filter(q=>q.kind==='cross');
  assert.equal(cross.length,2);
  assert.equal(cross[0].duration,15);
  assert.equal(Day.at(apprentice,cross[0].start).x,undefined);
  for(const q of [apprentice,mentor]) assert.equal(Day.at(q,600).step.building,'w1');
  assert.match(Day.at(apprentice,600).step.label,/Resident 1/);
  assert.equal(Day.at(apprentice,1200).district,'ward');
  s.markets[0].sick.push('p1');
  assert.ok(Day.schedule(s,'centre','p1').steps.every(q=>q.building==='centre-15'));
  assert.ok(Day.schedule(s,'centre','p2').steps.every(q=>q.building==='ward-4'));
});

test('a loaded carrier follows the first road gate of the paid itinerary',()=>{
  const s=fixture(),q=Day.at(Day.schedule(s,'centre','p3'),720).step;
  assert.equal(q.kind,'outside');assert.equal(q.gate,'Road');assert.equal(q.to,'other');
  s.cargo=[];
  assert.equal(Day.at(Day.schedule(s,'centre','p3'),720).step.building,'centre-10');
});

test('no invented shortcuts across gardens, missing gates, missing residents or empty plans',()=>{
  const s=fixture();
  s.villages.centre.gardens.push({x:8,y:10,w:1,h:1});
  const day=Day.schedule(s,'centre','p0');
  assert.ok(day.steps.some(q=>q.kind==='gap'));
  assert.ok(day.steps.every(q=>!q.tiles?.includes(door(8))));
  s.villages.centre.wards[0].exits=[];
  assert.ok(Day.schedule(s,'centre','p2').steps.some(q=>q.kind==='gap'));
  assert.equal(Day.schedule(s,'centre','missing'),null);
  assert.equal(Day.schedule(s,'missing','p0'),null);
  assert.equal(Day.at(null,500),null);
  assert.deepEqual(Day.residents({},'none'),[]);
});

test('legacy markets without a dedicated workshop use storehouse doors and real lanes',()=>{
  const s=require('./edrin-market-24.json').state,m=s.markets[0];
  const q=Day.residents(s,m.id).find(p=>p.job==='Farmer');
  const day=Day.schedule(s,m.id,q.id);
  const plan=s.villages[m.id],walls=new Set([...plan.blocks,...plan.gardens].flatMap(Village.footprint));
  const walks=day.steps.filter(q=>q.kind==='walk');
  assert.ok(walks.length>0);
  assert.ok(walks.every(q=>q.tiles.every(tile=>!walls.has(tile))));
});
