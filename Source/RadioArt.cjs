// Field transceiver with a folding antenna, frequency dial and amber pilot light.
const {Resvg}=require('@resvg/resvg-js')
const fs=require('node:fs')
const icon=`<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" stroke="#181e21" stroke-width="5" stroke-linejoin="round" stroke-linecap="round">
<path d="M25 57L14 8M98 47l16-29" stroke-width="10"/>
<path d="M25 57L14 8M98 47l16-29" stroke-width="4" stroke="#bac8c1"/>
<path d="M41 42V25Q41 20 47 20H79Q85 20 85 26V42" fill="none" stroke-width="10"/>
<rect x="9" y="44" width="110" height="76" rx="10" fill="#38453f"/>
<rect x="9" y="36" width="110" height="73" rx="8" fill="#7a8971"/>
<path d="M17 43h92" stroke="#aebb99" stroke-width="3"/>
<rect x="20" y="51" width="88" height="45" rx="4" fill="#242f30"/>
<rect x="27" y="57" width="45" height="18" rx="2" fill="#63eee0" stroke-width="3"/>
<path d="M29 66h8l5-7 6 14 5-9h15" stroke-width="3" fill="none"/>
<path d="M30 85h10m8 0h10m8 0h6" stroke="#b9c7b7" stroke-width="6"/>
<circle cx="90" cy="74" r="14" fill="#eba842"/><path d="M90 73l6-8" stroke-width="4"/>
<path d="M30 5q14 5 15 12m-16 0 4 4m58-10q8 3 10 9" fill="none" stroke="#edc46d" stroke-width="4"/>
</svg>`
fs.writeFileSync('Nightwatch/1.7/Textures/Nightwatch/Transmitter.png',new Resvg(icon).render().asPng())
