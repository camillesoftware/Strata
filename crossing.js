'use strict';
// Read-only queries against the prototype's immutable v1 survey.
const Crossing = (() => {
  const browser = typeof module === 'undefined';
  const P = browser ? Planet : require('./planet.js');
  const T = browser ? Territory : require('./territory.js');
  const {Heap} = browser ? Watershed : require('./watershed.js');
  const {neighbors} = browser ? Ecology : require('./ecology.js');

  // Compare exactly the same two coarse pixel footprints at both resolutions.
  // Only an edge-sharing pair across the middle joins their two halves.
  function samples(t) {
    const world = P.create(t.seed);
    const x = Math.min(719, Math.floor((t.center.lon+180)*2));
    const y = Math.max(0,Math.min(358, Math.round((90-t.center.lat)*2)-1));
    return [1,2].map(k => {
      const width = 720*k, heights = [];
      for(let row=0; row<2*k; row++) {
        for(let col=0; col<k; col++) {
          const p=P.project(0,null,(k*x+col+.5)/width,(k*y+row+.5)/(width/2));
          heights.push(world.sample(p.lat,p.lon).height);
        }
      }
      let linked=false;
      for(let i=0;i<k;i++) {
        if(heights[k*(k-1)+i]>0 && heights[k*k+i]>0) linked=true;
      }
      return {width,heights,linked};
    });
  }

  // A barrier along the sight line helps explain the display. Only exhausting
  // the walking graph establishes that no route exists within this survey.
  function obstruction(t,a,b) {
    const w=t.width;
    const x=a%w, y=Math.floor(a/w), dx=b%w-x, dy=Math.floor(b/w)-y;
    const length=Math.max(Math.abs(dx),Math.abs(dy));
    for(let k=1;k<length;k++) {
      const i=Math.round(y+dy*k/length)*w+Math.round(x+dx*k/length);
      if(!t.data.cost[i]) return i;
    }
    return null;
  }

  function walk(t,start,goal) {
    const n=t.width*t.rows, d=t.data;
    for(const i of [start,goal]) {
      if(!Number.isInteger(i)||i<0||i>=n) throw new RangeError('Select a cell inside the survey.');
      if(!d.cost[i]) return {state:'inaccessible',barrier:i};
    }
    const time=new Float64Array(n).fill(Infinity);
    const prev=new Int32Array(n).fill(-1), heap=new Heap();
    heap.push(start,0);
    time[start]=0;
    let reached=0;
    while(heap.queue.length) {
      const {i,key}=heap.pop();
      if(time[i]!==key) continue;
      reached++;
      if(i===goal) {
        const path=[];
        for(let p=i;p!==-1;p=prev[p]) path.push(p);
        return {state:'passable',minutes:key,path:path.reverse()};
      }
      for(const offset of neighbors) {
        const next=i+offset, cost=T.step(d,i,next);
        if(cost<=0 || key+cost>=time[next]) continue;
        time[next]=key+cost;
        prev[next]=i;
        heap.push(next,time[next]);
      }
    }
    return {state:'blocked',reached,barrier:obstruction(t,Math.min(start,goal),Math.max(start,goal))};
  }
  return {walk,samples};
})();
if(typeof module!=='undefined') module.exports=Crossing;
