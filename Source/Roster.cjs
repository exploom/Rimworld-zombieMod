// Draw the field guide from the same vector shapes as the game.
const fs=require('fs'),{Resvg}=require('@resvg/resvg-js');
const faces={};
const ink='#171d21';
const fill=(d,c,w=4)=>`<path d="${d}" fill="${c}" stroke-width="${w}"/>`;
const line=(d,c=ink,w=4)=>fill(d,'none',w).replace('path ','path stroke="'+c+'" ');
const dot=(x,y,r,c,w=3)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke-width="${w}"/>`;
require('./MutantArt.cjs')({sprite:(name,art)=>faces[name]=art,fill,dot,line,ink});
const groups=[
 ['COMMON  /  ORIGINAL FIVE','#bad1c4','Brute Runner Burster Screamer BeastHunter'],
 ['COMMON  /  NEW ARRIVALS','#84d3b7','Clinger Shade Sapper Thornback Feeder Vaulter'],
 ['RARE  /  SPECIALISTS','#efbd74','Spitter Husk Smoker Hooktongue Static Sunscar'],
 ['BOSSES  /  SEVENTH NIGHT','#fa8976','Ram Conductor Broodmother']
];
let body='<rect width="960" height="946" fill="#131f24"/>';
function text(x,y,label,size,color,anchor='start'){
 body+=`<text x="${x}" y="${y}" text-anchor="${anchor}" font-family="Arial" font-size="${size}" font-weight="bold" fill="${color}">${label}</text>`;
}
text(32,56,'NIGHTWATCH',38,'#f0e8cd');
text(926,52,'FIELD GUIDE   /   20 MUTANTS',17,'#b7c6c2','end');
groups.forEach(([title,color,names],row)=>{
 const y=82+row*209;
 body+=`<rect x="20" y="${y}" width="920" height="197" rx="9" fill="#223338"/><rect x="20" y="${y+12}" width="4" height="19" fill="${color}"/>`;
 text(38,y+27,title,15,color);
 const ids=names.split(' ');
 ids.forEach((id,i)=>{
  const x=36+888*(i+.5)/ids.length;
  const art=faces[id+'_south'];
  if(!art)throw Error(id);
  const s=row===3?1.28:1.12;
  body+=`<g transform="translate(${x-s*50} ${y+94-s*50}) scale(${s})" stroke="${ink}" stroke-linejoin="round" stroke-linecap="round">${art}</g>`;
  text(x,y+178,id==='BeastHunter'?'Beast Hunter':row===3?'The '+id:id,17,'#f3f0df','middle');
 });
});
fs.mkdirSync('Dist',{recursive:true});
fs.writeFileSync('Dist/Nightwatch-Mutants.png',new Resvg('<svg xmlns="http://www.w3.org/2000/svg" width="960" height="946">'+body+'</svg>').render().asPng());
