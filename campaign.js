'use strict';
// Run a sequence of independent, resumable simulations on a local drive.
const fs=require('node:fs'),path=require('node:path'),z=require('node:zlib');
const {createHash,randomUUID}=require('node:crypto');
const G=require('./generations'),T=require('./territory'),P=require('./planet');
const C=require('./country');
const hash=data=>createHash('sha256').update(data).digest('hex');
const source=file=>file.endsWith('.gz')?z.gunzipSync(fs.readFileSync(file)):fs.readFileSync(file);
const parse=data=>JSON.parse(data.toString('utf8').replace(/^\uFEFF/,''));
const integer=(n,min=1)=>Number.isSafeInteger(n)&&n>=min;
function canonical(v) {
  if(Array.isArray(v)) return v.map(canonical);
  if(v&&typeof v==='object') return Object.fromEntries(Object.keys(v).sort().map(k=>[k,canonical(v[k])]));
  return v;
}
function shape(obj,fields,label) {
  if(!obj||typeof obj!=='object'||Array.isArray(obj)) throw new Error('Invalid '+label);
  const extra=Object.keys(obj).find(k=>!fields.includes(k));
  if(extra!==undefined) throw new Error('Unknown '+label+' field '+extra);
}
function apply(s,options,target) {
  const settings=options.settings===undefined?{}:options.settings;
  shape(settings,Object.keys(G.defaults),'settings');
  G.configure(s,settings);
  const events=options.events===undefined?[]:options.events;
  if(!Array.isArray(events)) throw new Error('Expected a list of events');
  for(const e of events) {
    shape(e,['kind','year','site','strength','sex'],'event');
    if(e.year>target) throw new Error('Event is beyond the target for this branch');
    G.schedule(s,e);
  }
}
function engine() {
  // Follow loaded dependencies, including nested simulation modules. Also
  // fingerprint rules that a simulation may load lazily in a later year.
  const files=new Set();
  function visit(mod) {
    if(files.has(mod.filename)||path.dirname(mod.filename)!==__dirname) return;
    files.add(mod.filename);
    for(const dependency of mod.children) visit(dependency);
  }
  visit(module);
  for(const name of ['schools.js','livelihood.js']) {
    const file=path.join(__dirname,name);
    if(fs.existsSync(file)) files.add(file);
  }
  return hash([...files].sort().map(file=>path.basename(file)+' '+hash(fs.readFileSync(file))).join('\n'));
}
const rules=engine();

