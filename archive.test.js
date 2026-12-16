'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const A=require('./archive');
function sample() {
  const s={realm:{},life:{history:3,log:[],dead:{}},year:25,month:0,serial:0,arrivals:[],
    markets:[],people:[],villages:{}};
  for(const site of ['town','port','hill']) {
    s.markets.push({id:site,stock:{cloth:2,boards:4},log:{used:{}}});
    s.people.push({site,id:site+'-writer',born:0,job:'Archivist',skills:{Archivist:80},untreated:0});
    s.villages[site]={blocks:[{id:site+'-hall',kind:'Council hall',material:'Stone',occupied:true,condition:100}]};
  }
  s.people.push({site:'town',id:'courier',born:1,job:'Carrier',skills:{Carrier:80}});
  return s;
}
function advance(s,events=[],arrivals=[]) {
  const start=s.life.log.length;
  s.year++;s.month+=12;
  s.arrivals=arrivals.map(a=>({from:'town',to:'port',path:['road'],carrier:'courier',sent:s.month-1,due:s.month,
    id:++s.serial,qty:1,...a}));
  for(const e of events) s.life.log.push({year:s.year,site:'town',...(typeof e==='string'?{kind:e}:e)});
  A.finish(s,start);A.check(s);
}

test('no retroactive, future or hidden knowledge enters a local register',()=>{
  const s=sample();
  s.life.log.push({site:'town',year:25,kind:'charter'});
  A.open(s);A.open(s);
  assert.equal(s.archive.offset,1);
  assert.equal(s.archive.finished,25);
  advance(s,['crown','vault','source','forsaken','cleared','estate',
    {kind:'crown',year:30},{kind:'crown',site:null}]);
  const [original]=A.local(s,'town');
  assert.equal(original.event,1);
  assert.equal(original.author,'town-writer');
  assert.equal(original.medium,'Cloth-bound register');
  assert.equal(original.copied,null);
  assert.equal(s.archive.originals,1);
  assert.deepEqual(A.local(s,'port'),[]);
  original.condition=0;
  assert.ok(A.local(s,'town')[0].condition>0);
  assert.throws(()=>A.check({...s,archive:{...s.archive,version:2}}),/Invalid archive/);
});

test('only an actual later shipment can carry an original, with provenance and no instant relay',()=>{
  const s=sample();A.open(s);
  s.people.push({site:'port',id:'relay',born:1,job:'Carrier',skills:{}});
  advance(s,['crown'],[{}]);
  assert.equal(A.local(s,'port').length,0);
  advance(s,[],[{path:[]},{sent:1},{carrier:'unknown'}]);
  assert.equal(s.archive.copies,0);
  advance(s,[],[{}, {}, {from:'port',to:'hill',carrier:'relay'}]);
  assert.equal(s.archive.copies,1);
  const [copy]=A.local(s,'port');
  assert.equal(copy.author,'town-writer');assert.equal(copy.written,26);
  assert.equal(copy.copiedBy,'port-writer');assert.equal(copy.copied,28);
  assert.equal(copy.held,'port');assert.equal(copy.building,'port-hall');
  assert.equal(copy.carrier,'courier');assert.equal(copy.shipment,5);
  assert.equal(copy.from,'town');
  assert.equal(A.local(s,'hill').length,0);
  const broken=structuredClone(s);broken.archive.books.port[0].shipment=999;
  assert.throws(()=>A.check(broken),/Invalid record provenance/);
  s.villages.town.blocks[0].condition=0;
  for(let i=0;i<9;i++) advance(s,[],[{from:'port',to:'hill',carrier:'relay'}]);
  assert.equal(A.local(s,'town').length,0);
  assert.equal(A.local(s,'port').length,1);
  assert.equal(A.local(s,'hill').length,0);
  assert.equal(s.archive.lost,1);
});

test('records require an established local author, serviceable building and material access',()=>{
  const s=sample();A.open(s);
  s.markets[0].stock={};s.villages.port.blocks[0].condition=10;
  const old=JSON.stringify(s.markets);
  advance(s,['crown',{kind:'charter',site:'port'},{kind:'move',site:'hill',from:'port',person:'hill-writer'},
    {kind:'charter',site:'hill'}]);
  assert.equal(s.archive.originals,0);
  assert.equal(JSON.stringify(s.markets),old);
  s.markets[0].stock.boards=1;
  advance(s,['charter']);
  assert.equal(A.local(s,'town')[0].medium,'Wood tablet');
  assert.equal(s.markets[0].stock.boards,1);
});

test('shelf space stays bounded, and year-end replay preserves every source',()=>{
  const s=sample();A.open(s);
  s.villages.town.blocks[0].kind='Storehouse';
  const events=['successor','crown','charter'];
  for(let i=0;i<22;i++) advance(s,events,[{}]);
  assert.equal(A.local(s,'town').length,10);
  assert.ok(s.archive.lost>0);
  const old=JSON.stringify(s.archive),copy=JSON.parse(JSON.stringify(s));
  A.finish(s,0);
  assert.equal(JSON.stringify(s.archive),old);
  for(let i=0;i<10;i++) {advance(s,events,[{}]);advance(copy,events,[{}]);}
  assert.deepEqual(copy.archive,s.archive);
  assert.ok(A.local(s,'port').length<=36);
  const broken=structuredClone(s);broken.life.log[broken.archive.books.town[0].event].kind='vault';
  assert.throws(()=>A.check(broken),/Invalid local record/);
});

