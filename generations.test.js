'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const G=require('./generations'),E=require('./economy'),V=require('./village');
const c=require('./country').prepare(require('./edrin-rift.json'),require('./edrin-villages-25.json'));
const run=(s,n)=>{while(n-->0){G.year(c,s);G.check(c,s);}return s;};
const digest=s=>require('node:crypto').createHash('sha256').update(JSON.stringify(s)).digest('hex');

test('settings validate atomically, and only future events can be queued',()=>{
  const s=G.start(c);
  G.configure(s,{history:50,weather:100,decline:100,floor:10,dues:10});
  assert.equal(s.life.history,50);
  assert.equal(s.life.dues,10);
  assert.throws(()=>G.configure(s,{weather:8,floor:101}),/Invalid setting/);
  assert.equal(s.life.weather,100);
  for(const invalid of [{unknown:1},{history:-1},{decline:0},{dues:101}])
    assert.throws(()=>G.configure(s,invalid),/Invalid setting/);
  const site=s.markets[0].id;
  G.schedule(s,{kind:'crop',year:27,site});
  for(const e of [{kind:'crop',year:25,site},{kind:'bad',year:27},{kind:'source',year:27,strength:10},
    {kind:'crop',year:27,site:'nonexistent'},{kind:'drought',year:27,strength:-1},{kind:'plague',year:27,strength:5,sex:'X'}])
    assert.throws(()=>G.schedule(s,e),/Check event/);
  assert.equal(s.life.schedule.length,1);
  run(s,1);
  assert.throws(()=>G.configure(s,{history:8}),/fresh start/);
  assert.equal(s.markets[0].crop,false);
  run(s,1);
  assert.equal(s.markets[0].crop,true);
  for(const patch of [{format:'invalid'},{seed:0},{country:'invalid'},{month:1},{year:10},{markets:[]}])
    assert.throws(()=>G.check(c,{...s,...patch}),/Incompatible/);
});

test('a JSON branch preserves weather, cargo, cash, people, paths and future causes exactly',()=>{
  const s=G.start(c);
  G.schedule(s,{kind:'drought',year:30,strength:90});
  run(s,3);
  const before=digest(s),copy=JSON.parse(JSON.stringify(s)),branch=structuredClone(s);
  assert.ok(copy.cargo.length);
  G.schedule(branch,{kind:'plague',year:29,sex:'M',strength:65});
  run(branch,1);
  assert.equal(digest(s),before);
  const deaths=Object.values(branch.life.dead).filter(p=>p.cause==='plague');
  assert.ok(deaths.length>200&&deaths.every(p=>p.sex==='M'));
  run(s,2);run(copy,2);
  assert.equal(digest(copy),digest(s));
  assert.ok(s.life.series.at(-1).hunger>0);
  assert.ok(branch.life.series.at(-1).men<s.life.series.at(-2).men*.55);
});

test('same land, independent draws for history and climate',()=>{
  const a=run(G.start(c),1),b=run(G.start(c,{history:200}),1),d=run(G.start(c,{weather:440}),1);
  assert.equal(a.country,b.country);
  const weather=s=>s.markets.map(m=>m.weather);
  const talent=s=>s.people.map(p=>p.talent);
  assert.deepEqual(weather(a),weather(b));assert.notDeepEqual(weather(a),weather(d));
  assert.deepEqual(talent(a),talent(d));assert.notDeepEqual(talent(a),talent(b));
});

test('a generation of households, goods, workshop sites and finite ore reconciles',()=>{
  const s=G.start(c);
  let ore=Object.values(s.mines).reduce((a,b)=>a+b,0),previous=s.people.length;
  let recycled=0;
  for(let j=0;j<22;j++) {
    const r=G.year(c,s);
    G.check(c,s);
    assert.equal(r.population,previous+r.births-r.deaths);previous=r.population;
    assert.equal(r.women+r.men,previous);
    assert.equal(r.ages.flat().reduce((a,b)=>a+b,0),previous);
    assert.equal(Object.values(r.jobs).reduce((a,b)=>a+b,0),previous);
    assert.equal(s.markets.reduce((n,m)=>n+(m.dividend||0),0),0);
    ore-=r.mined;recycled+=r.recycled;
    assert.equal(ore,Object.values(s.mines).reduce((a,b)=>a+b,0));
    E.check(s);
  }
  assert.ok(recycled>0);
  assert.ok(s.people.some(p=>p.job==='Elder'));
  assert.ok(s.people.some(p=>p.born>26&&p.job!=='Child'));
  assert.ok(s.life.log.some(e=>e.kind==='move'&&e.from!==e.site));
  assert.ok(s.life.log.some(e=>e.kind==='built'));
  for(const m of s.markets) {
    const v=s.villages[m.id],cells=v.blocks.flatMap(V.footprint);
    assert.equal(cells.length,new Set(cells).size);
    const ways=new Set(Object.values(v.ways).flatMap(q=>[q.a,q.b]));
    assert.ok(!cells.some(i=>ways.has(i)));
    for(const b of v.blocks.filter(b=>b.occupied)) assert.ok(ways.has(b.door));
    for(const w of m.work.filter(w=>G.shops[w.job])) assert.ok(v.blocks.some(b=>b.id===w.building&&b.trade===w.job));
  }
});

