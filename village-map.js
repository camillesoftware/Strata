'use strict';
const VillageMap=(()=>{
  const unit=20,W=72*unit,H=36*unit,labels=new WeakMap();
  const xy=i=>[(i%72+.5)*unit,(Math.floor(i/72)+.5)*unit];
  const clamp=(n,lo,hi)=>Math.min(hi,Math.max(lo,n));
  const area=a=>({x:a.x*unit,y:a.y*unit,w:a.w*unit,h:a.h*unit});
  const overlaps=(a,b,margin=0)=>a.x+a.w+margin>b.x&&b.x+b.w+margin>a.x&&a.y+a.h+margin>b.y&&b.y+b.h+margin>a.y;
  function hit(p,u,v) {
    const x=u*W,y=v*H;
    const label=labels.get(p)?.find(a=>a.id&&x>=a.x&&x<a.x+a.w&&y>=a.y&&y<a.y+a.h);
    if(label) return label.id;
    const b=p.blocks.find(b=>u*72>=b.x&&u*72<b.x+b.w&&v*36>=b.y&&v*36<b.y+b.h);
    if(b) return b.id;
    let best=17,result=null;
    for(const [id,r] of Object.entries(p.ways||{})) {
      const [a,b]=xy(r.a),[c,d]=xy(r.b);
      const distance=Math.hypot(x-(a+c)/2,y-(b+d)/2);
      if(distance<best) {best=distance;result=id;}
    }
    return result;
  }

  function paint(ctx,s,p,selected,preview=false) {
    const rnd=Village.random(p.seed);
    const randomAt=(o,salt)=>Village.random(p.seed^Math.imul(o.x+o.y*72+1,2654435761)^salt);
    const rect=(x,y,w,h,fill)=>{ctx.fillStyle=fill;ctx.fillRect(x,y,w,h);};
    function oval(x,y,rx,ry,color) {
      ctx.fillStyle=color;ctx.beginPath();ctx.ellipse(x,y,rx,ry,0,0,Math.PI*2);ctx.fill();
    }
    function line(x,y,a,b,width,color) {
      ctx.strokeStyle=color;ctx.lineWidth=width;ctx.beginPath();
      ctx.moveTo(x,y);ctx.lineTo(a,b);ctx.stroke();
    }
    function polygon(points,fill) {
      ctx.fillStyle=fill;ctx.beginPath();ctx.moveTo(...points[0]);
      for(let i=1;i<points.length;i++) ctx.lineTo(...points[i]);
      ctx.closePath();ctx.fill();
    }
    const ways=Object.values(p.ways||{}),plots=p.gardens||[];
    const inhabited=p.blocks.some(b=>b.occupied);
    const [cx,cy]=Number.isInteger(p.focus)?xy(p.focus):[W/2,H/2];
    ctx.save();
    ctx.lineCap='round';ctx.lineJoin='round';
    const grass=ctx.createRadialGradient(cx,cy,15,W/2,H/2,830);
    grass.addColorStop(0,'#b9aa71');grass.addColorStop(.39,'#a4a362');
    grass.addColorStop(.8,'#798c51');grass.addColorStop(1,'#547047');
    rect(0,0,W,H,grass);
    for(let i=0;i<1500;i++) oval(rnd()*W,rnd()*H,6+rnd()*54,3+rnd()*22,i%2?'#ebcf8c12':'#3b542014');

    // Reserve the full recorded footprints before adding any foliage.
    const busy=new Set([p.focus]);
    for(const o of [...p.blocks,...plots,...(p.green?[p.green]:[])]) {
      for(const i of Village.footprint(o)) busy.add(i);
      if(Number.isInteger(o.door)) busy.add(o.door);
    }
    for(const r of ways) {busy.add(r.a);busy.add(r.b);}
    for(const gate of p.exits||[]) busy.add(gate.tile);
    function free(x,y,d) {
      for(let j=y-d;j<=y+d;j++) for(let i=x-d;i<=x+d;i++)
        if(i>=0&&i<72&&j>=0&&j<36&&busy.has(j*72+i)) return false;
      return true;
    }

    if(p.green) {
      const {x,y,w,h}=area(p.green),r=randomAt(p.green,4219);
      ctx.save();ctx.beginPath();ctx.roundRect(x,y,w,h,Math.min(18,w/4,h/4));ctx.clip();
      rect(x,y,w,h,'#859e55');
      for(let i=0;i<w*h/95;i++)
        oval(x+w*r(),y+h*r(),r()*24+3,r()*10+3,r()<.5?'#d0d6771c':'#39612913');
      for(let i=0;i<w*h/275;i++) {
        const u=x+w*r(),v=y+h*r();
        line(u-1,v-4,u+2,v,1.6,'#526f36');line(u+2,v,u+4,v-5,1.5,'#d4d97b');
        if(r()<.25) oval(u+4,v-5,1.9,1.5,r()<.5?'#f8da73':'#eeead0');
      }
      ctx.restore();
    }
    // Finer flecks and tussocks keep the turf legible under the lanes.
    for(let i=0;i<18000;i++) {
      const x=rnd()*W,y=rnd()*H;
      rect(x,y,1+rnd()*3,1+rnd()*2,i%2?'#30401a32':'#f4eab643');
      if(i%12===0) {
        line(x,y,x-2,y-4,1.6,'#43552b7d');
        line(x,y,x+2,y-5,1.3,'#eee69593');
      }
    }
    // Furrows follow the long axis even on one-tile strips. Keep every
    // fence, leaf and ploughed row inside its own surveyed rectangle.
    for(const garden of plots) {
      const box=area(garden),r=randomAt(garden,0xa62e9);
      const turn=box.w>box.h||(box.w===box.h&&r()<.5);
      const w=turn?box.h:box.w,h=turn?box.w:box.h;
      const [leaf,sun,shade]=[
        ['#8b9c46','#c9d068','#647638'],['#d5a74e','#ffe088','#a37c39'],
        ['#5d8740','#a3bc61','#3c652f'],['#afbb5e','#dee183','#788739']
      ][Math.floor(r()*4)];
      const growing=(garden.holding?p.blocks.some(b=>b.id===garden.holding&&b.occupied):inhabited)&&garden.occupied!==false;
      const soil=r()<.45?'#936441':'#89603d';
      ctx.save();ctx.translate(box.x+box.w/2,box.y+box.h/2);
      if(turn) ctx.rotate(Math.PI/2);
      ctx.translate(-w/2,-h/2);
      ctx.beginPath();ctx.rect(0,0,w,h);ctx.clip();
      rect(1,1,w-2,h-2,'#514429');
      rect(3,3,w-6,h-6,growing?soil:'#777444');
      const count=Math.max(1,Math.floor((w-6)/10));
      for(let j=0;j<count;j++) {
        const u=3+(j+.5)*(w-6)/count;
        line(u+1,6,u+1,h-6,6,growing?'#523821':'#675f36');
        for(let v=8+r()*4;v<h-6;v+=5+r()*2) {
          const a=u+r()*2-1;
          if(growing) {
            oval(a+.8,v+1.5,4,3,shade);oval(a,v,3.6,3.4,leaf);
            oval(a-1,v-1,2.4,1.7,sun);
          } else if(r()>.58) oval(a,v,3,3,'#98a153');
        }
      }
      for(const x of [3,w-3]) for(let y=3;y<h;y+=17) {
        rect(x-2,y-1,4,5,'#47351f');rect(x-2,y-2,4,3,'#dfbc77');
      }
      for(const y of [3,h-3]) line(4,y,w-4,y,2,'#c79859');
      ctx.restore();
    }
    for(const pass of [0,1,2]) for(const r of ways) {
      const [x,y]=xy(r.a),[u,v]=xy(r.b),width=4+r.wear*.145;
      const faded=r.last<s.year;
      if(pass===0) line(x,y,u,v,width+7,faded?'#685d382e':'#654c365e');
      if(pass===1) line(x,y,u,v,width+2,faded?'#ac9b62':'#bd945f');
      if(pass===2) line(x,y,u,v,width*.69,faded?'#c5b67b':'#e6c88b');
    }
    for(const r of ways) {
      const [x,y]=xy(r.a),[u,v]=xy(r.b);
      for(let i=0;i<6;i++) {
        const t=rnd(),d=4+r.wear*.095;
        oval(x+(u-x)*t+(rnd()-.5)*d,y+(v-y)*t+(rnd()-.5)*d,rnd()*1.6+.5,1,'#75513451');
      }
    }

    // Leaf groups share a crown colour. A stable draw per position lets a
    // growing settlement clear one plot without reshuffling nearby trees.
    const trees=Village.random(p.seed^0x53fb39);
    const canopy=[];
    for(let i=0;i<2100;i++) {
      const x=trees()*W,y=trees()*H,r=4+trees()*22;
      const edge=Math.min(x,W-x,y,H-y);
      if(trees()>Math.max(.018,.85*(1-edge/166)**3)) continue;
      if(!free(Math.floor(x/unit),Math.floor(y/unit),Math.ceil((r+3)/unit))) continue;
      canopy.push({x,y,r});
    }
    for(const {x,y,r} of canopy) oval(x+r*.32,y+r*.38,r*1.11,r*.95,'#1628196b');
    canopy.sort((a,b)=>a.y-b.y);
    for(const {x,y,r} of canopy) {
      const [mid,top]=[['#416338','#698844'],['#526f39','#8ea952'],['#3b6139','#70934b'],
        ['#536f38','#8d9a47']][(x+y*3|0)%4];
      oval(x,y,r,r,'#243f2a');
      for(let j=0;j<8;j++) {
        const a=x+j*.785,v=x+Math.cos(a)*r*.52,w=y+Math.sin(a)*r*.5;
        oval(v,w,r*.52,r*.51,mid);
        oval(v-r*.12,w-r*.14,r*.34,r*.32,top);
      }
      oval(x-r*.16,y-r*.13,r*.57,r*.57,top);
      oval(x-r*.3,y-r*.38,r*.27,r*.21,'#cbce795e');
    }

    function building(b) {
      const box=area(b),r=randomAt(b,0xeb38);
      const turn=box.h>box.w||(box.w===box.h&&r()<.5);
      const w=turn?box.h:box.w,h=turn?box.w:box.h;
      const barn=b.kind==='Barn',grain=b.kind==='Granary',home=b.kind==='Home';
      const [dark,light]=barn?['#763b28','#ca6742']:grain?['#48515a','#8fa1a0']:
        b.public?['#503956','#ae87b4']:b.trade?['#24524b','#69a899']:
        b.kind==='Storehouse'?['#703728','#bd613c']:[
          ['#80522e','#cea05e'],['#876139','#ddbd77'],['#724229','#bf864e'],['#82592f','#d9aa5d']
        ][Math.floor(r()*4)];
      rect(box.x+6,box.y+8,box.w+3,box.h+3,'#261c1661');
      ctx.save();ctx.translate(box.x+box.w/2,box.y+box.h/2);
      if(turn) ctx.rotate(-Math.PI/2);
      ctx.translate(-w/2,-h/2);
      rect(-2,-2,w+4,h+4,'#584533');
      rect(0,0,w,h,b.material==='Stone'?'#aea188':'#925f3d');
      rect(6,6,w-12,h-12,'#463e31');
      if(b.condition>30) {
        const mid=h/2,hip=home&&r()<.57?Math.floor(h*.34):0;
        rect(-3,-3,w+6,h+6,'#452c21');
        rect(-1,-1,w+2,mid+1,light);rect(-1,mid,w+2,mid+1,dark);
        for(let i=0;i<w;i+=4) {
          rect(i,0,1,h,'#2e171739');
          rect(i+1,r()*6,2,mid-7,'#ffe8ad40');
          rect(i+1,mid+2,2,mid-3-r()*5,'#ffe8ad1e');
        }
        for(let i=8;i<mid;i+=9) for(const j of [i,h-i]) {
          rect(0,j,w,1.5,'#41230d59');
          rect(0,j+1,w,1,'#ffebb035');
        }
        if(hip) {
          polygon([[0,0],[hip,mid],[0,h]],'#b78049');
          polygon([[w,0],[w-hip,mid],[w,h]],'#683c24');
          for(const y of [0,h]) {
            line(0,y,hip,mid,3,'#e0b978');line(w,y,w-hip,mid,3,'#a87a4c');
          }
        }
        if(barn||grain) for(let i=8;i<w;i+=20) {
          rect(i,0,5,h,'#462619b3');rect(i,0,2,h,'#f4ca8c9c');
        }
        rect(hip-2,mid-2,w-2*hip+4,6,'#502c21');
        rect(hip-2,mid-3,w-2*hip+4,3,'#e5b575');
        if(grain||barn) {
          const x=w/2-10;
          rect(x,mid-8,20,16,'#472e24');rect(x+2,mid-6,16,5,light);
          rect(x+3,mid,14,6,'#201c19');
          for(let i=4;i<18;i+=5) rect(x+i,mid,2,6,'#e4b879');
        } else if(!home||r()<.76) {
          const x=w-hip-19;
          rect(x+3,7,13,14,'#5c493b');rect(x,5,14,11,'#c7af93');
          rect(x+3,7,8,5,'#372f29');
        }
      }
      if(!b.occupied) rect(0,0,w,h,'#44453147');
      if(b.condition<80) for(let k=0;k<(80-b.condition)*.8;k++) {
        rect(r()*(w-9),r()*(h-8),4+r()*5,4+r()*4,['#a99d7a','#5b4b36','#7d8041','#c2af88'][k%4]);
      }
      ctx.restore();
      if(Number.isInteger(b.door)) {
        const [dx,dy]=xy(b.door),x=clamp(dx,box.x,box.x+box.w),y=clamp(dy,box.y,box.y+box.h);
        line(x,y,dx,dy,barn?19:13,'#483323');line(x,y,dx,dy,barn?14:8,'#ce9d65');
        if(barn) line(x,y,dx,dy,2,'#583c28');
      }
      if(selected===b.id) {
        ctx.strokeStyle='#fff0a4';ctx.lineWidth=4;
        ctx.strokeRect(box.x-8,box.y-8,box.w+16,box.h+16);
      }
    }
    for(const b of p.blocks) building(b);
    if(preview) {ctx.restore();return;}
    if(p.ways?.[selected]) {
      const r=p.ways[selected];
      line(...xy(r.a),...xy(r.b),11,'#fff9c4');
    }

    const tags=[],roofs=p.blocks.map(area);
    labels.set(p,tags);
    ctx.textBaseline='middle';ctx.textAlign='center';
    function tag(x,y,text,color,id,offset) {
      const edge=id===null;
      const w=Math.min(edge?176:W-20,ctx.measureText(text).width+20),h=edge?28:32;
      const left=clamp(x-w/2,10,W-w-10);
      let best;
      for(const dy of edge?[0,-33,33,-66,66]:[-offset,offset,0]) {
        const box={x:left,y:clamp(y+dy-h/2,10,H-h-10),w,h,id};
        if(tags.some(t=>overlaps(t,box,4))) continue;
        if(!roofs.some(r=>overlaps(r,box,4))) {best=box;break;}
        if(!best||!dy) best=box;
      }
      if(!best) return;
      tags.push(best);
      ctx.fillStyle='#132122ec';ctx.beginPath();ctx.roundRect(left,best.y,w,h,7);ctx.fill();
      ctx.fillStyle=color;ctx.fillText(text,left+w/2,best.y+h/2,w-14);
    }
    const edges=[];
    for(const gate of p.exits||[]) {
      const [x,y]=xy(gate.tile);
      const label=gate.label||(gate.kind==='Road'?s.towns?.find(t=>t.site===gate.to)?.name||'Old trail':gate.kind);
      const same=edges.find(e=>Math.hypot(e.x-x,e.y-y)<116);
      if(same) same.names.push(label);
      else edges.push({x,y,names:[label]});
    }
    ctx.font='600 18px Segoe UI, sans-serif';
    for(const {x,y,names} of edges) {
      const title=n=>names.slice(0,n).join(' / ')+(names.length>n?' +'+(names.length-n):'');
      const label=ctx.measureText(title(2)).width<=156?title(2):title(1);
      tag(x,y,label,'#f9f3d4',null,0);
    }
    ctx.font='600 21px Segoe UI, sans-serif';
    for(const b of p.blocks) if(b.trade||b.public||['Barn','Granary','Storehouse'].includes(b.kind)) {
      const tone=!b.occupied?'#cfcdc3':b.public?'#edd4ff':b.trade?'#abfee4':'#ffdf98';
      tag((b.x+b.w/2)*unit,(b.y+b.h/2)*unit,b.kind+(b.condition<=30?' ruins':''),tone,b.id,b.h*unit/2+23);
    }
    ctx.restore();
  }
  return {paint,hit};
})();
