'use strict';
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const {join}=require('node:path');
const {tmpdir}=require('node:os');
const {spawnSync}=require('node:child_process');
const T=require('./territory.js');
const {publish}=require('./save-survey.js');

function run(script,...args){
  return spawnSync(process.execPath,[join(__dirname,script),...args],{encoding:'utf8'});
}
function target(t){
  const dir=fs.mkdtempSync(join(tmpdir(),'strata-land-'));
  t.after(()=>fs.rmSync(dir,{force:true,recursive:true}));
  return join(dir,'survey.json');
}
test('physical export accepts the same empty land that settlement preparation declines',t=>{
  const path=target(t);
  assert.equal(run('prepare.js','5062','0',path).status,2);
  assert.equal(fs.existsSync(path),false);
  const result=run('save-survey.js','5062','0',path);
  assert.equal(result.status,0,result.stderr);
  assert.match(result.stdout,/no connected start/i);
  assert.equal(run('save-survey.js','--verify',path).status,0);
  const loaded=T.load(fs.readFileSync(path,'utf8'));
  assert.equal(loaded.start,null);
  assert.equal(loaded.sites.length+loaded.routes.length,0);
});

test('verified land is never replaced, even if a writer wins the final race',t=>{
  const path=target(t), raw=fs.readFileSync(join(__dirname,'_bmad-output/worlds/5062-rift.json'),'utf8');
  publish(path,raw);
  assert.equal(fs.readFileSync(path,'utf8'),raw);
  assert.throws(()=>publish(path,raw),{code:'EEXIST'});
  const contested=path+'.second';
  assert.throws(()=>publish(contested,raw,()=>fs.writeFileSync(contested,'other',{flag:'wx'})),{code:'EEXIST'});
  assert.equal(fs.readFileSync(contested,'utf8'),'other');
  assert.equal(fs.readFileSync(path,'utf8'),raw);
});

test('interrupted or invalid stage cannot become a published survey',t=>{
  const path=target(t),raw=fs.readFileSync(join(__dirname,'_bmad-output/worlds/5062-basin.json'),'utf8');
  assert.throws(()=>publish(path,'{}'));
  assert.throws(()=>publish(path,raw,()=>{throw Error('interrupted')}),/interrupted/);
  assert.equal(fs.existsSync(path),false);
  assert.deepEqual(fs.readdirSync(require('node:path').dirname(path)),[]);
  assert.notEqual(run('save-survey.js','-1','0',path).status,0);
  assert.notEqual(run('save-survey.js','--verify',path).status,0);
  assert.equal(fs.existsSync(path),false);
});