test('read only surviving entries held by the chosen date, without revising history',()=>{
  const s=sample();A.open(s);
  advance(s,[{kind:'city',population:175},'vault']);
  advance(s,[],[{}]);
  const before=JSON.stringify(s);
  assert.deepEqual(A.pages(s,'port',{through:26}),[]);
  assert.deepEqual(A.pages(s,'port',{building:'town-hall'}),[]);
  assert.deepEqual(A.pages(s,'hill'),[]);
  const [original]=A.pages(s,'town',{through:26});
  const [copy]=A.pages(s,'port',{through:27,building:'port-hall'});
  assert.match(copy.text,/175 residents/);
  assert.equal(copy.text,original.text);
  assert.equal(copy.written,26);assert.equal(copy.copied,27);
  assert.equal(copy.carrier,'courier');assert.equal(copy.shipment,1);
  assert.equal(JSON.stringify(s),before);
  s.archive.books.town[0].condition=0;
  assert.deepEqual(A.pages(s,'town'),[]);
  assert.deepEqual(A.pages(s,'port'),[copy]);
  s.life.log[0].kind='vault';
  assert.deepEqual(A.pages(s,'port'),[]);
});

test('a damaged copy hides subjects independently of its source and keeps the surviving attribution',()=>{
  const s=sample();A.open(s);
  s.people[2].name='Ira';
  advance(s,[{kind:'crown',person:'hill-writer',name:'Island Crown',reason:'charter'}]);
  advance(s,[],[{}]);
  const r=s.archive.books.port[0];
  r.condition=25;
  assert.match(A.pages(s,'port')[0].text,/Ira/);
  r.condition=24;
  const [fragment]=A.pages(s,'port');
  assert.equal(fragment.damaged,true);
  assert.doesNotMatch(JSON.stringify(fragment),/Island Crown|Ira|hill-writer|charter/);
  assert.deepEqual(fragment.participants,[]);
  assert.equal(fragment.author,'town-writer');
  assert.match(A.pages(s,'town')[0].text,/Island Crown/);
});

test('illustrations follow a specific surviving source across dated shipments',()=>{
  const art=require('./archive-art');
  const s=sample();A.open(s);
  advance(s,['charter','charter']);
  advance(s,[],[{}]);
  const before=JSON.stringify(s);
  assert.equal(A.book(s,'port',{through:26}).length,0);
  assert.equal(A.book(s,'town',{through:26}).flatMap(p=>p.related).length,0);
  const [copy]=A.book(s,'port');
  assert.equal(copy.related.length,1);
  assert.equal(copy.related[0].held,'town');
  assert.equal(copy.related[0].copied,null);
  assert.equal(A.book(s,'town').flatMap(p=>p.related).length,1);
  const view=art.paint(copy,'book');
  assert.match(view,/Sealed scroll emblem/);
  assert.equal(view,art.paint(A.book(JSON.parse(before),'port')[0],'book'));
  assert.equal(JSON.stringify(s),before);
  const original=s.archive.books.town.find(r=>r.event===s.archive.books.port[0].event);
  original.condition=24;
  const damaged=A.book(s,'town').find(p=>p.damaged);
  assert.equal(damaged.kind,null);
  assert.deepEqual(damaged.related,[]);
  assert.equal(art.paint(damaged,'relief'),'');
  assert.equal(A.book(s,'port')[0].related.length,0);
  original.condition=0;
  assert.equal(A.book(s,'port')[0].related.length,0);
  assert.equal(art.paint(A.book(s,'port')[0],'book'),view);
  s.life.log[original.event].kind='vault';
  assert.deepEqual(A.book(s,'port'),[]);
});

test('a local frame endures across nearby workshops and a copy carries its source motif',()=>{
  const art=require('./archive-art');
  const page={kind:'public',site:'cell-1',held:'cell-1',written:29,copied:null,condition:90,
    related:[{held:'cell-80',copied:50,condition:88}]};
  const first=art.design(page),next=art.design({...page,held:'cell-12',written:37});
  assert.deepEqual(first.local,next.local);
  assert.notEqual(art.design({...page,written:90}).local.trim,first.local.trim);
  const copy=art.design(page,0);
  assert.notEqual(copy.local.frame,first.local.frame);
  assert.equal(copy.source.motif,first.source.motif);
  assert.equal(new Set(['book','panel','relief'].map(m=>art.paint(page,m))).size,3);
  assert.equal(art.paint({...page,kind:'vault'},'panel'),'');
  assert.equal(art.paint({...page,condition:20},'book'),'');
  assert.equal(art.paint({...page,related:[{condition:12}]},'panel',0),'');
});
