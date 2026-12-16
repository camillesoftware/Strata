'use strict';
const $ = id => document.getElementById(id);
const levels = ['planet','region','territory'];
const palette = [
  [-9500,'#06172c'],[-5200,'#102d49'],[-3400,'#1b4b6a'],[-1300,'#276889'],
  [-250,'#4597a7'],[0,'#83c5c5'],[1,'#60966c'],[240,'#528359'],[600,'#92a460'],
  [1050,'#d0ba78'],[1750,'#c09361'],[2500,'#9a7158'],[3400,'#c8b6a2'],[4300,'#f6f4ec'],[10000,'#ffffff']
];
const rockColors = ['#52668a','#e28e79','#9997bd','#e1b069','#72c9b7','#889c70','#c0799e','#b26349'];
const plateColors = ['#3a9398','#c37265','#8c83b9','#c19853','#4d89ba','#a2ae65','#c584ab','#599e7f',
  '#b47b49','#8b7898','#69b7c8','#b15579','#8b9dbe','#83ae8b','#c59e7e','#ccbd60'];
const boundaries = ['','#ff7255','#6cf7f3','#ffdf7b'];
const num = n => Math.round(n).toLocaleString('en-US');
const rgb = s => [1,3,5].map(i=>parseInt(s.slice(i,i+2),16));
const lithology = rockColors.map(rgb), plates = plateColors.map(rgb), contacts = boundaries.map(rgb);
const relief = [];
for(let j=1;j<palette.length;j++) {
  const [lo,start]=palette[j-1], [hi,end]=palette[j], a=rgb(start), b=rgb(end);
  for(let h=lo;h<=hi;h++) relief[h+9500]=a.map((v,i)=>v+(b[i]-v)*(h-lo)/(hi-lo));
}

function paint(canvas,frame,layer,preview=false) {
  const {width:w,rows:h,data,level}=frame, H=data.height, P=data.plate;
  const ctx=canvas.getContext('2d'), image=ctx.createImageData(w,h);
  const scale=[850,410,145][level]*(preview?1.6:1);
  for(let y=0,i=0;y<h;y++) {
    for(let x=0;x<w;x++,i++) {
      const l=x?i-1:level?i:i+w-1, r=x<w-1?i+1:level?i:i-w+1;
      const a=y?i-w:i,b=y<h-1?i+w:i;
      const z=H[i], sea=z<=0;
      const dx=H[r]-H[l], dy=H[b]-H[a];
      const slope=(dx*.82+dy*.58)/Math.sqrt(scale*scale+dx*dx+dy*dy);
      let face=relief[Math.max(0,Math.min(19500,z+9500))];
      let light=1+slope*(sea?.29:.62);
      const edge=sea&&(H[a]>0||H[l]>0||H[b]>0||H[r]>0);
      if(layer===1) {
        face=plates[P[i]];
        light=(sea?.52:1)+slope*.2;
        if(P[l]!==P[i]||P[r]!==P[i]||P[a]!==P[i]||P[b]!==P[i]) {
          face=contacts[data.margin[i]] || face;
          if(!data.margin[i]) face=[225,235,241];
          light=1.14;
        }
      } else if(layer===2) {
        face=lithology[data.rock[i]];
        light=(sea?.42:1)+slope*.3;
      }
      if(edge && layer!==1) {face=[140,209,199]; light=.93;}
      const grain=((Math.imul(i^(i<<12),1597334677)>>>24)/255-.5)*(sea?6:13);
      for(let j=0;j<3;j++) image.data[i*4+j]=face[j]*light+grain;
      image.data[i*4+3]=255;
    }
  }
  ctx.putImageData(image,0,0);
  if(preview) return;
  ctx.strokeStyle='rgba(216,242,255,.15)';
  ctx.beginPath();
  for(let x=w/12;x<w-.1;x+=w/12){ctx.moveTo(x+.5,0);ctx.lineTo(x+.5,h);}
  for(let y=h/6;y<h-.1;y+=h/6){ctx.moveTo(0,y+.5);ctx.lineTo(w,y+.5);}
  ctx.stroke();
}

