// Build the in-game cut-in from the editable fighter rig. Keep the two hands
// on a common axis, with room to draw the steel out from behind the scabbard.
// Run node Tools/BladeTitle.cjs from the project root with @napi-rs/canvas.
const fs=require('node:fs');
const path=require('node:path');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const rig=require('../Docs/BladeNinja/Parts/rig.js');
const {draw}=require('../Docs/BladeNinja/VFX/motion.cjs');
const atlas=createCanvas(1792,1600), g=atlas.getContext('2d');
function layer(x,y,w,h,cx,cy,paint){
    g.save();
    g.beginPath();g.rect(x,y,w,h);g.clip();
    g.translate(x+cx,y+cy);
    paint();
    g.restore();
}
function gradient(x,y,u,v,colors){
    const ramp=g.createLinearGradient(x,y,u,v);
    for(const [k,c] of colors)ramp.addColorStop(k,c);
    return ramp;
}
function pathFill(d,fill,stroke,width=1){
    const p=new (require('@napi-rs/canvas').Path2D)(d);
    if(fill){g.fillStyle=fill;g.fill(p);}
    if(stroke){g.strokeStyle=stroke;g.lineWidth=width;g.stroke(p);}
}
function halo(r,color){
    const glow=g.createRadialGradient(0,0,0,0,0,r);
    glow.addColorStop(0,color);glow.addColorStop(1,'#327bff00');
    g.fillStyle=glow;g.fillRect(-r,-r,r*2,r*2);
}
function eclipse(){
    halo(405,'#63d8ffed');
    const ice=gradient(-225,-244,225,240,[[0,'#338bec33'],[.47,'#4acafbc0'],[1,'#146fd41c']]);
    g.fillStyle=ice;
    g.beginPath();g.arc(0,0,299,0,Math.PI*2);g.fill();
    for(const r of [295,300,314,362,369]){
        g.beginPath();g.arc(0,0,r,0,Math.PI*2);
        g.strokeStyle=r===300?'#e4ffff':'#9edefe79';
        g.lineWidth=r===300?3:1;g.stroke();
    }
    for(let i=0;i<108;i++){
        g.save();g.rotate(i*Math.PI/54);
        const major=i%9===0;
        g.fillStyle=major?'#e8fffe':'#88d7ff91';
        g.fillRect(317,-1,major?38:i%3===0?18:8,major?3:1.5);
        if(major)pathFill('M342 0L350 -4L358 0L350 4Z','#c4f8ff');
        g.restore();
    }
    g.shadowColor='#3cbcff';g.shadowBlur=18;
    pathFill('M -252 160 A 300 300 0 0 1 237 -184 A 289 289 0 0 0 -252 160Z','#e3fcff');
}
function crest(){
    g.save();g.rotate(-.073);
    pathFill('M-424 -48 L372 -106 L322 62 L-365 121Z','#020c21a6');
    pathFill('M-436 -73 L409 -74 L370 62 L-381 74Z',gradient(-410,0,385,0,[
        [0,'#0477de00'],[.23,'#0e78d7cc'],[.5,'#10468c'],[.80,'#006acade'],[1,'#2f9ced0b']]));
    pathFill('M-392 86 L441 78 L419 82 L-398 91Z M-438 -80 L351 -88 L326 -82Z','#93ecff');
    pathFill('M-338 102 L384 95 L299 99Z M-371 -90 L363 -99 L387 -97Z','#54bfffcc');
    for(let i=0;i<56;i++){
        const x=(i*127%820)-410,y=(i*71%206)-103;
        g.fillStyle=i%2?'#d0f8ff36':'#479bfc63';
        g.fillRect(x,y,11+i*49%86,i%7===0?2:1);
    }
    g.restore();
    const diamond=r=>'M0 -'+r+' L'+r+' 0 L0 '+r+' L-'+r+' 0Z';
    pathFill(diamond(245),null,'#8bd7ff6b',1);
    pathFill(diamond(222),'#03142ce8','#89ceec',2.5);
    pathFill(diamond(212),gradient(0,-210,0,200,[[0,'#195697'],[.45,'#0a2750'],[.76,'#091a38'],[1,'#125c99']]),'#7ed8ff',1.5);
    pathFill(diamond(197),null,'#6195c88c');
    pathFill('M-65 98H65L0 101Z M-42 110H42L0 112Z M0 85L11 99L0 113L-11 99Z M-54 -95H54L0 -92Z','#8ce3ff');
    pathFill('M0 -170L5 -158L0 -146L-5 -158Z M0 170L5 158L0 146L-5 158Z','#defbff');
}
async function build(){
    const tex={};
    for(const [id,file] of Object.entries(rig.files))
        tex[id]=await loadImage(path.join(__dirname,'../Docs/BladeNinja/Parts',file));
    const pose=draw(0,16,0,0,0,0,-12,54);
    const [sheath,hilt]=pose.items;
    sheath.behind=false;
    function paint(hands,body=false){
        g.scale(10,10);
        g.shadowColor='#85eaffca';g.shadowBlur=7;
        rig.draw(g,tex,{...pose,items:hands},{body});
    }
    layer(0,0,832,816,416,404,()=>paint([],true));
    layer(848,0,912,816,456,408,eclipse);
    layer(0,832,816,330,540,154,()=>paint([{...hilt,type:'inward',x:0,y:0}]));
    layer(0,1178,600,355,350,165,()=>paint([sheath]));
    layer(840,832,940,580,470,290,crest);
    layer(864,1424,860,164,430,82,()=>{
        g.scale(5,1);halo(80,'#7ae7ffdf');g.scale(.2,1);
        pathFill('M-418 0L0 -5L418 0L0 5Z M-8 0L0 -76L8 0L0 76Z','#deffff');
        halo(51,'#ffffff');
    });
    fs.writeFileSync(path.join(__dirname,'../Assets/Duel/Resources/Duel/BladeTitle.png'),atlas.toBuffer('image/png'));
}
build().catch(e=>{console.error(e);process.exitCode=1;});
