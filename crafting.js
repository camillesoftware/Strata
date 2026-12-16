'use strict';
// Finished wares can become fixtures before they enter the market. A shop
// retains its fixture through changes of staff, vacancy and reoccupation.
const Crafting=(()=>{
  const families=()=>typeof module==='undefined'?Families:require('./families');
  const plans=()=>typeof module==='undefined'?Village:require('./village');
  // One batch of the shop's output plus a finishing material.
  const recipes={
    Sawyer:           ['boards',3,'cloth','Raised grain bins','storage','Cutting bench'],
    Weaver:           ['cloth',2,'pine','Winnowing screens','Farmer','Treadle loom'],
    Stoneworker:      ['tools',3,'cloth','Stone querns','Farmer','Grinding bench'],
    Toolsmith:        ['tools',3,'pine','Iron-shod plough','Farmer','Bench vise'],
    Smelter:          ['iron',2,'pine','Casting table','Smelter','Moulding bench'],
    'Charcoal burner':['charcoal',3,'pine','Drying racks','Woodcutter','Kiln hearth'],
    Apothecary:       ['medicine',4,'pine','Botanical cabinet','Gatherer','Dispensing chest']
  };
  function open(s) {
    if(!s.realm||s.craft) return;
    s.craft={version:1,sites:Object.fromEntries(s.markets.map(m=>[m.id,[]])),
      orders:{},totals:{made:0,repaired:0,replaced:0}};
  }
  function design(s,m,job,person,condition) {
    const [,,,special,target,standard]=recipes[job];
    const supply=target==='storage'?m.stock.food/m.storage:
      target==='Farmer'?1-m.stock.food/Math.max(1,m.rations*4):
      target==='Woodcutter'?1-m.stock.pine/12:target==='Gatherer'?1-m.stock.herbs/12:.5;
    const wanted=target==='storage'||m.roles.includes(target);
    const preference=families().roll(s,'design',job,person.id,s.year);
    // Availability, pressure on provisions, and the artisan's own preference
    // decide between a public installation and an upgrade to the shop.
    const communal=wanted&&supply+.65*preference>.74;
    const name=communal?special:standard;
    const effect=communal?target:job;
    const skill=person.skills?.[job]??Math.min(100,(person.experience||0)*6);
    const quality=Math.min(100,Math.round(8+skill*.55+person.talent.craft*.2+condition*.1+
      8*families().roll(s,'quality',person.id,s.year,job)));
    const amount=effect==='storage'?30+quality:effect==='Farmer'?2+Math.floor(quality/15):9+Math.round(quality*.17);
    const benefit=effect==='storage'?amount+' extra protected rations':effect+' efficiency +'+amount+'%';
    return {name,effect,amount,quality,benefit};
  }
  function year(c,s) {
    if(!s.realm) return;
    open(s);
    const craft=s.craft;
    if(craft.started===s.year) return;
    craft.started=s.year;craft.orders={};
    const groups=families().groups(s);
    for(const m of s.markets) {
      const works=craft.sites[m.id],people=groups.get(m.id);
      for(const item of works) {
        const office=m.sites[item.trade];
        const usable=item.effect==='storage'||m.roles.includes(item.effect);
        item.active=!!(office&&office.condition>30&&item.condition>20&&m.n&&usable);
        if(!item.active) continue;
        if(item.effect==='storage') m.storage+=item.amount;
        else for(const p of people) if(p.job===item.effect) p.efficiency*=1+item.amount/100;
      }
      for(const [trade,office] of Object.entries(m.sites)) {
        if(!Object.hasOwn(recipes,trade)||office.condition<=30) continue;
        const old=works.find(item=>item.building===office.id);
        if(old&&(old.condition>55||(old.condition>20&&old.repairs>=2))) continue;
        const artisans=people.filter(p=>p.job===trade);
        if(!artisans.length) continue;
        // One lead craftsperson per commission. No work is charged until
        // that person produces a batch and the village can afford to fit it.
        const score=p=>(p.skills?.[trade]??p.experience*6)+p.talent.craft*.35;
        const lead=artisans.reduce((a,b)=>score(a)>=score(b)?a:b);
        const order=design(s,m,trade,lead,office.condition);
        craft.orders[office.id]={...order,person:lead.id,repair:!!old&&old.condition>20};
      }
    }
  }
  // Within a month, ingredients are drawn first from this month's delivered
  // consignments in arrival order, then from undifferentiated local stores.
  function trace(s,m,good,offset,qty) {
    const lots=[];
    for(const a of s.arrivals) {
      if(a.to!==m.id||a.g!==good) continue;
      if(offset>=a.qty) {offset-=a.qty;continue;}
      const n=Math.min(a.qty-offset,qty);
      lots.push({good,qty:n,from:a.from,shipment:a.id});
      qty-=n;offset=0;
      if(!qty) break;
    }
    if(qty) lots.push({good,qty,from:m.id});
    return lots;
  }
  function product(s,m,worker,record) {
    if(!s.realm||!record.building||!record.qty||record.stone) return;
    const craft=s.craft,order=craft.orders[record.building];
    if(!order||order.person!==worker.id) return;
    const [g,n,extra]=recipes[record.job];
    if(record.good!==g||record.qty<n||record.qty%n) return;
    const reserve=Math.max(2,Math.ceil(m.needs[g]/2));
    if(m.stock[g]-n<reserve||m.stock[extra]<(extra==='pine'?3:2)) return;
    if(g==='tools'&&m.stock.tools-n<(m.pairs||0)) return;
    // Charge only the finishing material as additional consumption. Recipe
    // inputs were already charged by Economy.produce at the normal rate.
    const materials=[];
    for(const [good,total] of Object.entries(record.inputs)) {
      const qty=total*n/record.qty;
      materials.push(...trace(s,m,good,m.log.used[good]-total,qty));
    }
    materials.push(...trace(s,m,extra,m.log.used[extra],1));
    m.stock[extra]--;m.log.used[extra]++;
    m.stock[g]-=n;m.log.made[g]-=n;
    record.qty-=n;record.fitted=n;
    const items=craft.sites[m.id],old=items.find(item=>item.building===record.building);
    let item,kind;
    if(order.repair) {
      item=old;
      item.repairs++;
      item.condition=Math.min(100,item.condition+22+Math.floor(order.quality/5));
      item.lastRepair={year:s.year,person:worker.id,materials};
      craft.totals.repaired++;kind='mended';
    } else {
      const {name,quality,effect,amount,benefit}=order;
      item={id:'fixture-'+(++craft.totals.made),name,building:record.building,trade:record.job,maker:worker.id,
        year:s.year,quality,effect,amount,benefit,condition:100,active:false,materials,repairs:0,lastRepair:null};
      if(old) {
        items[items.indexOf(old)]=item;
        craft.totals.replaced++;kind='replaced';
      } else {items.push(item);kind='fitted';}
    }
    record.installation=item.id;
    delete craft.orders[record.building];
    families().note(s,m.id,kind,{person:worker.id,building:item.building,item:item.id,name:item.name,
      quality:item.quality,materials,...(kind==='replaced'?{previous:old.id}:{})});
  }
  function finish(s) {
    if(!s.realm) return;
    const craft=s.craft;
    if(craft.finished===s.year) return;
    for(const m of s.markets) {
      for(const item of craft.sites[m.id]) {
        if(item.year===s.year||item.lastRepair?.year===s.year) continue;
        const wear=item.active?9-Math.floor(item.quality/19):3;
        item.condition=Math.max(0,item.condition-wear);
        if(item.condition<=20) item.active=false;
      }
    }
    craft.orders={};craft.finished=s.year;
  }
  function check(s) {
    if(!s.realm) return s;
    const craft=s.craft;
    if(craft?.version!==1) throw new Error('Missing or incompatible workshop register');
    const ids=new Set(),sites=new Set(s.markets.map(m=>m.id)),people=new Set(s.people.map(p=>p.id));
    const known=id=>people.has(id)||Object.hasOwn(s.life.dead,id);
    for(const m of s.markets) {
      const buildings=plans().blocks(s.villages[m.id]);
      const occupied=new Set();
      for(const item of craft.sites[m.id]) {
        const shop=buildings.find(b=>b.id===item.building);
        if(!shop||shop.trade!==item.trade||occupied.has(item.building)||ids.has(item.id)||
          !known(item.maker)||item.year>s.year||item.year<shop.built||
          !Number.isInteger(item.quality)||item.quality<1||item.quality>100||
          !Number.isInteger(item.condition)||item.condition<0||item.condition>100||
          item.repairs>2||item.lastRepair&&!known(item.lastRepair.person)) throw new Error('Invalid workshop fixture '+item.id);
        for(const a of [...item.materials,...(item.lastRepair?.materials||[])])
          if(!sites.has(a.from)||!Number.isInteger(a.qty)||a.qty<=0) throw new Error('Invalid craft materials '+item.id);
        occupied.add(item.building);ids.add(item.id);
      }
    }
    if(ids.size+craft.totals.replaced!==craft.totals.made) throw new Error('Inconsistent workshop count');
    return s;
  }
  return {open,year,product,finish,check};
})();
if(typeof module!=='undefined') module.exports=Crafting;
