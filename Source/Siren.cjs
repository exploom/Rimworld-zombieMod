// Two rising tones with a short release. Mono PCM, 44.1 kHz.
const fs = require('node:fs')
const rate=44100, count=rate*2, wav=Buffer.alloc(44+count*2)
wav.write('RIFF',0)
wav.writeUInt32LE(wav.length-8,4)
wav.write('WAVEfmt ',8)
wav.writeUInt32LE(16,16)
wav.writeUInt16LE(1,20)
wav.writeUInt16LE(1,22)
wav.writeUInt32LE(rate,24)
wav.writeUInt32LE(rate*2,28)
wav.writeUInt16LE(2,32)
wav.writeUInt16LE(16,34)
wav.write('data',36)
wav.writeUInt32LE(count*2,40)
let phase=0
for(let i=0;i<count;i++){
  const t=(i%rate)/rate, sweep=Math.sin(Math.PI*t)**2
  phase+=Math.PI*2*(440+370*sweep)/rate
  const env=Math.min(1,t*12,(1-t)*6)
  const sample=Math.sin(phase)+0.24*Math.sin(2*phase)+0.09*Math.sin(3*phase)
  wav.writeInt16LE(Math.round(16000*env*sample),44+i*2)
}
const path='Nightwatch/1.7/Sounds/Nightwatch'
fs.mkdirSync(path,{recursive:true})
fs.writeFileSync(path+'/Siren.wav',wav)
