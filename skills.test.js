'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const S=require('./skills');

function npc(id,job,age,fields={}) {
  return {id,job,born:27-age,site:'town',house:id,parents:[],experience:0,
    talent:{farm:50,travel:50,craft:50},untreated:0,...fields};
}
function town(...people) {
  const s={realm:{},life:{log:[]},people,year:27,month:12,cargo:[],
    markets:['town','port'].map(id=>({id,stress:0,sick:[],log:{used:{boards:0},sales:0,spent:0}}))};
  S.open(s);
  return s;
}
function work(s,workers) {
  for(let i=0;i<12;i++) {
    s.month++;
    for(const p of workers) {
      const m=s.markets.find(m=>m.id===p.site);
      S.practice(s,m,p,{job:p.job,qty:2});
      S.practice(s,m,p,{job:p.job,qty:5});
    }
  }
  S.finish(s);S.check(s);s.year++;
}

test('a child studies with a local parent without producing, carries knowledge to another town and survives a career change',()=>{
  const parent=npc('parent','Weaver',35),elder=npc('other','Elder',69);
  const child=npc('young','Child',11,{parents:[parent.id]});
  const distant=npc('afar','Weaver',52,{site:'port'});
  const s=town(parent,elder,distant,child);
  parent.skills.Weaver=65;elder.skills.Farmer=75;distant.skills.Weaver=95;
  for(let i=0;i<4;i++) {
    S.year(null,s);
    assert.equal(child.mentor,parent.id);
    assert.equal(child.study,'Weaver');
    work(s,[child,parent]);
    assert.equal(child.practiceMonths,0);
    assert.ok(child.gain>0);
  }
  assert.equal(s.life.log.filter(e=>e.kind==='apprentice'&&e.person===child.id).length,1);
  const learned=child.skills.Weaver;
  assert.ok(S.score(child,'Weaver')>0);
  child.site='port';child.job='Farmer';S.year(null,s);
  assert.equal(child.mentor,null);
  work(s,[child]);
  assert.equal(child.skills.Weaver,learned);
  assert.ok(child.skills.Farmer>0);
  child.job='Weaver';S.year(null,s);
  assert.equal(child.mentor,distant.id);
  work(s,[child]);
  assert.ok(child.skills.Weaver>learned);
});

test('retired teachers can train two pupils, and a death ends their lessons',()=>{
  const teacher=npc('old','Elder',69),pupils=[11,12,13].map(age=>npc(String(age),'Child',age));
  const s=town(teacher,...pupils);
  teacher.skills.Apothecary=88;
  S.year(null,s);
  assert.equal(pupils.filter(p=>p.mentor===teacher.id).length,2);
  work(s,[]);
  const prior=pupils.map(p=>p.skills.Apothecary);
  s.people=pupils;
  S.year(null,s);work(s,[]);
  assert.ok(pupils.every(p=>!p.mentor&&!p.gain));
  assert.deepEqual(pupils.map(p=>p.skills.Apothecary),prior);
});

test('practice respects aptitude, age and idle workshops and cannot confer mastery alone',()=>{
  const keen=npc('keen','Toolsmith',29),slow=npc('slow','Toolsmith',29),older=npc('older','Toolsmith',58);
  const idle=npc('idle','Toolsmith',22);
  keen.talent.craft=older.talent.craft=100;slow.talent.craft=0;
  const s=town(keen,slow,older,idle);
  S.year(null,s);
  S.practice(s,s.markets[0],idle,{job:'Toolsmith',qty:0});
  S.practice(s,s.markets[0],idle,{job:'Toolsmith',qty:2,blocked:'Ill'});
  work(s,[keen,slow,older]);
  assert.ok(keen.gain>slow.gain&&keen.gain>older.gain);
  assert.equal(keen.practiceMonths,12);
  assert.equal(idle.gain,0);
  assert.equal(idle.skills.Toolsmith,undefined);
  keen.skills.Toolsmith=74;
  for(let i=0;i<15;i++) {
    S.year(null,s);work(s,[keen]);
  }
  assert.equal(keen.skills.Toolsmith,74);
  assert.equal(S.rank(keen.skills.Toolsmith),'Expert');
  assert.equal(S.score(keen,'Toolsmith'),keen.skills.Toolsmith*.8);
  assert.ok(S.score(keen,'Smelter')>0&&S.score(keen,'Smelter')<80);
  assert.equal(S.score(keen,'Farmer'),0);
  assert.equal(s.life.log.filter(e=>e.kind==='mastery'&&e.person===keen.id).length,0);
});

test('carriers learn from journeys once per month and replay identically across JSON boundaries',()=>{
  const s=town(npc('one','Carrier',31),npc('two','Carrier',31));
  const step=state=>{
    S.year(null,state);
    for(let i=0;i<12;i++) {
      state.month++;
      state.cargo=[{carrier:'one',from:'town',trips:1,sent:state.month},
        {carrier:'two',from:'town',trips:0,sent:state.month}];
      S.haul(state);S.haul(state);
    }
    S.finish(state);S.check(state);state.year++;
  };
  step(s);
  assert.equal(s.people[0].practiceMonths,12);
  assert.equal(s.people[1].practiceMonths,0);
  const copy=JSON.parse(JSON.stringify(s));
  for(let i=0;i<5;i++) {step(s);step(copy);}
  assert.ok(S.days(s.people[0])>S.days(s.people[1]));
  assert.deepEqual(copy,s);
});

test('public duties, actual transactions and paid repairs give experience',()=>{
  const jobs=['Carpenter','Merchant','Archivist','Steward','Ruler'];
  const s=town(...jobs.map(job=>npc(job,job,30)));
  S.year(null,s);
  for(let i=0;i<12;i++) {
    s.month++;
    s.markets[0].log.sales=i<4?100:0;
    s.markets[0].log.used.boards=i<3?1:0;
    s.markets[0].sick=i<8?['Steward']:[];
    S.haul(s);
  }
  S.finish(s);S.check(s);
  assert.deepEqual(s.people.map(p=>p.practiceMonths),[3,4,12,4,12]);
});

test('a prior census retains living workers’ former trades and rejects inconsistent training data',()=>{
  const p=npc('new','Farmer',39);
  const s=town();
  s.people=[p];s.life.log=[{kind:'trade',year:14,person:p.id,job:'Sawyer'},
    {kind:'trade',year:25,person:p.id,job:'Farmer'}];
  S.open(s);S.open(s);
  assert.ok(p.skills.Sawyer>p.skills.Farmer&&p.skills.Farmer>0);
  p.mentor='absent';
  assert.throws(()=>S.check(s),/Invalid mentor/);
  p.mentor=null;p.practiceMonths=-1;
  assert.throws(()=>S.check(s),/Invalid training/);
});
