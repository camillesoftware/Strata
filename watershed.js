'use strict';
// Physical simulations run in a fixed local projection with an upstream buffer.
// Integer flow units are thousands of cubic metres per year (one mm per km²).
const Watershed = (() => {
  const geo=typeof module==='undefined'?Planet:require('./planet.js');
  const width=400, rows=200, pad=64, W=width+pad*2, H=rows+pad*2;
  const offsets=[-W,-1,1,W,-W-1,-W+1,W-1,W+1];
  const clamp=(x,min=0,max=1)=>Math.max(min,Math.min(max,x));
  const cell=(center,x,y)=>geo.project(2,center,(x-pad+.5)/width,(y-pad+.5)/rows);

  class Heap {
    constructor() {this.queue=[];}
    push(i,key) {
      const a=this.queue;
      let j=a.length;
      while(j>0) {
        const p=(j-1)>>1;
        if(a[p].key<=key) break;
        a[j]=a[p];j=p;
      }
      a[j]={i,key};
    }
    pop() {
      const a=this.queue, root=a[0], end=a.pop();
      if(a.length) {
        let j=0;
        while(2*j+1<a.length) {
          let child=2*j+1;
          if(child+1<a.length && a[child+1].key<a[child].key) child++;
          if(a[child].key>=end.key) break;
          a[j]=a[child];j=child;
        }
        a[j]=end;
      }
      return root;
    }
  }

  // Rain follows a prevailing wind. Spin up the moisture and rain shadow
  // outside the catchment, then carry both along each kilometre of the sweep.
  function climate(world,center,d) {
    const lat=Math.abs(center.lat), direction=lat>27 && lat<65?1:-1;
    for(let y=0;y<H;y++) {
      let humidity=.48, barrier=0, prev=0;
      for(let n=-1200;n<W;n+=n<0?20:1) {
        const x=direction===1?n:W-1-n, i=y*W+x;
        const region=cell(center,x,y);
        const elev=n<0?world.sample(region.lat,region.lon).height:d.height[i];
        const step=n<0?20:1;
        const z=Math.max(elev,0);
        humidity+=((elev<=0?1:.24)-humidity)*(1-Math.exp(-step/(elev<=0?60:540)));
        barrier=Math.max(z,barrier*Math.exp(-step/240));
        const rise=Math.max(0,z-prev);
        humidity*=Math.exp(-rise/7800);
        prev=z;
        if(n<0) continue;
        const a=Math.abs(region.lat);
        const heat=28-57*Math.sin(a*Math.PI/180)**2*.88-.0058*z;
        const season=2+Math.sin(a*Math.PI/180)*(22-10*humidity);
        const belt=1+.65*Math.exp(-(a*a)/200)-.53*Math.exp(-((a-27)**2)/86);
        const rain=(280+humidity*1430)*belt*clamp(1.22-a/114,.32,1)*
          Math.exp((z-barrier)/1350)*(1+Math.min(1.5,rise/80));
        d.temp[i]=Math.round(heat*10);
        d.range[i]=Math.round(season*10);
        d.rain[i]=Math.round(rain);
        const retention=[.29,.14,.13,.34,.42,.1,.18,.27][d.rock[i]];
        d.runoff[i]=elev<=0?0:Math.round(rain*clamp(.88-retention-.017*Math.max(0,heat)-130/rain,.04,.85));
      }
    }
  }

  // Flood from the coast and open buffer edges. A cell drains to an earlier
  // cell in the queue, even across a flat lake. Reverse order accumulates flow.
  function drain(height,runoff) {
    const n=height.length, heap=new Heap(), seen=new Uint8Array(n);
    const order=new Int32Array(n), down=new Int32Array(n).fill(-1);
    const surface=new Int16Array(n), flow=new Float64Array(runoff);
    let count=0;
    for(let i=0;i<n;i++) {
      if(height[i]<=0 || i<W || i>=n-W || i%W===0 || i%W===W-1) {
        seen[i]=1;
        surface[i]=Math.max(0,height[i]);
        heap.push(i,surface[i]);
      }
    }
    while(heap.queue.length) {
      const {i,key}=heap.pop();
      order[count++]=i;
      for(const delta of offsets) {
        const j=i+delta;
        if(j<0 || j>=n || seen[j] || Math.abs(j%W-i%W)>1) continue;
        seen[j]=1;
        down[j]=i;
        surface[j]=Math.max(key,height[j]);
        heap.push(j,surface[j]);
      }
    }
    for(let k=count-1;k>=0;k--) {
      const i=order[k];
      if(down[i]===-1) continue;
      let grade=0;
      for(let m=0;m<8;m++) {
        const j=i+offsets[m], slope=(surface[i]-surface[j])*(m<4?1:.7071);
        if(slope>grade) {grade=slope;down[i]=j;}
      }
      flow[down[i]]+=flow[i];
    }
    return {down,flow,surface,order};
  }

  function breach(d) {
    // Cut a limited outlet through low divides before filling deeper basins.
    const {down,order}=drain(d.height,d.runoff);
    const floor=d.height.slice();
    for(let k=order.length-1;k>=0;k--) {
      const i=order[k],j=down[i];
      if(j<0 || d.height[j]<=floor[i]) continue;
      const budget=Math.floor(24+d.height[j]*.042);
      floor[j]=Math.min(floor[j],Math.max(floor[i],d.height[j]-budget));
    }
    for(let i=0;i<floor.length;i++) {
      d.cut[i]=d.height[i]-floor[i];
      d.height[i]=floor[i];
    }
  }

  function erode(d) {
    const {down,flow,surface,order}=drain(d.height,d.runoff);
    const load=new Float64Array(order.length);
    for(let k=order.length-1;k>=0;k--) {
      const i=order[k], j=down[i];
      if(j<0) continue;
      const fall=surface[i]-surface[j];
      const soft=[.54,.38,.39,.83,.72,1,.48,.51][d.rock[i]];
      const cut=Math.min(d.height[i]-1,Math.floor(soft*Math.min(56,fall*.6)*Math.log1p(flow[i]/1400)*.42));
      const deposit=Math.floor(Math.min(16,load[i]*(fall<3?.46:.025),Math.max(0,surface[i]-d.height[i])+2));
      d.cut[i]+=cut;
      d.height[i]-=cut;
      d.silt[i]=deposit;
      load[j]+=load[i]+cut-deposit;
    }
    for(let i=0;i<order.length;i++) d.height[i]+=d.silt[i];
  }

  function simulate(world,center) {
    const n=W*H, d={};
    for(const field of ['height','rain','temp','range','runoff','cover','cut']) d[field]=new Int16Array(n);
    for(const field of ['rock','setting','basement','fracture','intrusion','prospect','silt']) d[field]=new Uint8Array(n);
    for(let y=0,i=0;y<H;y++) for(let x=0;x<W;x++,i++) {
      const pt=cell(center,x,y), p=world.sample(pt.lat,pt.lon,true);
      for(const field of ['height','rock','setting','basement','cover']) d[field][i]=p[field];
      d.fracture[i]=Math.round(p.fractures*100);
      d.intrusion[i]=Math.round(clamp(.5+p.intrusion*.6)*100);
      d.prospect[i]=Math.round(clamp(.5+p.prospect*.58)*100);
    }
    climate(world,center,d);
    breach(d);
    erode(d);
    const {down,flow,surface}=drain(d.height,d.runoff);
    // Preserve cross-boundary flux rather than restarting rivers at the crop.
    const result={};
    for(const field of Object.keys(d)) result[field]=new d[field].constructor(width*rows);
    for(const field of ['surface','flow','inflow','down']) result[field]=new Int32Array(width*rows);
    const inside=i=>i>=0 && i%W>=pad && i%W<pad+width && i>=pad*W && i<(H-pad)*W;
    const index=i=>((i/W|0)-pad)*width+(i%W-pad);
    const fields=Object.keys(d);
    for(let i=0;i<n;i++) {
      const j=down[i];
      if(inside(i)) {
        const a=index(i);
        for(const field of fields) result[field][a]=d[field][i];
        result.surface[a]=surface[i];
        result.flow[a]=flow[i];
        result.down[a]=j<0?-1:inside(j)?index(j):-2;
      } else if(inside(j)) result.inflow[index(j)]+=flow[i];
    }
    return result;
  }
  return {simulate,width,rows,pad,Heap,clamp};
})();
if(typeof module!=='undefined') module.exports=Watershed;
