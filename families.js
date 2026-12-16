'use strict';
// The live census and the register of the dead share permanent person IDs.
const Families=(()=>{
  const V=typeof module==='undefined'?Village:require('./village');
  const clamp=(x,l,h)=>Math.max(l,Math.min(h,x));
  function draw(seed,...keys) {
    let h=seed|0;
    for(const ch of keys.join('|')) h=Math.imul(h^ch.charCodeAt(0),16777619);
    h=Math.imul(h^(h>>>16),0x7feb352d);
    h=Math.imul(h^(h>>>15),0x846ca68b);
    return ((h^h>>>16)>>>0)/4294967296;
  }
  function note(s,site,kind,fields) {
    s.life.log.push({year:s.year,site,kind,...fields});
  }
  const roll=(s,...keys)=>draw(s.life.history,...keys);
  function initPerson(s,p,sex) {
    const r=key=>roll(s,key,p.id);
    p.sex=sex||(r('sex')<.512?'M':'F');
    p.talent={farm:Math.floor(101*r('farm')),craft:Math.floor(101*r('craft')),
      magic:Math.floor(101*r('magic')),travel:Math.floor(101*r('travel'))};
    p.untreated=0;p.job=null;p.experience=0;p.partner=null;
    p.origin=p.site;p.birthHouse=p.house;
    return p;
  }
  function create(s,site,house,born,parents,sex,id) {
    const a=['Ai','Bri','Ca','Der','Eri','Fe','Gor','He','Il','Jo','Ken','Le','Myr','Nor','Or','Per','Qui','Ren','Si','Tor','U','Val','Wy','Ze'];
    const b=['ran','nat','la','n','iel','sten','lin','ith','wen','sa','an','fen','ria','or','s','dar','min','a','vin','hen'];
    const name=a[Math.floor(roll(s,'first',id)*a.length)]+b[Math.floor(roll(s,'last',id)*b.length)];
    const p=initPerson(s,{id,name,site,house,born,parents,died:null},sex);
    s.people.push(p);
    return p;
  }
  function pair(a,b) {a.partner=b.id;b.partner=a.id;}
  function groups(s) {
    const g=new Map(s.markets.map(m=>[m.id,[]]));
    for(const p of s.people) g.get(p.site).push(p);
    return g;
  }
  // A cross section of migrating families, including older children and
  // widowed grandparents. Settlers already present keep their dates and IDs.
  function open(c,s) {
    for(const old of c.ancestors||[]) {
      const p=initPerson(s,structuredClone(old),old.id.endsWith('a')?'F':'M');
      p.job='Settler';p.cause='settlement years';s.life.dead[p.id]=p;
    }
    const locals=groups(s);
    for(const [i,m] of s.markets.entries()) {
      const people=locals.get(m.id),incoming=c.settlements[i].source==='New arrivals';
      for(const house of new Set(people.map(q=>q.house))) {
        const family=people.filter(q=>q.house===house),parents=family.filter(q=>!q.parents.length);
        const kids=family.filter(q=>q.parents.length);
        const r=k=>roll(s,house,k);
        for(const p of family) initPerson(s,p,p.parents.length?null:
          incoming?(p.id.endsWith('-0')?'F':'M'):(p.id.endsWith('a')?'F':'M'));
        if(parents.length===2) pair(...parents);
        if(!incoming) continue;
        const [mother,father]=parents;
        const age=22+Math.floor(r('age')*30);
        mother.born=s.year-age;
        father.born=mother.born-Math.floor(r('gap')*9)+1;
        const youngest=Math.max(0,age-41)+Math.floor(r('first child')*Math.min(5,age-20));
        const count=Math.min(1+Math.floor((age-19-youngest)/2),kids.length+Math.floor(r('size')*3));
        while(kids.length<count) kids.push(create(s,m.id,house,0,[mother.id,father.id],null,house+'-child'+kids.length));
        for(const [j,p] of kids.entries()) {
          const span=age-19-youngest-2*(kids.length-1);
          p.born=s.year-youngest-j*2-Math.floor(Math.max(0,span)*j/Math.max(1,kids.length-1));
        }
        if(age<=46&&r('elder')<.46) {
          const elder=create(s,m.id,house,mother.born-20-Math.floor(r('generation')*12),[],r('widow')<.62?'F':'M',house+'-elder');
          mother.parents=[elder.id];
        }
        mother.lastBirth=kids.length?kids[0].born:null;
      }
      const n=s.people.filter(q=>q.site===m.id).length;
      if(incoming) {
        m.stock.food=4*n;m.stock.tools=Math.ceil(n/4);m.cash=140*n;
      }
      m.n=n;m.stress=0;m.repairs=0;
    }
    s.money=s.markets.reduce((n,m)=>n+m.cash,0);
    for(const child of s.people) for(const id of child.parents) {
      const p=s.people.find(q=>q.id===id);
      if(p?.sex==='F') p.lastBirth=Math.max(p.lastBirth??-Infinity,child.born);
    }
  }
  function mortality(age) {
    if(age<2) return .109;
    if(age<=5) return .024;
    if(age<15) return .006;
    if(age<40) return .0065;
    return Math.min(1,.009*Math.exp((age-40)/11.5));
  }
  function deaths(s,events) {
    const alive=new Map(s.people.map(q=>[q.id,q]));
    const markets=new Map(s.markets.map(m=>[m.id,m]));
    for(const p of s.people) {
      const m=markets.get(p.site),age=s.year-p.born;
      const risks=[['age or illness',mortality(age)],['hunger',Math.min(.65,m.stress*.043)],
        ['untreated illness',p.untreated*.009]];
      for(const e of events) if(e.kind==='plague'&&(!e.site||e.site===p.site)&&
        (!e.sex||e.sex===p.sex)) risks.unshift(['plague',e.strength/100]);
      p.untreated=0;
      const cause=risks.find(([k,r])=>roll(s,k,p.id,s.year)<r);
      if(!cause) continue;
      if(p.partner&&alive.has(p.partner)) alive.get(p.partner).partner=null;
      p.died=s.year;p.cause=cause[0];
      alive.delete(p.id);s.life.dead[p.id]=p;
      note(s,p.site,'death',{person:p.id,cause:p.cause,age});
    }
    s.people=[...alive.values()];
    return alive;
  }
  function move(s,p,site,house,reason) {
    if(p.site===site&&p.house===house) return;
    note(s,site,'move',{person:p.id,from:p.site,oldHouse:p.house,house,reason});
    p.site=site;p.house=house;
  }
  function care(s,locals,net) {
    for(const [i,m] of s.markets.entries()) {
      const here=locals.get(m.id);
      for(const p of here) {
        if(s.year-p.born>=16||p.site!==m.id||here.some(q=>q.house===p.house&&s.year-q.born>=16)) continue;
        let adult;
        for(const j of net.near[i]) {
          adult=locals.get(s.markets[j].id).find(q=>q.house!==p.house&&s.year-q.born>=20);
          if(adult) break;
        }
        if(adult) move(s,p,adult.site,adult.house,'fostered');
      }
    }
  }
  // Close kin include half-siblings, uncles/aunts and first cousins.
  function matches(s,alive,net) {
    const lookup=id=>alive.get(id)||s.life.dead[id];
    const kin=p=>new Set([p.id,...p.parents,...p.parents.flatMap(id=>lookup(id)?.parents||[])]);
    const index=new Map(s.markets.map((m,i)=>[m.id,i]));
    const males=s.markets.map(()=>[]),women=[],dependents=new Map();
    for(const p of s.people) {
      const age=s.year-p.born;
      if(age<16) for(const id of p.parents) {
        if(!dependents.has(id)) dependents.set(id,[]);
        dependents.get(id).push(p);
      }
      if(p.partner||age<18||age>64) continue;
      const rand=roll(s,'marry',p.id,s.year);
      if(rand>(age<21?.19:age<36?.57:age<48?.29:.09)) continue;
      if(p.sex==='M') males[index.get(p.site)].push(p);
      else women.push({p,rand});
    }
    const size=new Map();
    for(const q of s.people) size.set(q.house,(size.get(q.house)||0)+1);
    for(const {p:a} of women.sort((a,b)=>a.rand-b.rand)) {
      const i=index.get(a.site),related=kin(a);
      let best,score=-Infinity;
      for(const j of net.near[i]) for(const b of males[j]) {
        if(b.partner||a.house===b.house||Math.abs(a.born-b.born)>14) continue;
        const rating=roll(s,'meet',a.id,b.id,s.year)*9-Math.abs(a.born-b.born-2)*.45-net.dist[i][j]/260;
        if(rating<=score||[...kin(b)].some(id=>related.has(id))) continue;
        best=b;score=rating;
      }
      if(!best) continue;
      const b=best;
      const quality=q=>{
        const m=s.markets[index.get(q.site)];
        return Math.min(5,m.stock.food/Math.max(1,m.n))-m.stress-size.get(q.house)*.45+roll(s,'stay',q.id);
      };
      const [host,guest]=quality(a)>quality(b)?[a,b]:[b,a];
      pair(a,b);
      note(s,host.site,'union',{person:a.id,other:b.id});
      for(const q of [guest,...(dependents.get(guest.id)||[])]) {
        size.set(q.house,size.get(q.house)-1);
        move(s,q,host.site,host.house,'union');
        size.set(host.house,size.get(host.house)+1);
      }
    }
  }
  function births(s,alive) {
    const locals=groups(s);
    for(const m of s.markets) {
      const group=locals.get(m.id);
      const housing=V.blocks(s.villages[m.id]).filter(b=>b.kind==='Home'&&b.condition>30).length;
      const space=clamp((housing*6-group.length)/Math.max(1,housing*2),.12,1);
      for(const p of group) {
        const age=s.year-p.born;
        if(!p.partner||p.sex!=='F'||age<18||age>=44||s.year-p.lastBirth<2) continue;
        const mate=alive.get(p.partner);
        const chance=(age<32?.38:age<38?.31:.15)*space*clamp(1-m.stress*.28,.15,1);
        if(roll(s,'birth',p.id,s.year)>=chance) continue;
        // A maternal line has at most one child per year. The lineage avoids
        // shifting another family's random draws when a birth is prevented.
        const child=create(s,p.site,p.house,s.year,[p.id,mate.id],null,p.id+'/'+s.year);
        p.lastBirth=s.year;
        note(s,m.id,'birth',{person:child.id,parents:child.parents});
      }
    }
  }
  function house(s,m,group,openFarm) {
    const plan=s.villages[m.id];
    const counts=new Map();
    for(const p of group) counts.set(p.house,(counts.get(p.house)||0)+1);
    for(const home of V.blocks(plan).filter(b=>b.kind==='Home')) {
      if((counts.get(home.house)||0)<5) continue;
      const mothers=group.filter(p=>p.house===home.house&&p.partner&&p.sex==='F').sort((a,b)=>b.born-a.born);
      for(const p of mothers) {
        const unit=group.filter(q=>q.house===home.house&&(q===p||q.id===p.partner||
          (q.parents.includes(p.id)||q.parents.includes(p.partner))&&s.year-q.born<16));
        if(unit.length>=counts.get(home.house)-1||counts.get(home.house)<5) break;
        if(s.realm&&!group.some(q=>q.house===home.house&&s.year-q.born>=16&&!unit.includes(q))) continue;
        const id=m.name+'-'+s.year+'-'+(++m.newHomes);
        let b=V.blocks(plan).find(q=>q.kind==='Home'&&!counts.get(q.house));
        const cost=b?(b.condition>50?1:3):5;
        if(cost>m.stock.boards) break;
        if(b) {
          (b.previous??=[]).push({house:b.house,until:b.vacant??s.year});
          b.house=id;b.condition=100;b.repaired=s.year;
        } else {
          let plots=V.plans(plan);
          if(openFarm&&plan.farmPlots&&!m.civic.tier) {
            const vacant=plots.filter(d=>d.blocks.filter(q=>q.kind==='Home').length<d.farmPlots);
            // A growing farm family can clear a separate holding rather than
            // occupying its neighbours' grazing land. Keep dense infill as
            // a fallback where every adjacent cell is already in use.
            if(!vacant.length&&plots.length<4) {
              if(m.stock.boards<cost+4) break;
              const outlying=openFarm();
              if(outlying) vacant.push(outlying);
            }
            if(vacant.length) plots=vacant;
          }
          for(const d of plots) {
            b=V.place(d,id,s.year);
            if(b) break;
          }
        }
        if(!b) break;
        m.stock.boards-=cost;m.construction+=cost;
        note(s,m.id,cost===5?'built':'reused',{building:b.id,house:id,person:p.id,cost});
        counts.set(home.house,counts.get(home.house)-unit.length);counts.set(id,unit.length);
        for(const q of unit) move(s,q,m.id,id,'new home');
      }
    }
  }
  function annual(s,events,net) {
    const alive=deaths(s,events);
    if(!s.month) return;
    matches(s,alive,net);
    care(s,groups(s),net);
    births(s,alive);
  }
  return {open,annual,house,groups,draw,note,roll,clamp,move};
})();
if(typeof module!=='undefined') module.exports=Families;
