'use strict';
const Landscape=(()=>{
  const colors={
    water:['#2899bf','#5ae5fb','#a5f7fb','#d7bf7b'],
    rain:['#dbad61','#b6bb72','#77b18a','#4899a4','#3c76ad','#7765a0'],
    biome:['#20527a','#aea99d','#979e85','#d7b681','#c1ae64','#9cb25b','#70a560','#367650','#145a47','#599995','#476d65'],
    mineral:['#415849','#ed8062','#48e4ba','#ffdf68','#b1a0d6','#e7a477','#f3f3ed'],
    paths:['#f6d88b','#fff5cf','#78f2ce','#43a9cf']
  };
  const precipitation=[350,650,950,1300,1800];
  function key(t,layer) {
    if(layer===3) return [colors.water,['Lake','River','Stream','Floodplain']];
    if(layer===4) return [colors.rain,['<350','350–650','650–950','950–1,300','1,300–1,800','1,800+ mm/yr']];
    if(layer===5) {
      const present=new Set(t.data.biome);
      return [colors.biome,Ecology.biomes].map(a=>a.filter((_,i)=>present.has(i)));
    }
    if(layer===6) return [colors.mineral.slice(1),Ecology.minerals.slice(1).concat('Possible cave')];
    return [colors.paths,['Walking corridor','Candidate','Suggested start','Fresh water']];
  }
  const xy=(i,s)=>[(i%400+.5)*s,((i/400|0)+.5)*s];
  function paint(ctx,t,layer,frame) {
    const {width:w,height:h}=ctx.canvas, s=w/400, d=t.data;
    const base=ctx.getImageData(0,0,w,h);
    const pixel=base.data, heights=frame.data.height;
    const palette={};
    for(const hex of Object.values(colors).flat().concat(['#59784e','#9d996c','#375449','#243d3a','#664f3c','#174061'])) {
      palette[hex]=[1,3,5].map(k=>parseInt(hex.slice(k,k+2),16));
    }
    for(let y=0,k=0;y<h;y++) for(let x=0;x<w;x++,k++) {
      const i=Territory.index((x+.5)/w,(y+.5)/h), water=d.water[i];
      let hex;
      if(water===1) {
        if(heights[k]<=0) continue;
        hex='#174061';
      } else if(water===2) hex=colors.water[0];
      else if(layer===3) hex=d.flood[i]>=35?colors.water[3]:d.height[i]>1900?'#9d996c':'#59784e';
      else if(layer===4) {
        const band=precipitation.findIndex(v=>d.rain[i]<v);
        hex=colors.rain[band<0?5:band];
      }
      else if(layer===5) hex=colors.biome[d.biome[i]];
      else if(layer===6) hex=d.cave[i]?colors.mineral[6]:colors.mineral[d.mineral[i]];
      else hex=d.slope[i]>12?'#664f3c':d.food[i]>48?'#59784e':d.cost[i]?'#375449':'#243d3a';
      const rgb=palette[hex];
      const dx=heights[x<w-1?k+1:k]-heights[x?k-1:k];
      const dy=heights[y<h-1?k+w:k]-heights[y?k-w:k];
      const relief=(dx*.82+dy*.58)/Math.sqrt(32*32+dx*dx+dy*dy);
      const shade=.79+.29*pixel[k*4+1]/180+relief*(layer===4?.16:.54);
      for(let b=0;b<3;b++) pixel[k*4+b]=rgb[b]*shade;
    }
    ctx.putImageData(base,0,0);
    ctx.save();
    ctx.lineJoin='round';ctx.lineCap='round';
    for(const type of [3,4]) {
      ctx.beginPath();
      for(let i=0;i<d.flow.length;i++) {
        if(d.water[i]!==type) continue;
        ctx.moveTo(...xy(i,s));ctx.lineTo(...xy(d.down[i]>=0?d.down[i]:i,s));
      }
      ctx.strokeStyle=layer===3?colors.water[type===3?2:1]:'#45b8da';
      ctx.globalAlpha=layer===3?1:layer===4||layer===6?.45:.88;
      ctx.lineWidth=type===4?3:1.45;ctx.stroke();
    }
    ctx.globalAlpha=1;
    if(layer===7) {
      ctx.beginPath();
      for(const r of t.routes) {
        ctx.moveTo(...xy(r.path[0],s));
        for(const i of r.path) ctx.lineTo(...xy(i,s));
      }
      ctx.strokeStyle='#1b2929';ctx.lineWidth=4;ctx.stroke();
      ctx.strokeStyle=colors.paths[0];ctx.lineWidth=2.2;ctx.setLineDash([6,4]);ctx.stroke();
      ctx.setLineDash([]);
      for(const p of t.sites) {
        const [x,y]=xy(p.cell,s), start=p.id===t.start;
        ctx.beginPath();ctx.arc(x,y,start?10:6,0,Math.PI*2);
        ctx.fillStyle=colors.paths[start?2:1];ctx.fill();
        ctx.strokeStyle='#142c33';ctx.lineWidth=2.5;ctx.stroke();
      }
    }
    ctx.restore();
  }

  function details(t,i) {
    const d=t.data, site=t.sites.find(p=>p.cell===i), water=d.water[i];
    const wet=water===1||water===2;
    const title=site?('Site '+(t.sites.indexOf(site)+1)+' · '+t.legend.sites[site.type]):'Land use';
    const paths=site?t.routes.filter(r=>r.from===site.id||r.to===site.id):[];
    const source=site?site.source:i;
    const layer=Ecology.column(d,i).slice(0,4).map(r=>(r.rock===-1?'Silt':Planet.rocks[r.rock])+' '+r.top+' m').join(' · ');
    const fmt=n=>n.toLocaleString('en-US');
    const card=(a,...b)=>'<section><h2>'+a+'</h2>'+b.join('<br>')+'</section>';
    const access=d.fresh[i]===255?'No nearby fresh water':d.fresh[i]+' km to fresh water';
    const mineral=d.mineral[i]?Ecology.minerals[d.mineral[i]]+' · '+fmt(d.stock[i])+' units':'No mapped deposit';
    const route=paths.sort((a,b)=>a.minutes-b.minutes)[0];
    const neighbor=route?t.sites.findIndex(p=>p.id===(route.from===site.id?route.to:route.from))+1:0;
    return card(Ecology.biomes[d.biome[i]],fmt(d.rain[i])+' mm rain per year',
      'Cold to warm season · '+((d.temp[i]-d.range[i])/10)+' to '+((d.temp[i]+d.range[i])/10)+' °C',
      wet?'Fish potential · '+d.fish[i]+'/100':Ecology.soils[d.soil[i]]+' soil · '+d.soilDepth[i]+' cm')+
      card(Ecology.water[water],water===1?'Marine water':water===2?'Lake depth · '+(d.surface[i]-d.height[i])+' m':access,
        'Flow · '+(d.flow[i]/31536).toFixed(2)+' m³/s',
        wet?'Bed elevation · '+fmt(d.height[i])+' m':'Flood potential · '+d.flood[i]+'/100')+
      card('Ground profile',layer,mineral,d.cave[i]?'Possible limestone cave':'Channel incision · '+d.cut[i]+' m')+
      card(title,...(site?['Fresh water · '+Ecology.water[d.water[source]],'Food support index · '+site.support,
        site.catchment.ore+' ore cells in '+site.catchment.cells+' km² of accessible land',
        route?paths.length+' links · site '+neighbor+' in '+(route.minutes/60).toFixed(1)+' h on foot':'No walking link']:
        wet?['Open water','Unsuitable for settlement']:['Crop potential · '+d.food[i]+'/100','Timber · '+d.timber[i]+'/100',
          d.cost[i]?'Travel · '+d.cost[i]+' min/km':'Impassable on foot']));
  }
  return {paint,key,details};
})();
