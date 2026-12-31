// Airborne J, J and the rising fist. All paths use the attacker's foot in
// stage space, y down. The weapon clock pauses for four ticks at contact.
const {createCanvas}=require('@napi-rs/canvas');
const {seed,glow,dart,star,poly,mix,clamp,ease,rgb}=require('../Docs/BladeNinja/VFX/Nano/build.cjs');
const {airpair}=require('../Docs/BladeNinja/VFX/Encore/Clips/keys.json');
const {ascend}=require('../Docs/BladeNinja/VFX/Finale/Clips/keys.json');
const {poses,edge}=require('../Docs/BladeNinja/VFX/Encore/jab.cjs');
const {pose,scab,sword}=require('../Docs/BladeNinja/VFX/motion.cjs');
const rig=require('../Docs/BladeNinja/Parts/rig.js');
const {PI,sin,cos,min,max,hypot}=Math;
const scale=6*.4*.66/.41;
function blade(id){
  const p=id<2600?airpair[id-700].pose:poses[id-2600];
  const [a,b,x,y]=edge(p).map(v=>v*scale);
  return {hilt:[a,b],tip:[x,y]};
}
const between=(a,b,t)=>[mix(a[0],b[0],t),mix(a[1],b[1],t)];

// Interpolate through the measured tip positions. The same curve supplies
// both the cutting edge and the trajectories of the loose shavings.
function path(...knots){
  return u=>{
    const v=clamp(u)*(knots.length-1),i=min(knots.length-2,Math.floor(v)),t=v-i;
    const a=knots[i-1]||knots[i],b=knots[i],c=knots[i+1],d=knots[i+2]||c;
    const at=k=>b[k]+t*.5*(c[k]-a[k]+t*(2*a[k]-5*b[k]+4*c[k]-d[k]+
      t*(3*(b[k]-c[k])+d[k]-a[k])));
    return [at(0),at(1)];
  };
}

// A cubic allows a trail to leave the held blade at its measured tangent
// without introducing an extra hinge when two successive tips almost coincide.
function cubic(a,b,c,d){
  return t=>{
    const u=1-t;
    const at=k=>u*u*u*a[k]+3*t*u*u*b[k]+3*t*t*u*c[k]+t*t*t*d[k];
    return [at(0),at(1)];
  };
}

// The pressure side is broad and translucent. Frayed indigo breaks travel
// back into the wake while a narrow, continuous highlight leads the stroke.
function foil(g,curve,width,from=0,to=1,alpha=1,wind=false){
  if(from>=to || alpha<=0)return;
  const rows=[],n=96;
  for(let j=0;j<=n;j++){
    const u=j/n,t=mix(from,to,u),[x,y]=curve(t);
    const [ax,ay]=curve(t-.002),[bx,by]=curve(t+.002),dx=bx-ax,dy=by-ay;
    const taper=sin(PI*u)**.85*(.18+1.69*u);
    const w=width*taper/max(.001,hypot(dx,dy));
    rows.push([x,y,-dy*w,dx*w]);
  }
  function band(a,b,ink,lo=0,hi=n){
    g.beginPath();
    for(let k=0;k<2;k++)for(let i=lo;i<=hi;i++){
      const [x,y,dx,dy]=rows[k?hi+lo-i:i];
      const w=k?a+(b-a)*(lo||hi<n?sin((i-lo)/(hi-lo)*PI):1):a;
      g.lineTo(x+w*dx,y+w*dy);
    }
    g.closePath();g.fillStyle=ink;g.fill();
  }
  g.save();g.globalAlpha*=alpha;
  const ramp=g.createLinearGradient(...curve(from),...curve(to));
  for(const [t,col] of [[0,'#09179230'],[.4,'#0c32ddd7'],[.75,'#008cff'],[1,'#7cffff']])
    ramp.addColorStop(t,col);
  band(-.55,1.69,'#0044ff17');
  band(-.27,1.29,'#1371ff2c');
  band(-.11,1,ramp);
  band(-.07,.68,wind?'#079fffc1':'#087cffb9');
  if(Math.abs(width)>14 && !wind){
    for(let j=0;j<24;j++){
      const k=.36+seed(j)*.98,lo=Math.floor(seed(j+32)*61);
      band(k,k+.024+.11*seed(j+93),j%4?'#0b249a88':'#81eeff88',
        lo,lo+7+Math.floor(26*seed(j+42)));
    }
    band(-.2,-.169,'#a1faffda',22,82);
    band(.81,.86,'#7eefffbc',44,91);
  }
  band(-.04,.42,'#24dfffde');
  band(-.01,.24,'#affbffed');
  band(0,wind?.073:.154,'#ffffff');
  band(.31,.37,'#dcffffe8',31,92);
  g.restore();
}

