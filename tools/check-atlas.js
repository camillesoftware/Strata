'use strict';
// Optional local browser checks. Requires Playwright and Chrome on the test host.
const {chromium}=require('playwright');
const assert=require('node:assert/strict'),path=require('node:path'),fs=require('node:fs');
(async()=>{
const browser=await chromium.launch({channel:'chrome',headless:true});
try{
  const page=await browser.newPage({viewport:{width:1440,height:1020},acceptDownloads:true});
  page.setDefaultTimeout(14000);
  const errors=[];page.on('pageerror',e=>{console.error(e);errors.push(e.message)});
  await page.goto(require('node:url').pathToFileURL(path.resolve('survey.html')).href);
  await page.waitForSelector('#check:enabled');
  const outcome=page.locator('#outcome');
  assert.match(await outcome.innerText(),/uncertain/);
  await page.focus('#map');await page.keyboard.press('r');
  assert.match(await outcome.innerText(),/31,799/);
  const tree=await page.locator('body').ariaSnapshot();
  let last=-1;
  for(const label of ['button "Options"','button "Save land','heading "Western strait"','region "Terrain"','spinbutton "Cell"','heading "Check a crossing"','spinbutton "From cell"','spinbutton "To cell"']){
    const i=tree.indexOf(label,last+1);
    assert.ok(i>last,'Missing or out of order in the accessibility tree: '+label);
    last=i;
  }
  await page.getByRole('button',{name:/Inspect barrier/}).click();
  assert.equal(await page.inputValue('#cell'),'32200');
  assert.match(await page.innerText('#cellLabel'),/Sea/);
  const map=page.locator('#map');
  const bounds=await map.boundingBox();
  await map.click({position:{x:bounds.width*.6,y:bounds.height*.4},modifiers:['Shift']});
  assert.equal(await page.inputValue('#cell'),await page.inputValue('#to'));
  assert.notEqual(await page.inputValue('#to'),'51000');
  await page.click('#settings');
  await page.keyboard.press('Escape');
  assert.equal(await page.evaluate(()=>document.activeElement.id),'settings');
  await page.focus('#map');
  await page.keyboard.press('Enter');
  assert.equal(await page.evaluate(()=>document.activeElement.id),'cell');
  await page.fill('#cell','51000');
  await page.keyboard.press('Enter');
  await page.click('#end');
  assert.equal(await page.inputValue('#to'),'51000');
  await page.focus('#map');
  await page.keyboard.press('Escape');
  await page.selectOption('#routes','11220,6474');
  assert.match(await outcome.innerText(),/uncertain/);
  await page.click('#check');
  assert.match(await outcome.innerText(),/1,375 minutes/);
  for(const layer of ['rock','water','relief'])await page.click('[data-layer="'+layer+'"]');
  await page.focus('#map');await page.keyboard.press('Shift+ArrowRight');
  assert.equal(await page.inputValue('#cell'),'11230');
  await page.click('#settings');await page.selectOption('#size','200%');await page.fill('#binding','W');await page.check('#contrast');await page.click('#optionsForm button.primary');
  await page.focus('#map');await page.keyboard.press('w');
  assert.match(await outcome.innerText(),/1,375 minutes/);
  for(const width of [2560,2558,1880,1878,1280,1279,940,939,520,390]){
    await page.setViewportSize({width,height:920});
    const over=await page.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
    assert.equal(over,0,'Horizontal overflow at '+width);
  }
  await page.click('#settings');await page.selectOption('#size','100%');await page.uncheck('#contrast');await page.click('#optionsForm button.primary');
  await page.setViewportSize({width:1440,height:960});
  for(const key of ['rift','basin','sea']){
    await page.selectOption('#preset',key);await page.waitForSelector('#check:enabled');console.log(key,await page.innerText('#status'));
    const dl=page.waitForEvent('download');await page.click('#save');
    const download=await dl;
    const f=await download.path();
    const raw=fs.readFileSync(f);
    if(key==='sea')assert.equal(JSON.parse(raw).start,null);
    else assert(raw.equals(fs.readFileSync('_bmad-output/worlds/5062-'+key+'.json')));
    await page.setInputFiles('#upload',f);await page.waitForSelector('#check:enabled');
    assert.equal(await page.innerText('#title'),'Imported land');
  }
  await page.setInputFiles('#upload',{name:'bad.json',mimeType:'application/json',buffer:Buffer.from('{}')});
  await page.waitForSelector('#status.error');
  assert.match(await page.innerText('#identity'),/5062/);
  console.log('Browser checks passed');
  assert.deepEqual(errors,[]);
}finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
