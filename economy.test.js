'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const C=require('./country.js'), E=require('./economy.js'), V=require('./village.js');
const land=require('./edrin-rift.json'),history=require('./edrin-villages-25.json');
const before=JSON.stringify(history);
const c=C.prepare(land,history);
function simulate(months,shock={}) {
  const s=E.start(c);
  for(let i=0;i<months;i++) E.tick(c,s,shock);
  return s;
}
const sum=(s,fn)=>s.markets.reduce((a,m)=>a+fn(m),0);

test('connected 28,000 km² country preserves inherited homes and reserves each deposit once',()=>{
  assert.equal(c.area,28000);
  assert.equal(c.allowed.reduce((a,b)=>a+b),c.area);
  const reached=new Set([c.allowed.indexOf(1)]);
  for(const i of reached) for(const j of [i-400,i+400,i-1,i+1]) if(c.allowed[j]&&Math.abs(i%400-j%400)<2) reached.add(j);
  assert.equal(reached.size,c.area);
  const resources=c.settlements.flatMap(p=>p.mines);
  assert.equal(resources.length,new Set(resources).size);
  assert.ok(resources.every(i=>c.allowed[i]&&land.data.mineral[i]===1));
  assert.ok(c.links.every(r=>r.path.every(i=>c.allowed[i])));
  for(const p of c.initial.people) assert.ok(c.initial.villages[p.site].blocks.some(b=>b.house===p.house));
  assert.equal(JSON.stringify(history),before);
  assert.equal(new Set(c.initial.people.map(p=>p.id)).size,c.initial.people.length);
});

test('two years balance every market, job, caravan and deposit',()=>{
  const s=E.start(c),cash=s.money, ores=Object.values(s.mines).reduce((a,b)=>a+b,0);
  const traded=new Set(),links=new Map(c.links.map(r=>[V.key(r),r]));
  let mined=0,previous=[];
  for(let i=0;i<24;i++) {
    E.tick(c,s);
    assert.deepEqual(s.arrivals,previous);
    previous=structuredClone(s.cargo);
    const workDays=new Map(),capacity=new Map();
    for(const a of s.cargo) {
      assert.equal(a.value,a.qty*a.price);
      assert.equal(a.due,s.month+1);
      assert.ok(a.qty>0&&a.price>0);
      traded.add(a.g);
      const p=s.people.find(q=>q.id===a.carrier);
      assert.ok(p&&p.job==='Carrier'&&p.site===a.from);
      workDays.set(a.carrier,(workDays.get(a.carrier)||0)+a.trips*a.days*2);
      const key=a.from+'/'+a.to;
      capacity.set(key,(capacity.get(key)||0)+a.trips*12-a.qty);
      let place=a.from;
      for(const id of a.path) {
        const edge=links.get(id);
        assert.ok(edge.from===place||edge.to===place);
        place=place===edge.from?edge.to:edge.from;
      }
      assert.equal(place,a.to);
    }
    assert.ok([...workDays.values()].every(n=>n<=28));
    assert.ok([...capacity.values()].every(n=>n>=0));
    assert.equal(sum(s,m=>m.cash),cash);
    assert.equal(sum(s,m=>m.log.sales),sum(s,m=>m.log.spent));
    mined+=sum(s,m=>m.log.made.ore);
    for(const m of s.markets) {
      assert.equal(m.work.length,new Set(m.work.map(w=>w.person)).size);
      for(const w of m.work) {
        const p=s.people.find(q=>q.id===w.person);
        assert.equal(p.site,m.id);assert.equal(p.job,w.job);
        const [g,n,inputs]=E.recipes[w.job];
        assert.equal(g,w.good);
        if(w.qty) for(const [k,amt] of Object.entries(inputs)) assert.equal(w.inputs[k],amt*w.qty/n);
      }
      for(const g of E.goods) {
        const qty=(arr,key)=>arr.filter(a=>a[key]===m.id&&a.g===g).reduce((x,a)=>x+a.qty,0);
        assert.equal(m.log.received[g],qty(s.arrivals,'to'));
        assert.equal(m.log.sent[g],qty(s.cargo,'from'));
        assert.equal(m.stock[g],m.log.opening[g]+m.log.received[g]+m.log.made[g]-m.log.used[g]-m.log.sent[g]-m.log.waste[g]);
      }
    }
  }
  assert.equal(ores-Object.values(s.mines).reduce((a,b)=>a+b,0),mined);
  assert.deepEqual(traded,new Set(E.goods));
  assert.ok(Object.values(s.roads).some(r=>r.total>100));
  assert.equal(JSON.stringify(history),before);
});

test('stopping iron extraction propagates through the tool chain',()=>{
  const normal=simulate(24),closed=simulate(24,{minesClosed:true});
  assert.equal(sum(closed,m=>m.log.made.ore+m.log.made.iron+m.log.made.tools),0);
  assert.ok(sum(normal,m=>m.log.made.tools)>0);
  assert.ok(sum(closed,m=>m.missing.tools)>sum(normal,m=>m.missing.tools));
  assert.ok(sum(closed,m=>m.log.made.food)<sum(normal,m=>m.log.made.food));
});

test('no trade creates hunger and illness, even though food exists elsewhere',()=>{
  const closed=simulate(24,{isolate:true}),open=simulate(24);
  assert.equal(closed.cargo.length+closed.arrivals.length,0);
  assert.ok(sum(closed,m=>m.hungry)>sum(open,m=>m.hungry));
  assert.ok(sum(closed,m=>m.ill)>sum(open,m=>m.ill));
  assert.ok(closed.markets.some(m=>m.stock.food>m.needs.food));
  const ill=new Set(closed.markets.flatMap(m=>m.sick));
  E.tick(c,closed,{isolate:true});
  assert.ok(closed.markets.some(m=>m.work.some(q=>ill.has(q.person)&&q.blocked==='Ill')));
});

test('save and resume preserves cargo and all later outcomes',()=>{
  const a=simulate(11),b=JSON.parse(JSON.stringify(a));
  for(let i=11;i<24;i++) E.tick(c,b);
  assert.deepEqual(b,simulate(24));
  assert.equal(a.month,11);
  assert.throws(()=>E.tick(c,{...a,country:'elsewhere'}),/mismatch/);
  b.markets[0].cash++;
  assert.throws(()=>E.check(b),/cash/);
});
