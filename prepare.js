'use strict';
const fs=require('node:fs');
const crypto=require('node:crypto');
const P=require('./planet.js');
const T=require('./territory.js');

function report(t,text) {
  const status=T.validate(t);
  console.log(t.id, t.sites.length,'sites,',t.routes.length,'corridors');
  console.log('Runoff + inflow = outflow',status.input,'thousand m³/year');
  console.log('SHA-256',crypto.createHash('sha256').update(text).digest('hex'));
  if(!status.ready) {
    console.log('No connected start. Try another center.');
    process.exitCode=2;
    return false;
  }
  const first=t.sites.find(s=>s.id===t.start);
  console.log('Suggested site',first.id,t.legend.sites[first.type],T.position(t.center,first.cell));
  return true;
}

function main(args) {
  if(args[0]==='--verify') {
    const text=fs.readFileSync(args[1],'utf8');
    report(T.load(text),text);
    return;
  }
  if(args.length!==3&&args.length!==4)
    throw new Error('Usage: node prepare.js seed settingId output.json OR node prepare.js seed latitude longitude output.json');
  const seed=Number(args[0]);
  if(seed!==(seed>>>0)) throw new Error('Invalid seed');
  const world=P.create(seed);
  const center=args.length===3?world.sites().get(Number(args[1])):{lat:Number(args[1]),lon:Number(args[2])};
  if(!center) throw new Error('No example for this setting. Available IDs: '+[...world.sites().keys()].join(', '));
  const text=T.serialize(T.build(world,center));
  if(report(T.load(text),text)) {
    fs.writeFileSync(args.at(-1),text,{flag:'wx'});
    console.log('Saved',args.at(-1));
  }
}
main(process.argv.slice(2));