let world, frame, level=0, layer=0, request=0, previewTimer;
let views=[], sites;
const map=$('map');
const coords = ({lat,lon}) => Math.abs(lat).toFixed(2)+'° '+(lat<0?'S':'N')+'  ·  '+
  Math.abs(lon).toFixed(2)+'° '+(lon<0?'W':'E');
const swatch = color => '<b class="swatch" style="background:'+color+'"></b>';
const widthText = k => num(k)+' × '+num(k/2)+' km';
let year=25;
let villageMode=false, selectedBuilding=null;
function currentPlan() {
  const view=views[2];
  return timeFrame().villages['cell-'+Territory.index(view.u,view.v)];
}
function timeFrame() {
  const view=views[2];
  view.years??=Settlement.run(view.survey,25);
  return view.years[year];
}
function focusVillage(view,cell) {
  const s=timeFrame();
  const town=Chronicle.places(s).find(t=>t.closed===null)||s.towns[0];
  const i=cell??view.survey.sites.find(p=>p.id===town?.site)?.cell;
  if(i!==undefined) {view.u=(i%400+.5)/400;view.v=((i/400|0)+.5)/200;}
}

function render() {
  const survey=views[level].survey;
  $('marketLink').href=survey?.start?'markets.html?seed='+world.seed+'&lat='+survey.center.lat+'&lon='+survey.center.lon:'markets.html?seed='+world.seed;
  $('generationsLink').href=$('marketLink').href.replace('markets.html','generations.html');
  if(layer===8&&!survey?.start) layer=7;
  const historical=layer===8;
  villageMode=historical&&villageMode&&!!currentPlan();
  $('planToggle').hidden=!historical;
  $('planToggle').textContent=villageMode?'Territory map':'Village plan';
  $('cursor').textContent='';
  document.querySelector('.compass').style.display=historical?'none':'';
  $('settlers').hidden=level===2;
  $('historyLayer').disabled=!survey?.start;
  $('surveyTools').hidden=level!==2;
  $('survey').hidden=level!==2||historical;
  $('timeline').hidden=$('village').hidden=$('records').hidden=$('saveYear').hidden=$('settlements').hidden=!historical;
  $('inspector').hidden=$('snapshot').hidden=$('candidates').hidden=$('target').hidden=historical;
  $('shortcut').hidden=level===2;
  if(!villageMode) {
    paint(map,frame,layer>=3?0:layer);
    if(layer>=3) Landscape.paint(map.getContext('2d'),survey,layer,frame);
  }
  if(historical) {
    if(villageMode) VillageMap.paint(map.getContext('2d'),timeFrame(),currentPlan(),selectedBuilding);
    else Chronicle.draw(map.getContext('2d'),survey,timeFrame());
    Chronicle.timeline(survey,timeFrame());
  }
  if(survey) {
    const menu=$('candidates');
    menu.replaceChildren(new Option(survey.sites.length?'Inspect a site…':'No candidate sites',''));
    menu.options[0].disabled=true;
    menu.disabled=!survey.sites.length;
    survey.sites.forEach((p,k)=>menu.add(new Option((p.id===survey.start?'★ ':'')+
      'Site '+(k+1)+' · '+survey.legend.sites[p.type],String(p.cell))));
    $('readiness').textContent=survey.start?'Ready for history':'No connected starting sites';
    $('counts').textContent=survey.sites.length+' candidate sites  ·  '+survey.routes.length+
      ' possible walking routes  ·  1 km survey grid';
  }
  $('labels').replaceChildren();
  if(!level && layer!==1) {
    for(const c of world.cores) {
      const label=document.createElement('span');
      label.textContent=c.name;
      label.style.left=Math.min(93,Math.max(7,50+c.lon/3.6))+'%';
      label.style.top=Math.min(92,Math.max(8,50-c.lat/1.8))+'%';
      $('labels').append(label);
    }
  }
  const scale=[5000,500,50][level];
  $('scale').textContent=villageMode?'20 m':num(scale)+' km';
  $('scale').style.width=(villageMode?100*20/144:100*scale/Planet.widths[level])+'%';
  $('scale').title='Distance at the map center';
  if(!layer) {
    const ramp=palette.map(([n,color])=>color+' '+Math.max(0,Math.min(100,50+n/100))+'%');
    $('legend').innerHTML='<strong>Elevation (m)</strong><div><i style="background:linear-gradient(to right,'+ramp.join(',')+')"></i>'+
      [-5000,-2500,0,2500,5000].map(n=>'<span>'+num(n)+'</span>').join('')+'</div>';
  } else if(historical) {
    const items=villageMode?[['#cea05e','Home'],['#b9603b','Farm building'],['#e6c88b','Active lane'],['#cabb80','Old trace']]:
      [['#7aefcd','Inhabited'],['#f5b27e','Abandoned'],['#ffce7d','Road'],['#f7e6bb','Footpath'],['#d3c69f','Old trace']];
    $('legend').innerHTML=items.map(([c,n])=>'<span>'+swatch(c)+n+'</span>').join('');
  } else {
    const [colors,titles]=layer>=3?Landscape.key(survey,layer):layer===1?
      [boundaries.slice(1),Planet.margins.slice(1)]:[rockColors,Planet.rocks];
    $('legend').innerHTML=(layer===1?'<strong>Boundaries</strong>':'')+titles.map((name,i)=>
      '<span>'+swatch(colors[i])+name+'</span>').join('');
  }
  $('stats').textContent=(level?widthText(Planet.widths[level]):world.plateCount+' plates   ·   '+world.cores.length+' continental cores')+
    '   ·   '+(frame.land*100).toFixed(1)+'% land';
  $('hint').lastChild.textContent=historical?'Select a settlement or jump to an event below':'Click the map to select a site';
  if(villageMode) {
    $('stats').textContent='144 × 72 m · 2 m cells';
    $('hint').lastChild.textContent='Select a building, foundation or lane';
  }
  $('explore').firstElementChild.textContent=level===2?'Recenter territory':'Explore '+levels[level+1];
  document.querySelectorAll('[data-layer]').forEach(b=>b.setAttribute('aria-pressed',Number(b.dataset.layer)===layer));
  inspect();
}

