// DULG ground J. A dedicated set of keys keeps the air-pair, sheath branch
// and replay poses intact. Angles in the rig are clockwise with Y down.
const {createCanvas}=require('@napi-rs/canvas');
const {poses:original,edge}=require('./jab.cjs');
const {sweep,splinter}=require('./jab-fx.cjs');
const {pose,scab,sword}=require('../motion.cjs');
const poses=[];
function key(tilt,x,y,u,v,a,r,sx,sy,sa,depth=.64) {
    poses.push(pose(1200+poses.length,tilt,x,y,scab(sx,sy,sa,depth),sword(u,v,a,r)));
}
function take(i){poses.push({...original[i],f:1200+poses.length});}
// Draw out of neutral, with a compact overhand first cut.
take(0);take(11);take(12);take(13);
key(-1,-1,-43,38,-51,-28,.65,-35,-19,2);
key(23,10,-38,34,-31,10,.49,-34,-20,7);
key(29,14,-37,35,-21,14,.48,-32,-25,14);
key(23,11,-37,34,-17,13,.48,-34,-22,10);
key(13,6,-39,30,-13,10,.49,-31,-18,5);
take(0);
// Tight rising return. The shoulder continues to coil behind the body.
take(8);take(21);take(22);take(23);take(24);
key(15,8,-39,38,-29,-15,.54,-34,-22,12);
key(9,5,-39,39,-45,-35,.60,-35,-22,11);
key(-4,-2,-41,26,-64,-68,.60,-34,-20,6);
key(-9,-4,-40,-16,-71,-133,.60,-36,-19,-3);
take(0);
// Tuck, invert at the apex, lead with the point, open on the way down.
// Only the visual center rises. The player remains on the same floor.
take(18);
key( 27,  8,-47,-25,-37,171,.437, 26,-26, 34,.32);
key( 90,  5,-70,-35,-74,192,.64, 12,-34, 99,.37);
key(161, -5,-83,-26,-98,235,.66,-32,-62,145,.39);
key(225, -9,-86,  8,-115,295,.55,-39,-88,215,.32);
key(289, -5,-68, 38,-61, 13,.62, -6,-97,264,.40);
key(333, -9,-50, 40,-37, 18,.59,-37,-56,309,.35);
key(377,  8,-38, 39,-24, 14,.58,-34,-25,373,.56);
key(390, 13,-34, 35,-17, 11,.52,-26,-29,382,.62);
take(0);
// Reload from the low landing and let the last swing travel farther.
take(28);
key(  8,  3,-39,39,-34,-12,.60,-32,-18,9);
key(-10, -7,-44,27,-68,-54,.69,-36,-14,2);
for(let i=33;i<44;i++)take(i);

const origin=[816,1040],resolution=4;
const cuts=[
  {hit:5,tail:[-10,-73],a:[28,-150],b:[157,-93],width:15},
  {hit:15,tail:[10,-26],a:[47,17],b:[143,16],width:15,up:true},
  {hit:25,width:20},
  {hit:37,tail:[-61,-62],a:[-9,-206],b:[190,-163],width:26}
];
function surface(){
    const c=createCanvas(1680,1440),g=c.getContext('2d');
    g.translate(...origin);g.scale(resolution,resolution);
    return [c,g];
}
function turn(g,last,t,point=null) {
    // A single continuous edge, fitted through the actual tip of each pose.
    // The first segment lifts from the ground on the left. The opposite
    // bank is still luminous on the first contact tick.
    const [x,y]=point||edge(poses[last]).slice(2);
    const rx=126,ry=96,cy=-99;
    const angle=Math.atan2((y-cy)/ry,x/rx);
    const end=angle+(last>=25||angle<0 ? Math.PI*2 : 0);
    const radius=Math.hypot(x/rx,(y-cy)/ry);
    const n=144, rows=[];
    const start=.44*Math.PI+Math.min(3.75,Math.max(0,t)*.22+Math.max(0,t-3)*.34);
    for(let k=0;k<=n;k++){
        const u=k/n,h=start+u*(end-start),r=1+(radius-1)*u**5;
        rows.push([rx*r*Math.cos(h),cy+ry*r*Math.sin(h)]);
    }
    const wide=(last<25?13:22)*Math.max(.28,1-.085*t);
    const grad=g.createLinearGradient(-120,0,135,0);
    for(const [k,col] of [[0,'#3851d9'],[.43,'#053ebc'],[.75,'#037dff'],[1,'#a8fbff']])grad.addColorStop(k,col);
    function band(lo,hi,color,from=0,to=n){
        g.beginPath();
        for(let side=0;side<2;side++)for(let k=from;k<=to;k++){
            const j=side?to+from-k:k,p=rows[j],a=rows[Math.max(j-1,0)],b=rows[Math.min(j+1,n)];
            const x=b[0]-a[0],y=b[1]-a[1],u=j/n;
            const w=wide*(.38+u)*Math.sin(u*Math.PI)**.6/Math.max(.001,Math.hypot(x,y));
            const r=side?lo+(hi-lo)*(from||to<n?Math.sin((j-from)*Math.PI/(to-from)):1):lo;
            g.lineTo(p[0]-y*r*w,p[1]+x*r*w);
        }
        g.closePath();g.fillStyle=color;g.fill();
    }
    band(-.6,1.25,'#0272ff29');band(-.27,1.1,'#3680ff59');
    band(-.04,1,grad);band(.03,.62,'#00bfffca');band(.02,.34,'#95f6ff');band(0,.17,'#fff');
    for(let i=0;i<23;i++){
        const p=i*43%112,q=.28+(i*37%65)*.014;
        band(q,q+.091,i%3?'#061295c4':'#89ebffda',p,p+9+i%22);
    }
    band(-.21,-.157,'#e6faff',31,138);band(.8,.85,'#56dbff',19,116);
}
function bakeChain(brush) {
    for(let i=21;i<25;i++){
        const [c,g]=surface();
        turn(g,i,0);
        brush(4050+i-21,c,module.exports);
    }
    for(const [index,s] of cuts.entries())for(const miss of [false,true])for(let t=0;t<10;t++){
        if(miss && (t===0||t>=7))continue;
        const [c,g]=surface();
        const id=s.hit+Math.min(3,Math.max(0,t-(miss?0:4)));
        const [a,b,x,y]=edge(poses[id]);
        if(index===2)turn(g,id,t);
        else sweep(g,s,t,[a,b],[x,y]);
        splinter(g,s,t,[a,b],[x,y]);
        g.resetTransform();g.globalCompositeOperation='destination-in';
        g.globalAlpha=[1,1,.98,.91,.81,.66,.48,.31,.16,.06][t];
        g.fillStyle='#fff';g.fillRect(0,0,c.width,c.height);
        brush((miss?4000:3900)+10*index+t,c,module.exports);
    }
}
module.exports={poses,bakeChain,turn,origin,resolution};
