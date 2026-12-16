'use strict';
const $=id=>document.getElementById(id), E=Economy,fmt=n=>n.toLocaleString('en-US');
const label=g=>E.labels[E.goods.indexOf(g)];
const map=$('countryMap'),ctx=map.getContext('2d');
const terrain=document.createElement('canvas');
terrain.width=map.width;terrain.height=map.height;
let country,state,focus,timer,good='tools',scenario='base',xy;
let people,markets,plan=false,building=null;
const town=id=>markets.get(id).name;
const worker=id=>people.get(id);
const workerName=id=>worker(id).name+' · '+worker(id).house;
const sum=f=>state.markets.reduce((a,b)=>a+f(b),0);
const item=(g,n)=>n+' '+(n===1?({tools:'tool',boards:'board',iron:'iron bar',herbs:'herb',medicine:'remedy'}[g]||label(g).toLowerCase()):label(g).toLowerCase());
const list=o=>Object.entries(o).filter(([,n])=>n).map(([g,n])=>item(g,n)).join(' + ');
const townButton=id=>'<button data-town="'+id+'">'+town(id)+'</button>';

function draw() {
  ctx.drawImage(terrain,0,0);ctx.lineCap='round';ctx.lineJoin='round';
  const active=new Set(),mine=new Set();
  for(const a of state.cargo) if(a.g===good) for(const id of a.path) {
    active.add(id);
    if(a.from===focus||a.to===focus) mine.add(id);
  }
  const rank=r=>mine.has(Village.key(r))?2:active.has(Village.key(r))?1:0;
  for(const route of [...country.links].sort((a,b)=>rank(a)-rank(b))) {
    const place=rank(route);
    ctx.beginPath();
    for(const i of route.path) ctx.lineTo(...xy(i));
    ctx.strokeStyle=place?'#292719aa':'#283b2baa';ctx.lineWidth=place?8:3;ctx.stroke();
    ctx.strokeStyle=['#d5d3ae65','#ffcd73','#fff2a8'][place];
    ctx.lineWidth=[1.7,3.5,6][place];ctx.stroke();
  }
  const occupied=[];
  const dots=country.settlements.map(p=>{
    const m=markets.get(p.id),[x,y]=xy(p.cell);
    const made=m.work.some(q=>q.good===good),chosen=p.id===focus;
    ctx.beginPath();ctx.arc(x,y,chosen?15:made?10:6.5,0,2*Math.PI);
    ctx.fillStyle=m.missing[good]?'#ff825a':made?'#7ee3c7':'#ecdebb';
    ctx.strokeStyle='#11201c';ctx.lineWidth=3;ctx.fill();ctx.stroke();
    if(chosen) {ctx.beginPath();ctx.arc(x,y,21,0,2*Math.PI);ctx.strokeStyle='white';ctx.stroke();}
    return {x,y,name:m.name,priority:chosen?2:made?1:0};
  });
  for(const d of dots.sort((a,b)=>b.priority-a.priority)) {
    if(!d.priority&&occupied.length>15) continue;
    ctx.font=d.priority?'600 20px Segoe UI':'18px Segoe UI';
    const width=ctx.measureText(d.name).width+18;
    const x=Math.max(3,Math.min(map.width-width-3,d.x-width/2)),y=d.y<60?d.y+20:d.y-(d.priority===2?56:46);
    if(d.priority!==2) {
      if(occupied.some(b=>x<b.right+6&&x+width>b.x-6&&Math.abs(b.y-y)<34)) continue;
      if(dots.some(b=>b!==d&&b.x>x-12&&b.x<x+width+12&&b.y>y-12&&b.y<y+42)) continue;
    }
    occupied.push({x,y,right:x+width});
    ctx.fillStyle=d.priority===2?'#e9fcef':'#0c1c20d9';ctx.fillRect(x,y,width,30);
    ctx.fillStyle=d.priority===2?'#13252a':'#effff7';ctx.fillText(d.name,x+9,y+22);
  }
}

function drawHomes(m) {
  const village=state.villages[m.id];
  const producers=m.work.filter(a=>a.good===good);
  const home=producers.length?worker(producers[0].person).house:null;
  const b=village.blocks.find(q=>q.id===building)||village.blocks.find(q=>q.house===home)||village.blocks[0];
  VillageMap.paint($('plots').getContext('2d'),state,village,b.id);
  const locals=state.people.filter(p=>p.site===m.id&&p.house===b.house);
  const profile=locals.map(p=>{
    const w=m.work.find(a=>a.person===p.id);
    const task=w?(w.blocked||item(w.good,w.qty)):m.sick.includes(p.id)?'Ill':'';
    return '<div>'+p.name+' · '+p.job+'<span>'+task+'</span></div>';
  }).join('');
  $('house').innerHTML='<strong>'+m.name+' · '+(b.house||b.kind)+'</strong>'+
    '<p>'+b.material+' · built in year '+b.built+' · '+b.w*2+' × '+b.h*2+' m</p>'+
    (profile||'<div>'+m.stock[good]+' units of '+label(good).toLowerCase()+' in stock</div>')+
    '<p>Select a roof to inspect the household and its work.</p>';
}

