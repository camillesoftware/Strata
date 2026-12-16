'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const L=require('./livelihood'),G=require('./generations'),F=require('./families');
const c=require('./country').prepare(require('./edrin-rift.json'),require('./edrin-villages-25.json'));

function budget(sold,made,hunger=0) {
  const m={id:'v',name:'Vale',civic:{tier:0},stock:{food:240,iron:2,boards:3},cash:3000,
    school:{pupils:[]},year:{hunger,receipts:{tools:sold*20},output:{tools:made},shipped:{tools:sold}}};
  const people=Array.from({length:60},(_,id)=>({id:String(id),born:0,site:'v',job:'Farmer'}));
  const s={markets:[m],year:32,people,realm:{private:0},life:{log:[]}};
  L.plan({settlements:[{food:65}]},s,F.groups(s));
  return {s,m,b:m.foodPlan};
}
test('local sales finance extra teaching without displacing the food reserve',()=>{
  const farm=budget(0,0).b,smith=budget(200,200).b;
  assert.equal(farm.required,smith.required);
  assert.equal(farm.specialists,smith.specialists);
  assert.equal(farm.learners,7);
  assert.equal(smith.learners,14);
  assert.equal(budget(0,200).b.learners,farm.learners);
  assert.equal(budget(200,0).b.learners,farm.learners);
  assert.equal(budget(200,200,100).b.learners,0);
});
test('funded instruction consumes stock and transfers fees only when stock is available',()=>{
  const {s,m,b}=budget(200,200),teacher={purse:0};
  assert.ok(L.pay(s,m,teacher,'Toolsmith',true));
  assert.deepEqual(b.used,{food:5,iron:2,boards:1});
  assert.equal(m.stock.iron,0);
  assert.equal(teacher.purse,s.realm.private);
  assert.equal(m.cash+teacher.purse,3000);
  assert.equal(teacher.purse,18);
  const snapshot=JSON.stringify(s);
  assert.equal(L.pay(s,m,teacher,'Toolsmith',true),false);
  assert.equal(JSON.stringify(s),snapshot);
});
test('rare crop expertise needs seed, a local outlet and an apt grower',()=>{
  const {s,m}=budget(0,0);
  function learn(crop,trade,craft) {
    m.crop=crop;m.trades=trade?['Apothecary']:[];
    const p={id:'a',site:'v',job:'Farmer',study:'Farmer',skills:{Farmer:66},practiceMonths:12,
      training:{Farmer:{months:72,taught:36,teacher:'b'}},talent:{craft}};
    L.finish(s,new Map([['v',[p]]]));
    return p.training.Farmer.field;
  }
  assert.equal(learn(false,true,90),'seed selection');
  assert.equal(learn(true,false,90),'seed selection');
  assert.equal(learn(true,true,40),'seed selection');
  assert.equal(learn(true,true,90),'medicinal plants');
});
test('a city needs supervised work, material and two productive trials for a master',()=>{
  const {s,m}=budget(200,200);
  m.civic.tier=2;
  for(let i=60;i<100;i++) s.people.push({id:String(i),site:'v',born:1});
  const [p,t]=s.people;
  const h={months:84,taught:23,teacher:t.id,passes:0};
  Object.assign(p,{job:'Toolsmith',study:'Toolsmith',training:{Toolsmith:h},skills:{Toolsmith:72},efficiency:1,gain:0});
  Object.assign(t,{job:'Elder',purse:0,skills:{Toolsmith:65},efficiency:1});
  const locals=F.groups(s);
  function step(n) {
    s.year++;m.stock.iron=2;m.stock.boards=2;
    delete m.foodPlan.candidate;m.foodPlan.places=0;
    L.prepare(s,locals,{dist:[[0]]});p.practiceMonths=n;
    L.finish(s,locals);
  }
  step(12);assert.equal(h.passes,0);
  h.taught=24;step(0);assert.equal(h.passes,0);assert.equal(t.purse,18);
  step(8);assert.equal(h.passes,1);assert.equal(p.mastery,undefined);
  step(12);assert.equal(h.passes,2);assert.equal(p.mastery.examiner,t.id);assert.equal(p.skills.Toolsmith,80);
  step(12);assert.equal(s.life.log.filter(e=>e.kind==='mastery').length,1);
});
test('an actual harvest shock suspends training, and the next harvest permits recovery',()=>{
  const s=G.start(c);G.enable(s);
  while(s.year<39) G.year(c,s);
  const other=JSON.parse(JSON.stringify(s));
  G.schedule(other,{kind:'drought',year:40,strength:90});
  const annual=q=>{const r=G.year(c,q);G.check(c,q);return r;};
  assert.ok(annual(other).hunger>annual(s).hunger);
  const a=annual(s),b=annual(other);
  assert.ok(b.producers/b.workers>a.producers/a.workers);
  assert.equal(b.used,0);assert.ok(a.used>0);
  assert.ok(annual(other).used>0);
});
test('public offices and charters persist through replay, fake masters and duplicate coins fail',()=>{
  const s=G.start(c);G.enable(s);
  while(s.year<47) G.year(c,s);
  G.check(c,s);
  const other=JSON.parse(JSON.stringify(s));
  assert.ok(s.realm.crowns.length);
  assert.ok(s.markets.some(m=>m.civic.tax>0));
  assert.ok(s.markets.some(m=>m.school.posts.Priest));
  G.year(c,s);G.year(c,other);G.check(c,other);
  assert.ok(JSON.stringify(s)===JSON.stringify(other));
  const p=s.people.find(q=>!q.mastery);
  p.purse++;assert.throws(()=>G.check(c,s),/savings/);p.purse--;
  p.skills.Weaver=90;
  assert.throws(()=>G.check(c,s),/Unproven mastery/);
});
