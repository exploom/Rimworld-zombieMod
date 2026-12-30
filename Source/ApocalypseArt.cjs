// The outer profile, eye colour and damaged clothing cue the attack before it begins.
module.exports=({angles,fill:F,dot:D,line:L,eye,both,g,ink,tear})=>{
 const bone='#f1d9ac', red='#9f3e37', cyan='#75e4ee', lime='#cbea51', gold='#ffbd50', pink='#fd7673';
 const pair=(s,side)=>side?s:both(s);
 const spike=F('M26 58L5 37L29 45L17 20L38 43Z',bone,3);
 const sac=(x,y,r,c)=>D(x,y,r,c,3)+D(x-r*.3,y-r*.35,r*.28,'#fff9cc',0);
 const horns=F('M41 39Q9 45 10 9L23 23L34 16Z',bone)+L('M18 26L24 20M25 33L31 21',ink,2);
 const claw=F('M22 53Q3 66 9 87L15 77L20 92L24 76L30 87L33 61Z','#92aaa2',3);
 const specs=[
  ['Clinger','#467460','#8cb99a','#b0ffd0',23],
  ['Shade','#393556','#7f789e','#dc96fd',20],
  ['Sapper','#966231','#958578',gold,31],
  ['Thornback','#823c45','#a49984',pink,29],
  ['Feeder','#7f493a','#afa371',gold,30],
  ['Vaulter','#317576','#95a99d',cyan,20],
  ['Spitter','#58752c','#93b445',lime,25],
  ['Husk','#947c66','#d5c09a','#fffada',22],
  ['Smoker','#49505a','#959fa5','#ff9947',30],
  ['Hooktongue','#80405c','#ac7e90',pink,24],
  ['Static','#255977','#84bcc4',cyan,23],
  ['Sunscar','#a74a29','#573b34',gold,28],
  ['Ram','#774b36','#978f81','#ff602e',38],
  ['Conductor','#564069','#b493bb','#fba4ec',26],
  ['Broodmother','#385e52','#729787','#ffb774',35]
 ];
 for(const [id,coat,skin,glow,width] of specs){
  function pose(side,rear){
   let back='',front='',cap='',jaw='',chest='',face='';
   const mirror=s=>pair(s,side), w=side?width*.8:width;
   const head=side?'translate(12 2)':'';
   const tor=F('M'+(50-w)+' 86 Q'+(44-w)+' 41 47 40 Q'+(59+w)+' 37 '+(50+w)+' 84 L62 91 L54 86 L44 93 L37 87Z',coat)+
     F('M'+(51-w)+' 63 Q42 85 '+(50+w)+' 58 L'+(48+w)+' 81 L59 86 L50 83 L44 89 L'+(52-w)+' 82Z','#161a273d',0)+
     L('M41 64L49 68L59 62M48 70L48 81',ink,2)+tear(37,72);
   const skull=F('M30 29Q27 11 47 11L59 13L69 21L71 39L64 45L60 55L43 55L36 49L29 45Z',skin)+
     F('M31 32L39 40L52 46L68 32L65 43L57 53L43 52L34 44Z','#23192346',0)+
     L('M37 20L43 17L48 19','#fffce66b',3);
   if(rear) face=F('M30 22Q49 3 69 24L66 37L55 42L44 40L32 37Z',coat,3)+tear(52,27);
   else face=(side?'':eye(40,33,glow))+eye(side?64:61,33,glow)+
     L(side?'M56 46L66 44':'M41 46L47 44L52 47L59 44',ink,4)+L(side?'M61 46v4':'M45 46v4M55 46v3',bone,2);
   switch(id){
    case 'Clinger':
     front=mirror(claw+L('M12 77L14 91M23 75L25 87',glow,2));
     jaw=L('M43 49Q39 60 44 67M56 49Q51 56 55 61',glow,3);break;
    case 'Shade':
     back=F('M12 86L21 45L18 27L44 3L70 15L80 49L88 94L65 78L62 96L46 75L27 91L29 72Z',coat);
     cap=F('M25 41L24 22L45 5L66 11L75 34L54 23L36 27L29 47Z','#514971')+L('M33 20L46 11L58 15',glow,2);
     chest=F('M22 42L67 55L55 66L31 58Z','#70659a',3);break;
    case 'Sapper':
     cap=F('M25 27Q27 7 48 7Q70 6 73 25L77 29L23 29Z','#dd9139')+L('M44 11V23M54 10V23',ink,3);
     jaw=F('M33 42L45 47L51 42L60 47L70 41L61 62L44 60Z','#697681',3)+L('M42 50l4 7M51 50l2 7M60 49l-1 8',bone,3);
     front=mirror(F('M21 51L32 60L22 83L10 74Z','#9da3a4',3)+L('M17 63l9 6',ink,4));break;
    case 'Thornback':
     back=mirror(spike+F('M27 70L5 61L25 55Z',bone,3));
     cap=F('M36 17L35 4L46 14L58 3L62 19Z',bone,3);
     chest=mirror(F('M33 70L29 51L42 66Z',bone,2));break;
    case 'Feeder':
     jaw=F('M32 40L45 44L53 40L68 41L65 64L55 72L37 65Z',red)+F('M39 48L63 47L56 63L43 60Z',ink,2)+
      L('M43 47v5M52 47v7M60 46v4M48 60v-4M55 61v-3',bone,3);
     chest=L('M31 59L39 79M59 57L65 83',red,6);break;
    case 'Vaulter':
     back=mirror(F('M36 48L12 28L7 36L31 69L17 86L25 94L46 67Z',skin)+L('M17 39L31 54',cyan,3));
     cap=F('M31 26L26 4L49 13L54 6L66 24Z','#2b5960',3);
     chest=L('M32 55L49 71L67 52',cyan,4);break;
    case 'Spitter':
     front=mirror(sac(26,52,11,lime)+sac(23,66,6,'#82b43a'));
     jaw=sac(52,47,10,'#698437')+D(54,47,6,ink,1)+L('M50 51L49 64M57 53L60 71',lime,4);
     cap=sac(36,17,6,lime);break;
    case 'Husk':
     cap=F('M31 18L45 7L61 11L72 22L62 28Z',bone,3)+L('M31 39L66 29',bone,5);
     chest=L('M31 59L64 72M32 73L64 58M38 83L63 77',bone,5);
     jaw=L('M40 44L55 47L64 43',ink,3)+L('M46 42v8M55 43v7',red,2);break;
    case 'Smoker':
     back=mirror(F('M20 63L10 23L24 21L37 60Z','#49444a')+L('M13 26L24 24',gold,4)+D(16,15,9,'#a7abb8',2)+D(25,10,6,'#78818c',2));
     jaw=F('M40 39L60 39L66 50L53 61L40 54Z','#34404b',3)+D(56,50,6,'#c18b4c',2)+L('M53 49h6',ink,2);break;
    case 'Hooktongue':
     jaw=D(54,46,8,ink,2)+L('M54 46Q47 73 70 75Q90 75 87 56',ink,11)+L('M54 46Q47 73 70 75Q90 75 87 56',pink,5)+F('M88 46L78 58L91 61Z',bone,2);
     if(side) jaw=g(jaw,'translate(7 4) scale(.85 .95)');
     cap=L('M35 22L41 16L49 20',red,4);break;
    case 'Static':
     back=mirror(L('M28 56L11 24',ink,9)+sac(12,22,7,cyan)+L('M13 23L6 36L18 34L9 50',cyan,4));
     chest=F('M52 50L35 73L48 70L44 89L65 62L53 65Z',cyan,3);
     cap=F('M33 19L39 8L61 9L69 22Z','#4681a4',3);break;
    case 'Sunscar':
     back=mirror(F('M30 60L9 46L25 43L14 21L35 39Z','#d76426',3));
     cap=L('M50 12L44 23L52 29L48 38L59 49',gold,3);
     chest=L('M33 53L46 65L43 77L58 85M46 65L62 61L66 51',gold,4);break;
    case 'Ram':
     back=mirror(horns);
     front=mirror(F('M9 55L22 40L39 49L32 68L11 75Z','#75716d')+L('M14 55L30 50',bone,3));
     cap=F('M23 31L28 14L50 6L72 13L76 31L54 25L49 32L43 25Z','#85878a')+L('M48 12V23',bone,4);
     jaw=mirror(F('M41 52L28 40L33 60L44 60Z',bone,3));break;
    case 'Conductor':
     back=mirror(L('M26 64Q-3 48 22 21',ink,8)+L('M26 64Q-3 48 22 21',glow,3)+sac(22,20,6,pink));
     cap=F('M29 24L23 6L43 16L50 3L60 15L74 5L69 26Z','#b44b79',3);
     chest=mirror(L('M25 46L44 72L43 91',glow,5));
     jaw=D(51,47,9,ink,2)+D(51,48,5,glow,1);break;
    case 'Broodmother':
     back=mirror(F('M35 45Q10 41 16 13L7 35L25 68Z',bone,3)+sac(21,49,13,'#a56c45'));
     front=mirror(sac(23,70,12,'#ce8848')+sac(35,82,9,gold));
     cap=mirror(F('M32 23L24 7L45 17Z',skin,3));
     jaw=F('M36 44L44 61L48 47L56 48L61 62L66 42Z',bone,2);break;
   }
   let mask=skull+face+cap+(rear?'':jaw);
   if(rear && id==='Hooktongue') back+=L('M60 42Q92 52 70 80',pink,6);
   const sideArm=side&&!['Ram','Clinger','Sapper'].includes(id)?F('M31 53L47 57L55 79L45 85L31 73Z',coat,3)+tear(39,64):'';
   return back+tor+chest+g(mask,head)+sideArm+front;
  }
  angles(id,pose(false,false),pose(true,false),pose(false,true));
 }
};
