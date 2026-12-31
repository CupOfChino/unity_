// Ground attacks, painted in the editor's foot coordinates. The light runs
// in real time through hit stop. Only the weapon pose is held during contact.
const {createCanvas}=require('@napi-rs/canvas');
const {edge,poses}=require('./jab.cjs');
const {PI,sin,cos,hypot,min,max,pow}=Math;
const origin=[160,630],resolution=4;
const strikes=[
  {hit:5},
  {hit:15,tail:[5,-89],a:[74,-144],b:[191,-75],width:16},
  {hit:25,tail:[19,-22],a:[61,31],b:[148,20],width:15,up:true},
  {hit:37,tail:[-21,-56],a:[13,-174],b:[192,-150],width:22},
  {hit:53,tail:[38,-143],a:[113,-126],b:[166,-51],width:23,heavy:true}
];
const noise=i=>{const n=sin(i*41.71+8.1)*9137.72;return n-Math.floor(n)};
function wash(g,start,end,...inks){
  const ramp=g.createLinearGradient(...start,...end);
  inks.forEach((ink,i)=>ramp.addColorStop(i/(inks.length-1),ink));
  return ramp;
}
function fill(g,ink){
  g.closePath();g.fillStyle=ink;g.fill();
}
// Asymmetric shards: a needle leading edge with a shorter, split rear.
function fleck(g,x,y,dx,dy,w,ink){
  const scale=w/hypot(dx,dy),u=-dy*scale,v=dx*scale;
  g.beginPath();g.moveTo(x-dx*.34,y-dy*.34);
  g.lineTo(x+u,y+v);g.lineTo(x+dx,y+dy);
  g.lineTo(x-u*.56,y-v*.56);fill(g,ink);
}
function sweep(g,s,t,hilt,tip){
  // One continuous curve, drawn towards the live tip. Positive depth is
  // always inside the stroke, even when the edge sweeps back from below.
  const [x0,y0]=s.tail,[x1,y1]=s.a,[x2,y2]=s.b,[x3,y3]=tip;
  const start=.009*t+.0068*t*t,dir=s.up?-1:1;
  const pressure=s.width*(1+.13*sin(t*.96))*max(.22,1-.1*max(0,t-2));
  const samples=[];
  for(let i=0;i<=88;i++){
    const q=i/88,u=start+(1-start)*q,v=1-u;
    const cubic=(a,b,c,d)=>v*v*v*a+3*v*v*u*b+3*v*u*u*c+u*u*u*d;
    const tangent=(a,b,c,d)=>v*v*(b-a)+2*v*u*(c-b)+u*u*(d-c);
    const x=cubic(x0,x1,x2,x3),y=cubic(y0,y1,y2,y3);
    const dx=tangent(x0,x1,x2,x3),dy=tangent(y0,y1,y2,y3);
    const w=dir*pressure*pow(sin(q*PI),.73)*(.18+1.55*q)/hypot(dx,dy);
    samples.push({x,y,nx:-dy*w,ny:dx*w});
  }
  function strip(lo,hi,ink,first=0,last=88,rough=0){
    g.beginPath();
    for(let side=0;side<2;side++)for(let i=first;i<=last;i++){
      const j=side?first+last-i:i,{x,y,nx,ny}=samples[j];
      const f=first===0&&last===88?1:sin((i-first)/(last-first)*PI);
      const k=lo+(hi-lo)*(side?f:0)+rough*(noise(8*j+2*t)-.5);
      g.lineTo(x+k*nx,y+k*ny);
    }
    fill(g,ink);
  }
  const tint=(...inks)=>wash(g,s.tail,tip,...inks);
  // Low-density air inside the crescent. Keep the glove and the blade legible.
  g.beginPath();g.moveTo(...hilt);
  for(const p of samples)g.lineTo(p.x,p.y);
  fill(g,wash(g,hilt,tip,'#1938f900','#1d71ff16','#4cbcff48'));
  strip(-.54,1.62,'#2159ff19');
  strip(-.24,1.35,'#0a52f942');
  strip(-.11,1.07,tint('#161d7855','#132792e1','#055cfcfa','#78eeff'),0,88,.05);
  // Dried indigo tips peel off into the wake, leaving irregular gaps.
  for(let i=0;i<22;i++){
    const k=.43+noise(21+i)*.95,first=Math.floor(noise(99+i)*51);
    const last=min(87,first+8+Math.floor(noise(38+i)*34));
    strip(k,k+.036+noise(i)*.1,i%5===1?'#71cfffbc':'#0c26958c',first,last,.024);
  }
  strip(-.055,.73,tint('#3250ed6a','#1666fff1','#03aeff','#dbffff'));
  strip(-.03,.49,tint('#5074ff8a','#209cff','#63faff','#ffffff'));
  strip(0,.278,tint('#bcf5ffe0','#e3ffff','#ffffff','#ffffff'));
  strip(.32,.39,'#dfffffba',27,84);
  strip(-.19,-.145,'#92f7ffce',14,71);
  strip(.77,.807,'#4bd9ffcd',36,83);
  for(let i=0;i<31;i++){
    const j=7+Math.floor(noise(i+22)*74),p=samples[j],v=samples[j+1];
    const k=noise(i+53)*2.15-.53,life=1+noise(i+14)*4;
    const dx=(v.x-p.x)*life,dy=(v.y-p.y)*life;
    fleck(g,p.x+k*p.nx+dx*t*.09,p.y+k*p.ny+dy*t*.09,dx,dy,
      .27+noise(i)*.73,i%3?'#72ecffce':'#ebffff');
  }
}
function thrust(g,t,hilt,tip){
  // Fast compressed wedges on both sides of the sheath, never a curved swing.
  const [x,y]=tip;
  g.save();g.translate(x,y);g.rotate(Math.atan2(y-hilt[1],x-hilt[0]));
  for(const side of [-1,1]){
    g.save();g.scale(1,side);
    const end=23+t*3;
    const band=(w,ink)=>{
      g.beginPath();g.moveTo(-91+t*6,15);
      g.quadraticCurveTo(-52,5+w,end,0);
      g.quadraticCurveTo(-50,5-w,-91+t*6,15);
      fill(g,ink);
    };
    band(10,wash(g,[-80,0],[end,0],'#033eec00','#2050ff90','#128cffaa','#30cbff77'));
    band(5,wash(g,[-80,0],[end,0],'#163bef18','#3073ff','#5cffff','#ffffff'));
    band(2,'#f1ffff');
    for(let i=0;i<9;i++){
      const a=noise(i+side*75);
      fleck(g,-69+a*54+t*3,9+noise(60+i)*14,11+a*19,-4,.34+a*.5,i%2?'#4aeaff':'#359eff');
    }
    g.restore();
  }
  fleck(g,5,0,34+t*3,0,2.7,'#f3ffff');
  g.restore();
}
function splinter(g,s,t,hilt,tip){
  const [x,y]=tip,[a,b]=hilt;
  const power=s.width>=22?1.32:1;
  const blade=wash(g,hilt,tip,'#229dff00','#76ecff','#ffffff');
  const dx=(x-a)/1.34,dy=(y-b)/1.34;
  fleck(g,x-dx,y-dy,dx,dy,2.4*power,blade);
  // Broken highlights leave the contact, not an independent point source.
  const k=1-t*.088,weight=power*k;
  const angle=s.up ? -1.13 : s.heavy ? -1.6 : s.width ? .95 : .08;
  for(let i=0;i<20;i++){
    const q=noise(i+113),r=angle+(q-.5)*3.7;
    const dx=cos(r),dy=sin(r);
    const step=(2.6+noise(i+31)*3.4)*t,span=weight*(6+16*noise(i+70));
    fleck(g,x+dx*step,y+dy*step,dx*span,dy*span,
      weight*(.42+noise(i+33)*1.39),['#eaffff','#3594ff','#76edff'][i%3]);
  }
  if(s.heavy){
    for(const side of [-1,1]){
      fleck(g,x+side*8,-2,side*weight*40,-1,3.2*k,'#1b83ff');
      fleck(g,x+side*8,-2,side*weight*34,-1,1.1*k,'#f1ffff');
    }
  }
}
async function makeSlashes(hold=null){
  return strikes.map(s=>Array.from({length:10},(_,t)=>{
    const c=createCanvas(960,840),g=c.getContext('2d');
    g.translate(...origin);g.scale(resolution,resolution);
    const age=min(3,max(0,t-(hold ?? (s.heavy?7:4))));
    const [a,b,x,y]=edge(poses[s.hit+age]),hilt=[a,b],tip=[x,y];
    if(s.width)sweep(g,s,t,hilt,tip);else thrust(g,t,hilt,tip);
    splinter(g,s,t,hilt,tip);
    // Fade the composite once. Overlapping translucent fringes must not
    // keep a solid white core on the last two frames of the afterimage.
    g.resetTransform();g.globalCompositeOperation='destination-in';
    g.globalAlpha=[1,1,.98,.91,.81,.66,.48,.31,.16,.06][t];
    g.fillStyle='#ffffff';g.fillRect(0,0,c.width,c.height);
    return c;
  }));
}
module.exports={makeSlashes,resolution,origin,sweep,splinter};
