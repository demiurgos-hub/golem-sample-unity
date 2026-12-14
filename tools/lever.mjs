// Four mechanical stages recorded as one deterministic, mono PCM sound.
// Run node tools/lever.mjs from the repository root.
import { writeFileSync } from 'node:fs'
const rate = 44100
const samples = rate
const wave = Buffer.alloc(44+2*samples)
wave.write('RIFF')
wave.writeUInt32LE(wave.length-8,4)
wave.write('WAVEfmt ',8)
wave.writeUInt32LE(16,16)
wave.writeUInt16LE(1,20)
wave.writeUInt16LE(1,22)
wave.writeUInt32LE(rate,24)
wave.writeUInt32LE(2*rate,28)
wave.writeUInt16LE(2,32)
wave.writeUInt16LE(16,34)
wave.write('data',36)
wave.writeUInt32LE(samples*2,40)
let seed=307
let slow=0
for(let i=0;i<samples;i++){
    const t=i/rate
    seed=(Math.imul(seed,1664525)+1013904223)>>>0
    const noise=seed/2147483648-1
    slow+=(noise-slow)*.16
    function knock(start,hz){
        const dt=t-start
        if(dt<0)return 0
        const phase=2*Math.PI*hz*dt
        const body=Math.sin(phase)*.38*Math.exp(-32*dt)
        const brass=(.14*Math.sin(phase*4.12)+.07*Math.sin(phase*8.46))*Math.exp(-14*dt)
        const attack=(.35*noise+.65*slow)*Math.exp(-107*dt)
        return (body+brass+attack)*(1-Math.exp(-3800*dt))
    }
    const slide=t<.32?Math.sin(t*Math.PI/.32)**2*.31*slow:0
    const teeth=[.06,.124,.173,.217,.254].reduce((a,b)=>a+.24*knock(b,330),0)
    const value=.64*knock(0,218)+slide+teeth+knock(.29,123)+.46*knock(.331,201)
    wave.writeInt16LE(28000*Math.tanh(value*1.72),44+2*i)
}
writeFileSync('unity/Assets/World/Lever.wav',wave)
