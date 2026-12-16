'use strict';
// Run or resume an independent settlement history. No external dependencies.
const fs=require('node:fs');
const T=require('./territory.js');
const H=require('./settlement.js');
const [landPath='edrin-rift.json',yearText='25',output,from]=process.argv.slice(2);
const land=T.load(fs.readFileSync(landPath,'utf8'));
let state=from?H.restore(land,JSON.parse(fs.readFileSync(from,'utf8'))):H.initial(land);
if(state.world!==land.id||state.version!==H.version) throw new Error('Incompatible settlement save');
const end=Number(yearText);
if(!Number.isInteger(end)||!Number.isInteger(state.year)||state.year<0||end<state.year||end>50)
  throw new Error('Choose a target from the saved year through year 50');
while(state.year<end) state=H.advance(land,state);
console.log(land.id,'· year',state.year,'·',H.population(state),'inhabitants');
console.table(state.towns.map(t=>({
  place:t.name,group:H.clans[t.band],founded:t.founded,abandoned:t.closed,
  people:t.closed?0:H.residents(state,t.site).length,food:t.food
})));
if(output) fs.writeFileSync(output,JSON.stringify(state),{flag:'wx'});
