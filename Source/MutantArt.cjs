// Nightwatch silhouettes are drawn directly at game scale. South faces the player.
module.exports=({sprite,fill,dot,line,ink,expandedOnly=false})=>{
 const bone='#f1d99b', blood='#8a3937', flesh='#9fa77b', dark='#425250', pale='#b4be90', hot='#ff6036', gold='#ffd862';
 const g=(svg,t)=>'<g transform="'+t+'">'+svg+'</g>', mirror=s=>g(s,'translate(100 0) scale(-1 1)');
 const both=s=>s+mirror(s), shade=(d,c)=>fill(d,c,0);
 const eye=(x,y,c=hot)=>dot(x,y,5,ink,1)+dot(x,y,2.7,c,0)+dot(x+1,y-1,.95,'#fff9cc',0);
 const tear=(x,y)=>g(fill('M-6 -5L3 -7L7 2L-2 8L-7 3Z',blood,2)+line('M-4 -3l7 -1M-3 2l6 -1',bone,2.4),'translate('+x+' '+y+')');
 const angles=(name,front,side,rear)=>{
   for(const [face,art] of Object.entries({north:rear,east:side,south:front,west:mirror(side)})) sprite(name+'_'+face,art);
 };
 require('./ApocalypseArt.cjs')({angles,fill,dot,line,eye,both,g,ink,tear});
 if(expandedOnly) return;
 for(const type of ['Brute','Runner','Burster','Screamer','BeastHunter']){
  const brute=type==='Brute', run=type==='Runner', pop=type==='Burster', shriek=type==='Screamer', hunter=type==='BeastHunter';
  const jacket=brute?'#626a80':run?'#972f34':pop?'#426256':shriek?'#604768':'#816438';
  const skin=brute?'#868d87':pop?'#acb55a':run?'#c79475':shriek?'#c4afa1':flesh;
  const glow=pop?'#c1ff36':hunter?'#5df5c2':shriek?'#ff8ae3':hot;
  const bulb=(x,y,r)=>dot(x,y,r,'#70932e',3)+dot(x-r*.12,y-r*.18,r*.68,'#beea36',0)+dot(x-r*.26,y-r*.4,r*.24,'#f6ffbc',0);
  const draw=(side,back)=>{
   let body=fill(pop?'M28 39Q9 47 13 74Q15 91 48 93Q87 92 87 70Q86 36 61 36Z':
    brute?'M6 49L17 33L42 27L73 30L91 44L91 68L79 75L74 89L58 88L50 94L27 89L23 76L8 68Z':
    'M24 83Q18 50 36 39L65 41Q79 49 75 84L64 90L56 85L47 92L30 88Z',jacket,4);
   body+=shade('M26 66Q48 83 73 64L71 82L62 87L53 82L46 88L29 85Z','#2c363f');
   if(brute)body+=both(fill('M7 59L12 42L27 35L31 46L26 68L17 73L8 68Z','#909996',4)+line('M12 58l12 -6M13 64l9 -4',dark,3))+line('M38 66l12 9 14 -10',bone,5);
   if(run) body+=line('M28 58L45 70L70 53M31 69L45 80L68 65','#f29051',4)+line('M36 46L14 40L22 53L9 57L31 64',blood,6);
   if(pop) body+=bulb(25,60,13)+bulb(46,73,15)+bulb(69,63,16)+bulb(75,42,10)+bulb(25,39,9);
   if(shriek)body+=both(fill('M27 47L9 36L16 58L30 68Z','#b678a6',3)+line('M18 47l7 10',ink,2.5));
   if(hunter)body+=both(fill('M27 48L34 62L40 50L46 66L52 50L45 41Z',bone,3))+tear(44,74);
   if(side)body+=fill(brute?'M29 54L63 54L72 46L88 50L94 64L85 76L66 72L35 78Z':'M35 54L67 58L82 47L93 54L81 67L43 70Z',skin,4)+line('M76 59l9 -6M81 64l9 -6',ink,2);
   let head=fill('M28 30Q27 10 48 10Q75 8 74 33L70 46L63 48L60 55L40 55Q26 47 28 30Z',skin,4);
   head+=shade('M30 33L37 43L49 48L60 48L57 53L41 53L31 43Z','#736651');
   if(hunter)head+=fill('M26 35L19 10L35 16Q48 5 63 14L78 9L74 33L65 24L53 28L36 25Z','#594533',4)+line('M30 22l10 -4M55 19l10 3',bone,3);
   else if(run)head+=fill('M28 27L10 19L27 17L18 7L47 12L60 8L69 20L49 19L36 26Z','#552735',3);
   else if(shriek)head+=line('M33 19L44 24L47 12M59 14L56 25',blood,3);
   else head+=fill('M27 29L28 16L37 9L60 7L72 17L61 22L49 19L37 27Z',dark,3);
   if(pop)head+=bulb(34,20,10)+bulb(49,12,7);
   if(back)head+=fill('M29 26L42 22L70 24L68 38L57 42L46 39L36 44L30 36Z',dark,2);
   else{
    if(!side) head+=eye(39,33,glow);
    head+=eye(side?65:61,33,glow);
    if(shriek)head+=g(fill('M40 43Q49 37 60 43L57 62Q50 70 43 61Z','#351921',3)+line('M44 44L48 48L51 43L55 47L57 43',bone,2)+line('M47 59Q52 55 55 59',hot,3),side?'translate(13 0)':'');
    else head+=g(line('M42 46L47 43L54 46L59 43',ink,4)+line('M46 44v4M54 46v4',bone,2.4),side?'translate(10 0)':'');
    if(brute)head+=line('M33 25l12 5M56 30l11 -6',ink,4);
   }
   return body+(side?g(head,run?'translate(21 3)':'translate(9 0)'):head);
  };
  angles(type,draw(false,false),draw(true,false),draw(false,true));
 }
 // Haunch, tail, ears and muzzle use different profiles for each family.
 for(const id of ['Hound','Cat','Hare','Rat','Bear','Boar','Woolly','Cattle','Horse','Buck','Elephant','Horn','Reptile']){
  const dog=id==='Hound',cat=id==='Cat',hare=id==='Hare',rat=id==='Rat',bear=id==='Bear',boar=id==='Boar',wool=id==='Woolly',
        cow=id==='Cattle',horse=id==='Horse',buck=id==='Buck',ele=id==='Elephant',horn=id==='Horn',liz=id==='Reptile';
  const fur=ele?'#778a89':horse?'#876047':rat?'#9b8a7a':cat?'#bb8c52':wool?'#738ca3':bear?'#5f584a':boar?'#795745':horn?'#d3cfb4':liz?'#719754':dog?'#778170':buck?'#b28b59':hare?'#c6c1a4':'#97755f';
  const ear=hare?fill('M31 40Q9 -3 26 5Q38 6 44 36Z',fur,4)+line('M26 14l10 19',blood,4):
     ele?fill('M42 39Q8 9 10 46Q12 70 38 63Z',fur,4)+shade('M36 42Q14 24 17 50L31 56Z',dark):
     liz?'':rat||bear?dot(32,31,rat?13:10,fur,4)+dot(32,31,6,blood,0):
     fill(dog||cat||horse?'M30 42L24 16L45 34Z':'M37 43L17 27L31 26L44 35Z',fur,4)+line('M32 33l4 4',blood,3);
  const horns=buck?line('M37 39L25 22L28 9M26 22L15 17L12 8',ink,9)+line('M37 39L25 22L28 9M26 22L15 17L12 8',bone,4):
    cow||wool?fill('M36 39Q13 40 14 19Q23 30 41 27Z',bone,4):'';
  const profile=(side)=>{
   let head=(side?ear+horns:both(ear+horns));
   head+=fill(horse?'M31 29L66 30L73 49L65 78L39 78L27 49Z':liz?'M21 39L53 26L73 36L85 51L69 64L32 61L21 54Z':
      'M27 42Q30 25 52 28Q75 28 75 49L68 62L52 69L34 64L25 54Z',fur,4);
   if(wool||horn) head+=fill('M24 47L22 33L36 23L56 24L67 20L80 37L76 51L67 42L56 46L49 39L41 45L34 40Z',fur,3.5);
   if(horse)head+=fill('M25 41L28 23L43 24L48 18L66 26L57 35L42 32L36 41Z','#43302b',3);
   if(cat)head+=line('M40 31L44 37M50 30V38M60 31L56 37','#77452b',3);
   if(bear)head+=fill('M28 41L24 34L35 34L46 39L51 34L69 34L75 42L60 40L50 44L40 39Z','#43342b',2);
   if(boar)head+=fill('M29 38L26 23L38 29L35 19L57 27L63 22L70 39L56 34L48 40L38 34Z','#402e2f',2);
   if(horn) head+=fill(side?'M55 36Q69 16 88 10L71 38Z':'M42 37L50 5L58 37Z',bone,3.5);
   const snout=side?14:0;
   if(!side)head+=eye(36,48);
   head+=eye(side?60:64,48);
   let nose=ele?fill('M40 54Q44 47 60 54L61 73L73 73Q69 93 43 82Z',fur,4)+line('M45 61h9M46 69h8',dark,2.5):
     boar||cow||horse?fill('M34 58L60 55Q73 62 64 74L37 74Q30 70 34 58Z','#b47c6a',3.5)+line('M42 63v4M57 62v4',ink,3):
     cat||hare||rat?fill('M43 56L56 56L50 62Z',ink,2)+line('M50 61l-4 4M50 61l6 4',ink,2):
     fill('M36 58L54 51L69 55L64 69L43 69Z',flesh,3)+fill('M45 55L61 54L55 61Z',ink,2)+line('M43 65l6 -2 7 3 7 -4',blood,3);
   if(ele||boar)nose+=both(fill('M39 65L26 55Q28 75 42 73Z',bone,3));
   else if(!horse&&!hare&&!cow)nose+=line('M45 64l2 5M55 65l1 4',bone,2.8);
   head+=g(nose,'translate('+snout+' 0)');
   head+=line(side?'M38 47l6 4M36 51l6 5':'M26 52l9 7',blood,3);
   return head;
  };
  const tail=cat||rat||dog||liz?line(liz?'M30 69Q13 73 3 48':'M31 69Q3 65 11 34',ink,rat?8:13)+line(liz?'M30 69Q13 73 3 48':'M31 69Q3 65 11 34',rat?'#c58174':fur,rat?3.5:7):
    hare?dot(19,61,10,bone,3):horse?fill('M30 45Q5 40 10 79L22 69Z',dark,4):'';
  const back=fill('M29 41Q38 25 60 34Q80 44 73 79L61 86L49 82L38 87L24 78Z',fur,4)+shade('M28 69L45 74L71 63L71 78L59 83L46 79L35 83L28 77Z',dark);
  let front=back+tear(39,73)+profile(false);
  let rear=(liz?'':both(ear+horns))+back+tear(61,65)+line(hare?'M48 65l1 9':'M50 59Q56 73 44 79',ink,10)+line(hare?'M48 65l1 9':'M50 59Q56 73 44 79',hare?bone:fur,5);
  let side=tail+fill(wool||bear||horn?'M14 78L12 52L25 31L46 27L68 36L76 77L62 86L44 81L25 85Z':
     'M16 75Q12 47 35 45L54 43L67 30L76 74L66 83L53 79L32 83Z',fur,4);
  side+=shade('M19 65Q37 75 67 62L69 77L56 76L34 80L21 75Z',dark)+tear(37,59)+line('M24 56L19 66M48 66L46 74',ink,2.5);
  if(horse)side+=fill('M43 44L57 21L71 22L56 54Z',dark,3);
  side+=g(profile(true),hare?'translate(25 3) scale(.8)':horse||buck?'translate(27 -3) scale(.79)':'translate(26 8) scale(.79)');
  if(liz){side=g(side,'translate(1 30) scale(.96 .59)'); front=g(front,'translate(0 19) scale(1 .75)');}
  angles(id,front,side,rear);
 }
 // A ragged, unidentified beast for species supplied by other mods.
 const mane=fill('M16 70L8 61L18 48L13 34L29 36L25 18L42 25L50 11L61 25L75 18L71 37L88 32L83 50L92 61L80 69L78 82L61 78L50 88L37 79L21 84Z','#526563',4);
 const ruff=both(fill('M17 53L31 44L36 66L46 75L33 73L26 64L20 66Z','#96a78b',2));
 const skull=fill('M26 40L42 30L57 35L69 34L75 48L66 57L60 70L41 70L35 58L25 54Z','#ccb98c',3.5)+
    shade('M26 42L42 33L48 48L38 58L29 52Z','#92715d')+eye(37,48)+eye(62,48)+
    fill('M45 57L51 50L55 57L51 60Z',ink,2)+line('M41 64L47 62L54 65L61 61',blood,3)+
    line('M43 63L45 69M56 65L57 70',bone,3)+line('M56 36L51 39L56 44',dark,2);
 const stride=fill('M11 66L4 48L17 50L21 35L36 39L48 23L59 35L70 33L79 56L71 75L59 84L46 78L30 85L15 81Z','#526563',4)+
    line('M23 69L37 72L42 66M26 52L36 49',dark,4)+tear(31,58);
 angles('Stray',mane+ruff+skull,stride+g(mane,'translate(33 15) scale(.7)')+g(skull,'translate(43 20) scale(.7)'),
    mane+ruff+shade('M36 30L49 40L65 31L58 52L50 62L42 52Z','#384842')+tear(51,45)+line('M49 66L55 78',ink,6));
 const coil=fill('M16 67Q36 49 72 62Q86 65 94 50Q98 78 74 82L33 87Q4 85 16 67Z','#5e875e',4)+line('M26 75Q43 67 71 73',ink,3);
 const hood=fill('M43 69Q16 44 27 28Q50 4 73 28Q86 46 56 70Z','#88a460',4);
 const jaws=fill('M31 39L43 27L58 27L69 39L59 55L41 55Z',flesh,3)+eye(39,36)+eye(61,36)+line('M42 48H58',ink,4)+line('M44 48v6M56 48v6',bone,3);
 angles('Snake',coil+hood+jaws+tear(48,64),coil+g(hood,'translate(11 0)')+g(jaws,'translate(23 0)')+tear(52,49),
    coil+hood+line('M35 32L51 41L64 32M40 47L52 54L61 48',dark,5)+tear(53,68));
 const wing=fill('M26 45L10 62L21 77L38 65Z',dark,3);
 const chicken=fill('M29 41Q29 22 51 22Q72 22 70 44L80 70L66 82L40 84L23 67Z',flesh,4)+fill('M35 23L34 13L46 18L53 7L58 19L68 17L64 28Z',blood,3);
 const beak=fill('M39 44L50 38L62 46L51 57Z','#d7923f',3);
 angles('Bird',both(wing)+chicken+eye(38,37)+eye(63,37)+beak+tear(42,67),
    fill('M32 53L6 36L13 68L35 74Z',dark,4)+chicken+eye(60,36)+fill('M69 41L91 50L70 54Z',gold,3)+g(wing,'translate(13 1)')+tear(51,63),
    both(wing)+chicken+fill('M24 66L36 56L48 63L58 54L76 69L57 82L37 80Z',dark,3)+tear(60,44));
};
