// Original vector pieces for the Nightwatch wildlife. Coordinates span a 100x100 cell.
const ink='#181e23',bone='#ffe3aa',blood='#9a3e38',pink='#d58b7d',red='#ff542d',ivory='#eae4c8';
const palette={ice:'#c9eaf1',ash:'#9099a3',gold:'#f5ba4d',pale:ivory,cream:'#f6d8a4',soot:'#322932',tan:'#c69b71',bone,rose:pink,red:'#be4839',blue:'#447da7',jade:'#59b895',orange:'#f37a33',lime:'#bada4e'};
const p=(d,c,w=3.6)=>'<path d="'+d+'" fill="'+c+'" stroke-width="'+w+'"/>';
const s=(d,c)=>p(d,c,0),l=(d,c=ink,w=3)=>'<path d="'+d+'" stroke="'+c+'" fill="none" stroke-width="'+w+'"/>';
const e=(x,y,rx,ry,c,w=3.6)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+rx+'" ry="'+ry+'" fill="'+c+'" stroke-width="'+w+'"/>';
const circle=(x,y,r,c,w=0)=>e(x,y,r,r,c,w);
const tr=(art,x,y,k=1,h=k)=>'<g transform="translate('+x+' '+y+') scale('+k+' '+h+')">'+art+'</g>';
const flip=art=>tr(art,100,0,-1,1), pair=art=>art+flip(art);
const cord=(d,c,w)=>l(d,ink,w+5)+l(d,c,w);
const eye=(x,y,r=5.3)=>circle(x,y,r,ink,1)+circle(x,y,r*.56,red)+circle(x+1,y-1,r*.21,'#fffbbb');
const ribs=(x,y,k=1)=>tr(p('M-10 -6L-4 -11L6 -8L10 -2L6 9L-7 8Z',blood,2)+l('M-5 -6l9 2M-6 -1l11 2M-5 4l8 1',bone,2.3),x,y,k);
const cut=(x,y)=>tr(l('M-4 -3l6 5M-4 1l5 5',blood,2.6),x,y);
const sac=(x,y,r,c)=>circle(x,y,r,c,2.8)+circle(x-r*.28,y-r*.28,r*.27,ivory);
const vary=(c,delta)=>'#'+c.slice(1).match(/../g).map(x=>Math.max(0,Math.min(255,parseInt(x,16)+delta)).toString(16).padStart(2,'0')).join('');
module.exports=function draw({shape:f,coat:c,accent,trait:t,id}){
 const a=palette[accent],dark=vary(c,-40),light=vary(c,32);
 const is=(...args)=>args.includes(t),family=(...args)=>args.includes(f);
 const heavy=family('ox','trunk','bear')||is('hippo','silver','mole');
 const tall=family('horse','deer'),cat=f==='cat',dog=f==='dog',small=family('mouse','rabbit');
 const sacs=t==='sacs'||t==='sores';
 const poses=(south,east,north)=>({south,east,north,west:flip(east)});
 const faceEyes=side=>side?eye(65,48):eye(36,48)+eye(64,48);
 function horns(side){
  let h='';
  if(f==='deer'){
   const branches={
     fork:'M38 37L26 24L26 10M26 23L14 18L11 10',
     rack:'M39 37L22 27L9 10M16 18L20 6M26 27L30 12M35 33L39 21',
     palms:'M39 39L20 23L23 7M20 23L9 16L9 9M24 28L15 29M28 26L34 19',
     spike:'M39 37Q20 26 28 7',curl:'M39 37C39 1 5 2 10 24Q14 34 21 25'};
   h=t==='fan'?p('M41 38L26 34L10 30L5 16L15 21L14 7L23 17L29 6L32 21L37 15Z',a):
     cord(branches[t],bone,t==='curl'?7:4);
  }
  if(f==='ox'){
   if(is('cap','fringe','spotted','sacs'))h=p('M34 41Q9 41 12 18Q19 33 37 29Z',bone);
   if(is('bangs','boss'))h=p('M50 22C20 11 25 50 6 37Q13 61 29 43L50 32Z',bone);
   if(is('beard','fleece'))h=t==='fleece'?cord('M38 32Q13 14 15 41Q16 49 23 44',a,7):p('M39 35Q20 24 25 9L44 31Z',bone);
  }
  return side?tr(h,19,2,.85):pair(h);
 }
 function ear(){
  if(f==='trunk')return p('M40 36Q2 7 8 53Q10 75 39 62Z',c)+s('M34 42Q12 22 15 50L27 59Z',dark);
  if(f==='rabbit'||t==='long'||(f==='horse'&&t==='fleece'))return p(t==='snow'?'M28 42Q6 8 19 6Q32 7 42 35Z':'M33 40Q13 5 28 5Q39 8 44 35Z',c)+l(t==='snow'?'M22 14L34 33':'M29 13L37 33',t==='snow'?ink:pink,4);
  if(t==='giant')return p('M30 46Q4 33 9 5Q35 12 42 36Z',c)+s('M33 36L15 14L32 25Z',pink);
  if(t==='fluff')return p('M29 41L20 21L42 32Z',c)+s('M27 29L36 33L30 36Z',dark);
  if(t==='white')return p('M28 38L27 9L44 34Z',dark)+s('M32 20L39 31L33 32Z',ivory);
  if(t==='fox')return p('M28 43L16 11L44 33Z',ink)+s('M25 23L38 34L30 35Z',pink);
  if(t==='floppy'||t==='pig')return p('M42 31L20 26L13 50L25 55L32 42Z',dark);
  if(t==='tufts')return p('M27 40L20 9L41 33Z',c)+l('M23 22l-7 -14M24 19L24 9',ink,3);
  if(family('cat','dog')||is('tusks','mask','mink'))return p(f==='pig'?'M29 43L15 23L42 32Z':'M27 42L24 15L44 33Z',c)+s('M30 36L29 25L39 34Z',pink);
  if(tall||f==='ox')return p('M35 42L19 37L13 26L26 26L38 32Z',c)+l('M23 32l8 3',dark,3);
  const r=is('puff','monkey','rat')?12:is('blunt','otter','hippo','polar','mole')?6:9;
  return circle(30,32,r,is('panda','mask')?a:c,3.5)+circle(30,32,r*.54,is('panda','polar')?dark:pink);
 }
 function tail(side){
  const path=side?'M27 66Q6 63 10 36':'M50 62Q55 82 37 85';
  if(is('rat','sacs','sores')&&small)return cord(side?'M21 61Q2 63 7 42Q10 31 17 36':'M49 68Q75 88 51 93Q40 95 35 86',pink,3);
  if(t==='paddle')return side?p('M28 63Q-3 44 8 29Q24 16 28 63Z',dark)+l('M10 38L22 46M13 46L19 34',a,2):p('M43 61Q25 91 45 94Q64 91 53 61Z',dark);
  if(is('curl','puff')&&small)return cord(side?'M24 59Q3 42 19 22Q29 12 37 23':'M49 70Q17 46 31 33Q38 23 47 32',c,15);
  if(is('mask','monkey','otter','mink')&&family('mouse','ape'))return cord(path,dark,t==='monkey'?4:10)+
    (t==='mask'?l(side?'M11 43l7 -2M14 53l7 -3':'M45 72l10 -3M43 79l8 5',ink,4):'');
  if(is('giant','fox','fluff','white','large','ruff'))return side?p('M27 61Q8 63 6 25L21 34L19 40L32 47L34 64Z',c)+s('M10 32L19 36L16 45Z',ivory):p('M47 59Q24 74 43 90L57 81L53 60Z',c)+s('M40 79L52 81L44 87Z',ivory);
  if(cat||dog)return cord(path,c,dog?9:5);
  if(f==='horse')return side?p('M31 42Q7 28 9 77L23 67Z',dark):cord('M50 61L46 87',dark,10);
  if(f==='pig')return cord(side?'M21 57Q1 55 12 44Q22 38 16 50':'M49 71Q34 54 43 53Q57 53 49 62',pink,3);
  if(!side)return f==='rabbit'?circle(50,72,8,ivory,3):cord('M51 61Q55 75 47 80',dark,4);
  return '';
 }
 function spots(side){
  if(sacs)return sac(28,54,11,a)+sac(44,47,8,a)+sac(24,69,7,a);
  if(t==='spotted'||t==='patch')return s('M21 49Q32 37 44 48L41 63L26 66Z',a)+circle(55,66,6,a);
  if(t==='stripes')return p('M22 50L29 66L29 47L39 58L39 45L49 57L48 43',ink,2);
  if(t==='quills')return p('M17 65L6 39L18 45L11 20L32 38L33 18L44 35L56 19L53 49Z',bone,3);
  if(t==='plates')return l('M22 50L28 75M30 46L37 76M39 44L46 75M48 45L55 71',dark,4);
  if(t==='spikes'||t==='moss')return p('M20 54L12 35L26 41L26 24L42 37L52 20L55 49Z',a,3);
  if(is('ridge','stripe','blaze','mask','silver','panda'))return s('M20 52Q28 25 54 39L65 49L48 45L31 57Z',a);
  if(t==='hump'&&side)return p('M19 51Q32 9 55 44L54 58Z',c);
  return '';
 }
 function head(side){
  let h=side?tr(ear(),4,-3):pair(ear());
  h+=horns(side);
  const face=tall?'M26 40Q30 25 48 27Q70 25 74 41L67 64L59 76H41L32 62Z':
    heavy?'M22 42Q23 23 49 25Q77 23 78 43L73 63L59 72L36 69L21 54Z':
    'M25 42Q31 24 51 27Q73 27 75 47L69 61L54 68L32 62L24 53Z';
  h+=p(face,c);
  h+=s('M29 44Q43 24 66 34L48 35L35 45Z',light);
  if(is('beard','large','ruff','tufts','fluff','wool','spikes','white','sloth'))h+=pair(p('M28 41L15 54L23 54L18 65L30 62L37 73L38 57',t==='tufts'||dog?a:dark,2.6));
  if(is('fringe','cap','bangs','crown','unicorn','fleece','ridge','mane','long','tusks','moss')&&f!=='trunk'){
   h+=p(t==='mane'||t==='long'?'M26 40L30 24L49 19L69 25L60 33L50 30L44 41L39 34Z':
      'M20 42L21 30L33 23L42 24L56 17L62 23L75 23L79 41L64 36L58 44L51 36L39 42L34 37Z',
      is('tusks','cap','mane','ridge','fringe')?dark:light,3);
  }
  if(is('unicorn','crown')){
   if(t==='crown')h+=pair(p('M30 34L24 11L41 31Z',a,3));
   h+=tr(p(side?'M49 35Q57 12 80 5L68 34Z':'M42 33L53 4L59 34Z',is('crown')?a:bone,3.4),0,0);
  }
  if(is('panda','mask')&&f!=='dog')h+=pair(e(36,47,11,9,a,0));
  if(is('mask','fox','giant','white','large','puma','saber','polar')&&(cat||dog||f==='bear'))h+=s('M27 44L41 47L49 33L57 46L71 42L67 56L53 66L41 63L31 54Z',a);
  if(t==='patch')h+=e(35,43,10,13,a,0);
  if(is('stripe','blaze','mane','spotted','sentry','beard','long'))h+=s('M42 35L56 34L52 56L45 58Z',t==='spotted'?ink:ivory);
  if(is('monkey','silver','sloth'))h+=p('M27 44Q34 32 50 41Q65 32 73 46L67 57L52 66L35 60Z',a,2.5);
  if(is('stripes','tabby','mole','boss','bark'))h+=l('M36 35L42 40M48 31L49 39M63 34L57 40',t==='stripes'?ink:dark,3.2);
  if(is('wool','fleece'))h+=pair(circle(35,31,9,light,2))+circle(50,30,10,light,2);
  if(t==='moss')h+=pair(l('M27 40l-4 21M33 38l-4 11',a,3));
  if(t==='white')h+=s('M28 33L40 28L48 46L30 40ZM68 32L58 28L52 45L68 39Z','#8295a7');
  if(t==='fluff')h+=pair(p('M27 47L16 56L24 57L20 63L37 60',ivory,2.5));
  if(t==='paddle')h+=l('M32 35l7 5M67 35l-7 5',dark,4);
  if(t==='quills')h+=p('M25 40L10 22L25 27L25 10L37 23L46 8L54 21L70 10L66 27L83 20L73 39L54 28L42 34Z',bone,3);
  if(t==='blunt')h+=e(49,55,19,12,dark,0);
  if(t==='fringe'&&dog)h+=pair(p('M26 43L16 58L24 56L21 70L30 64L35 74L39 56',a,2.5));
  if(is('bangs','fringe','fleece')&&f==='ox')h+=pair(p('M22 47L17 66L23 61L25 77L32 66L36 72L37 56',c,2.8));
  if(t==='sloth')h+=pair(l('M22 51L19 67M27 61L29 72M36 30L42 23',dark,4));
  if(t==='hump')h+=pair(p('M31 37Q24 19 37 20L43 35Z',dark,2));
  if(t==='polar'||t==='sleek')h+=l('M33 39L42 43M57 43L66 39',dark,3);
  if(t==='rhino')h+=p(side?'M62 55L92 28L88 60Z':'M41 62L51 27L58 61Z',bone,3);
  if(t==='beard')h+=p('M40 64L45 85L51 78L55 83L61 63Z',a,3);
  h+=faceEyes(side);
  let muzzle='';
  if(f==='trunk')muzzle=pair(p('M41 58Q25 80 16 53Q16 85 44 72Z',bone,3))+
     p('M41 52Q52 48 59 53L60 76L72 72Q73 93 43 84Z',c)+l('M45 61h9M46 69h9M47 77h8',dark,2.5);
  else if(f==='pig'||f==='ox'||f==='horse'){
   const pig=f==='pig', y=tall?6:0;
   muzzle=tr(e(50,62,is('hippo','rhino')?24:pig?14:18,t==='hippo'?14:10,pig?pink:dark,3)+pair(l('M42 60l1 4',ink,3.6)),0,y);
   if(t==='fleece'&&f==='horse')muzzle=p('M40 55L51 63L60 55Z',ink,2)+l('M50 61v7l-6 3M50 68l5 3',ink,2);
   if(t==='hippo'||t==='tusks')muzzle+=pair(p('M38 69L26 55Q26 78 39 75Z',bone,3));
   else muzzle+=l('M51 70l5 3',blood,3);
  }else if(small||cat){
   muzzle=p('M43 56L57 56L50 62Z',is('rat','puff','mole')?pink:ink,2)+l('M50 61l-7 4M50 61l7 4',ink,2);
   if(small)muzzle+=p('M44 64H55L53 71L45 70Z',bone,1.8)+l('M49 65v4',ink,1.4);
   if(cat)muzzle+=pair(l('M44 63l1 5',bone,2.5));
   if(t==='saber')muzzle+=pair(p('M38 59L42 79L46 60Z',bone,2.4));
  }else{
   muzzle=p(side?'M38 54L68 53L65 68L44 71Z':'M34 59L42 52L60 52L66 62L59 70L43 69Z',t==='panda'?ivory:light,2.7);
   muzzle+=tr(p('M44 53H57L53 60H47Z',ink,2),side?8:0,0)+l('M42 64l5 -2 6 3 7 -2',blood,3)+l('M45 64l1 5M57 64v4',bone,2.6);
  }
  h+=tr(muzzle,side?14:0,0);
  return h+cut(side?41:30,55);
 }
 function mammal(){
  const body=p(heavy?'M15 62Q15 29 49 28Q86 31 85 68L78 82L58 87L51 84L35 89L19 80Z':
   'M24 63Q21 28 54 34Q82 40 76 78L64 87L53 83L37 89L26 81Z',c);
  const shadow=s('M26 63Q53 85 74 60L72 77L64 83L52 80L37 85L29 78Z',dark);
  let front=body+shadow+ribs(36,74,.77)+head(false);
  const rear=pair(ear())+horns(false)+body+shadow+spots(false)+ribs(64,61,.8)+tail(false);
  if(sacs)front+=sac(24,29,11,a)+sac(38,23,8,a)+sac(72,57,9,a);
  if(t==='sores')front+=sac(53,29,7,a);
  if(t==='paddle')front+=p('M43 63H56V77H43Z',bone,2)+l('M49 65V76',ink,2);
  if(t==='spikes')front+=pair(p('M26 35L14 16L31 23L35 39Z',a,3))+pair(p('M36 62L40 79L44 64Z',bone,2));
  if(t==='pig')front+=circle(34,37,4,blood);
  if(t==='silver')front+=pair(p('M25 42Q7 45 10 77L25 71Z',dark));
  if(t==='sacs'&&f==='ox')front+=sac(69,23,9,a);
  const shoulder=heavy?'M12 65L16 44Q28 23 54 27Q76 30 78 63L71 81L56 87L42 82L26 87L14 78Z':
    tall?'M15 67Q14 44 34 43L49 44L58 27L72 26L76 74L65 86L49 79L33 85L18 79Z':
    small?'M12 71Q14 35 40 37Q68 38 77 73L65 82L30 84L14 79Z':
    'M15 63Q20 41 36 44L54 42L70 33L77 76L63 84L45 79L26 85L15 78Z';
  let side=tail(true)+p(shoulder,c)+s('M18 60Q33 75 70 65L70 78L60 81L45 76L28 81L18 77Z',dark)+spots(true)+
    ribs(34,62,.87)+l('M20 67l6 -13M44 76l3 -10',ink,2);
  side+=tr(head(true),f==='trunk'||t==='rhino'?20:tall?28:26,tall?1:small?18:10,.79);
  if(t==='white')side+=l('M24 51L30 59L36 49L42 55',dark,4);
  if(is('mane','long','hump')&&f==='horse')side+=l('M40 49L51 33L56 24',dark,5);
  if(t==='fluff')side+=p('M54 40L44 48L48 57L54 53L59 60L61 43Z',ivory,2);
  if(t==='sloth')side+=l('M21 76L19 85M26 76L25 87M31 77L31 85',bone,3);
  return poses(front,side,rear);
 }
 function bird(){
  const long=is('bend','swan','goose','spear','tuft','shag','casque','bald');
  const neck=is('casque','shag')?a:t==='bald'?pink:t==='duck'?a:long&&t!=='bend'?ivory:c;
  const bill=is('bend','quail','tux','crow','bald')?ink:t==='hook'?bone:'#ef9a3f';
  function draw(side,rear){
   let fan='';
   if(is('fan','eyes'))for(let i=-3;i<=3;i++){
    const x=50+i*11,y=17+Math.abs(i)*8;
    fan+=p('M42 61L'+(x-8)+' '+(y+9)+'Q'+x+' '+(y-17)+' '+(x+9)+' '+(y+10)+'L58 62Z',t==='eyes'?'#43855d':dark,2.5)
      +circle(x,y+7,5,t==='eyes'?bone:light)+circle(x,y+7,3,t==='eyes'?'#315386':c);
   }
   const body=e(49,64,29,21,c)+s('M23 64Q48 82 76 61Q74 82 48 82Q28 82 23 64Z',dark);
   const wing=p(is('tux')?'M34 44Q10 47 12 81L27 71L36 53Z':'M40 46Q10 46 14 79L24 76L25 81L37 71Z',dark,3)+l('M23 59L20 68M30 56L26 68',light,2.5);
   const tail=side?p(t==='hook'?'M34 57L4 89L43 74Z':'M31 62L6 37L9 61L23 73Z',t==='hook'?'#326fa2':dark,3):'';
   let bodyArt=fan+tail+body;
   if(is('blue','bib','tux','quail','crow','hook'))bodyArt+=e(49,64,19,18,t==='crow'?dark:a,0);
   if(long){
    const spine=t==='bend'?'M48 68Q68 52 43 44Q29 27 53 24':t==='swan'?'M48 67Q32 42 56 25':'M49 64L50 26';
    bodyArt+=tr(cord(spine,neck,t==='spear'?10:14),side?13:0,0);
   }
   bodyArt+=(side?tr(wing,5,3):pair(wing))+(rear?ribs(56,68,.7):ribs(side?43:38,69,.67));
   let h=e(50,34,long?15:21,long?14:19,neck);
   if(t==='casque')h+=p('M37 28L48 9Q65 8 60 27Z','#9a653e')+l('M54 48v13',blood,5);
   if(t==='comb')h+=p('M34 22L35 11L45 16L52 5L59 15L67 11L64 25Z',a,3);
   if(t==='quail')h+=l('M54 21Q45 3 64 9',ink,5)+l('M33 26Q48 15 66 26',a,3);
   if(t==='shag'||t==='tuft')h+=p('M37 26L31 13L45 18L51 9L59 21Z',c,2.7);
   if(t==='eyes')h+=l('M50 26L40 7M50 26L51 6M50 26L61 9',ink,2.5)+circle(40,7,3,a)+circle(51,6,3,a)+circle(61,9,3,a);
   if(t==='spear')h+=p('M60 23L23 16L37 27Z',ink,2);
   if(t==='fan'||t==='comb')h+=e(47,51,6,11,a,2);
   if(t==='tux'||t==='hook'||t==='bib')h+=pair(e(41,35,9,11,ivory,0));
   if(!rear){
    if(!side)h+=eye(41,33,4.4);
    h+=eye(side?56:59,33,4.4);
    const beak=is('hook','bend','bald')?'M39 40Q57 31 66 44L56 57L52 46L42 49Z':
       is('duck','swan','goose')?'M38 40L54 37L65 45L60 50H40Z':
       t==='spear'&&side?'M42 38L79 41L43 46Z':'M39 40L51 36L63 43L50 51Z';
    h+=tr(p(beak,bill,2.6),side?14:0,0);
    h+=cut(long?40:35,42);
   }else h+=l('M42 39L52 44L59 39',dark,3);
   return bodyArt+tr(h,side?(t==='spear'?4:13):0,long?-6:4);
  }
  return poses(draw(false,false),draw(true,false),draw(false,true));
 }
 function insect(){
  function draw(side,rear){
   const larva=t==='larva',crab=f==='crab',queen=t==='queen',cent=t==='centipede';
   let z='';
   if(!larva)for(let i=0;i<(cent?5:3);i++){
    const y=(cent?21:32)+i*(cent?12:18);
    z+=pair(cord('M41 '+y+'L18 '+(y-11)+'L6 '+(y+6),dark,4));
   }
   if(queen||t==='locust')z+=pair(p('M42 62Q-2 31 16 9Q32 10 47 50Z',a,3)+l('M23 23L41 48',dark,2));
   const seg=cent||larva?5:3;
   for(let i=0;i<seg;i++){
    const y=seg===5?21+i*13:25+i*18;
    z+=e(50,y,(larva?13:cent?18:26)+i,cent||larva?13:20,i%2?dark:c,3.2)+s('M36 '+y+'l11 -7 14 2 -13 4Z',light);
   }
   if(crab)z+=t==='spiral'?circle(50,33,27,bone,3.5)+l('M64 43Q40 60 34 35Q33 12 58 21Q68 35 52 37L48 32',dark,5):
     p('M23 43L18 26L37 12L56 17L75 11L82 39L57 56Z',c)+l('M37 16l9 14 -6 16M46 30l20 5',dark,3);
   if(crab||is('queen','spider'))z+=pair(p('M28 74Q5 85 7 56L16 62L20 47Q35 52 28 74Z',light,3));
   if(queen)z+=p('M25 44L24 14L43 27L51 5L60 27L76 14L74 44Z',a,3.4);
   if(t==='beetle')z+=p('M28 40Q25 6 50 10Q76 6 73 40Z',a)+l('M50 11V41',ink,3);
   z+=ribs(37,36,.66);
   if(!rear)z+=e(50,66,larva?18:23,16,c)+eye(37,63)+eye(63,63)+
      pair(p('M33 73Q31 91 48 93L40 74Z',bone,2.6))+
      (is('spider','queen')?eye(48,56,3.5)+eye(55,56,3.5):'');
   else z+=l('M43 57L51 63L58 56M44 70l8 5 7 -6',light,3);
   return side?'<g transform="rotate(-90 50 50)">'+z+'</g>':rear?'<g transform="rotate(180 50 50)">'+z+'</g>':z;
  }
  return poses(draw(false,false),draw(true,false),draw(false,true));
 }
 function strange(){
  function draw(side,rear){
   const shell=f==='turtle',frog=f==='frog',seal=f==='seal',snake=f==='snake',snail=f==='snail';
   const flipper=p('M34 44Q8 41 6 77L20 68L29 70L37 57Z',dark,3.2);
   let body='';
   if(snake){
    body=p('M16 67Q36 49 72 62Q86 65 94 50Q98 78 74 82L33 87Q4 85 16 67Z',c)+l('M26 75Q43 67 71 73',dark,4)
        +tr(p('M43 69Q16 44 27 28Q50 4 73 28Q86 46 56 70Z',c)+l('M35 32L51 41L64 32M40 47L52 54L61 48',a,4),side?12:0,0);
   }else if(snail){
    body=p('M5 75L36 60L81 50L91 81Q29 91 5 75Z',dark)+circle(39,50,30,c,4)+
     l('M46 72Q7 67 21 36Q44 13 55 43Q57 63 35 54L34 45',a,5);
   }else if(shell){
    body=pair(flipper)+e(50,55,32,29,dark)+p('M21 60L31 31L49 25L69 30L80 58L62 77L39 77Z',c)+
     l('M30 32L41 45L60 45L70 31M41 45L36 60L44 70M36 60L24 59M61 45L66 59L56 72M65 59L77 58',a,3.5);
   }else if(frog){
    body=pair(e(29,63,21,17,c))+e(50,57,27,26,a)+pair(p('M37 58L19 83L39 76Z',c,3));
   }else{
    body=(side?cord('M37 62Q4 75 8 34',dark,8):pair(flipper))+e(50,60,34,23,c)+s('M19 60Q52 81 80 61Q56 96 27 74Z',dark);
    if(t==='sail'||t==='gator')body+=p('M17 50L21 29L31 38L40 20L52 35L64 21L73 47Z',a,3);
    if(t==='dots')body+=circle(25,59,4,a)+circle(34,48,4,a)+circle(42,58,3,a);
    if(t==='mane')body+=pair(p('M40 24L18 38L26 40L15 61L36 56Z',a,2.5));
   }
   if(rear)return body+ribs(40,57,.77)+l('M40 69l9 5 12 -4',dark,3);
   let h=seal?e(50,44,25,23,c):p(frog?'M16 53L27 30H72L85 54L66 64H34Z':'M24 44L40 30H63L78 47L70 61L37 63Z',c);
   if(snail)h+=pair(cord('M40 44L34 17',c,4)+eye(34,17));
   else if(frog)h+=pair(circle(31,33,12,c,3)+eye(31,33,6.5));
   else if(!side)h+=eye(35,46)+eye(65,46);
   else h+=eye(64,45);
   if(t==='wart')h+=sac(48,44,5,a)+sac(57,38,4,a);
   if(seal)h+=e(50,57,17,10,light,2)+p('M43 52H57L50 59Z',ink,2);
   if(t==='tusks')h+=pair(p('M36 58L39 82L46 61Z',bone,3));
   if(side&&f==='lizard')h+=p('M58 51L85 48L89 57L60 65Z',c,3);
   h+=l('M34 55Q52 65 68 55',blood,3)+l('M43 60l2 5M58 60l1 5',bone,2.6);
   return body+tr(h,side?30:seal?0:7,snail?19:shell?27:seal?-5:snake?-2:8,side?.72:seal?1:.86)+ribs(side?33:35,68,.68);
  }
  return poses(draw(false,false),draw(true,false),draw(false,true));
 }
 function dryad(){
  const sprig=pair(p('M50 40Q14 41 14 15Q36 13 50 40Z',a,3)+l('M24 23l19 11',dark,2));
  const growth={
    sprout:sprig,logs:pair(p('M40 47L18 18L29 8L49 40Z',c)+circle(25,14,8,a,3)),
    berry:sprig+circle(42,20,8,a,3)+circle(58,16,8,a,3)+circle(52,30,7,a,3),
    flower:sprig+pair(e(42,19,8,13,a,2))+circle(50,24,7,bone,2),
    pod:p('M49 42Q14 22 50 5Q87 22 49 42Z',a)+l('M49 9V33',blood,4),
    basket:p('M19 18H81L72 48H28Z',a)+l('M25 27H75M28 36H72M39 20L42 38M60 20L57 38',dark,3),
    claws:pair(p('M38 48Q10 41 13 8L35 24Z',a))+pair(p('M33 56L8 79L31 72Z',a)),
    bark:pair(p('M44 51L13 29L16 10L48 24Z',dark)+p('M27 59L8 43L14 72L29 81Z',a))
  }[t];
  const body=p('M20 64L29 33L54 25L76 41L79 76L61 85L51 79L34 86L19 78Z',c)+l('M33 41L26 70M52 37L43 67M66 47L68 73',dark,4);
  const mask=p('M27 43Q50 21 73 43L67 61L50 74L32 61Z',light)+eye(36,48)+eye(64,48)+l('M43 61l6 -3 7 3',blood,4);
  return poses(body+growth+mask+ribs(32,72,.6),body+tr(growth,-4,6,.94)+tr(mask,34,14,.8)+ribs(36,62,.8),body+growth+ribs(53,60,.85));
 }
 if(f==='bird')return bird();
 if(family('bug','crab'))return insect();
 if(f==='plant')return dryad();
 if(family('seal','lizard','turtle','frog','snake','snail'))return strange();
 return mammal();
};
