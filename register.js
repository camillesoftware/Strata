'use strict';
const $=id=>document.getElementById(id),G=Generations;
const esc=v=>String(v).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const fmt=v=>Number(v).toLocaleString('en-US',{maximumFractionDigits:1});
const options=(id,items)=>$(id).replaceChildren(...items.map(([name,key])=>new Option(name,key)));
const notice=message=>{$('notice').textContent=message;$('notice').hidden=!message;};
let c,s,site,selection,chosen,xy,people,locals,reference,running=false;
const demo=new URLSearchParams(location.search).get('experiment')==='plant';
const terrain=document.createElement('canvas');
terrain.width=1000;terrain.height=940;
const market=id=>Economy.market(s,id);
const town=id=>id?market(id)?.name||'Outside':'Country';
const person=id=>people.get(id)||s.life.dead[id];
const link=(kind,id,label)=>'<button class="link" data-'+kind+'="'+esc(id)+'">'+esc(label)+'</button>';
const who=id=>person(id)?link('person',id,person(id).name):esc(id);
const names={plague:'Plague',crop:'Medicinal plant introduced',source:'New magical source',drought:'Harvest loss'};
function describe(e) {
  const p=e.person?who(e.person):'';
  const social=RealmView.describeEvent(e,p);
  if(social) return social;
  switch(e.kind) {
    case 'birth':return p+' born to '+e.parents.map(who).join(' and ');
    case 'death':return p+' died aged '+fmt(e.age)+' · '+esc(e.cause);
    case 'union':return p+' and '+who(e.other)+' formed a household';
    case 'move':return p+' moved from '+esc(town(e.from))+' to '+esc(e.house)+' · '+esc(e.reason);
    case 'trade':return p+' · '+(e.former?esc(e.former)+' → ':'')+esc(e.job);
    case 'workshop':return esc(Generations.shops[e.trade])+' built with '+fmt(e.cost)+' boards';
    case 'reused':case 'built':return p+(e.kind==='built'?' built ':' restored ')+esc(e.house)+' · '+fmt(e.cost)+' boards';
    case 'abandoned':return 'Last residents gone';
    case 'depleted':return 'Accessible mines exhausted. Smiths with local stone can supply replacement sets.';
    case 'seal':return p+' bound a preservation seal to the '+esc(Village.blocks(s.villages[e.site]).find(b=>b.id===e.building)?.kind.toLowerCase()||'building');
    case 'cultivated':return 'Medicinal seed arrived from '+esc(town(e.from));
    case 'magic':return p+' reached level '+fmt(e.level);
    default:return esc(names[e.kind]||e.kind)+(e.strength?' · '+fmt(e.strength)+'%':'')+(e.sex==='M'?' · males':e.sex==='F'?' · females':'');
  }
}
function history() {
  const filters={life:['birth','death','move','union','estate'],trade:['trade'],places:['workshop','built','reused','abandoned','charter','district','city','public','shrink','decline'],
    rulers:['crown','successor','allegiance','dissolved'],craft:['apprentice','instruction','trial','mastery','fitted','replaced','mended'],
    education:['enrolled','trainedArrival','tuition','qualified','instruction','specialty','trial','mastery'],
    vaults:['vault','entombed','cleared','returned','recovered','forsaken','bequest'],
    magic:['seal','magic','source'],events:['cultivated','depleted',...Object.keys(names)]};
  const selected=filters[$('filterLog').value],lines=[];
  const through=Number($('through').value)||s.year;
  for(let i=s.life.log.length-1;i>=0&&lines.length<100;i--) {
    const e=s.life.log[i];
    if(e.year>through) continue;
    if($('scope').value==='town'&&e.site&&e.site!==site&&e.from!==site||selected&&!selected.includes(e.kind)) continue;
    lines.push('<div class="line"><time>'+fmt(e.year)+'</time><div>'+(e.site?link('town',e.site,town(e.site)):'Country')+' · '+describe(e)+'</div></div>');
  }
  $('records').innerHTML=lines.join('')||'No matching events yet.';
  $('records').scrollTop=0;
}
function lookup() {
  const term=$('lookup').value.trim().toLowerCase(),items=[];
  if(term) {
    const scan=q=>{
      if(![q.name,q.house,q.id].some(v=>v.toLowerCase().includes(term))) return;
      items.push([q.name+' · '+q.house+' · '+q.born+'–'+(q.died||'present'),q.id]);
    };
    for(const p of s.people) scan(p);
    for(const p of Object.values(s.life.dead)) scan(p);
    items.sort((a,b)=>Number(!!person(a[1]).died)-Number(!!person(b[1]).died)||
      person(b[1]).born-person(a[1]).born);
    options('matches',[[items.length+' results · Choose a person'+(items.length>150?' (first 150 shown)':''),''],...items.slice(0,150)]);
  }
  $('matches').hidden=!term;
}
function portrait(id) {
  chosen=id;
  const q=person(id);
  $('resident').value=id;
  if(!q) {$('person').textContent='No current residents.';return;}
  const children=[...s.people,...Object.values(s.life.dead)].filter(p=>p.parents.includes(id));
  const plan=s.villages[q.site];
  const home=plan&&Village.blocks(plan).find(b=>b.house===q.house||b.previous?.some(h=>h.house===q.house));
  const workplace=plan?.blocks.find(b=>b.trade===q.job&&b.built<=(q.died||s.year));
  const farm=market(q.site)?.farm,holding=farm?.fields[farm.assign[id]];
  const address=home?link('address',home.id,q.house):esc(q.house);
  const lines=[];
  for(let i=s.life.log.length-1;i>=0;i--) {
    const e=s.life.log[i];
    if((e.person===id||e.other===id||e.heirs?.includes(id))&&!['birth','death'].includes(e.kind))
      lines.push('<div class="line"><time>'+fmt(e.year)+'</time><div>'+describe(e)+' · '+esc(town(e.site))+'</div></div>');
  }
  $('person').innerHTML='<strong>'+esc(q.name)+'</strong> · '+(q.sex==='F'?'Female':'Male')+' · '+esc(q.job)+' · '+
    (q.died?'Died in '+fmt(q.died)+' aged '+fmt(q.died-q.born)+' · '+esc(q.cause):'Age '+fmt(s.year-q.born))+
    '<br>Born '+fmt(q.born)+' · '+(market(q.site)?link('town',q.site,town(q.site)):'Former settlement')+' / '+address+
    (workplace?' · '+link('address',workplace.id,workplace.kind):'')+
    (holding?' · '+link('holding',id,holding.crop+' · field '+holding.cell):'')+
    (!q.died&&home?' · '+link('workday',q.id,'Follow workday'):'')+
    '<br>Talent out of 100 · Farming '+fmt(q.talent.farm)+' · Craft '+fmt(q.talent.craft)+' · Travel '+fmt(q.talent.travel)+
    ' · Magic '+fmt(q.talent.magic)+' · Level '+fmt(q.level||0)+RealmView.profile(q)+
    '<p>'+(q.parents.length?'Parents · '+q.parents.map(who).join(', ')+'<br>':'')+
    (q.partner?'Partner · '+who(q.partner)+'<br>':'')+(children.length?'Children · '+children.map(x=>who(x.id)).join(', '):'')+'</p>'+lines.join('');
  $('person').scrollTop=0;
}
function currentDistrict() {
  return Village.plans(s.villages[site]).find(d=>d.site===$('district').value)||s.villages[site];
}
function plan() {
  const v=currentDistrict(),m=market(site),b=v.blocks.find(a=>a.id===selection),way=v.ways[selection];
  const dwellings=new Set(v.blocks.filter(a=>a.kind==='Home'&&a.occupied).map(a=>a.house));
  const residents=locals.filter(q=>dwellings.has(q.house)).length;
  $('planSummary').textContent=[v.form?'Original layout · '+v.form:'Original storehouse plan',
    residents+' here',dwellings.size+(dwellings.size===1?' home':' homes'),
    v.gardens.length+(v.gardens.length===1?' garden plot':' garden plots'),'144 × 72 m'].join(' · ');
  VillageMap.paint($('planMap').getContext('2d'),s,v,selection);
  const books=s.archive?Archive.local(s,site):[];
  const stored=b?books.filter(a=>a.building===b.id).length:0;
  $('villageBooks').hidden=!s.realm;
  $('villageBooks').innerHTML=link('books','all','Village records ('+books.length+')')+
    (stored?link('books',b.id,'Read in this building ('+stored+')'):'');
  $('place').value=selection;
  if(way) {
    $('placeTitle').textContent='Footpath';
    $('placeInfo').textContent='First used in '+way.first+' · Last used in '+way.last+' · '+fmt(way.total)+' passages · Wear '+fmt(way.wear)+'%';
    return;
  }
  if(!b) {
    $('placeTitle').textContent='Open land';
    $('placeInfo').textContent='This district has room for new households. No buildings yet.';
    return;
  }
  $('placeTitle').textContent=b.longhouse?'Longhouse':b.kind;
  let text=esc(b.material)+' · '+(b.w*v.metres)+' × '+(b.h*v.metres)+' m · Built '+fmt(b.built)+' · Condition '+fmt(b.condition)+'%'+(b.occupied?'':' · Vacant since '+fmt(b.vacant));
  const seal=s.life.artifacts.find(a=>a.building===b.id);
  if(seal) text+='<p>Preservation seal · '+who(seal.creator)+' · Year '+fmt(seal.year)+' · '+(m.ward?'Active':'Dormant')+'</p>';
  if(b.kind==='Storehouse') {
    text+='<p>'+fmt(m.stock.food)+' food across stores · '+fmt(m.storage)+' protected capacity · '+fmt(v.gardens.length)+' local gardens</p>';
    text+='<p>Choose a green workshop, a gold home or a path to inspect it.</p>';
  } else if(b.kind==='Barn'||b.kind==='Granary') {
    const home=v.blocks.find(q=>q.id===b.holding);
    text+='<p>'+(home?'Farm building of '+link('plot',home.id,home.house):'Grain storage built from market surplus')+
      ' · '+fmt(m.storage)+' protected rations across the settlement</p>';
  } else if(b.public) {
    const officers=({Guildhall:['Merchant','Carpenter'],Shrine:['Priest'],School:['Scholar']})[b.kind]||['Ruler','Archivist','Steward'];
    for(const [job,id] of Object.entries(m.school?.hosts||{})) if(id===b.id&&!officers.includes(job)) officers.push(job);
    text+='<p>'+locals.filter(q=>officers.includes(q.job)).map(q=>who(q.id)+' · '+esc(q.job)).join('<br>')+'</p>';
  } else {
    const croft=v.gardens.find(g=>g.holding===b.id),barn=v.blocks.find(q=>q.holding===b.id);
    if(croft) text+='<br>Garden plot · '+fmt(croft.w*croft.h*v.metres*v.metres)+' m²';
    if(barn) text+=' · '+link('plot',barn.id,barn.kind);
    const fixture=s.craft?.sites[site]?.find(a=>a.building===b.id);
    if(fixture) text+='<p>'+esc(fixture.name)+' · Made by '+who(fixture.maker)+' in '+fmt(fixture.year)+' · '+esc(fixture.benefit)+(fixture.active?'':' (inactive)')+'</p>';
    if(b.previous?.length) text+='<br>Former households · '+b.previous.map(a=>esc(a.house)+' (until '+fmt(a.until)+')').join(', ');
    for(const q of locals.filter(q=>b.trade?q.job===b.trade:q.house===b.house)) {
      const w=m.work.find(w=>w.person===q.id);
      text+='<div class="line">'+who(q.id)+' <span>'+esc(q.sex)+' · '+fmt(s.year-q.born)+' · '+esc(q.job)+
        (b.trade&&w?' · '+esc(w.blocked||w.qty+' '+(w.stone?'stone tool sets':w.good)+' in December'):'')+'</span></div>';
    }
  }
  $('placeInfo').innerHTML=text;
  $('placeInfo').scrollTop=0;
}
function accounts() {
  const m=market(site),y=m.year;
  $('cash').textContent=fmt(m.cash)+' coins';
  $('annual').innerHTML='Year '+fmt(s.year)+' · Sales '+fmt(y.sales)+' · Purchases '+fmt(y.spent)+' · Net dividend '+fmt(m.dividend||0)+
    '<br>Food produced '+fmt(y.food)+' · Eaten '+fmt(y.eaten)+' · Missing '+fmt(y.hunger)+' · Untreated '+fmt(y.untreated)+
    '<br>Construction '+fmt(m.construction)+' boards · Repairs '+fmt(m.repairs)+' boards · '+(m.crop?'Medicinal plant known':'No imported plant')+
    (m.source?' · Local magic +'+fmt(m.source)+' points':'')+
    (s.life.depleted?'<br>Last mines exhausted by '+fmt(s.life.depleted)+' · '+fmt(m.pairs)+' stone sets among tools in stock':'');
  if(s.realm) $('annual').innerHTML+='<br>Wages '+fmt(m.civic.wages||0)+' · Contributions '+fmt(m.civic.dues||0)+' · Tribute paid '+fmt(m.civic.tax)+' · Received '+fmt(m.civic.received);
  $('goods').innerHTML=Economy.goods.map((g,i)=>'<tr><td>'+esc(m.stoneTools&&g==='tools'?'Stone tools':Economy.labels[i])+'</td>'+
    [m.log.made[g],m.log.received[g],m.log.used[g],m.log.sent[g],m.stock[g],m.missing[g]].map((n,j)=>'<td class="'+(j===5&&n?'low':'')+'">'+fmt(n)+'</td>').join('')+'</tr>').join('');
}
function draw() {
  const ctx=$('land').getContext('2d'),layer=$('overlay').selectedIndex;
  ctx.drawImage(terrain,0,0);
  for(const r of c.links) {
    const road=s.roads[Village.key(r)];
    if(!road) continue;
    ctx.beginPath();
    for(const i of r.path) ctx.lineTo(...xy(i));
    ctx.strokeStyle=road.wear>50?'#ffe1a2aa':'#ffefc960';ctx.lineWidth=1+road.wear*.02;ctx.stroke();
    if(layer===4&&s.realm) {
      const a=market(r.from).civic.liege,b=market(r.to).civic.liege;
      ctx.strokeStyle=a&&a===b?RealmView.colour(a):'#18222c99';
      ctx.lineWidth=a&&a===b?5:2;ctx.stroke();
    }
  }
  const dots=c.settlements.map((p,i)=>{
    const m=s.markets[i],[x,y]=xy(p.cell);
    const active=[m.n>=65,m.year.hunger>0,m.relic||m.source,m.crop,m.civic?.ruler,m.civic?.tier][layer];
    return {x,y,m,active,pick:p.id===site};
  }).sort((a,b)=>b.pick-a.pick||Number(!!b.active)-Number(!!a.active)||b.m.n-a.m.n);
  const labels=[];
  ctx.font='600 22px Segoe UI, sans-serif';
  for(const {x,y,m,active,pick} of dots) {
    ctx.beginPath();ctx.arc(x,y,Math.min(16,6+Math.sqrt(m.n)*.8),0,Math.PI*2);
    ctx.fillStyle=!m.n?'#677278':active?['#84f3d4','#ff825a','#d4b2ff','#84f3d4'][layer]:'#ffe4ad';
    if(layer===4&&s.realm) ctx.fillStyle=RealmView.colour(m.civic.liege);
    if(layer===5&&s.realm) ctx.fillStyle=['#f7e8c6','#7ee3c7','#d4b2ff'][m.civic.tier];
    ctx.fill();ctx.lineWidth=3;ctx.strokeStyle='#12221d';ctx.stroke();
    if(layer===4&&active) {ctx.fillStyle='#15202a';ctx.fillRect(x-6,y-6,12,12);}
    if(pick) {ctx.beginPath();ctx.arc(x,y,21,0,Math.PI*2);ctx.strokeStyle='white';ctx.stroke();}
    if(labels.length>=13) continue;
    const width=ctx.measureText(m.name).width+18;
    const left=Math.max(0,Math.min(1000-width,x-width/2)),top=y>60?y-58:y+24;
    if(!pick&&(labels.some(a=>Math.abs(a.top-top)<38&&left<a.right&&left+width>a.left)||
      dots.some(d=>d.x>left-14&&d.x<left+width+14&&Math.abs(d.y-top-16)<31))) continue;
    labels.push({left,top,right:left+width,pick,name:m.name});
  }
  for(const a of labels) {
    ctx.fillStyle=a.pick?'#ebfff7':'#101d23e8';ctx.fillRect(a.left,a.top,a.right-a.left,33);
    ctx.fillStyle=a.pick?'#10222a':'#ecf7f2';ctx.fillText(a.name,a.left+9,a.top+24);
  }
  $('mapKey').textContent=['Mint · 65+ residents','Orange · Missing food this year','Violet · Seal or source','Mint · Medicinal plant known'][layer]+'    /    Gold · Other villages    /    Grey · Abandoned';
  if(layer===4) $('mapKey').textContent='Matching colours link subjects to their seat. A black square marks a capital. Grey marks self-rule.';
  if(layer===5) $('mapKey').textContent='Gold · Village    /    Mint · Market town    /    Violet · City';
}
function select(id,keep=false,followId) {
  site=id;$('villageSelect').value=id;
  const m=market(id),v=s.villages[id];
  locals=s.people.filter(p=>p.site===id).sort((a,b)=>a.name.localeCompare(b.name));
  const districts=Village.plans(v);
  const d=keep&&districts.find(d=>d.blocks.some(b=>b.id===selection)||d.site===$('district').value&&d.ways[selection])||v;
  if(!keep||!d.blocks.some(b=>b.id===selection)&&!d.ways[selection]) selection=d.blocks[0]?.id||null;
  options('district',districts.map(d=>[d.name||'Old centre',d.site]));
  $('district').hidden=districts.length<2;$('district').value=d.site;
  $('townInfo').textContent=(districts.length>1?'All districts · ':'')+fmt(m.n)+' residents · '+fmt(Village.blocks(v).filter(q=>q.kind==='Home'&&q.occupied).length)+' homes · '+m.weather.label+
    (s.realm?' · '+(s.realm.crowns.find(q=>q.id===m.civic.liege)?.name||'Self-rule'):'');
  $('placeType').textContent=m.civic?.tier?Society.tier[m.civic.tier]:!m.n?'Deserted':
    Village.blocks(v).filter(b=>b.kind==='Home'&&b.occupied).length<=4?'Hamlet':'Village';
  $('resTitle').textContent=m.name;
  options('place',d.blocks.map(b=>[b.house||b.kind,b.id]));
  options('resident',locals.map(p=>[p.name+' · '+(s.year-p.born)+' · '+p.job,p.id]));
  draw();plan();accounts();history();RealmView.render(m);FarmView.render(m);
  DayView.render($('dayPanel'),s,site,d.site,followId);
  portrait(keep&&person(chosen)?chosen:locals.find(q=>q.level)?.id||locals[0]?.id);
}
let planPage=0;
function comparePlans() {
  const choices=[];
  for(const m of s.markets) for(const d of Village.plans(s.villages[m.id])) {
    const homes=d.blocks.filter(b=>b.kind==='Home'&&b.occupied);
    if(!d.blocks.length) continue;
    choices.push({m,d,n:homes.length,first:homes[0]||d.blocks[0]});
  }
  // Show one of each layout first, then browse every remaining plan by size.
  choices.sort((a,b)=>a.n-b.n);
  const featured=[];
  for(const form of ['Small hamlet','Scattered farms','Croft row','Clustered yards','Village green','Cross lanes']) {
    const matches=choices.filter(a=>a.d.form===form&&a.n>0&&!a.d.parent);
    if(matches.length) featured.push(matches[form==='Small hamlet'?0:Math.floor(matches.length*.6)]);
  }
  const list=featured.concat(choices.filter(a=>!featured.includes(a)));
  const pages=Math.max(1,Math.ceil(list.length/6));
  planPage=Math.max(0,Math.min(planPage,pages-1));
  $('planYear').textContent='Year '+s.year+' · '+list.length+' settlement and district plans';
  $('planRange').textContent=(planPage+1)+' / '+pages;
  $('prevPlans').disabled=!planPage;$('nextPlans').disabled=planPage===pages-1;
  $('planGrid').replaceChildren();
  for(const {m,d,n,first} of list.slice(planPage*6,planPage*6+6)) {
    const button=document.createElement('button'),canvas=document.createElement('canvas');
    canvas.width=864;canvas.height=432;
    const ctx=canvas.getContext('2d');
    ctx.scale(.6,.6);VillageMap.paint(ctx,s,d,null,true);
    const title=document.createElement('strong'),info=document.createElement('span');
    title.textContent=m.name+(d.name?' · '+d.name:'');
    info.textContent=(d.form||'Earlier plan')+' · '+(n===1?'1 occupied home':n+' occupied homes');
    button.append(canvas,title,info);
    button.onclick=()=>{
      selection=first.id;chosen=null;select(m.id,true);
      $('planMap').scrollIntoView({block:'center'});
    };
    $('planGrid').append(button);
  }
}
$('prevPlans').onclick=()=>{planPage--;comparePlans();};
$('nextPlans').onclick=()=>{planPage++;comparePlans();};
$('plans').ontoggle=()=>{if(s&&$('plans').open) comparePlans();};
$('comparePlans').onclick=()=>{$('plans').open=true;};
function compare() {
  $('pinRun').hidden=!!reference;
  $('clear').hidden=$('swap').hidden=$('difference').hidden=!reference;
  $('example').hidden=demo||!!reference;
  $('compareTitle').textContent=reference?'Same country · Year '+Math.min(s.year,reference.year):'Compare two histories';
  $('compareHint').textContent=reference?'Current in mint · Reference in gold · Reference held here until this tab closes or the country changes.':
    'Keep this run as a reference, then restart or open another save of the same country.';
  if(!reference) return;
  const i=Math.min(s.life.series.length,reference.life.series.length)-1;
  const a=s.life.series[i],b=reference.life.series[i];
  const measures=[['Residents','population'],['Villages with plant','crops'],['Untreated cases','untreated'],['Missing rations','hunger'],['Great wizards','great']];
  $('difference').innerHTML=measures.map(([label,key])=>label+' <strong>'+fmt(a[key])+'</strong> / <span>'+fmt(b[key])+'</span>').join(' &nbsp; · &nbsp; ');
}
function chart() {
  const rows=s.life.series,k=$('trend').value,j=Number($('sample').value),r=rows[j];
  const ref=reference?.life.series.slice(0,rows.length)||[];
  const ctx=$('series').getContext('2d'),max=Math.max(1,...rows.map(a=>a[k]??0),...ref.map(a=>a[k]??0));
  const x=i=>rows.length===1?500:15+970*i/(rows.length-1),y=a=>165-140*(a[k]??0)/max;
  $('series').hidden=$('sample').parentElement.hidden=rows.length===1;
  ctx.clearRect(0,0,1000,190);ctx.beginPath();ctx.moveTo(15,165);
  rows.forEach((a,i)=>ctx.lineTo(x(i),y(a)));
  ctx.lineTo(x(rows.length-1),165);ctx.fillStyle='#7ee3c71c';ctx.fill();
  ctx.strokeStyle='#7ee3c7';ctx.lineWidth=4;ctx.stroke();
  ctx.beginPath();ref.forEach((a,i)=>ctx.lineTo(x(i),y(a)));
  ctx.strokeStyle='#ffd397';ctx.setLineDash([10,8]);ctx.stroke();ctx.setLineDash([]);
  ctx.beginPath();ctx.arc(x(j),y(r),9,0,Math.PI*2);ctx.fillStyle='#ffd397';ctx.fill();
  $('numbers').innerHTML='<strong>Year '+fmt(r.year)+' · '+esc($('trend').selectedOptions[0].text)+' '+(r[k]==null?'unrecorded':fmt(r[k]))+'</strong><br>'+
    (ref[j]?.[k]!=null?'Reference '+fmt(ref[j][k])+'<br>':'')+fmt(r.women)+' female · '+fmt(r.men)+' male · '+fmt(r.births)+' births · '+fmt(r.deaths)+' deaths · '+fmt(r.moves)+' moves between villages';
  const peak=Math.max(1,...r.ages.flat());
  const bar=n=>'<i style="width:'+65*n/peak+'%"></i>';
  $('pyramid').innerHTML='<div><span>Female</span>Age<span>Male</span></div>'+r.ages.map(([a,b],i)=>
    '<div><span>'+fmt(a)+bar(a)+'</span><strong>'+(i===9?'90+':i*10+'–'+(i*10+9))+'</strong><span>'+bar(b)+fmt(b)+'</span></div>').reverse().join('');
  $('occupations').innerHTML=Object.entries(r.jobs).sort((a,b)=>b[1]-a[1]).map(([job,n])=>'<div>'+esc(job)+' <strong>'+fmt(n)+'</strong></div>').join('');
}
function queue() {
  const lines=[];
  s.life.schedule.forEach((e,i)=>{
    if(e.year>s.year) lines.push('<div class="line">'+fmt(e.year)+' · '+esc(town(e.site))+' · '+describe(e)+' '+link('cancel',i,'Remove')+'</div>');
  });
  $('queue').innerHTML=lines.join('');
  $('scheduled').textContent=' · '+lines.length+' pending';
}
function summary() {
  const r=s.life.series.at(-1);
  $('dateTitle').textContent='Year '+s.year+' · '+fmt(r.population)+' residents';
  $('metrics').innerHTML=[['Births / deaths',r.births+' / '+r.deaths],['Occupied homes',fmt(r.homes)],['Rations missing',fmt(r.hunger)],
    ['Trade in coins',fmt(r.trade)],['Creature density',fmt(r.density)+'%'],['Mages / great',r.mages+' / '+r.great],['Ancient seals',r.relics],
    ...(s.realm?[['Kingdoms',r.kingdoms??0],['Vaults',r.vaults??0],['Masters',r.masters??0]]:[])]
    .map(([name,n])=>'<div><strong>'+n+'</strong>'+name+'</div>').join('');
}
function render() {
  people=new Map(s.people.map(q=>[q.id,q]));
  if(!s.realm&&$('overlay').selectedIndex>3) $('overlay').selectedIndex=0;
  $('sample').max=s.life.series.length-1;$('sample').value=$('sample').max;
  if(Number($('target').value)<=s.year) $('target').value=s.year+25;
  if(Number($('when').value)<=s.year) $('when').value=s.year+1;
  $('through').max=s.year;lookup();summary();queue();compare();chart();select(site,true);
  if($('plans').open&&!running) comparePlans();
}
function eventForm() {
  const kind=$('event').value,local=kind==='source'||kind==='crop';
  $('sex').hidden=kind!=='plague';$('strengthLabel').hidden=kind==='crop';
  $('measure').textContent=kind==='source'?'Density points':kind==='plague'?'Annual risk %':'Loss %';
  $('where').options[0].disabled=local;
  if(local&&!$('where').value) $('where').value=site;
}
function init(save=null) {
  const args=new URLSearchParams(location.search),seed=save?.seed??(demo?5030:Number(args.get('seed')??5062));
  const world=Planet.create(seed);
  const center=save?.center||(args.has('lat')?{lat:Number(args.get('lat')),lon:Number(args.get('lon'))}:world.sites().get(5)||world.sites().get(2));
  const land=Territory.build(world,center);
  const country=Country.forGenerations(land,save);
  const state=save?G.check(country,save):G.start(country,demo?{history:5030}:{});
  if(!save) {if(!demo) G.enable(state);G.year(country,state);}
  c=country;s=state;planPage=0;
  if(reference?.country!==s.country) reference=null;
  $('atlas').href='index.html#'+[seed,2,7,center.lat,center.lon,.5,.5].join('/');
  $('region').textContent='Planet '+seed+' · '+fmt(c.area)+' km² · '+c.settlements.length+' villages';
  const towns=c.settlements.map(p=>[p.name,p.id]).sort((a,b)=>a[0].localeCompare(b[0]));
  options('villageSelect',towns);options('where',[['Whole country',''],...towns]);
  for(const k of Object.keys(G.defaults)) $(k).value=s.life[k];
  xy=countryTerrain(terrain,c);
  site=s.markets.find(m=>m.civic?.ruler&&m.civic.tier===2)?.id||s.markets.find(m=>m.relic)?.id||s.markets.find(m=>m.roles.includes('Apothecary'))?.id||s.markets[0].id;
  $('overlay').selectedIndex=s.realm&&s.realm.crowns.length?4:0;
  selection=null;chosen=null;eventForm();
  $('interface').hidden=false;$('download').disabled=false;notice('');render();
}
function protect(f) {
  return async e=>{try {notice('');await f(e);} catch(error){notice(error.message);}};
}
function field(id) {
  const n=$(id).valueAsNumber;
  if(!Number.isSafeInteger(n)) throw new Error('Use a whole number for '+id);
  return n;
}
function settings() {return Object.fromEntries(Object.keys(G.defaults).map(k=>[k,field(k)]));}
function lock(flag) {
  for(const id of ['load','download','advance','target','enable']) $(id).disabled=flag;
  $('controls').inert=flag;$('run').hidden=flag;$('pause').hidden=!flag;
  for(const section of document.querySelectorAll('section')) section.inert=flag;
  $('plans').inert=flag;
  if(!flag&&$('plans').open) comparePlans();
}
async function run(end) {
  if(end<=s.year) throw new Error('Choose a year after '+s.year);
  running=true;lock(true);
  try {
    while(running&&s.year<end) {
      await new Promise(resolve=>setTimeout(resolve,12));
      if(!running) break;
      G.year(c,s);summary();
      if(s.year%10===0) render();
    }
    G.check(c,s);render();
  } finally {running=false;lock(false);}
}
$('pinRun').onclick=protect(()=>{reference=structuredClone(G.check(c,s));compare();chart();});
$('clear').onclick=()=>{reference=null;compare();chart();};
$('swap').onclick=protect(()=>{
  [s,reference]=[reference,s];
  for(const k of Object.keys(G.defaults)) $(k).value=s.life[k];
  chosen=null;selection=null;render();
});
$('advance').onclick=protect(()=>run(s.year+1));
$('run').onclick=protect(()=>run(field('target')));
$('pause').onclick=()=>{running=false;};
$('apply').onclick=protect(()=>{G.configure(s,settings());notice('Updated rules for future years.');});
$('restart').onclick=protect(()=>{
  const next=G.start(c,settings());
  if(s.realm) G.enable(next);
  G.year(c,next);s=next;selection=null;chosen=null;render();
});
$('event').onchange=eventForm;
$('schedule').onclick=protect(()=>{
  G.schedule(s,{kind:$('event').value,year:field('when'),strength:$('strengthLabel').hidden?0:field('strength'),
    site:$('where').value,sex:$('sex').value});
  queue();
});
$('download').onclick=protect(()=>{
  G.check(c,s);
  const a=document.createElement('a');
  a.href=URL.createObjectURL(new Blob([JSON.stringify(s)],{type:'application/json'}));
  a.download='strata-'+s.seed+'-history-'+s.life.history+'-year-'+s.year+'.json';a.click();
  setTimeout(()=>URL.revokeObjectURL(a.href),10000);
});
$('load').onclick=()=>$('file').click();
$('file').onchange=protect(async()=>{
  const file=$('file').files[0];
  if(!file) return;
  $('file').value='';lock(true);$('pause').hidden=true;
  try {
    const save=JSON.parse(await file.text());
    if(save?.format!=='strata-generations') throw new Error('Select a Generations save.');
    init(save);
  } finally {lock(false);$('download').disabled=!s;}
});
$('overlay').onchange=draw;
$('land').onclick=e=>{
  const r=$('land').getBoundingClientRect();
  const x=(e.clientX-r.left)*1000/r.width,y=(e.clientY-r.top)*940/r.height;
  for(const m of c.settlements) {
    const [a,b]=xy(m.cell);
    if(Math.hypot(a-x,b-y)<25) {select(m.id);return;}
  }
};
$('planMap').onclick=e=>{
  const r=$('planMap').getBoundingClientRect();
  const hit=VillageMap.hit(currentDistrict(),(e.clientX-r.left)/r.width,(e.clientY-r.top)/r.height);
  if(hit) {selection=hit;plan();}
};
$('villageSelect').onchange=e=>select(e.target.value);
$('district').onchange=()=>{
  const d=currentDistrict();
  selection=d.blocks[0]?.id||null;
  options('place',d.blocks.map(b=>[b.house||b.kind,b.id]));plan();
  DayView.render($('dayPanel'),s,site,d.site);
};
$('enable').onclick=protect(()=>{G.enable(s);render();});
$('crown').onchange=RealmView.courts;
$('craftSite').onchange=RealmView.fixtures;
$('library').onchange=()=>RealmView.library();
$('shelf').onchange=$('receivedBy').oninput=RealmView.records;
$('latestBooks').onclick=()=>{$('receivedBy').value=s.year;RealmView.records();};
$('nextBooks').onclick=RealmView.nextBooks;
for(const [key,label] of Object.entries({cities:'Cities',towns:'Market towns',kingdoms:'Kingdoms',wages:'Wages',private:'Private coins',tribute:'Tribute',vaults:'Vaults',treasures:'Mobile relics',fixtures:'Fixtures made'}))
  $('trend').add(new Option(label,key));