// Trace the next view on the current projection, including dateline crossings.
function footprint(point) {
  const ctx=$('outline').getContext('2d'), w=map.width,h=map.height;
  ctx.clearRect(0,0,w,h);
  if(level===2) return;
  ctx.beginPath();
  let prev;
  for(let i=0;i<=128;i++) {
    const t=i/32;
    const u=Math.min(1,t,Math.max(0,3-t)),v=Math.max(0,Math.min(1,t-1,4-t));
    const p=Planet.project(level+1,point,u,v);
    const q=Planet.position(level,frame.center,p);
    if(prev) {
      const shift=level?0:Math.round(q.u-prev.u);
      ctx.moveTo((prev.u+shift)*w,prev.v*h);
      ctx.lineTo(q.u*w,q.v*h);
      if(shift) {
        ctx.moveTo(prev.u*w,prev.v*h);
        ctx.lineTo((q.u-shift)*w,q.v*h);
      }
    }
    prev=q;
  }
  ctx.lineCap='round';
  ctx.strokeStyle='#32241395';ctx.lineWidth=5;ctx.stroke();
  ctx.strokeStyle='#ffdb89';ctx.lineWidth=2.8;ctx.stroke();
}

function inspect() {
  const {u,v}=views[level], point=Planet.project(level,frame.center,u,v);
  const p=world.sample(point.lat,point.lon);
  const target=$('target'), next=Math.min(2,level+1);
  target.style.left=u*100+'%'; target.style.top=v*100+'%';
  footprint(point);
  const state=[world.seed,level,layer,frame.center.lat,frame.center.lon,u,v];
  if(layer===8) state.push(year);
  if(villageMode) state.push(1);
  history.replaceState(null,'','#'+state.join('/'));
  if(layer===8) {
    clearTimeout(previewTimer);
    Chronicle.inspect(views[2].survey,timeFrame(),Territory.index(u,v),villageMode,selectedBuilding);
    return;
  }
  $('place').textContent=world.cores[p.core].name+(p.height<=0?' Sea':'');
  $('location').textContent=coords(point);
  $('elevation').textContent=num(p.height)+' m';
  $('structure').textContent=Planet.settings[p.setting];
  $('rock').innerHTML=swatch(rockColors[p.rock])+Planet.rocks[p.rock];
  $('plate').innerHTML=swatch(plateColors[p.plate])+'P'+String(p.plate+1).padStart(2,'0')+
    (p.margin?' · '+Planet.margins[p.margin]:'');
  $('size').textContent=widthText(Planet.widths[next]);
  $('cellInfo').hidden=layer<3;
  $('preview').parentElement.hidden=layer>=3;
  if(level===2) {
    const t=views[2].survey, i=Territory.index(u,v);
    $('facts').innerHTML=Landscape.details(t,i);
    $('candidates').value=t.sites.some(p=>p.cell===i)?String(i):'';
    if(layer>=3) {
      const d=t.data,site=t.sites.find(p=>p.cell===i);
      const topic=site?'Site '+(t.sites.indexOf(site)+1)+' · '+t.legend.sites[site.type]:Ecology.biomes[d.biome[i]];
      const line=site?site.catchment.ore+' ore cells within 4 km':Ecology.minerals[d.mineral[i]]+' · '+d.stock[i]+' units';
      $('cellInfo').innerHTML='<strong>'+topic+'</strong>'+Ecology.water[d.water[i]]+' · '+num(d.rain[i])+' mm/yr<br>'+
        (site||d.mineral[i]?line:'Mean temperature · '+d.temp[i]/10+' °C');
      $('place').textContent=world.cores[p.core].name+(d.water[i]===1?' Sea':'');
      $('elevation').textContent=num(t.data.height[i])+' m';
      $('rock').innerHTML=swatch(rockColors[t.data.rock[i]])+Planet.rocks[t.data.rock[i]];
      $('structure').textContent=Planet.settings[t.data.setting[i]];
    }
  }
  clearTimeout(previewTimer);
  if(layer>=3) return;
  previewTimer=setTimeout(()=>{
    paint($('preview'),Planet.grid(world,next,point,480),layer>=3?0:layer,true);
  },45);
}

