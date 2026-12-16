'use strict';
// A vault outlives its builder. The only mobile object is the record in
// artifacts. Its location follows its bearer, or the original reliquary.
const Vaults=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const V=typeof module==='undefined'?Village:require('./village');
  const {roll,note}=F;
  const furnishings=[
    ['Archive','Slate shelves preserve the plans and household accounts.'],
    ['Cistern','A sloping floor channels seepage into a stone basin.'],
    ['Workroom','Bench recesses still hold shards from shaping the relic.'],
    ['Gallery','Carved reliefs depict the founder’s journey.'],
    ['Provision room','Raised bins keep grain above the damp floor.'],
    ['Dormitory','Chiselled sleeping alcoves housed the vault crew.'],
    ['Reading room','Narrow lamp niches line the walls.'],
    ['Observatory','A copper-lined shaft admits a thin line of daylight.'],
    ['Cloister','A square of pale paving encircles a dry fountain.']
  ];
  const tokens=['Emberglass','Silver spindle','Hearthstone','Lantern of mist','Tide bell','Jade mirror'];
  function open(s) {
    if(s.realm) s.vaults??={version:1,sites:[],artifacts:[]};
  }
  function describe(e) {
    switch(e.kind) {
      case 'vault':return e.house?'began a vault beneath their home':'began a vault beneath the storehouse';
      case 'entombed':return 'sealed a new relic in the reliquary';
      case 'recovered':return 'brought the relic to the surface';
      case 'bequest':return 'inherited the relic';
      case 'returned':return 'left no heir and the relic returned to its vault';
      case 'cleared':return 'reopened a collapsed chamber';
      case 'forsaken':return 'left the vault unfinished';
      default:return '';
    }
  }

  // Grow a connected plan from one stair on a 4 × 3 grid. Rooms are
  // measured in metres. Every new excavation connects to an older chamber.
  function blueprint(s,m,maker,entrance) {
    const id='vault-'+m.id,draw=(key,i=0)=>roll(s,id,maker.id,key,i);
    const rooms=[],cells=new Map(),links=[];
    const count=7+Math.floor(draw('rooms')*4);
    const features=furnishings.slice();
    const adjacent=n=>[n-4,n-1,n+1,n+4].filter(k=>k>=0&&k<12&&Math.abs(k%4-n%4)<=1);
    let frontier=[Math.floor(draw('stair')*3)*4];
    while(rooms.length<count) {
      const i=rooms.length;
      const cell=frontier.splice(Math.floor(draw('plot',i)*frontier.length),1)[0];
      const [kind,detail]=i?features.splice(Math.floor(draw('purpose',i)*features.length),1)[0]:
        ['Stair',entrance.kind==='Home'?'A concealed stair below the maker’s hearth reaches the first landing.':
          'A stair under the village storehouse reaches the first landing.'];
      const room={kind,detail,x:7+14*(cell%4),y:6+12*Math.floor(cell/4),
        w:6+2*Math.floor(draw('w',i)*3),h:6+2*Math.floor(draw('h',i)*2),built:null,blocked:null};
      rooms.push(room);
      const neighbors=adjacent(cell),older=neighbors.filter(k=>cells.has(k)).map(k=>cells.get(k));
      if(i) {
        const j=older.splice(Math.floor(draw('passage',i)*older.length),1)[0];
        links.push([j,i]);
        if(older.length&&draw('loop',i)<.36) links.push([older[0],i]);
      }
      cells.set(cell,i);
      for(const k of neighbors) if(!cells.has(k)&&!frontier.includes(k)) frontier.push(k);
    }
    const v={id,name:m.name+' Underhall',maker:maker.id,site:m.id,building:entrance.id,founded:s.year,
      sealed:null,abandoned:null,discovered:null,rooms,links,repairs:[],stonework:0};
    if(entrance.kind==='Home') v.house=entrance.house;
    const distances=routes(v,true).dist;
    v.chamber=distances.lastIndexOf(Math.max(...distances));
    Object.assign(rooms[v.chamber],{kind:'Reliquary',detail:'An inset pedestal holds a single relic. A binding returns it here if its bearer dies without an heir.'});
    return v;
  }

  function routes(v,plan=false) {
    const dist=v.rooms.map(()=>Infinity),prev=v.rooms.map(()=>-1);
    const pass=i=>plan||v.rooms[i].built!=null&&v.rooms[i].blocked==null;
    const queue=[];
    if(pass(0)) {queue.push(0);dist[0]=0;}
    for(const i of queue) for(const [a,b] of v.links) {
      const j=i===a?b:i===b?a:-1;
      if(j<0||!pass(j)||dist[j]!==Infinity) continue;
      dist[j]=dist[i]+1;prev[j]=i;queue.push(j);
    }
    const path=[];
    if(Number.isFinite(dist[v.chamber])) {
      for(let k=v.chamber;k!==-1;k=prev[k]) path.unshift(k);
    }
    return {dist,path};
  }

  function transfer(s,v,a,kind,p,owner) {
    a.owner=owner;
    a.history.push({year:s.year,kind,person:p.id,site:p.site});
    note(s,p.site,kind,{person:p.id,vault:v.id,artifact:a.id,from:v.site});
  }
  function work(s,v,m,p) {
    if(!p||p.site!==v.site||s.year-p.born>=66) {
      v.abandoned=s.year;
      note(s,v.site,'forsaken',{person:v.maker,vault:v.id});
      return;
    }
    const n=Math.min(3,v.rooms.length-v.stonework,m.stock.boards);
    if(!n) return;
    m.stock.boards-=n;m.construction+=n;
    p.efficiency*=1-.09*n;
    for(let i=0;i<n;i++) v.rooms[v.stonework++].built=s.year;
    if(v.stonework!==v.rooms.length) return;
    v.sealed=s.year;
    const type=tokens[Math.floor(roll(s,'relic',p.id)*tokens.length)];
    const a={id:'relic-'+v.id,name:type+' of '+m.name,vault:v.id,owner:null,history:[],
      bonus:Math.min(22,8+Math.floor((p.level-70)/2))};
    s.vaults.artifacts.push(a);
    transfer(s,v,a,'entombed',p,null);
  }

  // The iron-bound stair can be re-opened. A collapsing side room need
  // never be repaired if an intact alternative passage still reaches the relic.
  function visit(s,v,a,m,locals) {
    const resident=locals.filter(p=>s.year-p.born>=18&&s.year-p.born<66);
    if(!resident.length||s.year<=v.sealed+5) return;
    const aptitude=p=>p.talent.travel+p.talent.craft*.4+
      (p.job==='Archivist'?45:0)+(p.parents.includes(v.maker)?55:0);
    const scout=resident.reduce((p,q)=>aptitude(p)>=aptitude(q)?p:q);
    const chance=aptitude(scout)/100*(v.rooms.some(q=>q.blocked!=null) ? .018 : .011);
    if(roll(s,'survey',v.id,s.year)>=chance) return;
    const route=routes(v).path;
    if(!route.length) {
      const room=routes(v,true).path.find(i=>v.rooms[i].blocked!=null);
      if(room===undefined||m.stock.boards<2) return;
      m.stock.boards-=2;m.construction+=2;
      scout.efficiency*=.8;
      v.repairs.push({room,year:s.year,blocked:v.rooms[room].blocked,person:scout.id});
      v.rooms[room].blocked=null;
      note(s,m.id,'cleared',{person:scout.id,vault:v.id,room});
      return;
    }
    v.discovered??=s.year;
    scout.efficiency*=.86;
    transfer(s,v,a,'recovered',scout,scout.id);
  }
  function year(c,s) {
    if(!s.realm) return;
    open(s);
    const alive=new Map(s.people.map(p=>[p.id,p])),groups=F.groups(s);
    const bySite=new Map(s.vaults.sites.map(v=>[v.site,v]));
    const contents=new Map(s.vaults.artifacts.map(a=>[a.vault,a]));
    const makers=new Set(s.vaults.sites.map(v=>v.maker));
    for(const m of s.markets) {
      const locals=groups.get(m.id);
      let v=bySite.get(m.id);
      if(!v) {
        if(m.stock.boards<3||m.stock.food<m.rations) continue;
        const plan=s.villages[m.id];
        const legacy=typeof plan.form!=='string'&&plan.blocks.find(b=>b.kind==='Storehouse');
        let entrance;
        const maker=locals.find(p=>{
          if(!(p.level>=74&&p.talent.craft>=50&&s.year-p.born<=60)||
            makers.has(p.id)||roll(s,'vault ambition',p.id)>=.21) return false;
          entrance=legacy||V.blocks(plan).find(b=>b.kind==='Home'&&b.occupied!==false&&b.house&&b.house===p.house);
          return entrance?.condition>=60;
        });
        if(!maker) continue;
        v=blueprint(s,m,maker,entrance);
        makers.add(maker.id);s.vaults.sites.push(v);
        note(s,m.id,'vault',{person:maker.id,vault:v.id,building:v.building,...(v.house?{house:v.house}:{})});
      }
      if(v.sealed==null&&v.abandoned==null) {
        work(s,v,m,alive.get(v.maker));continue;
      }
      if(alive.has(v.maker)) continue;
      for(const [i,r] of v.rooms.entries()) if(r.built!=null&&r.blocked==null&&
        roll(s,'subsidence',v.id,i,s.year)<.0022) r.blocked=s.year;
      const a=contents.get(v.id);
      if(!a) continue;
      if(a.owner==null) visit(s,v,a,m,locals);
      else if(!alive.has(a.owner)) {
        const old=s.life.dead[a.owner];
        const children=s.people.filter(p=>p.parents.includes(old.id)).sort((a,b)=>a.born-b.born);
        const heir=alive.get(old.partner)||children[0];
        if(heir) transfer(s,v,a,'bequest',heir,heir.id);
        else transfer(s,v,a,'returned',old,null);
      }
    }
    // One wearable benefit per bearer, even when several lines converge.
    const bonuses=new Map();
    for(const a of s.vaults.artifacts) if(a.owner!=null)
      bonuses.set(a.owner,Math.max(a.bonus,bonuses.get(a.owner)||0));
    for(const [id,value] of bonuses) {
      const p=alive.get(id);
      if(s.year-p.born>=15&&s.year-p.born<66) p.efficiency*=1+value/100;
    }
  }
  function validPlan(v,year) {
    const inTime=n=>Number.isSafeInteger(n)&&n>=v.founded&&n<=year;
    if(!Array.isArray(v.rooms)||!Array.isArray(v.links)||!Array.isArray(v.repairs)||
      v.rooms.length<7||v.rooms.length>10||v.links.length>17||
      !inTime(v.founded)||v.rooms[0].built!==v.founded||v.rooms[0].kind!=='Stair'||
      v.rooms[v.chamber]?.kind!=='Reliquary'||v.stonework<1||v.stonework>v.rooms.length||
      !Number.isInteger(v.stonework)||(v.sealed!=null)!==(v.stonework===v.rooms.length)||
      v.sealed!=null&&v.sealed!==v.rooms.at(-1).built||
      v.abandoned!=null&&(!inTime(v.abandoned)||v.sealed!=null)) return false;
    const tiles=new Set(),links=new Set(),connected=new Set([0]);
    for(const [i,r] of v.rooms.entries()) {
      const tile=r.x+'/'+r.y;
      if(tiles.has(tile)||![7,21,35,49].includes(r.x)||![6,18,30].includes(r.y)||
        ![6,8,10].includes(r.w)||![6,8].includes(r.h)||typeof r.kind!=='string'||
        (i<v.stonework)!==(r.built!=null)||
        r.built!=null&&(!inTime(r.built)||i&&r.built<v.rooms[i-1].built)||
        r.blocked!=null&&(!inTime(r.blocked)||r.built==null||r.blocked<r.built)) return false;
      tiles.add(tile);
    }
    for(const pair of v.links) {
      if(!Array.isArray(pair)||pair.length!==2||pair.some(i=>!Number.isInteger(i)||i<0||i>=v.rooms.length)) return false;
      const [a,b]=pair,r=v.rooms[a],q=v.rooms[b];
      if(a>=b||links.has(a+'/'+b)||Math.abs(r.x-q.x)/14+Math.abs(r.y-q.y)/12!==1) return false;
      links.add(a+'/'+b);connected.add(b);
    }
    return connected.size===v.rooms.length&&v.repairs.every(e=>inTime(e.year)&&inTime(e.blocked)&&
      e.blocked<=e.year&&Number.isInteger(e.room)&&v.rooms[e.room]?.built!=null);
  }
  function check(s) {
    if(!s.realm) return;
    const state=s.vaults;
    if(state?.version!==1||!Array.isArray(state.sites)||!Array.isArray(state.artifacts))
      throw new Error('Invalid vault version');
    const alive=new Set(s.people.map(q=>q.id)),known=id=>alive.has(id)||Object.hasOwn(s.life.dead,id);
    const seen=new Set(),makers=new Set(),stored=new Map();
    for(const v of state.sites) {
      const plan=s.villages[v.site],entrance=plan&&V.blocks(plan).find(b=>b.id===v.building);
      // The household may move or the building may become a ruin. The stair
      // belongs to the original physical footprint, never the maker's new address.
      if(v.id!=='vault-'+v.site||seen.has(v.id)||!known(v.maker)||makers.has(v.maker)||
         entrance?.kind!==(v.house?'Home':'Storehouse')||!validPlan(v,s.year)||v.repairs.some(r=>!known(r.person)))
        throw new Error('Invalid vault plan or maker');
      seen.add(v.id);makers.add(v.maker);
      if(v.sealed!=null) stored.set(v.id,v);
    }
    for(const a of state.artifacts) {
      const v=stored.get(a.vault);
      if(!v||a.id!=='relic-'+a.vault||a.owner!==null&&!alive.has(a.owner)||!Array.isArray(a.history)||
        !Number.isInteger(a.bonus)||a.bonus<8||a.bonus>22||a.history[0]?.year!==v.sealed||
        a.history[0]?.person!==v.maker||a.history[0]?.kind!=='entombed')
        throw new Error('Invalid relic origin or duplicate');
      let owner=null,when=v.sealed;
      for(const [i,e] of a.history.entries()) {
        if(!known(e.person)||!Number.isSafeInteger(e.year)||e.year<when||e.year>s.year||i&&e.year===when)
          throw new Error('Invalid custody history');
        if(i) {
          if(e.kind==='recovered'&&owner===null||e.kind==='bequest'&&owner!==null) owner=e.person;
          else if(e.kind==='returned'&&owner===e.person) owner=null;
          else throw new Error('Invalid custody transition');
        }
        when=e.year;
      }
      if(owner!==a.owner||v.discovered!==(a.history.find(e=>e.kind==='recovered')?.year??null))
        throw new Error('Relic bearer mismatch');
      stored.delete(a.vault);
    }
    if(stored.size) throw new Error('Missing relic');
  }
  return {open,year,check,routes,describe};
})();
if(typeof module!=='undefined') module.exports=Vaults;
