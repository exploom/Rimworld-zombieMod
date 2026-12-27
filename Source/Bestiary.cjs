// Regenerate with node Source/Bestiary.cjs. All paths are relative to the project root.
const {Resvg}=require('@resvg/resvg-js');
const fs=require('fs');
const draw=require('./AnimalArt.cjs');
// Source def, display label, expansion, combat body, draw size, silhouette, coat, accent, distinguishing feature.
const animals=[
  ['Bear_Grizzly','grizzly bear','Core','Mauler',1.98,'bear','#75503d','gold','ridge'],
  ['Bear_Polar','polar bear','Core','Mauler',2.04,'bear','#e1e7da','pale','polar'],
  ['Ostrich','ostrich','Core','Fowl',1.72,'bird','#37343a','cream','tuft'],
  ['Emu','emu','Core','Fowl',1.63,'bird','#75604e','blue','shag'],
  ['Cassowary','cassowary','Core','Fowl',1.61,'bird','#313935','blue','casque'],
  ['Cougar','cougar','Core','Feral',1.64,'cat','#c28e56','pale','puma'],
  ['Panther','panther','Core','Feral',1.6,'cat','#434255','ash','sleek'],
  ['Lynx','lynx','Core','Feral',1.33,'cat','#b79d75','cream','tufts'],
  ['Cat','cat','Core','Feral',1.06,'cat','#da8648','pale','tabby'],
  ['YorkshireTerrier','yorkshire terrier','Core','Critter',.96,'dog','#696776','gold','fringe'],
  ['GuineaPig','guinea pig','Core','Critter',.74,'mouse','#c98d4f','cream','patch'],
  ['LabradorRetriever','labrador retriever','Core','Feral',1.34,'dog','#d6ab68','cream','floppy'],
  ['Husky','husky','Core','Feral',1.4,'dog','#626f7b','pale','mask'],
  ['Monkey','monkey','Core','Primate',1.15,'ape','#936c54','tan','monkey'],
  ['Chicken','chicken','Core','Fowl',1.03,'bird','#e3cfa1','red','comb'],
  ['Duck','duck','Core','Fowl',1.04,'bird','#a49276','jade','duck'],
  ['Turkey','turkey','Core','Fowl',1.24,'bird','#724839','red','fan'],
  ['Goose','goose','Core','Fowl',1.2,'bird','#e6e3c7','orange','goose'],
  ['Cow','cow','Core','Grazer',1.86,'ox','#e4dec2','soot','spotted'],
  ['Boomalope','boomalope','Core','Grazer',1.7,'ox','#ad9250','gold','sacs'],
  ['Muffalo','muffalo','Core','Grazer',2.02,'ox','#7893af','ice','fringe'],
  ['Bison','bison','Core','Grazer',2.03,'ox','#684736','tan','cap'],
  ['Dromedary','dromedary','Core','Grazer',2.03,'horse','#d5a369','tan','hump'],
  ['Goat','goat','Core','Grazer',1.36,'ox','#c9b995','cream','beard'],
  ['Elk','elk','Core','Grazer',1.88,'deer','#886242','tan','rack'],
  ['Yak','yak','Core','Grazer',1.91,'ox','#493937','pale','bangs'],
  ['Caribou','caribou','Core','Grazer',1.78,'deer','#89776c','cream','palms'],
  ['Horse','horse','Core','Grazer',1.89,'horse','#94503b','soot','mane'],
  ['Donkey','donkey','Core','Grazer',1.54,'horse','#8b857b','pale','long'],
  ['Elephant','elephant','Core','Grazer',2.44,'trunk','#899796','pale','tusks'],
  ['Rhinoceros','rhinoceros','Core','Grazer',2.14,'ox','#878480','bone','rhino'],
  ['Hare','hare','Core','Critter',.94,'rabbit','#b89464','tan','brown'],
  ['Snowhare','snowhare','Core','Critter',.97,'rabbit','#e0e6db','ash','snow'],
  ['Megascarab','megascarab','Core','Chitin',1.05,'bug','#644774','jade','beetle'],
  ['Spelopede','spelopede','Core','Chitin',1.52,'bug','#7d5a94','gold','centipede'],
  ['Megaspider','megaspider','Core','Chitin',1.88,'bug','#463653','red','spider'],
  ['Thrumbo','thrumbo','Core','Grazer',2.38,'ox','#dee4d7','ice','unicorn'],
  ['Cobra','cobra','Core','Serpent',1.2,'snake','#809448','gold','hood'],
  ['Tortoise','tortoise','Core','Shell',.97,'turtle','#778254','tan','shell'],
  ['Alphabeaver','alphabeaver','Core','Critter',1.08,'mouse','#875038','tan','paddle'],
  ['Pig','pig','Core','Grazer',1.46,'pig','#d69a89','rose','pig'],
  ['WildBoar','wild boar','Core','Grazer',1.56,'pig','#744e3b','tan','tusks'],
  ['Ibex','ibex','Core','Grazer',1.42,'deer','#a47b56','cream','curl'],
  ['Deer','deer','Core','Grazer',1.5,'deer','#b47a4e','tan','fork'],
  ['Gazelle','gazelle','Core','Grazer',1.38,'deer','#d29f5e','cream','spike'],
  ['Chinchilla','chinchilla','Core','Critter',.86,'mouse','#9694a3','pale','puff'],
  ['Sheep','sheep','Core','Grazer',1.43,'ox','#e7ddbf','ash','fleece'],
  ['Alpaca','alpaca','Core','Grazer',1.47,'horse','#cbbb96','cream','fleece'],
  ['Megasloth','megasloth','Core','Mauler',2.26,'bear','#968568','cream','sloth'],
  ['Capybara','capybara','Core','Critter',1.16,'mouse','#a87c54','tan','blunt'],
  ['Squirrel','squirrel','Core','Critter',.79,'mouse','#b95b31','cream','curl'],
  ['Rat','rat','Core','Critter',.78,'mouse','#897372','rose','rat'],
  ['Boomrat','boomrat','Core','Critter',.88,'mouse','#a69554','gold','sacs'],
  ['Raccoon','raccoon','Core','Critter',1.09,'mouse','#828783','soot','mask'],
  ['Iguana','iguana','Core','Critter',1.12,'lizard','#7e9b50','lime','sail'],
  ['Warg','warg','Core','Feral',1.63,'dog','#505957','ash','spikes'],
  ['Wolf_Timber','timber wolf','Core','Feral',1.52,'dog','#867965','tan','ruff'],
  ['Wolf_Arctic','arctic wolf','Core','Feral',1.51,'dog','#d1dce0','ice','white'],
  ['Fox_Fennec','fennec fox','Core','Feral',1.01,'dog','#d5b681','cream','giant'],
  ['Fox_Red','red fox','Core','Feral',1.15,'dog','#bd522d','cream','fox'],
  ['Fox_Arctic','arctic fox','Core','Feral',1.13,'dog','#e2e6e7','ice','fluff'],
  ['WasteRat','waste rat','Biotech','Critter',.93,'mouse','#747b47','lime','sores'],
  ['Toxalope','toxalope','Biotech','Grazer',1.76,'ox','#778b51','lime','sacs'],
  ['Dryad_Basic','immature dryad','Ideology','Feral',1.05,'plant','#997954','lime','sprout'],
  ['Dryad_Woodmaker','woodmaker dryad','Ideology','Feral',1.3,'plant','#8c623b','tan','logs'],
  ['Dryad_Berrymaker','berrymaker dryad','Ideology','Feral',1.25,'plant','#825449','red','berry'],
  ['Dryad_Medicinemaker','medicinemaker dryad','Ideology','Feral',1.26,'plant','#738057','ice','flower'],
  ['Dryad_Gaumaker','gaumaker dryad','Ideology','Feral',1.36,'plant','#a66054','rose','pod'],
  ['Dryad_Carrier','carrier dryad','Ideology','Feral',1.35,'plant','#947044','gold','basket'],
  ['Dryad_Clawer','clawer dryad','Ideology','Feral',1.48,'plant','#5c514d','bone','claws'],
  ['Dryad_Barkskin','barkskin dryad','Ideology','Feral',1.52,'plant','#695242','jade','bark'],
  ['Sparrow','sparrow','Odyssey','Fowl',.8,'bird','#976c4f','tan','bib'],
  ['Crow','crow','Odyssey','Fowl',1.02,'bird','#343745','ash','crow'],
  ['Bluebird','bluebird','Odyssey','Fowl',.85,'bird','#4e87bd','orange','blue'],
  ['Quail','quail','Odyssey','Fowl',.84,'bird','#977965','cream','quail'],
  ['Macaw','macaw','Odyssey','Fowl',1.15,'bird','#b84035','gold','hook'],
  ['Flamingo','flamingo','Odyssey','Fowl',1.55,'bird','#de8f99','rose','bend'],
  ['Heron','heron','Odyssey','Fowl',1.46,'bird','#7593a6','pale','spear'],
  ['Swan','swan','Odyssey','Fowl',1.41,'bird','#f1eee0','pale','swan'],
  ['Peacock','peafowl','Odyssey','Fowl',1.55,'bird','#24788b','lime','eyes'],
  ['Vulture','vulture','Odyssey','Fowl',1.32,'bird','#4d413b','red','bald'],
  ['Penguin','penguin','Odyssey','Fowl',1.2,'bird','#313844','pale','tux'],
  ['Walrus','walrus','Odyssey','Mauler',1.86,'seal','#9a6653','bone','tusks'],
  ['SeaLion','sea lion','Odyssey','Feral',1.57,'seal','#765848','tan','mane'],
  ['Seal','seal','Odyssey','Feral',1.33,'seal','#9aaab1','pale','dots'],
  ['HermitCrab','hermit crab','Odyssey','Chitin',1.04,'crab','#b24d32','cream','spiral'],
  ['StoneCrab','stone crab','Odyssey','Chitin',1.38,'crab','#84756c','ash','stone'],
  ['SeaTurtle','sea turtle','Odyssey','Shell',1.47,'turtle','#408272','jade','sea'],
  ['Otter','otter','Odyssey','Feral',1.18,'mouse','#704f42','tan','otter'],
  ['Larva','larva','Odyssey','Chitin',.9,'bug','#d9c197','rose','larva'],
  ['HiveQueen','hive queen','Odyssey','Chitin',2.23,'bug','#683757','gold','queen'],
  ['Locust','locust','Odyssey','Chitin',1.25,'bug','#818246','lime','locust'],
  ['BogHound','bog hound','Odyssey','Feral',1.49,'dog','#53644f','jade','moss'],
  ['MonitorLizard','monitor lizard','Odyssey','Feral',1.5,'lizard','#85744b','gold','dots'],
  ['PrairieDog','prairie dog','Odyssey','Critter',.91,'mouse','#c79f70','pale','sentry'],
  ['Porcupine','porcupine','Odyssey','Critter',1.09,'mouse','#5e5448','bone','quills'],
  ['Mastodon','mastodon','Odyssey','Grazer',2.54,'trunk','#7c513a','tan','wool'],
  ['Cat_Scimitar','scimitar cat','Odyssey','Feral',1.68,'cat','#b67943','bone','saber'],
  ['Wolverine','wolverine','Odyssey','Feral',1.24,'bear','#624230','tan','stripe'],
  ['Wolf_Great','greatwolf','Odyssey','Feral',1.72,'dog','#43434d','pale','large'],
  ['Moose','moose','Odyssey','Grazer',2.04,'deer','#624739','tan','fan'],
  ['AlphaThrumbo','alpha thrumbo','Odyssey','Grazer',2.6,'ox','#f0e4bf','gold','crown'],
  ['Muskox','muskox','Odyssey','Grazer',1.89,'ox','#493d34','cream','boss'],
  ['Tiger','tiger','Odyssey','Feral',1.71,'cat','#e38431','soot','stripes'],
  ['Mink','mink','Odyssey','Critter',.95,'mouse','#5a3d33','cream','mink'],
  ['Gorilla','gorilla','Odyssey','Primate',1.9,'ape','#4a4951','ash','silver'],
  ['Badger','badger','Odyssey','Feral',1.15,'bear','#636565','pale','blaze'],
  ['Panda','panda','Odyssey','Mauler',1.87,'bear','#e0ddc4','soot','panda'],
  ['Hippo','hippo','Odyssey','Grazer',2.08,'pig','#91737b','rose','hippo'],
  ['Megavole','megavole','Odyssey','Mauler',1.69,'mouse','#776369','rose','mole'],
  ['Armadillo','armadillo','Odyssey','Critter',1.08,'mouse','#94826d','tan','plates'],
  ['Alligator','alligator','Odyssey','Mauler',1.94,'lizard','#526747','lime','gator'],
  ['Bullfrog','bullfrog','Odyssey','Critter',.91,'frog','#739741','gold','frog'],
  ['ColossusToad','colossus toad','Odyssey','Mauler',1.73,'frog','#895f49','lime','wart'],
  ['LavaSnail','lava snail','Odyssey','Critter',1.05,'snail','#52424a','orange','lava'],
].map(([id,label,origin,race,size,shape,coat,accent,trait])=>({id,label,origin,race,size,shape,coat,accent,trait}));
const dir='Nightwatch/1.7/Textures/Nightwatch/Animals';
const power={Critter:24,Fowl:29,Serpent:27,Feral:43,Grazer:60,Mauler:65,Chitin:43,Shell:28,Primate:43};
function png(w,h,content,path){
 const image=new Resvg('<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'">'+content+'</svg>',
    {font:{loadSystemFonts:false,fontDirs:[],fontFiles:[]}}).render();
 const rgba=image.pixels;
 for(let i=0;i<w;i++){
   if([i,w*(h-1)+i,i*w,(i+1)*w-1].some(j=>rgba[j*4+3]>20)){
     throw new Error('Edge contact '+path);
   }
 }
 return image.asPng();
}
const sprite=(art)=>'<g stroke="#181e23" stroke-width="3.6" stroke-linejoin="round" stroke-linecap="round">'+art+'</g>';
function definition({id,label,race,size}){
 const graphics='<texPath>Nightwatch/Animals/'+id+'</texPath><drawSize>'+size+'</drawSize>';
 return '  <PawnKindDef ParentName="NW_RisenKind">\n'+
    '    <defName>NW_Animal_'+id+'</defName><label>undead '+label+'</label><race>NW_'+race+'</race><combatPower>'+power[race]+'</combatPower>\n'+
    '    <lifeStages Inherit="False"><li>\n      <bodyGraphicData>'+graphics+'</bodyGraphicData>\n'+
    '      <dessicatedBodyGraphicData>'+graphics+'</dessicatedBodyGraphicData>\n    </li></lifeStages>\n  </PawnKindDef>';
}
function sheet(list,title,file,cols){
 const w=cols*196+48,h=Math.ceil(list.length/cols)*155+161;
 const rect=(x,y,a,b,r,c)=>'<rect x="'+x+'" y="'+y+'" width="'+a+'" height="'+b+'" rx="'+r+'" fill="'+c+'"/>';
 const text=(x,y,size,txt,color,font='Consolas',align='start')=>'<text font-family="'+font+'" font-size="'+size+'" fill="'+color+'" x="'+x+'" y="'+y+'" text-anchor="'+align+'">'+txt+'</text>';
 let out=rect(0,0,w,h,0,'#172222')+text(32,36,17,'N I G H T W A T C H     /     F I E L D   G U I D E','#ffa767')+
   text(30,92,44,title,'#f8efd6','Impact')+text(w-34,87,20,list.length+'   SPECIES','#cfddc9','Consolas','end');
 for(const [i,a] of list.sort((a,b)=>a.label.localeCompare(b.label)).entries()){
   const x=30+(i%cols)*196,y=113+Math.floor(i/cols)*155;
   out+=rect(x,y,184,144,8,'#324443')+rect(x+6,y+8,3,16,1,'#97aaa1');
   out+='<g transform="translate('+x+' '+y+')"><g transform="translate(4 2) scale(1.13)">'+sprite(a.art.south)+'</g><g transform="translate(99 28) scale(.83)">'+sprite(a.art.east)+'</g></g>';
   out+=text(x+92,y+129,17,a.label[0].toUpperCase()+a.label.slice(1),'#fff1d5','Consolas','middle');
 }
 if(list[0].origin==='Core'){
   const x=30+(list.length%cols)*196,y=h-203;
   out+=rect(x,y,380,144,8,'#423b32')+text(x+20,y+37,16,'MODDED SPECIES','#ffa767')+
     text(x+20,y+73,26,'Generic beast','#f8efd6','Impact')+text(x+20,y+106,15,'Fallback figure','#cfddc9');
   for(const [view,dx,dy,s] of [['south',168,10,116],['east',282,37,91]]){
     const src=fs.readFileSync(dir+'/../Stray_'+view+'.png').toString('base64');
     out+='<image x="'+(x+dx)+'" y="'+(y+dy)+'" width="'+s+'" height="'+s+'" href="data:image/png;base64,'+src+'"/>';
   }
 }
 out+=text(31,h-16,15,'THE SEVENTH NIGHT     /     SOUTH AND EAST VIEWS','#a9c2b6');
 fs.writeFileSync('Dist/'+file+'.png',new Resvg('<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'">'+out+'</svg>').render().asPng());
}
async function main(){
 fs.mkdirSync(dir,{recursive:true});
 fs.mkdirSync('Dist',{recursive:true});
 for(const a of animals) a.art=draw(a);
 sheet(animals.filter(a=>a.origin==='Core'),'Risen wildlife   /   Core','Nightwatch-Animals',7);
 sheet(animals.filter(a=>a.origin!=='Core'),'Risen wildlife   /   Expansions','Nightwatch-Expansion-Animals',6);
 if(process.argv.includes('--preview'))return;
 const xml='<Defs>\n  <!-- Generated from the species list in Source/Bestiary.cjs -->\n'+animals.map(definition).join('\n')+'\n</Defs>\n';
 const files=[],seen=new Map();
 for(const a of animals)for(const [dirName,art] of Object.entries(a.art)){
   const path=dir+'/'+a.id+'_'+dirName+'.png';
   const data=png(128,128,'<g transform="scale(1.28)">'+sprite(art)+'</g>',path);
   const key=data.toString('base64');
   if(seen.has(key))throw new Error('Duplicate sprites '+path+' and '+seen.get(key));
   seen.set(key,path);
   if(!fs.existsSync(path)||!fs.readFileSync(path).equals(data))files.push([path,data]);
 }
 await Promise.all(Array.from({length:8},async()=>{while(files.length)await fs.promises.writeFile(...files.pop());}));
 fs.writeFileSync('Nightwatch/1.7/Defs/Animals.xml',xml);
 console.log(animals.length+' species, '+animals.length*4+' directional sprites');
}
main().catch(err=>{console.error(err);process.exitCode=1;});