function select(u,v) {
  if(!$('busy').hidden) return;
  Object.assign(views[level],{u:Math.min(1,Math.max(0,u)),v:Math.min(1,Math.max(0,v))});
  views.length=level+1;
  inspect();
}

async function navigate(to,recenter=false,focusStart=false) {
  const token=++request;
  clearTimeout(previewTimer);
  if(recenter) {
    const {u,v,center}=views[level];
    const site=Planet.project(level,center,u,v);
    const parent=views[1], pos=Planet.position(1,parent.center,site);
    if(pos.u<0 || pos.u>1 || pos.v<0 || pos.v>1) {
      Object.assign(views[0],Planet.position(0,views[0].center,site));
      views[1]={center:site,u:.5,v:.5};
    } else Object.assign(parent,pos);
    views[level]={center:site,u:.5,v:.5};
  }
  while(views.length<=to) {
    const parent=views.length-1, {u,v,center}=views[parent];
    views.push({center:Planet.project(parent,center,u,v),u:.5,v:.5});
  }
  level=to;
  if(level!==2 && layer>=3) layer=0;
  $('surveyTools').hidden=$('survey').hidden=true;
  $('village').hidden=$('records').hidden=$('timeline').hidden=true;
  $('inspector').hidden=false;
  $('target').hidden=false;
  $('shortcut').hidden=true;
  $('settlers').hidden=true;
  $('busy').hidden=false;
  $('cursor').textContent='';
  $('sites').disabled=$('explore').disabled=$('export').disabled=true;
  document.querySelectorAll('[data-level]').forEach(b=>{
    if(Number(b.dataset.level)===level) b.setAttribute('aria-current','step');
    else b.removeAttribute('aria-current');
  });
  const view=views[to];
  if(!view.frame) {
    const generator=Planet.rows(world,to,view.center,map.width);
    let start=performance.now();
    for(;;) {
      const part=generator.next();
      if(part.done) {view.frame=part.value;break;}
      if(performance.now()-start>36) {
        $('busy').textContent='Generating '+levels[to]+' · '+Math.round(part.value*100)+'%';
        await new Promise(resolve=>setTimeout(resolve,0));
        if(token!==request) return;
        start=performance.now();
      }
    }
  }
  if(level===2 && !view.survey) {
    $('busy').textContent='Surveying water, habitats and paths…';
    await new Promise(resolve=>setTimeout(resolve,20));
    if(token!==request) return;
    view.survey=Territory.build(world,view.center);
  }
  if(focusStart && view.survey?.start) {
    const i=view.survey.sites.find(p=>p.id===view.survey.start).cell;
    view.u=(i%400+.5)/400;
    view.v=((i/400|0)+.5)/200;
    if(layer===8) focusVillage(view);
  }
  frame=view.frame;
  render();
  $('busy').hidden=true;
  $('sites').disabled=$('explore').disabled=$('export').disabled=false;
}

