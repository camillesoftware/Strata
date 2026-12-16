'use strict';
// A stateful layer over the country market. All transfers settle before January.
const Society=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const V=typeof module==='undefined'?Village:require('./village');
  const {roll,note}=F;
  const tier=['Village','Market town','City'];
  function open(s) {
    if(s.realm) throw new Error('This history already has a government layer');
    s.realm={version:1,first:s.year+1,crowns:[],private:0};
    for(const m of s.markets) {
      m.civic={tier:0,exchange:0,prosper:0,lean:0,liege:null,tax:0,received:0,offices:[],charter:null};
    }
    for(const p of s.people) individual(s,p);
  }
  function individual(s,p) {
    p.purse??=0;p.pay=0;p.contribution=0;p.inherited=0;
    p.talent.diplomacy??=Math.floor(101*roll(s,'diplomacy',p.id));
  }
  function estates(s,people,markets,firstEvent) {
    const kin=new Map();
    for(const p of s.people) {
      individual(s,p);
      for(const parent of p.parents) {
        if(!kin.has(parent)) kin.set(parent,[]);
        kin.get(parent).push(p);
      }
    }
    for(const e of s.life.log.slice(firstEvent)) {
      if(e.kind!=='death') continue;
      const p=s.life.dead[e.person];
      if(!p.purse) continue;
      const heirs=kin.get(p.id)||[];
      const spouse=people.get(p.partner);
      if(spouse) heirs.unshift(spouse);
      const amount=p.purse;
      p.estate=amount;p.purse=0;
      if(!heirs.length) {
        markets.get(p.site).cash+=amount;
        s.realm.private-=amount;
      } else {
        const share=Math.floor(amount/heirs.length);
        for(const [i,q] of heirs.entries()) {
          const value=share+Number(i<amount%heirs.length);
          q.inherited+=value;q.purse+=value;
        }
        if(amount>=28) note(s,p.site,'estate',{person:p.id,heirs:heirs.map(q=>q.id),amount});
      }
    }
  }
  function expand(c,s,m,farm=false) {
    const plan=s.villages[m.id],site=c.region.sites.find(t=>t.id===m.id),w=c.region.width;
    const old=V.plans(plan);
    const possible=site.catchment.land.filter(i=>c.allowed[i]&&!old.some(p=>p.cell===i)&&i!==site.source&&
      !c.region.data.water[i]&&Math.abs(i%w-site.cell%w)<=1&&Math.abs(Math.floor(i/w)-Math.floor(site.cell/w))<=1);
    const score=i=>c.region.data.slope[i]-(farm?c.region.data.food[i]/10:0);
    possible.sort((a,b)=>score(a)-score(b)||a-b);
    if(!possible.length||m.stock.boards<4) return;
    const d=V.district(c.region,plan,site,possible[0],s.year,farm);
    m.stock.boards-=4;m.construction+=4;
    note(s,m.id,'district',{district:d.site,name:d.name,cost:4});
    return d;
  }
  function hall(c,s,m,kind,cost) {
    const plan=s.villages[m.id];
    let b=V.blocks(plan).find(q=>q.kind===kind);
    if(b) return b;
    if(m.stock.boards<cost) return null;
    for(const d of V.plans(plan)) {
      b=V.place(d,null,s.year,kind);
      if(b) break;
    }
    if(!b) return null;
    b.public=true;b.active=true;b.visits=kind==='Guildhall'?6:3;
    m.stock.boards-=cost;m.construction+=cost;
    note(s,m.id,'public',{building:b.id,name:b.kind,cost});
    return b;
  }
  function towns(c,s,locals) {
    const average=s.markets.reduce((a,m)=>a+(m.year?.sales||0)+(m.year?.spent||0),0)/s.markets.length;
    for(const m of s.markets) {
      const t=m.civic,plan=s.villages[m.id],residents=locals.get(m.id),n=residents.length;
      const volume=(m.year?.sales||0)+(m.year?.spent||0);
      t.exchange=Math.round(.75*t.exchange+.25*volume);
      const links=c.links.filter(r=>(r.from===m.id||r.to===m.id)&&s.roads[V.key(r)]?.wear>=40).length;
      t.roads=links;
      const good=n>=38&&links>=3&&t.exchange>Math.max(900,average*1.24)&&m.stress<.65;
      t.prosper=good?t.prosper+1:Math.max(0,t.prosper-1);
      t.lean=n<22||m.stress>2||t.exchange<300?t.lean+1:0;
      const wards=plan.wards?.length||0;
      const homes=V.blocks(plan).filter(b=>b.kind==='Home').length;
      if(!t.tier&&t.prosper>=3) {
        const h=hall(c,s,m,'Guildhall',3);
        if(h) {
          t.tier=1;t.charter=s.year;
          note(s,m.id,'charter',{building:h.id,exchange:t.exchange});
        } else if(!wards) expand(c,s,m);
      }
      if(t.tier&&(!n||t.lean>=8)) {
        note(s,m.id,'decline',{former:tier[t.tier]});t.tier=0;t.prosper=0;t.charter=null;
      }
      if(t.tier&&wards<(t.tier===2?4:2)&&n>=Math.max(48,homes*4)&&m.stress<.5&&
          s.year-(plan.wards?.at(-1)?.established??t.charter)>=3) expand(c,s,m);
      if(t.tier===1&&wards>=2&&n>=164&&links>=5&&t.exchange>4100&&m.cash>500&&m.stress<.2) {
        t.tier=2;note(s,m.id,'city',{population:n});
      }
      if(t.tier===2&&n<126) {t.tier=1;note(s,m.id,'shrink',{population:n});}
      const h=V.blocks(plan).find(b=>b.kind==='Guildhall');
      if(h) h.active=!!t.tier&&!!n;
      t.market=!!(h?.active&&h.condition>30);
    }
  }
  // Vacancies along open roads attract whole families, including dependants.
  function migration(s,net,locals) {
    const moved=new Set();
    for(const [i,m] of s.markets.entries()) {
      if(!m.civic.market||m.stress>.25||m.stock.food<m.n*1.6) continue;
      const here=locals.get(m.id);
      const homes=V.blocks(s.villages[m.id]).filter(b=>b.kind==='Home');
      const host=homes.find(b=>b.condition>50&&!here.some(p=>p.house===b.house));
      if(!m.stock.boards||!host&&(!s.villages[m.id].wards||m.stock.boards<5)) continue;
      for(const j of net.near[i]) {
        const from=s.markets[j],group=locals.get(from.id);
        const farm=s.villages[from.id].farmPlots;
        if(i===j||group.length<(farm?10:30)||from.civic.tier||moved.has(j)) continue;
        const houses=V.blocks(s.villages[from.id]).filter(b=>b.kind==='Home').length;
        if(group.length<houses*(farm?4.3:4.7)&&from.stress<.35) continue;
        const candidate=group.find(p=>p.sex==='F'&&p.partner&&s.year-p.born<39&&
          group.filter(q=>q.house===p.house).length>=(farm?5:6)&&!qIsRuler(s,p));
        if(!candidate) continue;
        const family=group.filter(q=>q===candidate||q.id===candidate.partner||
          s.year-q.born<16&&(q.parents.includes(candidate.id)||q.parents.includes(candidate.partner)));
        if(!group.some(q=>q.house===candidate.house&&s.year-q.born>=16&&!family.includes(q))) continue;
        if(family.some(q=>qIsRuler(s,q))) continue;
        const address=m.name+'-'+s.year+'-'+(++m.newHomes);
        let b=host;
        if(!b) for(const d of s.villages[m.id].wards) {
          b=V.place(d,address,s.year);
          if(b) break;
        }
        if(!b) break;
        if(host) {
          (b.previous??=[]).push({house:b.house,until:b.vacant??s.year});
          b.house=address;b.repaired=s.year;
        }
        const cost=host?1:5;
        if(m.stock.boards<cost) throw new Error('Unfunded resettlement');
        m.stock.boards-=cost;m.construction+=cost;
        note(s,m.id,host?'reused':'built',{house:address,building:b.id,cost,person:candidate.id});
        for(const q of family) {
          group.splice(group.indexOf(q),1);
          F.move(s,q,m.id,address,'market work');here.push(q);
        }
        moved.add(j);break;
      }
    }
  }
  function qIsRuler(s,q) {return s.realm.crowns.some(r=>!r.ended&&r.ruler===q.id);}
  function prestige(p) {
    return p.talent.diplomacy*.76+Math.min(24,p.purse*.16)+Math.max(0,(p.level||0)-25)*1.7+
      (p.job==='Merchant'||p.job==='Steward'?10:0);
  }
  function reign(s,r,p,reason) {
    if(r.reigns.length) r.reigns.at(-1).end=s.year;
    const old=r.ruler;
    const dynastic=old&&p.parents.includes(old);
    r.dynasty=dynastic?r.dynasty:p.birthHouse;
    r.ruler=p.id;
    r.reigns.push({person:p.id,begin:s.year,reason,dynasty:r.dynasty});
    note(s,r.seat,old?'successor':'crown',{person:p.id,other:old||null,crown:r.id,name:r.name,reason});
  }
  function end(s,r,why) {
    r.ended=s.year;r.reigns.at(-1).end=s.year;
    note(s,r.seat,'dissolved',{person:r.ruler,crown:r.id,name:r.name,reason:why});
  }
  function rulers(c,s,net,people,locals) {
    const active=s.realm.crowns.filter(r=>!r.ended);
    const eligible=p=>s.year-p.born>=18&&s.year-p.born<75;
    const used=new Set(active.map(r=>r.ruler));
    for(const r of active) {
      const m=s.markets[r.index],b=V.blocks(s.villages[r.seat]).find(b=>b.kind==='Council hall');
      if(!m.civic.tier||!b||b.condition<=30) {end(s,r,'seat lost');continue;}
      const ruler=people.get(r.ruler);
      if(!ruler||ruler.site!==r.seat||!eligible(ruler)) {
        const candidates=locals.get(r.seat).filter(p=>eligible(p)&&!used.has(p.id));
        if(!candidates.length) {end(s,r,'no successor');continue;}
        const score=p=>prestige(p)+(p.parents.includes(r.ruler)?65:0)+(p.birthHouse===r.dynasty?22:0);
        candidates.sort((a,b)=>score(b)-score(a));
        const heir=candidates[0];
        // A small court with no local heir can pledge its lands to a
        // neighbouring ruler, especially when relatives live at that court.
        if(!heir.parents.includes(r.ruler)&&!(heir.level>=70)&&r.members.length<=3) {
          const neighbour=active.filter(q=>!q.ended&&q!==r&&q.members.length>r.members.length&&
            people.has(q.ruler)&&net.dist[r.index][q.index]<1100)
            .sort((a,b)=>net.dist[r.index][a.index]-net.dist[r.index][b.index])[0];
          if(neighbour) {
            const blood=locals.get(neighbour.seat).some(p=>p.parents.includes(r.ruler));
            const advantage=prestige(people.get(neighbour.ruler))-prestige(heir);
            if(blood||advantage>22||m.cash<100) {
              m.civic.pact={id:neighbour.id,until:s.year+24};
              end(s,r,'pledged to '+neighbour.name);continue;
            }
          }
        }
        reign(s,r,heir,heir.parents.includes(r.ruler)?'inheritance':heir.level>=70?'magical claim':'council vote');
        used.add(heir.id);
      }
    }
    const proposals=[];
    for(const [i,m] of s.markets.entries()) {
      const t=m.civic;
      if(!t.market||s.year-t.charter<3||t.pact?.until>s.year||active.some(r=>!r.ended&&r.seat===m.id)) continue;
      const best=locals.get(m.id).filter(p=>eligible(p)&&!used.has(p.id)).sort((a,b)=>prestige(b)-prestige(a))[0];
      if(best) proposals.push({i,m,p:best,power:prestige(best)+t.roads*2+t.exchange/200});
    }
    for(const {i,m,p,power} of proposals.sort((a,b)=>b.power-a.power)) {
      if(power<88||active.some(r=>!r.ended&&net.dist[i][r.index]<(p.level>=70?630:950))) continue;
      const seat=hall(c,s,m,'Council hall',4);
      if(!seat||seat.condition<=30) continue;
      const r={id:'crown-'+(s.realm.crowns.length+1),seat:m.id,index:i,name:m.name+' '+(p.level>=70?'Dominion':'Crown'),
        founded:s.year,reigns:[],ruler:null,ended:null};
      reign(s,r,p,p.level>=70?'magical claim':'market charter');
      active.push(r);s.realm.crowns.push(r);
    }
    for(const m of s.markets) {
      const b=V.blocks(s.villages[m.id]).find(b=>b.kind==='Council hall');
      if(b) b.active=active.some(r=>r.seat===m.id&&!r.ended);
    }
    return active.filter(r=>!r.ended);
  }
