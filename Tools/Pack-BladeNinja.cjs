// Run from the repository root with @napi-rs/canvas. The editor tracks the
// full-resolution sources. The player uses only these keyed poses and PCM cues.
const fs=require("fs"), path=require("path");
const {createCanvas,loadImage}=require("@napi-rs/canvas");
const groups=require("../Docs/BladeNinja/VFX/Encore/scenes.cjs").modelGroups();
const {bakeClashes}=require("./BladeArcs.cjs");
const rig=require("../Docs/BladeNinja/Parts/rig.js");
const jab=require("../Docs/BladeNinja/VFX/Encore/jab.cjs");
const slash=require("../Docs/BladeNinja/VFX/Encore/jab-fx.cjs");
const chain=require("../Docs/BladeNinja/VFX/Encore/chain.cjs");
const longBlade=require("../Docs/BladeNinja/VFX/Encore/longblade.cjs");
const stormArt=require("../Docs/BladeNinja/VFX/Encore/storm.cjs");
const {bakeBursts}=require("./BladeBurst.cjs");
const {bakeFollow}=require("./BladeFollow.cjs");
const {bakeStormAudio}=require("./BladeStormAudio.cjs");
const base="Docs/BladeNinja/VFX";
const parts=[];
function number(n){const b=Buffer.alloc(4);b.writeInt32LE(n);parts.push(b);}
function scalar(n){const b=Buffer.alloc(4);b.writeFloatLE(n);parts.push(b);}
function frame(id,x,y,c){
    const b=c.toBuffer("image/png");
    [id,x,y,b.length].forEach(number);
    parts.push(b);
}
// Bake straight from the editable hand rig. Keep the exact same foot origin
// for the cropped PNG and the edge track, including during the return stroke.
// Yield between strips so native canvas surfaces can be released before
// baking the next high-resolution group, including on small build machines.
async function releaseCanvases(){
    await new Promise(resolve=>setImmediate(resolve));
    if(global.gc)global.gc();
}
async function groundJ(){
    const tex={},scale=6*.4,origin=600,side=origin*2;
    for(const [id,name] of Object.entries(rig.files))
        tex[id]=await loadImage(path.resolve(base,"../Parts",name));
    require("./BladeAir.cjs").bakeSpinRig(trimmed,tex);
    require("./BladeSever.cjs").bakeSever(frame,trimmed,tex);
    const src=createCanvas(side,side),g=src.getContext("2d");
    const track=[];
    if(chain.poses.length!==44)throw Error("Ground J turn keys");
    chain.bakeChain(brush);
    await releaseCanvases();
    await longBlade.bake(brush,releaseCanvases);
    await releaseCanvases();
    for(const p of [...jab.poses,...chain.poses,...longBlade.poses]){
        g.clearRect(0,0,side,side);
        g.save();g.translate(origin,origin);g.scale(scale,scale);
        rig.draw(g,tex,p);
        g.restore();
        if(track.length%40===0)await releaseCanvases();
        const data=g.getImageData(0,0,side,side).data;
        let x0=origin,x1=origin,y0=origin,y1=origin;
        for(let i=3;i<data.length;i+=4)if(data[i]){
            const n=i>>2,x=n%side,y=Math.floor(n/side);
            x0=Math.min(x,x0);x1=Math.max(x,x1);y0=Math.min(y,y0);y1=Math.max(y,y1);
        }
        const pad=4,id=2600+p.f;
        if(Math.min(x0,y0,side-1-x1,side-1-y1)<pad)throw Error("Clipped ground J "+id);
        const c=createCanvas(x1-x0+1+pad*2,y1-y0+1+pad*2);
        c.getContext("2d").drawImage(src,pad-x0,pad-y0);
        frame(id,origin-x0+pad,origin-y0+pad,c);
        // Unity flips stage Y. Match the runtime body scale and sprite PPU.
        track.push([id,jab.edge(p).map((v,i)=>v*scale*.66/.41*(i%2?-1:1))]);
    }
    // A miss has no hitstop. A blocked heavy has only four ticks instead
    // of seven. Store just the frames whose blade position changes.
    for(const hold of [null,0,4]){
        await releaseCanvases();
        const cuts=await slash.makeSlashes(hold);
        if(cuts.length!==5)throw Error("Expected five ground cuts");
        for(const [i,frames] of cuts.entries()){
            if(frames.length!==10)throw Error("Expected ten brush frames per cut");
            for(const [j,src] of frames.entries()){
                // All tracks converge three poses into the follow-through.
                if(hold===0 && (j===0 || i<4 && j>=7))continue;
                if(hold===4 && (i!==4 || j<=4))continue;
                const id=hold===4 ? 2900+j : (hold===0?2800:2700)+10*i+j;
                brush(id,src);
            }
        }
    }
    if(jab.stormPoses.length!==5 || jab.counterOrder.slice().sort().join()!=="0,1,2,3,4")
        throw Error("Storm needs five beats per side");
    if(jab.poses.length!==100 || new Set(jab.stormPoses.flat()).size!==40)
        throw Error("Storm needs forty independent keys above the sixty ground poses");
    const contacts=new Set();
    for(let beat=0;beat<5;beat++){
        await releaseCanvases();
        if(jab.stormPoses[beat].length!==8)throw Error("Storm timeline "+beat);
        const pose=jab.poses[jab.stormPoses[beat][1]];
        const [x,y,u,v]=jab.edge(pose);
        // The normal pincer gap is 270 stage units. Each contact must cut
        // through it at body height, with a different torso and grip.
        const gap=270*.41/(2.4*.66),height=y+(v-y)*(gap-x)/(u-x);
        if(!(x<=gap && gap<=u && height>=-76 && height<=-8))
            throw Error("Storm contact misses pincer gap "+beat);
        contacts.add(JSON.stringify([pose.tilt,pose.chestX,pose.chestY,pose.items]));
        for(const back of [false,true])for(const shade of [false,true]){
            const base=(back?3500:3000)+(shade?50:0);
            const frames=stormArt.strip(beat,shade,back);
            if(frames.length!==7)throw Error("Storm brush timeline "+beat);
            for(const [j,src] of frames.entries())brush(base+beat*7+j,src,stormArt);
        }
    }
    if(contacts.size!==5)throw Error("Repeated storm contact pose");
    return track;
}
function brush(id,src,art=slash){
    const ratio=2/art.resolution,c=createCanvas(src.width*ratio,src.height*ratio);
    const ctx=c.getContext("2d");
    ctx.imageSmoothingQuality="high";
    ctx.drawImage(src,0,0,c.width,c.height);
    const x=art.origin[0]*ratio,y=art.origin[1]*ratio;
    trimmed(id,x,y,c);
}
// Keep the same foot pivot and texel density through every cropped frame.
function trimmed(id,x,y,c){
    const {width:w,height:h}=c,rgba=c.getContext("2d").getImageData(0,0,w,h).data;
    let l=x,r=x,u=y,d=y;
    for(let n=0;n<w*h;n++){
        if(!rgba[n*4+3])continue;
        const px=n%w,py=Math.floor(n/w);
        l=Math.min(l,px);r=Math.max(r,px);u=Math.min(u,py);d=Math.max(d,py);
    }
    if(Math.min(l,u,w-1-r,h-1-d)<2)throw Error("Clipped blade trail "+id);
    const out=createCanvas(r-l+5,d-u+5);
    out.getContext("2d").drawImage(c,2-l,2-u);
    frame(id,x-l+2,y-u+2,out);
}
// Small directional contact flash. It is independent of the moving edge:
// the player places it where the curved blade meets the opponent, never on a miss.
function contact(){
    for(let i=0;i<8;i++){
        const c=createCanvas(288,288),g=c.getContext("2d");
        g.translate(144,144);
        const radius=[57,69,54,35,22,14,7,3][i];
        const halo=g.createRadialGradient(0,0,0,0,0,radius);
        for(const [t,col] of [[0,"#faffffff"],[.22,"#96eeffec"],[.5,"#248dff83"],[1,"#085dff00"]])
            halo.addColorStop(t,col);
        g.fillStyle=halo;g.fillRect(-radius,-radius,2*radius,2*radius);
        function chip(a,x,l,w,color){
            g.save();g.rotate(a);g.fillStyle=color;
            g.beginPath();g.moveTo(x-w,0);g.lineTo(x+l*.25,-w);
            g.lineTo(x+l,0);g.lineTo(x+l*.13,w*.77);
            g.closePath();g.fill();g.restore();
        }
        // A short white cut, then the chips fan out and lift away.
        for(const [a,l,w] of [[0,108,6],[3.14,84,4],[-1,55,7],[2.14,51,8],[.8,40,7],[-2.5,52,6]]){
            const s=[.83,1,.72,.46,.21,.06,0,0][i];
            if(!s)break;
            chip(a,0,l*s,w*s*1.9,"#34caffbb");
            chip(a,0,l*s,w*s,"#ffffff");
        }
        for(let j=0;j<14;j++){
            const d=(i+1)/8, r=(44+j*23%73)*Math.sqrt(d);
            const a=j*2.4-.27, w=(1-d*.94)*(2.1+j%4);
            chip(a,r,(12+j*37%29)*(1-d*.89),w,j%3?"#b2f8ff":"#458fff");
        }
        frame(2750+i,144,144,c);
    }
}
async function pack(){
    const names=["walk","brace","hurt","dodge","death","triple","summon","airpair","yo",
        "nano","wheel","flashstep","rain","twins","tempest","ascend","eclipse","rift"];
    for(const [group,set] of Object.entries(groups)){
        if(group==="Fast")continue;
        for(const [key,rows] of Object.entries(set)){
            if(key==="tempest")continue; // The five timed strokes now use the hand rig.
            const id=names.indexOf(key);
            if(id<0)throw Error(key);
            for(const [i,row] of rows.entries()){
                const {file,width,height,anchorTopLeftPx:[x,y]}=row.meta;
                const src=await loadImage(path.join(base,group,"Clips",file));
                const c=createCanvas(Math.round(width*.4),Math.round(height*.4));
                const g=c.getContext("2d");
                g.imageSmoothingQuality="high";
                g.drawImage(src,0,0,c.width,c.height);
                frame(100*id+i,Math.round(x*.4),Math.round(y*.4),c);
                if(key==="walk"){
                    const face=createCanvas(256,256);
                    face.getContext("2d").drawImage(src,567,0,330,330,0,0,256,256);
                    fs.writeFileSync("Assets/Duel/Resources/Duel/Portraits/Ninja.png",face.toBuffer("image/png"));
                }
            }
        }
    }
    // The edge and lights belong to the sheath and finale.
    for(const i of [0,2,3]){
        const c=createCanvas(512,256),g=c.getContext("2d");
        g.scale(1,i===3||i===2?.5:1);
        if(i===2){
            const a=g.createRadialGradient(256,256,1,256,256,252);
            [[0,"#ffffff"],[.08,"#beffff"],[.22,"#62ddffff"],[.5,"#1e82ff64"],[1,"#043cff00"]].forEach(([k,v])=>a.addColorStop(k,v));
            g.fillStyle=a;g.fillRect(0,0,512,512);
        }else for(const [w,col] of [[29,"#0691ff16"],[18,"#127aff33"],[10,"#27c5ff95"],[5,"#7befff"],[2,"#ffffff"]]){
            g.beginPath();g.strokeStyle=col;g.lineWidth=w;
            if(i===0){
                g.fillStyle=col; g.moveTo(5,128);
                g.quadraticCurveTo(256,128-w,507,128);
                g.quadraticCurveTo(256,128+w,5,128);
                g.fill();continue;
            }
            if(i===3)g.arc(256,256,233,0,Math.PI*2);
            g.stroke();
        }
        frame(1800+i,256,128,c);
    }
    bakeClashes(frame);
    bakeBursts((id,...args)=>(id>=3600 && id<3650?trimmed:frame)(id,...args));
    bakeFollow((id,...args)=>(id>=3300 && id<3312 || id>=3440?trimmed:frame)(id,...args));
    contact();
    const track=await groundJ();
    number(-1);
    for(const d of Object.keys(groups)){
        const dir=path.join(base,d,"Audio");
        if(!fs.existsSync(dir))continue;
        for(const file of fs.readdirSync(dir).sort()){
            if(!/^\d\d-.*\.wav$/.test(file) || file.startsWith("19-Flow1") || file.startsWith("19-Flow2"))continue;
            const b=fs.readFileSync(path.join(dir,file));
            if(b.toString("ascii",36,40)!=="data" || b.readUInt16LE(22)!==2 || b.readUInt32LE(24)!==44100 || b.readUInt16LE(34)!==16)throw Error(file);
            number(+file.slice(0,2));number(b.length-44);parts.push(b.subarray(44));
        }
    }
    bakeStormAudio((id,pcm)=>{number(id);number(pcm.length);parts.push(pcm);});
    number(-1);
    for(const [id,points] of track){
        number(id);
        points.forEach(scalar);
    }
    number(-1);
    for(const poses of jab.stormPoses)for(const pose of poses){
        if(!Number.isInteger(pose)||pose<60||pose>=jab.poses.length)throw Error("Storm pose "+pose);
        number(2600+pose);
    }
    for(const beat of jab.counterOrder)number(beat+1);
    fs.writeFileSync("Assets/StreamingAssets/BladeNinja.bytes",Buffer.concat(parts));
}
pack().catch(e=>{console.error(e);process.exitCode=1;});
