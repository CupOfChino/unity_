// Bake the return to guard from the editable ninja rig. The blade, guard
// and scabbard share one axis. The flash anchor is stored in foot space.
// Run node Tools/BakeBladeSheath.cjs with @napi-rs/canvas available.
const fs=require('node:fs'), path=require('node:path');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const parts=path.resolve(__dirname,'../Docs/BladeNinja/Parts');
const rig=require(path.join(parts,'rig.js'));
const {hand}=rig, px=2.4;
const pose=(tilt,chestX,chestY,...items)=>({tilt,chestX,chestY,items});
const scab=(x,y,a)=>hand('saya',x,y,a,true,true,.79);
const wrist=(x,y,a,reach)=>({...hand('inward',x,y,a),reach});
const axis=(x,y,a,d)=>[x+d*Math.cos(a*Math.PI/180),y+d*Math.sin(a*Math.PI/180)];
const shut=36;
function insert(lean,cx,cy,x,y,angle,d=shut){
    // The clipped blade ends at the lip. The last millimetre is hidden by
    // the guard. Staying at this distance seals it through the whole cut.
    const grip=axis(x,y,angle,d);
    return pose(lean,cx,cy,scab(x,y,angle),hand('partial',...grip,angle+180));
}
const poses=[
    // +3. Return with either a high or a low wrist.
    pose(-7,-3,-41,scab(-34,-19,-4),wrist(34,-57,-142,.56)),
    pose(12,6,-38,scab(-32,-18,-2),wrist(50,-28,-111,.39)),
    // +4, +5. Guide the steel in; fingers stay wrapped around the hilt.
    insert(-13,-6,-41,-34,-18,-5,91),
    insert(-8,-4,-40,-30,-16,-8,64),
    // +6 (also age zero of a cut). Hilt and mouth are touching.
    insert(3,2,-38,-23,-15,-11),
    // Brace, recoil, and ease back without drawing the blade again.
    insert(9,4,-37,-20,-16,-12),
    insert(14,6,-36,-18,-17,-14),
    insert(11,5,-37,-20,-16,-13),
    insert(6,3,-38,-22,-15,-12),
    // Settle into the idle silhouette once the chain closes.
    insert(1,0,-38,-27,-12,-13),
    insert(0,0,-38,-31,-9,-14)
];
async function bake(){
    const tex={}, blocks=[];
    for(const [id,p] of Object.entries(rig.files))tex[id]=await loadImage(path.join(parts,p));
    const pack=(...ints)=>{
        const b=Buffer.alloc(4*ints.length);
        ints.forEach((v,i)=>b.writeInt32LE(v,i*4));
        blocks.push(b);
    };
    const origin=512,size=2*origin;
    const src=createCanvas(size,size),g=src.getContext('2d');
    for(const [i,p] of poses.entries()){
        g.clearRect(0,0,size,size);
        g.save();g.translate(origin,origin);g.scale(px,px);
        rig.draw(g,tex,p);g.restore();
        const rgba=g.getImageData(0,0,size,size).data;
        let l=origin,r=origin,t=origin,b=origin;
        for(let j=3;j<rgba.length;j+=4)if(rgba[j]){
            const n=j>>2,x=n%size,y=(n/size)|0;
            l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
        }
        const pad=5;
        if(Math.min(l,t,size-1-r,size-1-b)<pad)throw Error('Clipped pose '+i);
        const crop=createCanvas(r-l+1+pad*2,b-t+1+pad*2);
        crop.getContext('2d').drawImage(src,pad-l,pad-t);
        const png=crop.toBuffer('image/png');
        const h=p.items[0];
        const [mx,my]=axis(h.x,h.y,h.angle,17.7);
        pack(i+7300,origin-l+pad,origin-t+pad,Math.round(mx*px),Math.round(my*px),png.length);
        blocks.push(png);
    }
    pack(-1);
    fs.writeFileSync(path.resolve(__dirname,'../Assets/StreamingAssets/BladeSheath.bytes'),Buffer.concat(blocks));
}
bake().catch(e=>{console.error(e);process.exitCode=1;});
