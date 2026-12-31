// Finish of F. The moving grip, exposed steel and scabbard share the same axis.
// Frame 0 enters the close-up, 24 seats the guard. Source units are rig pixels.
const { createCanvas }=require("@napi-rs/canvas");
const rig=require("../Docs/BladeNinja/Parts/rig.js");
const {draw}=require("../Docs/BladeNinja/VFX/motion.cjs");
function closeup(i,tex) {
    const c=createCanvas(1040,1180),g=c.getContext("2d");
    g.translate(560,640);g.scale(5,5);
    const progress=Math.min(1,i/21);
    const gap=i===24 ? 0 : i===23 ? 3 : 6+42*(1-progress)**1.65;
    const state=draw(i,-4+10*progress,-11,-38+3*progress,21,-9,-90,35.5+gap);
    state.items[0].behind=false;
    rig.draw(g,tex,state);
    return c;
}
function night() {
    const c=createCanvas(1440,810),g=c.getContext("2d");
    const bg=g.createRadialGradient(737,435,26,737,435,746);
    for(const [k,s] of [[0,"#2679ae"],[.39,"#103c69"],[.76,"#041327"],[1,"#010711"]])bg.addColorStop(k,s);
    g.fillStyle=bg;g.fillRect(0,0,c.width,c.height);
    g.translate(720,405);g.rotate(-.54);
    for(let j=0;j<98;j++){
        const x=(j*619%2071)-1190,y=(j*j*43%1447)-720;
        const w=220+(j*131%1077),h=j%5===0?1.2:30+j*17%130;
        const glow=g.createLinearGradient(x,y,x,y+h);
        glow.addColorStop(0,j%5===0?"#82e3ff58":"#519cff1a");glow.addColorStop(1,"#278eff00");
        g.fillStyle=glow;g.fillRect(x,y,w,h);
    }
    for(let j=0;j<160;j++){
        g.fillStyle=j%6 ? "#90ddff60" : "#e0ffffcb";
        g.fillRect((j*443%1821)-922,(j*199%1127)-561,2+j%9,1+j%2);
    }
    return c;
}
function prism(i) {
    const c=createCanvas(160,90),g=c.getContext("2d");
    g.beginPath();g.moveTo(5,12+i*12);g.lineTo(155,4);g.lineTo(95-i*24,86);g.closePath();
    const a=g.createLinearGradient(30,12,80,70);
    for(const [k,v] of [[0,"#e7fffffc"],[.07,"#a7edffac"],[.48,"#1374b945"],[1,"#33cceedd"]])a.addColorStop(k,v);
    g.fillStyle=a;g.fill();g.lineWidth=2;g.strokeStyle="#dbfcff";g.stroke();
    return c;
}
function bakeSever(frame,trim,tex) {
    for(let i=0;i<=24;i++)trim(9000+i,560,640,closeup(i,tex));
    frame(9030,720,405,night());
    for(let i=0;i<3;i++)frame(9031+i,80,45,prism(i));
}
module.exports={bakeSever};