function jump(point,to,focusStart=false) {
  const center={lat:0,lon:0};
  views=[{center,...Planet.position(0,center,point),frame:views[0]?.frame}];
  navigate(to,false,focusStart);
}

function generate(seed,bookmark) {
  world=Planet.create(seed);
  views=[];
  sites=world.sites();
  $('demo').textContent=sites.has(5)?'Explore the rift valley →':'Survey territory →';
  const menu=$('sites');
  menu.replaceChildren(new Option('Jump to…',''));
  menu.options[0].disabled=true;
  Planet.settings.forEach((name,i)=>{
    if(sites.has(i)) menu.add(new Option(name,String(i)));
  });
  menu.selectedIndex=0;
  $('seed').value=world.seed;
  $('generate').hidden=true;
  if(bookmark) {
    year=bookmark[7]??25;
    villageMode=bookmark[8]===1;
    const [,to,mode,lat,lon,u,v]=bookmark;
    layer=mode;
    const center={lat,lon};
    views=[{center:{lat:0,lon:0},...Planet.position(0,{lat:0,lon:0},center)}];
    if(to===2) views.push({center,u:.5,v:.5});
    views[to]={center,u,v};
    navigate(to);
  } else {
    jump(world.seed===5062?{lat:42,lon:-102}:sites.get(3)||sites.get(2)||sites.values().next().value,0);
  }
}

$('sites').onchange=e=>{
  jump(sites.get(Number(e.target.value)),level);
  e.target.selectedIndex=0;
};
$('demo').onclick=()=>{
  layer=7;
  jump(sites.get(5)||sites.get(2)||sites.values().next().value,2,true);
};
$('settlers').onclick=()=>{
  year=25;
  layer=8;
  jump(sites.get(5)||sites.get(2)||sites.values().next().value,2,true);
};
function changeYear(value,cell) {
  year=Math.max(0,Math.min(25,value));
  const view=views[2],i=Territory.index(view.u,view.v);
  const keep=Chronicle.places(timeFrame()).some(t=>view.survey.sites.find(p=>p.id===t.site).cell===i);
  if(cell!==undefined||!keep) focusVillage(view,cell);
  render();
}
$('year').oninput=e=>changeYear(Number(e.target.value));
$('earlier').onclick=()=>changeYear(year-1);
$('later').onclick=()=>changeYear(year+1);
$('settlements').onchange=e=>pickSite(Number(e.target.value));
$('planToggle').onclick=()=>{
  villageMode=!villageMode;
  selectedBuilding=null;
  render();
};
$('village').onclick=e=>{
  if(e.target.closest('.openPlan')) $('planToggle').click();
};
$('events').onclick=e=>{
  const b=e.target.closest('button');
  if(b) changeYear(Number(b.dataset.year),Number(b.dataset.cell));
};
function pickSite(i) {
  if(villageMode) {
    selectedBuilding=null;
    focusVillage(views[2],i);
    render();
    return;
  }
  select((i%400+.5)/400,((i/400|0)+.5)/200);
}
$('candidates').onchange=e=>{
  pickSite(Number(e.target.value));
  if(layer!==7) {layer=7;render();}
};

