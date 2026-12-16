'use strict';
// Each holding represents worked strips within one surveyed square kilometre.
// All yields use the same ration unit as the monthly market.
const Farming=(()=>{
  const clamp=(v,a=0,b=1)=>Math.max(a,Math.min(b,v));
  // Minimum summer, preferred summer, preferred rainfall, drought sensitivity.
  // These are tunable game parameters, not historical yield measurements.
  const crops={
    Wheat:[15,24,1150,1.13],Barley:[11,22,980,.77],Oats:[10,23,1640,1.15],
    Rye:[9,19,1140,.79],Millet:[21,30,970,.60],Beans:[15,27,1630,1.18],
    Fruit:[17,25,1620,.96],Dairy:[6,19,1390,.86]
  };
  const grain=k=>['Wheat','Rye','Barley','Millet','Oats'].includes(k);
  function suitability(d,i) {
    const summer=(d.temp[i]+d.range[i])/10,soil=d.soil[i],depth=d.soilDepth[i],
      slope=d.slope[i],flood=d.flood[i],rain=d.rain[i],out={};
    if(!soil||d.water[i]===1||d.water[i]===2||slope>32||depth<9) return out;
    const water=rain+d.aquifer[i]*1.5+110/(1+d.fresh[i]);
    for(const [k,[min,heat,wet]] of Object.entries(crops)) {
      if(summer<min) continue;
      if(k==='Dairy') {
        if(d.pasture[i]>=20&&flood<90) out[k]=(.94+.034*d.pasture[i])*(1-.019*slope);
        continue;
      }
      if(soil===5||depth<(k==='Fruit'?65:k==='Wheat'?48:23)||flood>68||slope>(k==='Fruit'?19:12)||
         water<(k==='Millet'?275:400)||k==='Millet'&&rain>1580||k==='Oats'&&summer>28||
         k==='Rye'&&summer>26||k==='Wheat'&&rain>1680||k==='Fruit'&&flood>35) continue;
      const favoured=soil===2?['Millet','Rye','Barley']:soil===4||soil===7?['Beans','Oats']:
        soil===6?['Wheat','Fruit']:['Wheat','Barley'];
      const fit=1-Math.abs(heat-summer)*.028-Math.abs(wet-rain)*.00024+
        (favoured.includes(k) ? .085 : 0)-(k==='Beans' ? .065 : 0)+(k==='Fruit' ? .025 : 0)
        -(k==='Wheat' ? Math.max(0,rain-1330)*.00034 : 0);
      out[k]=(1.24+d.food[i]*.028)*clamp(fit,.35,1.12)*clamp(depth/76,.5,1)*
        (1-slope*.022)*clamp(water/(wet*.67),.38,1);
    }
    return out;
  }
  function weather(d,i,k,factor) {
    const buffer=(d.aquifer[i]/100+.6/(1+d.fresh[i]))*.13;
    const response=factor<1?crops[k][3]-buffer:1;
    return clamp(1+(factor-1)*response,0,1.2);
  }
  function choice(d,i,h) {
    const rates=suitability(d,i);
    if(h?.trees&&rates.Fruit) return {crop:'Fruit',rate:rates.Fruit};
    if(h?.streak>=3||h?.fertility<62) return null;
    let best=null;
    for(const [crop,rate] of Object.entries(rates)) {
      let score=rate;
      if(grain(crop)) score*=h?.streak>=2 ? .69 : h?.crop===crop ? .87 : 1;
      if(crop==='Beans'&&h?.crop==='Beans') score*=.68;
      if(crop==='Fruit') continue; // a separate long-term investment
      if(!best||score>best.score) best={crop,rate,score};
    }
    return best;
  }
  function add(bin,k,n) {if(n) bin[k]=(bin[k]||0)+n;}
  const total=bin=>Object.values(bin).reduce((a,b)=>a+b,0);
  // Proportional withdrawal with deterministic integer remainders.
  function take(bin,n) {
    const result={};
    if(!n) return result;
    const sum=total(bin);
    if(n>sum) throw new Error('Food bins overdrawn');
    const keys=Object.keys(bin).filter(k=>bin[k]);
    keys.sort((a,b)=>bin[b]*n%sum-bin[a]*n%sum);
    let left=n;
    for(const k of keys) {
      const qty=Math.floor(bin[k]*n/sum);
      add(result,k,qty);bin[k]-=qty;left-=qty;
    }
    for(let j=0;j<left;j++) {add(result,keys[j],1);bin[keys[j]]--;}
    return result;
  }
  function merge(bin,quantities) {
    for(const [k,n] of Object.entries(quantities)) add(bin,k,n);
  }
  function plant(c,s,m,people,index) {
    const {data:d,width:w}=c.region,site=c.region.sites.find(q=>q.id===m.id);
    const fields=m.farm?.fields||{},bins=m.farm?.bins||{};
    // Pre-market provisions include founding stores, migration, and tuition.
    const change=m.stock.food-total(bins);
    if(change>0) add(bins,'Provisions',change);
    else take(bins,-change);
    const farm=m.farm={fields,bins,opening:{...bins},assign:{},made:{},sold:{},received:{},eaten:{},lost:{},normal:0};
    const farmers=people.filter(p=>p.job==='Farmer'),open=[],center=c.settlements[index].cell;
    for(const i of site.catchment.land) {
      if(!c.allowed[i]) continue;
      const h=fields[i],pick=choice(d,i,h);
      if(!pick) continue;
      const distance=Math.hypot(i%w-center%w,(i/w|0)-(center/w|0));
      const priority=pick.rate*(h?.fertility??100)/100-.14*distance+(h?.trees?2:h ? .55 : 0);
      open.push({i,priority,...pick});
    }
    open.sort((a,b)=>b.priority-a.priority||a.i-b.i);
    // A household works a few strips together. Further workers share finite ground.
    const count=Math.min(open.length,Math.ceil(farmers.length/2));
    // A shrinking village may leave a marginal orchard untended.
    const chosen=[],spare=[];
    let orchards=0;
    for(const a of open) {
      if(chosen.length===count) break;
      if(fields[a.i]?.trees) {
        if(orchards>=Math.floor(count/5)) {spare.push(a);continue;}
        orchards++;
      }
      chosen.push(a);
    }
    chosen.push(...spare.slice(0,count-chosen.length));
    const active=new Set(chosen.map(a=>a.i));
    // One new orchard at a time, on good sites, with at least two months
    // of food to invest. Keep most labour available for annual staples.
    if(orchards<Math.floor(count/7)&&m.stock.food>=2*m.rations) {
      const options=chosen.filter(a=>!fields[a.i]?.trees).map(a=>({a,fruit:suitability(d,a.i).Fruit||0}))
        .filter(o=>o.fruit>2.65&&o.fruit>o.a.rate*.97).sort((a,b)=>b.fruit-a.fruit);
      if(options.length) Object.assign(options[0].a,{crop:'Fruit',rate:options[0].fruit});
    }
    const remaining=new Set(farmers),reserved=new Map();
    for(const {i} of chosen) {
      const owner=fields[i]?.house;
      if(!owner) continue;
      const p=farmers.find(q=>q.house===owner&&remaining.has(q));
      if(p) {reserved.set(i,p);remaining.delete(p);}
    }
    for(const h of Object.values(fields)) {
      h.previous=h.crop;h.yield=0;h.workers=[];
      if(active.has(h.cell)) continue;
      h.crop=h.trees?'Untended':'Fallow';
      h.fertility=Math.min(100,h.fertility+23);h.streak=0;
    }
    for(const [rank,{i,crop,rate}] of chosen.entries()) {
      const h=fields[i]??={cell:i,since:s.year,fertility:100,streak:0,tenure:[],workers:[],yield:0};
      h.crop=crop;h.rate=rate;
      if(crop==='Fruit'&&!h.trees) h.trees=s.year;
      const slots=Math.floor(farmers.length/count)+Number(rank<farmers.length%count);
      for(let j=0;j<slots;j++) {
        const p=(!j&&reserved.get(i))||[...remaining].find(q=>q.house===h.house)||remaining.values().next().value;
        if(!j&&p.house!==h.house) {
          h.house=p.house;
          h.tenure.push({year:s.year,house:h.house});
        }
        remaining.delete(p);h.workers.push(p.id);farm.assign[p.id]=i;
      }
      const maturity=h.trees?clamp((s.year-h.trees)/4,.08,1):1;
      const usable=Math.min(m.fieldShare,2/h.workers.length);
      h.base=rate*h.fertility/100*maturity*usable;
      h.factor=weather(d,i,crop,m.weather.factor);
      farm.normal+=h.base*h.workers.length;
      h.streak=grain(crop)?h.streak+1:0;
      h.fertility=clamp(h.fertility+(grain(crop)?-12:crop==='Beans'?13:4),0,100);
    }
    farm.normal=(farm.normal+people.filter(p=>p.job==='Fisher').length*(m.fishing||0)+
      people.filter(p=>p.job==='Forager').length*(m.foraging||0))/Math.max(1,m.foodPlan.producers);
  }
  function record(m,q,qty,work) {
    const f=m.farm,h=f.fields[f.assign[q.id]];
    const k=q.job==='Fisher'?'Fish':q.job==='Forager'?'Forage':h?.crop;
    if(!k) {work.blocked='No workable land';return;}
    work.crop=k;
    if(h) {h.yield+=qty;work.cell=h.cell;}
    add(f.bins,k,qty);add(f.made,k,qty);
  }
  function settle(s) {
    const farms=new Map(s.markets.map(m=>[m.id,m.farm]));
    for(const a of s.arrivals) if(a.g==='food') {
      const f=farms.get(a.to);
      for(const [k,n] of Object.entries(a.contents||{Provisions:a.qty})) {
        add(f.bins,k,n);add(f.received,k,n);
      }
    }
    for(const {farm,log} of s.markets) {
      merge(farm.eaten,take(farm.bins,log.used.food));
      merge(farm.lost,take(farm.bins,log.waste.food));
    }
    for(const a of s.cargo) if(a.g==='food') {
      const f=farms.get(a.from);
      a.contents=take(f.bins,a.qty);
      merge(f.sold,a.contents);
    }
  }
  function check(c,s) {
    if(!s.markets.some(m=>m.farm)) return; // pre-field saves
    const seen=new Set(),farmers=new Map(s.people.filter(p=>p.job==='Farmer').map(p=>[p.id,p.site]));
    const valid=bin=>bin&&Object.entries(bin).every(([k,v])=>
      (Object.hasOwn(crops,k)||['Forage','Fish','Provisions'].includes(k))&&Number.isSafeInteger(v)&&v>=0);
    for(const m of s.markets) {
      const f=m.farm,land=c.region.sites.find(p=>p.id===m.id).catchment.land;
      if(!f||total(f.bins)!==m.stock.food||total(f.made)!==m.year.food||
         total(f.sold)!==m.year.exports||total(f.received)!==m.year.imports||
         total(f.eaten)!==m.year.eaten||!Number.isFinite(f.normal)||
         ![f.opening,f.bins,f.made,f.sold,f.received,f.eaten,f.lost].every(valid))
        throw new Error('Invalid farm accounts at '+m.name);
      const balance={...f.opening},harvest={};
      merge(balance,f.made);merge(balance,f.received);
      for(const bin of [f.eaten,f.sold,f.lost,f.bins]) for(const [k,n] of Object.entries(bin)) add(balance,k,-n);
      if(Object.values(balance).some(n=>n!==0)) throw new Error('Unbalanced food at '+m.name);
      for(const h of Object.values(f.fields)) {
        if(seen.has(h.cell)||!land.includes(h.cell)||!c.allowed[h.cell]||f.fields[h.cell]!==h||
           !Number.isInteger(h.fertility)||h.fertility<0||h.fertility>100||!Number.isSafeInteger(h.yield)||h.yield<0||
           h.house!==h.tenure.at(-1)?.house||!h.tenure.length||
           h.workers.some(id=>f.assign[id]!==h.cell||farmers.get(id)!==m.id||!farmers.delete(id))||
           (h.workers.length?!Object.hasOwn(suitability(c.region.data,h.cell),h.crop):
             h.yield!==0||!['Fallow','Untended'].includes(h.crop)))
          throw new Error('Invalid field at '+m.name);
        seen.add(h.cell);add(harvest,h.crop,h.yield);
      }
      for(const k in crops) if((harvest[k]||0)!==(f.made[k]||0)) throw new Error('Harvest mismatch at '+m.name);
    }
    for(const a of s.cargo) if(a.g==='food'&&(!valid(a.contents)||total(a.contents)!==a.qty)) throw new Error('Invalid food cargo');
  }
  return {suitability,weather,plant,record,settle,check,crops};
})();
if(typeof module!=='undefined') module.exports=Farming;
