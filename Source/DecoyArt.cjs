// Original vector sprites and a train of irregular metallic impacts.
const {Resvg}=require('@resvg/resvg-js'),fs=require('node:fs')
function draw(name,body) {
  const svg='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" stroke="#171d21" stroke-width="5" stroke-linejoin="round" stroke-linecap="round">'+body+'</svg>'
  fs.writeFileSync('Nightwatch/1.7/Textures/Nightwatch/'+name+'.png',new Resvg(svg).render().asPng())
}
draw('Decoy',`<rect x="13" y="28" width="102" height="85" rx="8" fill="#593f32"/>
<rect x="13" y="18" width="102" height="84" rx="8" fill="#b98050"/>
<path d="M23 28h80M23 92h80" stroke="#ebbd7d"/>
<rect x="24" y="32" width="80" height="57" rx="6" fill="#526164"/>
<circle cx="52" cy="60" r="25" fill="#e89739"/><circle cx="52" cy="60" r="16" fill="#475154"/>
<circle cx="52" cy="60" r="7" fill="#ccc9b7"/><path d="M86 42v16m9-16v16"/>
<rect x="83" y="68" width="15" height="11" rx="3" fill="#60eccd"/>
<path d="M66 33V13m0 2l-9-8q-16 7 0 15l9-7q16 7 0 15z" fill="#dee2d6"/>`)
draw('Rattle',`<g transform="rotate(28 64 64)">
<rect x="36" y="28" width="56" height="77" rx="9" fill="#748789"/>
<path d="M46 36v62" stroke="#b6c5bc" stroke-width="8"/>
<rect x="32" y="43" width="64" height="41" rx="3" fill="#e9a437"/>
<path d="M34 68l13-22h12L38 81h-4zm23 13l21-35h12L69 81z" stroke="none" fill="#272928"/>
<rect x="31" y="20" width="66" height="13" rx="6" fill="#c8d4ce"/>
<rect x="32" y="96" width="64" height="12" rx="5" fill="#9dadab"/>
<path d="M17 43q-10 13 0 26m93-26q10 13 0 26" fill="none" stroke="#fadc98"/></g>`)
const rate=44100,n=rate,wav=Buffer.alloc(44+2*n)
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8)
for(const [i,v] of [[16,16],[24,rate],[28,rate*2],[40,n*2]])wav.writeUInt32LE(v,i)
for(const [i,v] of [[20,1],[22,1],[32,2],[34,16]])wav.writeUInt16LE(v,i)
wav.write('data',36)
for(let i=0;i<n;i++){
  let y=0
  for(const [j,t] of [0,.042,.14,.212,.31,.47,.59,.66].entries()){
    const s=i/rate-t
    if(s>=0)y+=Math.exp(-s*34)*(.52*Math.sin(s*(4420+161*j))+.31*Math.sin(s*11800)+.17*Math.sin(s*17923))
  }
  wav.writeInt16LE(Math.round(y*20500),44+2*i)
}
fs.writeFileSync('Nightwatch/1.7/Sounds/Nightwatch/Rattle.wav',wav)
