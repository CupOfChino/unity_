// Short player versions of the editor tracks in Chain, Finale and Encore.
// Coordinates are stage units. Emit at the swing so the trails can keep moving
// through a held hit frame and finish after the player cancels into another move.
const {createCanvas}=require('@napi-rs/canvas');
const {glow,star,ribbon,dart,seed,mix,ease,clamp,rgb}=require('../Docs/BladeNinja/VFX/Nano/build.cjs');
const {needle,ellipse,pulse}=require('../Docs/BladeNinja/VFX/Chain/build.cjs');
const {smile}=require('../Docs/BladeNinja/VFX/Encore/build.cjs');
const {bakeAir}=require('./BladeAir.cjs');
const {PI,sin,cos}=Math;

function slam(g,t){
  // A heavy violet crescent crosses the falling edge. On landing it splits
  // into two blades skimming the floor, leaving the bounce silhouette clear.
  const a=-2.36+4.36*(1-(1-(t+3)/15)**3.6),len=3.31*(1-ease((t-1)/8));
  g.save();g.translate(-91,-69);
  for(const [r,w,col] of [[268,16,'#5430e8'],[303,6,'#057aff'],[322,1.6,'#acfbff']])
    ellipse(g,r,r*.94,a-len,len,w,col,1-ease((t-2)/6));
  g.restore();
  const power=1-ease((t-1)/7),fall=ease((t+1)/4);
  ribbon(g,k=>[58+k*70,mix(-317+30*t,32+161*fall,k),0],10,'#5d52ff',power);
  if(t<2)return;
  const d=ease((t-1)/10),k=1-d;
  for(const sign of [-1,1]){
    const x=125+sign*d*178;
    glow(g,x,196,117,'#164cff',k,.21);
    dart(g,x,196,sign===1?0:PI,124*k,6*k,'#88eaff',132*k);
    for(let i=0;i<9;i++){
      const a=-1.38*seed(i+3),m=(.5+seed(i+44))*d*177;
      dart(g,125+sign*m*cos(a),192+m*sin(a),sign===1?a:PI-a,36*k,3*k,rgb('#9bfaff',k),14*k);
    }
  }
  g.save();g.translate(125,182);pulse(g,t-2,7,.1,126,'#4c53ff');g.restore();
}
function wheel(g,t){
  const k=1-ease((t-2)/9),end=-1.48+6.4*(1-(1-(t+2)/14)**3);
  const span=3.87*sin((t+2)/14*PI),radius=202+167*ease((t+1)/6);
  for(const [r,w,alpha] of [[radius,11,1],[radius-32,2,.74],[radius+14,1.2,.78]])
    ellipse(g,r,100,end-span,span,w,'#118eff',k*alpha,-.13);
  ellipse(g,radius-8,84,.1,PI-.23,4.8,'#47eaff',k*.79,.07);
  glow(g,0,8,radius,'#108eff',.58*k,.12);
}
function marks(g,t){
  // Short intersecting nicks stay on the slowing victim until the sheath clicks.
  const release=clamp((t-7)/4),span=48+191*(1-(1-release)**3);
  for(const [age,a] of [[t,-.36],[t-3,.65]]){
    if(age<0)continue;
    g.save();g.rotate(a);
    glow(g,0,0,span*1.34,'#1477ff',.9,.16);
    dart(g,0,0,0,span,(release>0?6:2.5)*(1-release),'#deffff',span);
    g.restore();
  }
  pulse(g,t-8,4,-.23,145);
}
function yoyo(g,t){
  // The line is wound around the raised index finger. Keep the face upright.
  const a=t*PI/4-.35,lap=u=>[96+94*cos(u),-48+56*sin(u)];
  const [x,y]=lap(a),fade=1-ease((t-11)/6);
  // Clip the string at the moment the hand lets go for the finale.
  if(t<9)ribbon(g,u=>[u*x,u*y+37*u*(1-u),0],2.3,'#70edff',1-ease((t-6)/3));
  ribbon(g,u=>[...lap(a-3.7*(1-u)),0],12,'#125bff',.82*fade);
  ribbon(g,u=>[...lap(a-3.2*(1-u)),0],3,'#7afaff',fade);
  for(let i=0;i<15;i++){
    const [u,v]=lap(a-i*.19);
    glow(g,u,v,34,'#007bff',.32*fade*(1-i/15));
  }
  const p=1-ease((t%4)/3);
  star(g,95,-38,61*p*fade,.18,'#59daff');
  g.translate(x,y);g.rotate(.21*sin(a));
  glow(g,0,0,108,'#006dff',.91*fade);
  const scale=(1.45+.21*sin(a)+.19*p)*fade;
  if(scale>.02){g.scale(scale,scale);smile(g,t*2);}
}
function rain(g,t){
  // One lane, feet on y=0. The seven lanes share this strip; none homes in.
  if(t<3){
    const y=[-613,-450,-151][t];
    ribbon(g,u=>[0,mix(Math.max(-736,y-314),y+34,u),0],7,'#135fff',.81);
    g.save();g.translate(0,y);g.scale(1.55,1.98);needle(g,0,0,0,1);g.restore();
    return;
  }
  const k=1-(t-3)/5;
  glow(g,0,0,82,'#279fff',k,.27);
  dart(g,0,0,-PI/2,211*k,4*k,'#b3faff',4);
  ellipse(g,80-58*k,15-8*k,-.1,6.43,2.1,'#38bdff',k);
  star(g,0,-9,41*k,.1,'#3fadff');
  for(let i=0;i<8;i++){
    const r=(1-k)*(17+seed(i)*81),a=-.34-seed(i+5)*2.45;
    dart(g,cos(a)*r,sin(a)*r,a,17*k,2.7*k,rgb('#caedff',k),4);
  }
}
function stormHit(g,t){
  // Two ticks of an overexposed centre, then peel off in separate chips.
  // Brightness recedes well before the next hand reaches the target.
  const k=[.9,1,.58,.28,.13,.04][t];
  glow(g,0,0,220,'#0a72ff',1.3*k,.91);
  glow(g,0,0,186,'#00deff',1.63*k,.96);
  glow(g,0,0,151,'#92faff',1.84*k,.89);
  glow(g,0,0,127,'#edffff',2.15*k,.66);
  pulse(g,t,3,.07,137,'#86faff');
  glow(g,0,0,117*k,'#ffffff',2.6*k);
  glow(g,0,0,209,'#c4ffff',1.6*k,.087);
  for(let j=0;j<29;j++){
    const a=seed(j)*PI*2,r=(38+seed(j+33)*113)*Math.sqrt(1-k);
    dart(g,cos(a)*r,sin(a)*r,a,18+k*seed(j+51)*88,k*(1+seed(51+j)*6),
      rgb(j%2?'#f9ffff':'#49dfff',k),8);
  }
  // The centre stays white even as the blue fragments pass across it.
  glow(g,0,0,77*k,'#ffffff',2.4*k,.83);
}
function bakeFollow(frame){
  bakeAir(frame);
  for(const [first,paint,count,w,h,y] of [
    [3320,slam,12,960,848,448],
    [3340,wheel,12,960,448,224],[3360,marks,12,672,448,224],
    [3380,yoyo,17,624,400,236],[3400,rain,8,224,928,864],[3420,stormHit,6,448,448,224]
  ]){
    for(let t=0;t<count;t++){
      const scale=.75,c=createCanvas(w*scale,h*scale),g=c.getContext('2d');
      g.scale(scale,scale);g.translate(w/2,y);paint(g,t);
      frame(first+t,w*scale/2,Math.round(y*scale),c);
    }
  }
}
module.exports={bakeFollow};
