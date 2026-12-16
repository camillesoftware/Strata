'use strict';
// A representative day derived from the last complete census. Nothing here
// advances the clock, transfers cargo, wears a road or consumes a ration.
const Day=(()=>{
  const V=typeof module==='undefined'?Village:require('./village');
  const outside={
    Farmer:['Fields','Tend the fields'],Fisher:['Water','Fish the local waters'],
    Shepherd:['Fields','Watch the flock'],Gatherer:['Fields','Gather herbs'],
    Forager:['Fields','Forage beyond the gardens'],Woodcutter:['Fields','Work in the woods'],
    Forester:['Fields','Tend the forest'],Miner:['Fields','Work the deposit']
  };
  const offices={Merchant:'Guildhall',Carpenter:'Guildhall',Ruler:'Council hall',
    Archivist:'Council hall',Steward:'Council hall',Priest:'Shrine',Scholar:'School'};
  const subjects={Farmer:'farming',Fisher:'fishing',Shepherd:'herding',Gatherer:'herbs',
    Forager:'foraging',Woodcutter:'woodcutting',Forester:'forestry',Miner:'mining',
    Smelter:'smelting',Toolsmith:'smithing',Stoneworker:'stonework',Sawyer:'sawing timber',
    'Charcoal burner':'charcoal making',Apothecary:'remedies',Weaver:'weaving',Carrier:'transport',
    Merchant:'trade',Carpenter:'carpentry',Steward:'stewardship',Archivist:'record keeping',Ruler:'government'};
  const distance=(a,b)=>Math.hypot(a%72-b%72,Math.floor(a/72)-Math.floor(b/72));
  const valid=i=>Number.isInteger(i)&&i>=0&&i<72*36;
  // Use only recorded footpaths. Even if a legacy plan contains a stale
  // edge, don't thread a route through a new wall, a fence or a diagonal gap.
  function lanes(plan) {
    const solid=new Set([...plan.blocks,...(plan.gardens||[])].flatMap(V.footprint));
    const graph=new Map();
    function connect(a,b) {
      if(!graph.has(a)) graph.set(a,[]);
      graph.get(a).push(b);
    }
    for(const {a,b} of Object.values(plan.ways||{})) {
      if(!valid(a)||!valid(b)||solid.has(a)||solid.has(b)) continue;
      const dx=b%72-a%72,dy=Math.floor(b/72)-Math.floor(a/72);
      if(Math.abs(dx)>1||Math.abs(dy)>1||a===b) continue;
      if(dx&&dy&&(solid.has(a+dx)||solid.has(a+dy*72))) continue;
      connect(a,b);connect(b,a);
    }
    return graph;
  }
  function walk(graph,origin,destination) {
    if(!valid(origin)||!valid(destination)) return null;
    const previous=new Map([[origin,null]]);
    for(const [i] of previous) {
      if(i===destination) {
        const path=[];
        for(let j=i;j!=null;j=previous.get(j)) path.push(j);
        return path.reverse();
      }
      for(const next of graph.get(i)||[]) if(!previous.has(next)) previous.set(next,i);
    }
    return null;
  }
  function residents(s,site,district=site) {
    const root=s?.villages?.[site];
    const d=root&&V.plans(root).find(q=>q.site===district);
    if(!d) return [];
    const homes=new Set(d.blocks.filter(b=>b.kind==='Home'&&b.house&&b.occupied!==false).map(b=>b.house));
    return (s.people||[]).filter(p=>!p.died&&!p.left&&p.site===site&&homes.has(p.house))
      .sort((a,b)=>a.name.localeCompare(b.name)||a.born-b.born);
  }

  function schedule(s,site,id) {
    const root=s?.villages?.[site],m=s?.markets?.find(q=>q.id===site);
    const p=s?.people?.find(q=>q.id===id&&!q.died&&!q.left&&q.site===site);
    if(!root||!p||!m) return null;
    const all=V.plans(root),byId=new Map(all.map(d=>[d.site,d]));
    function building(condition,plans=all) {
      for(const d of plans) {
        const b=d.blocks.find(condition);
        if(b) return {district:d.site,tile:b.door,building:b.id,place:b.house||b.kind};
      }
      return null;
    }
    const address=q=>building(b=>b.house&&b.house===q.house&&b.kind==='Home'&&b.occupied!==false);
    const home=address(p);
    if(!home) return null;
    const district=byId.get(home.district);
    const oldStore=d=>typeof d.form!=='string'&&building(b=>b.kind==='Storehouse',[d]);
    const commons=d=>valid(d.focus)?{district:d.site,tile:d.focus,place:'Village lane'}:null;
    const usable=b=>b.condition>30&&b.occupied!==false&&b.active!==false;
    function local(d,base,...kinds) {
      for(const kind of kinds) {
        const stop=building(b=>b.kind===kind&&usable(b)&&(!b.holding||b.holding===base?.building),[d]);
        if(stop) return stop;
      }
      return null;
    }
    const store=oldStore(district),hub=oldStore(root);
    const freight=base=>hub||local(root,base,'Guildhall','Granary','Barn')||commons(root)||base;
    const gate=(d,kind,to)=>{
      const g=d.exits?.find(e=>e.kind===kind&&(!to||e.to===to));
      if(!g) return null;
      const market=s.markets.find(q=>q.id===g.to);
      return {district:d.site,tile:g.tile,gate:g.kind,to:g.to,
        place:(g.label||market?.name||g.kind)+' gate'};
    };
    const sick=q=>m.sick?.includes(q.id)||m.work?.some(w=>w.person===q.id&&w.blocked==='Ill');
    const work=q=>m.work?.find(w=>w.person===q.id);
    function workplace(q) {
      if(q.job==='Elder') return address(q);
      const shop=work(q)?.building||m.sites?.[q.job]?.id||m.school?.hosts?.[q.job];
      const spot=building(b=>usable(b)&&(shop?b.id===shop:b.trade===q.job))||
        (offices[q.job]&&building(b=>usable(b)&&b.kind===offices[q.job]));
      if(spot||hub) return spot||hub;
      const base=address(q),area=byId.get(base?.district)||root;
      if(q.job==='Carrier') return freight(base);
      if(q.job==='Farmer') return local(area,base,'Barn','Granary')||base;
      if(q.job==='Shepherd') return local(area,base,'Barn')||base;
      return offices[q.job]?commons(area)||base:base;
    }
    const stops=[];
    function stay(at,point,label,off=false) {
      if(!point) return;
      stops.push({at,point,label,off});
    }
    stay(0,home,'At home');
    if(sick(p)) stay(420,home,'Rest at home · illness');
    else {
      const mentor=p.mentor&&s.people.find(t=>t.id===p.mentor&&t.site===site&&!t.died&&!t.left);
      const learning=mentor&&!sick(mentor);
      const lesson=learning?'Study '+(subjects[p.study]||p.study)+' with '+mentor.name:'';
      const child=p.job==='Child',elder=p.job==='Elder';
      if(!child&&!elder) {
        stay(350,gate(district,'Water'),'Collect water');
        stay(365,home,'Morning meal');
      }
      if(child) {
        if(learning) {
          const stop=workplace(mentor);
          stay(510,stop,lesson+(mentor.job==='Elder'?'':' · observation'));
          stay(665,home,'Return to the household');
        } else stay(510,home,mentor?'Lesson postponed · mentor ill':'With the household');
      } else if(elder) {
        const pupils=s.people.filter(q=>q.mentor===p.id&&q.site===site&&!sick(q));
        if(pupils.length) stay(475,home,'Teach '+pupils.map(q=>q.name).join(' and '));
        stay(750,store||commons(district),store?'Visit the storehouse':'Meet neighbours on the lane');
        stay(840,home,'At home');
      } else {
        const task=work(p),area=outside[p.job];
        if(store) stay(420,store,'Collect supplies');
        else if(p.job==='Farmer'||p.job==='Shepherd') stay(420,local(district,home,'Barn'),'Prepare for the day');
        const lessons=s.people.filter(q=>q.mentor===p.id&&q.site===site&&!sick(q));
        if(lessons.length) {
          const stop=workplace(p);
          stay(470,stop,'Teach '+lessons.map(q=>q.name).join(' and '));
        }
        if(learning) stay(500,workplace(mentor),lesson);
        const start=learning||lessons.length?700:480;
        if(p.job==='Carrier') {
          const load=s.cargo?.find(q=>q.carrier===p.id&&q.from===site);
          const road=load&&s.roads?.[load.path?.[0]];
          const destination=road&&(road.from===site?road.to:road.from);
          const exit=destination&&gate(root,'Road',destination);
          stay(start,freight(home),exit?'Load the caravan':hub?'Handle freight at the storehouse':'Organise freight');
          if(exit) stay(start+55,exit,'On the road toward '+exit.place.replace(/ gate$/,''),true);
        } else if(task?.blocked) {
          stay(start,task.blocked==='Workshop damaged'?hub||home:workplace(p),'Work paused · '+task.blocked);
        } else if(area) {
          const exit=gate(district,area[0])||gate(root,area[0]);
          const field=p.training?.[p.job]?.field;
          const duty=field==='medicinal plants'?'Tend medicinal plants':field==='seed selection'?'Select seed in the fields':area[1];
          const activity=task?.cell!=null?duty+' · '+task.crop+' · field '+task.cell:duty;
          stay(start,exit||store||home,exit?activity:'Prepare supplies · no recorded gate',!!exit);
        } else {
          const stop=workplace(p);
          const label=stop===hub&&!offices[p.job]?'Work near the storehouse':p.job+' duties';
          stay(start,stop,label);
        }
        if(store) stay(990,store,'Visit the storehouse');
        else if(p.job==='Farmer') stay(990,local(district,home,'Granary','Barn'),'Put away farm supplies');
        else if(p.job==='Shepherd') stay(990,local(district,home,'Barn'),'Check the barn');
        stay(1080,home,'Return home');
      }
    }

    const graphs=new Map(),steps=[];
    function route(from,to) {
      const legs=[];
      function local(a,b) {
        if(a.tile===b.tile) return;
        const d=byId.get(a.district);
        if(!graphs.has(d.site)) graphs.set(d.site,lanes(d));
        const tiles=walk(graphs.get(d.site),a.tile,b.tile);
        if(!tiles) {
          legs.push({kind:'gap',duration:2,label:'No recorded lane to '+b.place});
          return;
        }
        const metres=tiles.slice(1).reduce((n,q,i)=>n+distance(tiles[i],q)*(d.metres||2),0);
        legs.push({kind:'walk',district:d.site,tiles,metres,scale:d.metres||2,duration:Math.max(1,Math.ceil(metres/60)),
          label:'Walk to '+b.place});
      }
      if(from.district===to.district) local(from,to);
      else {
        let here=from;
        const targets=[...(from.district===site||to.district===site?[]:[root]),byId.get(to.district)];
        for(const dest of targets) {
          const src=byId.get(here.district),out=gate(src,'District',dest.site),entry=gate(dest,'District',src.site);
          if(!out||!entry) return [{kind:'gap',duration:15,label:'No recorded route between districts'}];
          local(here,out);
          const w=root.regionWidth;
          const km=Math.hypot(src.cell%w-dest.cell%w,Math.floor(src.cell/w)-Math.floor(dest.cell/w));
          legs.push({kind:'cross',duration:Number.isFinite(km)?Math.max(1,Math.ceil(km*15)):15,
            label:'Between districts · toward '+(dest.name||'old centre')});
          here=entry;
        }
        local(here,to);
      }
      return legs;
    }
    let time=0;
    for(const [i,current] of stops.entries()) {
      const next=stops[i+1],legs=next?route(current.point,next.point):[];
      const end=next?Math.max(time+1,next.at-legs.reduce((a,b)=>a+b.duration,0)):1440;
      steps.push({...current.point,kind:current.off?'outside':'stay',start:time,end,label:current.label});
      time=end;
      for(const leg of legs) {
        steps.push({...leg,start:time,end:time+leg.duration});time+=leg.duration;
      }
    }
    return {person:p.id,site,home:home.district,steps};
  }
  function at(day,minute) {
    if(!day) return null;
    const t=Math.max(0,Math.min(1439.999,minute));
    const step=day.steps.find(q=>q.start<=t&&q.end>t);
    if(!step) return null;
    const result={step,district:step.district};
    if(step.kind==='stay') return {...result,x:step.tile%72+.5,y:Math.floor(step.tile/72)+.5};
    if(step.kind!=='walk') return result;
    let travel=(t-step.start)/(step.end-step.start)*step.metres/step.scale;
    for(let i=1;i<step.tiles.length;i++) {
      const a=step.tiles[i-1],b=step.tiles[i],segment=distance(a,b);
      if(travel<=segment||i===step.tiles.length-1) {
        const w=Math.min(1,travel/segment);
        return {...result,x:.5+(1-w)*(a%72)+w*(b%72),y:.5+(1-w)*Math.floor(a/72)+w*Math.floor(b/72)};
      }
      travel-=segment;
    }
    return result;
  }
  return {schedule,at,residents};
})();
if(typeof module!=='undefined') module.exports=Day;