function render() {
  people=new Map(state.people.map(p=>[p.id,p]));
  markets=new Map(state.markets.map(m=>[m.id,m]));
  const m=markets.get(focus);
  $('town').value=focus;$('good').value=good;
  $('date').textContent='Year '+state.year+' · Month '+((state.month-1)%12+1);
  $('month').value=state.month;
  $('prev').disabled=state.month<=1;$('next').disabled=state.month===120;
  const missing=sum(a=>a.missing[good]), makers=sum(a=>a.work.filter(w=>w.good===good).length);
  const totals=[['Workers · '+label(good).toLowerCase(),makers],['Units made',sum(a=>a.log.made[good])],
    ['Units on the road',state.cargo.filter(a=>a.g===good).reduce((a,b)=>a+b.qty,0)],['Unmet demand',missing],
    ['People short of food',sum(a=>a.hungry)],['Untreated illness',sum(a=>a.ill)]];
  $('totals').innerHTML=totals.map(([name,n],i)=>'<div><strong class="'+(n&&i>2?'low':'')+'">'+fmt(n)+'</strong>'+name+'</div>').join('');
  $('vitals').innerHTML='<strong>'+m.n+' residents</strong><span>'+fmt(m.cash)+' coins · Sales '+fmt(m.log.sales)+' · Purchases '+fmt(m.log.spent)+'</span>';
  $('inventory').innerHTML=E.goods.map(g=>'<tr data-good="'+g+'" class="'+(g===good?'current':'')+'"><td><button class="'+
    (m.missing[g]?'low':'')+'">'+label(g)+(m.missing[g]?' !':'')+'</button></td>'+
    [m.log.made[g],m.log.received[g],m.log.used[g],m.log.sent[g],m.stock[g],m.prices[g]].map(n=>'<td>'+fmt(n)+'</td>').join('')+'</tr>').join('');
  const [job,recipe]=Object.entries(E.recipes).find(([,r])=>r[0]===good);
  const maker=m.work.filter(w=>w.good===good), inputs=list(recipe[2]);
  const incoming=state.arrivals.filter(a=>a.to===focus&&a.g===good);
  const shortages=Object.entries(m.missing).filter(([,n])=>n);
  const supplier=incoming.map(a=>a.qty+' from '+town(a.from)).join(' · ');
  $('craft').innerHTML='<strong>'+job+'</strong> · '+(inputs?inputs+' → '+recipe[1]+' '+label(good).toLowerCase():'Local harvest or extraction')+
    '<p>'+(maker.length?(maker.length===1?workerName(maker[0].person):maker.length+' local workers')+' · '+
    (maker[0].blocked&&maker.length===1?maker[0].blocked:m.log.made[good]+' produced'):'No local producer')+
    (supplier?'<br>Delivered '+supplier:'')+'</p>Opening '+m.log.opening[good]+' · Spoiled '+m.log.waste[good]+
    ' · Reserve target '+m.needs[good]+(shortages.length?'<p class="low">Short of '+list(m.missing)+'</p>':'');
  const directory=$('peopleView').value==='country';
  const workers=directory?state.markets.flatMap(a=>a.work.filter(w=>w.good===good).map(w=>worker(w.person))):
    state.people.filter(p=>p.site===focus&&p.job!=='Child'&&p.job!=='Elder');
  $('workers').innerHTML=workers.sort((a,b)=>a.job.localeCompare(b.job)).map(p=>{
    const home=markets.get(p.site),work=home.work.find(q=>q.person===p.id);
    const job=work?(work.blocked||work.qty+' '+label(work.good).toLowerCase()):
      home.sick.includes(p.id)?'Ill':state.cargo.filter(a=>a.carrier===p.id).reduce((n,a)=>n+a.trips,0)+' trips';
    return '<tr><td>'+p.name+'<small>'+p.house+'</small></td><td>'+p.job+'<br>'+townButton(p.site)+'</td><td>'+job+
      (work&&list(work.inputs)?'<small>Used '+list(work.inputs)+'</small>':'')+'</td></tr>';
  }).join('')||'<tr><td colspan="3">No workers in this trade.</td></tr>';
  const local=$('filter').value==='local';
  const loads=state.cargo.filter(a=>local?a.from===focus||a.to===focus:a.g===good);
  $('loads').innerHTML=loads.map(a=>'<tr><td>'+item(a.g,a.qty)+'<small>'+workerName(a.carrier)+'</small></td><td>'+
    townButton(a.from)+' → '+townButton(a.to)+'</td><td>'+a.days+'</td><td>'+a.value+'</td></tr>').join('')||
    '<tr><td colspan="4">No dispatches this month.</td></tr>';
  $('mapArea').hidden=$('key').hidden=plan;
  $('households').hidden=!plan;
  $('viewTitle').textContent=plan?m.name:'Trade routes';
  $('plan').textContent=plan?'Trade routes':'Village plan';
  if(plan) drawHomes(m);else draw();
}

