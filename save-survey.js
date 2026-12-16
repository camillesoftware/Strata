'use strict';
// A physical survey has no settlement prerequisite. prepare.js still enforces
// its separate connected-start contract for callers preparing a history.
const fs=require('node:fs');
const path=require('node:path');
const {createHash,randomUUID}=require('node:crypto');
const Planet=require('./planet.js');
const Territory=require('./territory.js');

function publish(destination,raw,beforePublish=()=>{}) {
  const stage=path.join(path.dirname(destination),'.survey-'+randomUUID()+'.tmp');
  const fd=fs.openSync(stage,'wx');
  try{
    try{
      fs.writeFileSync(fd,raw,'utf8');
      fs.fsyncSync(fd);
    }finally{
      fs.closeSync(fd);
    }
    const check=fs.readFileSync(stage,'utf8');
    if(check!==raw)throw Error('Staged bytes differ from generated land.');
    const verified=Territory.load(check);
    beforePublish();
    // Same-volume hard linking publishes complete bytes without replacing
    // a competing writer. Fail closed on filesystems without hard links.
    fs.linkSync(stage,destination);
    return verified;
  }finally{
    fs.unlinkSync(stage);
  }
}

function main(args){
  let t,raw;
  if(args.length===2 && args[0]==='--verify'){
    raw=fs.readFileSync(args[1],'utf8');
    t=Territory.load(raw);
  }else{
    if(![3,4].includes(args.length))
      throw Error('Use node save-survey.js SEED SETTING OUTPUT, SEED LAT LON OUTPUT or --verify FILE.');
    const seed=Number(args[0]);
    if(!/^\d+$/.test(args[0]) || seed!==(seed>>>0))throw Error('Invalid seed.');
    const world=Planet.create(seed);
    const center=args.length===3?world.sites().get(Number(args[1])):{lat:Number(args[1]),lon:Number(args[2])};
    if(!center||args.slice(1,-1).some(v=>!v.trim()))throw Error('Invalid setting or coordinates.');
    raw=Territory.serialize(Territory.build(world,center));
    t=publish(args.at(-1),raw);
    console.log('Saved physical land',args.at(-1));
  }
  console.log(t.id,t.sites.length,'sites,',t.routes.length,'corridors');
  console.log('SHA-256',createHash('sha256').update(raw).digest('hex'));
  console.log(t.start?'Connected start '+t.start:'No connected start. Physical land is valid.');
}
module.exports={publish};
if(require.main===module){
  try{main(process.argv.slice(2))}
  catch(e){
    console.error(e.code==='EEXIST'?'Destination exists. Choose a new path.':e.message);
    process.exitCode=1;
  }
}
