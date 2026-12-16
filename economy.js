'use strict';
// A monthly village market. Inventories, shipments and payments are integers.
const Economy=(()=>{
  const V=typeof module==='undefined'?Village:require('./village.js');
  const K=typeof module==='undefined'?(typeof Skills==='undefined'?null:Skills):require('./skills.js');
  const A=typeof module==='undefined'?(typeof Crafting==='undefined'?null:Crafting):require('./crafting.js');
  const Farm=typeof module==='undefined'?(typeof Farming==='undefined'?null:Farming):require('./farming');
  const goods=['food','oak','pine','charcoal','ore','iron','tools','boards','herbs','medicine','wool','cloth'];
  const prices=[3,6,4,8,7,23,18,7,5,8,5,12];
  const labels=['Food','Hardwood','Softwood','Charcoal','Iron ore','Iron bars','Tools','Boards','Herbs','Remedies','Wool','Cloth'];
  const blank=()=>Object.fromEntries(goods.map(g=>[g,0]));
  const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
  const recipes={
    Farmer:['food',1,{}],Fisher:['food',1,{}],Forager:['food',1,{}],
    Woodcutter:['pine',9,{}],Forester:['oak',12,{}],Miner:['ore',14,{}],
    Shepherd:['wool',8,{}],Gatherer:['herbs',7,{}],
    'Charcoal burner':['charcoal',3,{pine:2}],Smelter:['iron',2,{ore:2,charcoal:1}],
    Toolsmith:['tools',3,{iron:1,oak:1}],Sawyer:['boards',3,{pine:2}],
    Stoneworker:['tools',3,{pine:1}],
    Apothecary:['medicine',4,{herbs:2,charcoal:1}],Weaver:['cloth',2,{wool:2}]
  };
  const batches={'Charcoal burner':4,Smelter:4,Stoneworker:3,Toolsmith:3,Sawyer:4,Apothecary:4,Weaver:4};
  const live=p=>!p.died&&!p.left;
  const adult=(p,s)=>live(p)&&s.year-p.born>=15&&s.year-p.born<66;
  const number=(s,key)=>{
    let h=s.seed;
    for(const c of key+'|'+s.month) h=Math.imul(h^c.charCodeAt(0),16777619);
    h=Math.imul(h^h>>>16,0x7feb352d);
    return V.random(h^h>>>15)();
  };
  const due=(s,id,period)=>Math.floor(number({seed:s.seed,month:0},id)*period)===s.month%period;
  const market=(s,id)=>s.markets.find(m=>m.id===id);

  function professions(p,index) {
    const jobs=['Carrier'];
    if(p.mines.length) jobs.push('Miner');
    if(p.hardwood) jobs.push('Forester');
    if(p.softwood) jobs.push('Woodcutter');
    if(p.forage>=15) jobs.push('Gatherer');
    if(p.pasture>=32) jobs.push('Shepherd');
    // Apprenticeships concentrate workshops. Inputs may come from distant suppliers.
    const crafts=['Smelter','Toolsmith','Apothecary','Weaver','Sawyer','Charcoal burner'];
    jobs.push(crafts[index%6]);
    if(index%5===1) jobs.push(crafts[(index+2)%6]);
    return jobs;
  }

  function assign(s,m) {
    const workers=s.people.filter(p=>p.site===m.id&&adult(p,s));
    const jobs=m.trades.slice(0,Math.max(0,Math.min(workers.length-1,Math.floor(workers.length*.53))));
    for(const p of workers) {
      const k=jobs.indexOf(p.job);
      if(k>=0) jobs.splice(k,1);
      else p.job='Farmer';
    }
    for(const role of jobs) workers.find(p=>p.job==='Farmer').job=role;
    m.roles=workers.map(p=>p.job);
    for(const p of s.people) if(p.site===m.id&&!adult(p,s)) p.job=s.year-p.born<15?'Child':'Elder';
  }

  function start(c) {
    const s=structuredClone(c.initial);
    Object.assign(s,{format:'strata-economy',version:1,country:c.id,seed:c.region.seed,
      center:c.region.center,month:0,mines:{},markets:[],cargo:[],arrivals:[],traffic:{},serial:0});
    for(const [i,p] of c.settlements.entries()) {
      const n=s.people.filter(q=>q.site===p.id).length;
      const stock=Object.assign(blank(),{food:Math.floor(p.foodDays/30),tools:Math.ceil(n/4),
        medicine:Math.ceil(n/5),boards:3,cloth:4,pine:3});
      const m={id:p.id,name:p.name,n,trades:professions(p,i),stock,residualFood:p.foodDays%30,
        cash:140*n,wood:p.forest*4,prices:Object.fromEntries(goods.map((g,j)=>[g,prices[j]])),
        needs:blank(),missing:blank(),ill:0,hungry:0,work:[],sick:[],unrepaired:0};
      s.markets.push(m);
      assign(s,m);
      for(const k of p.mines) s.mines[k]=c.region.data.stock[k];
    }
    s.money=s.markets.reduce((sum,m)=>sum+m.cash,0);
    return s;
  }

  function targets(m) {
    if(!m.n) return blank();
    const t=Object.assign(blank(),{food:Math.ceil(m.n*2.5),pine:4,tools:4,medicine:Math.ceil(m.n*.2),cloth:4,boards:3});
    if(m.sites) {
      t.food=Math.ceil(m.rations*3.5);
      t.boards=6;
      t.medicine=Math.ceil(m.n*.28);
      t.tools=Math.ceil(m.n*.2);
    }
    for(const job of m.roles) {
      const inputs=recipes[job]?.[2]||{};
      for(const [g,n] of Object.entries(inputs)) t[g]+=n*(batches[job]||1);
    }
    return t;
  }

  function produce(c,s,m,p,shock,residents) {
    m.work=[];
    if(!m.n) return;
    const staff=residents.filter(q=>adult(q,s));
    const capacity=clamp(1-m.hungry/m.n*.7-m.unrepaired*.025,.48,1);
    const toolFactor=m.missing.tools ? (s.life ? .84 : .68) : m.stoneTools ? .93 : 1;
    const harvest=[.67,.58,.74,.89,1.04,1.12,1.14,1.26,1.56,1.47,1.04,.79][(s.month-1+(s.life&&s.center.lat<0?6:0))%12];
    const season=s.life?m.weather.factor:.88+number(s,m.id+'-season')*.24;
    m.wood=Math.min(p.forest*4,m.wood+Math.ceil(p.forest/9));
    const work=staff.filter(q=>recipes[q.job]).sort((a,b)=>goods.indexOf(recipes[a.job][0])-goods.indexOf(recipes[b.job][0]));
    for(const q of work) {
      const [g,amount,baseInputs]=recipes[q.job];
      const substitute=m.canSubstitute&&q.job==='Toolsmith'&&!m.stock.iron;
      const inputs=substitute?{oak:1}:m.crop&&g==='medicine'?{herbs:1,charcoal:1}:baseInputs;
      const record={person:q.id,job:q.job,good:g,qty:0,inputs:{}};
      m.work.push(record);
      const shop=m.sites?.[q.job];
      if(shop) {
        record.building=shop.id;
        if(shop.condition<=30) {record.blocked='Workshop damaged';continue;}
      }
      const skill=s.life?q.efficiency:1;
      if(m.sick.includes(q.id)) {record.blocked='Ill';continue;}
      if(g==='ore'&&shock.minesClosed) {record.blocked='Mine closed';continue;}
      if(m.stock[g]>=Math.max(m.needs[g]*3,amount*5)&&g!=='food') {record.blocked='Store full';continue;}
      let mult=batches[q.job]||1, yieldSize=substitute?2:amount;
      if(g==='food') {
        const h=m.farm?.fields[m.farm.assign[q.id]];
        const base=m.farm?(h?.base||0):s.life?(1.48+p.food*.025)*m.fieldShare:.60+p.food*.033;
        const seasonalYield=h?.crop==='Dairy' ? .8+.2*harvest : harvest;
        let expected=base*skill*capacity*toolFactor*seasonalYield*(h?.factor??season)*(shock.drought===m.id ? .32 : 1);
        // Alternative livelihoods in marginal farming areas depend more on
        // the local catchment and less on iron tools and the harvest season.
        if(q.job==='Fisher'||q.job==='Forager') {
          const seasonal=.75+.25*harvest;
          const wild=q.job==='Fisher'?m.fishing:m.foraging;
          expected=wild*skill*capacity*seasonal*(.75+.25*season);
        }
        yieldSize=Math.floor(expected+number(s,q.id));
      } else if(batches[q.job]) {
        mult=Math.max(1,Math.round(mult*capacity*skill));
        for(const [input,n] of Object.entries(inputs)) {
          mult=Math.min(mult,Math.floor(m.stock[input]/n));
          if(!mult) {record.blocked='Needs '+labels[goods.indexOf(input)].toLowerCase(); break;}
        }
      } else yieldSize=Math.floor(amount*capacity*toolFactor*skill);
      if(g==='herbs'&&m.crop) yieldSize+=Math.ceil(yieldSize*.6);
      if(s.realm&&m.crop&&yieldSize>0&&(q.training?.[q.job]?.field==='medicinal plants'||
          q.mastery?.job===q.job&&q.mastery.field==='medicinal plants')) {
        if(g==='herbs') yieldSize+=2;
        if(g==='food'&&m.stock.herbs<Math.max(8,m.needs.herbs)) {
          m.stock.herbs++;m.log.made.herbs++;
        }
      }
      let qty=yieldSize*mult;
      if(g==='pine'||g==='oak') {
        qty=Math.min(qty,m.wood);
        m.wood-=qty;
        if(!qty) record.blocked='Forest recovering';
      }
      if(g==='ore') {
        let left=qty;
        for(const k of p.mines) {
          const take=Math.min(left,s.mines[k]);
          s.mines[k]-=take;left-=take;
        }
        qty-=left;
        if(!qty) record.blocked='Deposit exhausted';
      }
      for(const [input,n] of Object.entries(inputs)) {
        m.stock[input]-=n*mult;
        record.inputs[input]=n*mult;
        m.log.used[input]+=n*mult;
      }
      record.qty=qty;
      if(substitute&&qty) {
        record.stone=true;
        m.pairs+=qty;
      }
      m.stock[g]+=qty;
      m.log.made[g]+=qty;
      if(g==='food'&&m.farm) Farm.record(m,q,qty,record);
      if(s.realm&&qty) {
        K.practice(s,m,q,record);
        A.product(s,m,q,record);
      }
    }
  }

  function consume(s,m,residents) {
    if(!m.n) {m.missing=blank();m.ill=m.hungry=0;m.log.demand={};return;}
    const patients=residents.filter(p=>number(s,'patient'+p.id)<.075+.16*m.hungry/m.n+
      .04*Number(m.missing.cloth>0)+.05*Number(m.missing.pine>0));
    const homes=new Set(residents.map(q=>q.house));
    const cold=(s.month+(s.center.lat<0?6:0))%12<3;
    const demand={food:m.rations??m.n,medicine:patients.length,pine:cold?2:1,
      boards:[...homes].filter(h=>due(s,'roof'+h,11)).length,
      cloth:residents.filter(p=>due(s,'cloth'+p.id,24)).length,
      tools:residents.filter(p=>adult(p,s)&&due(s,'tool'+p.id,m.stoneTools?8:16)).length};
    m.missing=blank();
    for(const [g,n] of Object.entries(demand)) {
      const qty=Math.min(n,m.stock[g]);
      m.stock[g]-=qty;m.log.used[g]+=qty;m.missing[g]=n-qty;
    }
    m.sick=patients.slice(0,m.missing.medicine).map(p=>p.id);
    m.ill=m.sick.length;
    m.hungry=m.missing.food;
    m.unrepaired=clamp(m.unrepaired+m.missing.boards-m.log.used.boards,0,10);
    if(s.life) {
      m.repairs+=m.log.used.boards;
      if(!m.stoneTools) {
        // A pair of shorter-lived tools covers one iron service cycle.
        // Use iron first and keep stone out of the recovery queue.
        const pairs=Math.max(0,(m.pairs||0)-m.stock.tools);
        if(pairs) m.pairs-=pairs;
        m.inUse[s.month%16]=m.log.used.tools-pairs;
      }
      m.stress+=m.hungry/m.rations;
      for(const p of patients.slice(0,m.ill)) p.untreated++;
    }
    m.log.demand=demand;
    for(const g of ['food','herbs','medicine']) {
      const extra=s.life&&g==='food'?Math.max(0,m.stock.food-m.storage):0;
      const loss=Math.floor(m.stock[g]*(g==='food'?(m.ward?.025:.05):.08)+extra*.4);
      m.stock[g]-=loss;m.log.waste[g]+=loss;
    }
    for(const [j,g] of goods.entries()) {
      const scarcity=(m.needs[g]+1)/(m.stock[g]+1);
      const spending=clamp(Math.sqrt(m.cash/(140*m.n)),.42,1.7);
      m.prices[g]=Math.max(1,Math.round(prices[j]*clamp(.64+.48*scarcity,.65,2.8)*spending));
    }
  }

  // Floyd-Warshall on the compact village graph. Traversal still uses the
  // survey's terrain costs and the previous year's road wear.
  function network(c,s,shock) {
    const n=s.markets.length, ids=new Map(s.markets.map((m,i)=>[m.id,i]));
    const dist=Array.from({length:n},(_,i)=>Array.from({length:n},(_,j)=>i===j?0:Infinity));
    const next=Array.from({length:n},()=>Array(n).fill(null));
    for(const r of c.links) {
      const id=V.key(r),i=ids.get(r.from),j=ids.get(r.to);
      if(shock.closed===id) continue;
      const minutes=V.minutes(s,r);
      dist[i][j]=dist[j][i]=minutes;
      next[i][j]={to:j,id};next[j][i]={to:i,id};
    }
    for(let k=0;k<n;k++) for(let i=0;i<n;i++) {
      if(!Number.isFinite(dist[i][k])) continue;
      for(let j=0;j<n;j++) if(dist[i][k]+dist[k][j]<dist[i][j]) {
        dist[i][j]=dist[i][k]+dist[k][j];next[i][j]=next[i][k];
      }
    }
    return {dist,next};
  }

  function trade(c,s,shock,groups) {
    if(shock.isolate) return;
    const {dist,next}=shock.network||network(c,s,shock),list=s.markets;
    const carriers=list.map(m=>groups.get(m.id).filter(q=>q.job==='Carrier'&&!m.sick.includes(q.id))
      .map(q=>({id:q.id,free:s.realm?K.days(q):28})));
    const loads=new Map();
    const orders=[];
    for(const [j,b] of list.entries()) for(const g of goods) {
      const want=b.needs[g]-b.stock[g];
      if(want>0) orders.push({j,g,want,priority:(b.missing[g]>0?10:0)+(g==='food'?4:0)+want/(b.needs[g]+1)});
    }
    orders.sort((a,b)=>b.priority-a.priority||a.j-b.j);
    for(const order of orders) {
      const {j,g}=order,b=list[j];
      const offers=[];
      for(const [i,a] of list.entries()) {
        if(i===j||a.stock[g]<=a.needs[g]||!Number.isFinite(dist[i][j])) continue;
        const days=Math.max(1,Math.ceil(dist[i][j]/480));
        if(days>14) continue;
        const price=a.prices[g]+Math.ceil(days/4);
        if(price<=b.prices[g]||b.missing[g]||s.life&&b.stock[g]<b.needs[g]*.3) offers.push({i,days,price});
      }
      offers.sort((a,b)=>a.price-b.price||a.days-b.days||a.i-b.i);
      let want=order.want;
      for(const {i,days,price} of offers) {
        const a=list[i], pair=i+'-'+j,load=loads.get(pair),space=load?.space||0;
        const carrier=space?load.carrier:carriers[i].find(q=>q.free>=days*2);
        if(!carrier) continue;
        const qty=Math.min(want,a.stock[g]-a.needs[g],Math.floor(b.cash/price),space+12*Math.floor(carrier.free/(days*2)));
        if(!qty) continue;
        const trips=Math.max(0,Math.ceil((qty-space)/12));
        loads.set(pair,{carrier,space:space+trips*12-qty});
        const path=[];
        for(let k=i;k!==j;) {
          const hop=next[k][j];
          path.push(hop.id);s.traffic[hop.id]=(s.traffic[hop.id]||0)+2*trips;
          k=hop.to;
        }
        const value=qty*price;
        a.stock[g]-=qty;a.cash+=value;b.cash-=value;
        a.log.sent[g]+=qty;a.log.sales+=value;b.log.spent+=value;
        carrier.free-=trips*days*2;want-=qty;
        const pairs=g==='tools'?Math.max(0,(a.pairs||0)-a.stock.tools):0;
        if(pairs) a.pairs-=pairs;
        s.cargo.push({id:++s.serial,from:a.id,to:b.id,g,qty,price,value,carrier:carrier.id,...(pairs?{pairs}:{}),
          path,days,trips,sent:s.month,due:s.month+1});
        if(!want) break;
      }
    }
  }

  function tick(c,s,shock={}) {
    if(s.country!==c.id||s.version!==1) throw new Error('Country or rules mismatch');
    s.month++;
    s.year=c.initial.year+Math.floor((s.month-1)/12);
    s.arrivals=s.cargo;s.cargo=[];
    const groups=new Map(s.markets.map(m=>[m.id,[]]));
    for(const p of s.people) if(live(p)) groups.get(p.site).push(p);
    for(const m of s.markets) {
      if(s.month%12===1&&!s.life) assign(s,m);
      m.needs=targets(m);
      m.log={opening:{...m.stock},received:blank(),made:blank(),used:blank(),waste:blank(),sent:blank(),
        sales:0,spent:0,cash:m.cash};
    }
    for(const load of s.arrivals) {
      const buyer=market(s,load.to);
      buyer.stock[load.g]+=load.qty;buyer.log.received[load.g]+=load.qty;
      if(load.pairs) buyer.pairs+=load.pairs;
    }
    for(const [i,m] of s.markets.entries()) {
      const residents=groups.get(m.id);
      if(s.life) {
        // Three tools contain one bar. After a service cycle, four worn
        // tools yield one ore-equivalent for remelting (75% recovery).
        m.scrap+=m.inUse[s.month%16];
        const recovered=Math.floor(m.scrap/4);
        m.scrap%=4;
        m.stock.ore+=recovered;m.log.made.ore+=recovered;
        m.log.recycled=recovered;
      }
      produce(c,s,m,c.settlements[i],shock,residents);
      consume(s,m,residents);
    }
    trade(c,s,shock,groups);
    if(s.realm) K.haul(s);
    if(s.month%12===0) {
      V.yearEnd(c.region,s,s.traffic);
      s.traffic={};
    }
    check(s);
    return s;
  }
  function check(s) {
    let money=0;
    for(const m of s.markets) {
      const l=m.log;
      money+=m.cash;
      if(m.pairs!==undefined&&(!Number.isSafeInteger(m.pairs)||m.pairs<0||m.pairs>m.stock.tools))
        throw new Error('Unbalanced stone tool sets in '+m.name);
      if(!Number.isSafeInteger(m.cash)||m.cash<0||m.cash!==l.cash+l.sales-l.spent) throw new Error('Unbalanced cash '+m.name);
      for(const g of goods) {
        const balance=l.opening[g]+l.received[g]+l.made[g]-l.used[g]-l.waste[g]-l.sent[g];
        if(!Number.isSafeInteger(m.stock[g])||m.stock[g]<0||balance!==m.stock[g]) throw new Error('Unbalanced '+g+' in '+m.name);
      }
    }
    if(money+(s.realm?.private||0)!==s.money) throw new Error('Money supply changed');
  }
  return {start,tick,check,goods,labels,recipes,market,network};
})();
if(typeof module!=='undefined') module.exports=Economy;
