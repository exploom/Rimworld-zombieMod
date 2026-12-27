// Keep the mod-browser illustration separate from the in-game portraits.
const { Resvg } = require('@resvg/resvg-js');
const fs = require('fs');
const portrait = fs.readFileSync('Source/MaraCover.png').toString('base64');
const svg = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1080" height="608">
<rect width="1080" height="608" fill="#101c22"/>
<image x="624" y="0" width="456" height="608" xlink:href="data:image/png;base64,${portrait}"/>
<g stroke="#293b41" fill="none" stroke-width="1.8">
${Array.from({length:11},(_,i)=>'<circle cx="310" cy="314" r="'+(65+i*37)+'"/>').join('')}
<path d="M0 314H624M310 0V608"/>
</g>
<rect x="620" width="4" height="608" fill="#e55637"/>
<g font-family="Consolas" font-weight="bold">
<circle cx="48" cy="59" r="9" fill="#ff6242"/>
<text x="75" y="67" fill="#c4d9cb" font-size="25" letter-spacing="4">MARA  /  ON AIR</text>
<text x="586" y="67" text-anchor="end" fill="#9fbab1" font-size="24">20:00</text>
<text x="35" y="303" font-family="Impact" font-weight="normal" font-size="105" fill="#f7e6cd">NIGHTWATCH</text>
<text x="42" y="367" fill="#ff724a" font-size="42" letter-spacing="8">THE SEVENTH NIGHT</text>
${[5,5,22,34,47,58,105,5,25,37,50,63,77,120].map((h,i)=>'<rect x="'+(44+i*39)+'" y="'+(553-h)+'" width="31" height="'+h+'" fill="'+(h>90?'#ed603b':'#769991')+'"/>').join('')}
<path d="M44 562H582" stroke="#769991" stroke-width="2"/>
</g></svg>`;
fs.writeFileSync('Nightwatch/About/Preview.png',new Resvg(svg).render().asPng());

