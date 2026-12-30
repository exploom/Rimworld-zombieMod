// Small original vector sprites. Run from the project root with @resvg/resvg-js installed.
const {Resvg}=require('@resvg/resvg-js'), fs=require('fs');
const dir='Nightwatch/1.7/Textures/Nightwatch/';
const ink='#171d21', grey='#728487', dk='#39474a', silver='#bbcac6', teak='#875237', oak='#c4905f', sand='#ffbd55', orange='#e55b30', teal='#4adac0', violet='#b897ff';
const row=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('');
const box=(x,y,w,h,c,r=2,b=4)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${c}" stroke-width="${b}"/>`;
const dot=(x,y,r,c,b=3)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke-width="${b}"/>`;
const line=(d,c=ink,w=4)=>`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}"/>`;
const fill=(d,c,b=4)=>`<path d="${d}" fill="${c}" stroke-width="${b}"/>`;
function sprite(name,body){
 const svg='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 100 100" stroke="'+ink+'" stroke-linecap="round" stroke-linejoin="round">'+body+'</svg>';
 fs.writeFileSync(dir+name+'.png',new Resvg(svg).render().asPng());
}
if(process.argv.includes('--mutants')) return require('./MutantArt.cjs')({sprite,fill,dot,line,ink,expandedOnly:true});
const plate=box(5,9,90,82,dk,8)+box(10,12,80,64,grey,4)+line('M16 18H84',silver,3);
const bolts=[[18,22],[82,22],[18,66],[82,66]].map(([x,y])=>dot(x,y,3,silver,2)).join('');
const boards=row(5,i=>box(4+i*18,9,19,82,i%2?oak:teak,3,3));
const cross=fill('M42 21H58V39H76V55H58V73H42V55H24V39H42Z','#fff6d6',2);
require('./FortArt.cjs')({sprite,row,box,dot,line,fill,ink,grey,dk,silver,teak,oak,sand,orange,teal,plate,bolts});
if (process.argv.includes('--fortress')) return;
sprite('Serum',box(27,19,46,70,dk,10,5)+box(32,35,36,43,teal,5,2)+box(29,9,42,17,orange,3)+box(37,40,6,16,'white',2,0)+'<g transform="translate(22 32) scale(.56)">'+cross+'</g>');
sprite('Palisade',box(0,0,100,100,teak,0)+row(4,i=>dot(13+i*25,48,15,oak)+dot(12+i*25,46,7,teak,2))+line("M0 16H100M0 81H100",ink,7));
sprite('Wall',box(0,0,100,100,dk,0)+box(1,2,98,72,grey,4)+box(7,9,86,54,'#899798',4,2)+line('M13 15H84',silver)+bolts);
sprite('Board',boards+fill('M7 68L88 14L94 30L14 84Z',oak)+dot(17,70,3,grey)+dot(82,28,3,grey));
sprite('Security',plate+bolts+box(12,33,76,24,dk)+line('M24 44H76',sand,7));
sprite('Blast',plate+row(3,i=>box(17+i*23,15,20,60,silver,2,3))+box(10,35,80,23,ink)+row(4,i=>line('M'+(17+i*18)+' 53l10 -13',sand,8)));
sprite('Spikes',box(8,47,84,29,teak)+row(4,i=>fill('M'+(8+i*22)+' 68l10 -52l9 52Z',oak)+dot(18+i*22,59,3,teak,2)));
sprite('Wire',line('M8 18V82M92 18V82',dk,11)+row(4,i=>dot(22+i*18,48,19,"none",5)+line('M'+(14+i*18)+' 23l12 13m0 -13l-12 13',silver,3))+line("M5 71L95 48",ink));
sprite('Trench',box(0,4,100,92,teak,5)+box(2,22,96,59,'#2f2926',3)+row(5,i=>box(i*20,6,20,19,oak,5,2)+box(i*20,76,20,19,oak,5,2))+line('M5 40H95M5 52H95',teak));
sprite('Fence',row(3,i=>line('M6 '+(21+i*26)+'H94',grey,8))+box(6,10,13,80,dk)+box(81,10,13,80,dk)+fill('M52 10L25 56H48L40 90L77 37H56L65 10Z',sand));
sprite('Alarm',line('M9 16V85M91 16V85',teak,10)+line('M9 30Q50 57 91 30',silver,5)+row(3,i=>box(21+i*21,34+(i%2)*9,17,30,i===1?orange:silver,4,3)));
sprite('Flare',box(12,34,76,52,dk,9)+row(3,i=>box(14+24*i,38,24,42,orange,4,3))+fill('M53 74Q25 72 37 37L46 50L56 12Q91 69 53 74Z',sand));
sprite('Piston',plate+bolts+dot(50,43,25,dk)+dot(50,43,18,silver)+line('M42 43H58M50 35V51',orange,7));
sprite('Tower',line('M26 90L69 32M74 90L31 32',ink,12)+line('M26 90L69 32M74 90L31 32',oak,5)+box(15,18,70,37,teak)+box(20,24,60,19,ink)+line('M50 24V43',oak,6)+fill('M4 21L50 4L96 21Z',grey));
sprite('UV',box(35,43,30,46,grey)+box(9,13,82,51,dk,6)+row(4,i=>box(15+18*i,19,15,37,violet,5,2)+line('M'+(22+18*i)+' 24v26','#f5e4ff',5)));
sprite('Motion',box(20,66,60,17,dk)+box(39,32,22,42,grey)+dot(50,36,29,dk)+dot(50,36,19,teal)+dot(50,36,10,ink)+dot(55,30,5,'white',0));
const symbols={Home:fill('M22 48L50 22L78 48H70V73H57V52H44V73H30V48Z',oak),Market:box(24,37,52,32,sand)+line('M34 36L41 24H59L66 36',sand,6),Factory:fill('M21 70V43L39 32V43L55 32V43H63V23H75V70Z',silver),Hospital:cross,Rescue:cross+dot(75,25,10,teal),Station:fill('M50 22L74 30Q75 62 50 76Q25 62 26 30Z',sand),Base:fill('M50 16L59 38L82 40L64 54L69 78L50 64L31 78L36 54L18 40L41 38Z',orange),City:box(18,39,22,33,grey)+box(38,20,24,52,silver)+box(62,32,18,40,grey)};
for(const [k,v] of Object.entries(symbols))sprite('Map'+k,dot(50,50,44,ink,5)+dot(50,50,40,k==='Rescue'?'#a62f23':dk,3)+v);
for(const facing of ['north','east','south','west']){
 let side=facing==='east'||facing==='west', back=facing==='north';
 let coat=fill('M25 86Q18 52 34 46L62 44Q76 49 75 80L69 88L58 85L47 90L36 86Z','#4d645d',4)+fill('M30 51L54 64L67 46L56 43Z','#9e4b31',3)+line('M39 69L47 74M38 75L42 78',dk,3);
 let head=fill('M29 29Q31 8 51 11Q73 10 73 33L71 47L63 50L59 57L42 56Q26 50 29 29Z','#a7ad85',4)+fill('M28 34L26 23L32 14L47 8L66 12L72 21L56 18L50 25L38 22L34 35Z',dk,3);
 if(back) head+=fill('M29 26L70 22L67 42L54 39L47 43L34 38Z',dk,2);
 else {head+=dot(side?64:40,35,5,ink,2)+dot(side?65:41,35,2,sand,0)+line('M51 48L56 46L62 49',ink,3); if(!side)head+=dot(62,34,6,ink,2)+dot(62,34,2,sand,0)+line('M35 40l8 6','#87482f');}
 if(side)coat+=fill('M39 54L67 56L81 51L89 57L77 66L45 69Z','#929675',4);
 sprite('Risen_'+facing,(facing==='west'?'<g transform="translate(100 0) scale(-1 1)">':'<g>')+coat+head+'</g>');
 const collar=fill('M37 50L38 43L43 45L47 41L53 44L59 42L61 49L54 55L46 53Z','#742f28',3)+line('M44 49L48 50M54 47L53 52','#c57854',2);
 sprite('Headless_'+facing,(facing==='west'?'<g transform="translate(100 0) scale(-1 1)">':'<g>')+coat+collar+'</g>');
}
require('./MutantArt.cjs')({sprite,fill,dot,line,ink});