function shavings(g,curve,t,n,dir){
  for(let i=0;i<n;i++){
    const u=seed(i+12)*.75+.14,[x,y]=curve(u),[xx,yy]=curve(u+.008);
    const a=Math.atan2(yy-y,xx-x)+(seed(i+51)-.5)*1.08;
    const speed=7+seed(i+91)*16,r=(t+2*seed(i+125))*speed;
    const h=(seed(i+233)-.5)*69;
    const px=x+r*cos(a)-sin(a)*h,py=y+r*sin(a)+cos(a)*h+dir*t*t*.73;
    dart(g,px,py,a,speed*(.65+seed(i+71)),1.2+seed(i+29)*3.3,
      ['#167bff','#6ffaff','#f4ffff'][i%3],speed*.34);
  }
}

// Wash the swept blade plane only. Leave the hand, the face and the
// negative space behind them intact. The white line ends at the metal tip.
function plane(g,curve,hilt,tip,from){
  const ramp=g.createLinearGradient(...hilt,...tip);
  ramp.addColorStop(0,'#1c46ff00');ramp.addColorStop(.54,'#115aff27');
  ramp.addColorStop(1,'#00dfff7d');
  const points=Array.from({length:61},(_,i)=>curve(mix(from,1,i/60)));
  poly(g,ramp,hilt,...points);
  const dx=tip[0]-hilt[0],dy=tip[1]-hilt[1],a=Math.atan2(dy,dx),r=hypot(dx,dy);
  const [x,y]=between(hilt,tip,.45);
  for(const [w,col] of [[28,'#155eff54'],[15,'#1bbdffd9'],[6,'#f3ffff']])
    dart(g,x,y,a,r*.55,w,col,r*.45);
}

function air(g,t,down){
  // Last two anticipation keys. The upward pass skims below the opponent.
  // The return sets its tip far above the shoulder and drops on the next tick.
  if(t<0){
    const {hilt,tip}=blade(down?(t===-2?2632:706):704);
    const wake=down?cubic([329,-456],[319,-645],[204,-761],tip):path([200,-51],[449,48],tip);
    foil(g,wake,down?-21:-31,t===-2?.41:0,1,t===-2?.32:.71);
    plane(g,wake,hilt,tip,.12);
    return;
  }
  const age=max(0,t-4),sequence=down?[2661,707,704]:[705,708,2614,703,706];
  const {hilt,tip}=blade(sequence[min(age,sequence.length-1)]);
  const rail=down?
    cubic(blade(706).tip,[350,-760],[tip[0]+62,-481],tip):
    cubic([107,-31],[420+age*120,282],[934,-8-186*age],tip);
  if(t<=(down?6:8)){
    const from=down?.05*t:.052*t;
    plane(g,rail,hilt,tip,from);
    foil(g,rail,(down?81:-79)*(1-.038*t),from);
    // Streaks torn off the inner face are already sliding off the edge
    // before the held sword starts moving again.
    const tear=down?cubic([37,-561],[245,-478],[377,-317],[345,-116+29*t]):
      cubic([134,18],[352,82],[488,-72],[434,-188-29*t]);
    foil(g,tear,down?29:-24,.105*t,min(.63+.098*t,1),max(0,.76-.13*t));
    glow(g,...tip,96,'#43dfff',.64);
    glow(g,...between(hilt,tip,.23),94,'#149bff',.42);
    shavings(g,rail,t*.38,30,down?1:-1);
  }
  // Shatter off the outside of the second stroke, into the follow-through.
  if(down && t>=2){
    // Tear away from the tip's previous path, accelerating as the
    // wrist snaps down. Keep the free edge well below the overhead guard.
    const sweep=cubic([249,-708],[488,-583],[538,-176],[596,60]);
    foil(g,sweep,-27,.109*(t-2),min(1,.48+.19*(t-2)),max(0,.81-.086*(t-2)));
  }else if(!down && t>=1){
    const jet=cubic([198,-34],[392,134],[754,-121],[511,-490]);
    foil(g,jet,-35,.091*(t-1),min(1,.47+.141*t),.76);
  }
  if(t>=2){
    const e=down?path([227,-266],[284,-144],[302,-89]):path([259,-65],[308,-152],[334,-245]);
    shavings(g,e,(t-2)*.73,23,down?1:-1);
  }
  if(t>=7){
    for(let i=0;i<9;i++){
      const x=221+seed(18+i)*372,y=(down?-175:-146)+(down?1:-1)*(t-7)*25*seed(i);
      star(g,x,y,8+seed(72+i)*12,.23,'#80edff');
    }
  }
  return [1,1,.97,.9,.8,.78,.68,.5,.32,.19,.10,.04][t];
}

