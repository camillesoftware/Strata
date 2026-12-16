'use strict';
// A local, read-only illustration. No animation timer survives a branch change.
const DayView=(()=>{
  const memory=new WeakMap();
  function node(tag,cls,text) {
    const el=document.createElement(tag);
    if(cls) el.className=cls;
    if(text!=null) el.textContent=String(text);
    return el;
  }
  function clock(minute) {
    const part=n=>String(Math.floor(n)).padStart(2,'0');
    return part(minute/60)+':'+part(minute%60);
  }
  function render(container,s,marketId,districtId=marketId,followId) {
    if(!container) return;
    container.replaceChildren();
    const root=s?.villages?.[marketId],m=s?.markets?.find(q=>q.id===marketId);
    if(!root||!m) {memory.delete(container);container.hidden=true;return;}
    container.hidden=false;
    const plans=Village.plans(root),districts=new Map(plans.map(d=>[d.site,d]));
    const d=districts.get(districtId)||root,people=Day.residents(s,marketId,d.site);
    const title=node('div','panelTitle'),body=node('div','inset');
    title.append(node('h2',null,'A day in '+m.name));
    container.append(title,body);
    if(!people.length) {
      body.textContent='No occupied households in this district.';
      memory.delete(container);return;
    }
    const rank=p=>m.sick?.includes(p.id)?0:m.work?.some(w=>w.person===p.id&&w.building)?5:
      p.mentor?4:['Archivist','Ruler','Merchant','Carpenter','Steward'].includes(p.job)?3:p.job==='Child'?1:2;
    const previous=memory.get(container);
    const state=previous?.district===d.site?previous:{district:d.site,minute:null,id:null};
    if(followId&&followId!==state.id) {state.id=followId;state.minute=null;}
    const p=people.find(q=>q.id===state.id)||people.reduce((a,b)=>rank(a)>=rank(b)?a:b);
    state.id=p.id;
    const day=Day.schedule(s,marketId,p.id);
    if(!day) {body.textContent='No route recorded for this household.';return;}
    const steps=day.steps;
    const midpoint=q=>(q.start+q.end)/2;
    const defaultStep=steps.find(q=>q.kind==='walk'&&q.end>=450)||steps.find(q=>q.kind==='walk');
    state.minute??=defaultStep?midpoint(defaultStep):600;
    memory.set(container,state);
    const select=node('select');
    select.setAttribute('aria-label','Follow a resident');
    for(const q of people) select.add(new Option(q.name+' · '+(q.job||'Resident')+' · '+(s.year-q.born),q.id));
    select.value=p.id;
    select.onchange=()=>{
      state.id=select.value;state.minute=null;render(container,s,marketId,d.site);
      container.querySelector('select').focus({preventScroll:true});
    };
    title.append(select);
    const controls=node('div','row'),person=node('button','link',p.name);
    person.dataset.person=p.id;
    const slider=node('input'),time=node('strong');
    slider.type='range';slider.min=0;slider.max=1439.9;slider.step=.1;
    slider.style.cssText='flex:1;min-width:110px;padding:0;accent-color:var(--mint);cursor:pointer';
    slider.setAttribute('aria-label','Minute of this representative workday');
    time.style.cssText='font:18px var(--mono);color:var(--mint);min-width:62px';
    const address=node('span',null,p.house+' · '+(d.name||'Old centre'));
    controls.append(person,address,slider,time);
    const grid=node('div');
    grid.style.cssText='display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,380px),1fr));gap:18px;align-items:start;margin-top:14px';
    const left=node('div'),right=node('div'),canvas=node('canvas'),base=node('canvas');
    canvas.width=base.width=1440;canvas.height=base.height=720;
    canvas.style.cssText='width:100%;border-radius:8px;aspect-ratio:2';
    canvas.setAttribute('aria-label','Representative route and door locations on the saved village plan');
    const ctx=canvas.getContext('2d'),status=node('p'),legend=node('div','subtle');
    legend.textContent='Mint · Daily route    /    Gold · Current walk    /    Dot · At a door or on a lane';
    left.append(canvas,status,legend);grid.append(left,right);
    const note=node('p','subtle','Illustrative workday from the current census and monthly ledger. Times are estimates. Moving the slider has no effect on production or history.');
    note.style.margin='12px 0 0';
    body.append(controls,grid,note);
    right.style.cssText='max-height:390px;overflow:auto;scrollbar-color:#405462 transparent';
    const buttons=steps.map((q,i)=>{
      const button=node('button');
      button.style.cssText='width:100%;justify-content:flex-start;text-align:left;height:auto;min-height:31px;border:0;border-radius:5px;padding:5px 8px;gap:10px';
      const t=node('time',null,clock(q.start));
      t.style.cssText='font:13px var(--mono);color:#ffda9c';
      const extra=q.kind==='walk'?' · '+Math.round(q.metres)+' m':'';
      button.append(t,node('span',null,q.label+extra));
      button.onclick=()=>show(midpoint(steps[i]));
      right.append(button);return button;
    });
    let shown=null,active=-1;
    function trace(q,highlight) {
      ctx.beginPath();
      for(const tile of q.tiles) ctx.lineTo((tile%72+.5)*20,(Math.floor(tile/72)+.5)*20);
      ctx.strokeStyle='#0b1726cc';ctx.lineWidth=highlight?17:10;ctx.stroke();
      ctx.strokeStyle=highlight?'#ffd878':'#8bf4d6';
      ctx.lineWidth=highlight?10:5;ctx.stroke();
    }
    function marker(x,y,visible) {
      ctx.beginPath();ctx.arc(x*20,y*20,22,0,Math.PI*2);
      ctx.lineWidth=6;ctx.strokeStyle='#16222c';ctx.fillStyle=visible?'#fff4c9':'#fff4c94d';ctx.fill();ctx.stroke();
      if(visible) {
        ctx.beginPath();ctx.arc(x*20,y*20,10,0,Math.PI*2);ctx.fillStyle='#16615a';ctx.fill();
      }
    }
    function show(minutes) {
      const pos=Day.at(day,minutes);
      if(!pos) return;
      const q=pos.step,index=steps.indexOf(q);
      state.minute=minutes;slider.value=String(minutes);time.textContent=clock(minutes);
      slider.setAttribute('aria-valuetext',clock(minutes)+' · '+q.label);
      const plan=districts.get(q.district)||districts.get(steps[index-1]?.district)||d;
      const off=!['walk','stay'].includes(q.kind);
      if(shown!==plan) {
        VillageMap.paint(base.getContext('2d'),s,plan,null);
        shown=plan;
      }
      ctx.drawImage(base,0,0);ctx.lineJoin='round';ctx.lineCap='round';
      for(const step of steps) if(step.district===plan.site&&step.kind==='walk'&&step!==q) trace(step,false);
      if(q.kind==='walk') trace(q,true);
      if(!off) marker(pos.x,pos.y,true);
      else if(q.kind==='outside') marker(q.tile%72+.5,Math.floor(q.tile/72)+.5,false);
      status.replaceChildren(node('strong',null,q.label),' · '+(off?'Off plan':plan.name||'Old centre')+
        (q.kind==='stay'||q.kind==='outside'?' · '+q.place:'')+' · Until '+clock(q.end));
      if(active===index) return;
      active=index;
      for(const [i,b] of buttons.entries()) {
        b.setAttribute('aria-pressed',String(i===index));
        b.style.background=i===index?'#24443f':'transparent';
        b.style.color=i===index?'#c6fff1':steps[i].kind==='walk'?'#9fb3c1':'#dce8ee';
      }
      const b=buttons[index],top=b.offsetTop-buttons[0].offsetTop;
      if(top<right.scrollTop||top+b.offsetHeight>right.scrollTop+right.clientHeight)
        right.scrollTop=Math.max(0,top-right.clientHeight*.4);
    }
    slider.oninput=()=>show(slider.valueAsNumber);
    show(state.minute);
  }
  return {render};
})();
