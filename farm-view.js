'use strict';
const FarmView=(()=>{
  const colours={Wheat:'#efc361',Barley:'#dc9051',Millet:'#e37363',Beans:'#a1cd63',Oats:'#cfc8a9',
    Rye:'#d6a97d',Fruit:'#eba4c1',Dairy:'#62c6a0',Fallow:'#99785c',Untended:'#967e90',
    Fish:'#7bc6de',Forage:'#7f9b6c',Provisions:'#bdbecb',Woodland:'#406754',Open:'#697d62',Wetland:'#4b808b'};
  const soils=['#8f989c','#beb497','#e0c080','#b58f72','#92bc88','#639bb0','#b07968','#d9956a'];
  const dot=(label,colour=colours[label])=>'<i style="background:'+colour+'"></i>'+esc(label);
  const sorted=bin=>Object.entries(bin).filter(([,n])=>n>0).sort((a,b)=>b[1]-a[1]);
  const list=bin=>sorted(bin).map(([k,n])=>fmt(n)+' '+k.toLowerCase()).join(', ');
  let cell;
  function tile(d,i,h,layer) {
    if(layer===1) return [Ecology.soils[d.soil[i]],soils[d.soil[i]]];
    if(layer===2) return [fmt(d.rain[i])+' mm','hsl(196,43%,'+(82-Math.min(43,d.rain[i]/52))+'%)'];
    if(layer===3) return [d.flood[i]+'/100','hsl('+(164+45*d.flood[i]/100)+',43%,'+(79-.36*d.flood[i])+'%)'];
    const name=h?.crop||(d.flood[i]>=68?'Wetland':d.timber[i]>=60?'Woodland':'Open');
    return [name,colours[name]];
  }
  function inspect(m,i) {
    const d=c.region.data,h=m.farm.fields[i],options=sorted(Farming.suitability(d,i));
    const home=h&&Village.blocks(s.villages[m.id]).find(b=>b.kind==='Home'&&b.occupied&&b.house===h.house);
    const crop=h?.crop||'Unworked ground';
    const hold=h&&(home?link('workshop',m.id+'|'+home.id,h.house):esc(h.house));
    const name=h?.trees?'Orchard · planted '+h.trees:crop==='Dairy'?'Dairy pasture':crop;
    $('ground').innerHTML='<div class="row"><h2>'+esc(name)+'</h2><span>Survey square '+i+'</span></div>'+
      '<strong>'+esc(Ecology.soils[d.soil[i]])+'</strong> · '+d.soilDepth[i]+' cm soil · '+d.slope[i]+'% slope · '+fmt(d.height[i])+' m elevation<br>'+
      fmt(d.rain[i])+' mm rain/year · '+fmt((d.temp[i]+d.range[i])/10)+' °C summer · Flood risk '+d.flood[i]+'/100'+
      '<p>Potential per worker/month · '+(options.map(([k,n])=>k+' '+fmt(n)).join(' · ')||'No viable field crops or pasture')+'</p>'+
      (h?'<strong>'+fmt(h.yield)+' rations</strong> · Soil fertility after harvest '+h.fertility+'%'+
        (h.workers.length?' · Base '+fmt(h.base)+'/worker/month · Weather ×'+h.factor.toFixed(2):'')+
        (h.previous?' · Previously '+esc(h.previous):'')+
        '<br>'+(h.workers.length?'Holding ':'Last held by ')+hold+' since '+h.tenure.at(-1).year+
        (h.workers.length?' · '+h.workers.map(who).join(', '):'')+
        (h.tenure.length>1?'<br><span class="subtle">Earlier holders · '+h.tenure.slice(-4,-1).map(t=>esc(t.house)+' ('+t.year+')').join(' · ')+'</span>':''):
        'Select a worked square to inspect its harvest and household.');
  }
  function map(m) {
    const {data:d,width:w}=c.region,a=c.region.sites.find(p=>p.id===m.id),f=m.farm;
    const layer=$('farmLayer').selectedIndex,legend=new Map(),tiles=[];
    const cells=a.catchment.land.filter(i=>c.allowed[i]);
    if(!cells.includes(cell)) cell=Object.values(f.fields).sort((a,b)=>b.yield-a.yield)[0]?.cell??a.cell;
    for(const i of cells) {
      const x=i%w-a.cell%w+5,y=(i/w|0)-(a.cell/w|0)+5;
      const h=f.fields[i],[name,colour]=tile(d,i,h,layer);
      legend.set(name,colour);
      const texture=layer||!h?'':h.trees?' data-trees':h.workers.length&&h.crop!=='Dairy'?' data-grain':'';
      const title=esc(name+' · '+i+(h?' · '+h.yield+' rations':''));
      tiles.push('<button type="button" aria-label="'+title+'" title="'+title+'" data-field="'+i+'"'+texture+
        ' aria-pressed="'+(cell===i)+'" style="grid-area:'+y+' / '+x+';--tile:'+colour+';--angle:'+(i%3*45)+'deg">'+
        (a.cell===i?'<b>◆</b>':'')+(layer===2?fmt(d.rain[i]):layer===3?d.flood[i]:!layer&&h?h.yield:'')+'</button>');
    }
    $('fieldMap').innerHTML=tiles.join('');
    $('fieldKey').innerHTML=layer>1?(layer===2?'Annual rain in mm':'Flood risk out of 100')+' · Darker squares have higher values':
      [...legend].map(([k,v])=>'<span>'+dot(k,v)+'</span>').join('');
    inspect(m,cell);
  }
  function render(m) {
    $('farmland').hidden=$('farmJump').hidden=!m.farm;
    if(!m.farm) return;
    const f=m.farm,y=m.year,holdings=Object.values(f.fields);
    $('farmTitle').textContent=m.name+' · Farmland in '+s.year;
    options('farmPlace',s.markets.map(q=>[q.name+' · '+(sorted(q.farm.made)[0]?.[0]||'No harvest')+' · '+fmt(q.year.food),q.id])
      .sort((a,b)=>a[0].localeCompare(b[0])));
    $('farmPlace').value=m.id;
    $('farmPlace').onchange=e=>select(e.target.value);
    $('farmLayer').onchange=()=>map(m);
    $('fieldMap').onclick=e=>{
      const button=e.target.closest('button');
      if(!button) return;
      $('fieldMap').querySelector('[aria-pressed=true]').setAttribute('aria-pressed','false');
      button.setAttribute('aria-pressed','true');
      cell=Number(button.dataset.field);inspect(m,cell);
    };
    map(m);
    const active=holdings.filter(h=>h.workers.length).length;
    const farmHands=Object.keys(f.assign).length;
    const farmFood=Object.keys(Farming.crops).reduce((n,k)=>n+(f.made[k]||0),0);
    $('farmSummary').innerHTML='<h2>'+fmt(y.food)+' rations produced · '+fmt(y.eaten)+' consumed</h2>'+
      active+' worked holdings · '+(holdings.length-active)+' resting or untended · '+esc(m.weather.label)+
      (y.hunger?' · <span class="low">'+fmt(y.hunger)+' rations short</span>':'')+
      (farmHands?'<br>'+farmHands+' field workers · '+fmt(farmFood/farmHands)+' rations per worker this year'+
        (m.fieldShare<1?' · Land available per worker '+fmt(100*m.fieldShare)+'% of a full share':''):'');
    const names=new Set([...Object.keys(f.made),...Object.values(f.fields).filter(h=>h.workers.length).map(h=>h.crop),
      ...sorted(f.opening).map(([k])=>k),...Object.keys(f.received),...Object.keys(f.sold),...sorted(f.bins).map(([k])=>k)]);
    $('harvest').innerHTML='<table><thead><tr><th>Food</th><th>Opening</th><th>Produced</th><th>Received</th><th>Eaten</th><th>Spoiled</th><th>Sent</th><th>Stored</th></tr></thead><tbody>'+
      [...names].sort((a,b)=>(f.made[b]||0)-(f.made[a]||0)).map(k=>'<tr><td>'+dot(k)+'</td>'+
        [f.opening,f.made,f.received,f.eaten,f.lost,f.sold,f.bins].map(bin=>'<td>'+fmt(bin[k]||0)+'</td>').join('')+'</tr>').join('')+'</tbody></table>';
    const outgoing=s.cargo.filter(a=>a.g==='food'&&a.from===m.id);
    $('farmTrade').innerHTML=(outgoing.length?'On the road · '+outgoing.map(a=>esc(list(a.contents))+' to '+
      link('town',a.to,town(a.to))).join(' · ')+'<br>':'')+
      'Land use shows annual rations from worked strips. Opening stores include earlier harvests. Provisions cover unclassified supplies.';
  }
  function follow(q) {
    const i=market(q.site)?.farm?.assign[q.id];
    if(i==null) return;
    cell=i;select(q.site,true);
    $('farmland').scrollIntoView({block:'start'});
  }
  return {render,follow};
})();