// Grow claims one road at a time. A capital cannot reach a subject
  // through another ruler's land. Existing ties lower the cost of a hop.
  function borders(c,s,active,people,locals) {
    const ix=new Map(s.markets.map((m,i)=>[m.id,i]));
    const graph=s.markets.map(()=>[]);
    for(const road of c.links) {
      const a=ix.get(road.from),b=ix.get(road.to),minutes=V.minutes(s,road);
      graph[a].push([b,minutes]);graph[b].push([a,minutes]);
    }
    const claims=new Map(),front=[];
    for(const r of active) {
      const ruler=people.get(r.ruler),seat=s.markets[r.index];
      r.influence=Math.round(500+prestige(ruler)*5+Math.min(350,seat.civic.exchange/14));
      r.members=[];r.tribute=0;
      front.push({r,i:r.index,power:r.influence,capital:true});
    }
    while(front.length) {
      front.sort((a,b)=>Number(!!a.capital)-Number(!!b.capital)||a.power-b.power);
      const {r,i,power}=front.pop();
      if(claims.has(i)||!locals.get(s.markets[i].id).length) continue;
      claims.set(i,r);r.members.push(s.markets[i].id);
      for(const [j,minutes] of graph[i]) if(!claims.has(j)) {
        const m=s.markets[j],loyal=m.civic.liege===r.id;
        const pact=m.civic.pact;
        const ally=pact?.id===r.id&&pact.until>s.year;
        const cost=minutes*(ally ? .3 : loyal ? .83 : 1)+Math.min(200,m.stress*40);
        if(power>=cost) front.push({r,i:j,power:power-cost});
      }
    }
    for(const [i,m] of s.markets.entries()) {
      const r=claims.get(i),t=m.civic,next=r?.id||null;
      if(next!==t.liege) note(s,m.id,'allegiance',{crown:next,former:t.liege,name:r?.name||'Self-rule'});
      t.liege=next;t.tax=0;t.received=0;
      t.offices=[];
      if(t.market) t.offices.push('Merchant');
      if(t.tier&&locals.get(m.id).length>=46) t.offices.push('Carpenter');
      if(r&&r.index===i) t.offices.push('Steward');
      t.ruler=r?.index===i?r.ruler:null;
    }
  }
  function year(c,s,net,locals,firstEvent) {
    const people=new Map(s.people.map(p=>[p.id,p]));
    estates(s,people,new Map(s.markets.map(m=>[m.id,m])),firstEvent);
    towns(c,s,locals);migration(s,net,locals);
    const active=rulers(c,s,net,people,locals);
    borders(c,s,active,people,locals);
  }
  function staff(s,m,available,appoint,places) {
    const t=m.civic;
    if(t.ruler&&places>0) {
      const i=available.findIndex(q=>q.id===t.ruler);
      if(i>=0) {appoint(s,m,available.splice(i,1)[0],'Ruler');places--;}
    }
    for(const job of t.offices) {
      if(available.length<8||places--<=0) break;
      const aptitude=job==='Carpenter'?'craft':'diplomacy';
      const score=q=>q.talent[aptitude]-.2*q.talent.farm+(q.job===job?100:0)+(q.skills?.[job]||0)*.5;
      const p=available.reduce((a,b)=>score(a)>=score(b)?a:b);
      available.splice(available.indexOf(p),1);appoint(s,m,p,job);
    }
  }
  function settle(s,locals) {
    for(const r of s.realm.crowns.filter(r=>!r.ended)) {
      const seat=s.markets[r.index];
      for(const m of s.markets) if(m.civic.liege===r.id&&m!==seat) {
        const tax=Math.floor(Math.min(m.cash*.035,(m.year?.sales||0)*.045));
        m.cash-=tax;seat.cash+=tax;
        m.civic.tax=tax;seat.civic.received+=tax;r.tribute+=tax;
      }
    }
    for(const m of s.markets) {
      const group=locals.get(m.id),t=m.civic;
      t.wages=0;t.dues=0;
      // Income is in addition to rations. Life events and moves keep the same purse.
      for(const q of group) {
        q.contribution=Math.min(q.purse,Math.ceil(q.purse*.27)+1);
        q.purse-=q.contribution;t.dues+=q.contribution;
      }
      m.cash+=t.dues;
      const payroll=group.map(q=>{
        if(q.job==='Child'||q.job==='Elder') return 0;
        if(q.job==='Ruler') return 30+Math.min(70,Math.floor(t.received*.15));
        const base=q.job==='Farmer'?4:q.job==='Merchant'||q.job==='Steward'?10:7;
        return Math.round(base*(.8+(q.skills?.[q.job]||0)*.006));
      });
      const budget=Math.min(1,m.cash*.18/Math.max(1,payroll.reduce((a,b)=>a+b,0)));
      for(const [i,q] of group.entries()) {
        q.pay=Math.floor(payroll[i]*budget);q.purse+=q.pay;t.wages+=q.pay;
      }
      m.cash-=t.wages;s.realm.private+=t.wages-t.dues;
      const carpenter=group.find(p=>p.job==='Carpenter');
      if(carpenter&&m.stock.boards) {
        const damaged=V.blocks(s.villages[m.id]).filter(b=>b.occupied&&b.condition<88).sort((a,b)=>a.condition-b.condition);
        if(damaged.length) {
          const n=1+Math.floor((carpenter.skills?.Carpenter||0)/35);
          for(const b of damaged.slice(0,n)) {b.condition=Math.min(100,b.condition+12);b.repaired=s.year;}
          m.stock.boards--;m.construction++;
        }
      }
      if(group.some(q=>q.job==='Merchant')) m.storage+=60;
      if(group.some(q=>q.job==='Steward')) m.storage+=36;
    }
  }
  function totals(s) {
    const all=s.markets.map(m=>m.civic);
    return {cities:all.filter(t=>t.tier===2).length,towns:all.filter(t=>t.tier===1).length,
      kingdoms:s.realm.crowns.filter(r=>!r.ended).length,private:s.realm.private,
      tribute:all.reduce((n,t)=>n+t.tax,0),wages:all.reduce((n,t)=>n+t.wages,0)};
  }
  function check(s) {
    const people=new Map(s.people.map(q=>[q.id,q]));
    if(s.realm.version!==1||s.people.some(p=>!Number.isSafeInteger(p.purse)||p.purse<0)||
      s.realm.private!==s.people.reduce((n,q)=>n+q.purse,0)) throw new Error('Unbalanced personal savings');
    const members=new Set(),leaders=new Set();
    for(const r of s.realm.crowns) {
      if(!r.reigns.length||r.reigns.some((a,i)=>i&&a.begin!==r.reigns[i-1].end)) throw new Error('Gap in succession');
      if(r.ended) continue;
      if(people.get(r.ruler)?.site!==r.seat||leaders.has(r.ruler)||!r.members.includes(r.seat)) throw new Error('Invalid ruler');
      leaders.add(r.ruler);
      for(const id of r.members) {
        if(members.has(id)||s.markets.find(m=>m.id===id)?.civic.liege!==r.id) throw new Error('Contested jurisdiction');
        members.add(id);
      }
    }
    if(s.markets.some(m=>!!m.civic.liege!==members.has(m.id))||
      s.markets.reduce((n,m)=>n+m.civic.tax-m.civic.received,0)!==0) throw new Error('Inconsistent tribute');
  }
  return {open,year,staff,settle,totals,check,tier,expand};
})();
if(typeof module!=='undefined') module.exports=Society;
