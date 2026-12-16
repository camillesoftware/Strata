'use strict';
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path'),os=require('node:os');
const {createHash}=require('node:crypto');
const {spawnSync}=require('node:child_process');
const root=path.join(__dirname,'..');
const exe=path.join(root,'src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll');
const fixture=path.join(root,'_bmad-output/worlds/5062-rift.json');
const hash=bytes=>createHash('sha256').update(bytes).digest();

function sandbox(t){
  const cwd=fs.mkdtempSync(path.join(os.tmpdir(),'strata-package-'));
  t.after(()=>fs.rmSync(cwd,{recursive:true,force:true}));
  function run(...args){
    const r=spawnSync('dotnet',[exe,...args],{cwd,encoding:'utf8',timeout:60000});
    assert.ifError(r.error);
    return r;
  }
  function ok(...args){
    const r=run(...args);
    assert.equal(r.status,0,r.stderr);
    return r.stdout;
  }
  const file=name=>path.join(cwd,name);
  return {run,ok,file};
}

test('Empty physical survey travels independently, with a start warning',t=>{
  const {ok,file}=sandbox(t);
  ok('5062','0','ocean.json');
  const original=fs.readFileSync(file('ocean.json'));
  const result=ok('--pack','Selection','ocean.json','land.strata');
  assert.match(result,/No connected start/);
  fs.renameSync(file('ocean.json'),file('unavailable.json'));
  const view=JSON.parse(ok('--inspect','WorldBuilder','land.strata'));
  assert.equal(view.mode,'Selection');
  assert.equal(view.sites+view.corridors+view.residents,0);
  assert.equal(view.start,null);
  assert.equal(view.sha256,hash(original).toString('hex'));
  assert.equal(view.fields,undefined);
});

test('Ordered draws, locked defaults, explicit zero and portable identity survive reload',t=>{
  const {ok,file,run}=sandbox(t);
  const draws=[{field:'Soil',operation:'Range',min:120,max:140,seed:7,order:2},
    {field:'Soil',operation:'Range',min:25,max:35,seed:0,order:1}];
  const recipe={protectCoast:false,edits:[...draws,{field:'Sea',operation:'Pin',value:0},{field:'Sea',operation:'Lock'}]};
  fs.writeFileSync(file('recipe.json'),JSON.stringify(recipe));
  ok('--pack','WorldBuilder',fixture,'a.strata','recipe.json');
  const before=hash(fs.readFileSync(file('a.strata')));
  const view=JSON.parse(ok('--inspect','WorldBuilder','a.strata'));
  assert.equal(view.fields.length,8);
  const sea=view.fields.find(x=>x.field==='Sea'), soil=view.fields.find(x=>x.field==='Soil');
  assert.deepEqual([sea.unit,sea.pin,sea.locked],['m',0,true]);
  assert.deepEqual(soil.draws.map(d=>d.order),[1,2]);
  assert.equal(soil.draws[0].seed,0);
  assert.equal(soil.draws[1].resolved,soil.effective);
  assert.ok(soil.effective>=120 && soil.effective<=140);
  assert.equal(view.width,400);
  assert.equal(view.rows,200);
  assert.match(view.id,/preview/);
  assert.equal(JSON.parse(ok('--inspect','Selection','a.strata')).fields,undefined);
  const occupied=run('--pack','Selection',fixture,'a.strata');
  assert.notEqual(occupied.status,0);
  assert.match(occupied.stderr,/new|unused/i);
  assert.deepEqual(hash(fs.readFileSync(file('a.strata'))),before);
  for(const change of [
    {edits:[draws[0],draws[0]]},
    {edits:[...recipe.edits,{field:'Sea',operation:'Pin',value:12}]},
    {protectCoast:true,edits:[{field:'Sea',operation:'Pin',value:5}]},
    {edits:[{...draws[0],min:150}]},
    {edits:[{...draws[0],seed:undefined}]}
  ]){
    fs.writeFileSync(file('recipe.json'),JSON.stringify({protectCoast:false,...change}));
    const bad=run('--pack','WorldBuilder',fixture,'bad.strata','recipe.json');
    assert.notEqual(bad.status,0);
    assert.ok(!fs.existsSync(file('bad.strata')));
  }
});

test('Discovery suppresses geographic output even when reopened as builder',t=>{
  const {ok}=sandbox(t);
  const a=ok('--pack','Discovery',fixture,'survey.strata');
  const b=ok('--inspect','WorldBuilder','survey.strata');
  assert.equal(JSON.parse(b).mode,'Discovery');
  assert.doesNotMatch(a+b,/5062|35790|[Ss]ites|[Cc]orridors|[Rr]ift|[Ss]tart|[Ll]at|[Ll]on|[Ss]eed|sha256|[Mm]inerals/);
});

test('Reject truncation, incompatible content, malicious additions and damaged bytes',t=>{
  const {ok,file,run}=sandbox(t);
  ok('--pack','WorldBuilder',fixture,'ok.strata');
  const saved=fs.readFileSync(file('ok.strata'));
  const pack=Buffer.from(saved.subarray(0,-32));
  const damaged=Buffer.from(saved);
  damaged[damaged.length-80]^=1;
  const altered=(from,to)=>{
    const copy=Buffer.from(pack);
    const position=copy.indexOf(from);
    assert.ok(position>=0,from);
    copy.write(to,position,'utf8');
    return Buffer.concat([copy,hash(copy)]);
  };
  for(const bad of [saved.subarray(0,17),damaged,Buffer.concat([saved,Buffer.from('extra')]),
      altered('"rulesVersion":1','"rulesVersion":9'),altered('strata.base','missing.mod'),
      altered('"width":400','"width":401')]){
    fs.writeFileSync(file('broken.strata'),bad);
    const r=run('--inspect','Selection','broken.strata');
    assert.notEqual(r.status,0);
    assert.match(r.stderr,/open|inspect|import/i);
  }
  assert.deepEqual(hash(fs.readFileSync(file('ok.strata'))),hash(saved));
  assert.equal(fs.readdirSync(path.dirname(file('ok.strata'))).some(s=>s.endsWith('.tmp')),false);
});

test('Regional packages retain extent, origins and visibility across CLI sessions',t=>{
  const {ok,run,file}=sandbox(t);
  for (const [width,rows] of [[200,140],[600,400]]) {
    const filename=width+'.strata';
    const create=['--region','Selection','5062','-8','-126.75',width+'x'+rows,filename];
    ok(...create);
    const before=hash(fs.readFileSync(file(filename)));
    const view=JSON.parse(ok('--inspect','WorldBuilder',filename));
    assert.equal(view.mode,'Selection');
    assert.equal(view.physicalVersion,2);
    assert.deepEqual([view.width,view.rows,view.center.lat,view.center.lon],[width,rows,-8,-126.75]);
    assert.equal(view.id,'2/'+width+'x'+rows+'/100-0-100-100-100-100-100-100/5062/-8/-126.75');
    assert.equal(view.corridors,width===200?25:50);
    const hidden=JSON.parse(ok('--inspect','Discovery',filename));
    for(const key of ['center','width','id','start','sites','corridors','fields'])assert.equal(hidden[key],undefined);
    assert.notEqual(run(...create).status,0);
    assert.deepEqual(hash(fs.readFileSync(file(filename))),before);
  }
  const bad=run('--region','Selection','5062','-8','-126.75','28000x9000','bad.strata');
  assert.notEqual(bad.status,0);
  assert.ok(!fs.existsSync(file('bad.strata')));
});
