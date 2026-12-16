'use strict';
// Catalogue interpretations only. The renderer receives public book entries and has no world access.
const ArchiveArt=(()=>{
  const subjects={
    crown:'Crown',successor:'Crown',dissolved:'Crown',allegiance:'Crown',
    charter:'Sealed scroll',decline:'Sealed scroll',mastery:'Sealed scroll',
    city:'Town gate',shrink:'Town gate',public:'Town gate',district:'Town gate',
    workshop:'Potter’s jar',cultivated:'Seedling',union:'Joined rings'
  };
  const families=[
    ['Reed','round arch','paired leaves','#133b39','#357469','#b64430','#edbd64'],
    ['Tide','pointed arch','diamond chain','#1d304d','#365783','#b03b39','#f1bd5a'],
    ['Hearth','stepped arch','four petals','#472c36','#89433e','#316256','#e7b262']
  ];
  // Regional style zones on the 400-column Edrin grid, with staggered 48-year periods.
  function region(id,year) {
    const n=Number(/^cell-(\d+)$/.exec(id)?.[1]??0);
    const x=Math.floor(n%400/64),y=Math.floor(n/400/64),family=(x+2*y)%3;
    const offset=(x*13+y*7)%48,era=Math.floor((year+offset)/48);
    const [name,frame,motif,ink,ground,accent,gold]=families[family];
    return {name,frame,motif,family,ink,ground,accent,gold,period:era*48-offset,
      trim:era%3,ornament:['single line','double line','beaded line'][era%3]};
  }
  function design(page,peer=-1) {
    const edition=peer===-1?page:page.related[peer];
    if(!edition||page.damaged||page.condition<25||edition.condition<25||!Object.hasOwn(subjects,page.kind)) return null;
    const local=region(edition.held,edition.copied??page.written);
    const source=region(page.site,page.written);
    return {subject:subjects[page.kind],local,source};
  }
  const repeat=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
  function emblem(subject,ink,red,gold,ivory) {
    const p=(d,fill)=>'<path d="'+d+'" fill="'+fill+'"/>';
    const dot=(x,y,r,fill)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+fill+'"/>';
    switch(subject) {
      case 'Crown':return p('M92 108L136 132L160 79L184 132L228 108L210 176H110Z',gold)+
        p('M107 161H213V178H107Z',red)+dot(92,107,7,ivory)+dot(160,78,8,ivory)+dot(228,107,7,ivory)+
        p('M160 114L170 136L160 149L150 136Z',red)+repeat(5,i=>dot(120+i*20,169,4,gold));
      case 'Town gate':return p('M102 179V105H133V119H187V105H218V179H181V155C181 126 139 126 139 155V179Z',ivory)+
        p('M91 105L117 71L143 105ZM177 105L203 71L229 105Z',red)+p('M113 118H122V135H113ZM198 118H207V135H198Z',ink)+
        p('M132 106H147V113H155V106H165V113H173V106H188V124H132Z',gold);
      case 'Potter’s jar':return p('M143 92H177Q166 106 186 116Q222 130 187 179H133Q98 130 134 116Q154 106 143 92Z',red)+
        p('M137 83H183V96H137ZM119 130H201V154H119Z',gold)+p('M121 142L133 134L146 148L160 134L174 148L187 134L199 142','none');
      case 'Seedling':return p('M157 176Q165 104 151 78L161 69Q174 109 163 176Z',gold)+
        p('M160 133Q98 134 98 86Q145 87 160 133ZM164 144Q218 144 222 104Q179 101 164 144Z',ivory)+
        p('M110 179Q160 146 210 179Z',red)+dot(160,71,9,gold);
      case 'Joined rings':return '<g fill="none" stroke-width="12"><circle cx="134" cy="129" r="39" stroke="'+gold+'"/><circle cx="186" cy="129" r="39" stroke="'+ivory+'"/></g>'+p('M160 70L170 82L160 94L150 82Z',red);
      default:return p('M114 88H207V168H114Z',ivory)+p('M106 80H215V97H106ZM106 157H215V174H106Z',gold)+
        p('M128 113H192M128 124H174M128 135H161','none')+p('M176 147L165 183L181 178L196 183L187 147Z',red)+dot(181,148,16,red)+dot(181,148,7,gold);
    }
  }
  function paint(page,medium,peer=-1) {
    const art=design(page,peer);
    if(!art) return '';
    const {subject,local,source}=art;
    const stone=medium==='relief',book=medium==='book';
    const [ink,ground,red,gold,ivory]=stone?['#493e34','#957f69','#b8a187','#dbc6a2','#fae9c8']:
      [local.ink,local.ground,local.accent,local.gold,'#f9e6b9'];
    const arch=['M49 195V123C49 8 271 8 271 123V195Z','M49 195V104L160 35L271 104V195Z',
      'M49 195V106H78V78H106V54H214V78H242V106H271V195Z'][local.family];
    const mark=['M0 10Q-17 -2 -6 -9Q0 -6 0 10M1 9Q1 -6 7 -10Q16 0 1 9',
      'M0 -10L8 0L0 10L-8 0ZM0 -5L-3 0L0 5L3 0Z',
      'M0 0Q-8 -11 0 -11Q8 -11 0 0Q11 -8 11 0Q11 8 0 0Q8 11 0 11Q-8 11 0 0Q-11 8 -11 0Q-11 -8 0 0'][source.family];
    const ornament=(x,y)=>'<path transform="translate('+x+' '+y+')" fill="'+gold+'" fill-rule="evenodd" d="'+mark+'"/>';
    const panel='<rect x="8" y="8" width="304" height="224" rx="4" stroke="'+gold+'" stroke-width="3" fill="'+ink+'"/>'+
      repeat(7,i=>ornament(28,29+i*30)+ornament(292,29+i*30))+
      repeat(9,i=>ornament(56+i*26,215))+
      '<path d="'+arch+'" fill="'+ground+'" stroke="'+gold+'" stroke-width="4"/>'+
      (local.trim?'<path transform="translate(8 10) scale(.95 .91)" d="'+arch+'" fill="none" stroke="'+ivory+'" stroke-width="2.5" stroke-dasharray="'+(local.trim===1?'none':'2 5')+'"/>':'')+
      repeat(5,i=>'<path transform="translate('+(74+i*43)+' '+[139,66,55,66,139][i]+')" fill="'+gold+'" d="M0 -7L2 -2L7 0L2 2L0 7L-2 2L-7 0L-2 -2Z"/>')+
      '<g stroke="'+ink+'" stroke-width="3" stroke-linejoin="round">'+emblem(subject,ink,red,gold,ivory)+'</g>';
    const leaf='<path d="M37 8H284V232H37Z" fill="'+ivory+'"/><path d="M51 8V232M267 8V232M261 12V229" stroke="'+red+'"/>'+
      '<g transform="translate(64 10) scale(.6)">'+panel+'</g>'+
      repeat(4,i=>'<path d="M74 '+(170+i*13)+'H243" stroke="'+(i===0?red:ink)+'" stroke-width="3" stroke-dasharray="32 6 16 5 12 7 29 5 34 5"/>')+
      '<path d="M211 207L204 238L216 231L231 238L224 207" fill="'+red+'"/><circle cx="218" cy="198" r="19" stroke="'+gold+'" stroke-width="3" fill="'+red+'"/>'+ornament(218,198);
    const carving='<g transform="translate(0 2)" style="filter:brightness(.5)">'+panel+'</g>'+
      '<g transform="translate(0 -2)" style="filter:brightness(1.35)">'+panel+'</g><g>'+panel+'</g>';
    const label=(stone?'Stone relief':book?'Illustrated leaf':'Painted panel')+' interpretation. '+subject+
      ' emblem, '+local.frame+', '+local.ornament+' and '+source.motif+'.';
    return '<svg viewBox="0 0 320 240" role="img" aria-label="'+label+'" xmlns="http://www.w3.org/2000/svg">'+
      '<rect width="320" height="240" fill="'+(stone?'#8d7961':book?'#624736':ink)+'"/>'+(book?leaf:stone?carving:panel)+'</svg>';
  }
  return {design,paint};
})();
if(typeof module!=='undefined') module.exports=ArchiveArt;
