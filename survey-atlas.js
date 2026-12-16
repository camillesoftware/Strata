'use strict';
(() => {
  const $=id=>document.getElementById(id), canvas=$('map'), ctx=canvas.getContext('2d');
  const terrain=document.createElement('canvas');
  terrain.width=1200; terrain.height=600;
  const palette=['#456578','#be9670','#9c849d','#e1b576','#c9caaa','#728484','#7f9a70','#c77d5d'];
  const relief=[['Sea','#205371'],['Lowland','#778968'],['Upland','#ab986d'],['Ridge','#d4c3ac']];
  let t,layer='relief',cell=29000,zoom=1,result=null,box,request=0,busy=false,shortcut='r';
  const fmt=n=>n.toLocaleString('en-US');
  function element(tag,text) {
    const el=document.createElement(tag);
    el.textContent=text;
    return el;
  }
  function say(text,error=false) {
    $('status').classList.toggle('error',error);
    $('status').textContent=text;
  }
  function lock(on) {
    busy=on;
    for(const id of ['save','check','minus','plus','fit','routes','from','to','start','end','cell']) $(id).disabled=on;
  }
  function paint(){
    const d=t.data, g=terrain.getContext('2d'), pixels=g.createImageData(1200,600);
    const rock=palette.map(hex=>[1,3,5].map(i=>parseInt(hex.slice(i,i+2),16)));
    for(let y=0;y<600;y++) for(let x=0;x<1200;x++){
      const i=Math.floor(y/3)*400+Math.floor(x/3),k=(y*1200+x)*4;
      const h=d.height[i], water=d.water[i],sea=water===1;
      const left=i%400?i-1:i,up=i>=400?i-400:i;
      let base,shade=0;
      if(layer==='rock'&&!sea) base=rock[d.rock[i]];
      else if(sea){
        const depth=Math.min(1,Math.sqrt(-h/2800));
        base=[37-23*depth,98-63*depth,125-70*depth];
        if(d.height[left]>0||d.height[up]>0)shade=32;
        if(Math.floor(h/500)!==Math.floor(d.height[left]/500)&&x%3===0)shade+=9;
      }else if(water>=2&&water<=4) base=[98,185,211];
      else if(layer==='water') base=[71,95,87];
      else{
        const z=Math.min(1,h/2600), forest=Math.min(1,d.rain[i]/1800);
        base=[155+78*z-53*forest,151+64*z-12*forest,100+102*z-4*forest];
      }
      const slope=(2*h-d.height[left]-d.height[up])/(sea?600:175);
      shade+=Math.tanh(slope)*(sea?8:37);
      if(!sea&&layer!=='rock'&&Math.floor(h/250)!==Math.floor(d.height[up]/250)&&y%3===0) shade-=18;
      for(let c=0;c<3;c++)pixels.data[k+c]=base[c]+shade;
      pixels.data[k+3]=255;
    }
    g.putImageData(pixels,0,0);
    let keys=layer==='rock'?PNames():layer==='water'?[['Sea','#205371'],['Land','#475f57'],['Inland water','#62b9d3']]:relief;
    $('legend').replaceChildren(...keys.map(([text,color])=>{
      const key=element('span',text),tile=element('i','');
      tile.style.background=color;key.className='key';key.prepend(tile);return key;
    }),element('span','◎ Selected cell'));
  }
  function PNames(){return Planet.rocks.map((name,i)=>[name,palette[i]])}
  function pair(){return [$('from').valueAsNumber,$('to').valueAsNumber]}
  function draw(){
    if(!t)return;
    const w=400/zoom,h=200/zoom;
    const x=Math.min(400-w,Math.max(0,cell%400+.5-w/2));
    const y=Math.min(200-h,Math.max(0,Math.floor(cell/400)+.5-h/2));
    box={x,y,w,h};
    const scale=4*zoom;
    const point=i=>[(i%400+.5-x)*scale,(Math.floor(i/400)+.5-y)*scale];
    ctx.drawImage(terrain,x*3,y*3,w*3,h*3,0,0,1600,800);
    ctx.lineJoin='round';ctx.textAlign='center';ctx.textBaseline='middle';
    const [a,b]=pair();
    function line(cells,width,color,dash=[]){
      ctx.beginPath();
      for(const i of cells)ctx.lineTo(...point(i));
      ctx.strokeStyle=color;ctx.lineWidth=width;ctx.setLineDash(dash);ctx.stroke();ctx.setLineDash([]);
    }
    if(result?.path){
      line(result.path,13,'#0c131b');line(result.path,6,'#7ee3c7');
    } else if([a,b].every(valid)){
      line([a,b],7,'#0c131b',[14,12]);line([a,b],3,'#ffd072',[14,12]);
    }
    function mark(i,label,fill) {
      if(!valid(i))return;
      let [cx,cy]=point(i);
      if(label==='×' && [a,b].filter(valid).some(p=>{
        const [px,py]=point(p);
        return Math.hypot(cx-px,cy-py)<68;
      })){
        const side=cx<1450?1:-1;
        ctx.setLineDash([]);
        ctx.beginPath();ctx.moveTo(cx,cy);ctx.lineTo(cx+side*86,cy);
        ctx.strokeStyle='#0c131b';ctx.lineWidth=8;ctx.stroke();
        ctx.strokeStyle=fill;ctx.lineWidth=3;ctx.stroke();
        cx+=side*86;
      }
      ctx.fillStyle='#0c131b';ctx.strokeStyle=fill;ctx.lineWidth=4;
      ctx.beginPath();ctx.arc(cx,cy,23,0,2*Math.PI);ctx.fill();ctx.stroke();
      ctx.font='bold 28px Segoe UI';ctx.fillStyle=fill;ctx.fillText(label,cx,cy);
    }
    mark(result?.barrier,'×','#ffaa96');
    mark(a,'A','#fff');mark(b,'B','#fff');
    const [cx,cy]=point(cell);
    for(const [width,color] of [[9,'#0c131b'],[4,'#ffd072']]){
      ctx.lineWidth=width;ctx.strokeStyle=color;
      ctx.beginPath();ctx.arc(cx,cy,32,0,2*Math.PI);ctx.stroke();
    }
    const km=50/zoom;
    ctx.fillStyle='#0c131b';ctx.fillRect(26,722,240,58);
    ctx.fillStyle='#fff';ctx.font='23px Consolas';ctx.fillText(km+' km',146,742);
    ctx.fillRect(46,764,200,3);ctx.fillRect(46,756,3,11);ctx.fillRect(243,756,3,11);
    ctx.fillStyle='#0c131b';ctx.fillRect(1500,22,72,78);ctx.fillStyle='#fff';
    ctx.font='bold 25px Segoe UI';ctx.fillText('▲',1536,46);ctx.fillText('N',1536,78);
    $('fit').textContent=zoom===1?'Fit':zoom+'× · Fit';
  }
  function valid(n){return Number.isInteger(n)&&n>=0&&n<80000}
  function select(i){
    if(!t||!valid(i))return;
    cell=i;$('cell').value=i;
    const d=t.data,pt=Territory.position(t.center,i);
    $('cellLabel').textContent='Cell '+i+' · '+t.legend.water[d.water[i]];
    const values=[['Elevation',fmt(d.height[i])+' m'],['Bedrock',Planet.rocks[d.rock[i]]],
      ['Rainfall',fmt(d.rain[i])+' mm/yr'],['Walking cost',d.cost[i]?d.cost[i]+' min/km':'Impassable'],
      ['Latitude',pt.lat.toFixed(4)+'°'],['Longitude',pt.lon.toFixed(4)+'°'],
      ['Soil',t.legend.soils[d.soil[i]]],['Habitat',t.legend.biomes[d.biome[i]]]];
    $('facts').replaceChildren(...values.map(([name,value])=>{
      const row=document.createElement('div');row.append(element('dt',name),element('dd',value));return row;
    }));
    draw();
  }
  function inspectRoute(test=false) {
    if(!t||busy)return;
    const [a,b]=pair(), out=$('outcome'),more=$('routeDetails');
    more.replaceChildren();
    result=test&&valid(a)&&valid(b)?Crossing.walk(t,a,b):null;
    const state=result?.state||'unknown';
    out.dataset.kind=state;
    let title='? Passage uncertain',reason='The dashed line joins your endpoints. Check local terrain before assuming a route exists.';
    const jump=(i,name)=>{
      const btn=element('button',name+' · '+i);
      btn.onclick=()=>{select(i);canvas.focus()};more.append(btn);
    };
    if(state==='passable'){
      title='✓ Passable on foot';
      reason=fmt(result.minutes)+' minutes · '+(result.path.length-1)+' walking steps. The solid line follows verified ground within this survey.';
      const details=document.createElement('details'),list=document.createElement('ol');
      details.append(element('summary','Walking directions'),list);
      result.path.forEach((i,n)=>list.append(element('li','Cell '+i+(n?' · '+Territory.step(t.data,result.path[n-1],i)+' min':' · Start'))));
      more.append(details);
    } else if(result){
      const i=result.barrier;
      title=state==='blocked'?'× No local crossing':'× Inaccessible endpoint';
      reason=state==='blocked'?'No path to B among '+fmt(result.reached)+' reachable cells. ':'Choose a walkable start and destination. ';
      if(valid(i)){
        reason+='Cell '+i+' · '+t.legend.water[t.data.water[i]]+', '+t.data.height[i]+' m. '+(t.data.water[i]===1?'Open sea stops walking.':'This cell has no walking access.');
        jump(i,'Inspect barrier');
      }
    }
    if(valid(a))jump(a,'A');
    if(valid(b))jump(b,'B');
    out.replaceChildren(element('h2',title),element('p',reason));draw();
  }
  function showSamples(){
    $('samples').replaceChildren(...Crossing.samples(t).map(({width,heights,linked})=>{
      const group=document.createElement('div'), grid=document.createElement('div');
      grid.className='pixels';grid.style.gridTemplateColumns='repeat('+(width/720)+',1fr)';
      for(const height of heights){
        const el=element('span',(height>0?'Land ':'Sea ')+height);if(height<=0)el.className='sea';grid.append(el);
      }
      group.append(element('strong',width.toLocaleString('en-US')+' px wide'),grid,element('small',linked?'Possible link':'No shared dry edge'));
      return group;
    }));
  }
  function present(survey,title,key) {
    const info=Territory.validate(survey);
    if(!['water','biomes','soils'].every(k=>Array.isArray(survey.legend?.[k]) &&
       survey.legend[k].every(v=>typeof v==='string'))) throw Error('Invalid survey legend.');
    if(survey.data.cost.some(n=>n<0))throw Error('Invalid walking cost.');
    t=survey;zoom=1;result=null;
    const strait=t.id==='1/5062/-8/-126.75';
    $('title').textContent=title;
    $('tag').textContent='Seed '+t.seed+' · '+t.center.lat+'°, '+t.center.lon+'°';
    $('identity').textContent='Survey '+t.id+' · 400 × 200 km · 1 km cells';
    const menu=$('preset');
    const old=menu.querySelector('option[value="other"]');
    if(old)old.remove();
    if(key==='other')menu.add(new Option(title,key));
    menu.dataset.current=key;
    menu.value=key;
    say(t.sites.length+' candidate sites · '+t.routes.length+' corridors · '+(info.ready?'Connected start available':'No connected start. Land can still be saved.')+' · No residents or roads');
    const options=[];
    if(strait)options.push(new Option('Strait · north to south','29000,51000'));
    t.routes.forEach(r=>options.push(new Option((r.from==='cell-11220'&&r.to==='cell-6474'?'Inland · ':'')+r.path[0]+' → '+r.path.at(-1),r.path[0]+','+r.path.at(-1))));
    options.push(new Option('Custom endpoints','custom'));
    $('routes').replaceChildren(...options);
    $('from').value=39799;$('to').value=40200;
    lock(false);paint();showSamples();chooseRoute();
  }
  function chooseRoute(){
    if(!t||busy)return;
    const v=$('routes').value;
    if(v!=='custom')[$('from').value,$('to').value]=v.split(',');
    zoom=1;select(valid(pair()[0])?pair()[0]:cell);inspectRoute();
  }
  async function load(make,title,key) {
    const id=++request, prior=t;
    lock(true);say('Preparing '+title+'…');
    try{
      await new Promise(resolve=>setTimeout(resolve,35));
      if(id!==request)return;
      const next=await make();
      if(id!==request)return;
      present(next,title,key);
    }catch(e){
      if(id!==request)return;
      t=prior;
      $('preset').value=$('preset').dataset.current||'strait';
      say('Could not open survey. '+e.message,true);
      lock(!t);
    }
  }
  function preset(){
    const key=$('preset').value;
    if(key==='other')return;
    load(()=>{
      const world=Planet.create(5062);
      const center=key==='strait'?{lat:-8,lon:-126.75}:world.sites().get({rift:5,basin:9,sea:0}[key]);
      return Territory.build(world,center);
    },$('preset').selectedOptions[0].textContent,key);
  }
  $('preset').onchange=preset;
  $('routes').onchange=chooseRoute;
  $('routeForm').onsubmit=e=>{e.preventDefault();inspectRoute(true)};
  for(const [name,btn] of [['from','start'],['to','end']]){
    $(name).oninput=()=>{$('routes').value='custom';inspectRoute()};
    $(btn).onclick=()=>{$(name).value=cell;$(name).oninput()};
  }
  $('jump').onsubmit=e=>{e.preventDefault();select($('cell').valueAsNumber)};
  $('plus').onclick=()=>{zoom=Math.min(8,zoom*2);draw()};
  $('minus').onclick=()=>{zoom=Math.max(1,zoom/2);draw()};
  $('fit').onclick=()=>{zoom=1;draw()};
  for(const b of document.querySelectorAll('[data-layer]'))b.onclick=()=>{
    layer=b.dataset.layer;
    for(const item of document.querySelectorAll('[data-layer]'))item.setAttribute('aria-pressed',String(b===item));
    if(t){paint();draw()}
  };
  canvas.onclick=e=>{
    if(!box||busy)return;
    const u=e.offsetX/canvas.clientWidth,v=e.offsetY/canvas.clientHeight;
    select(Territory.index((box.x+u*box.w)/400,(box.y+v*box.h)/200));
    if(e.shiftKey)$('end').click();
  };
  canvas.onkeydown=e=>{
    if(!t||busy||e.altKey||e.ctrlKey||e.metaKey)return;
    const n=e.shiftKey?10:1;
    const x=cell%400,y=Math.floor(cell/400);
    const dx={ArrowRight:n,ArrowLeft:-n},dy={ArrowDown:n,ArrowUp:-n};
    if(e.key.startsWith('Arrow'))select(Math.min(399,Math.max(0,x+(dx[e.key]||0)))+400*Math.min(199,Math.max(0,y+(dy[e.key]||0))));
    else if(e.key==='Enter')$('cell').focus();
    else if(e.key.toLowerCase()===shortcut)$('check').click();
    else if(e.key==='+'||e.key==='=')$('plus').click();
    else if(e.key==='-')$('minus').click();
    else if(e.key==='Escape')$('fit').click();
    else return;
    e.preventDefault();
  };
  $('open').onclick=()=>$('upload').click();
  $('upload').onchange=e=>{
    const file=e.target.files[0];if(!file)return;
    e.target.value='';
    load(async()=>{
      if(file.size>32*1024*1024)throw Error('Choose a v1 physical survey under 32 MB.');
      const parsed=Territory.load(await file.text());
      if(!Number.isFinite(parsed.center.lat)||!Number.isFinite(parsed.center.lon)||!parsed.legend)throw Error('Invalid metadata.');
      return parsed;
    },'Imported land','other');
  };
  $('save').onclick=()=>{
    const a=element('a','');
    a.href=URL.createObjectURL(new Blob([Territory.serialize(t)],{type:'application/json'}));
    a.download='strata-'+t.seed+'-'+t.center.lat+'-'+t.center.lon+'.json';a.click();
    setTimeout(()=>URL.revokeObjectURL(a.href),2000);
  };
  $('custom').onclick=()=>{
    $('seed').value=t?.seed??5062;
    const pos=t?Territory.position(t.center,cell):{lat:-8,lon:-126.75};
    $('lat').value=pos.lat.toFixed(8);$('lon').value=pos.lon.toFixed(8);
    $('create').showModal();
  };
  $('createForm').onsubmit=e=>{
    e.preventDefault();
    const seed=$('seed').valueAsNumber,lat=$('lat').valueAsNumber,lon=$('lon').valueAsNumber;
    $('create').close();
    load(()=>Territory.build(Planet.create(seed),{lat,lon}),'Custom survey','other');
  };
  document.querySelectorAll('[data-close]').forEach(b=>b.onclick=()=>b.closest('dialog').close());
  const reflow=()=>document.body.classList.toggle('stacked',innerWidth/(parseFloat(getComputedStyle(document.documentElement).fontSize)/16)<940);
  window.addEventListener('resize',reflow);
  $('settings').onclick=()=>{
    $('size').value=document.documentElement.style.fontSize||'100%';
    $('binding').value=shortcut.toUpperCase();
    $('contrast').checked=document.body.classList.contains('high');
    $('density').value=({32:'Compact',48:'Generous'})[parseInt(getComputedStyle(document.documentElement).getPropertyValue('--height'))]||'Standard';
    $('options').showModal();
  };
  $('optionsForm').onsubmit=e=>{
    e.preventDefault();
    const root=document.documentElement;
    root.style.fontSize=$('size').value;
    root.style.setProperty('--height',{Standard:'40px',Generous:'48px',Compact:'32px'}[$('density').value]);
    document.body.classList.toggle('high',$('contrast').checked);
    shortcut=$('binding').value.toLowerCase();
    $('check').textContent='Check local route · '+shortcut.toUpperCase();
    reflow();$('options').close();
  };
  preset();
})();
