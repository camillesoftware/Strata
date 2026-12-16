'use strict';
// node market-run.js targetMonth [base|minesClosed|isolate] [output.json] [save.json]
const fs=require('node:fs');
const C=require('./country.js'),E=require('./economy.js');
const T=require('./territory.js'),H=require('./settlement.js'),P=require('./planet.js');
const [target='24',mode,output,from]=process.argv.slice(2);
const snapshot=from?JSON.parse(fs.readFileSync(from,'utf8')):null;
const scenario=mode??snapshot?.scenario??'base';
if(!['base','minesClosed','isolate'].includes(scenario)) throw new Error('Use base, minesClosed or isolate');
const previous=snapshot?.state;
const land=previous?T.build(P.create(previous.seed),previous.center):
  T.load(fs.readFileSync(__dirname+'/edrin-rift.json','utf8'));
const c=C.prepare(land,H.run(land,25).at(-1));
const s=previous||E.start(c);
if(s.country!==c.id||s.version!==1||s.format!=='strata-economy') throw new Error('Incompatible market file');
const end=Number(target);
if(!Number.isInteger(end)||end<Math.max(1,s.month)||end>120) throw new Error('Target must be a month from the save through 120');
while(s.month<end) E.tick(c,s,{[scenario]:true});
E.check(s);
console.log(s.country,scenario,'month',s.month,c.area,'km²',s.markets.length,'villages',s.people.length,'residents');
const total=f=>s.markets.reduce((a,m)=>a+f(m),0);
console.table(E.goods.map((g,i)=>({
  good:E.labels[i],made:total(m=>m.log.made[g]),delivered:total(m=>m.log.received[g]),
  used:total(m=>m.log.used[g]),sent:total(m=>m.log.sent[g]),stock:total(m=>m.stock[g]),missing:total(m=>m.missing[g])
})));
console.log(s.cargo.length,'consignments in transit ·',s.money,'coins');
if(output) fs.writeFileSync(output,JSON.stringify({scenario,state:s}),{flag:'wx'});
