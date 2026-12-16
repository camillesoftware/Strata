// All distances in km, elevations in metres, geographic angles in degrees.
// No renderer state or mutable random sequence is used by a geographic query.
const Planet = (() => {
  'use strict';
  const VERSION = 1, R = 6371, rad = Math.PI / 180;
  const widths = [2 * Math.PI * R, 3600, 400];
  const rocks = ['Basalt', 'Granite', 'Gneiss', 'Sandstone', 'Limestone', 'Shale', 'Schist', 'Andesite'];
  const settings = ['Ocean floor', 'Continental shelf', 'Stable interior', 'Fold belt',
    'Ancient range', 'Rift valley', 'Volcanic arc', 'Deep trench', 'Ocean ridge', 'Sedimentary basin', 'Fault zone'];
  const margins = ['Interior', 'Convergent', 'Divergent', 'Transform'];
  const clamp = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x));
  const mix = (a,b,t) => a + (b-a)*t;
  const smooth = t => t*t*(3-2*t);
  const wrap = lon => ((lon+180)%360+360)%360-180;

  function random(seed) {
    let s = seed >>> 0;
    return () => {
      s = (s + 0x6d2b79f5) | 0;
      let v = Math.imul(s ^ s >>> 15, s | 1);
      v ^= v + Math.imul(v ^ v >>> 7, v | 61);
      return ((v ^ v >>> 14) >>> 0) / 4294967296;
    };
  }

  function gradient(h,x,y,z) {
    h &= 15;
    const a = h < 8 ? x : y, b = h < 4 ? y : (h===12 || h===14 ? x : z);
    return ((h&1) ? -a : a) + ((h&2) ? -b : b);
  }

  function noiseField(rand) {
    const p = new Uint16Array(4096);
    for (let i=0; i<2048; i++) {
      const j = Math.floor(rand()*(i+1));
      p[i]=p[j]; p[j]=i;
    }
    p.copyWithin(2048,0,2048);
    return (a,b,c,f) => {
      const x=a*f+117.63,y=b*f+75.23,z=c*f+12.97;
      const ix=Math.floor(x), iy=Math.floor(y), iz=Math.floor(z);
      const u=x-ix, v=y-iy, w=z-iz;
      const U=smooth(u),V=smooth(v),W=smooth(w);
      const l=p[ix&2047]+(iy&2047), r=p[(ix&2047)+1]+(iy&2047);
      const A=p[l]+(iz&2047),B=p[r]+(iz&2047),C=p[l+1]+(iz&2047),D=p[r+1]+(iz&2047);
      return mix(
        mix(mix(gradient(p[A],u,v,w),gradient(p[B],u-1,v,w),U),
            mix(gradient(p[C],u,v-1,w),gradient(p[D],u-1,v-1,w),U),V),
        mix(mix(gradient(p[A+1],u,v,w-1),gradient(p[B+1],u-1,v,w-1),U),
            mix(gradient(p[C+1],u,v-1,w-1),gradient(p[D+1],u-1,v-1,w-1),U),V),W);
    };
  }

  function unit(rand) {
    const z=rand()*2-1, r=Math.sqrt(1-z*z), a=rand()*2*Math.PI;
    return {x:r*Math.cos(a),y:r*Math.sin(a),z};
  }

  function centers(rand, count) {
    const list=[];
    for(let i=0;i<count;i++) {
      let best, score=-Infinity;
      for(let j=0;j<16;j++) {
        const p=unit(rand);
        let gap=2;
        for(const q of list) gap=Math.min(gap,1-p.x*q.x-p.y*q.y-p.z*q.z);
        if(gap>score) {score=gap; best=p;}
      }
      list.push({...best,id:i,spin:unit(rand),bias:rand()*.08});
    }
    return list;
  }

  // Signed closing speed is derived once per pair from the two rotation axes.
  function plateSet(rand, count) {
    const plates=centers(rand,count);
    for(const a of plates) {
      a.contacts=plates.map(b=>{
        if(a===b) return null;
        const dx=b.x-a.x,dy=b.y-a.y,dz=b.z-a.z, d=Math.hypot(dx,dy,dz);
        const speed=((a.spin.x-b.spin.x)*(a.y*b.z-a.z*b.y)
          +(a.spin.y-b.spin.y)*(a.z*b.x-a.x*b.z)
          +(a.spin.z-b.spin.z)*(a.x*b.y-a.y*b.x))/d;
        return {d,type:speed>.23?1:speed<-.23?2:3, strength:clamp(Math.abs(speed),.48,1.3)};
      });
    }
    return plates;
  }

  function boundary(plates,x,y,z,ancient=false) {
    let a,b,first=-Infinity,second=-Infinity;
    for(let i=0;i<plates.length;i++) {
      const p=plates[i], v=p.x*x+p.y*y+p.z*z+p.bias;
      if(v>first) {second=first;b=a;first=v;a=p;}
      else if(v>second) {second=v;b=p;}
    }
    // Near a triple junction the runner-up can change abruptly. Evaluate all
    // nearby pairs and let their influence taper even on the third plate.
    let fold=0, rift=0, fault=0, arc=0;
    for(let i=0;i<plates.length;i++) {
      const p=plates[i], u=first-(p.x*x+p.y*y+p.z*z+p.bias);
      if(u>.25) continue;
      for(let j=i+1;j<plates.length;j++) {
        const pair=p.contacts[j];
        if(ancient && pair.type!==1) continue;
        const q=plates[j], v=first-(q.x*x+q.y*y+q.z*z+q.bias);
        const d=Math.max(u,v)/pair.d;
        if(d>.125) continue;
        if(pair.type===1) {
          fold=Math.max(fold,clamp(1-d/.125)**2*(ancient?1:pair.strength));
          const offset=(v-u)/pair.d;
          arc=Math.max(arc,clamp(1-Math.abs(offset-.039)/.035)**2*clamp(1-u/(pair.d*.045)));
        } else if(pair.type===2) rift=Math.max(rift,clamp(1-d/.049)**2);
        else fault=Math.max(fault,clamp(1-d/.027));
      }
    }
    const pair=a.contacts[b.id];
    return {plate:a.id,dist:(first-second)/pair.d,type:pair.type,fold,rift,fault,arc};
  }

  function create(seed) {
    const rand=random(seed), noise=noiseField(rand);
    const cores=centers(rand,5+Math.floor(rand()*4));
    const names=['Veyra','Oranth','Caelis','Tirren','Nymara','Aster','Edrin','Solmere','Thalen','Ivara','Orris','Kestra'];
    const naming=random(seed ^ 0x84efac17);
    for(const c of cores) {
      c.name=names.splice(Math.floor(naming()*names.length),1)[0];
      c.lat=Math.asin(c.z)/rad; c.lon=Math.atan2(c.y,c.x)/rad;
      c.size=.84+.36*rand();
    }
    const plates=plateSet(rand,10+Math.floor(rand()*7)), ancient=plateSet(rand,12);

    // Warped distances break up the cratons and leave smaller coastal islands.
    function crust(x,y,z) {
      const dx=.34*noise(x,y,z,3.4)+.13*noise(x,y,z,8.2);
      const dy=.34*noise(y,z,x,3.4)+.13*noise(y,z,x,8.2);
      const dz=.34*noise(z,x,y,3.4)+.13*noise(z,x,y,8.2);
      let best=Infinity, core;
      for(const c of cores) {
        const a=x+dx-c.x,b=y+dy-c.y,d=z+dz-c.z;
        const stretch=a*c.spin.x+b*c.spin.y+d*c.spin.z;
        const value=(a*a+b*b+d*d+stretch*stretch*1.65)/(c.size*c.size);
        if(value<best) {best=value;core=c.id;}
      }
      const coast=.24*noise(x,y,z,5.3)+.11*noise(x,y,z,12.1)+.06*noise(x,y,z,25)
        +.032*noise(x,y,z,53)+.017*noise(x,y,z,110)+.009*noise(x,y,z,225);
      return {core, field:coast-Math.sqrt(best),dx,dy,dz};
    }

    // Equal-area calibration, independent of the map projection and viewport.
    const samples=[];
    for(let i=0;i<8192;i++) {
      const z=(i+.5)/4096-1, r=Math.sqrt(1-z*z), a=i*2.399963229728653;
      samples.push(crust(r*Math.cos(a),r*Math.sin(a),z).field);
    }
    // Low lying crust may be submerged after relief is applied. Aim for ~30% dry land.
    const shore=samples.sort((a,b)=>a-b)[Math.floor(.67*samples.length)];

    function sample(lat,lon,subsurface=false) {
      const l=wrap(lon)*rad,t=clamp(lat,-90,90)*rad;
      const r=Math.abs(lat)>=90?0:Math.cos(t), x=r*Math.cos(l), y=r*Math.sin(l), z=Math.sin(t);
      const c=crust(x,y,z);
      const X=x+c.dx*.52+.04*noise(x,y,z,19),Y=y+c.dy*.52+.04*noise(y,z,x,19),Z=z+c.dz*.52+.04*noise(z,x,y,19);
      const edge=boundary(plates,X,Y,Z), remnant=boundary(ancient,X,Y,Z,true).fold;
      const {fold,rift,fault,arc}=edge, land=c.field-shore;
      const shelf=smooth(clamp((land+.15)/.16));
      const broad=noise(y,x,z,7.6), beds=noise(z,y,x,15.3)+noise(x,z,y,38)*.54;
      const basin=clamp(.46-broad*1.6-.45*beds-remnant-fold);
      let grain=0, ridge=0, amp=1;
      for(let f=18;f<24576;f*=2.07) {
        const n=noise(x,y,z,f);
        grain+=amp*n;
        ridge+=amp*(.32-Math.abs(n));
        amp*=.62;
      }
      const mass=fold*3600+remnant*1850+fault*460;
      const uplift=mass*clamp(.72+ridge*1.38+grain*.21,.05,1.85);
      const volcano=arc*clamp(.45+noise(x,z,y,58)*2.6+grain*.8)*4900;
      const elevation=mix(-4450+grain*880+rift*2250-fold*3400,
        65+Math.min(land,.36)*1770+broad*440+grain*(510-305*basin)
        +uplift-rift*790-basin*150,shelf)+volcano;
      // Taper the highest peaks where uplift and a volcanic arc overlap.
      const height=Math.round(elevation>6000?6000+2900*Math.tanh((elevation-6000)/2900):elevation);
      const setting=volcano>670?6:shelf<.45||height< -250?(fold>.32?7:rift>.22?8:0):
        fold>.2?3:rift>.14?5:fault>.48?10:remnant>.14?4:height<=0?1:basin>.54?9:2;

      // Exposed bedrock. Deformation strips cover, while low basins retain beds.
      const local=noise(x,z,y,94)+.57*noise(y,x,z,210)+.29*noise(z,x,y,480)+.15*noise(x,y,z,975);
      const banding=Math.sin(49*beds+2.8*local+grain)*clamp(mass/1300);
      const cover=basin*1450+340+beds*630+grain*120-mass*.81-rift*310+local*293+105*banding;
      const intrusion=local+.48*grain+arc;
      const base=intrusion>.55?1:mass>980 ? (beds+banding*.18+local*.29>0?6:2) : broad+.28*local>.08?1:2;
      const rock=setting===6?7:shelf<.45||rift>.51+.23*local?0:cover<=0?base:
        cover<380?3:cover<865?4:cover<1180?5:3;
      const point={height,rock,setting,plate:edge.plate,core:c.core,
        margin:edge.dist<.042?edge.type:0, ancient:remnant>.14};
      if(subsurface) {
        const sediment=rock>=3 && rock<=5;
        point.cover=sediment?Math.max(1,Math.round(cover)):0;
        point.basement=sediment?base:rock;
        point.intrusion=intrusion;
        point.prospect=noise(z,x,y,420)+.62*noise(x,y,z,1290)+.34*noise(y,z,x,2600);
        point.fractures=clamp(.6*fold+.6*rift+fault+.35*remnant+.55*arc);
      }
      return point;
    }

    // Offer reproducible examples for comparing the same pipeline across this world.
    function sites() {
      const result=new Map();
      const search=random(seed ^ 0xc8ef37d);
      for(let i=0;i<9000 && result.size<settings.length;i++) {
        const p=unit(search), lat=Math.asin(p.z)/rad, lon=Math.atan2(p.y,p.x)/rad;
        const {setting,height}=sample(lat,lon);
        if(result.has(setting) || (height<=0 && ![0,1,7,8].includes(setting))) continue;
        result.set(setting,{lat,lon});
      }
      return result;
    }
    return {seed:seed>>>0,version:VERSION,cores,plateCount:plates.length,sample,sites};
  }

  // Local views use azimuthal equidistant coordinates. u,v are fractions of the frame.
  function project(level,center,u,v) {
    if(!level) return {lon:wrap(360*u-180),lat:90-180*v};
    const x=(u-.5)*widths[level]/R, y=(.5-v)*widths[level]/(2*R);
    const a=Math.sqrt(x*x+y*y);
    if(!a) return {...center};
    const t=center.lat*rad, s=Math.sin(t), c=Math.cos(t), h=Math.sin(a)/a, k=Math.cos(a);
    return {lat:Math.asin(clamp(k*s+y*h*c,-1,1))/rad,lon:wrap(center.lon+Math.atan2(x*h,c*k-y*h*s)/rad)};
  }

  function position(level,center,point) {
    const lon=wrap(point.lon-center.lon)*rad;
    if(!level) return {u:point.lon/360+.5,v:.5-point.lat/180};
    const t=center.lat*rad, lat=point.lat*rad;
    const east=Math.cos(lat)*Math.sin(lon);
    const north=Math.cos(t)*Math.sin(lat)-Math.sin(t)*Math.cos(lat)*Math.cos(lon);
    const dot=Math.sin(t)*Math.sin(lat)+Math.cos(t)*Math.cos(lat)*Math.cos(lon);
    const a=Math.acos(clamp(dot,-1,1));
    const factor=(a?a/Math.sin(a):1)*R/widths[level];
    return {u:.5+east*factor,v:.5-north*factor*2};
  }

  function* rows(world,level,center,width) {
    if(!Number.isInteger(width) || width<2 || width%2) throw new Error('Width must be positive and even');
    const height=width/2, size=width*height;
    const data={height:new Int16Array(size)};
    for(const name of ['rock','setting','plate','core','margin','ancient']) data[name]=new Uint8Array(size);
    let min=Infinity,max=-Infinity,land=0,total=0;
    for(let j=0,i=0;j<height;j++) {
      const weight=level?1:Math.sin(Math.PI*(j+.5)/height);
      for(let a=0;a<width;a++,i++) {
        const point=project(level,center,(a+.5)/width,(j+.5)/height);
        const p=world.sample(point.lat,point.lon);
        data.height[i]=p.height;data.rock[i]=p.rock;data.plate[i]=p.plate;data.setting[i]=p.setting;
        data.core[i]=p.core;data.margin[i]=p.margin;data.ancient[i]=p.ancient;
        min=Math.min(min,p.height);max=Math.max(max,p.height);
        const radius=level?Math.hypot(a+.5-width/2,j+.5-height/2)*widths[level]/(width*R):0;
        const area=radius?Math.sin(radius)/radius:weight;
        if(p.height>0) land+=area;
        total+=area;
      }
      if(j%16===15) yield (j+1)/height;
    }
    return {width,rows:height,level,center,data,min,max,land:land/total};
  }

  function grid(...args) {
    const it=rows(...args);
    let step;
    do { step=it.next(); } while(!step.done);
    return step.value;
  }

  function serialize(world,frame) {
    return JSON.stringify({seed:world.seed,version:VERSION,cores:world.cores.map(c=>c.name),
      rocks,settings,margins,widthKm:widths[frame.level],radiusKm:R,
      projection:frame.level?'azimuthal equidistant':'equirectangular',
      layout:'row-major from NW, pixel centers, height in metres, zero-based IDs',
      ...frame},(_,v)=>ArrayBuffer.isView(v)?Array.from(v):v);
  }
  return {create,grid,rows,project,position,serialize,rocks,settings,margins,widths,VERSION};
})();
if(typeof module!=='undefined') module.exports=Planet;
