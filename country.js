'use strict';
// Select a connected country from the survey without changing the parent world.
const Country=(()=>{
  const T=typeof module==='undefined'?Territory:require('./territory.js');
  const V=typeof module==='undefined'?Village:require('./village.js');
  const H=typeof module==='undefined'?Settlement:require('./settlement.js');
  const fields=['Moss','Cedar','Birch','Gold','Hill','Heather','Long','North','South','Lark','Iron','Deer','Fox','Oak','Bright','White'];
  const ends=['vale','ford','haven','mead','spring','marsh','field','hill','grove','wood','water','well','stead','ridge','bank','wick'];
  const syllables=['El','Jo','Ner','Ari','Ra','So','Fin','Ter','Me','Lin','Hal','Lir','Ker','Bren','Fre','Al','Cel','Mor','O','Ves','Yen'];
  const tails=['ran','n','ra','an','in','sa','i','va','lin','en','a','is','ri','o','on','eth','na','ris'];
  const choose=(list,rnd)=>list[Math.floor(rnd()*list.length)];

  function boundary(land,center,size) {
    const seen=new Set([center]),w=land.width;
    for(const i of seen) {
      if(seen.size===size) break;
      for(const j of [i-w,i+1,i+w,i-1]) {
        if(land.data.cost[j]&&Math.abs(i%w-j%w)<=1) seen.add(j);
        if(seen.size===size) break;
      }
    }
    return seen;
  }

  function prepare(land,history,anchor) {
    if(history.world!==land.id) throw new Error('Mismatched territory and history');
    const occupied=history.towns.filter(t=>!t.closed);
    const busiest=Object.values(history.roads).sort((a,b)=>b.total-a.total)[0];
    const start=anchor||occupied.find(t=>t.site===busiest?.from)?.site||occupied[0]?.site||land.start;
    const site=land.sites.find(s=>s.id===start);
    if(!site) throw new Error('Select a territory with connected starting sites');
    const cells=boundary(land,site.cell,28000);
    const allowed=new Uint8Array(land.width*land.rows);
    for(const i of cells) allowed[i]=1;
    const d={...land.data,cost:Uint8Array.from(land.data.cost,(v,i)=>allowed[i]?v:0)};
    const base=land.sites.filter(p=>cells.has(p.cell));
    // Existing locations (including abandoned villages) retain priority.
    const sites=T.sites(d,base,17,56);
    const old=land.routes.filter(r=>r.path.every(i=>cells.has(i)));
    const routes=old.concat(T.corridors(d,sites).filter(r=>!old.some(o=>
      o.from===r.from&&o.to===r.to||o.to===r.from&&o.from===r.to)));
    const region={...land,data:d,sites,routes};
    const s={year:history.year+1,world:land.id,people:[],towns:[],events:[],villages:{},roads:{}};
    if(history.legacyBands) s.legacyBands=true;
    for(const r of routes) if(history.roads[V.key(r)]) s.roads[V.key(r)]=structuredClone(history.roads[V.key(r)]);
    const settlements=[],names=new Set(history.towns.map(t=>t.name));
    for(const p of sites) {
      const oldTown=history.towns.find(t=>t.site===p.id&&!t.closed);
      const previous=history.villages[p.id];
      if(previous) s.villages[p.id]=structuredClone(previous);
      if(!oldTown&&(previous||!routes.some(r=>r.from===p.id||r.to===p.id))) continue;
      const nameDraw=V.random(land.seed^Math.imul(17891,p.cell));
      const familyDraw=V.random(land.seed^Math.imul(31397,p.cell));
      const personDraw=V.random(land.seed^Math.imul(41641,p.cell));
      const ageDraw=V.random(land.seed^Math.imul(77167,p.cell));
      let name=oldTown?.name;
      while(!name||!oldTown&&(names.has(name)||name==='Hillhill')) name=choose(fields,nameDraw)+choose(ends,nameDraw);
      names.add(name);
      const group=oldTown?structuredClone(H.residents(history,p.id)):[];
      if(!oldTown) {
        // A small farm party and an organised resettlement are both possible.
        // Productive, accessible sites attract larger groups more often.
        const access=routes.filter(r=>r.from===p.id||r.to===p.id).length;
        const appeal=Math.min(1,.55*d.food[p.cell]/100+.45*Math.min(1,access/8));
        const scale=familyDraw()+.38*(appeal-.6);
        const families=scale<.31?2+Math.floor(familyDraw()*3):
          scale<.77?5+Math.floor(familyDraw()*5):10+Math.floor(familyDraw()*7);
        for(let k=1;k<=families;k++) {
          const family=name+'-'+k;
          const household=2+Math.floor(familyDraw()*3);
          for(let j=0;j<household;j++) group.push({id:p.id+'-'+k+'-'+j,site:p.id,house:family,
            name:choose(syllables,personDraw)+choose(tails,personDraw),born:s.year-(j<2?23+Math.floor(ageDraw()*20):1+Math.floor(ageDraw()*7)),
            parents:j<2?[]:[p.id+'-'+k+'-0',p.id+'-'+k+'-1'],died:null});
        }
        V.build(region,s,p.id,group);
      }
      s.people.push(...group);
      s.towns.push({site:p.id,name,founded:oldTown?.founded??s.year,closed:null});
      // A single owner per resource cell, even beside a frontier.
      const ground=p.catchment.land.filter(i=>cells.has(i));
      const mines=ground.filter(i=>d.mineral[i]===1);
      const mean=a=>Math.round(ground.reduce((sum,i)=>sum+d[a][i],0)/ground.length);
      const rain=mean('rain'), forest=mean('timber'),heat=mean('temp');
      const hardwood=forest>=35&&heat>100&&rain>=1550;
      const softwood=forest>=20&&!hardwood;
      const forage=ground.filter(i=>d.fresh[i]<=2&&d.rain[i]>=1000&&d.rain[i]<1520&&d.biome[i]>=5).length;
      settlements.push({id:p.id,name,cell:p.cell,source:oldTown?'Existing':'New arrivals',
        food:mean('food'),pasture:mean('pasture'),forest,rain,hardwood,softwood,forage,
        mines,mineral: mines.reduce((sum,i)=>sum+d.stock[i],0),foodDays:oldTown?.food??group.length*120});
    }
    if(!settlements.length) throw new Error('No inhabitable sites in this area');
    const villages=new Set(settlements.map(p=>p.id));
    const links=routes.filter(r=>villages.has(r.from)&&villages.has(r.to));
    // Give newcomers access lanes immediately. Existing buildings, roads and
    // wear have already received their year-25 update in the source history.
    const arrivals=settlements.filter(t=>t.source==='New arrivals').map(t=>[t.id,s.villages[t.id]]);
    V.yearEnd({...region,routes:[]},{...s,villages:Object.fromEntries(arrivals)},{},true);
    const ancestors=history.people.filter(p=>p.died&&s.people.some(q=>q.parents.includes(p.id)));
    return {id:land.id+'/'+start+'/'+history.year,region,allowed,area:cells.size,settlements,links,initial:s,ancestors};
  }
  // Founder numbers can affect which site anchors the 28,000 km² boundary.
  // Recover the old survey and route ordering when resuming pre-layout saves.
  function forGenerations(land,save) {
    const original=save?.legacyBands||save?.markets?.some(m=>!save.villages?.[m.id]?.form);
    return prepare(land,H.run(land,25,original).at(-1));
  }
  return {prepare,forGenerations};
})();
if(typeof module!=='undefined') module.exports=Country;