function stop() {clearInterval(timer);timer=null;$('play').textContent='Play';}
function seek(n) {
  if(!state||n<state.month) state=E.start(country);
  while(state.month<n) E.tick(country,state,{[scenario]:true});
  render();
}
function nearby(e) {
  const rect=map.getBoundingClientRect(),x=(e.clientX-rect.left)*map.width/rect.width,y=(e.clientY-rect.top)*map.height/rect.height;
  let best=28,found;
  for(const p of country.settlements) {
    const [a,b]=xy(p.cell),dist=Math.hypot(a-x,b-y);
    if(dist<best) {best=dist;found=p;}
  }
  return found;
}
function init() {
  try {
    const args=new URLSearchParams(location.search);
    $('generations').href='generations.html'+location.search;
    const seed=Number(args.get('seed')??5062);
    const world=Planet.create(seed);
    const center=args.has('lat')?{lat:Number(args.get('lat')),lon:Number(args.get('lon'))}:world.sites().get(5)||world.sites().get(2);
    const territory=Territory.build(world,center);
    $('back').href='index.html#'+[seed,2,7,center.lat,center.lon,.5,.5].join('/');
    const past=Settlement.run(territory,25).at(-1);
    country=Country.prepare(territory,past);
    const first=country.settlements[0];
    const pt=Territory.position(territory.center,first.cell);
    const name=world.cores[world.sample(pt.lat,pt.lon).core].name;
    $('country').textContent=name+' markets';
    $('description').textContent=fmt(country.area)+' km² · '+country.settlements.length+' villages · '+
      fmt(country.initial.people.length)+' residents · Seed '+seed;
    for(const g of E.goods) $('good').add(new Option(label(g),g));
    for(const p of [...country.settlements].sort((a,b)=>a.name.localeCompare(b.name))) $('town').add(new Option(p.name,p.id));
    xy=countryTerrain(terrain,country);
    state=E.start(country);
    while(state.month<24) E.tick(country,state);
    focus=state.markets.find(m=>m.log.made.tools>0)?.id||state.markets.find(m=>m.roles.includes('Toolsmith'))?.id||first.id;
    render();
    $('loading').hidden=true;$('ui').hidden=false;$('save').disabled=false;
  } catch(error) {
    $('loading').textContent=error.message+' · Return to the atlas and select a connected territory.';
    console.error(error);
  }
}
map.onclick=e=>{const p=nearby(e);if(p) {focus=p.id;render();}};
map.onpointermove=e=>{
  const p=nearby(e);$('tip').hidden=!p;
  if(p) {
    const [x,y]=xy(p.cell);
    $('tip').style.left=Math.max(15,Math.min(85,x/10))+'%';
    $('tip').style.top=Math.max(9,y/9.4)+'%';
    $('tip').textContent=p.name+' · '+markets.get(p.id).stock[good]+' '+label(good).toLowerCase();
  }
};
map.onpointerleave=()=>{$('tip').hidden=true;};
$('plan').onclick=()=>{plan=!plan;building=null;render();};
$('plots').onclick=e=>{
  const b=$('plots').getBoundingClientRect(),v=state.villages[focus];
  building=VillageMap.hit(v,(e.clientX-b.left)/b.width,(e.clientY-b.top)/b.height);
  drawHomes(markets.get(focus));
};
$('town').onchange=e=>{focus=e.target.value;building=null;render();};
$('good').onchange=e=>{good=e.target.value;building=null;render();};
$('peopleView').onchange=$('filter').onchange=render;
$('inventory').onclick=e=>{const row=e.target.closest('tr');if(row){good=row.dataset.good;building=null;render();}};
$('ui').onclick=e=>{const id=e.target.closest('[data-town]')?.dataset.town;if(id){focus=id;render();}};
$('scenario').onchange=e=>{stop();scenario=e.target.value;state=null;seek(Number($('month').value));};
$('month').onchange=e=>{stop();seek(Number(e.target.value));};
$('prev').onclick=()=>{stop();seek(state.month-1);};
$('next').onclick=()=>{stop();seek(state.month+1);};
$('play').onclick=()=>{
  if(timer) return stop();
  if(state.month===120) seek(1);
  $('play').textContent='Pause';
  timer=setInterval(()=>{seek(state.month+1);if(state.month>=120) stop();},750);
};
$('save').onclick=()=>{
  const a=document.createElement('a');
  a.href=URL.createObjectURL(new Blob([JSON.stringify({scenario,state})],{type:'application/json'}));
  a.download='strata-'+state.seed+'-'+scenario+'-month-'+state.month+'.json';a.click();
  setTimeout(()=>URL.revokeObjectURL(a.href),10000);
};
setTimeout(init,30);
