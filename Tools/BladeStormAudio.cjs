// One cue per attack, including the delayed, independently cancellable W cut.
// Source offsets refer to the mono takes in Steel, not the full editor mix.
const fs=require("node:fs"),path=require("node:path");
const regions=require("../Docs/BladeNinja/VFX/Steel/prepare.cjs");
const sampleRate=44100;

function takes(){
    const sounds={};
    for(const [key,[start,peak]] of Object.entries(regions)){
        const wav=fs.readFileSync(path.resolve(__dirname,"../Docs/BladeNinja/VFX/Steel",key+".wav"));
        if(wav.toString("ascii",36,40)!=="data" || wav.readUInt16LE(22)!==1 ||
           wav.readUInt32LE(24)!==48000 || wav.readUInt16LE(34)!==16)
            throw Error("Expected 48 kHz mono Steel take: "+key);
        const data=Float32Array.from({length:(wav.length-44)/2},(_,i)=>wav.readInt16LE(44+2*i)/32768);
        sounds[key]={data,anchor:(peak-start)*48000};
    }
    return sounds;
}

function cut(sounds,beat,echo){
    const length=echo ? [.107,.103,.113,.101,.125][beat] : [.129,.118,.138,.12,.178][beat];
    const rate=echo ? [1.27,1.44,1.19,1.38,1.24][beat] : [.96,1.13,.88,1.07,.82][beat];
    const count=Math.round(length*sampleRate),lead=441;
    const wave=new Float32Array(count+2*lead);
    function add(key,at,pitch,gain,tail){
        const {data,anchor}=sounds[key];
        for(let i=0;i<wave.length;i++){
            const dt=(i-lead)/sampleRate-at;
            const x=anchor+dt*pitch*48000,j=Math.floor(x);
            if(j<0 || j+1>=data.length)continue;
            const v=data[j]+(data[j+1]-data[j])*(x-j);
            wave[i]+=v*gain*Math.exp(-Math.max(0,dt)/tail);
        }
    }
    // The rush leads the steel by 4 ms. Save the full drawn edge for beat 5.
    const rush=beat===4&&!echo ? "draw" : (beat%2===1)!==echo ? "right":"left";
    add(rush,.006,rate,.93,.043);
    add(["guard","clash","clash","guard","clash"][beat],.010,rate*1.03,
        echo?.52:.67,echo?.021:beat===4?.054:.032);
    if(echo)add("lock",.012,rate*1.09,.24,.018);
    else add("sweep",.014,rate*.73,beat===4?.6:.36,.039);

    // Thin the return without moving it to a fixed side of the screen.
    let low=0,peak=0;
    for(let i=0;i<wave.length;i++){
        low+=.145*(wave[i]-low);
        wave[i]-=low*(echo?.78:.16);
        if(Math.abs(wave[i])>Math.abs(wave[peak]))peak=i;
    }
    // Align the combined transient, since different takes can reinforce
    // one another slightly before or after the marked single-blade peak.
    const start=peak-lead;
    if(!wave[peak] || start<0 || start+count>wave.length)throw Error("Storm transient out of range");
    const ceiling=echo?.56:beat===4?.9:.81;
    const pcm=Buffer.alloc(count*4);
    for(let i=0;i<count;i++){
        const ramp=Math.min(1,i/66,(count-1-i)/660);
        const v=wave[start+i]/Math.abs(wave[peak]);
        const value=Math.round(32767*ceiling*ramp*Math.tanh(1.36*v)/Math.tanh(1.36));
        pcm.writeInt16LE(value,i*4);
        pcm.writeInt16LE(value,i*4+2);
    }
    return pcm;
}

function bakeStormAudio(clip){
    const sounds=takes();
    for(let i=0;i<10;i++)clip(30+i,cut(sounds,i%5,i>=5));
}
module.exports={bakeStormAudio};
