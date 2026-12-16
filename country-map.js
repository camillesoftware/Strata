'use strict';
const colors=['#244862','#a49381','#758574','#aa8b58','#9d9254','#849455','#628354','#467552','#305f48','#529484','#476661'];

function countryTerrain(terrain,country) {
  const {region:t,allowed}=country, d=t.data,w=t.width;
  const a=terrain.getContext('2d'), W=terrain.width,H=terrain.height;
  let l=w,r=0,top=t.rows,b=0;
  for(let i=0;i<allowed.length;i++) if(allowed[i]) {
    l=Math.min(l,i%w);r=Math.max(r,i%w);top=Math.min(top,i/w|0);b=Math.max(b,i/w|0);
  }
  const scale=Math.min((W-70)/(r-l+1),(H-70)/(b-top+1)), cx=(l+r)/2,cy=(top+b)/2;
  const xy=i=>[(i%w-cx)*scale+W/2,((i/w|0)-cy)*scale+H/2];
  const pal=colors.map(hex=>[1,3,5].map(k=>parseInt(hex.slice(k,k+2),16)));
  const image=a.createImageData(W,H);
  for(let k=0;k<W*H;k++) {
    const x=Math.round(cx+(k%W-W/2)/scale), y=Math.round(cy+((k/W|0)-H/2)/scale);
    const i=y*w+x, outside=x<0||x>=w||y<0||y>=t.rows;
    const tone=outside?[15,32,47]:pal[d.biome[i]];
    const slope=outside?0:(d.height[i+1]-d.height[i-1]+d.height[i+w]-d.height[i-w])||0;
    const shade=1+.45*Math.tanh(slope/54)+((Math.imul(k,15327841)>>>16)%61-30)/500;
    const border=!outside&&allowed[i]&&[1,-1,w,-w].some(j=>!allowed[i+j]&&d.water[i+j]!==1);
    for(let j=0;j<3;j++) image.data[4*k+j]=outside?tone[j]:!allowed[i]?
      (d.water[i]===1?[22,60,82][j]:[15,32,47][j]+tone[j]*.21*shade):
      border?[126,138,94][j]:tone[j]*shade;
    image.data[4*k+3]=255;
  }
  a.putImageData(image,0,0);
  a.lineCap='round';
  for(let i=0;i<allowed.length;i++) if(allowed[i]&&[3,4].includes(d.water[i])&&d.down[i]>=0) {
    a.beginPath();a.moveTo(...xy(i));a.lineTo(...xy(d.down[i]));
    a.lineWidth=d.water[i]===4?2.7:1.5;a.strokeStyle='#64bdd5a1';a.stroke();
  }
  a.strokeStyle='white';a.lineWidth=3;a.beginPath();a.moveTo(36,H-28);a.lineTo(36+20*scale,H-28);a.stroke();
  a.fillStyle='white';a.font='19px Segoe UI';a.fillText('20 km',36,H-39);
  return xy;
}
