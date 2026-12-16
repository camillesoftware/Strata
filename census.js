'use strict';
// Read the current register and up to ten adjacent year-end intervals.
const Census=(()=>{
  const producers=new Set(['Farmer','Fisher','Forager','Shepherd','Gatherer','Woodcutter','Forester',
    'Miner','Smelter','Stoneworker','Toolsmith','Charcoal burner','Sawyer','Weaver','Apothecary','Carpenter']);
  const services=new Set(['Carrier','Merchant','Steward','Archivist','Ruler','Priest','Scholar']);
  const ratio=(x,n,scale=100)=>n>0?scale*x/n:null;
  const sum=a=>a.reduce((x,y)=>x+y,0);
  function rates(rows) {
    let personYears=0,years=0,births=0,deaths=0;
    for(let i=rows.length-1;i>0&&years<10;i--) {
      const a=rows[i-1],b=rows[i];
      if(b.year!==a.year+1||![a.population,b.population,b.births,b.deaths].every(Number.isFinite)) break;
      personYears+=(a.population+b.population)/2;
      years++;births+=b.births;deaths+=b.deaths;
    }
    return {years,personYears,birthRate:ratio(births,personYears,1000),deathRate:ratio(deaths,personYears,1000)};
  }
  function topShare(people) {
    if(!people.every(p=>Number.isFinite(p.purse))) return null;
    const coins=people.map(p=>p.purse).sort((a,b)=>b-a);
    // Interpolate the boundary purse for a tenth of a non-multiple of ten.
    const n=Math.floor(coins.length/10);
    return ratio(sum(coins.slice(0,n))+(coins[n]||0)*(coins.length%10)/10,sum(coins));
  }
  function analyse(s,areaKm2) {
    const rows=s.life?.series,last=rows?.at(-1);
    if(!last||s.year!==last.year||!Array.isArray(s.people)||!Array.isArray(s.markets)||
      s.people.length!==last.population) throw new Error('Expected a completed Generations year');
    if(areaKm2!=null&&!(Number.isFinite(areaKm2)&&areaKm2>0)) throw new Error('Area must be positive');
    const population=s.people.length,ages=[],homes=new Map(),headcount=new Map();
    const cohorts=['0–4','5–14','15–24','25–44','45–65','66+'].map(label=>({label,female:0,male:0}));
    let youth=0,seniors=0,workers=0,production=0,service=0,farmers=0;
    for(const p of s.people) {
      const age=s.year-p.born;
      if(!Number.isInteger(age)||age<0||!['F','M'].includes(p.sex)||!p.house||!p.site)
        throw new Error('Invalid census entry '+p.id);
      ages.push(age);
      cohorts[age<5?0:age<15?1:age<25?2:age<45?3:age<66?4:5][p.sex==='F'?'female':'male']++;
      if(age<15) youth++;
      if(age>=66) seniors++;
      const id=p.site+'|'+p.house;
      if(!homes.has(id)) homes.set(id,{n:0,older:false});
      const home=homes.get(id);home.n++;
      if(age>=16) home.older=true;
      headcount.set(p.site,1+(headcount.get(p.site)||0));
      if(!p.job||p.job==='Child'||p.job==='Elder') continue;
      workers++;
      if(producers.has(p.job)) production++;
      if(services.has(p.job)) service++;
      if(p.job==='Farmer') farmers++;
    }
    const sizes={};
    let crowded=0,unattended=0;
    for(const h of homes.values()) {
      sizes[h.n]=(sizes[h.n]||0)+1;
      if(h.n>=7) crowded++;
      if(!h.older) unattended+=h.n;
    }
    const share=(read)=>{
      let count=0;
      for(const m of s.markets) {
        const residents=headcount.get(m.id)||0;
        if(!residents) continue;
        const yes=read(m);
        if(yes==null) return null;
        if(yes) count+=residents;
      }
      return ratio(count,population);
    };
    ages.sort((a,b)=>a-b);
    const mid=Math.floor(population/2),workingAge=population-youth-seniors;
    const item=k=>Number.isFinite(last[k])?last[k]:null;
    return {year:s.year,population,cohorts,medianAge:population?(ages[mid]+ages[Math.floor((population-1)/2)])/2:null,
      density:areaKm2?population/areaKm2:null,youth,workingAge,seniors,dependency:ratio(youth+seniors,workingAge),
      youthDependency:ratio(youth,workingAge),seniorDependency:ratio(seniors,workingAge),
      households:homes.size,sizes,meanHousehold:ratio(population,homes.size,1),crowdedPct:ratio(crowded,homes.size),unattended,
      workers,productionPct:ratio(production,workers),servicePct:ratio(service,workers),farmerPct:ratio(farmers,workers),
      urbanPct:share(m=>Number.isFinite(m.civic?.tier)?m.civic.tier>=1:null),
      buyingPct:share(m=>Number.isFinite(m.year?.spent)?m.year.spent>0:null),
      foodGapPct:share(m=>Number.isFinite(m.year?.eaten)&&Number.isFinite(m.year.food)?m.year.eaten>m.year.food:null),
      topPursePct:topShare(s.people),...rates(rows),missingFood:item('hunger'),untreated:item('untreated'),missingTools:item('tools'),
      missingFoodPct:item('hunger')==null||item('eaten')==null?null:ratio(last.hunger,last.hunger+last.eaten)};
  }
  return {analyse};
})();
if(typeof module!=='undefined') module.exports=Census;
if(typeof require!=='undefined'&&typeof module!=='undefined'&&require.main===module) {
  try {
    const [file,area]=process.argv.slice(2);
    if(!file) throw new Error('Use node census.js save.json [area-km2]');
    const r=Census.analyse(JSON.parse(require('node:fs').readFileSync(file,'utf8')),area===undefined?null:Number(area));
    const fmt=(n,unit='',digits=1)=>n==null?'n/a':n.toLocaleString('en-US',{maximumFractionDigits:digits})+unit;
    const pct=n=>fmt(n,'%');
    console.log('Year',r.year,'·',fmt(r.population),'residents · Density',fmt(r.density,' / km²',3),'· Median age',fmt(r.medianAge));
    console.log('Female / male by age ·',r.cohorts.map(q=>q.label+'  '+q.female+'/'+q.male).join('   '));
    console.log('Per 100 aged 15–65 · Youth',fmt(r.youthDependency),'· Seniors',fmt(r.seniorDependency),'· Combined',fmt(r.dependency));
    console.log('Households',fmt(r.households),'· Mean size',fmt(r.meanHousehold),'· 7+ residents',pct(r.crowdedPct),'· Under 16 without older housemate',r.unattended);
    console.log('Households by size ·',Object.entries(r.sizes).map(([k,n])=>k+' × '+n).join('   ')||'none');
    console.log('Workers',fmt(r.workers),'· Production',pct(r.productionPct),'· Services',pct(r.servicePct),'· Farmers',pct(r.farmerPct));
    console.log('Urban',pct(r.urbanPct),'· Private coins held by top tenth',pct(r.topPursePct));
    console.log('Per 1,000 person-years over',r.years,'intervals · Births',fmt(r.birthRate),'· Deaths',fmt(r.deathRate));
    console.log('Residents of purchasing markets',pct(r.buyingPct),'· Where food eaten exceeded production',pct(r.foodGapPct));
    console.log('Annual shortfalls · Rations',fmt(r.missingFood),'('+pct(r.missingFoodPct)+') · Untreated cases',fmt(r.untreated),'· Tools',fmt(r.missingTools));
  } catch(e) {console.error(e.message);process.exitCode=1;}
}
