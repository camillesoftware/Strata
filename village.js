'use strict';
// Local construction uses a 2 m grid inside a dry 1 km settlement cell.
const Village=(()=>{
  const {Heap}=typeof module==='undefined'?Watershed:require('./watershed.js');
  const W=72,H=36,N=W*H, steps=[1,-1,W,-W,W+1,W-1,-W+1,-W-1];
  const y=i=>Math.floor(i/W), at=(x,y)=>x+W*y;
  function random(seed) {
    let n=seed|0;
    return ()=>{
      n=Math.imul(n,1664525)+1013904223|0;
      return (n>>>0)/4294967296;
    };
  }
  function footprint(b) {
    const cells=[];
    for(let j=0;j<b.h;j++) for(let i=0;i<b.w;i++) cells.push(at(b.x+i,b.y+j));
    return cells;
  }
  function exit(p,cell) {
    const dx=cell%p.regionWidth-p.cell%p.regionWidth,dy=Math.floor(cell/p.regionWidth)-Math.floor(p.cell/p.regionWidth);
    if(!dx&&!dy) throw new Error('Exit needs a different destination cell');
    const span=1/Math.max(Math.abs(dx)/(W/2-.5),Math.abs(dy)/(H/2-.5));
    return at(Math.round(W/2-.5+dx*span),Math.round(H/2-.5+dy*span));
  }
  // Founders know where their water and arable ground lie. A surveyed
  // corridor is not a built road. Only actual traffic creates path edges.
  function make(land,site,year,count=0) {
    const seed=land.seed^Math.imul(2654435761,site.cell),rnd=random(seed);
    const p={site:site.id,cell:site.cell,seed,regionWidth:land.width,established:year,
      blocks:[],ways:{},exits:[],grid:[W,H],metres:2};
    p.material=site.catchment.wood>site.catchment.stone*.55?'Timber':'Stone';
    p.exits.push({kind:'Water',cell:site.source,tile:exit(p,site.source)});
    const landCells=site.catchment.land.filter(i=>i!==site.cell);
    const field=landCells.sort((a,b)=>land.data.food[b]-land.data.food[a]||a-b)[0];
    if(field!==undefined) p.exits.push({kind:'Fields',cell:field,tile:exit(p,field)});
    const a=p.exits[0].tile,b=p.exits.at(-1).tile;
    const dx=Math.abs(a%W-b%W),dy=Math.abs(y(a)-y(b));
    const slope=land.data.slope[site.cell],pasture=land.data.pasture[site.cell];
    const roll=rnd();
    p.form=count>0&&count<=4?(roll<.78?'Small hamlet':'Clustered yards'):
      slope>=5||count<=9&&roll<.22?'Scattered farms':
      count>=9&&roll>.78?'Cross lanes':
      roll<.51&&pasture>=20?'Village green':roll<.79?'Croft row':'Clustered yards';
    const cx=25+Math.floor(rnd()*21),cy=13+Math.floor(rnd()*10);
    p.vertical=dy>dx&&count<10&&p.form!=='Village green';
    p.side=rnd()<.5?-1:1;
    p.focus=at(cx,cy);
    if(p.form==='Village green') {
      const w=22+Math.floor(rnd()*12),h=6+Math.floor(rnd()*4);
      p.green={x:cx-(w>>1),y:cy-(h>>1),w,h};
      p.focus=at(cx,p.green.y-1);
    }
    if(p.form==='Small hamlet'||p.form==='Scattered farms') {
      // The larger holding stands apart from the cottages, often toward the fields.
      const right=b%W>W/2;
      p.yards=[at(right?57:14,9+Math.floor(rnd()*18)),at(right?18:53,10+Math.floor(rnd()*16))];
      if(count>5) p.yards.push(at(cx,cy>17?6:29));
      // Farm holdings include pasture beyond the drawn house and croft.
      p.farmPlots=Math.max(count,3)+Math.floor(rnd()*3);
      p.focus=at(right?46:25,y(p.yards[0]));
    }
    return p;
  }

  function frontage(p,x,z) {
    const dx=Math.abs(x-p.focus%W),dz=Math.abs(z-y(p.focus));
    if(p.green) {
      const g=p.green;
      return Math.max(g.x-x,x-g.x-g.w+1,g.y-z,z-g.y-g.h+1);
    }
    if(p.form==='Cross lanes') return Math.min(dx,dz);
    if(p.form==='Croft row') return p.vertical?dx:dz;
    return null;
  }

  // Score buildable rectangles against a frontage or farmyard. The plan is
  // never repacked as the population changes. Worn paths retain their ground.
  function parcel(p,house,year,kind) {
    const index=p.blocks.length,rnd=random(p.seed+index*7907+kind.length*17);
    const busy=new Uint8Array(N),forbid=new Uint8Array(N);
    for(const b of p.blocks.concat(p.gardens||[])) {
      for(const i of footprint(b)) busy[i]=1;
      if(b.door!=null) forbid[b.door]=1;
    }
    forbid[p.focus]=1;
    if(p.green) for(const i of footprint(p.green)) forbid[i]=1;
    for(const r of Object.values(p.ways)) {
      forbid[r.a]=forbid[r.b]=1;
      // A new wall must also leave both sides of a diagonal open.
      forbid[at(r.a%W,y(r.b))]=forbid[at(r.b%W,y(r.a))]=1;
    }
    const home=kind==='Home',barn=kind==='Barn',yard=p.yards;
    const detached=home&&yard&&!index;
    const aim=yard?(barn?yard[0]:yard[!index?0:index<4?1:index%yard.length]):p.focus;
    const front=frontage(p,0,0)!=null;
    const horizontal=front?!p.vertical:rnd()<.72;
    const roads=p.exits.filter(g=>g.kind==='Road');
    let best,score=Infinity;
    for(let k=0;k<650;k++) {
      const length=detached?8:barn?6:home?4+Math.floor(rnd()*3):kind==='Guildhall'?6:4;
      const depth=detached?4:home&&rnd()<.28?4:3;
      const flat=k<300?horizontal:rnd()<.5;
      const w=flat?length:depth,h=flat?depth:length;
      const x=2+Math.floor(rnd()*(W-w-3)),z=2+Math.floor(rnd()*(H-h-3));
      const mx=x+(w>>1),mz=z+(h>>1);
      const dx=mx-aim%W,dz=mz-y(aim);
      let rank=Math.hypot(dx,dz);
      if(front) {
        const gap=frontage(p,mx,mz);
        rank=Math.abs(gap-5)*3+.16*rank;
        if(p.form==='Croft row'&&Math.sign(p.vertical?dx:dz)!==p.side) rank+=4;
      } else if(p.form==='Clustered yards') rank=Math.abs(rank-8);
      else if(yard&&!detached) rank=Math.abs(rank-(barn?8:5));
      if(!home&&!barn&&roads.length) {
        // Existing lanes attract workshops. Route endpoints remain accessible.
        rank*=.65;
        if(roads.some(g=>Math.hypot(g.tile%W-mx,y(g.tile)-mz)<12)) rank-=3;
      }
      rank+=rnd()*3;
      if(rank>=score) continue;
      let ok=true;
      for(let j=z-1;j<=z+h&&ok;j++) for(let i=x-1;i<=x+w;i++) {
        const t=at(i,j);
        if(busy[t]||i>=x&&i<x+w&&j>=z&&j<z+h&&(forbid[t]||front&&frontage(p,i,j)<=1)) {ok=false;break;}
      }
      if(!ok) continue;
      const doors=[at(mx,z-1),at(mx,z+h),at(x-1,mz),at(x+w,mz)];
      const target=yard&&detached?yard[1]:aim;
      const distance=t=>front?frontage(p,t%W,y(t)):Math.hypot(t%W-target%W,y(t)-y(target));
      const door=doors.filter(i=>!p.blocks.some(b=>b.door===i)).sort((a,b)=>distance(a)-distance(b))[0];
      if(door==null) continue;
      best={id:p.site+'-plot-'+index,kind,material:p.material,x,y:z,w,h,door,built:year,
        occupied:true,house,condition:100};
      if(detached) best.longhouse=true;
      score=rank;
    }
    if(best) p.blocks.push(best);
    return best||null;
  }

  // A failed layout repeats its probes at the same block count.
  // Paths can only add obstacles between builds. Recompute on a fresh load.
  const fullPlots=new WeakMap();
  function place(p,house,year,kind='Home') {
    const attempt=p.blocks.length+'-'+kind;
    if(fullPlots.get(p)?.has(attempt)) return null;
    const b=p.form?parcel(p,house,year,kind):legacyPlot(p,house,year,kind);
    if(!b) {
      if(!fullPlots.has(p)) fullPlots.set(p,new Set());
      fullPlots.get(p).add(attempt);
    }
    return b;
  }
  function legacyPlot(p,house,year,kind) {
    // Keep the original placement algorithm for old saves.
    const index=p.blocks.length, rnd=random(p.seed+index*193);
    const hub=p.blocks[0].door;
    const blocked=new Set(p.blocks.flatMap(b=>[...footprint(b),b.door]));
    for(const g of p.gardens||[]) for(const i of footprint(g)) blocked.add(i);
    for(const r of Object.values(p.ways)) {blocked.add(r.a);blocked.add(r.b);}
    // Each household tries sites around the store. Reserve a walkable margin.
    for(let k=0;k<800;k++) {
      const angle=2*Math.PI*(index*.381966+rnd()*.095+k*.31);
      const dist=10+rnd()*6+Math.min(k*.22,10);
      const cx=Math.round(hub%W+Math.cos(angle)*dist*1.43);
      const cy=Math.round(y(hub)+Math.sin(angle)*dist*.86);
      const w=kind==='Home'?4+Math.floor(rnd()*2):3,h=kind==='Home'?3+Math.floor(rnd()*2):3;
      const x=cx-2,top=cy-1;
      if(x<3||top<3||x+w>W-3||top+h>H-3) continue;
      if(footprint({x:x-2,y:top-2,w:w+4,h:h+4}).some(i=>blocked.has(i))) continue;
      const door=Math.abs(Math.cos(angle))>Math.abs(Math.sin(angle))?
        at(cx>hub%W?x-1:x+w,cy):at(cx,cy>y(hub)?top-1:top+h);
      const home={id:p.site+'-home-'+index,kind,material:p.blocks[0].material,x,y:top,w,h,
        door,built:year,occupied:true,house,condition:100};
      p.blocks.push(home);
      return home;
    }
    return null;
  }

  function build(land,s,siteId,people) {
    const site=land.sites.find(a=>a.id===siteId);
    const houses=[...new Set(people.map(a=>a.house))];
    const p=s.villages[siteId]??=make(land,site,s.year,houses.length);
    const old=p.blocks.filter(b=>b.kind==='Home');
    const fresh=!old.length;
    for(const b of p.blocks) {
      b.occupied=false;
      if(['Storehouse','Barn','Granary'].includes(b.kind)) b.occupied=true;
    }
    for(const house of houses) {
      const home=old.shift()||place(p,house,s.year);
      if(!home) throw new Error('No free building plot at '+p.site);
      if(home.built<s.year) {
        (home.previous??=[]).push({house:home.house,until:home.vacant});
        home.repaired=s.year;
      }
      home.house=house;home.occupied=true;
    }
    if(fresh&&p.yards&&land.data.food[site.cell]>=45&&houses.length>=3) {
      const barn=place(p,null,s.year,'Barn');
      if(barn) barn.holding=p.blocks[0].id;
    }
    for(const b of p.blocks) if(b.occupied) {b.condition=100;delete b.vacant;}
    return p;
  }

  // Lay out gardens around the founding paths. Later traffic respects their fences.
  function gardens(p,year) {
    const rnd=random(p.seed^0xa42136);
    const busy=new Set(p.blocks.flatMap(b=>[...footprint(b),b.door]));
    for(const r of Object.values(p.ways)) {busy.add(r.a);busy.add(r.b);}
    p.gardens=[];
    if(p.form) {
      busy.add(p.focus);
      if(p.green) for(const i of footprint(p.green)) busy.add(i);
      for(const b of p.blocks.filter(b=>b.kind==='Home')) {
        const dx=b.door%W<b.x?1:b.door%W>=b.x+b.w?-1:0;
        const dz=y(b.door)<b.y?1:y(b.door)>=b.y+b.h?-1:0;
        for(let l=8+Math.floor(rnd()*4);l>=2;l--) {
          const x=dx>0?b.x+b.w+1:dx<0?b.x-l-1:b.x;
          const z=dz>0?b.y+b.h+1:dz<0?b.y-l-1:b.y;
          const w=dx?l:b.w,h=dz?l:b.h;
          if(x<2||z<2||x+w>W-2||z+h>H-2||
             footprint({x:x-1,y:z-1,w:w+2,h:h+2}).some(i=>busy.has(i))) continue;
          const g={x,y:z,w,h,built:year,holding:b.id};
          p.gardens.push(g);
          for(const i of footprint(g)) busy.add(i);
          break;
        }
      }
      return;
    }
    for(let k=0;k<80&&p.gardens.length<p.blocks.length-1;k++) {
      const x=4+Math.floor(rnd()*59), top=3+Math.floor(rnd()*26);
      const g={x,y:top,w:5,h:4,built:year};
      if(footprint({x:x-2,y:top-2,w:9,h:8}).some(i=>busy.has(i))) continue;
      p.gardens.push(g);
      for(const i of footprint(g)) busy.add(i);
    }
  }
  const edge=(a,b)=>Math.min(a,b)*N+Math.max(a,b);
  function pathTree(p) {
    const rnd=random(p.seed);
    const ground=Float32Array.from({length:N},()=>1+rnd()*.55);
    if(p.form) for(let i=0;i<N;i++) {
      const d=frontage(p,i%W,y(i));
      if(d==null) break;
      if(d===(p.green?1:0)) ground[i]*=.26;
      if(p.green&&d<=0) ground[i]*=3;
    }
    for(const b of p.blocks) for(const i of footprint(b)) ground[i]=0;
    for(const g of p.gardens||[]) for(const i of footprint(g)) ground[i]=0;
    const heap=new Heap(),prev=new Int16Array(N).fill(-1),dist=new Float64Array(N).fill(Infinity);
    const start=p.focus??p.blocks[0].door;
    const stops=p.form?new Set([...p.blocks.map(b=>b.door),...p.exits.map(g=>g.tile)]):null;
    heap.push(start,0);dist[start]=0;
    while(heap.queue.length) {
      const {i,key}=heap.pop();
      if(dist[i]!==key) continue;
      // Each reached door or gate adds a branch to the shared network.
      // Subsequent paths can join anywhere on that branch.
      if(stops?.delete(i)&&key>0) {
        for(let j=i;dist[j]>0;j=prev[j]) {dist[j]=0;heap.push(j,0);}
        if(!stops.size) break;
        continue;
      }
      for(const off of steps) {
        const j=i+off;
        if(!ground[j]||Math.abs(i%W-j%W)>1) continue;
        const diagonal=Math.abs(off)>1&&Math.abs(off)!==W;
        if(diagonal&&(!ground[i+Math.sign(j%W-i%W)]||!ground[i+Math.sign(off)*W])) continue;
        const worn=p.ways[edge(i,j)];
        const cost=key+(diagonal?1.414:1)*ground[j]*(worn ? .76-.35*worn.wear/100 : 1);
        if(cost>=dist[j]) continue;
        dist[j]=cost;prev[j]=i;heap.push(j,cost);
      }
    }
    return prev;
  }
  function use(p,prev,i,amount,year,end=p.focus??p.blocks[0].door) {
    let remaining=N;
    while(i!==end) {
      const j=prev[i];
      if(!Number.isInteger(j)||j<0||j>=N||--remaining<0) throw new Error('Blocked access in '+p.site);
      const r=p.ways[edge(i,j)]??={a:i,b:j,first:year,total:0,wear:0};
      r.last=year;r.total+=amount;
      r.wear=Math.min(100,r.wear+Math.ceil(amount/140));
      i=j;
    }
  }
  function journey(p,tree,from,to,n,year) {
    const ancestors=new Set();
    for(let i=from;i>=0;i=tree[i]) ancestors.add(i);
    let join=to;
    while(join>=0&&!ancestors.has(join)) join=tree[join];
    if(join<0) throw new Error('Disconnected lane at '+p.site);
    use(p,tree,from,n,year,join);
    use(p,tree,to,n,year,join);
  }

  const plans=p=>[p,...(p.wards||[])];
  const blocks=p=>p.wards?.length?plans(p).flatMap(d=>d.blocks):p.blocks;
  function district(land,p,site,cell,year,farm=false) {
    const id=p.site+'-ward-'+cell;
    const d=make(land,{...site,id,cell},year,farm?3:0);
    const dx=cell%land.width-p.cell%land.width,dy=yCell(cell)-yCell(p.cell);
    function yCell(i) {return Math.floor(i/land.width);}
    d.name=(Math.abs(dx)>=Math.abs(dy)?dx>0?'East':'West':dy>0?'South':'North')+' ward '+((p.wards?.length||0)+1);
    if(farm) {
      d.name=d.name.replace('ward','hamlet');
      d.farmPlots??=4;
      d.outlying=true;
    }
    d.parent=p.site;
    p.exits.push({kind:'District',cell,tile:exit(p,cell),label:d.name,to:id});
    d.exits.push({kind:'District',cell:p.cell,tile:exit(d,p.cell),label:'Old centre',to:p.site});
    (p.wards??=[]).push(d);
    return d;
  }

  function local(p,s,people,traffic,lanesOnly=false,workers=people) {
    for(const b of p.blocks) {
      b.occupied=b.public?!!b.active:b.trade?workers.some(q=>q.job===b.trade):
        b.holding?people.some(q=>q.house===p.blocks.find(a=>a.id===b.holding)?.house):
        people.some(q=>b.kind==='Storehouse'||b.kind==='Granary'||q.house===b.house);
      if(!b.occupied) {
        if(b.vacant==null) {b.vacant=s.year;if(s.life) b.disused=b.condition;}
        b.condition=Math.max(0,(b.disused??100)-(s.year-b.vacant)*(b.material==='Stone'?3:6));
      } else if(s.life) {delete b.vacant;delete b.disused;}
    }
    if(people.length||traffic.size) {
      // Long runs freeze the preferred paths between building changes. Persist
      // the tree so that resuming a save never chooses different footpaths.
      let tree;
      if(s.life) {
        const layout=p.form?p.blocks.length+'/'+p.exits.length:p.blocks.length;
        if(p.layout!==layout||!p.paths) {
          p.paths=Array.from(pathTree(p));p.layout=layout;
        }
        tree=p.paths;
      } else tree=pathTree(p);
      for(const b of p.form?p.blocks:p.blocks.slice(1)) {
        const size=b.public?(b.active?b.visits:0):b.trade?workers.filter(q=>q.job===b.trade).length:
          b.kind==='Barn'||b.kind==='Granary'?(b.occupied?2:0):people.filter(q=>q.house===b.house).length;
        if(!size) continue;
        if(p.form&&b.kind==='Home') {
          for(const gate of p.exits) if(gate.kind==='Water'||gate.kind==='Fields')
            journey(p,tree,b.door,gate.tile,lanesOnly?1:size*(gate.kind==='Water'?180:95),s.year);
          use(p,tree,b.door,lanesOnly?1:size*40,s.year);
        } else use(p,tree,b.door,lanesOnly?1:size*360,s.year);
      }
      for(const gate of p.exits) {
        if(p.form&&(gate.kind==='Water'||gate.kind==='Fields')) continue;
        const trips=gate.kind==='Water'?people.length*180:gate.kind==='Fields'?people.length*95:traffic.get(gate.to);
        if(trips) use(p,tree,gate.tile,lanesOnly?1:trips,s.year);
      }
    }
    for(const r of Object.values(p.ways)) if(r.last<s.year) r.wear=Math.max(0,r.wear-5);
    if(!p.gardens||p.form&&!p.gardens.length&&p.blocks.some(b=>b.kind==='Home')&&!p.planted) {
      gardens(p,s.year);
      if(p.form&&p.blocks.some(b=>b.kind==='Home')) {p.planted=true;delete p.paths;}
    }
  }

  // Regional rights of way survive lost traffic. Passing parties can reopen a trace.
  const key=r=>r.from+'~'+r.to;
  function minutes(s,r) {
    const road=s.roads[key(r)];
    return road?Math.round(r.minutes*(.96-.28*road.wear/100)):r.minutes;
  }
  function yearEnd(land,s,freight=null,lanesOnly=false) {
    const active=new Set(s.towns.filter(t=>!t.closed).map(t=>t.site));
    const traffic=new Map(Object.keys(s.villages).map(id=>[id,new Map()]));
    for(const r of land.routes) {
      const k=key(r), a=s.villages[r.from], b=s.villages[r.to];
      const journeys=s.events.filter(e=>e.year===s.year&&e.destination&&
        ((e.site===r.from&&e.destination===r.to)||(e.site===r.to&&e.destination===r.from)));
      let trips=0;
      for(const e of journeys) {
        const group=s.events.find(f=>f.kind==='found'&&f.year===s.year&&f.site===e.destination&&f.band===e.band);
        trips+=group.people.length;
      }
      // Direct neighbors make recurring visits. Count person passages, both directions.
      if(freight) trips+=freight[k]||0;
      else if(active.has(r.from)&&active.has(r.to)) {
        const count=id=>s.people.filter(p=>p.site===id&&!p.died&&!p.left&&s.year-p.born>=15).length;
        const adults=Math.min(count(r.from),count(r.to));
        trips+=Math.floor(adults*600/minutes(s,r))*2;
      }
      if(!trips) {
        if(s.roads[k]) s.roads[k].wear=Math.max(0,s.roads[k].wear-4);
        continue;
      }
      const road=s.roads[k]??={from:r.from,to:r.to,first:s.year,total:0,wear:0};
      const wasRoad=road.wear>=55;
      road.last=s.year;road.total+=trips;road.wear=Math.min(100,road.wear+Math.ceil(trips*.7));
      if(!wasRoad&&road.wear>=55) (road.improved??=[]).push(s.year);
      for(const p of [a,b]) if(p) {
        const to=p===a?r.to:r.from;
        traffic.get(p.site).set(to,trips);
        if(!p.exits.some(e=>e.to===to)) {
          const cell=p===a?r.path[1]:r.path.at(-2);
          p.exits.push({kind:'Road',cell,tile:exit(p,cell),to});
        }
      }
    }
    for(const p of Object.values(s.villages)) {
      const people=s.people.filter(q=>!q.died&&!q.left&&q.site===p.site);
      if(!p.wards?.length) local(p,s,people,traffic.get(p.site),lanesOnly);
      else {
        const addresses=new Map();
        for(const d of plans(p)) for(const b of d.blocks) if(b.house) addresses.set(b.house,d.site);
        for(const d of p.wards) {
          const group=people.filter(q=>addresses.get(q.house)===d.site);
          const trips=group.length*160;
          traffic.get(p.site).set(d.site,trips);
          local(d,s,group,new Map([[p.site,trips]]),lanesOnly,people);
        }
        local(p,s,people.filter(q=>addresses.get(q.house)===p.site),traffic.get(p.site),lanesOnly,people);
      }
    }
  }
  return {build,place,yearEnd,minutes,key,footprint,random,plans,blocks,district};
})();
if(typeof module!=='undefined') module.exports=Village;