test('scarce creatures cap new training while a local source and relic survive a maker',()=>{
  const s=G.start(c,{decline:1,floor:0});
  const maker=s.people.find(p=>p.talent.magic>=94&&p.talent.craft>=92&&26-p.born>=18&&26-p.born<45);
  assert.ok(maker);
  const site=maker.site,m=E.market(s,site);
  G.schedule(s,{kind:'source',site,year:27,strength:100});
  run(s,2);
  assert.equal(s.life.density,0);
  assert.ok(s.people.every(p=>p.site===site||!(p.level>4)));
  maker.level=74;m.stock.boards=20;m.stock.tools=10;
  run(s,1);
  const seal=s.life.artifacts.find(a=>a.creator===maker.id);
  assert.ok(seal&&m.ward);
  G.schedule(s,{kind:'plague',site,year:29,strength:100,sex:maker.sex});
  run(s,1);
  assert.equal(s.life.dead[maker.id].died,29);
  assert.equal(m.relic,seal.id);
  assert.equal(s.life.artifacts.filter(a=>a.id===seal.id).length,1);
});

test('empty villages retain their buildings and do not trade or consume',()=>{
  const s=G.start(c);
  G.schedule(s,{kind:'plague',year:26,strength:100});
  run(s,2);
  assert.equal(s.people.length,0);
  assert.equal(s.cargo.length,0);
  assert.equal(s.life.series.at(-1).eaten,0);
  assert.ok(s.markets.every(m=>!m.n&&s.villages[m.id].blocks.every(b=>!b.occupied)));
});
test('an iron-poor boreal country uses local food and stone tools without minting ore',()=>{
  const world=require('./planet').create(5030);
  const land=require('./territory').build(world,world.sites().get(5));
  const region=require('./country').prepare(land,require('./settlement').run(land,25).at(-1));
  const s=G.start(region,{history:5030});
  assert.ok(region.settlements.every(p=>!p.mines.length));
  for(let i=0;i<4;i++) {
    const row=G.year(region,s);
    G.check(region,s);
    assert.equal(row.recycled+row.mined,0);
    assert.ok(row.jobs.Fisher>0&&row.jobs.Forager>0&&row.jobs.Stoneworker>0);
    assert.ok(s.markets.every(m=>m.stoneTools&&!m.stock.ore&&!m.stock.iron));
  }
  const work=s.markets.flatMap(m=>m.work);
  assert.ok(work.some(w=>w.job==='Stoneworker'&&w.qty>0&&w.inputs.pine>0));
  assert.ok(work.some(w=>w.job==='Fisher'&&w.qty>0));
  assert.ok(work.some(w=>w.job==='Forager'&&w.qty>0));
});
test('depleted mines allow stone pairs through existing smithies without recovery as metal',()=>{
  const s=G.start(c);
  for(const k of Object.keys(s.mines)) s.mines[k]=0;
  for(const m of s.markets) m.stock.tools=0;
  let made=0,sent=0,used=0;
  for(let j=0;j<5;j++) {
    const r=G.year(c,s);
    G.check(c,s);
    assert.equal(s.life.depleted,26);
    assert.equal(r.recycled+r.mined,0);
    for(const m of s.markets) {
      assert.equal(m.stock.iron+m.stock.ore,0);
      assert.equal(m.stock.tools,m.pairs);
      assert.ok(m.inUse.every(n=>n===0));
      made+=m.log.made.tools;
      used+=m.log.used.tools;
    }
    for(const a of s.cargo.filter(a=>a.g==='tools')) {
      assert.equal(a.pairs,a.qty);
      sent+=a.qty;
    }
  }
  assert.ok(made>0&&sent>0&&used>0);
});
