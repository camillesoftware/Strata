'use strict';
// Uses the register's name links so that makers, heirs and officeholders
// open the same personal record as their family and household entries.
const RealmView=(()=>{
  const palette=['#f3ce75','#8bdac8','#ef8d8a','#9eb2ff','#e2a0eb','#9bd978','#e19e62','#75c8ef','#e3e390','#b9a0fb','#e795c5','#8ae7a0','#c4b392'];
  const colour=id=>id?palette[s.realm.crowns.findIndex(r=>r.id===id)%palette.length]||'#9da7ab':'#dae3df';
  const townLink=id=>link('town',id,town(id));
  const line=(year,html)=>'<div class="line"><time>'+fmt(year)+'</time><div>'+html+'</div></div>';
  function profile(q) {
    if(!s.realm||!q.skills) return '';
    const abilities=Object.entries(q.skills).sort((a,b)=>b[1]-a[1]).map(([job,n])=>
      '<span class="proficiency">'+esc(job)+' · '+Skills.rank(n)+' '+fmt(n)+'</span>').join(' ');
    const role=s.realm.crowns.flatMap(r=>r.reigns.filter(a=>a.person===q.id).map(a=>esc(r.name)+' · '+a.begin+'–'+(a.end??'present')));
    const possessions=s.vaults.artifacts.filter(a=>a.owner===q.id).map(a=>esc(a.name));
    const h=q.training?.[q.study],e=q.education,a=q.mastery;
    return '<br>Diplomacy '+fmt(q.talent.diplomacy)+' · '+(q.died?'Estate '+fmt(q.estate||0):
      'Purse '+fmt(q.purse)+' · Pay '+fmt(q.pay)+' · Household contribution '+fmt(q.contribution)+' · Inherited '+fmt(q.inherited))+
      (role.length?'<br><strong>'+role.join(' / ')+'</strong>':'')+
      (possessions.length?'<br>Carrying '+possessions.join(', '):'')+
      (abilities?'<p>'+abilities+'</p>':'')+
      (a?'<p><strong>Master '+esc(a.job)+(a.job===a.field?'':' · '+esc(a.field))+'</strong><br>Year '+fmt(a.year)+' at '+townLink(a.site)+
        ' · Mentor '+who(a.mentor)+' · Examiner '+who(a.examiner)+'</p>':'')+
      (e?'<p>'+esc(e.job)+' · '+fmt(e.years)+' / '+fmt(e.required)+' years · '+fmt(e.paid)+' coins paid'+
        (e.qualified?' · Qualified '+fmt(e.qualified):' · In training')+(e.teacher?' · Teacher '+who(e.teacher):'')+'</p>':'')+
      (h?'<p>'+(h.field?esc(h.field)+' · ':'')+fmt(h.months)+' months worked · '+fmt(h.taught)+' months of funded instruction'+
        (h.teacher?' with '+who(h.teacher):'')+(h.passes?' · Trials passed '+fmt(h.passes)+'/2':'')+'</p>':'')+
      (q.study?'<p>'+esc(q.study)+' · '+(q.mentor?'Taught by '+who(q.mentor)+' · ':'')+
      (q.job==='Child'?'Learning':fmt(q.practiceMonths)+' months practised')+' · +'+fmt(q.gain)+' this year</p>':'');
  }
  function describeEvent(e,p) {
    const vault=Vaults.describe(e);
    if(vault) return p+' '+esc(vault);
    switch(e.kind) {
      case 'crown':return p+' founded the '+esc(e.name)+' · '+esc(e.reason);
      case 'successor':return p+' succeeded '+who(e.other)+' · '+esc(e.name)+' · '+esc(e.reason);
      case 'allegiance':return 'Allegiance · '+esc(e.name);
      case 'dissolved':return esc(e.name)+' dissolved · '+esc(e.reason);
      case 'estate':return p+' left '+fmt(e.amount)+' coins to '+e.heirs.map(who).join(', ');
      case 'city':return 'City charter · '+fmt(e.population)+' residents';
      case 'shrink':return 'Returned to market town status';
      case 'charter':return 'Market charter granted';
      case 'decline':return esc(e.former)+' lost its charter';
      case 'public':return esc(e.name)+' built with '+fmt(e.cost)+' boards';
      case 'district':return esc(e.name)+' opened for settlement';
      case 'apprentice':return p+' began studying '+esc(e.job)+' with '+who(e.other);
      case 'mastery':return p+' became a master '+esc(e.job)+' · '+esc(e.field)+' · Examined by '+who(e.other);
      case 'trial':return p+' attempted '+esc(e.job)+' trial '+fmt(e.yearOf)+' with '+who(e.other);
      case 'instruction':return p+' studied '+esc(e.job)+' with '+who(e.other)+' from '+townLink(e.from);
      case 'specialty':return p+' specialised in '+esc(e.field)+' after studying with '+who(e.other);
      case 'trainedArrival':return p+' arrived with '+fmt(e.years)+' years of training as '+esc(e.job);
      case 'enrolled':return p+' began training as '+esc(e.job);
      case 'tuition':return p+' studied for '+esc(e.job)+' at '+townLink(e.host)+' · '+fmt(e.fee)+' coins · '+
        (e.other?who(e.other):'Visiting teacher');
      case 'qualified':return p+' qualified as '+esc(e.job);
      case 'fitted':case 'mended':case 'replaced':return p+' '+esc(e.kind)+' · '+esc(e.name)+' · Quality '+fmt(e.quality);
      default:return '';
    }
  }
  function courts() {
    const root=$('succession'),r=s.realm.crowns.find(q=>q.id===$('crown').value);
    if(!r) {
      root.textContent='No ruler has established a court yet. A settlement first needs steady trade, connected roads, a guildhall and residents capable of governing.';
      return;
    }
    const territories=r.members.map(townLink).join(' · ');
    const house=esc(r.dynasty);
    const last=r.ended?'Dissolved in '+fmt(r.ended):'Ruler · '+who(r.ruler)+' · '+fmt(r.tribute)+' coins in tribute';
    root.innerHTML='<div class="crest" style="border-left-color:'+colour(r.id)+'"><strong>'+esc(r.name)+'</strong> · Founded '+fmt(r.founded)+
      '<br>Seat · '+townLink(r.seat)+' · House '+house+'<br>'+last+'</div>'+
      '<p>'+(r.ended?'Last territories':'Territories')+' · '+territories+'</p>'+
      '<div class="scroll reigns">'+[...r.reigns].reverse().map(a=>line(a.begin,who(a.person)+' · '+esc(a.reason)+
        ' · '+esc(a.dynasty)+(a.end?' · Until '+fmt(a.end):''))).join('')+'</div>';
  }
  function fixtures() {
    const id=$('craftSite').value,items=s.craft.sites[id]||[];
    const show=materials=>materials.map(a=>fmt(a.qty)+' '+esc(a.good)+' from '+townLink(a.from)+
      (a.shipment?' · Shipment '+fmt(a.shipment):'')).join(', ');
    $('fixtures').innerHTML='<p>'+townLink(id)+' · '+fmt(items.length)+' installed · '+fmt(s.craft.totals.made)+' made nationwide</p>'+
      items.map(item=>'<div class="fitting"><strong>'+link('workshop',id+'|'+item.building,item.name)+'</strong> · '+who(item.maker)+' · Year '+fmt(item.year)+
        '<br>Quality '+fmt(item.quality)+' · Condition '+fmt(item.condition)+'% · '+(item.active?'Active':'Inactive')+
        '<br>'+esc(item.benefit)+'<br>'+show(item.materials)+
        (item.lastRepair?'<br>Last repaired in '+fmt(item.lastRepair.year)+' by '+who(item.lastRepair.person):'')+'</div>').join('')+
        (items.length?'':'Workshop commissions need a productive artisan and spare material.');
  }
  function gallery(entries) {
    const leaves=entries.filter(p=>!p.damaged);
    $('folio').hidden=!leaves.length;
    $('reading').replaceChildren();
    options('leaf',leaves.map((p,i)=>['Y'+(p.copied??p.written)+' · '+p.title+' · '+town(p.site),i]));
    options('edition',[]);
    $('leaf').onchange=$('medium').onchange=$('edition').onchange=$('documents').onclick=null;
    if(!leaves.length) return;
    const selected=() => leaves[$('leaf').selectedIndex];
    function illustrate() {
      const page=selected();
      const peer=$('edition').selectedIndex-1;
      function panel(index) {
        const item=index===-1?page:page.related[index];
        const art=ArchiveArt.design(page,index);
        if(!art) return '';
        const date=item.copied??page.written;
        const credit=item.copied===null?'Original by '+who(page.author):
          'Copied by '+who(item.copiedBy)+' · Carried by '+who(item.carrier)+' on shipment '+fmt(item.shipment);
        return '<article>'+ArchiveArt.paint(page,$('medium').value,index)+
          '<div class="caption"><strong>'+esc(town(item.held))+' · '+(item.copied?'Copy':'Original')+' · Y'+fmt(date)+'</strong>'+
          '<h3>'+esc(page.title)+'</h3><p>'+esc(page.text)+'</p>'+
          'Entered at '+esc(town(page.site))+' in '+fmt(page.written)+' by '+who(page.author)+
          (item.copied?'<br>'+credit:'')+'<br>'+esc(item.medium)+' · '+fmt(item.condition)+'% intact'+
          '<div class="stamp">'+art.local.name+' style · '+art.local.frame+' · '+art.local.ornament+
          ' since Y'+Math.max(0,art.local.period)+'<br>Source motif · '+art.source.motif+'</div></div></article>';
      }
      $('reading').innerHTML=panel(-1)+(peer>=0?panel(peer):'');
    }
    function openLeaf() {
      const copies=selected().related;
      $('compareLeaf').hidden=!copies.length;
      options('edition',[['This entry only',''],...copies.map((p,i)=>[
        (p.copied?'Copy':'Original')+' · '+town(p.held)+' · Y'+(p.copied??selected().written),i])]);
      $('edition').selectedIndex=copies.length?1:0;
      illustrate();
    }
    $('leaf').onchange=openLeaf;
    $('medium').onchange=$('edition').onchange=illustrate;
    $('documents').onclick=e=>{
      const key=e.target.closest('button')?.dataset.leaf;
      if(key===undefined) return;
      $('leaf').value=key;
      openLeaf();
      $('leaf').focus({preventScroll:true});
      $('folio').scrollIntoView({block:'center'});
    };
    openLeaf();
  }
  function records() {
    const id=$('library').value,through=$('receivedBy').valueAsNumber;
    const shelf=$('shelf').value,root=$('documents');
    root.scrollTop=0;
    if(!$('receivedBy').value||!$('receivedBy').validity.valid) {
      gallery([]);
      root.replaceChildren();
      $('bookCount').textContent='Enter a whole year from 0 to '+s.year+'.';
      return;
    }
    const pages=Archive.book(s,id,{through,building:shelf});
    gallery(pages);
    let leaf=0;
    const rooms=Village.blocks(s.villages[id]);
    $('bookCount').textContent=town(id)+' · '+pages.length+' surviving '+(pages.length===1?'entry':'entries')+
      ' received by year '+through+'. Condition and storage are shown for year '+s.year+'.';
    root.innerHTML=pages.map(a=>{
      const room=rooms.find(b=>b.id===a.building);
      const location=room?link('workshop',id+'|'+a.building,'Locate '+room.kind.toLowerCase()):'Unknown repository';
      const copy=a.copied===null?'Original':'Copy made in '+fmt(a.copied)+' by '+who(a.copiedBy)+
        ' · Carried by '+who(a.carrier)+' on shipment '+fmt(a.shipment);
      return '<article><div class="page"><h3>Year '+fmt(a.year)+' · '+esc(town(a.site))+' · '+esc(a.title)+'</h3>'+
        '<p>'+esc(a.text)+'</p></div><div class="source">'+esc(a.medium)+' · '+fmt(a.condition)+'% intact · '+location+
        '<br>Recorded in '+fmt(a.written)+' by '+who(a.author)+' at '+townLink(a.site)+
        '<br>'+copy+(a.participants.length?'<br>Named in the entry · '+a.participants.map(who).join(', '):'')+
        (a.damaged?'':'<br>'+link('leaf',leaf++,'Illustrate entry'))+'</div></article>';
    }).join('')||'<p>No surviving entry matches this selection. The record may never have been written, or it may have been lost.</p>';
  }
  function library(building='') {
    const id=$('library').value,held=new Set(Archive.local(s,id).map(a=>a.building));
    const rooms=Village.blocks(s.villages[id]).filter(b=>held.has(b.id));
    options('shelf',[['All repositories',''],...rooms.map(b=>[b.kind+' · built '+b.built,b.id])]);
    $('shelf').value=held.has(building)?building:'';
    $('receivedBy').max=s.year;$('receivedBy').value=s.year;
    $('nextBooks').hidden=!s.markets.some(m=>m.id!==id&&s.archive?.books[m.id]?.length);
    records();
  }
  function openBooks(building='') {
    $('library').value=site;
    library(building);
    $('library').focus({preventScroll:true});
    $('archivePanel').scrollIntoView({block:'center'});
  }
  function nextBooks() {
    const ids=Array.from($('library').options,o=>o.value),start=ids.indexOf($('library').value);
    for(let step=1;step<ids.length;step++) {
      const id=ids[(start+step)%ids.length];
      if(s.archive?.books[id]?.length) {
        $('library').value=id;
        library();
        $('library').focus({preventScroll:true});
        return;
      }
    }
  }
  function training(m) {
    const L=Livelihood,b=m.foodPlan;
    $('training').hidden=!b;
    if(!b) return;
    const percent=(n,d)=>d?fmt(n*100/d)+'%':'–';
    const used=q=>fmt(q.foodPlan.learners-L.remaining(q))+' / '+fmt(q.foodPlan.learners);
    const exports=q=>{
      const leader=Object.entries(q.foodPlan.value).sort((a,b)=>b[1]-a[1])[0];
      return leader[1]?esc(Economy.labels[Economy.goods.indexOf(leader[0])]):'–';
    };
    const students=locals.filter(p=>p.sponsored||p.education?.last===s.year||p.id===b.candidate);
    const specialists=new Map();
    for(const p of locals) {
      const field=p.training?.[p.job]?.field||(p.mastery?.job===p.job&&p.mastery.field);
      if(!field) continue;
      if(!specialists.has(field)) specialists.set(field,[]);
      specialists.get(field).push(who(p.id));
    }
    const roster=[...specialists].map(([field,names])=>'<p><strong>'+esc(field)+' · '+fmt(names.length)+
      '</strong><br>'+names.join(' · ')+'</p>').join('');
    const posts=Object.entries(m.school.posts).map(([job,id])=>esc(job)+' '+who(id));
    const materials=Object.entries(b.used).map(([g,n])=>fmt(n)+' '+esc(g)).join(', ');
    $('trainingYear').textContent=m.name+' · Year '+s.year;
    $('livelihood').innerHTML='<strong>'+esc(m.name)+' · '+fmt(b.producers)+' of '+fmt(b.workers)+' workers produce food</strong>'+
      '<div class="share"><i style="width:'+(b.workers?100*b.producers/b.workers:0)+'%"></i></div>'+
      '<p>'+fmt(b.need)+' rations needed monthly · '+fmt(m.year.imports)+' imported and '+fmt(m.year.exports)+' exported this year<br>'+
      'The spring plan called for '+fmt(b.required)+' food workers, leaving room for '+fmt(b.specialists)+' other workers.</p>'+
      '<strong>'+used(m)+' funded places filled</strong> · '+fmt(b.fees+m.school.fees)+' coins paid'+
      '<p>Base '+fmt(b.base)+' · Export bonus +'+fmt(b.bonus)+' · Limited by spare labour, food and cash'+
      (b.pressure?'<br><span class="low">Food reserves or last year’s shortfall stopped sponsorship.</span>':'')+
      '<br>Leading non-food export · '+exports(m)+' · Weighted sales '+fmt(b.income)+
      (materials?'<br>Practical lessons and trials used '+materials:'')+
      (m.school.food?'<br>School meals used '+fmt(m.school.food)+' food':'')+'</p>'+
      (posts.length?posts.join(' · ')+'<br>':'')+'Parish · '+(m.school.parish?townLink(m.school.parish):'Unserved')+
      (roster?'<details id="specialists"><summary>Local specialists · '+fmt([...specialists.values()].flat().length)+
        '</summary>'+roster+'</details>':'')+
      '<div class="students">'+students.map(p=>'<div class="line">'+who(p.id)+' · '+
      (p.id===b.candidate?'Trial in '+esc(p.job):p.education?.last===s.year?esc(p.education.job):esc(p.study))+
      (p.visit?' · Instructor from '+townLink(person(p.visit).site):'')+'</div>').join('')+'</div>';
    const r=Census.analyse(s,c.area),v=n=>n==null?'–':fmt(n);
    const table=(headers,rows)=>'<table><thead><tr>'+headers.map(t=>'<th>'+t+'</th>').join('')+'</tr></thead><tbody>'+
      rows.map(a=>'<tr>'+a.map(t=>'<td>'+t+'</td>').join('')+'</tr>').join('')+'</tbody></table>';
    $('qualifications').innerHTML='<strong>Country · '+fmt(r.population)+' residents</strong><p>Median age '+v(r.medianAge)+
      ' · '+v(r.density)+' / km² · '+v(r.urbanPct)+'% urban · '+v(r.crowdedPct)+'% of homes hold 7 or more'+
      (r.years?'<br>Births '+v(r.birthRate)+' · Deaths '+v(r.deathRate)+' per 1,000 person-years over '+fmt(r.years)+' years':'')+
      '<br>Wealthiest tenth hold '+v(r.topPursePct)+'% of personal coins</p>'+
      '<div class="scroll">'+table(['Settlement','People','Food labour','Funded','Masters','Frequency'],L.cohorts(s).map((a,i)=>
      [Society.tier[i],fmt(a.pop),percent(a.producers,a.workers),fmt(a.used),fmt(a.masters),a.masters?'1 in '+fmt(Math.round(a.pop/a.masters)):'–']))+'</div>'+
      '<p>Food labour counts workers. Mastery counts everyone, including children and retired masters. Each row pools settlements of the same type.</p>'+
      ['Priest','Scholar','Archivist'].map(job=>esc(job)+' posts · '+fmt(s.life.series.at(-1).jobs[job]||0)).join(' &nbsp; ');
    const holders=s.people.filter(p=>p.mastery).sort((a,b)=>a.mastery.job.localeCompare(b.mastery.job));
    $('masters').innerHTML='<p>'+holders.map(p=>who(p.id)+' · '+esc(p.mastery.job)+' in '+townLink(p.site)).join(' &nbsp; / &nbsp; ')+
      (holders.length?'':'No living masters yet.')+'</p>';
    $('labourList').innerHTML=table(['Settlement','People','Food workers','Leading export¹','Weighted sales','Base','Bonus','Filled / funded','Fees'],
      [...s.markets].sort((a,b)=>b.foodPlan.income-a.foodPlan.income).map(q=>[townLink(q.id),fmt(q.n),
        fmt(q.foodPlan.producers)+' / '+fmt(q.foodPlan.workers),exports(q),fmt(q.foodPlan.income),
        fmt(q.foodPlan.base),'+'+fmt(q.foodPlan.bonus),used(q),fmt(q.foodPlan.fees+q.school.fees)]))+
      '<p>¹ Prior non-food sales weighted by local output and commodity, averaged over time. Each 200 points adds one potential place.</p>';
  }
  function render(m) {
    $('realms').hidden=!s.realm;
    document.querySelectorAll('.realmOnly').forEach(el=>el.hidden=!s.realm);
    $('enable').hidden=!!s.realm;
    $('rulesLabel').textContent=s.realm?'Realms · Since '+s.realm.first:'Founding economy';
    for(const i of [4,5]) $('overlay').options[i].disabled=!s.realm;
    if(!s.realm) {
      gallery([]);
      $('documents').replaceChildren();
      $('bookCount').textContent='';
      return;
    }
    const crowns=s.realm.crowns;
    options('crown',[...crowns].sort((a,b)=>Number(!!a.ended)-Number(!!b.ended)).map(r=>[r.name+(r.ended?' · former':''),r.id]));
    if(m.civic.liege) $('crown').value=m.civic.liege;
    const villages=s.markets.map(a=>[a.name,a.id]).sort((a,b)=>a[0].localeCompare(b[0]));
    for(const id of ['library','craftSite']) {options(id,villages);$(id).value=m.id;}
    courts();fixtures();library();training(m);
    VaultView.render($('vaultPanel'),s,m.id);
  }
  return {render,profile,describeEvent,colour,courts,fixtures,records,library,openBooks,nextBooks};
})();