function uv(event) {
  const box=map.getBoundingClientRect();
  return [(event.clientX-box.left)/box.width,(event.clientY-box.top)/box.height];
}
map.onclick=e=>{
  const [u,v]=uv(e);
  if(!$('busy').hidden) return;
  if(villageMode) {
    selectedBuilding=VillageMap.hit(currentPlan(),u,v);
    VillageMap.paint(map.getContext('2d'),timeFrame(),currentPlan(),selectedBuilding);
    inspect();
    return;
  }
  if(level===2 && layer>=7 && $('busy').hidden) {
    const hit=views[2].survey.sites.find(p=>(layer!==8||timeFrame().towns.some(t=>t.site===p.id))&&Math.hypot(p.cell%400+.5-u*400,
      (p.cell/400|0)+.5-v*200)<(layer===8?9:5));
    if(hit) return pickSite(hit.cell);
  }
  select(u,v);
};
map.onpointermove=e=>{
  if($('busy').hidden&&!villageMode) $('cursor').textContent=coords(Planet.project(level,frame.center,...uv(e)));
};
map.onpointerleave=()=>{$('cursor').textContent='';};
map.onkeydown=e=>{
  if(villageMode) {
    if(e.key==='Escape') $('planToggle').click();
    if(e.key.startsWith('Arrow')) {
      e.preventDefault();
      const all=currentPlan().blocks, idx=all.findIndex(b=>b.id===selectedBuilding);
      selectedBuilding=all[(idx+all.length+(['ArrowLeft','ArrowUp'].includes(e.key)?-1:1))%all.length].id;
      render();
    }
    return;
  }
  const {u,v}=views[level];
  if(e.key==='Enter') $('explore').click();
  if(!e.key.startsWith('Arrow')) return;
  e.preventDefault();
  const step=e.shiftKey?.05:.005;
  select(u+step*((e.key==='ArrowRight')-(e.key==='ArrowLeft')),v+step*((e.key==='ArrowDown')-(e.key==='ArrowUp')));
};
$('explore').onclick=()=>navigate(Math.min(level+1,2),level===2);
document.querySelectorAll('[data-level]').forEach(b=>b.onclick=()=>navigate(Number(b.dataset.level)));
document.querySelectorAll('[data-layer]').forEach(b=>b.onclick=()=>{
  layer=Number(b.dataset.layer);
  if(layer===8) focusVillage(views[2]);
  if($('busy').hidden) render();
});
$('seed').oninput=()=>{
  $('seed').setCustomValidity(Number($('seed').value)>4294967295?'Maximum seed is 4294967295':'');
  $('generate').hidden=$('seed').value===String(world.seed);
};
$('seedForm').onsubmit=e=>{e.preventDefault();generate(Number($('seed').value));};
$('random').onclick=()=>{
  $('seed').setCustomValidity('');
  generate(crypto.getRandomValues(new Uint32Array(1))[0]);
};
function download(snapshot,historySave=false) {
  const text=historySave?JSON.stringify(timeFrame()):snapshot?Territory.serialize(views[2].survey):Planet.serialize(world,frame);
  const file=new Blob([text],{type:'application/json'});
  const a=document.createElement('a');
  a.href=URL.createObjectURL(file);
  a.download='strata-'+world.seed+'-'+(historySave?'year-'+year:snapshot?'physical':levels[level])+'-'+frame.center.lat.toFixed(3)+'-'+frame.center.lon.toFixed(3)+'.json';
  a.click();
  setTimeout(()=>URL.revokeObjectURL(a.href),10000);
}
$('export').onclick=()=>download(false);
$('snapshot').onclick=()=>download(true);
$('saveYear').onclick=()=>download(false,true);
const bookmark=location.hash.slice(1).split('/').map(Number);
const [seed,to,mode,lat,lon,u,v]=bookmark;
if((bookmark.length===7||[8,9].includes(bookmark.length)&&Number.isInteger(bookmark[7])&&bookmark[7]>=0&&bookmark[7]<=25) && bookmark.every(Number.isFinite) && (seed>>>0)===seed &&
  [0,1,2].includes(to) && Number.isInteger(mode) && mode>=0 && mode<=(to===2?8:2) && Math.abs(lat)<=90 && Math.abs(lon)<=180 &&
  u>=0 && u<=1 && v>=0 && v<=1 && (to || (!lat && !lon))) generate(seed,bookmark);
else generate(5062);
