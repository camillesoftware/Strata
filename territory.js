'use strict';
const Territory=(()=>{
  const geo=typeof module==='undefined'?Planet:require('./planet.js');
  const env=typeof module==='undefined'?Ecology:require('./ecology.js');
  const basin=typeof module==='undefined'?Watershed:require('./watershed.js');
  const {width:w,rows:h,Heap}=basin, n=w*h;
  const version=1;
  const titles=['Farm valley','Woodland','Pasture','Fishing','Minerals'];
  const id=i=>'cell-'+i;
  const position=(center,i)=>geo.project(2,center,(i%w+.5)/w,((i/w|0)+.5)/h);
  const index=(u,v)=>basin.clamp(Math.floor(v*h),0,h-1)*w+basin.clamp(Math.floor(u*w),0,w-1);
  function step(d,i,j) {
    if(j<0||j>=n||Math.abs(i%w-j%w)>1||!d.cost[j]||!d.cost[i]) return 0;
    const delta=Math.abs(i-j), diagonal=delta===w+1||delta===w-1;
    if(!diagonal && delta!==w && delta!==1) return 0;
    if(diagonal && (!d.cost[i+Math.sign(j%w-i%w)]||!d.cost[i+Math.sign(j-i)*w])) return 0;
    return Math.round((d.cost[i]+d.cost[j])*(diagonal?.7071:.5));
  }

  function sites(d,existing=[],spacing=32,limit=28) {
    const proposals=[], stamps=new Int32Array(n).fill(-1), queue=new Int32Array(81);
    for(let i=0;i<n;i++) {
      if(!d.cost[i]||d.water[i]||d.fresh[i]>2||d.flood[i]>60||d.slope[i]>7||
        d.temp[i]+d.range[i]<100||d.temp[i]<-25||d.soilDepth[i]<20) continue;
      // Survey contiguous ground within 4 km, excluding resources across barriers.
      let count=1,food=0,wood=0,game=0,fish=0,pasture=0,stone=0,ore=0,source=-1,coast=false;
      const shoreline=[];
      queue[0]=i;stamps[i]=i;
      for(let a=0;a<count;a++) {
        const j=queue[a];
        food+=d.food[j];wood+=d.timber[j];game+=d.game[j];pasture+=d.pasture[j];
        stone+=d.stone[j];ore+=Number(d.mineral[j]>0&&d.mineral[j]!==5);
        if(d.coast[j]) coast=true;
        if(d.water[j]>=3) fish+=d.fish[j];
        for(const offset of env.neighbors) {
          const k=j+offset;
          if(k<0||k>=n||Math.abs(k%w-j%w)>1||stamps[k]===i) continue;
          const r2=(k%w-i%w)**2+((k/w|0)-(i/w|0))**2;
          if(r2>16) continue;
          if(r2<=4 && d.water[k]>=2 && source<0) source=k;
          if(d.water[k]===1||d.water[k]===2) {
            stamps[k]=i;fish+=d.fish[k];shoreline.push(k);continue;
          }
          if(!step(d,j,k)) continue;
          stamps[k]=i;queue[count++]=k;
        }
      }
      if(source<0||count<24||food<360||wood+stone<600) continue;
      const support=Math.round((food+pasture*.35+game*.18+fish*.8)/49);
      if(support<26) continue;
      const options=[food/38,wood/55,pasture/39,fish/10,ore*13];
      const type=options.indexOf(Math.max(...options));
      const score=Math.round(support+Math.min(9,wood/200)+Math.min(8,ore*2)+
        (coast?4:0)-d.slope[i]-d.flood[i]/7-d.fresh[i]);
      proposals.push({id:id(i),cell:i,type,score,source,coast,support,
        catchment:{cells:count,food,pasture,wood,stone,game,fish,ore,land:Array.from(queue.subarray(0,count)),shoreline}});
    }
    proposals.sort((a,b)=>b.score-a.score||a.cell-b.cell);
    const result=existing.slice();
    for(const p of proposals) {
      if(result.every(q=>(q.cell%w-p.cell%w)**2+((q.cell/w|0)-(p.cell/w|0))**2>=spacing*spacing)) result.push(p);
      if(result.length>=limit) break;
    }
    return result;
  }

  // A multi-source walking-time search gives paths between neighboring sites.
  // Meetings of two search fronts suggest corridors, never pre-existing roads.
  function corridors(d,places) {
    const origin=new Int16Array(n).fill(-1), prev=new Int32Array(n).fill(-1);
    const time=new Int32Array(n).fill(2147483647), heap=new Heap(), pairs=new Map();
    places.forEach((p,k)=>{
      origin[p.cell]=k;time[p.cell]=0;heap.push(p.cell,0);
    });
    while(heap.queue.length) {
      const {i,key}=heap.pop();
      if(time[i]!==key) continue;
      for(const off of env.neighbors) {
        const j=i+off, travel=step(d,i,j);
        if(!travel||key+travel>=time[j]) continue;
        time[j]=key+travel;prev[j]=i;origin[j]=origin[i];heap.push(j,time[j]);
      }
    }
    for(let i=0;i<n;i++) {
      const a=origin[i];
      if(a<0) continue;
      for(const off of env.neighbors) {
        const j=i+off, b=origin[j];
        if(!(a<b)) continue;
        const travel=step(d,i,j);
        if(!travel) continue;
        const cost=time[i]+time[j]+travel, pair=a*places.length+b;
        if(!pairs.has(pair)||pairs.get(pair).cost>cost) pairs.set(pair,{i,j,a,b,cost});
      }
    }
    function trace(i) {
      const path=[];
      for(;i>=0;i=prev[i]) path.push(i);
      return path;
    }
    return Array.from(pairs.values(),({i,j,a,b,cost})=>{
      const path=trace(i).reverse().concat(trace(j));
      return {from:places[a].id,to:places[b].id,minutes:cost,path,
        crossings:path.filter(k=>d.water[k]===3||d.water[k]===4)};
    });
  }

  function build(world,center) {
    if(!Number.isFinite(center.lat)||Math.abs(center.lat)>90||!Number.isFinite(center.lon)||Math.abs(center.lon)>180)
      throw new Error('Invalid territory center');
    // Eliminate projection round-off when the same location comes from the UI or CLI.
    center={lat:Number(center.lat.toFixed(8)),lon:Number(center.lon.toFixed(8))};
    if(center.lon===180) center.lon=-180;
    const d=env.develop(basin.simulate(world,center));
    const places=sites(d), routes=corridors(d,places);
    const start=routes.length?places.find(p=>routes.some(r=>r.from===p.id||r.to===p.id)):null;
    const result={format:'strata-physical',version,planetVersion:world.version,seed:world.seed,
      id:[version,world.seed,center.lat,center.lon].join('/'),center:{lat:center.lat,lon:center.lon},
      width:w,rows:h,cellKm:1,bufferKm:basin.pad,projection:'azimuthal equidistant',
      legend:{rocks:geo.rocks,settings:geo.settings,water:env.water,biomes:env.biomes,minerals:env.minerals,
        soils:env.soils,sites:titles},data:d,sites:places,routes,start:start?.id??null};
    validate(result);
    return result;
  }

  function validate(t) {
    if(t.format!=='strata-physical'||t.version!==version||t.planetVersion!==geo.VERSION||
      t.width!==w||t.rows!==h||t.cellKm!==1) throw new Error('Unknown territory format');
    const d=t.data;
    if((t.seed>>>0)!==t.seed || !(Math.abs(t.center.lat)<=90) || !(Math.abs(t.center.lon)<=180) ||
      t.id!==[version,t.seed,t.center.lat,t.center.lon].join('/')) throw new Error('Invalid world identity');
    for(const key of fields) {
      const grid=d[key];
      if(grid?.length!==n) throw new Error('Invalid grid '+key);
      for(let i=0;i<n;i++) if(!Number.isSafeInteger(grid[i])) throw new Error('Invalid value in '+key);
    }
    const incoming=new Float64Array(n);
    let input=0,output=0;
    for(let i=0;i<n;i++) {
      const j=d.down[i];
      if(!Number.isInteger(j)||j< -2||j>=n||j===i||(j===-1)!==(d.height[i]<=0)||
        (j>=0 && (Math.abs(i%w-j%w)>1||Math.abs((i/w|0)-(j/w|0))>1||d.surface[j]>d.surface[i])))
        throw new Error('Invalid drainage at '+i);
      if((j===-2 || d.inflow[i]>0) && i>=w && i<n-w && i%w!==0 && i%w!==w-1)
        throw new Error('Unexpected interior boundary at '+i);
      if(d.runoff[i]<0||d.inflow[i]<0||d.flow[i]<0||d.surface[i]<d.height[i]||
        (d.height[i]>0&&d.runoff[i]===0)||d.stock[i]<0||!geo.settings[d.setting[i]]||!env.soils[d.soil[i]]||
        (d.height[i]<=0)!==(d.water[i]===1)||(d.water[i]===2)!==(d.height[i]>0&&d.surface[i]>d.height[i])||
        !env.biomes[d.biome[i]]||!env.water[d.water[i]]||!geo.rocks[d.rock[i]]||
        !env.minerals[d.mineral[i]]||Boolean(d.mineral[i])!==(d.stock[i]>0))
        throw new Error('Invalid terrain at '+i);
      input+=d.runoff[i]+d.inflow[i];
      if(j>=0) incoming[j]+=d.flow[i]; else output+=d.flow[i];
    }
    for(let i=0;i<n;i++) if(d.flow[i]!==incoming[i]+d.runoff[i]+d.inflow[i]) throw new Error('Flow mismatch at '+i);
    if(output!==input) throw new Error('Water budget mismatch');
    const byId=new Map(t.sites.map(p=>[p.id,p.cell]));
    if(byId.size!==t.sites.length) throw new Error('Duplicate site');
    for(const p of t.sites) {
      const area=p.catchment;
      if(p.id!==id(p.cell)||!d.cost[p.cell]||d.water[p.cell]||!(d.water[p.source]>=2)||!(p.support>=26)||
        (p.cell%w-p.source%w)**2+((p.cell/w|0)-(p.source/w|0))**2>4||
        area.cells!==area.land.length||!area.land.includes(p.cell)||area.land.some(i=>!d.cost[i])||
        area.shoreline.some(i=>![1,2].includes(d.water[i])))
        throw new Error('Invalid site '+p.id);
    }
    for(const r of t.routes) {
      if(!byId.has(r.from)||!byId.has(r.to)||r.from===r.to||r.path[0]!==byId.get(r.from)||r.path.at(-1)!==byId.get(r.to))
        throw new Error('Invalid route endpoints');
      let total=0;
      for(let i=1;i<r.path.length;i++) {
        const cost=step(d,r.path[i-1],r.path[i]);
        if(!cost) throw new Error('Impassable route');
        total+=cost;
      }
      if(total!==r.minutes) throw new Error('Route cost mismatch');
      const crossings=r.path.filter(i=>d.water[i]===3||d.water[i]===4);
      if(crossings.length!==r.crossings.length||crossings.some((i,k)=>r.crossings[k]!==i)) throw new Error('Wrong crossing');
    }
    if((t.start===null)!==(t.routes.length===0)||t.start!==null&&!t.routes.some(r=>r.from===t.start||r.to===t.start))
      throw new Error('Isolated start');
    return {input,output,ready:t.start!==null};
  }
  const fields=('height rain temp range runoff cover cut rock setting basement fracture silt surface flow inflow down '+
    'water slope aquifer flood soil soilDepth biome food pasture timber game fish mineral cave stone cost fresh coast stock').split(' ');
  function serialize(t) {
    return JSON.stringify(t,(_,v)=>ArrayBuffer.isView(v)?Array.from(v):v);
  }
  function load(json) {
    const t=JSON.parse(json);
    validate(t);
    for(const a of Object.values(t.data)) Object.freeze(a);
    Object.freeze(t.data);
    function lock(obj) {
      if(obj && typeof obj==='object' && !Object.isFrozen(obj)) {
        for(const value of Object.values(obj)) lock(value);
        Object.freeze(obj);
      }
    }
    lock(t);
    return t;
  }
  return {build,validate,serialize,load,index,position,step,sites,corridors,version};
})();
if(typeof module!=='undefined') module.exports=Territory;
