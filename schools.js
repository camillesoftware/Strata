'use strict';
const Schools=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const V=typeof module==='undefined'?Village:require('./village');
  const courses={
    Priest:{years:5,fee:14,food:2,room:'Shrine',boards:3},
    Scholar:{years:8,fee:26,food:4,room:'School',boards:4},
    Archivist:{years:4,fee:12,food:2,room:'Council hall',boards:0}
  };
  const jobs=Object.keys(courses);
  const fresh=()=>({posts:{},parish:null,pupils:[],fees:0,food:0,hosts:{}});
  function open(s) {
    if(!s.realm||s.schools) return;
    s.schools={version:1,first:s.year+1,last:s.year,fees:0,years:0,graduates:0,arrivals:0};
    for(const m of s.markets) m.school=fresh();
  }
  const quota=m=>m.foodPlan?.learners>0&&m.foodPlan.specialists>0?
    Math.max(0,Math.min(m.foodPlan.specialists-3,Math.floor(m.foodPlan.specialists/4))):0;
  const aptitude=(p,job)=>job==='Priest'?.7*p.talent.diplomacy+.3*p.talent.travel:
    .55*p.talent.craft+.45*p.talent.diplomacy;
  function course(job) {
    return {job,years:0,required:courses[job].years,qualified:null,prior:false,
      teacher:null,host:null,paid:0,last:null};
  }
  function entrants(c,s,towns) {
    if(s.year!==26||s.schools.first!==26) return;
    const candidates=[];
    for(const t of towns) if(c.settlements[t.i].source==='New arrivals') {
      for(const p of t.group) if(s.year-p.born>=26&&s.year-p.born<=46)
        candidates.push({p,t});
    }
    // A limited immigrant intake brings documented training from abroad.
    const limits={Priest:Math.min(6,Math.round(s.people.length/420)),
      Scholar:Math.min(2,Math.round(s.people.length/1900)),
      Archivist:Math.min(2,Math.round(s.people.length/1250))};
    const used=new Set();
    for(const job of jobs) {
      const merit=q=>aptitude(q.p,job)+(quota(q.t.m)>0?45:0);
      const options=candidates.slice().sort((a,b)=>merit(b)-merit(a));
      let left=limits[job];
      for(const {p,t} of options) {
        if(!left) break;
        if(p.education||used.has(p.site)) continue;
        const e=p.education=course(job);
        e.prior=true;e.qualified=25;e.years=e.required;
        (p.skills??={})[job]=30+Math.floor(16*F.roll(s,'schooling',p.id));
        F.note(s,t.m.id,'trainedArrival',{person:p.id,job,years:e.years});
        used.add(p.site);s.schools.arrivals++;left--;
      }
    }
  }
  function room(s,t,job) {
    const {m,plan}=t,rule=courses[job],blocks=V.blocks(plan);
    let b=blocks.find(b=>b.kind===rule.room||b.lessons?.[job]);
    if(job==='Archivist') {
      if(!m.civic.ruler||!b?.active||b.condition<=30) return false;
    } else if(!b) {
      if(m.stock.boards<rule.boards) return false;
      for(const d of V.plans(plan)) {
        b=V.place(d,null,s.year,rule.room);
        if(b) {b.public=true;b.visits=2;break;}
      }
      // Existing buildings can house a fitted room in a crowded centre.
      if(!b) {
        b=blocks.find(a=>['Guildhall','Storehouse','Granary'].includes(a.kind)&&a.condition>30&&a.occupied);
        if(!b) return false;
        (b.lessons??={})[job]=s.year;
      }
      m.stock.boards-=rule.boards;m.construction+=rule.boards;
      F.note(s,m.id,'public',{name:rule.room,building:b.id,cost:rule.boards});
    } else if(b.lessons?.[job]&&(!b.occupied||b.active===false)) return false;
    else if(b.condition<=30) {
      if(m.stock.boards<2) return false;
      m.stock.boards-=2;m.construction+=2;b.repaired=s.year;b.condition=80;
      F.note(s,m.id,'public',{name:rule.room+' restoration',building:b.id,cost:2});
    }
    if(b.kind===rule.room&&job!=='Archivist') b.active=true;
    m.school.hosts[job]=b.id;
    return true;
  }
  function posts(s,towns,net,limits) {
    const priests=[];
    for(const job of ['Archivist','Priest','Scholar']) {
      const eligible=[];
      for(const t of towns) {
        const {m}=t;
        if(!quota(m)||job==='Archivist'&&!m.civic.ruler) continue;
        for(const p of t.group) {
          if(p.education?.job!==job||!p.education.qualified||p.education.qualified>=s.year||
            s.year-p.born>=66||p.id===m.civic.ruler) continue;
          const merit=(p.skills?.[job]||0)+(p.job===job?110:0)+(m.civic.tier||0)*10;
          eligible.push({p,t,merit});
        }
      }
      let left=limits[job];
      for(const {p,t} of eligible.sort((a,b)=>b.merit-a.merit)) {
        if(left<=0) break;
        const {m}=t,assigned=m.school.posts;
        if(assigned[job]||Object.keys(assigned).length>=quota(m)||m.stock.food<Math.max(4,t.group.length*.5)) continue;
        if(job==='Priest'&&priests.some(x=>net.dist[t.i][x.i]<380)) continue;
        if(!room(s,t,job)) continue;
        assigned[job]=p.id;left--;
        if(job==='Priest') priests.push(t);
      }
    }
    for(const t of towns) {
      const distance=x=>net.dist[t.i][x.i];
      const nearby=priests.filter(q=>distance(q)<=1150).sort((a,b)=>distance(a)-distance(b));
      if(nearby.length&&t.group.length) t.m.school.parish=nearby[0].m.id;
    }
  }
  function instruction(s,towns,net,limits) {
    const teachers=[],coursesDue=[],pool={Priest:0,Scholar:0,Archivist:0};
    for(const t of towns) for(const p of t.group) {
      const e=p.education;
      if(!e) continue;
      const age=s.year-p.born;
      if(e.qualified) {
        if(age<49&&p.id!==t.m.civic.ruler) pool[e.job]++;
        if(age<=76&&p.id!==t.m.civic.ruler)
          teachers.push({p,t,slots:e.job==='Scholar'?3:1});
      } else if(age<42&&p.id!==t.m.civic.ruler) coursesDue.push({p,t});
    }
    const available=(t,job)=>t.m.school.pupils.length<(t.m.foodPlan?.learners||0)&&
      t.m.stock.food>=Math.max(t.m.foodPlan.need||0,Math.ceil(t.group.length*.75))+courses[job].food;
    function teach(p,t,job) {
      const {m,i}=t,rule=courses[job];
      if(!available(t,job)||m.cash<rule.fee+24) return false;
      const e=p.education||course(job);
      const distance=a=>net.dist[i][a.t.i];
      const compatible=a=>a.p.education.job===job||a.p.education.job==='Scholar'||
        job==='Archivist'&&a.p.education.job==='Priest';
      const matching=teachers.filter(compatible);
      const score=a=>distance(a)+(a.p.id===e.teacher?-500:0)+(a.p.education.job===job?0:150);
      const mentor=matching.filter(a=>a.slots&&distance(a)<=1500&&a.t.m.foodPlan?.learners>0)
        .sort((a,b)=>score(a)-score(b))[0];
      // A guild can invite outside help after the last qualified teacher
      // is gone. Legacy starts may also bootstrap at a local storehouse.
      const invite=V.blocks(t.plan).some(b=>b.active&&b.condition>30&&
        (b.kind==='Council hall'||b.kind==='Guildhall'));
      const visit=!matching.length&&(s.schools.first>26||invite);
      if(!mentor&&!visit) return false;
      const host=mentor?.t||t;
      const recipient=mentor?.p||host.group.find(q=>q!==p&&s.year-q.born>=24&&q.id!==m.civic.ruler);
      const fee=rule.fee+(visit?20:2*Math.ceil(distance(mentor)/480));
      if(!recipient||m.cash<fee+24) return false;
      const rooms=V.blocks(s.villages[host.m.id]).filter(b=>b.condition>30&&(b.public?b.active:b.occupied));
      const preferred=courses[mentor?.p.education.job||job].room;
      let hall;
      for(const kind of [preferred,'School','Council hall','Guildhall','Shrine','Storehouse','Home']) {
        hall=rooms.find(b=>b.kind===kind||b.lessons?.[job]);
        if(hall) break;
      }
      if(!hall) return false;
      if(mentor) mentor.slots--;
      const teacher=mentor?.p.id||null;
      const entry={person:p.id,job,other:teacher,host:host.m.id,fee,years:e.years+1,
        building:hall.id,payee:recipient.id,food:rule.food};
      if(!p.education) {
        p.education=e;
        F.note(s,m.id,'enrolled',{...entry,fee:0,food:0,years:0});
      }
      m.stock.food-=rule.food;m.cash-=fee;recipient.purse+=fee;s.realm.private+=fee;
      m.school.food+=rule.food;m.school.fees+=fee;m.school.pupils.push(p.id);
      s.schools.fees+=fee;s.schools.years++;
      e.teacher=teacher;e.host=host.m.id;e.paid+=fee;e.years++;e.last=s.year;
      p.skills??={};
      p.skills[job]=Math.max(p.skills[job]||0,Math.floor(32*e.years/e.required));
      F.note(s,m.id,'tuition',entry);
      if(e.years===e.required) {
        e.qualified=s.year;s.schools.graduates++;
        F.note(s,m.id,'qualified',{...entry,fee:0,food:0});
      }
      return true;
    }
    // Fund continuations before new entrants, even in a lean year.
    for(const {p,t} of coursesDue.sort((a,b)=>b.p.education.years-a.p.education.years)) {
      const e=p.education;
      if(teach(p,t,e.job)||s.year-e.last<=3) pool[e.job]++;
    }
    for(const job of ['Archivist','Priest','Scholar']) {
      const target=limits[job]+(job==='Priest'?Math.ceil(limits[job]*.25):(limits[job]?1:0));
      if(pool[job]>=target) continue;
      const sites=towns.filter(t=>available(t,job)&&
        (job!=='Archivist'||t.m.civic.ruler)&&!t.group.some(p=>p.education?.job===job&&
          (p.education.qualified?s.year-p.born<49:s.year-p.education.last<=3)));
      const priority=t=>(t.m.school.parish&&job==='Priest'?0:30)+(t.m.civic.tier||0)*4+Math.min(t.m.cash/400,15);
      for(const t of sites.sort((a,b)=>priority(b)-priority(a))) {
        if(pool[job]>=target) break;
        const options=t.group.filter(p=>!p.education&&p.id!==t.m.civic.ruler&&
          s.year-p.born>=15&&s.year-p.born<=26&&aptitude(p,job)>=50);
        const person=options.sort((a,b)=>aptitude(b,job)-aptitude(a,job))[0];
        if(person&&teach(person,t,job)) pool[job]++;
      }
    }
  }
  function prepare(c,s,net,locals) {
    if(!s.realm||s.schools.last===s.year) return;
    const towns=s.markets.map((m,i)=>{
      m.school=fresh();
      const plan=s.villages[m.id];
      for(const b of V.blocks(plan)) if(b.kind==='Shrine'||b.kind==='School') b.active=false;
      return {i,m,plan,group:locals.get(m.id)};
    });
    entrants(c,s,towns);
    const limits={Priest:Math.round(s.people.length/420),Scholar:Math.round(s.people.length/1900),
      Archivist:towns.filter(t=>t.m.civic.ruler).length};
    posts(s,towns,net,limits);
    instruction(s,towns,net,limits);
    s.schools.last=s.year;
  }
  function staff(s,m,available,appoint) {
    if(!s.realm) return;
    let places=quota(m);
    for(const [job,id] of Object.entries(m.school.posts)) {
      const i=available.findIndex(p=>p.id===id);
      if(i<0||id===m.civic.ruler||places<1) {
        delete m.school.posts[job];
        if(job==='Priest') for(const q of s.markets) if(q.school.parish===m.id) q.school.parish=null;
        continue;
      }
      appoint(s,m,available.splice(i,1)[0],job);places--;
    }
  }
  function check(s) {
    if(!s.realm) return;
    if(!s.schools||s.schools.version!==1||s.schools.last!==s.year) throw new Error('Invalid school calendar');
    const people=new Map(s.people.map(p=>[p.id,p])),markets=new Map(s.markets.map(m=>[m.id,m]));
    for(const m of s.markets) {
      const school=m.school;
      if(Object.keys(school.posts).length>quota(m)||school.pupils.length>(m.foodPlan?.learners||0)||
        new Set(school.pupils).size!==school.pupils.length||
        school.parish&&!markets.get(school.parish)?.school.posts.Priest) throw new Error('Invalid teaching budget');
      for(const id of school.pupils) {
        const p=people.get(id);
        if(!p||p.site!==m.id||p.education?.last!==s.year) throw new Error('Unfunded education');
      }
      for(const [job,id] of Object.entries(school.posts)) {
        const p=people.get(id);
        if(!p||p.job!==job||p.site!==m.id||m.civic.ruler===id||!p.education?.qualified||
          p.education.job!==job||p.education.qualified>=s.year) throw new Error('Unqualified appointment');
      }
    }
    for(const p of s.people) {
      const e=p.education;
      if(s.year>=s.schools.first&&jobs.includes(p.job)&&markets.get(p.site).school.posts[p.job]!==p.id)
        throw new Error('Unlicensed appointment');
      if(!e) continue;
      if(!courses[e.job]||e.required!==courses[e.job].years||!Number.isInteger(e.years)||e.years<1||
        e.years>e.required||!!e.qualified!==(e.years===e.required)||!Number.isSafeInteger(e.paid)||
        (e.prior?(s.schools.first!==26||e.qualified!==25||e.paid!==0):
          e.paid<e.years*courses[e.job].fee||!Number.isInteger(e.last)||e.last>s.year||
          e.last<s.schools.first+e.years-1||e.qualified&&e.qualified!==e.last))
        throw new Error('Invalid study record for '+p.id);
    }
  }
  return {open,prepare,staff,check};
})();
if(typeof module!=='undefined') module.exports=Schools;
