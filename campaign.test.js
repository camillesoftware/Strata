'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const fs=require('node:fs'),os=require('node:os'),path=require('node:path'),z=require('node:zlib');
const {run}=require('./campaign');

function sandbox(t) {
  const root=fs.mkdtempSync(path.join(os.tmpdir(),'strata-campaign-'));
  t.after(()=>fs.rmSync(root,{recursive:true,force:true}));
  const config=path.join(root,'plan.json');
  const dir=name=>path.join(root,name);
  return {
    config(obj) {fs.writeFileSync(config,JSON.stringify(obj));},
    run(name,steps) {return run(config,dir(name),steps,()=>{});},
    file:(name,file)=>path.join(dir(name),file),
    read:(name,file)=>fs.readFileSync(path.join(dir(name),file))
  };
}

test('pause and resume across branches are byte-identical to an uninterrupted campaign',t=>{
  const h=sandbox(t);
  const cfg={settings:{history:47,weather:5},present:27,interval:2,reference:{year:29},
    alternate:{year:29,settings:{weather:105},events:[{kind:'drought',year:28,strength:100}]}};
  h.config(cfg);
  assert.deepEqual(h.run('split',1),{complete:false,used:1});
  const first=JSON.parse(z.gunzipSync(h.read('split','present-26.json.gz')));
  assert.equal(first.life.history,47);assert.ok(first.realm);
  fs.writeFileSync(h.file('split','.campaign-old.part'),'interrupted data');
  assert.deepEqual(h.run('split',2),{complete:false,used:2});
  const present=h.read('split','present-27.json');
  assert.deepEqual(h.run('split',2),{complete:false,used:2});
  assert.deepEqual(h.run('split'),{complete:true,used:1});
  assert.deepEqual(h.run('split'),{complete:true,used:0});
  assert.ok(h.read('split','present-27.json').equals(present));
  assert.equal(h.run('whole').used,6);
  for(const name of ['present-27.json','reference-29.json','alternate-29.json'])
    assert.ok(h.read('split',name).equals(h.read('whole',name)),name);
  const ref=JSON.parse(h.read('split','reference-29.json'));
  const alt=JSON.parse(h.read('split','alternate-29.json'));
  assert.deepEqual(JSON.parse(present).life.schedule,[]);
  assert.equal(ref.life.weather,5);assert.equal(alt.life.weather,105);
  assert.deepEqual(ref.life.schedule,[]);assert.equal(alt.life.schedule.length,1);
  assert.deepEqual(ref.life.series.slice(0,2),alt.life.series.slice(0,2));
  assert.ok(alt.life.series[2].food<ref.life.series[2].food);
  h.config({...cfg,interval:3});
  assert.throws(()=>h.run('split'),/mismatch/);
  h.config({from:'split/present-27.json',present:28,reference:{year:29}});
  assert.equal(h.run('fork').used,2);
  assert.ok(h.read('fork','reference-29.json').equals(h.read('whole','reference-29.json')));
});

test('invalid futures fail before years run and damaged checkpoints are never reused',t=>{
  const h=sandbox(t),cfg={present:26,reference:{year:27}};
  h.config({...cfg,alternate:{year:27,events:[{kind:'crop',year:27,site:'bad'}]}});
  assert.throws(()=>h.run('bad'),/Check event/);
  assert.equal(fs.existsSync(h.file('bad','job.json')),false);
  h.config(cfg);
  h.run('broken',1);
  fs.appendFileSync(h.file('broken','present-26.json'),' ');
  assert.throws(()=>h.run('broken'),/digest mismatch/);
  assert.equal(fs.existsSync(h.file('broken','reference-27.json')),false);
});
