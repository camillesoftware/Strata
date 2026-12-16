'use strict';
// Build Strata.slnx in Release first. No dependency on an editor or package install.
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const {join}=require('node:path');
const {tmpdir}=require('node:os');
const {spawnSync}=require('node:child_process');
const T=require('../territory.js');
const P=require('../planet.js');
const root=join(__dirname,'..');
const assembly=join(root,'src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll');
function run(...args){
  return spawnSync('dotnet',[assembly,...args],{encoding:'utf8',cwd:root});
}
for(const [seed,setting,fixture] of [[5062,5,'rift'],[5062,9,'basin'],[5062,0],[0,2]]){
  test('Native survey matches JS · '+seed+' / '+setting,t=>{
    const dir=fs.mkdtempSync(join(tmpdir(),'strata-compare-'));
    t.after(()=>fs.rmSync(dir,{force:true,recursive:true}));
    const file=join(dir,'land.json');
    const result=run(String(seed),String(setting),file);
    assert.equal(result.status,0,result.stderr);
    const world=P.create(seed);
    const expected=fixture?fs.readFileSync(join(root,'_bmad-output/worlds/5062-'+fixture+'.json'),'utf8'):
      T.serialize(T.build(world,world.sites().get(setting)));
    const actual=fs.readFileSync(file,'utf8');
    if(actual!==expected){
      const a=JSON.parse(actual),e=JSON.parse(expected);
      assert.equal(a.id,e.id);
      for(const key of Object.keys(e.data)){
        const i=e.data[key].findIndex((v,i)=>v!==a.data[key][i]);
        if(i!==-1)assert.fail(key+'['+i+'] expected '+e.data[key][i]+', got '+a.data[key][i]);
      }
      let i=0;
      while(actual[i]===expected[i])i++;
      assert.fail('Byte mismatch at '+i+' · '+actual.slice(i,i+60)+' vs '+expected.slice(i,i+60));
    }
    T.validate(T.load(actual));
    assert.equal(run('--verify',file).status,0);
    assert.notEqual(run(String(seed),String(setting),file).status,0);
    assert.ok(fs.readFileSync(file,'utf8')===expected);
    fs.writeFileSync(join(dir,'bad.json'),'{}');
    assert.notEqual(run('--verify',join(dir,'bad.json')).status,0);
  });
}
for(const [lat,lon] of [[1.000000005,0.00000001],[-0.001953125,180],[-0.000001,0.0000001]]){
  test('Canonical coordinates '+lat+' / '+lon,t=>{
    const dir=fs.mkdtempSync(join(tmpdir(),'strata-coordinate-'));
    t.after(()=>fs.rmSync(dir,{force:true,recursive:true}));
    const file=join(dir,'land.json');
    const result=run('0',String(lat),String(lon),file);
    assert.equal(result.status,0,result.stderr);
    const expected=T.build(P.create(0),{lat,lon});
    const actual=fs.readFileSync(file,'utf8');
    assert.equal(JSON.parse(actual).id,expected.id);
    assert.ok(actual===T.serialize(expected),'Wire format must match, including coordinate notation.');
    assert.equal(run('--verify',file).status,0);
  });
}
