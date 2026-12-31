// A complete volley is four overlapping surges, a break and the paired
// diagonal. All locations are in rig units at the attacker's foot. The
// pincer centre is (70,-37). Do not rotate or recolour a previous cut.
const {createCanvas}=require('@napi-rs/canvas');
const {glow,dart,seed,rgb,mix}=require('../Nano/build.cjs');
const {poses,edge,stormPoses,counterOrder}=require('./jab.cjs');
const {cubic,steel}=require('./edge-light.cjs');
const {sin,cos}=Math;
const resolution=4,origin=[560,896],width=1600,height=1248;

// Front lip, far surface, and the follow-up slash through the centre.
// Each far stroke goes behind both actors, well above their eye line.
// The tip of each front lip is attached to the current weapon key.
const main=[
  {lip:[-80,-67,-62,-188,124,-176],w:31,
   back:[-53,-27,-60,-178,197,-165,129,-34],wake:[10,22,50,-101,128,-89,164,-23]},
  {lip:[-85,-19,-6,35,129,11],w:-24,
   back:[-93,-17,19,-28,140,-145,211,-51],wake:[133,28,119,-96,67,-165,28,-168]},
  {lip:[14,31,88,39,122,-5],w:-35,
   back:[96,32,-40,-20,13,-144,55,-191],wake:[15,-173,113,-81,79,16,185,11]},
  {lip:[-14,-181,53,-127,148,-48],w:34,
   back:[-88,-85,28,11,176,-18,219,-101],wake:[-68,-46,25,54,159,23,162,-125]},
  {lip:[-84,-158,-4,-204,53,-78],w:22,
   back:[-81,-132,-33,-159,60,-19,161,9],wake:[-80,-161,0,-114,101,8,162,31]}
];
const echo=[
  {lip:[-21,-8,22,42,129,20],w:-21,
   back:[-47,-34,-34,-143,77,-155,116,-97],wake:[50,26,130,-54,73,-154,8,-149]},
  {lip:[-51,-85,52,-194,177,-92],w:25,
   back:[-52,-79,44,-57,156,64,191,-74],wake:[2,-18,8,-145,172,-107,182,-24]},
  {lip:[-34,-29,15,-211,119,-169],w:34,
   back:[-13,-54,-50,-184,194,-157,150,-47],wake:[-48,-25,38,-116,151,-73,174,-36]},
  {lip:[-70,-24,15,19,117,40],w:-22,
   back:[-18,-4,50,-44,50,-185,92,-168],wake:[-8,-115,127,-179,184,-3,76,17]},
  {lip:[-88,-135,-17,-184,40,-59],w:23,
   back:[-60,-154,-20,-95,99,6,177,22],wake:[-83,-132,-9,-138,71,-14,177,40]}
];