// NTFS and other local filesystems with hard links support atomic publication
// without replacing an existing name. A process crash can only leave a .part.
function publish(file,bytes) {
  const temp=path.join(path.dirname(file),'.campaign-'+randomUUID()+'.part');
  const fd=fs.openSync(temp,'wx');
  try {
    try {fs.writeFileSync(fd,bytes);fs.fsyncSync(fd);} finally {fs.closeSync(fd);}
    fs.linkSync(temp,file);
  } finally {fs.unlinkSync(temp);}
}
function identity(file,text) {
  if(!fs.existsSync(file)) publish(file,text);
  else if(fs.readFileSync(file,'utf8')!==text)
    throw new Error('Campaign or checkpoint mismatch at '+file+'. Use the original inputs and rules or a new folder.');
}
function prepare(file,cfg) {
  shape(cfg,['from','land','settings','events','present','interval','reference','alternate'],'campaign');
  if(cfg.settings!==undefined) shape(cfg.settings,Object.keys(G.defaults),'settings');
  if(cfg.land!==undefined&&cfg.from!==undefined) throw new Error('Choose either land or from');
  const input=cfg.from===undefined?cfg.land:cfg.from;
  if(input!==undefined&&(typeof input!=='string'||!input)) throw new Error('Invalid input path');
  const raw=source(input?path.resolve(path.dirname(file),input):path.join(__dirname,'edrin-rift.json'));
  const saved=cfg.from?parse(raw):null;
  if(cfg.from&&saved?.format!=='strata-generations') throw new Error('Expected a Generations checkpoint as from');
  const land=saved?T.build(P.create(saved.seed),saved.center):T.load(raw.toString('utf8').replace(/^\uFEFF/,''));
  const c=C.forGenerations(land,saved);
  const initial=saved?G.check(c,saved):G.start(c,cfg.settings||{});
  G.enable(initial);
  if(!integer(cfg.present,Math.max(26,initial.year))||!integer(cfg.interval??25))
    throw new Error('Invalid present or checkpoint interval');
  apply(initial,saved?cfg:{events:cfg.events},cfg.present);
  const phases=[{name:'present',begin:initial.year,end:cfg.present,options:cfg}];
  for(const name of ['reference','alternate']) {
    if(name==='alternate'&&cfg[name]===undefined) continue;
    const options=cfg[name];
    shape(options,['year','settings','events'],name);
    if(!integer(options.year,cfg.present+1)) throw new Error(name+' must end after the present');
    // Validate before committing any years, without adding future events
    // or applying future settings to the common history.
    apply({year:cfg.present,month:12,markets:initial.markets,life:{history:initial.life.history,schedule:[]}},
      options,options.year);
    phases.push({name,begin:cfg.present,end:options.year,options});
  }
  const job={format:'strata-campaign',version:1,country:c.id,area:c.area,start:initial.year,
    input:hash(raw),engine:rules,config:canonical(cfg)};
  return {job,c,initial,phases};
}
function latest(dir,phase) {
  const names=fs.readdirSync(dir);
  let best;
  for(const name of names) {
    const match=/^(present|reference|alternate)-(\d+)\.json(\.gz)?$/.exec(name);
    if(!match||match[1]!==phase.name) continue;
    const year=Number(match[2]);
    if(!integer(year,phase.begin)||year>phase.end||!!match[3]!==(year<phase.end))
      throw new Error('Unexpected campaign checkpoint '+name);
    if(!best||year>best.year) best={name,year};
  }
  return best;
}
function run(file,dir,steps=Infinity,report=console.log) {
  if(steps!==Infinity&&!integer(steps)) throw new Error('--steps must be a positive whole number');
  const cfg=parse(fs.readFileSync(file));
  let {job,c,initial,phases}=prepare(file,cfg);
  const manifest=JSON.stringify(job,null,2)+'\n',token=hash(manifest);
  fs.mkdirSync(dir,{recursive:true});
  const plan=path.join(dir,'job.json');
  if(!fs.existsSync(plan)&&fs.readdirSync(dir).some(n=>!/^\.campaign-[0-9a-f-]+\.part$/.test(n)))
    throw new Error('Use a new or matching campaign folder');
  identity(plan,manifest);
  const digest=(name,json)=>createHash('sha256').update(token+'|'+name+'|').update(json).digest('hex');
  function read(checkpoint) {
    const file=path.join(dir,checkpoint.name),data=source(file);
    if(digest(checkpoint.name,data)!==fs.readFileSync(file+'.sha256','utf8'))
      throw new Error('Checkpoint digest mismatch at '+file);
    const state=G.check(c,parse(data));
    if(state.year!==checkpoint.year||!state.realm) throw new Error('Mismatched checkpoint '+file);
    return state;
  }
  function write(state,phase) {
    G.check(c,state);
    const final=state.year===phase.end;
    const name=phase.name+'-'+state.year+'.json'+(final?'':'.gz'),file=path.join(dir,name);
    const json=JSON.stringify(state);
    // The checksum is durable before the checkpoint becomes visible. A
    // stranded checksum is reusable on deterministic replay of the same year.
    identity(file+'.sha256',digest(name,json));
    publish(file,final?json:z.gzipSync(json,{level:1}));
    report('Saved '+name+' · '+state.people.length+' residents');
  }
  const present={name:'present-'+cfg.present+'.json',year:cfg.present};
  let used=0;
  for(const phase of phases) {
    const prior=latest(dir,phase);
    if(prior) initial=null;
    if(prior?.year===phase.end) {
      read(prior);
      report('Verified '+prior.name);
      continue;
    }
    if(used===steps) return {complete:false,used};
    let state=prior?read(prior):phase.name==='present'?initial:read(present);
    initial=null;
    if(!prior&&phase.name!=='present') apply(state,phase.options,phase.end);
    report(phase.name+' · '+state.year+' to '+phase.end);
    if(state.year===phase.end) write(state,phase);
    while(state.year<phase.end&&used<steps) {
      G.year(c,state);used++;
      const elapsed=state.year-phase.begin;
      if(state.year===phase.end||used===steps||elapsed%(cfg.interval??25)===0) write(state,phase);
      else if(elapsed%10===0) report(phase.name+' · year '+state.year);
    }
    if(state.year<phase.end) return {complete:false,used};
  }
  return {complete:true,used};
}
module.exports={run};
if(require.main===module) {
  try {
    const [file,dir,flag,n,...rest]=process.argv.slice(2);
    if(!file||!dir||rest.length||flag!==undefined&&(flag!=='--steps'||!integer(Number(n))))
      throw new Error('Use node campaign.js campaign.json output-folder [--steps N]');
    const result=run(file,dir,n===undefined?Infinity:Number(n));
    console.log(result.complete?'Campaign complete':'Paused at checkpoint', '·',result.used,
      result.used===1?'year this run':'years this run');
  } catch(e) {console.error(e.message);process.exitCode=1;}
}
