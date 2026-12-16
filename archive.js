'use strict';
// A local register records some public events. Never reconstruct an archive by
// scanning the full history. A source can be gone while its copy still exists.
const Archive=(()=>{
  const F=typeof module==='undefined'?Families:require('./families');
  const V=typeof module==='undefined'?Village:require('./village');
  const weight={crown:95,successor:80,dissolved:85,charter:95,city:95,decline:70,shrink:60,
    public:55,allegiance:65,district:55,workshop:45,mastery:40,cultivated:55,union:25};
  const rooms={'Council hall':36,Guildhall:22,School:20,Shrine:12,Storehouse:10};
  const usable=b=>b?.occupied&&b.active!==false&&b.condition>30;
  function open(s) {
    if(!s.realm||s.archive) return;
    s.archive={version:1,finished:s.year,offset:s.life.log.length,originals:0,copies:0,lost:0,
      books:Object.fromEntries(s.markets.map(m=>[m.id,[]]))};
  }
  function local(s,site) {
    return (s.archive?.books[site]||[]).map(r=>({...r}))
      .sort((a,b)=>(b.copied||b.written)-(a.copied||a.written)||b.event-a.event);
  }
  // Read only surviving holdings. A cutoff limits acquisitions, not historical shelf reconstruction.
  function holdings(s,site,through,building) {
    if(!s.archive||!Number.isInteger(through)||!Object.hasOwn(s.archive.books,site)) return [];
    return local(s,site).filter(r=>{
      if(r.held!==site||(building&&r.building!==building)||!(r.condition>0)||r.written!==r.year||
        !Number.isInteger(r.year)||(r.copied??r.written)>Math.min(through,s.year)) return false;
      if(r.copied===null?r.site!==site:!Number.isInteger(r.copied)||r.from!==r.site||r.copied<=r.year||site===r.site) return false;
      const e=s.life.log[r.event];
      return e&&Object.hasOwn(weight,e.kind)&&e.year===r.year&&e.site===r.site;
    });
  }
  function pages(s,site,{through=s.year,building=null}={}) {
    return read(s,holdings(s,site,through,building),page=>page);
  }
  function read(s,entries,project) {
    if(!entries.length) return [];
    const living=new Map(s.people.map(p=>[p.id,p.name]));
    const name=id=>living.get(id)||s.life.dead[id]?.name||'an unnamed resident';
    const town=id=>s.markets.find(m=>m.id===id)?.name||'an unnamed settlement';
    return entries.flatMap(r=>{
      const e=s.life.log[r.event];
      const damaged=r.condition<25;
      const subject=town(r.site);
      let title,text;
      if(damaged) {
        title='Damaged fragment';
        text='The entry breaks off. Its subject can no longer be read.';
      } else {
        const actor=name(e.person),other=name(e.other);
        switch(e.kind) {
          case 'crown': title='A new crown';text=actor+' founded the '+e.name+'. The stated claim was '+e.reason+'.';break;
          case 'successor': title='Succession';text=actor+' succeeded '+other+' in the '+e.name+'. The register gives the reason as “'+e.reason+'”.';break;
          case 'allegiance': title='Allegiance';text=e.name==='Self-rule'?subject+' returned to self-rule.':subject+' pledged allegiance to the '+e.name+'.';break;
          case 'dissolved': title='End of a reign';text='The '+e.name+' was dissolved. The clerk recorded “'+e.reason+'”.';break;
          case 'charter': title='Market charter';text='A charter was granted for a market at '+subject+'.';break;
          case 'city': title='City charter';text=subject+' received its city charter. The roll counted '+e.population+' residents.';break;
          case 'decline': title='Charter withdrawn';text=subject+' lost its charter. Its former standing was recorded as “'+e.former+'”.';break;
          case 'shrink': title='Market town';text=subject+' returned to the rank of market town with '+e.population+' residents.';break;
          case 'public': title='Public works';text='The account lists “'+e.name+'” and a charge of '+e.cost+' boards.';break;
          case 'district': title='New district';text='The district called '+e.name+' was opened for settlement.';break;
          case 'workshop': title='Workshop account';text='A workshop for the '+e.trade+' trade was built with '+e.cost+' boards.';break;
          case 'mastery': title='Certificate of mastery';text=actor+' attained mastery as a '+e.job+' in '+e.field+'. The examiner was '+other+'.';break;
          case 'cultivated': title='Seed received';text='Medicinal seed reached '+subject+' from '+town(e.from)+'.';break;
          case 'union': title='Household register';text=actor+' and '+other+' formed a household at '+subject+'.';break;
          default:return [];
        }
      }
      return [project({title,text,damaged,year:r.year,site:r.site,written:r.written,author:r.author,
        medium:r.medium,building:r.building,condition:r.condition,copied:r.copied,
        copiedBy:r.copiedBy,carrier:r.carrier,shipment:r.shipment,
        participants:damaged?[]:[e.person,e.other].filter(Boolean)},r,e.kind)];
    });
  }
  // Match physical copies inside this branch. Event offsets never enter the gallery.
  function book(s,site,{through=s.year,building=null}={}) {
    const entries=holdings(s,site,through,building);
    if(!entries.length) return [];
    const other=new Map(entries.filter(r=>r.condition>=25).map(r=>[r.event,[]]));
    if(other.size) for(const m of s.markets) {
      if(m.id===site) continue;
      for(const r of holdings(s,m.id,through,null)) {
        if(r.condition<25||!other.has(r.event)) continue;
        other.get(r.event).push({held:m.id,copied:r.copied,copiedBy:r.copiedBy,
          carrier:r.carrier,shipment:r.shipment,medium:r.medium,condition:r.condition});
      }
    }
    return read(s,entries,(page,r,kind)=>{
      if(page.damaged) return {...page,held:site,kind:null,related:[]};
      const related=other.get(r.event).sort((a,b)=>(a.copied??0)-(b.copied??0)||a.held.localeCompare(b.held));
      return {...page,held:site,kind,related};
    });
  }
  function keeper(s,m,residents,moved) {
    const blocks=V.blocks(s.villages[m.id]);
    const room=blocks.filter(b=>usable(b)&&rooms[b.kind]).sort((a,b)=>rooms[b.kind]-rooms[a.kind])[0];
    let author,skill=-1;
    for(const p of residents) {
      if(s.year-p.born<18||moved.has(p.id)||p.untreated>=8) continue;
      const k=p.skills||{};
      const literacy=Math.max(k.Archivist||0,k.Scholar||0,(k.Priest||0)*.8,(k.Steward||0)*.7,(k.Merchant||0)*.5);
      const role={Archivist:40,Scholar:35,Priest:25,Steward:22,Merchant:14,Carrier:3}[p.job]||0;
      if(!role&&literacy<25) continue;
      const value=role+literacy;
      if(value>skill) {author=p.id;skill=value;}
    }
    // Offcuts are a proxy for available writing material. No new commodity
    // enters the economy and no work is charged twice.
    const supply=g=>m.stock[g]>0||m.log?.used?.[g]>0;
    const board=supply('boards')||supply('pine');
    const bound=room&&room.kind!=='Storehouse'&&supply('cloth')&&skill>=22;
    const medium=bound?'Cloth-bound register':'Wood tablet';
    const slots=room&&author&&(board||bound)?1+Math.floor(skill/42):0;
    const shelf=s.archive.books[m.id];
    for(let i=shelf.length-1;i>=0;i--) {
      const r=shelf[i],b=blocks.find(b=>b.id===r.building);
      let wear=14;
      if(usable(b)) {
        wear=1+Number(b.material!=='Stone')+Number(r.medium==='Wood tablet')+Number(b.condition<70);
        if(board&&skill>=40) wear=Math.max(0,wear-1);
        if(bound&&skill>=75&&s.year%3) wear=Math.max(0,wear-1);
        if(s.year%3===0) wear=Math.max(1,wear);
      }
      r.condition-=wear;
      if(r.condition<=0) {shelf.splice(i,1);s.archive.lost++;}
    }
    return {site:m.id,room,author,skill,slots,medium,shelf,blocks};
  }
  function priority(s,r) {
    return weight[s.life.log[r.event].kind]+r.condition*.45+(r.copied?0:20);
  }
  function write(s,d,evidence) {
    if(!d.slots||d.shelf.some(r=>r.event===evidence.event)) return false;
    const copy=!!evidence.copied;
    const r={...evidence,held:d.site,building:d.room.id,medium:d.medium,
      condition:Math.min(100,70+Math.floor(d.skill/3))};
    const same=d.shelf.filter(b=>b.building===r.building);
    if(same.length>=rooms[d.room.kind]) {
      const oldest=same.reduce((a,b)=>priority(s,a)<=priority(s,b)?a:b);
      if(priority(s,oldest)>=priority(s,r)) return false;
      d.shelf.splice(d.shelf.indexOf(oldest),1);s.archive.lost++;
    }
    d.shelf.push(r);d.slots--;
    if(copy) s.archive.copies++;else s.archive.originals++;
    return true;
  }
  function finish(s,firstEventIndex) {
    if(!s.realm||!s.archive||s.archive.finished===s.year) return;
    const a=s.archive,log=s.life.log,locals=F.groups(s),moved=new Set(),events=[];
    const start=Math.max(a.offset,firstEventIndex);
    for(let i=start;i<log.length;i++) {
      const e=log[i];
      if(e.year!==s.year) continue;
      if(e.kind==='move'&&e.from!==e.site) moved.add(e.person);
      if(e.site&&Object.hasOwn(weight,e.kind)) events.push(i);
    }
    const places=new Map(s.markets.map(m=>[m.id,keeper(s,m,locals.get(m.id),moved)]));
    // Reserve space for local acts before recording news from other places.
    events.sort((i,j)=>weight[log[j].kind]-weight[log[i].kind]);
    for(const event of events) {
      const e=log[event],d=places.get(e.site);
      if(!d?.slots||e.kind==='union'&&d.skill<40) continue;
      if(weight[e.kind]<60&&F.roll(s,'scribe',e.site,e.kind,e.person||e.building||'',s.year)>
        (weight[e.kind]+d.skill*.5)/100) continue;
      write(s,d,{event,year:e.year,site:e.site,author:d.author,written:s.year,
        copiedBy:null,copied:null,from:null,carrier:null,shipment:null});
    }
    // Only an actual year-end delivery can bring a transcript. Prior years'
    // originals alone qualify, preventing relays within the same annual step.
    const routes=new Set();
    for(const load of s.arrivals) {
      const d=places.get(load.to),source=places.get(load.from);
      if(!d?.slots||d.skill<14||!source?.author||load.from===load.to||!load.path?.length||
        load.sent!==s.month-1||load.due!==s.month||!load.qty) continue;
      const key=load.from+'/'+load.to;
      if(routes.has(key)) continue;
      routes.add(key);
      if(!locals.get(load.from).some(p=>p.id===load.carrier&&p.job==='Carrier')) continue;
      const original=source.shelf.filter(r=>!r.copied&&r.year<s.year&&r.condition>=25&&
        weight[log[r.event].kind]>=55&&usable(source.blocks.find(b=>b.id===r.building))&&
        !d.shelf.some(q=>q.event===r.event)).sort((x,y)=>priority(s,y)-priority(s,x))[0];
      if(original) write(s,d,{...original,copiedBy:d.author,copied:s.year,from:load.from,
        carrier:load.carrier,shipment:load.id});
    }
    a.offset=log.length;a.finished=s.year;
  }
  function check(s) {
    if(!s.realm) return;
    const a=s.archive,living=new Map(s.people.map(p=>[p.id,p]));
    if(!a||a.version!==1||a.finished!==s.year||!Number.isInteger(a.offset)||a.offset<0||
      a.offset>s.life.log.length||Object.keys(a.books).length!==s.markets.length)
      throw new Error('Invalid archive state');
    const present=(id,year,site)=>{
      const p=living.get(id)||s.life.dead[id];
      return p&&year-p.born>=15&&(!p.died||p.died>year)&&(year!==s.year||p.site===site);
    };
    let count=0;
    for(const m of s.markets) {
      const shelf=a.books[m.id],blocks=V.blocks(s.villages[m.id]),events=new Set(),totals=new Map();
      if(!Array.isArray(shelf)) throw new Error('Missing local register');
      for(const r of shelf) {
        const e=s.life.log[r.event],b=blocks.find(q=>q.id===r.building);
        totals.set(r.building,(totals.get(r.building)||0)+1);
        if(!Number.isInteger(r.event)||events.has(r.event)||!e||!Object.hasOwn(weight,e.kind)||e.site!==r.site||
          r.held!==m.id||r.year!==e.year||r.written!==e.year||r.year>s.year||!present(r.author,r.written,r.site)||
          !b||!rooms[b.kind]||totals.get(b.id)>rooms[b.kind]||!Number.isInteger(r.condition)||r.condition<1||r.condition>100)
          throw new Error('Invalid local record in '+m.id);
        if(r.copied===null) {
          if(r.site!==m.id||r.from!==null||r.carrier!==null||r.shipment!==null||r.copiedBy!==null)
            throw new Error('Invalid original record');
        } else if(!Number.isInteger(r.copied)||r.copied<=r.year||r.copied>s.year||r.from!==r.site||r.from===m.id||
          !present(r.copiedBy,r.copied,m.id)||!present(r.carrier,r.copied,r.from)||
          !Number.isInteger(r.shipment)||r.shipment<1||r.shipment>s.serial)
          throw new Error('Invalid record provenance');
        events.add(r.event);count++;
      }
    }
    if(count!==a.originals+a.copies-a.lost) throw new Error('Archive count mismatch');
  }
  return {open,local,pages,book,finish,check};
})();
if(typeof module!=='undefined') module.exports=Archive;
