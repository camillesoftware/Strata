'use strict';
// node generate.js 125 [output.json] [--from year.json] [--config run.json] [--every 25]
const fs=require('node:fs'),path=require('node:path');
const G=require('./generations'),T=require('./territory'),P=require('./planet');
const C=require('./country');
function main(args) {
  const target=Number(args.shift());
  const output=args.length&&!args[0].startsWith('--')?args.shift():null;
  const flags={};
  while(args.length) {
    const arg=args.shift();
    if(arg==='--realms') {flags[arg]=true;continue;}
    if(!['--from','--config','--every','--land'].includes(arg)||!args.length) throw new Error('Invalid argument '+arg);
    flags[arg]=args.shift();
  }
  const data=file=>JSON.parse(fs.readFileSync(file,'utf8'));
  const previous=flags['--from']?data(flags['--from']):null;
  const config=flags['--config']?data(flags['--config']):{};
  const every=Number(flags['--every']??0);
  if(!Number.isSafeInteger(every)||every<0||every&&!output) throw new Error('Check checkpoint interval and output path');
  if(!Number.isSafeInteger(target)||target<26||previous&&target<previous.year) throw new Error('Target must be a future calendar year (26 or later)');
  if(output&&fs.existsSync(output)) throw new Error('Choose an unused output path');
  const land=flags['--land']?T.load(fs.readFileSync(flags['--land'],'utf8')):
    previous?T.build(P.create(previous.seed),previous.center):T.load(fs.readFileSync(path.join(__dirname,'edrin-rift.json'),'utf8'));
  const c=C.forGenerations(land,previous);
  const s=previous?G.check(c,previous):G.start(c,config.settings||{});
  if(previous) G.configure(s,config.settings||{});
  if(flags['--realms']) G.enable(s);
  for(const event of config.events||[]) G.schedule(s,event);
  console.log(s.country,'·',c.area,'km² · years',s.year,'to',target);
  function save(file) {
    G.check(c,s);
    fs.writeFileSync(file,JSON.stringify(s),{flag:'wx'});
    console.log('Saved',file);
  }
  let steps=0;
  while(s.year<target) {
    const r=G.year(c,s);steps++;
    if(steps%10===0||steps===1||s.year===target) {
      G.check(c,s);
      console.log('Year',s.year,'·',r.population,'alive ·',r.births,'born ·',r.deaths,'died ·',r.hunger,
        'rations short ·',r.great,'great wizards ·',r.relics,'seals',
        s.realm?'· '+r.towns+' towns · '+r.cities+' cities · '+r.kingdoms+' kingdoms · '+r.vaults+' vaults':'');
    }
    if(every&&steps%every===0&&s.year<target) save(output+'.year-'+s.year+'.json');
  }
  const {ages,jobs,...row}=s.life.series.at(-1);
  console.log(row,jobs);
  if(output) save(output);
}
try {main(process.argv.slice(2));} catch(error) {console.error(error.message);process.exitCode=1;}
