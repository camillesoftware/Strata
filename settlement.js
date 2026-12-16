'use strict';
// One independent state per run. Food is measured in person-days.
const Settlement=(()=>{
  const village=typeof module==='undefined'?Village:require('./village.js');
  const version=2;
  const skills=['Growers','Fishers','Herders','Foragers'];
  const clans=['Rowan','Sedge','Flint','Ochre'];
  const beginnings=['Ar','Le','Ren','Bri','Te','Ves','Sil','Ora','Fen','Ir','Kel','Mar','Nim','Da','Tor','Hal'];
  const endings=['len','na','is','ra','on','la','win','en','ia','ek','rin','an','or','as','el','in'];
  const places=['Stone','Fern','Alder','Green','Wind','Reed','Hazel','Fall','Elm','High','Rill','Bracken','Ash','Grey','West','Red'];
  const tails=['stead','mere','hollow','field','wick','wood','haven','den','hill','fold','well','vale','brook','ridge','bank','rest'];
  function draw(...keys) {
    let h=2166136261;
    for(const ch of keys.join('|')) h=Math.imul(h^ch.charCodeAt(0),16777619);
    h=Math.imul(h^h>>>16,0x7feb352d);
    h=Math.imul(h^h>>>15,0x846ca68b);
    return ((h^h>>>16)>>>0)/4294967296;
  }
  const pick=(list,n)=>list[Math.floor(n*list.length)];
  const live=p=>p.died==null&&p.left==null;
  const residents=(state,id)=>state.people.filter(p=>live(p)&&p.site===id);
  const population=s=>s.people.filter(live).length;
  const other=(r,id)=>r.from===id?r.to:r.to===id?r.from:null;
  const byId=(land,id)=>land.sites.find(p=>p.id===id);
  const travel=(s,r)=>r?Math.ceil(village.minutes(s,r)/480):0;
  const log=(s,kind,site,fields)=>s.events.push({id:s.year+'-'+s.events.length,year:s.year,kind,site,...fields});

  function initial(land) {
    if(!land.start) throw new Error('This territory has no connected starting sites');
    return {version,world:land.id,year:0,people:[],towns:[],events:[],villages:{},roads:{}};
  }

  // Entry points are the outermost connected camps in four directions.
  // The arrivals can scout one walking corridor away from their entry camp.
  function gates(land) {
    let available=land.sites.filter(p=>land.routes.some(r=>other(r,p.id)));
    const entry=[];
    for(const project of [(x,y)=>x,(x,y)=>-y,(x,y)=>-x,(x,y)=>y]) {
      const rank=p=>project(p.cell%land.width,Math.floor(p.cell/land.width));
      available.sort((a,b)=>rank(a)-rank(b)||a.cell-b.cell);
      if(available.length) entry.push(available.shift().id);
    }
    return entry;
  }

  function potential(site,skill) {
    const a=site.catchment;
    const crops=a.food/49, fish=a.fish/13, wild=a.game/49, grass=a.pasture/49;
    return .42*crops+.19*wild+.12*grass+.08*fish+
      .31*[crops,fish,grass,wild][skill];
  }

  function choices(land,s,origin,skill,size,stay) {
    const routes=land.routes.filter(r=>other(r,origin));
    const options=[];
    for(const route of [null,...routes]) {
      const id=route?other(route,origin):origin, site=byId(land,id);
      if((route||!stay)&&s.towns.some(t=>t.site===id&&t.closed==null)) continue;
      const d=land.data, a=site.catchment, days=travel(s,route);
      const food=Math.round(potential(site,skill));
      const materials=Math.min(10,Math.round((a.wood+a.stone*.4)/400));
      const water=land.legend.water[d.water[site.source]];
      const risk=Math.round(d.flood[site.cell]/4)+d.fresh[site.cell]*2;
      const score=food+materials-risk-days*2-(route?0:stay);
      options.push({site:id,score,food,materials,risk,water,days,travelFood:days*size});
    }
    return options.sort((a,b)=>b.score-a.score||a.days-b.days||byId(land,a.site).cell-byId(land,b.site).cell);
  }

  function person(s,id,house,born,site,parents=[]) {
    const name=pick(beginnings,draw(s.world,'name',id))+pick(endings,draw(s.world,'suffix',id));
    const p={id,name,house,born,site,parents,died:null};
    s.people.push(p);
    return p;
  }

  function found(land,s,band,site,people,food) {
    const old=s.towns.find(t=>t.site===site);
    let name=old?.name;
    for(let k=0;!name;k++) {
      const candidate=pick(places,draw(s.world,site,k,'place'))+pick(tails,draw(s.world,site,k,'end'));
      if(!s.towns.some(t=>t.name===candidate)) name=candidate;
    }
    for(const p of people) p.site=site;
    village.build(land,s,site,people);
    s.towns.push({site,name,band,skill:skills[band],founded:s.year,closed:null,food,stress:0,ledger:null});
    log(s,'found',site,{name,band,people:people.map(p=>p.id),food,reused:!!old});
  }

  function arrive(land,s,origin,band) {
    const n=draw(s.world,'families',band);
    const families=s.legacyBands?5+Math.floor(n*4):[5,4,4,2][band]+Math.floor(n*[4,8,6,4][band]);
    const migrants=[];
    for(let k=0;k<families;k++) {
      const family=clans[band]+'-'+(k+1);
      const adults=['a','b'].map(tag=>person(s,family+tag,family,
        s.year-22-Math.floor(15*draw(s.world,family,tag,'age')),origin));
      migrants.push(...adults);
      if(draw(s.world,family,'child')<.74)
        migrants.push(person(s,family+'c',family,s.year-1-Math.floor(5*draw(s.world,family,'age')),origin,adults.map(p=>p.id)));
    }
    const options=choices(land,s,origin,band,migrants.length,0);
    const chosen=options.find(p=>p.days<=90);
    log(s,'arrival',origin,{band,count:migrants.length,skill:skills[band],rations:90*migrants.length,
      destination:chosen?.site??null,options});
    if(!chosen) {
      for(const p of migrants) p.left=s.year;
      log(s,'leave',origin,{band,count:migrants.length});
      return;
    }
    found(land,s,band,chosen.site,migrants,migrants.length*90-chosen.travelFood);
  }

  function harvest(land,s,t,shock) {
    const people=residents(s,t.site);
    const site=byId(land,t.site), size=people.length;
    const workers=people.filter(p=>s.year-p.born>=15&&s.year-p.born<66).length;
    const climate=draw(s.world,'season',s.year), local=draw(s.world,t.site,'weather',s.year);
    const weather=shock?'Crop failure':local<land.data.flood[site.cell]/230?'Flood':
      climate<.12||local<.09?'Drought':local>.78?'Good rains':'Normal';
    const factor={'Crop failure':.12,Flood:.47,Drought:.52,'Good rains':1.18,Normal:1}[weather];
    const fieldAge=s.year-t.founded, skill=t.band;
    const productivity=potential(site,skill);
    const yieldFactor=skill===0?factor:factor*.72+.28;
    const ceiling=site.support*.49;
    const produced=Math.floor(365*Math.min(ceiling,workers*(.99+productivity*.017))*
      yieldFactor*(fieldAge===0?.86:1));
    const opening=t.food, spoiled=Math.floor(opening*.14);
    const demand=size*365, available=opening-spoiled+produced;
    const eaten=Math.min(demand,available);
    t.food=Math.min(size*365,available-eaten);
    const lost=available-eaten-t.food;
    t.ledger={year:s.year,opening,spoiled,workers,weather,produced,demand,eaten,lost,closing:t.food};
    const shortage=1-eaten/demand;
    t.stress=shortage>.05?t.stress+1:0;
    if(shortage>.05||weather==='Flood'||shock) log(s,'harvest',t.site,{weather,missing:demand-eaten,band:t.band});
    for(const p of people) {
      const age=s.year-p.born;
      const mortality=(age<6?.018:age<50?.004:.012+(age-50)*.003);
      const roll=draw(s.world,p.id,'death',s.year);
      if(roll<mortality+shortage*.23) {
        p.died=s.year;
        log(s,'death',t.site,{person:p.id,age,cause:roll<mortality?'illness':'hunger'});
      }
    }
    if(!shortage && t.food>size*20) {
      for(const a of people.filter(p=>live(p)&&p.id.endsWith('a'))) {
        const b=people.find(p=>p.id===a.house+'b'&&live(p));
        if(!b||s.year-a.born>42||people.some(p=>p.house===a.house&&s.year-p.born<2)) continue;
        if(draw(s.world,a.house,'birth',s.year)<.23) {
          const baby=person(s,a.house+'-'+s.year,a.house,s.year,t.site,[a.id,b.id]);
          log(s,'birth',t.site,{person:baby.id,parents:baby.parents});
        }
      }
    }
  }

  function reconsider(land,s,t) {
    const people=residents(s,t.site);
    if(!people.length) {
      t.closed=s.year; log(s,'empty',t.site,{band:t.band}); return;
    }
    if(t.stress<2) return;
    const options=choices(land,s,t.site,t.band,people.length,Math.min(40,t.stress*10));
    const target=options[0];
    if(target.site===t.site || target.days>14) return;
    // A lean group diverts part of its current ration to the walk.
    if(t.ledger.eaten<target.travelFood) return;
    t.ledger.eaten-=target.travelFood;
    t.ledger.travelFood=target.travelFood;
    t.closed=s.year;
    log(s,'move',t.site,{band:t.band,destination:target.site,options,stress:t.stress});
    found(land,s,t.band,target.site,people,t.food);
    t.food=0;
  }

  function restore(land,previous) {
    if(previous.world!==land.id||![1,version].includes(previous.version)) throw new Error('Incompatible settlement save');
    if(previous.version===version) return previous;
    // Replay only construction and travel from recorded events. Preserve the
    // original births, weather, migration decisions and food ledgers.
    const state=initial(land), persons=new Map(previous.people.map(p=>[p.id,p]));
    const present=new Map();
    for(let year=1;year<=previous.year;year++) {
      state.year=year;
      state.towns=previous.towns.filter(t=>t.founded<=year).map(t=>({...t,closed:t.closed>year?null:t.closed}));
      for(const event of previous.events) {
        if(event.year!==year) continue;
        state.events.push(event);
        if(event.kind==='found') {
          const group=event.people.map(id=>persons.get(id));
          for(const p of group) present.set(p.id,event.site);
          village.build(land,state,event.site,group);
        }
        if(event.kind==='birth') present.set(event.person,event.site);
        if(event.kind==='death') present.delete(event.person);
      }
      state.people=Array.from(present,([id,site])=>({...persons.get(id),site,died:null}));
      village.yearEnd(land,state);
    }
    return {...previous,version,villages:state.villages,roads:state.roads};
  }

  function advance(land,previous,{failedSite=null}={}) {
    if(previous.version===1) previous=restore(land,previous);
    if(previous.world!==land.id||previous.version!==version) throw new Error('History belongs to a different territory or version');
    const s=structuredClone(previous);
    s.year++;
    const band=s.year-1, origin=gates(land)[band];
    if(origin) arrive(land,s,origin,band);
    const active=s.towns.filter(t=>t.closed==null);
    for(const t of active) harvest(land,s,t,failedSite===t.site);
    for(const t of active) reconsider(land,s,t);
    village.yearEnd(land,s);
    return s;
  }

  function run(land,years=25,legacyBands=false) {
    if(!Number.isInteger(years)||years<0||years>50) throw new Error('Choose 0 to 50 years');
    const frames=[initial(land)];
    if(legacyBands) frames[0].legacyBands=true;
    for(let y=1;y<=years;y++) frames.push(advance(land,frames.at(-1)));
    return frames;
  }
  return {initial,advance,run,restore,residents,population,clans,skills,version};
})();
if(typeof module!=='undefined') module.exports=Settlement;
