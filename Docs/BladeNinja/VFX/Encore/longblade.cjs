// DULI. All coordinates are measured at the foot of the editor rig.
// The full-size blade is the length of the *inside* of the idle scabbard.
// Hilt and hands retain the actor's pixel density. Only the steel foreshortens.
const {createCanvas}=require('@napi-rs/canvas');
const {poses:old,edge,stormPoses}=require('./jab.cjs');
const chain=require('./chain.cjs');
const {sweep}=require('./jab-fx.cjs');
const storm=require('./storm.cjs');
const scale=2.4*.66/.41, fx=4/3, rad=Math.PI/180;
const full=137*old[0].items[0].sayaScale/(146.7-19);
const poses=[...chain.poses,...old.slice(44),...old.slice(10,20)]
  .map((p,i)=>({...p,f:1500+i,items:p.items.map(h=>({...h}))}));
for(const [i,j] of [[10,8],[20,18],[30,28]])poses[i].items=poses[j].items.map(h=>({...h}));
const grip=i=>poses[i].items.find(h=>h.type==='inward');
function arm(i,x,y,a,projection=1){
    const p=poses[i],h=grip(i);
    Object.assign(h,{x,y,angle:a,reach:full*projection});
    if(p.items[0].type==='grip')
        Object.assign(p.items[0],{x:x-21*Math.cos(a*rad),y:y-21*Math.sin(a*rad),angle:a});
}
function contact(i,distance,angle,y) {
    const x=distance/scale-146.7*full*Math.cos(angle*rad)-3.5*Math.sin(angle*rad);
    arm(i,x,y,angle);
    const [gx,gy,tx,ty]=edge(poses[i]);
    if(Math.abs(tx*scale-distance)>.01 || ty>0 || Math.abs(Math.hypot(tx-gx,ty-gy)-108.23)>.1)
        throw Error('Check katana contact '+i+' at '+[gx,gy,tx,ty]);
}
// Keep the scabbard on the off hand and a consistent length through the turn.
for(let i=0;i<poses.length;i++){
    const h=grip(i);
    if(!h)continue;
    const depth=Math.min(1,h.reach/.6);
    arm(i,h.x,h.y,h.angle,depth);
}
// The close guard of the first cut opens progressively with every beat.
arm(4,29,-53,-30); contact(5,535,9,-33);
Object.assign(poses[5],{tilt:17,chestX:4});
arm(6,17,-30,12);arm(7,19,-27,11);arm(8,22,-24,10);arm(10,22,-24,10);
arm(11,22,-20,9,.87);arm(12,11,-15,9,.68);arm(13,5,-14,8,.65);
arm(14,21,-20,4,.91);contact(15,585,-14,-25);
arm(16,37,-40,-35);arm(17,26,-64,-68);
arm(18,-16,-71,-133);arm(20,-16,-71,-133);
// Rotate the shoulder and point around the same arc. Neither camera nor
// actor is enlarged. Both ends of the flip have identical horizontal reach.
arm(21,-25,-49,171);contact(22,-645,192,-83);
arm(23,-31,-109,235);arm(24,8,-119,295);
contact(25,645,13,-64);arm(26,39,-46,18);arm(27,38,-36,14);
arm(28,34,-28,11);arm(30,34,-28,11);
contact(37,715,9,-34);
Object.assign(poses[37],{tilt:33,chestX:22});
arm(38,58,-37,14);arm(39,53,-34,12);arm(40,52,-29,9);
// Two-handed K, all five taps and the delayed off-hand cut share the same tip.
contact(53,645,23,-50);arm(54,53,-50,24);arm(55,51,-48,23);arm(56,46,-44,21);
for(const [i,angle,y] of [[61,11,-40],[69,-10,-19],[77,-19,-18],[85,26,-67],[93,21,-51]])
    contact(i,645,angle,y);
for(const i of [62,70,78,86,94,63,71,79,87,95]){
    const h=grip(i),a=Math.min(23,h.angle);
    arm(i,h.x,Math.min(h.y,-7-124*Math.sin(a*rad)),a, i%8===7?.85:1);
}
contact(105,585,10,-29);
arm(106,32,-34,14);arm(107,30,-28,12);arm(108,31,-26,10);
// Recovery folds back from the furthest point. Especially on a miss the
// wrist must not carry the tip past the contact plane after the active frame.
for(const i of [5,15,25,37,53,61,69,77,85,93,105]){
    const limit=edge(poses[i])[2];
    for(let t=1;t<=3;t++){
        const h=grip(i+t),x=edge(poses[i+t])[2];
        if(!h || x<=limit-2*t)continue;
        arm(i+t,h.x-(x-limit+2*t),h.y,h.angle,h.reach/full);
    }
}
poses[10].items=poses[8].items.map(h=>({...h}));
const cuts=[
  {hit:5,tail:[-10,-73],a:[28,-150],b:[142,-93],width:15},
  {hit:15,tail:[10,-26],a:[47,11],b:[125,10],width:15,up:true},
  {hit:25},
  {hit:37,tail:[-61,-62],a:[-9,-200],b:[163,-163],width:26},
  {hit:53,tail:[-26,-131],a:[69,-174],b:[142,-61],width:24,heavy:true},
  {hit:105,tail:[-7,-73],a:[34,-142],b:[142,-87],width:16}
];
// The contact bloom is emitted by Stage.BladeContact, never baked into
// the travelling sword. Even at 1 unit outside the hurtbox a whiff reads cleanly.
const origin=[864,1188],resolution=3;
function trail(index,i,t){
    const c=createCanvas(1740,1584),g=c.getContext('2d');
    g.translate(...origin);g.scale(resolution*fx,resolution*fx);
    const [a,b,x,y]=edge(poses[i]).map(x=>x/fx);
    if(index===2)chain.turn(g,i,t,[x,y]);
    else {
        // The hard rim ends at the metal. Don't let the last Bezier
        // handle curl back through a fighter just outside the live range.
        const s=cuts[index];
        sweep(g,{...s,b:[Math.min(s.b[0],x-9),s.b[1]]},t,[a,b],[x,y]);
    }
    g.resetTransform();g.globalCompositeOperation='destination-in';
    g.globalAlpha=[1,1,.98,.91,.81,.66,.48,.31,.16,.06][t];
    g.fillStyle='#fff';g.fillRect(0,0,c.width,c.height);
    return c;
}
async function bake(brush,releaseCanvases){
    for(let i=21;i<25;i++)brush(4460+i-21,trail(2,i,0),module.exports);
    for(const [index,s] of cuts.entries()){
        await releaseCanvases();
        for(const hold of index===4?[7,0,4]:[4,0]){
            for(let t=0;t<10;t++){
                if(!hold&&(t===0||index!==4&&t>=7))continue;
                const blocked=index===4&&hold===4;
                if(blocked&&t<=4)continue;
                const id=blocked?4470+t:(hold?4300:4400)+10*index+t;
                const pose=s.hit+Math.min(3,Math.max(0,t-hold));
                brush(id,trail(index,pose,t),module.exports);
            }
        }
    }
    for(let i=0;i<stormPoses.length;i++)for(const shadow of [false,true])for(const back of [false,true]){
        if(!shadow && !back)await releaseCanvases();
        const first=4500+(back?100:0)+(shadow?50:0);
        const frames=storm.strip(i,shadow,back,poses,fx);
        for(const [j,image] of frames.entries())brush(first+i*7+j,image,storm);
    }
}
module.exports={poses,trail,origin,resolution,bake};
