// Original small, tintable pieces for Nightwatch's layered human renderer.
// Local coordinates run from 0..100 with the shoulder/hip at the top.
const {Resvg}=require('@resvg/resvg-js');
const fs=require('fs');
const dir='Nightwatch/1.7/Textures/Nightwatch/Parts/';
fs.mkdirSync(dir,{recursive:true});
const black='#17161a',white='#ffffff',silver='#9dadac',iron='#526063',bone='#efd6a3',blood='#922d29',dark='#511b24';
const path=(d,c=white,w=5)=>`<path d="${d}" fill="${c}" stroke-width="${w}"/>`;
const line=(d,c=black,w=4)=>`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}"/>`;
const dot=(x,y,r,c,w=0)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke-width="${w}"/>`;
function make(name,draw) {
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 100 100" stroke="${black}" stroke-linecap="round" stroke-linejoin="round">${draw}</svg>`;
 fs.writeFileSync(dir+name+'.png',new Resvg(svg).render().asPng());
}
make('Arm',path('M30 9 Q53 1 61 19 L73 59 80 75 Q82 91 66 94 L49 92 Q39 86 42 71 L26 32 Q22 14 30 9Z')+line('M47 69L58 64M54 92L53 85M64 93L63 85','#666',3));
make('Leg',path('M27 7L70 7 68 76 Q85 79 84 91 L33 92Q24 87 26 72Z')+line('M30 62L57 58','#777',4));
make('Forearm',path('M30 9Q53 1 61 19L74 61 46 71 26 32Q22 14 30 9Z'));
make('Shin',path('M27 7L70 7 68 70 26 70Z'));
make('Wrist',path('M24 21L75 17 78 42 65 57 54 46 38 66 21 46Z',blood,5)+path('M35 50L55 46 58 75 47 68 37 80Z',bone,4));
make('Claw',path('M19 17L79 17 81 58 67 81 55 57 44 55 34 85 17 57Z',silver,6)+dot(49,32,9,'#76eff4',4));
make('Foot',path('M19 19H63L65 48 90 58 89 76H16Z',iron,6)+line('M26 49H54',silver,9));
make('Boot',path('M23 68L71 66 73 76Q92 78 87 93H25Z','#403736')+line('M28 86L82 86','#18191b',4));
make('Trouser',path('M22 5L75 6 73 68 56 73 52 66 37 70 20 65Z')+line('M26 48L54 43M62 12L61 32','#888',4));
const seam=line('M35 14L42 30M65 43L54 49','#949494',3);
const long=path('M27 8Q52 -2 64 17L77 60 42 72 21 32 Q19 14 27 8Z');
const cuff=path('M39 58L74 48 79 63 42 74Z','#999',4);
make('Plain',long);
make('Shirt',long+cuff+seam+dot(49,65,3,'#333'));
make('Short',path('M22 10Q56 -3 65 20L69 32 30 44 19 27Z')+line('M30 36L64 26','#aaa',4));
make('Jacket',long+cuff+seam+path('M33 22L52 18 57 33 39 39Z','#bbb',3)+line('M36 28L52 24','#555',3));
make('Parka',long+line('M28 29L64 19M35 47L70 36','#888',4)+path('M36 58L77 46 82 60 77 65 68 63 64 70 44 75Z','#ddd',4));
make('Plates',path('M27 8L60 10 78 59 42 74 21 30Z','#777')+path('M17 12L32 4 59 5 70 25 29 40 20 34Z')+path('M34 48L72 36 81 60 45 72Z')+line('M23 22L58 12M42 54L73 44','#aaa',4));
make('Torn',path('M25 7Q57 -3 67 18L70 39 56 29 52 42 42 33 29 43 20 24Z')+line('M29 20L52 14','#aaa',4));
make('Stump',path('M31 7L60 8 66 33 54 46 29 39 24 22Z',dark)+path('M40 31L53 32 58 57 50 51 43 59Z',bone,3)+path('M24 24L61 20 67 38 60 48 53 37 45 44 33 38 28 53Z',blood,3)+dot(32,59,4,blood));
make('Bionic',path('M40 9H59L67 76H41Z',iron)+path('M27 8L65 7 69 34 29 38Z',silver)+dot(51,44,12,iron,4)+dot(51,44,6,'#8dedef')+path('M36 56L68 51 74 76 41 79Z',silver)+path('M41 78L72 74 81 89 64 84 49 95Z',iron,4)+line('M34 19H57M44 65L60 62','#f1e1bc',4));
make('Peg',path('M33 5H64L61 90 40 90Z','#a67950')+path('M29 25H68V45H29Z',iron)+line('M41 82H62',black,6));
make('Eye',dot(50,50,42,'#412b27')+dot(50,49,32,black)+dot(49,44,20,'#fff7c6'));
make('Optic',dot(50,50,43,iron,6)+dot(50,50,26,'#a4f0ed',6));
make('Socket',path('M13 28L43 12 85 23 90 54 68 68 62 94 51 63 37 78 25 60Z',dark,3)+dot(48,40,25,black));
make('Blood',path('M19 16L45 26 57 20 50 37 73 53 75 66 53 60 48 82 37 49 24 46Z',blood,0)+path('M31 31L62 49 47 50Z',dark,0)+dot(15,46,6,blood)+dot(77,73,4,blood)+dot(32,68,3,blood)+dot(73,38,5,dark));
make('Rips',path('M17 32L48 20 31 41 72 27 43 47 70 44 24 63 36 46Z',dark,0)+line('M24 72L57 59M65 67L78 63',blood,5));
make('Neck',path('M14 60L19 22 35 34 41 19 69 32 86 22 88 54 63 69 36 73Z',blood)+path('M31 47L45 32 72 39 69 54 43 61Z',dark,0)+path('M40 47L37 13 54 21 65 10 62 47Z',bone,4));
