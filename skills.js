'use strict';
// Knowledge travels with a person. Only attendance within a single year is transient.
const Skills=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const trades=[
    ['Farmer','Shepherd','Forager','Gatherer','Fisher'],
    ['Sawyer','Woodcutter','Forester','Carpenter','Charcoal burner'],
    ['Miner','Stoneworker','Smelter','Toolsmith'],
    ['Carrier','Merchant'],
    ['Archivist','Scholar','Priest','Steward','Ruler'],
    ['Weaver','Tailor'],['Apothecary','Healer']
  ];
  const related=new Map(trades.flatMap(group=>group.map(job=>[job,group])));
  const civic=new Set(['Carpenter','Merchant','Archivist','Scholar','Priest','Steward','Ruler']);
  const index=new WeakMap();
  const limit=75;
  const round=x=>Math.round(x*10)/10;
  const working=job=>!!job&&job!=='Child'&&job!=='Elder';
  const level=(p,job)=>p.skills?.[job]||0;
  const rank=n=>n>=limit?'Master':n>=62?'Expert':n>=45?'Skilled':n>=20?'Practised':n>0?'Learner':'Untrained';

  function aptitude(p,job) {
    const {farm,craft,travel}=p.talent;
    switch(job) {
      case 'Farmer':case 'Shepherd':return farm;
      case 'Fisher':case 'Forager':case 'Gatherer':return .7*farm+.3*travel;
      case 'Carrier':return travel;
      case 'Steward':case 'Ruler':case 'Merchant':case 'Archivist':
        return .6*(p.talent.diplomacy??travel)+.4*craft;
      case 'Apothecary':return .75*craft+.25*farm;
      default:return craft;
    }
  }
  function score(p,job) {
    let best=level(p,job)*.8;
    if(p.skills) for(const other of related.get(job)||[]) {
      if(other!==job) best=Math.max(best,level(p,other)*.2);
    }
    return best;
  }
  const days=p=>25+Math.round(level(p,'Carrier')*.06);
  function initialise(p) {
    p.skills={};p.study=null;p.mentor=null;p.gain=0;p.practiceMonths=0;
  }
  // The earlier census records jobs but lacks monthly practice. Estimate prior
  // proficiency from the years worked and aptitude, reserving mastery for play.
  function prior(p,job,years) {
    if(!working(job)||years<=0) return;
    const base=level(p,job);
    p.skills[job]=Math.max(base,round(Math.min(60,base+years*(2.7+.014*aptitude(p,job)))));
  }
  function open(s) {
    if(!s.realm) return;
    const living=new Map();
    for(const p of s.people) if(!p.skills) {
      initialise(p);
      if(s.month) living.set(p.id,p);
    }
    if(!living.size) return;
    const previous=new Map();
    for(const e of s.life.log) if(e.kind==='trade'&&living.has(e.person)) {
      const last=previous.get(e.person);
      if(last) prior(living.get(e.person),last.job,e.year-last.year);
      previous.set(e.person,e);
    }
    for(const p of living.values()) {
      const last=previous.get(p.id);
      if(last) prior(p,last.job,s.year+1-last.year);
      else prior(p,p.job,p.experience||0);
    }
  }

  function lessons(s,group,L,m) {
    const teachers=[],lookup=new Map(),pupils=[];
    for(const p of group) {
      const age=s.year-p.born;
      if(!p.skills) initialise(p);
      p.gain=0;p.practiceMonths=0;p.sponsored=!!p.visit;
      const job=working(p.job)?p.job:null;
      if(!s.month&&job&&!level(p,job)) prior(p,job,p.experience||0);
      const skill=level(p,job);
      if(job) {
        // Replace just the occupation-tenure term. Preserve other multipliers,
        // including old age, wizard training and any workshop contributions.
        const innate=['Farmer','Fisher','Forager'].includes(job)?p.talent.farm:
          job==='Carrier'?p.talent.travel:p.talent.craft;
        const baseline=.79+innate*.003,old=baseline+(p.experience||0)*.012;
        p.efficiency=(p.efficiency??old)*(baseline+.0032*skill)/old;
        if(L&&p.education?.last===s.year) p.efficiency*=.7;
        const speciality=p.training?.[job]?.field||(p.mastery?.job===job&&p.mastery.field);
        if(L&&speciality==='seed selection') p.efficiency*=1.06;
        if(L&&speciality==='herb cultivation') p.efficiency*=1.08;
      }
      const previous=p.mentor,study=p.study;
      p.mentor=null;p.study=job;
      if(age>=21&&!p.visit&&!p.teaching) {
        let subject=job;
        if(p.job==='Elder') {
          for(const j of Object.keys(p.skills)) if(level(p,j)>level(p,subject)) subject=j;
        }
        if(subject&&!L?.academic(subject)&&level(p,subject)>=45) {
          const teacher={person:p,job:subject,skill:level(p,subject),slots:job?1:2};
          teachers.push(teacher);lookup.set(p.id,teacher);
        }
      }
      if(!p.visit&&!p.teaching&&p.education?.last!==s.year&&((p.job==='Child'&&age>=11&&age<15)||(job&&skill<45))) {
        pupils.push({p,previous,study,job});
      }
    }
    function eligible(p,t,job) {
      if(L&&!L.food(t.job)&&L.remaining(m)<1) return false;
      return t.slots>0&&p.born-t.person.born>=6&&t.skill-level(p,t.job)>=12&&
        (job?job===t.job:t.job!=='Ruler');
    }
    function assign({p,previous,study},t) {
      if(L) {
        p.sponsored=L.pay(s,m,t.person,t.job);
        if(!p.sponsored&&!L.food(t.job)) return;
      }
      t.slots--;p.mentor=t.person.id;p.study=t.job;
      if(previous!==p.mentor||study!==p.study)
        F.note(s,p.site,'apprentice',{person:p.id,other:p.mentor,job:p.study});
      if(t.person.job!=='Elder') t.person.efficiency*=.98;
    }
    // Continue an existing lesson first. New adult learners seek someone in
    // their assigned profession. Children can study without holding a job.
    const weight=a=>(a.previous?35:0)+(a.job?15:0)+(L?L.priority(m,a.job||a.study):0);
    pupils.sort((a,b)=>weight(b)-weight(a)||a.p.born-b.p.born);
    for(const student of pupils) {
      const {p,job,study}=student;
      const existing=lookup.get(student.previous);
      if(existing&&eligible(p,existing,job)) assign(student,existing);
      if(p.mentor) continue;
      let top=-Infinity,chosen;
      for(const t of teachers) {
        if(!eligible(p,t,job)) continue;
        const affinity=p.parents.includes(t.person.id)?48:t.person.house===p.house?32:0;
        const preference=study===t.job?25:0;
        const merit=aptitude(p,t.job)*.55+t.skill*.4+affinity+preference+(L?L.priority(m,t.job):0);
        if(merit>top) {top=merit;chosen=t;}
      }
      if(chosen) assign(student,chosen);
    }
  }

  function year(c,s,L) {
    if(!s.realm) return;
    index.delete(s);
    const groups=F.groups(s);
    for(const m of s.markets) lessons(s,groups.get(m.id),L,m);
  }
  function count(s,p) {
    if(p._lessonMonth===s.month) return;
    p._lessonMonth=s.month;p.practiceMonths++;
  }
  function practice(s,m,p,record) {
    if(!s.realm||record.blocked||!(record.qty>0)||m.id!==p.site||record.job!==p.job||
      !working(p.job)||p.study!==p.job) return;
    count(s,p);
  }
  // This cache stores references only. It can be rebuilt after JSON replay.
  function haul(s) {
    if(!s.realm) return;
    let cache=index.get(s);
    if(!cache) {
      const markets=new Map(s.markets.map(m=>[m.id,m]));
      cache={carriers:new Map(),officers:[]};
      for(const p of s.people) {
        if(p.job==='Carrier') cache.carriers.set(p.id,p);
        if(civic.has(p.job)) cache.officers.push([p,markets.get(p.site)]);
      }
      index.set(s,cache);
    }
    for(const a of s.cargo) {
      const p=cache.carriers.get(a.carrier);
      if(p&&a.trips>0&&a.from===p.site&&a.sent===s.month) count(s,p);
    }
    for(const [p,m] of cache.officers) {
      if(m.sick.includes(p.id)) continue;
      if(p.job==='Merchant'&&!m.log.sales&&!m.log.spent) continue;
      if(p.job==='Carpenter'&&!m.log.used.boards&&!(m.construction&&s.month%12===1)) continue;
      count(s,p);
    }
  }

  function finish(s) {
    if(!s.realm) return;
    index.delete(s);
    const markets=new Map(s.markets.map(m=>[m.id,m]));
    for(const p of s.people) {
      delete p._lessonMonth;
      const job=p.study;
      if(!job) continue;
      const child=p.job==='Child';
      const effort=child?(p.mentor?3.5:0):p.practiceMonths*.42;
      if(!effort) continue;
      const age=s.year-p.born,skill=level(p,job);
      const teaching=p.sponsored?1.45:p.mentor&&!child?1.1:1;
      const nutrition=Math.max(.45,1-markets.get(p.site).stress*.12);
      const ageFactor=age<22?1.15:age>=56?.7:1;
      const talent=aptitude(p,job);
      const aptitudeFactor=.72+talent*.006;
      const potential=77+.22*talent+4*F.roll(s,'potential',p.id,job);
      const attendance=child?Math.max(0,1-p.untreated/12):1;
      const gain=effort*teaching*nutrition*ageFactor*aptitudeFactor*attendance*(1-skill/potential);
      const trained=(p.training?.[job]?.taught||0)>=24||p.education?.job===job&&p.education.qualified;
      const experienced=p.training?.[job]?.months>=84;
      const advanced=trained&&(talent>=76||p.training?.[job]?.taught>=72||p.education?.job===job);
      const cap=child?25:p.mastery?.job===job?100:advanced?74.9:trained?61:
        ['Farmer','Forager','Fisher','Carrier'].includes(job)?60:experienced?48:44.9;
      const next=round(Math.min(cap,skill+gain));
      if(next<=skill) continue;
      p.skills[job]=next;p.gain=round(next-skill);
    }
  }

  function check(s) {
    if(!s.realm) return;
    const alive=new Map(s.people.map(p=>[p.id,p])),pupils=new Map();
    for(const p of s.people) {
      if(!p.skills||Object.values(p.skills).some(n=>!Number.isFinite(n)||n<0||n>100)||
        !Number.isInteger(p.practiceMonths)||p.practiceMonths<0||p.practiceMonths>12||
        (!working(p.job)&&p.practiceMonths!==0)||!Number.isFinite(p.gain)||p.gain<0||p.gain>100)
        throw new Error('Invalid training record for '+p.id);
      if(!p.mentor) continue;
      const t=alive.get(p.mentor);
      pupils.set(p.mentor,(pupils.get(p.mentor)||0)+1);
      if(!t||t.site!==p.site||p.born-t.born<6||!p.study||level(t,p.study)<45||
         pupils.get(p.mentor)>(t.job==='Elder'?2:1)) throw new Error('Invalid mentor for '+p.id);
    }
  }
  return {open,year,score,practice,haul,finish,check,days,rank};
})();
if(typeof module!=='undefined') module.exports=Skills;