function uppercut(g,t){
  // Stage-space projection of LiftPair: +285 over 8 simulation ticks.
  const age=max(0,t-4),lift=Math.floor(285*age/8);
  const punch=ascend[5+min(2,age)].pose.items.find(v=>v.type==='punch');
  const x=punch.x*scale,y=punch.y*scale-lift;
  const front=[-322,-385,-434,-485,-515,-606,-714,-792,-837,-871,-901,-919][t];
  const push=ease(t/6),power=1-ease((t-5)/6);
  // Flat kick of air at the feet, followed by a single hot vertical wake.
  if(t<6){
    const k=1-t/6;
    glow(g,168,-13,336,'#008aff',k,.14);
    for(const s of [-1,1]){
      dart(g,157,-10,s>0?0:PI,242+t*36,11*k,rgb('#83ecff',k),40);
      dart(g,157,-10,s>0?0:PI,168+t*42,4*k,rgb('#ffffff',k),38);
    }
  }
  const wake=cubic([89,2],[214,-39],[231,front*.72],[249+32*push,front+55]);
  foil(g,wake,-37,.05*t,1,power);
  // The narrow white wake belongs to the fist rather than the blue crest.
  const streak=[],back=[];
  for(let i=0;i<=40;i++){
    const q=i/40,[sx,sy]=wake(mix(.036*t,1,q)),w=9*sin(PI*q)*power;
    streak.push([sx,sy]);back.unshift([sx-w,sy]);
  }
  poly(g,'#f3ffff',...streak,...back);
  // The wind breaks over the OUTER knuckles, high and forward. It never
  // circles the glove. Push the crest upward while the contact pose holds.
  const cx=364+61*push;
  glow(g,cx,front+139,251,'#084dff',.8*power,1.12);
  glow(g,cx,front+87,182,'#00eaff',.97*power);
  glow(g,cx,front+107,103,'#adfaff',.95*power);
  const lip=cubic([117,-13],[cx+170,front*.36],[cx+217,front-65],[cx-119,front+7]);
  foil(g,lip,-113,.036*t,min(1,.72+t*.07),power,true);
  const curl=cubic([304,front*.37],[cx+106,front+84],[cx+29,front-3],[cx-149,front+99]);
  foil(g,curl,-47,.058*t,min(1,.58+t*.103),power*.8,true);
  glow(g,cx,front+79,139,'#3eefff',.89*power);
  glow(g,cx+24,front+73,80,'#d3ffff',.71*power);
  for(let i=0;i<58;i++){
    const k=seed(i+3),phase=clamp((t+1.2-k*6)/10);
    if(!phase)continue;
    const px=111+seed(i+48)*371+(seed(i+32)-.5)*phase*297;
    const py=-38-k*153-phase*(184+seed(i+77)*579);
    const a=-1.53+(seed(i+72)-.5)*.42;
    const length=(19+seed(i+8)*72)*(1-phase);
    dart(g,px,py,a,length,1.5+seed(i+38)*4.7,i%3?'#62dfff':'#efffff',length*.23);
    if(t>4 && i%6===0)star(g,px,py,10+seed(i)*20,.18,'#5ddfff');
  }
  // Cut a soft hole around the actual fist, not the centre of the flare.
  const m=g.getTransform(),px=x*m.a+m.e,py=y*m.d+m.f,radius=17.5*scale*punch.size*m.a;
  g.save();g.resetTransform();
  const mask=g.createRadialGradient(px,py,radius*.79,px,py,radius*1.24);
  mask.addColorStop(0,'#ffffff');mask.addColorStop(1,'#ffffff00');
  g.globalCompositeOperation='destination-out';
  g.fillStyle=mask;g.fillRect(px-160,py-160,320,320);g.restore();
  return [1,1,1,.98,.95,1,1,.85,.68,.47,.26,.11][t];
}

// Six frames to fold into a backward roll, pass the sword below the
// opponent and snap the torso upright. The scabbard leads the rotation,
// the sword arm opens out late. Index 6 is the held hit pose.
const spinRig=[
  [   3,  1,-39,  18,-20, 172,.28, -31,-11,  -9],
  [ -39,-16,-43,  -7,-27, 179,.39,   6, -4, -47],
  [ -93,-27,-48, -59,-22, 153,.56,  13,-19, -96],
  [-156,-15,-49, -51,-13, 118,.64,  29,-44,-145],
  [-222, 15,-51, -13,  1,  74,.72,  10,-85,-200],
  [-277, 30,-43,  34, -8,  22,.74, -28,-79,-264],
  [-326, 17,-39,  38,-26, -27,.74, -42,-32,-326],
  [-365, -2,-45,  50,-53, -38,.76, -49, -9,-354],
  [-401,-22,-47,  30,-82, -58,.69, -27,  1,-374],
  [-422,-27,-46,  -3,-97, -93,.62,  -9, -4,-389],
  [-412,-22,-44, -13,-90,-111,.59,  -8, -6,-383],
  [-386,-11,-41,  12,-71, -73,.52, -22,-11,-368],
  [-365, -3,-39,  27,-45, -39,.42, -27,-10,-362],
  [-352,  4,-39,  29,-20, -11,.28, -33,-12,-366]
].map(([tilt,x,y,u,v,a,reach,sx,sy,sa],i)=>
  pose(i,tilt,x,y,scab(sx,sy,sa,.62),sword(u,v,a,reach)));

