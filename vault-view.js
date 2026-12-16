'use strict';
// A historian's view of the saved room graph, including unfinished works.
const VaultView=(()=>{
  const memory=new WeakMap();
  const glyphs=new Map([
    ['Archive','M-17 -13H17V14H-17Z M-12 -7V9 M-5 -7V9 M2 -7V9 M8 -7L13 8'],
    ['Cistern','M-17 0Q-9 -8 0 0T17 0 M-17 10Q-9 2 0 10T17 10 M-17 -10Q-9 -18 0 -10T17 -10'],
    ['Workroom','M-18 -7H18V1H-18Z M-13 2V14 M13 2V14 M-9 9H9 M-7 -13H5'],
    ['Gallery','M-18 -13H18V-8H-18Z M-12 -8V10 M-4 -8V10 M4 -8V10 M12 -8V10 M-17 12H17'],
    ['Provision room','M-14 -8Q-21 0 -14 9L-7 14H7L14 9Q21 0 14 -8L6 -12H-6Z M-17 0H17 M-8 -10V12 M8 -10V12'],
    ['Dormitory','M-18 12V-12H18V12 M-18 5H18 M-18 -3H18 M-9 -4V4 M9 -4V4'],
    ['Reading room','M0 12L-17 7V-13L0 -8L17 -13V7Z M0 12V-8 M-12 -6L-5 -4 M5 -4L12 -6'],
    ['Observatory','M0 -18L5 -5L18 0L5 5L0 18L-5 5L-18 0L-5 -5Z M-15 -15L-10 -10 M15 15L10 10 M15 -15L10 -10 M-15 15L-10 10'],
    ['Cloister','M-15 -15H15V15H-15Z M-7 -7H7V7H-7Z M13 13L7 7 M-13 -13L-7 -7 M13 -13L7 -7 M-13 13L-7 7']
  ]);
  function node(tag,cls,text) {
    const el=document.createElement(tag);
    if(cls) el.className=cls;
    if(text!=null) el.textContent=String(text);
    return el;
  }
  function svg(tag,attrs,parent,text) {
    const el=document.createElementNS('http://www.w3.org/2000/svg',tag);
    for(const [name,value] of Object.entries(attrs)) el.setAttribute(name,String(value));
    if(text!=null) el.textContent=String(text);
    parent.append(el);return el;
  }
  function map(parent,v,selected,choose) {
    const root=svg('svg',{viewBox:'0 0 896 608',role:'group','aria-label':'Subterranean plan. Choose a room.'},parent);
    root.style.cssText='width:100%;height:auto;aspect-ratio:896/608;stroke:none;fill:none;display:block;background:#101922;border-radius:9px';
    const {path,dist}=Vaults.routes(v);
    const pathEdges=new Set(path.slice(1).map((b,i)=>[b,path[i]].sort((a,b)=>a-b).join('/')));
    const p=i=>v.rooms[i];
    const grid=svg('g',{stroke:'#233441','stroke-width':1,opacity:.55},root);
    for(let x=0;x<896;x+=32) svg('path',{d:'M'+x+' 0v576'},grid);
    for(let y=0;y<576;y+=32) svg('path',{d:'M0 '+y+'h896'},grid);
    for(const [a,b] of v.links) {
      const extant=p(a).built!=null&&p(b).built!=null;
      const attrs={x1:p(a).x*16,y1:p(a).y*16,x2:p(b).x*16,y2:p(b).y*16};
      if(extant) svg('line',{...attrs,stroke:'#5b685f','stroke-width':31},root);
      svg('line',{...attrs,stroke:extant?'#243437':'#566474','stroke-width':extant?24:3,'stroke-dasharray':extant?'none':'9 8'},root);
      if(pathEdges.has(a+'/'+b)) svg('line',{...attrs,stroke:'#84e9cf','stroke-width':4,'stroke-dasharray':'8 5'},root);
    }
    for(const [i,r] of v.rooms.entries()) {
      const w=r.w*16,h=r.h*16,pick=selected===i,plan=r.built==null,relic=v.chamber===i;
      const status=plan?'Planned':r.blocked?'Blocked':!Number.isFinite(dist[i])?'Cut off':'Open';
      const color=plan?'#8b9baa':r.blocked?'#ee9b79':relic?'#f5ca83':status==='Open'?'#9ac3b7':'#98a4b1';
      const g=svg('g',{transform:'translate('+r.x*16+' '+r.y*16+')',role:'button',tabindex:0,'aria-label':r.kind+' · '+status,
        'aria-pressed':pick,'data-room':i},root);
      g.style.cursor='pointer';
      const pickRoom=()=>choose(i);
      g.addEventListener('click',pickRoom);
      g.addEventListener('keydown',e=>{
        if(e.key==='Enter'||e.key===' ') {e.preventDefault();pickRoom();parent.querySelector('[data-room="'+i+'"]').focus();}
      });
      svg('title',{},g,(i+1)+' · '+r.kind+' · '+status);
      const box={x:-w/2,y:-h/2,width:w,height:h,rx:6};
      if(pick) svg('rect',{...box,x:-w/2-9,y:-h/2-9,width:w+18,height:h+18,fill:'none',stroke:'#f8deb0','stroke-width':4},g);
      svg('rect',{...box,fill:plan?'#16212d':r.blocked?'#442b2a':relic?'#42362a':'#243b3f',stroke:color,
        'stroke-width':plan?2:5,'stroke-dasharray':plan?'6 5':'none'},g);
      if(!plan) {
        for(const dx of [-1,1]) for(const dy of [-1,1]) {
          svg('rect',{x:dx*(w/2-9)-4,y:dy*(h/2-9)-4,width:8,height:8,fill:color,opacity:.65},g);
        }
      }
      const symbol=svg('g',{fill:'none',stroke:color,'stroke-width':3,'stroke-linejoin':'round',transform:'translate(0 -15)'},g);
      if(plan) svg('path',{d:'M-14 0H14 M0 -14V14','stroke-dasharray':'4 3'},symbol);
      else if(r.blocked) svg('path',{d:'M-18 13L-15 0L-3 -5L8 13Z M10 13L20 -2L9 -11L0 -4 M-3 -6L-8 -17L5 -15L11 -11'},symbol);
      else if(i===0) svg('path',{d:'M-17 13h9V5h9V-4h9v-9h9 M-17 18h36'},symbol);
      else if(relic) svg('path',{d:'M0 -17L14 0L0 17L-14 0Z M0 -8L6 0L0 8L-6 0Z'},symbol);
      else svg('path',{d:glyphs.get(r.kind)||'M-12 0H12'},symbol);
      svg('text',{x:0,y:24,fill:'#eef4f1','font-size':Math.min(19,(w-12)/(r.kind.length*.55)),
        'font-weight':600,'text-anchor':'middle'},g,r.kind);
    }
    svg('path',{d:'M28 577v8h80v-8',stroke:'#b7c8cf',fill:'none','stroke-width':3},root);
    svg('text',{x:118,y:589,'font-size':20,fill:'#b7c8cf'},root,'5 m');
    const distance=path.length?path.length-1:0;
    svg('text',{x:866,y:589,'text-anchor':'end','font-size':20,fill:'#84e9cf'},root,
      distance?'Stair to reliquary · '+distance+' passages':v.sealed?'Route blocked':'Works unfinished');
  }

  function render(container,s,preferredSite) {
    container.replaceChildren();container.hidden=!s.realm||!s.vaults;
    if(container.hidden) {memory.delete(container);return;}
    const sites=s.vaults.sites;
    const title=node('div','panelTitle');
    title.append(node('h2',null,'Wizard vaults'));
    container.append(title);
    if(!sites.length) {
      memory.delete(container);
      container.append(node('p','inset','No vaults yet. Great wizards with craft talent can invest labour and boards to excavate hidden chambers beneath a sound home.'));
      return;
    }
    const people=new Map(s.people.map(p=>[p.id,p]));
    const who=id=>{
      const b=node('button','link',(people.get(id)||s.life.dead[id])?.name||id);
      b.dataset.person=id;return b;
    };
    const places=new Map(s.markets.map(m=>[m.id,m.name]));
    const town=id=>{
      const b=node('button','link',places.get(id)||'Unknown settlement');
      b.dataset.town=id;return b;
    };
    const past=memory.get(container);
    const last=past?.s===s&&past.preferredSite===preferredSite?past:null;
    const v=sites.find(q=>q.id===last?.id)||sites.find(q=>q.site===preferredSite)||sites.find(q=>q.sealed)||sites[0];
    const a=s.vaults.artifacts.find(item=>item.vault===v.id);
    const selected=last?.room??(v.sealed?v.chamber:0);
    memory.set(container,{s,preferredSite,id:v.id,room:selected});
    const choose=(id,room)=>{
      memory.set(container,{s,preferredSite,id,room});render(container,s,preferredSite);
    };
    const select=node('select');
    select.setAttribute('aria-label','Underground site');
    for(const q of [...sites].sort((a,b)=>a.name.localeCompare(b.name)))
      select.add(new Option(q.name+' · '+q.founded,q.id));
    select.value=v.id;select.onchange=()=>choose(select.value,null);
    title.append(select);
    const grid=node('div','inset');
    grid.style.cssText='display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,365px),1fr));gap:22px;align-items:start';
    container.append(grid);
    const left=node('div'),right=node('div');
    grid.append(left,right);
    const where=node('p');
    const district=Village.plans(s.villages[v.site]).find(d=>d.blocks.some(b=>b.id===v.building));
    const entrance=district?.blocks.find(b=>b.id===v.building);
    const label=v.house?' · Under '+v.house+(district?.name?' · '+district.name:'')+
      (entrance?.condition<=30?' · Ruins':!entrance?.house||entrance.occupied===false?' · Vacant':
        entrance.house!==v.house?' · Now '+entrance.house:''):' · Under the storehouse';
    where.append(town(v.site),label+' · Excavation begun by ',who(v.maker),' in year '+v.founded);
    left.append(where);
    const drawing=node('div');left.append(drawing);
    map(drawing,v,selected,i=>choose(v.id,i));
    const path=Vaults.routes(v);
    left.append(node('p','subtle','Gold · Reliquary    /    Rust · Collapse    /    Dashed walls · Plans'));
    const control=node('div','row'),rooms=node('select');
    rooms.setAttribute('aria-label','Vault room');
    for(const [i,r] of v.rooms.entries()) rooms.add(new Option((i+1)+' · '+r.kind,i));
    rooms.value=String(selected);rooms.onchange=()=>choose(v.id,Number(rooms.value));
    const r=v.rooms[selected];
    control.append(rooms,node('strong',null,r.w+' × '+r.h+' m'));
    left.append(control);
    const roomState=r.built==null?'On the original plan only':('Cut in '+r.built+' · '+
      (r.blocked?'Collapsed in '+r.blocked:Number.isFinite(path.dist[selected])?'Accessible from stair':'Cut off from stair'));
    left.append(node('p',null,roomState+(r.built==null?'':' · '+r.detail)));
    const status=v.abandoned?'Abandoned in '+v.abandoned:v.discovered?'First opened in '+v.discovered:v.sealed?'Sealed in '+v.sealed:'Under construction';
    right.append(node('div','eyebrow',status+' · '+v.stonework+'/'+v.rooms.length+' rooms'));
    const heading=node('h2',null,a?a.name:'Unfinished chambers');
    heading.style.cssText='font:26px Georgia,serif;margin:10px 0;color:#f8d592';
    right.append(heading);
    if(a) {
      const custody=node('p');
      if(a.owner) {
        const p=people.get(a.owner);
        custody.append('Carried by ',who(a.owner),' in ',town(p.site),'.');
      } else custody.append('Inside the reliquary. '+(path.path.length?'The stair route is open.':'The route to the pedestal is blocked.'));
      right.append(custody,node('p',null,'An active worker carrying this relic gains '+a.bonus+'% efficiency. Only the strongest carried relic applies.'));
    } else right.append(node('p',null,v.abandoned?'No relic was bound here. The chambers and the abandoned plan remain.':'The maker must finish the chambers before sealing a relic.'));
    const events=[{year:v.founded,person:v.maker,kind:'vault',house:v.house},...(a?.history||[])];
    if(v.abandoned) events.push({year:v.abandoned,person:v.maker,kind:'forsaken'});
    for(const repair of v.repairs) {
      events.push({year:repair.blocked,room:repair.room});
      events.push({year:repair.year,room:repair.room,person:repair.person,kind:'cleared'});
    }
    for(const [i,q] of v.rooms.entries()) if(q.blocked) events.push({year:q.blocked,room:i});
    const history=node('div');
    history.style.cssText='max-height:294px;overflow:auto';
    right.append(node('strong',null,'Chambers and custody'),history);
    for(const e of events.sort((a,b)=>b.year-a.year)) {
      const line=node('div','line'),text=node('div');
      if(e.person) text.append(who(e.person),' '+Vaults.describe(e));
      if(e.room!=null) text.append((e.person?' · ':'')+v.rooms[e.room].kind+(e.person?'':' collapsed'));
      if(e.site&&e.site!==v.site) text.append(' · ',town(e.site));
      line.append(node('time',null,e.year),text);history.append(line);
    }
  }
  return {render};
})();
