'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const S=require('./schools'),V=require('./village'),F=require('./families');
const c=require('./country').prepare(require('./edrin-rift.json'),require('./edrin-villages-25.json'));
function setup(legacy=false) {
  const s=require('./generations').start(c);
  if(legacy) s.year=26;
  require('./society').open(s);
  S.open(s);
  for(const m of s.markets) m.foodPlan={specialists:8,learners:2};
  return s;
}
function advance(s) {
  const locals=F.groups(s),net=require('./economy').network(c,s,{});
  const food=()=>s.markets.reduce((n,m)=>n+m.stock.food,0);
  const start=food(),paid=s.schools.fees,balances=s.realm.private;
  s.year++;
  S.prepare(c,s,net,locals);
  for(const m of s.markets) {
    const available=[];
    for(const p of locals.get(m.id)) {
      const age=s.year-p.born;
      if(age>=15&&age<66) available.push(p);
      else p.job=age<15?'Child':'Elder';
    }
    S.staff(s,m,available,(s,m,p,j)=>{p.job=j;});
    for(const p of available) p.job='Farmer';
  }
  S.check(s);
  assert.equal(start-food(),s.markets.reduce((n,m)=>n+m.school.food,0));
  assert.equal(s.schools.fees-paid,s.realm.private-balances);
  assert.equal(s.people.reduce((n,p)=>n+p.purse,0),s.realm.private);
  assert.equal(s.markets.reduce((n,m)=>n+m.cash,0)+s.realm.private,s.money);
}
test('qualified arrivals serve regional parishes and tuition transfers real food and coins',()=>{
  const s=setup();
  advance(s);
  assert.equal(s.schools.first,26);
  assert.ok(s.schools.arrivals>0&&s.schools.arrivals<=10);
  const priests=s.people.filter(p=>p.job==='Priest'),scholars=s.people.filter(p=>p.job==='Scholar');
  assert.equal(priests.length,Math.round(s.people.length/420));
  assert.equal(scholars.length,Math.round(s.people.length/1900));
  assert.ok(s.markets.some(m=>m.school.parish&&m.id!==m.school.parish));
  for(const p of [...priests,...scholars]) {
    assert.equal(p.education.prior,true);
    const m=s.markets.find(m=>m.id===p.site);
    assert.ok(V.blocks(s.villages[p.site]).some(b=>b.id===m.school.hosts[p.job]));
  }
  assert.ok(s.schools.years>0&&s.schools.fees>0);
  const notes=s.life.log.filter(e=>e.kind==='tuition');
  assert.equal(notes.length,s.schools.years);
  assert.ok(notes.every(e=>e.food>=2&&e.other&&e.payee===e.other));
  assert.ok(notes.some(e=>e.site!==e.host));
});
test('surplus gating prevents posts and lessons, then studies resume without free years',()=>{
  const s=setup();advance(s);
  const scholar=s.people.find(p=>p.education?.job==='Scholar'&&!p.education.prior);
  assert.ok(scholar);
  const paid=scholar.education.paid;
  for(const m of s.markets) m.foodPlan.learners=0;
  advance(s);
  assert.equal(scholar.education.years,1);
  assert.ok(s.markets.every(m=>!Object.keys(m.school.posts).length&&!m.school.pupils.length));
  for(const m of s.markets) {m.foodPlan.learners=2;m.foodPlan.specialists=3;}
  const balances=s.markets.map(m=>m.stock.food);
  for(const m of s.markets) m.stock.food=0;
  advance(s);
  assert.equal(scholar.education.paid,paid);
  for(const [i,m] of s.markets.entries()) {m.stock.food=balances[i];m.foodPlan.specialists=8;}
  const copy=JSON.parse(JSON.stringify(s));
  for(let i=0;i<7;i++) {advance(s);advance(copy);}
  assert.equal(scholar.education.qualified,s.year);
  assert.notEqual(scholar.job,'Scholar');
  assert.equal(s.life.log.filter(e=>e.kind==='tuition'&&e.person===scholar.id).length,8);
  assert.equal(JSON.stringify(copy),JSON.stringify(s));
});
test('a late start funds visiting instruction and requires four paid years before a seat can appoint an archivist',()=>{
  const s=setup(true),m=s.markets[0];
  const ruler=s.people.find(p=>p.site===m.id&&s.year-p.born>=25);
  assert.ok(ruler);
  m.civic.ruler=ruler.id;
  const hall=V.place(s.villages[m.id],null,s.year,'Council hall');
  Object.assign(hall,{public:true,active:true});
  for(let i=0;i<4;i++) {
    advance(s);
    assert.ok(!m.school.posts.Archivist);
  }
  assert.equal(s.schools.arrivals,0);
  const graduate=s.people.find(p=>p.site===m.id&&p.education?.job==='Archivist');
  assert.ok(graduate?.education.qualified);
  assert.notEqual(graduate.id,ruler.id);
  assert.ok(graduate.education.paid>=4*12);
  advance(s);
  assert.equal(m.school.posts.Archivist,graduate.id);
  graduate.education.years=2;
  assert.throws(()=>S.check(s),/Invalid study/);
});
test('a ruler cannot also occupy a school post, and calendar corruption is rejected',()=>{
  const s=setup();advance(s);
  const p=s.people.find(p=>p.job==='Priest'),m=s.markets.find(m=>m.id===p.site);
  m.civic.ruler=p.id;advance(s);
  assert.notEqual(p.job,'Priest');
  s.schools.version=2;
  assert.throws(()=>S.check(s),/Invalid school calendar/);
});

test('after losing every scholar, a guild can pay for outside instruction without an instant replacement',()=>{
  const s=setup();advance(s);
  for(const p of s.people) if(p.education?.job==='Scholar') delete p.education;
  advance(s);
  assert.ok(!s.people.some(p=>p.education?.job==='Scholar'));
  const candidate=s.people.find(p=>!p.education&&s.year-p.born>=15&&s.year-p.born<25&&
    p.talent.diplomacy>=60&&p.talent.craft>=60);
  const hall=V.place(s.villages[candidate.site],null,s.year,'Guildhall');
  Object.assign(hall,{public:true,active:true});
  advance(s);
  const lesson=s.life.log.find(e=>e.year===s.year&&e.kind==='tuition'&&e.job==='Scholar');
  assert.equal(lesson.host,candidate.site);
  assert.equal(lesson.other,null);
  assert.equal(lesson.fee,46);
  assert.equal(lesson.years,1);
  assert.ok(!s.people.some(p=>p.job==='Scholar'));
});