// Use the same loaded parts and body texel scale as groundJ. The caller
// trims transparencies without moving the foot anchor.
function bakeSpinRig(frame,tex){
  for(const p of spinRig){
    const c=createCanvas(1152,1152),g=c.getContext('2d');
    g.translate(576,576);g.scale(2.4,2.4);rig.draw(g,tex,p);
    frame(3700+p.f,576,576,c);
  }
}

function spinEdge(i){
  const [a,b,x,y]=edge(spinRig[i]).map(q=>q*scale);
  const lift=13*max(0,i-6); // LiftPair moves 105 units over eight active ticks.
  return {hilt:[a,b-lift],tip:[x,y-lift]};
}

function spin(g,t){
  if(t<0){
    const i=6+t,{hilt,tip}=spinEdge(i);
    if(i===0){
      star(g,...hilt,37,.08,'#56dfff');
      return .65;
    }
    // Rear plane under the turned shoulder, then a low passing arc.
    const start=spinEdge(max(0,i-2)).tip,mid=spinEdge(i-1).tip;
    const trail=cubic(start,between(start,mid,.95),between(tip,mid,.95),tip);
    foil(g,trail,-(13+6*i));
    plane(g,trail,hilt,tip,.09);
    shavings(g,trail,.3,12,-1);
    return [.3,.45,.53,.68,.77,.93][i];
  }
  const age=min(3,max(0,t-4));
  const {hilt,tip}=spinEdge(6+age);
  const first=spinEdge(5).tip;
  const pass=cubic([-146,221],[114,414],[first[0]+279,92],tip);
  if(t<=7){
    // The tip clears the far side, then the hand sweeps over the head.
    const from=t*.053;
    plane(g,pass,hilt,tip,from);
    foil(g,pass,-95+3*t,from);
    glow(g,...tip,94,'#30ceff',.74);
    shavings(g,pass,t*.43,36,-1);
  }
  // N2481: a second white crest cuts through the target into a cyan wake
  // during the held pose. Keep travelling after the user links forward L.
  const u=clamp((t+1)/6),v=clamp((t-2)/10);
  const front=cubic([311,149],[455,-152],[349,-472],[-9,-598]);
  const seam=cubic([305,92],[396,-167],[264,-426],[-114,-515]);
  const end=.42+.58*(1-(1-u)**2);
  const center=front(end*.56);
  glow(g,...center,288,'#004aff',.85*(1-v),1.13);
  glow(g,...center,211,'#06f7ff',.93*(1-v));
  foil(g,front,-116*(1-v),v,end);
  foil(g,seam,-32*(1-v),v,end*.96,.57);
  if(t<=6){
    const point=front(end*.59);
    glow(g,...point,121,'#ccffff',.86);
    star(g,...point,53,.38,'#7efaff');
  }
  shavings(g,front,t*.7,28,-1);
  if(t>=5){
    for(let i=0;i<14;i++){
      const x=86+seed(i+90)*318,y=-236-seed(42+i)*227-(t-5)*19;
      star(g,x,y,11+seed(i+63)*19,.13,'#4ecfff');
    }
  }
  return [.86,.98,1,1,.98,.94,.82,.7,.52,.36,.23,.15,.09,.04][t];
}

function bakeAir(frame){
  // Asymmetric canvases keep the foot inside the texture on either facing.
  for(const [first,w,h,x,y,paint] of [
    [3300,1056,1168,304,1024,uppercut],
    [3440,1136,1152,160,896,(g,t)=>air(g,t,false)],
    [3460,1120,1152,160,896,(g,t)=>air(g,t,true)],
    [3480,1824,1568,736,1008,spin]
  ]){
    const ratio=.75;
    const count=first===3480?20:first===3300?12:14;
    const hitFrames=first===3480?14:12;
    for(let i=0;i<count;i++){
      const c=createCanvas(w*ratio,h*ratio),g=c.getContext('2d');
      g.scale(ratio,ratio);g.translate(x,y);
      const fade=paint(g,i<hitFrames?i:i-count);
      if(fade<1){
        g.resetTransform();g.globalCompositeOperation='destination-in';
        g.globalAlpha=fade;g.fillStyle='#ffffff';g.fillRect(0,0,c.width,c.height);
      }
      frame(first+i,x*ratio,y*ratio,c);
    }
  }
}
module.exports={bakeAir,bakeSpinRig};