$('resident').onchange=e=>portrait(e.target.value);
$('lookup').oninput=lookup;
$('matches').onchange=e=>{if(e.target.value) portrait(e.target.value);};
$('through').oninput=history;
$('place').onchange=e=>{selection=e.target.value;plan();};
$('trend').onchange=$('sample').oninput=chart;
$('filterLog').add(new Option('Training & qualifications','education'));
for(const [key,label] of Object.entries({producers:'Food producers',workers:'Total workers',places:'Funded places',used:'Places used',masters:'Masters'}))
  $('trend').add(new Option(label,key));
$('scope').onchange=$('filterLog').onchange=history;
$('interface').onclick=e=>{
  const data=e.target.closest('button')?.dataset;
  if(!data) return;
  if(data.books) RealmView.openBooks(data.books==='all'?'':data.books);
  if(data.cancel!==undefined) {s.life.schedule.splice(Number(data.cancel),1);queue();}
  if(data.town) {select(data.town);$('villageSelect').scrollIntoView({block:'center'});}
  if(data.plot) {selection=data.plot;plan();}
  if(data.holding) FarmView.follow(person(data.holding));
  if(data.workday) {
    const q=people.get(data.workday);
    const home=q&&Village.blocks(s.villages[q.site]).find(b=>b.house===q.house);
    if(home) {
      selection=home.id;chosen=q.id;
      select(q.site,true,q.id);
      $('dayPanel').scrollIntoView({block:'start'});
    }
  }
  if(data.workshop) {
    const [place,block]=data.workshop.split('|');
    selection=block;chosen=null;select(place,true);$('planMap').scrollIntoView({block:'center'});
  }
  if(data.address) {
    const q=person(chosen);
    if(market(q.site)) {selection=data.address;select(q.site,true);$('planMap').scrollIntoView({block:'center'});}
  }
  if(data.person) {portrait(data.person);$('person').scrollIntoView({block:'center'});}
};
async function experiment() {
  const origin=s.markets.find(m=>m.id==='cell-18132');
  if(!origin) throw new Error('Missing Southgrove in this survey');
  select(origin.id);
  $('overlay').selectedIndex=3;$('trend').value='untreated';
  $('filterLog').value='events';$('scope').value='all';
  running=true;lock(true);
  try {
    while(running&&s.year<60) {
      await new Promise(resolve=>setTimeout(resolve,12));
      if(!running) break;
      if(s.year===30) {
        reference=structuredClone(s);
        G.schedule(s,{kind:'crop',year:31,site:origin.id});
      }
      G.year(c,s);
      if(reference) G.year(c,reference);
      notice('Simulating Southgrove · Year '+s.year+' of 60 · Medicinal plant introduced in one history in year 31.');
      summary();
      if(s.year%5===0) render();
    }
    G.check(c,s);if(reference) G.check(c,reference);
    notice(s.year===60?'Southgrove received the plant in year 31 in the first history. Swap histories to inspect the other villages, or compare the census curves.':'Experiment paused. Run history continues only the selected branch.');
    render();
  } finally {running=false;lock(false);}
}
setTimeout(protect(async()=>{
  init();
  if(location.hash==='#plans'||new URLSearchParams(location.search).has('plans')) {
    $('plans').open=true;$('plans').scrollIntoView();
  }
  if(demo) await experiment();
}),30);
