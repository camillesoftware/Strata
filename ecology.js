'use strict';
const Ecology=(()=>{
  const {clamp,width:w,rows:h}=typeof module==='undefined'?Watershed:require('./watershed.js');
  const water=['Dry ground','Sea','Lake','Stream','River','Spring'];
  const biomes=['Open water','Ice & rock','Tundra','Desert','Steppe','Grassland','Woodland','Forest','Rainforest','Wetland','Boreal forest'];
  const minerals=['None','Iron','Copper','Gold','Coal','Clay'];
  const soils=['Bare','Thin','Sandy','Loam','Alluvial','Waterlogged','Volcanic','Clay-rich'];
  const neighbors=[-1,1,-w,w,-w-1,-w+1,w-1,w+1];
  const n=w*h;
  const score=x=>Math.round(clamp(x)*100);
  const beds=[[1180,3],[865,5],[380,4],[0,3]];
  function column(d,i) {
    let depth=0;
    const layers=[];
    if(d.silt[i]) {
      depth=d.silt[i];
      layers.push({rock:-1,top:0,bottom:depth});
    }
    let cover=d.cover[i];
    for(const [base,rock] of beds) {
      if(cover<=base) continue;
      layers.push({rock,top:depth,bottom:depth+cover-base});
      depth+=cover-base;
      cover=base;
    }
    layers.push({rock:d.basement[i],top:depth,bottom:null});
    return layers;
  }

  function develop(d) {
    for(const key of ['water','slope','aquifer','flood','soil','soilDepth','biome','food','pasture',
      'timber','game','fish','mineral','cave','stone','cost','fresh','coast']) d[key]=new Uint8Array(n);
    d.stock=new Uint16Array(n);
    d.fresh.fill(255);
    const queue=new Int32Array(n);
    let count=0;
    for(let i=0;i<n;i++) {
      d.cover[i]=Math.max(0,d.cover[i]-d.cut[i]);
      d.rock[i]=d.cover[i]?beds.find(([base])=>d.cover[i]>base)[1]:d.basement[i];
      const sea=d.height[i]<=0, lake=!sea && d.surface[i]>d.height[i];
      const rock=d.rock[i], rain=d.rain[i], temp=d.temp[i]/10;
      const permeability=[.6,.18,.15,.85,.96,.12,.2,.48][rock];
      const aquifer=clamp(rain/1100)*clamp(.14+.78*permeability+.003*d.fracture[i]);
      d.aquifer[i]=sea?0:score(aquifer);
      const spring=aquifer>.52 && d.prospect[i]>86 && d.flow[i]>1700 && temp>-4;
      d.water[i]=sea?1:lake?2:d.flow[i]>=105000?4:d.flow[i]>=15000?3:spring?5:0;
      if(d.water[i]>=2) {d.fresh[i]=0;queue[count++]=i;}
    }
    // Distance along land to the nearest fresh surface water, including springs.
    for(let k=0;k<count;k++) {
      const i=queue[k];
      for(let t=0;t<4;t++) {
        const j=i+neighbors[t];
        if(j<0 || j>=n || Math.abs(j%w-i%w)>1 || d.fresh[j]!==255 || d.water[j]===1) continue;
        d.fresh[j]=Math.min(254,d.fresh[i]+1);
        queue[count++]=j;
      }
    }
    for(let i=0;i<n;i++) {
      const kind=d.water[i], temp=d.temp[i]/10, rain=d.rain[i];
      const summer=temp+d.range[i]/10, rock=d.rock[i];
      const wet=rain/(460+Math.max(0,temp)*38), prospect=d.prospect[i];
      if(kind===1 || kind===2) {
        d.fish[i]=score((kind===1?clamp(1+d.height[i]/1200,.15,1):.82)*clamp((summer+3)/14));
        continue;
      }
      let slope=0,flood=kind===4?.93:kind===3?.7:0;
      for(let m=0;m<8;m++) {
        const j=i+neighbors[m];
        if(j<0 || j>=n || Math.abs(j%w-i%w)>1) continue;
        slope=Math.max(slope,Math.abs(d.height[i]-d.surface[j])*(m<4?1:.707));
        if(d.water[j]===1) d.coast[i]=1;
        if(d.water[j]>=2 && d.water[j]<=4) {
          const rise=Math.max(0,d.height[i]-d.surface[j]);
          flood=Math.max(flood,(d.water[j]===4?.88:.56)*clamp(1-rise/16));
        }
      }
      d.slope[i]=Math.round(clamp(slope/10,0,100));
      d.flood[i]=score(flood);
      const gentle=clamp(1-slope/170), warmth=clamp((summer-4)/14)*clamp((temp+7)/13);
      const moisture=clamp(wet+.22/(1+d.fresh[i])+.13*d.aquifer[i]/100);
      const rich=clamp(.49+(rock===7||rock===0?.18:rock===3?-.17:0)+.24*wet+.22*flood);
      const depth=clamp(1.18-slope/135,.04,1)*clamp(.34+.48*wet,.12,1);
      d.soilDepth[i]=Math.round(142*depth+Math.min(65,d.silt[i]*18));
      d.soil[i]=depth<.06?0:depth<.22?1:flood>.75?5:d.silt[i]||flood>.32?4:
        rock===0||rock===7?6:rock===3?2:rock===5?7:3;
      const biome=summer<1||slope>360?1:summer<8?2:wet<.23?3:flood>.7&&wet>.85?9:
        wet<.46?4:wet<.67?5:temp<4?10:wet<.95?6:temp>19&&wet>1.37?8:7;
      d.biome[i]=biome;
      const forest=[0,0,.04,0,.03,.1,.54,.84,1,.36,.76][biome];
      d.timber[i]=score(forest*(.62+.38*depth));
      d.game[i]=score((.2+.5*forest+.35*moisture)*clamp(summer/13)*(.6+.4*gentle));
      d.pasture[i]=score((1-.82*forest)*clamp((summer-2)/11)*moisture*gentle);
      d.food[i]=score(warmth*moisture*rich*gentle*clamp(depth+.26)*(1-.74*flood));
      d.fish[i]=kind===3||kind===4?score(clamp(d.flow[i]/130000,.22,1)*clamp(summer/12)):0;
      d.stone[i]=score((rock===5?.32:rock===4||rock===3?.95:.72)*clamp(1-d.silt[i]/8));
      d.cave[i]=rock===4 && d.cover[i]>20 && rain>370 && d.fresh[i]<4 &&
        prospect>74 && prospect+d.fracture[i]*.4>95 ?1:0;
      // Finite, initially unworked deposits. Quantities are game units.
      const mineral=prospect>=99 && (d.fracture[i]>48||d.intrusion[i]>93) ? 3 :
        prospect>=86 && (rock===7||d.intrusion[i]>68) ? 2 :
        prospect>=84 && [0,1,2,6].includes(rock) ? 1 :
        prospect>=83 && (rock===5||rock===3) && d.setting[i]===9 ? 4 :
        prospect>=63 && (d.silt[i]>0||rock===5) ? 5:0;
      d.mineral[i]=mineral;
      if(mineral) d.stock[i]=(prospect-60)*[0,31,17,2,47,60][mineral];
      d.cost[i]=slope>320||kind===4&&d.flow[i]>850000?0:
        Math.round(12+slope*.23+forest*8+flood*12+(kind===4?76:kind===3?14:0));
    }
    delete d.prospect;
    delete d.intrusion;
    return d;
  }

  return {develop,column,water,biomes,soils,minerals,neighbors};
})();
if(typeof module!=='undefined') module.exports=Ecology;
