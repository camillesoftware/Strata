'use strict';
const Generations=(()=>{
  const E=typeof module==='undefined'?Economy:require('./economy');
  const V=typeof module==='undefined'?Village:require('./village');
  const F=typeof module==='undefined'?Families:require('./families');
  const S=typeof module==='undefined'?Society:require('./society');
  const K=typeof module==='undefined'?Skills:require('./skills');
  const A=typeof module==='undefined'?Crafting:require('./crafting');
  const D=typeof module==='undefined'?Vaults:require('./vaults');
  const B=typeof module==='undefined'?Archive:require('./archive');
  const L=typeof module==='undefined'?Livelihood:require('./livelihood');
  const U=typeof module==='undefined'?Schools:require('./schools');
  const Farm=typeof module==='undefined'?Farming:require('./farming');
  function enable(s) {
    if(s.realm) return;
    S.open(s);K.open(s);A.open(s);D.open(s);B.open(s);U.open(s);
  }
  const {note,roll,clamp}=F;
  const shops={Smelter:'Foundry',Toolsmith:'Smithy',Apothecary:'Apothecary',Weaver:'Weaving hall',
    Sawyer:'Sawpit','Charcoal burner':'Kiln',Stoneworker:'Stone yard'};
  const defaults={history:31,weather:61,decline:250,floor:4,dues:20};
  function configure(s,settings) {
    for(const [k,v] of Object.entries(settings)) {
      if(!Object.hasOwn(defaults,k)||!Number.isSafeInteger(v)||v<(k==='decline'?1:0)||v>(['floor','dues'].includes(k)?100:2147483647))
        throw new Error('Invalid setting '+k);
      if(s.month&&k==='history'&&s.life.history!==v) throw new Error('History seed requires a fresh start');
    }
    Object.assign(s.life,settings);
  }
  function start(c,settings={}) {
    const s=E.start(c);
    s.format='strata-generations';
    s.life={version:1,...defaults,dead:{},log:[],series:[],schedule:[],density:100,artifacts:[]};
    configure(s,settings);
    F.open(c,s);
    for(const m of s.markets) {
      m.newHomes=0;m.source=0;m.crop=false;m.construction=0;
      m.scrap=0;m.inUse=Array(16).fill(0);
      m.stock.boards+=8;
      m.stock.pine+=6;
    }
    // Place craft traditions where inputs or capable newcomers are available.
    const residents=F.groups(s);
    const localMetal=c.settlements.some(p=>p.mines.length)&&c.settlements.some(p=>p.hardwood);
    for(const m of s.markets) {
      if(!localMetal) m.stoneTools=true;
      m.trades=m.trades.filter(j=>!shops[j]&&(localMetal||j!=='Miner'));
    }
    for(const job of Object.keys(shops)) {
      if(['Smelter','Toolsmith'].includes(job)&&!localMetal||job==='Stoneworker'&&localMetal) continue;
      if(job==='Weaver'&&!c.settlements.some(p=>p.pasture>=32)) continue;
      if(job!=='Weaver'&&!c.settlements.some(p=>p.softwood)) continue;
      const ranked=s.markets.map((m,i)=>{
        const p=c.settlements[i];
        const access={Smelter:!!p.mines.length,Toolsmith:p.hardwood,Stoneworker:p.softwood,Apothecary:p.forage>=15,
          Weaver:p.pasture>=32,Sawyer:p.softwood,'Charcoal burner':p.softwood};
        const skill=Math.max(...residents.get(m.id).map(q=>q.talent.craft));
        const penalty=m.trades.filter(j=>shops[j]).length;
        return {m,score:roll(s,'craft',m.id,job)+skill*.01+.45*access[job]-.9*penalty};
      });
      ranked.sort((a,b)=>b.score-a.score);
      const sites=job==='Stoneworker'?ranked.filter(({m})=>c.region.sites.find(t=>t.id===m.id).catchment.stone>=600):ranked;
      for(const {m} of sites.slice(0,Math.ceil(s.markets.length/5))) m.trades.push(job);
    }
    s.year--;
    return s;
  }
  // Movable village commons. Each departure takes the same fraction of the
  // opening purse and grain. A depopulated village leaves its treasury behind.
  function relocate(s,locals) {
    for(const m of s.markets) {
      const residents=locals.get(m.id);
      const cash=Math.floor(m.cash/Math.max(1,residents.length));
      const food=Math.min(2,Math.floor(m.stock.food/Math.max(1,residents.length)));
      for(const p of residents) if(!p.died&&p.site!==m.id) {
        const dest=E.market(s,p.site);
        m.cash-=cash;dest.cash+=cash;
        m.stock.food-=food;dest.stock.food+=food;
      }
    }
  }
  // The communities share an annual levy as an equal per-resident dividend.
  // Remainders go to the largest fractional claims. No money is minted.
  function commons(s) {
    let pool=0;
    for(const m of s.markets) {
      const paid=Math.floor(m.cash*s.life.dues/100);
      pool+=paid;m.dividend=-paid;
    }
    if(!s.people.length) return;
    let left=pool;
    const claims=s.markets.map(m=>{
      const value=pool*m.n/s.people.length,coins=Math.floor(value);
      m.dividend+=coins;left-=coins;return {m,fraction:value-coins};
    });
    claims.sort((a,b)=>b.fraction-a.fraction);
    for(const {m} of claims) {
      if(left>0) {m.dividend++;left--;}
      m.cash+=m.dividend;
    }
  }
  function schedule(s,e) {
    if(!['plague','crop','source','drought'].includes(e.kind)||!Number.isSafeInteger(e.year)||e.year<=s.year||
      (e.site&&!s.markets.some(m=>m.id===e.site))||(!e.site&&['crop','source'].includes(e.kind))||
      (e.sex&&!['M','F'].includes(e.sex))||e.kind!=='crop'&&(!Number.isInteger(e.strength)||e.strength<=0||e.strength>100))
      throw new Error('Check event type, future year, location and percentage');
    s.life.schedule.push({kind:e.kind,site:e.site||null,year:e.year,sex:e.kind==='plague'?e.sex||null:null,
      strength:e.kind==='crop'?0:e.strength});
  }
  function climate(s,m,events) {
    const wide=F.draw(s.life.weather,'rain',s.year),local=F.draw(s.life.weather,m.id,s.year);
    const factor=(wide<.07?.76:wide>.89?1.12:1)*(local<.09?.71:.91+.17*local);
    const shock=events.filter(e=>e.kind==='drought'&&(!e.site||e.site===m.id));
    const result=factor*shock.reduce((a,e)=>a*(1-e.strength/100),1);
    return {label:result<.8?'Drought':result>1.09?'Good rains':'Normal',factor:result};
  }
  function magic(s,m,people) {
    const density=Math.min(100,s.life.density+m.source);
    // A year's remaining creature supply limits training. Acquired levels
    // never decay, even when the world can no longer train a successor.
    let supply=Math.ceil(density*.11);
    const candidates=people.filter(p=>p.talent.magic>=94&&s.year-p.born>=16&&s.year-p.born<66)
      .sort((a,b)=>b.talent.magic-a.talent.magic);
    for(const p of candidates) {
      const ceiling=Math.floor(Math.sqrt(density/100)*p.talent.magic);
      const gain=Math.min(supply,4,ceiling-(p.level||0));
      if(gain>0) {
        supply-=gain;p.efficiency*=.77;
        const was=p.level||0;
        p.level=was+gain;
        for(const level of [12,70]) if(was<level&&level<=p.level) note(s,m.id,'magic',{person:p.id,level});
      }
      if(p.level>=70&&p.talent.craft>=92&&!p.seal&&!m.relic&&m.stock.boards>=3&&m.stock.tools>=2) {
        m.stock.boards-=3;m.stock.tools-=2;m.construction+=3;
        if(m.pairs) m.pairs=Math.min(m.pairs,m.stock.tools);
        const plots=V.blocks(s.villages[m.id]);
        const store=plots.find(b=>b.kind==='Storehouse'||b.kind==='Granary')||
          plots.find(b=>b.kind==='Home'&&b.house===p.house);
        const id='seal-'+store.id;
        s.life.artifacts.push({id,building:store.id,site:m.id,creator:p.id,year:s.year});
        m.relic=id;p.seal=id;
        note(s,m.id,'seal',{person:p.id,building:store.id,artifact:id});
      }
    }
    m.ward=!!m.relic&&V.blocks(s.villages[m.id]).some(b=>m.relic==='seal-'+b.id&&b.condition>30);
    if(m.ward) m.storage+=75;
  }
  function seeds(s) {
    for(const a of s.cargo) if(a.g==='herbs'||a.g==='medicine') a.seedLot=E.market(s,a.from).crop;
    for(const a of s.arrivals) if(a.seedLot) {
      const m=E.market(s,a.to);
      if(m.crop||!m.n||!s.villages[m.id].gardens.length||roll(s,'seed',a.from,a.to,s.month)>.025) continue;
      m.crop=true;note(s,m.id,'cultivated',{from:a.from});
    }
  }
  function build(s,m,job) {
    const plan=s.villages[m.id];
    let b=plan.blocks.find(q=>q.trade===job);
    if(!b&&m.stock.boards>=3) {
      b=V.place(plan,null,s.year,shops[job]);
      if(b) {
        m.stock.boards-=3;m.construction+=3;b.trade=job;
        note(s,m.id,'workshop',{building:b.id,trade:job,cost:3});
      }
    }
    if(b) m.sites[job]={id:b.id,condition:b.condition};
    return !!b;
  }
  function maintain(s,m) {
    const plan=s.villages[m.id];
    if(s.month) {
      const buildings=V.blocks(plan).filter(b=>b.occupied);
      for(const b of buildings) b.condition=Math.max(0,b.condition-(b.material==='Stone'?3:5));
      // Maintenance boards paid during last year's monthly rounds.
      buildings.sort((a,b)=>a.condition-b.condition);
      for(const b of buildings.slice(0,m.repairs)) b.condition=Math.min(100,b.condition+14);
    }
    m.repairs=0;
    // Ordinary provisions are spread among households. A trading centre
    // with a recurring surplus can commission a granary at its own expense.
    if(plan.form&&m.civic?.market&&m.year?.food>m.year.eaten*1.15&&m.stock.food>m.n*3&&
       m.stock.boards>=8&&!V.blocks(plan).some(b=>b.kind==='Granary')) {
      const b=V.place(plan,null,s.year,'Granary');
      if(b) {
        m.stock.boards-=6;m.construction+=6;
        note(s,m.id,'public',{building:b.id,name:b.kind,cost:6});
      }
    }
    m.storage=0;
    for(const d of V.plans(plan)) {
      if(!d.form) {
        m.storage+=d===plan?Math.round((120+d.gardens.length*6)*(.25+.75*d.blocks[0].condition/100)):
          Math.round(d.blocks[0].condition*.95);
        continue;
      }
      for(const b of d.blocks) if(b.occupied) {
        const capacity=b.kind==='Granary'?100:b.kind==='Barn'?38:b.kind==='Home'?b.w*b.h+4:0;
        m.storage+=Math.round(capacity*(.25+.75*b.condition/100));
      }
    }
  }
  function appoint(s,m,p,job) {
    const old=p.job;
    if(old!==job) {
      if(job!=='Child') note(s,m.id,'trade',{person:p.id,job,former:old});
      p.experience=!old&&s.month===0?clamp(s.year-p.born-16,0,12):0;
    } else p.experience=Math.min(12,p.experience+1);
    p.job=job;
    const aptitude=['Farmer','Fisher','Forager'].includes(job)?p.talent.farm:job==='Carrier'?p.talent.travel:p.talent.craft;
    p.efficiency=(.79+aptitude*.003+p.experience*.012)*(s.year-p.born>=56?.85:1);
  }
  function jobs(c,s,m,people,i) {
    const p=c.settlements[i],staff=[];
    for(const q of people) {
      const age=s.year-q.born;
      if(age<15||age>=66&&m.civic?.ruler!==q.id) appoint(s,m,q,age<15?'Child':'Elder');
      else staff.push(q);
    }
    m.sites={};m.roles=[];
    const specialist=s.realm?m.foodPlan.specialists:Math.min(Math.floor(staff.length*.46),Math.max(0,staff.length-2));
    let available=staff.slice();
    if(s.realm) {
      U.staff(s,m,available,appoint);
      S.staff(s,m,available,appoint,specialist-(staff.length-available.length)-Math.min(m.trades.length,4));
    }
    const trades=m.trades.filter(j=>j!=='Miner'||p.mines.some(k=>s.mines[k]>0));
    if(!s.markets.some(q=>q.crop)&&!c.settlements.some(q=>q.forage>=15)) {
      const k=trades.indexOf('Apothecary');
      if(k>=0) trades.splice(k,1);
      if(m.stoneTools&&trades.includes('Charcoal burner')) trades.splice(trades.indexOf('Charcoal burner'),1);
    }
    if(m.crop&&!trades.includes('Gatherer')) trades.push('Gatherer');
    const priority=j=>j==='Carrier'?50:j==='Miner'?30:shops[j]?18:j==='Gatherer'&&m.crop?16:j==='Forester'?8:12;
    trades.sort((a,b)=>priority(b)-priority(a));
    // Expand an established workshop when its store is selling through.
    // Renew existing posts at a lower threshold to avoid annual oscillation.
    const scale={Apothecary:23,Weaver:28,Toolsmith:36,Stoneworker:21,Sawyer:50,Smelter:55,Miner:52,
      Shepherd:54,'Charcoal burner':46,Gatherer:52,Woodcutter:60,Carrier:38};
    for(const job of trades.slice()) {
      const unit=scale[job];
      if(!unit) continue;
      const g=E.recipes[job]?.[0],stock=m.stock[g]||0;
      const slots=Math.min(4,Math.round(people.length/unit));
      for(let k=1;k<slots;k++) {
        if(job==='Carrier'||stock<(m.needs[g]+E.recipes[job][1]*(staff.filter(q=>q.job===job).length>k?4:2)))
          trades.push(job);
      }
    }
    for(const job of trades) {
      if(staff.length-available.length>=specialist||!available.length) break;
      if(shops[job]&&!build(s,m,job)) continue;
      const score=q=>q.talent[job==='Carrier'?'travel':'craft']-.35*q.talent.farm+(s.realm?K.score(q,job)+
        (q.training?.[job]?.taught>=24?50:0):0)+
        (q.job===job?125:q.job&&q.job!=='Farmer'&&q.job!=='Child'?-45:0);
      const worker=available.reduce((a,b)=>score(a)>=score(b)?a:b);
      appoint(s,m,worker,job);
      m.roles.push(job);available.splice(available.indexOf(worker),1);
    }
    const survey=c.region.sites.find(q=>q.id===m.id);
    if(p.food<36||!c.settlements.some(t=>t.mines.length)) {
      const {fish,game}=survey.catchment;
      m.fishing=2+Math.min(1.4,fish/650);
      m.foraging=1+Math.min(1.85,game/2250);
      const slots={Fisher:Math.floor(fish/190),Forager:Math.floor(game/800)};
      for(const job of ['Fisher','Forager']) {
        const wild=job==='Fisher'?m.fishing:m.foraging;
        if(wild<(.95+p.food*.022)) continue;
        available.sort((a,b)=>Number(b.job===job)-Number(a.job===job)||b.talent.farm-a.talent.farm);
        const count=Math.min(slots[job],Math.max(0,available.length-1));
        for(const q of available.splice(0,count)) {
          appoint(s,m,q,job);m.roles.push(job);
        }
      }
    }
    for(const q of available) {
      appoint(s,m,q,'Farmer');m.roles.push('Farmer');
    }
    const fields=survey.support;
    const coverage=.33+(s.villages[m.id].wards||[]).reduce((a,d)=>a+(d.outlying ? .025 : .105),0);
    m.fieldShare=Math.min(1,fields*coverage/Math.max(1,available.length));
    m.rations=L.rations(s,people);
    if(s.realm) m.foodPlan.producers=m.roles.filter(L.food).length;
    m.n=people.length;
    m.stress=0;
  }
  function census(s,start,opening,yearly) {
    const ages=Array.from({length:10},()=>[0,0]),jobs={};
    let women=0,men=0;
    for(const p of s.people) {
      const female=p.sex==='F';
      if(female) women++;else men++;
      ages[Math.min(9,Math.floor((s.year-p.born)/10))][female?0:1]++;
      jobs[p.job]=(jobs[p.job]||0)+1;
    }
    const events=s.life.log.slice(start);
    const n=kind=>events.filter(e=>e.kind===kind).length;
    const total=f=>s.markets.reduce((a,m)=>a+f(m),0);
    const row={year:s.year,population:s.people.length,women,men,ages,jobs,births:n('birth'),deaths:n('death'),
      unions:n('union'),moves:events.filter(e=>e.kind==='move'&&e.from!==e.site).length,
      villages:total(m=>+!!m.n),homes:total(m=>V.blocks(s.villages[m.id]).filter(b=>b.kind==='Home'&&b.occupied).length),
      construction:total(m=>m.construction),density:s.life.density,
      mages:s.people.filter(p=>p.level>=12).length,great:s.people.filter(p=>p.level>=70).length,
      relics:s.life.artifacts.length,crops:total(m=>+m.crop),...yearly};
    if(row.population!==opening+row.births-row.deaths||total(m=>m.n)!==row.population) throw new Error('Unbalanced population');
    s.life.series.push(row);
    return row;
  }
  function year(c,s) {
    if(s.format!=='strata-generations'||s.life.version!==1||s.country!==c.id||s.month%12!==0||
      s.year!==c.initial.year-1+s.month/12) throw new Error('Incompatible year or country');
    const start=s.life.log.length,opening=s.people.length;
    s.year++;
    const events=s.life.schedule.filter(e=>e.year===s.year);
    if(!s.life.depleted&&!s.markets[0].stoneTools&&!Object.values(s.mines).some(v=>v>0)) {
      s.life.depleted=s.year;
      note(s,null,'depleted',{});
      for(const m of s.markets) {
        m.pairs=0;
        m.canSubstitute=c.region.sites.find(p=>p.id===m.id).catchment.stone>=600;
      }
    }
    if(s.month) s.life.density=Math.max(s.life.floor,s.life.density-(100-s.life.floor)/s.life.decline);
    const net=E.network(c,s,{});
    net.near=net.dist.map(dist=>dist.map((_,i)=>i).filter(i=>dist[i]<=1900).sort((a,b)=>dist[a]-dist[b]));
    for(const e of events) {
      note(s,e.site,e.kind,{strength:e.strength,sex:e.sex});
      if(e.kind==='crop') E.market(s,e.site).crop=true;
      if(e.kind==='source') E.market(s,e.site).source+=e.strength;
    }
    const before=F.groups(s);
    if(s.month||events.some(e=>e.kind==='plague')) F.annual(s,events,net);
    const locals=F.groups(s);
    for(const m of s.markets) {m.construction=0;maintain(s,m);}
    if(s.realm) S.year(c,s,net,locals,start);
    relocate(s,before);
    if(s.realm) {L.plan(c,s,locals);U.prepare(c,s,net,locals);}
    for(const [i,m] of s.markets.entries()) {
      const people=locals.get(m.id);
      F.house(s,m,people,s.realm?()=>S.expand(c,s,m,true):null);
      if(!people.length&&m.n) note(s,m.id,'abandoned',{});
      m.weather=climate(s,m,events);
      jobs(c,s,m,people,i);
      magic(s,m,people);
    }
    if(s.month) commons(s);
    if(s.realm) {
      S.settle(s,locals);
      L.prepare(s,locals,net);K.year(c,s,L);A.year(c,s);D.year(c,s);
    }
    for(const m of s.markets) m.year={sales:0,spent:0,hunger:0,untreated:0,food:0,eaten:0};
    if(s.realm) for(const [i,m] of s.markets.entries()) {
      Farm.plant(c,s,m,locals.get(m.id),i);
      Object.assign(m.year,{imports:0,exports:0,receipts:{},shipped:{},output:{}});
    }
    const totals={hunger:0,untreated:0,food:0,eaten:0,trade:0,tools:0,medicine:0,recycled:0,mined:0};
    for(let j=0;j<12;j++) {
      E.tick(c,s,{network:net});
      if(s.realm) Farm.settle(s);
      if(s.realm) for(const a of s.cargo) {
        const y=E.market(s,a.from).year;
        y.receipts[a.g]=(y.receipts[a.g]||0)+a.value;
      }
      seeds(s);
      for(const m of s.markets) {
        const l=m.log,y=m.year;
        if(s.realm) L.tally(m);
        y.hunger+=m.hungry;y.untreated+=m.ill;y.food+=l.made.food;y.eaten+=l.used.food;
        y.sales+=l.sales;y.spent+=l.spent;
        totals.hunger+=m.hungry;totals.untreated+=m.ill;totals.food+=l.made.food;
        totals.recycled+=l.recycled;totals.mined+=l.made.ore-l.recycled;
        totals.eaten+=l.used.food;totals.trade+=l.sales;totals.tools+=m.missing.tools;totals.medicine+=l.made.medicine;
      }
    }
    if(s.realm) {
      K.finish(s);L.finish(s,locals);A.finish(s);B.finish(s,start);
      const rows=L.cohorts(s,locals);
      for(const k of ['masters','producers','workers','places','used']) totals[k]=rows.reduce((n,r)=>n+r[k],0);
      Object.assign(totals,S.totals(s),{vaults:s.vaults.sites.length,treasures:s.vaults.artifacts.length,
        fixtures:s.craft.totals.made});
    }
    return census(s,start,opening,totals);
  }
  function check(c,s) {
    if(s.format!=='strata-generations'||s.life?.version!==1||s.version!==1||s.country!==c.id||
      s.seed!==c.region.seed||!Number.isSafeInteger(s.month)||s.month<12||s.month%12||
      s.year!==c.initial.year-1+s.month/12||s.life.series.length!==s.month/12||
      s.markets.length!==c.settlements.length) throw new Error('Incompatible Generations save');
    configure(s,Object.fromEntries(Object.keys(defaults).map(k=>[k,s.life[k]])));
    E.check(s);
    const living=new Map(s.people.map(p=>[p.id,p])),locals=F.groups(s);
    if(living.size!==s.people.length||s.life.series.at(-1).population!==living.size)
      throw new Error('Inconsistent census');
    for(const [i,m] of s.markets.entries()) {
      const residents=locals.get(m.id),plan=s.villages[m.id];
      if(c.settlements[i].id!==m.id||m.n!==residents.length||!plan) throw new Error('Mismatched village');
      const houses=new Set(V.blocks(plan).filter(b=>b.occupied&&b.kind==='Home').map(b=>b.house));
      for(const p of residents) {
        const mate=living.get(p.partner);
        if(p.died||s.life.dead[p.id]||!['F','M'].includes(p.sex)||p.born>s.year||!houses.has(p.house)||
          (p.partner&&(mate?.partner!==p.id||mate.site!==m.id||mate.house!==p.house||mate.sex===p.sex)))
          throw new Error('Invalid household for '+p.id+' at '+m.name);
        if(shops[p.job]&&!plan.blocks.some(b=>b.occupied&&b.trade===p.job))
          throw new Error('Missing workshop for '+p.id);
      }
    }
    if(new Set(s.life.artifacts.map(a=>a.id)).size!==s.life.artifacts.length) throw new Error('Duplicate relic');
    for(const a of s.life.artifacts) if(E.market(s,a.site).relic!==a.id||
      !V.blocks(s.villages[a.site]).some(b=>b.id===a.building)||!(living.has(a.creator)||s.life.dead[a.creator]))
      throw new Error('Missing relic or maker');
    if(s.realm) {S.check(s);K.check(s);A.check(s);D.check(s);B.check(s);U.check(s);L.check(s);Farm.check(c,s);}
    return s;
  }
  return {start,enable,year,schedule,configure,check,defaults,shops};
})();
if(typeof module!=='undefined') module.exports=Generations;
