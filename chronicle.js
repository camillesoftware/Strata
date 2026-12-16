'use strict';
const Chronicle=(()=>{
  const el=id=>document.getElementById(id);
  const site=(land,id)=>land.sites.find(p=>p.id===id);
  const places=s=>Array.from(new Map(s.towns.map(t=>[t.site,t])).values());
  const clan=band=>Settlement.clans[band];
  const days=n=>n.toLocaleString('en-US');
  const title=(s,id)=>s.towns.find(t=>t.site===id)?.name||'the entry camp';

  function draw(ctx,land,s) {
    const scale=ctx.canvas.width/land.width;
    const xy=i=>[(i%land.width+.5)*scale,((i/land.width|0)+.5)*scale];
    ctx.save();
    for(const r of land.routes) {
      const road=s.roads[Village.key(r)];
      if(!road) continue;
      const faded=road.last<s.year;
      ctx.setLineDash(faded?[6,6]:road.wear<55?[12,4]:[]);
      ctx.beginPath();
      for(const i of r.path) ctx.lineTo(...xy(i));
      ctx.lineWidth=faded?5:road.wear>=55?9:6;ctx.strokeStyle='#241f1b95';ctx.stroke();
      ctx.lineWidth-=3;ctx.strokeStyle=faded?'#d3c69f':road.wear>=55?'#ffce7d':'#f7e6bb';ctx.stroke();
    }
    ctx.setLineDash([]);
    for(const t of places(s)) {
      const [x,y]=xy(site(land,t.site).cell);
      const abandoned=t.closed!==null;
      const radius=abandoned?9:10+Settlement.residents(s,t.site).length*.15;
      ctx.beginPath();ctx.arc(x,y,radius,0,Math.PI*2);
      ctx.fillStyle=abandoned?'#f5b27e':'#7aefcd';ctx.fill();
      ctx.strokeStyle='#14232d';ctx.lineWidth=4;ctx.stroke();
      const label=t.name+(abandoned?'  ×':'');
      ctx.font='bold 21px Segoe UI, Arial';
      const width=ctx.measureText(label).width;
      const left=Math.max(10,Math.min(ctx.canvas.width-width-26,x-width/2-8));
      const top=y<66?y+21:y-57;
      ctx.fillStyle='rgba(11,24,30,.92)';
      ctx.fillRect(left,top,width+16,32);
      ctx.fillStyle=abandoned?'#ffcca1':'#effffb';
      ctx.fillText(label,left+8,top+23);
    }
    ctx.restore();
  }

  function eventText(s,e) {
    const name=title(s,e.site), clanName=clan(e.band);
    switch(e.kind) {
      case 'arrival': return e.count+' '+clanName+' travelers arrived with 90 days of food.';
      case 'leave': return 'The '+clanName+' group left without settling.';
      case 'found': return e.people.length+' people '+(e.reused?'resettled ':'founded ')+name+'.';
      case 'harvest': return name+' · '+e.weather.toLowerCase()+', '+days(e.missing)+' daily rations short.';
      case 'empty': return 'The last inhabitants of '+name+' died.';
      case 'move': return 'After '+e.stress+' lean years, the '+clanName+' group left '+name+' for '+title(s,e.destination)+'.';
      case 'birth': case 'death': {
        const p=s.people.find(p=>p.id===e.person);
        return p.name+' ('+p.house+') '+(e.kind==='birth'?'was born in '+name:
          'died of '+e.cause+' in '+name+' at age '+e.age)+'.';
      }
    }
  }

  function timeline(land,s) {
    const list=places(s), count=list.filter(t=>!t.closed).length;
    el('yearLabel').textContent='Year '+s.year;
    el('year').value=s.year;
    el('earlier').disabled=!s.year;
    el('later').disabled=s.year===Number(el('year').max);
    el('census').textContent=Settlement.population(s)+' inhabitants · '+count+' inhabited · '+(list.length-count)+' abandoned';
    const menu=el('settlements');
    menu.replaceChildren(new Option(list.length?'Inspect a settlement…':'No settlements',''));
    menu.options[0].disabled=true;menu.disabled=!list.length;
    for(const t of list) menu.add(new Option(t.name+(t.closed?' · abandoned':''),String(site(land,t.site).cell)));
    const events=el('events');
    events.replaceChildren();
    if(!s.events.length) events.textContent='The first travelers arrive in year 1.';
    for(const e of [...s.events].reverse()) {
      const b=document.createElement('button');
      b.dataset.year=e.year;
      b.dataset.cell=site(land,e.destination||e.site).cell;
      b.innerHTML='<b>Year '+e.year+'</b>'+eventText(s,e);
      events.append(b);
    }
    events.scrollTop=0;
  }

  function inspect(land,s,i,plan,selected) {
    const t=places(s).find(t=>site(land,t.site).cell===i);
    const ctx=el('outline').getContext('2d');
    ctx.clearRect(0,0,ctx.canvas.width,ctx.canvas.height);
    if(t&&!plan) {
      const scale=ctx.canvas.width/land.width;
      ctx.beginPath();
      ctx.arc((i%land.width+.5)*scale,((i/land.width|0)+.5)*scale,19,0,Math.PI*2);
      ctx.lineWidth=3;ctx.strokeStyle='#fff9cf';ctx.stroke();
    }
    const panel=el('village'), roster=el('roster');
    el('settlements').value=t?String(i):'';
    el('planToggle').disabled=!t;
    roster.replaceChildren();
    el('rosterTitle').textContent=t?'Residents of '+t.name:'Inhabitants';
    if(!t) {
      panel.innerHTML='<div class="eyebrow">Year '+s.year+'</div><h1>Unsettled land</h1><p>'+
        (s.towns.length?'Select a settlement on the map to see its history.':'Advance the year to follow the first arrivals.')+'</p>';
      roster.textContent='No residents here.';
      return;
    }
    const people=Settlement.residents(s,t.site);
    const founding=s.events.find(e=>e.kind==='found'&&e.site===t.site&&e.year===t.founded);
    const decision=s.events.find(e=>e.year===t.founded&&e.destination===t.site&&e.band===t.band);
    const chosen=decision.options.find(o=>o.site===t.site);
    const runner=decision.options.find(o=>o.site!==t.site);
    const moved=s.events.find(e=>e.kind==='move'&&e.site===t.site&&e.year===t.closed);
    const row=(a,b)=>'<div><dt>'+a+'</dt><dd>'+b+'</dd></div>';
    const ledger=t.ledger;
    const note=moved?'After '+moved.stress+' lean years, the survivors walked '+moved.options[0].days+
      ' days to '+title(s,moved.destination)+'.':t.closed?'No survivors remained.':'';
    panel.innerHTML='<div class="eyebrow">'+(t.closed?'Abandoned · year '+t.closed:'Founded · year '+t.founded)+
      '</div><h1>'+t.name+'</h1><p>'+clan(t.band)+' · '+t.skill+'</p><dl>'+
      row('Residents',people.length)+row('Food stores',days(t.food)+' rations')+
      row('Water',chosen.water)+(ledger?row('Year '+ledger.year,ledger.weather)+row('Food produced',days(ledger.produced))+
      row('Food needed',days(ledger.demand)):'')+'</dl><h2>Why here?</h2><small>'+
      founding.people.length+' settlers chose this site in year '+t.founded+'. Food and materials scored '+
      chosen.food+' + '+chosen.materials+'. Water distance and flood risk cost '+chosen.risk+
      ' points. '+(chosen.days?'They walked '+chosen.days+' days.':'They stayed at their entry camp.')+'</small><small>Overall score '+chosen.score+
      (runner?' · next option '+runner.score:' · only option')+'</small><p>'+note+'</p>';
    for(const p of people) {
      const line=document.createElement('div');
      line.innerHTML=p.name+' · '+p.house+'<span>Age '+(s.year-p.born)+'</span>';
      roster.append(line);
    }
    if(!people.length) roster.textContent=note;
    const p=s.villages[t.site];
    const houses=p.blocks.filter(b=>b.kind==='Home');
    const button='<button class="openPlan">'+(plan?'Back to territory':'Inspect village plan')+'</button>';
    if(!plan) {
      panel.querySelector('h1').insertAdjacentHTML('afterend',button);
      panel.querySelector('dl').insertAdjacentHTML('afterbegin',row('House plots',houses.length));
      return;
    }
    const b=p.blocks.find(b=>b.id===selected);
    const inhabitants=b?people.filter(q=>q.house===b.house):[];
    const way=p.ways[selected];
    const description=way?'<strong>'+(way.last<s.year?'Old trace':'Village lane')+'</strong><p>First used '+way.first+
      ' · last used '+way.last+'<br>'+days(way.total)+' estimated passages</p>':
      b?'<strong>'+(b.longhouse?'Longhouse · ':'')+(b.house||b.kind)+'</strong><p>'+b.material+' · '+b.w*2+' × '+b.h*2+' m · built '+b.built+
      (b.repaired?' · repaired '+b.repaired:'')+'<br>'+(b.vacant?'Vacant since '+b.vacant+' · '+(b.condition<=30?'foundations':'decaying'):
      b.house?inhabitants.map(a=>a.name).join(', '):b.holding?'Attached to '+p.blocks.find(q=>q.id===b.holding).house:days(t.food)+' rations in store')+'</p>':
      '<strong>Explore the village</strong><p>Click a roof or foundation to see who lived there. Click a lane to see when it was used.</p>';
    const roads=land.routes.filter(r=>(r.from===t.site||r.to===t.site)&&s.roads[Village.key(r)]).map(r=>{
      const a=s.roads[Village.key(r)],other=r.from===t.site?r.to:r.from;
      const kind=a.last<s.year?'Old trace':a.wear>=55?'Road':'Footpath';
      return '<small><b>'+kind+' to '+title(s,other)+'</b><br>First used '+a.first+' · last used '+a.last+
        (a.improved?'<br>Road since year '+a.improved[0]:'')+
        '<br>'+a.total+' passages · '+(Village.minutes(s,r)/60).toFixed(1)+' h on foot</small>';
    });
    panel.innerHTML='<div class="eyebrow">'+(p.form||'Village plan')+' · Year '+s.year+'</div><h1>'+t.name+'</h1>'+
      '<div class="planInfo">'+description+'</div><dl>'+row('Home plots',houses.length)+row('Residents',people.length)+
      row('Foundations',p.blocks.filter(b=>b.condition<=30).length)+'</dl><h2>Routes out</h2>'+
      (roads.join('')||'<small>No journeys to another settlement yet.</small>')+button;
  }
  return {draw,timeline,inspect,places};
})();
