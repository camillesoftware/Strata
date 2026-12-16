'use strict';
const Livelihood=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const E=typeof module==='undefined'?Economy:require('./economy');
  const food=job=>E.recipes[job]?.[0]==='food';
  const academic=job=>['Scholar','Archivist','Priest'].includes(job);
  const supplies={Toolsmith:'iron',Smelter:'ore',Weaver:'wool',Apothecary:'herbs',Sawyer:'pine',
    Gatherer:'herbs',Shepherd:'wool','Charcoal burner':'pine',Woodcutter:'pine',Forester:'oak'};
  const fields={Farmer:'seed selection',Forager:'wild foods',Fisher:'fisheries',Shepherd:'flock breeding',
    Gatherer:'herb cultivation',Apothecary:'herbal remedies',Miner:'ore sorting',Carrier:'route planning'};
  function field(m,job,p) {
    // Access to seed alone does not create a local market or aptitude.
    const herbTrade=m.trades?.includes('Apothecary')||m.foodPlan.value.herbs>0;
    if(m.crop&&herbTrade&&(job==='Gatherer'||job==='Farmer'&&p.talent.craft>=80)) return 'medicinal plants';
    return fields[job]||job;
  }
  const rations=(s,group)=>Math.ceil(group.reduce((n,p)=>n+(s.year-p.born<6?.45:s.year-p.born<13?.7:1),0));
  function plan(c,s,locals) {
    for(const [i,m] of s.markets.entries()) {
      const group=locals.get(m.id),need=rations(s,group),last=m.year||{};
      const workers=group.filter(p=>s.year-p.born>=15&&(s.year-p.born<66||p.id===m.civic.ruler)).length;
      const previous=m.foodPlan,producers=previous?.producers||m.roles?.filter(food).length;
      const normal=12*(m.farm?.normal??((1.48+c.settlements[i].food*.025)*(m.fieldShare??1)));
      const output=producers&&last.food!=null ? .6*last.food/producers+.4*normal : normal;
      const imports=Math.floor(Math.min((last.imports||0)*.75,m.cash/5,need*6));
      const reserves=Math.min(need,Math.floor(Math.max(0,m.stock.food-need*3)*.4));
      const demand=Math.ceil(need*13.5+(last.exports||0)*.65-imports-reserves);
      const required=Math.max(1,Math.ceil(demand/Math.max(1,output)));
      const specialists=Math.max(0,workers-required);
      // Discount turnover from re-exports and raw bulk goods. Capital stock
      // alone never earns a place. Average over years to soften irregular orders.
      const value={};
      for(const g of E.goods) {
        if(g==='food') continue;
        const sold=last.shipped?.[g]||0,made=last.output?.[g]||0;
        const earned=sold?(last.receipts[g]||0)*Math.min(1,made/sold):0;
        const weight=['tools','iron','ore','medicine','cloth'].includes(g)?1:.25;
        value[g]=Math.round((previous?.value[g]||0)*.65+earned*.35*weight);
      }
      const income=Object.values(value).reduce((a,b)=>a+b,0);
      const pressure=last.hunger>need||m.stock.food<need;
      const base=Math.floor(specialists/5);
      const bonus=Math.floor(income/200);
      const learners=pressure?0:Math.min(Math.floor(specialists/2),Math.floor(m.cash/50),base+bonus);
      m.foodPlan={workers,need,demand,imports,required,specialists,learners,base,bonus,income,value,
        places:0,fees:0,used:{},producers:0,pressure};
    }
  }
  function tally(m) {
    const y=m.year,l=m.log;
    y.imports+=l.received.food;y.exports+=l.sent.food;
    for(const g of E.goods) {
      if(l.sent[g]) y.shipped[g]=(y.shipped[g]||0)+l.sent[g];
      if(l.made[g]) y.output[g]=(y.output[g]||0)+l.made[g]-(g==='ore'?l.recycled:0);
    }
  }
  function remaining(m) {
    return m.foodPlan.learners-m.foodPlan.places-m.school.pupils.length;
  }
  // A sponsored year transfers money to the instructor and consumes supplies
  // before January's opening ledger. No hidden change to the coin supply.
  function pay(s,m,teacher,job,trial=false,distance=0) {
    const b=m.foodPlan,fee=(trial?18:food(job)?3:7)+Math.ceil(distance/240);
    if(remaining(m)<=0||m.cash<fee+25) return false;
    const cost={food:trial?5:1},input=supplies[job];
    if(input) {
      // A smith or weaver can also use a finished example for instruction.
      const sample=E.recipes[job][0];
      if(m.stock[input]<(trial?2:1)&&m.stock[sample]) cost[sample]=1;
      else cost[input]=trial?2:1;
    }
    if(trial) cost[food(job)?'tools':'boards']=1;
    if(m.stock.food<cost.food+b.need||Object.keys(cost).some(g=>!(m.stock[g]>=cost[g]))) return false;
    for(const [g,n] of Object.entries(cost)) {
      m.stock[g]-=n;b.used[g]=(b.used[g]||0)+n;
    }
    if(m.pairs) m.pairs=Math.min(m.pairs,m.stock.tools);
    m.cash-=fee;teacher.purse+=fee;s.realm.private+=fee;
    b.fees+=fee;b.places++;
    return true;
  }
  function priority(m,job) {
    if(!m?.foodPlan) return 0;
    const g=E.recipes[job]?.[0],v=m.foodPlan.value[g]||0;
    return Math.min(65,v/6)+(m.crop&&job==='Gatherer'?45:0);
  }
  function cohorts(s,locals=F.groups(s)) {
    const rows=[0,1,2].map(()=>({pop:0,masters:0,places:0,used:0,producers:0,workers:0}));
    for(const m of s.markets) {
      const row=rows[m.civic.tier],b=m.foodPlan,people=locals.get(m.id);
      row.pop+=people.length;row.masters+=people.filter(p=>p.mastery).length;
      if(b) {
        row.places+=b.learners;row.used+=b.places+m.school.pupils.length;
        row.workers+=b.workers;row.producers+=b.producers;
      }
    }
    return rows;
  }
  // A working craftsperson can pay for an annual lesson from a neighbouring
  // producer. This keeps single-worker trades from losing their only teacher.
  function prepare(s,locals,net) {
    const teachers=new Map(),pupils=[];
    for(const [i,m] of s.markets.entries()) for(const p of locals.get(m.id)) {
      p.visit=null;p.teaching=false;
      const job=p.job;
      if(!E.recipes[job]||food(job)||p.education?.last===s.year) continue;
      const skill=p.skills?.[job]||0;
      if(skill>=45&&s.year-p.born>=21) {
        if(!teachers.has(job)) teachers.set(job,[]);
        teachers.get(job).push({p,i,skill});
      }
      const h=p.training?.[job];
      if((h?.taught||0)<24) pupils.push({p,i,m,job,skill,weight:priority(m,job)+(h?.taught||0)});
    }
    function find(p,job,i,skill) {
      let candidate,best=-Infinity;
      for(const t of teachers.get(job)||[]) {
        const distance=net.dist[i][t.i];
        if(t.p===p||t.p.teaching||distance>1900||t.skill<skill) continue;
        const merit=t.skill-distance/80+(t.p.id===p.training?.[job]?.teacher?50:0);
        if(merit>best) {candidate=t.p;best=merit;}
      }
      return candidate;
    }
    trials(s,locals,find);
    for(const {p,i,m,job,skill} of pupils.sort((a,b)=>b.weight-a.weight)) {
      if(remaining(m)<1||p.teaching) continue;
      const tutor=find(p,job,i,skill);
      if(!tutor||tutor.visit) continue;
      const distance=net.dist[i][s.markets.findIndex(q=>q.id===tutor.site)];
      if(!pay(s,m,tutor,job,false,distance)) continue;
      p.visit=tutor.id;tutor.teaching=true;tutor.efficiency*=.93;p.efficiency*=.9;
      F.note(s,m.id,'instruction',{person:p.id,other:tutor.id,job,from:tutor.site});
    }
  }
  // Sponsorship limits are pooled across like settlements. People keep
  // earned honours when moving or when a town loses its charter.
  function trials(s,locals,find) {
    const slots=cohorts(s,locals).map((r,i)=>Math.floor(r.pop/[410,210,100][i])-r.masters);
    const choices=[];
    for(const [i,m] of s.markets.entries()) {
      if(remaining(m)<1) continue;
      const group=locals.get(m.id);
      for(const p of group) {
        const job=p.job,h=p.training?.[job],skill=p.skills?.[job]||0;
        if(p.mastery||!h||h.taught<24||h.months<84||skill<62||s.year-p.born<25||
          !E.recipes[job]||p.education?.last===s.year) continue;
        const teacher=group.find(q=>q!==p&&q.id===h.teacher)||
          group.find(q=>q!==p&&(q.skills?.[job]||0)>=45&&q.born<p.born)||find(p,job,i,45);
        if(!teacher) continue;
        const rural=food(job)?Math.max(0,24-m.foodPlan.income/group.length*4)+(m.crop?8:0):0;
        const merit=skill+Math.min(30,priority(m,job))+rural+(h.passes?100:0);
        choices.push({m,p,teacher,h,job,merit});
      }
    }
    choices.sort((a,b)=>b.merit-a.merit);
    for(const {m,p,teacher,h,job} of choices) {
      const b=m.foodPlan,t=m.civic.tier;
      if(slots[t]<=0||b.candidate||teacher.teaching||!pay(s,m,teacher,job,true)) continue;
      teacher.teaching=true;
      slots[t]--;b.candidate=p.id;h.examiner=teacher.id;
      p.efficiency*=.8;teacher.efficiency*=.94;
      F.note(s,m.id,'trial',{person:p.id,job,other:teacher.id,yearOf:(h.passes||0)+1});
    }
  }
  function finish(s,locals) {
    for(const m of s.markets) for(const p of locals.get(m.id)) {
      const job=p.study;
      if(!job||academic(job)) continue;
      const months=p.job==='Child'?Math.max(0,12-p.untreated):p.practiceMonths;
      if(!months) continue;
      p.training??={};
      const h=p.training[job]??={months:0,taught:0,passes:0};
      if(p.job!=='Child') h.months+=months;
      if(p.sponsored) {h.taught+=months;h.teacher=p.visit||p.mentor;}
      if((job==='Farmer'||job==='Gatherer')&&!h.field&&h.months>=84&&h.taught>=36&&p.skills[job]>=62) {
        h.field=field(m,job,p);
        F.note(s,m.id,'specialty',{person:p.id,job,field:h.field,other:h.teacher});
      }
      if(m.foodPlan.candidate!==p.id||months<6) continue;
      if(++h.passes<2) continue;
      p.mastery={job,site:m.id,year:s.year,mentor:h.teacher,examiner:h.examiner,field:h.field||field(m,job,p)};
      p.gain=Math.round((p.gain+80-p.skills[job])*10)/10;p.skills[job]=80;
      F.note(s,m.id,'mastery',{person:p.id,job,other:h.examiner,field:p.mastery.field});
    }
  }
  function check(s) {
    if(s.year<s.realm.first) return;
    const locals=F.groups(s);
    for(const m of s.markets) {
      const b=m.foodPlan,group=locals.get(m.id);
      if(!b||remaining(m)<0||b.producers!==group.filter(p=>food(p.job)).length||
         b.workers-b.producers>b.specialists||b.places!==group.filter(p=>p.sponsored).length+Number(!!b.candidate))
        throw new Error('Invalid labour budget at '+m.name);
      for(const p of group) {
        const a=p.mastery,h=p.training?.[a?.job];
        if(a&&(!h||h.months<84||h.taught<24||h.passes!==2||!(p.skills[a.job]>=75)||!a.mentor||!a.examiner)||
          Object.keys(p.skills).some(job=>p.skills[job]>=75&&job!==a?.job))
          throw new Error('Unproven mastery for '+p.id);
      }
    }
  }
  return {plan,tally,cohorts,prepare,finish,check,food,academic,rations,priority,pay,remaining};
})();
if(typeof module!=='undefined') module.exports=Livelihood;