function distant(g,s,t,i,shadow){
  const k=[.72,1,.91,.7,.43,.25,.08][t];
  // A tilted blue pressure wave lights the back of the fighter.
  g.save();g.translate(43,-49);g.rotate(shadow?-.43:.32);
  glow(g,0,0,119,'#0749ed',k*.78,.67);
  glow(g,15,-4,90,'#00d8ff',k*.77,.74);
  g.restore();
  const lo=[0,.04,.11,.24,.39,.61,.78][t],hi=[.65,.91,1,1,1,1,1][t];
  steel(g,s.back,s.w*.68,k,lo,hi,true);
  g.save();g.translate(-4,6);steel(g,s.back,s.w*.12,k*.62,lo+.08,hi);g.restore();
  // Pull a long ribbon around the far side during the two fastest
  // exchanges. The upper cut crests as the low one crosses the centre.
  if(i===2 || i===3){
    const veil=i===2?[-82,-97,-27,-163,157,56,210,-58]:
        [-82,-34,-28,-111,120,-108,182,-28];
    steel(g,veil,i===2?-17:12,k*.98,lo,hi);
    glow(g,71,-38,112,'#00f2ff',.96*k,.83);
  }
  if(i===4)return;
  // Air dragged off the scabbard is a broken fan, not a second silhouette.
  for(let j=0;j<21;j++){
    const r=seed(27*i+j),x=6-62*r+t*6,y=-17-56*seed(j+132);
    dart(g,x,y,[.33,-.13,-.47,.45][i],33*r+18,1.7*r+.05,rgb('#66dcff',.6*k),27*r);
  }
}
function burrs(g,path,t,power){
  for(let j=0;j<25;j++){
    const f=.1+.86*seed(j+36),q=seed(j+56),[x,y]=cubic(path,f),[u,v]=cubic(path,f+.002);
    const a=Math.atan2(v-y,u-x)+(q-.5)*.71,k=(t+1)*(1+q*3.8);
    dart(g,x+cos(a)*k,y+sin(a)*k+(seed(j)*2-1)*12,a,4+q*12,
      .3+q*1.25,rgb(j%3?'#78ebff':'#fcffff',power),4);
  }
}
function near(g,s,t,i,shadow,hand,keys,spread){
  const [a,b,x,y]=edge(keys[hand]).map(v=>v/spread);
  // Short strokes are lit strongly at the leading edge. As the point
  // recoils, roll up the exposed arc instead of shrinking an entire sprite.
  if(t<=2){
    // On the rising and reverse strokes the tip travels nearly a
    // semicircle in two ticks. Follow it with the tangent of the lip.
    let lip=s.lip;
    const motion=shadow?counterOrder[i]:i;
    if(t>0 && motion===2)lip=t===1?[3,22,99,42,154,-39]:[30,29,139,12,168,-84];
    if(t>0 && motion===3)lip=t===1?[-7,-169,79,-121,127,2]:[70,-125,140,-53,84,38];
    const p=[...lip,x,y],alpha=[1,.98,.68][t];
    const wide=s.w*(t===2?.67:1);
    steel(g,p,wide,alpha,[0,.1,.29][t]);
    const lens=[a,b,mix(a,x,.42),mix(b,y,.42)-.3,mix(a,x,.77),mix(b,y,.77)-.5,x,y];
    steel(g,lens,5.1,.83);
    glow(g,x,y,16,'#25ddff',alpha);
    burrs(g,p,t,alpha);
  }
  if(i===2 && t<=3){
    const hot=[.55,.94,.72,.33][t];
    const streamer=shadow?[-66,-3,33,-137,54,-33,190,-33]:
        [-95,-73,3,-18,121,4,202,-93];
    steel(g,streamer,-15,hot,.077*t,.72+.145*t);
  }
  if(i===4){
    // Leave the first incision visible through the other blade's +3 contact.
    // The second incision is independently pulled back, with an earlier exit.
    const k=(shadow?[1,1,.67,.35,.08,0,0]:[.63,.79,.98,1,.83,.36,.1])[t];
    steel(g,s.wake,shadow?-12:11,k,0,.81+Math.min(t,2)*.095);
    return;
  }
  const age=t-(shadow?0:1);
  if(age<0)return;
  const k=[.48,.98,.93,.65,.3,.11,.03][age];
  const lo=[0,.01,.08,.24,.44,.67,.87][age],hi=[.46,.81,1,1,1,1,1][age];
  steel(g,s.wake,-s.w*.57,k,lo,hi);
  // A small pressure front travels ahead of the returning edge.
  const [px,py]=cubic(s.wake,hi);
  glow(g,px,py,17,'#21baff',.7*k);
  if(age<4)burrs(g,s.wake,age,k*.68);
}
function strip(i,shadow,back,keys=poses,spread=1){
  const s=(shadow?echo:main)[i],row=stormPoses[shadow?counterOrder[i]:i];
  return Array.from({length:7},(_,t)=>{
    const c=createCanvas(width,height),g=c.getContext('2d');
    g.translate(...origin);g.scale(resolution,resolution);
    if(back)distant(g,s,t,i,shadow);
    else near(g,s,t,i,shadow,row[t+1],keys,spread);
    return c;
  });
}
function makeStormSlashes(shadow=false,back=false){
  return main.map((_,i)=>strip(i,shadow,back));
}
module.exports={makeStormSlashes,strip,origin,resolution};
