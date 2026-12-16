// Compare a set of territories without the viewer. Run with node survey.js [seed].
const P=require('./planet.js');
const seed=Number(process.argv[2]??5062);
if((seed>>>0)!==seed) throw new Error('Use a whole seed between 0 and 4294967295');
const world=P.create(seed);
const planet=P.grid(world,0,{lat:0,lon:0},720);
const percent=n=>(n*100).toFixed(1)+'%';
console.log('Seed',seed,'|',world.plateCount,'plates |',percent(planet.land),'land | 400 × 200 km territories at 1 km sampling');
const examples=[];
for(const [setting,point] of world.sites()) {
  const area=P.grid(world,2,point,400);
  const {core}=world.sample(point.lat,point.lon);
  examples.push({
    site:P.settings[setting],core:world.cores[core].name,lat:point.lat.toFixed(3),lon:point.lon.toFixed(3),
    land:percent(area.land),min_m:area.min,max_m:area.max,
    rocks:Array.from(new Set(area.data.rock),id=>P.rocks[id]).join(', ')
  });
}
console.table(examples);
