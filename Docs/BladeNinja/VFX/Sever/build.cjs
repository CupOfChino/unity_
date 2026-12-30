// 八招后的终结。演出按 60 Hz 排列，接触只记一次。坐标沿用月下演武台。
const fs=require('node:fs'),path=require('node:path');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {track,sound,glow,disc,line,poly,dart,star,seed,grad,rgb,ease,mix,clamp,puppet}=require('../Nano/build.cjs');
const {ellipse,pulse}=require('../Chain/build.cjs');
const {pose,closed,render,tex}=require('../motion.cjs');
const {hand}=require('../../Parts/rig.js');
const base=require('../Nano/Nano.vfx.json');
const {sin,cos,PI,hypot,min,max,abs,exp}=Math,rad=PI/180,tau=PI*2;
// 全程不露刃。第 30 帧压鞘瞬闪，下一帧空间刀线已经扫入画面。
const sec=f=>f/60,N=192,touch=30,vanish=touch+2,latch=111,rupture=126,release=174;
const at=(x,y)=>({x:x-400,y:276-y}),front={behind:false},target={side:'right',y:0};
const marks=(arr,own=false)=>arr.map(([f,x,y,snap])=>({at:sec(f),x:x-(own?565:265),y:(own?342:237)-y,
  ...(own?{reach:0,face:-1}:{}),...(snap?{snap:true}:{})}));
// 靶心始终停在命中点。主断面、爆光和余波随这一个世界坐标走。
const tx=689,ty=397,mx=132,my=69,slope=(ty-my)/(tx-mx),seam=x=>ty+(x-tx)*slope;
const split={start:sec(112),peak:sec(119),end:sec(130),from:[mx,my],to:[tx,ty],slide:85,gap:34};
const project={
  version:1,name:'刀忍 · 十亿响刀落',model:base.model,rightModel:null,duration:sec(N),
  actors:{left:{...base.actors.left,action:'rift',cues:[]},right:base.actors.right},
  steps:marks([[0,288,493],[8,267,493],[20,248,493],[vanish-1,248,493],
    [vanish,-475,493,1],[74,-475,493],[75,354,493,1],[80,374,493],[87,384,493],[112,384,493],
    [143,384,493],[162,375,493],[N,375,493]],true),
  targetSteps:marks([[0,tx,ty],[touch,tx,ty],[N,tx,ty]]),
  stage:{grid:false,background:'#050d23',fracture:split,camera:{enabled:true,keys:[
    [0,.728,-27,-36],[8,.764,-19,-48],[20,.807,2,-67],[29,.817,4,-71],
    [touch,.862,8,-87],[31,.845,-4,-78],[33,.802,-9,-54],[38,.748,-17,-28],
    [43,.729,-14,-18],[50,.751,-12,-21],
    [57,.725,-9,-11],[71,.769,-11,-18],[76,.784,-5,-18],[88,.81,2,-24],[106,.855,4,-32],[110,.855,4,-32],
    [111,.811,-1,-24],[115,.761,0,-19],[121,.741,0,-18],[125,.744,0,-18],
    [126,.835,-23,-27],[127,.831,-6,-3],[128,.82,-26,-17],[130,.818,-16,-8],
    [134,.792,-24,-35],[140,.798,-32,-42],[152,.802,-39,-51],
    [160,.79,-35,-44],[release,.754,-30,-38],[N,.728,-27,-36]
  ].map(([f,z,x,y])=>({at:sec(f),zoom:z,x:x+400*(1-z),y:y+240*(1-z)}))}},
  hits:[sec(touch)],audioCues:[],layers:[{...base.layers[0],duration:sec(N)}],imported:[base.imported[0]]
};
function add(tag,name,a,b,w,h,step,paint,opts={}){
  track(tag,name,a,b,w,h,step,(c,f,p,n)=>paint(c,n,f,p),{scene:project,group:'rift',res:.75,...opts});
}
// carry 只绘制刀鞘和柄。第二只手锁在同一根柄上，两手随整刀下压。
function press(f,tilt,cx,cy,x,y,a,scale=.7){
  const grip=37.7;
  return pose(f,tilt,cx,cy,hand('carry',x,y,a,true,false,scale),
    hand('grip',x+grip*cos(rad*a),y+grip*sin(rad*a),a));
}
// 斩后双手一起压下整把带鞘的刀，鞘身随镜头方向缩短，刀镡始终贴紧鞘口。
const vertical=(f,y,tilt=0,x=0)=>press(f,tilt,0,-38,x,y,-90,Math.min(.7,(15-y)/140));
const poses=[
  pose(0,0,0,-38,closed(-32,-7,-15,.79)),
  press(4,-9,-4,-41,-28,-18,-9),press(8,-6,-3,-43,-32,-26,-3),
  press(13,17,5,-37,-33,-21,5),press(20,36,12,-31,-36,-13,11),
  press(25,45,16,-28,-37,-10,13),press(29,48,17,-27,-38,-9,14),
  pose(vanish,0,0,-38,closed()),
  press(75,-25,-14,-47,22,-63,-36),press(77,-14,-7,-45,13,-91,-63),
  press(79,-8,-4,-42,6,-111,-78),vertical(81,-122,-4),
  vertical(85,-115),vertical(90,-93),vertical(94,-68),vertical(98,-49),
  vertical(103,-36),vertical(107,-29),vertical(111,-12,3),
  vertical(117,-11,-5,21),vertical(134,-10,-7,23),
  pose(147,-6,-3,-39,closed(-11,-11,-67,.24)),pose(152,6,3,-39,closed(-20,-12,-39,.34)),
  pose(158,8,4,-36,closed(-30,-9,-16)),pose(165,-4,-2,-38,closed(-31,-8,-12)),
  pose(174,0,0,-38,closed(-32,-7,-15,.79))
];
// 刀线两端均在可视区外。前三组先后扫过，最后一道与编辑器的主断面共线。
const cuts=[
  [touch,949,547,-155,-48],[32,-230,476,1040,-39],[34,253,-148,87,646],
  [42,1035,58,-226,311],[44,-230,86,1030,512],[46,856,-142,620,634],
  [55,1040,617,274,-155],[57,-227,581,1027,332],[59,607,649,308,-151],
  [68,-230,seam(-230),1040,seam(1040)]
];
const firstCut=cuts[0][0],sweep=4,afterSweep=cuts.at(-1)[0]+sweep;
function actors(){
  add('shadow','地面 · 离身与重现',0,N,272,52,3,(c,n)=>{
    const a=1-ease((n-touch)/3)+ease((n-75)/9);
    glow(c,0,0,122,'#030820',a,.14);
  },{side:'left',anchor:'feet',y:0,res:.35});
  add('veil','夜色 · 抽光',4,151,1280,800,2,(c,n)=>{
    const k=(.18*ease((n-4)/16)+.49*ease((n-touch+1)/4)-.25*ease((n-firstCut+1)/12))*(1-ease((n-124)/27));
    c.fillStyle=rgb('#020424',k);c.fillRect(-640,-400,1280,800);
  },{res:.075});
  const wood=(c,n)=>{
    if(n<touch||n>=release)return puppet(c,0,.1);
    const fade=1-ease((n-release+16)/16);
    const hue=n<touch+4?'#c9f9ffeb':n<touch+12?'#346bfc96':n<112?'#13299485':
      n<rupture?'#8cc8ffac':n<132?'#f2ffffee':rgb('#2371e4',.54*fade);
    puppet(c,0,.1,hue);
    // 色温和裂纹随刀光变化，命中姿势和脚点锁住，直至收势。
    for(const i of [0,4,5,7]){
      const [stamp,x,y,u,v]=cuts[i],start=stamp+1,angle=Math.atan2(v-y,u-x);
      if(n<start)continue;
      c.save();c.rotate(angle);
      const k=fade*(.48+.52*(1-ease((n-start)/9)));
      glow(c,0,0,111,'#1c8aff',k,.087);
      line(c,rgb('#bdfcff',k),1.8,[-72,0],[72,0]);
      c.restore();
    }
  };
  // 两段只改变受光。合并连续相同帧，给九招工程留出空间。
  for(const [name,from,to,step] of [['hold',0,rupture,2],['still',rupture,N,2]]){
    add(name,from?'木人 · 斩后原地定格':'木人 · 首刀锁定',from,to-.0001,292,292,step,wood,{...target,res:.88});
    const asset=project.imported.at(-1);
    const frames=[],times=[];
    asset.frames.forEach((v,i)=>{if(v===frames.at(-1))times[times.length-1]+=asset.times[i];else{frames.push(v);times.push(asset.times[i])}});
    Object.assign(asset,{frames,times});
  }
  add('pressure','蓄力 · 双手压鞘',0,touch-.0001,306,229,1,(c,n,f,p)=>{
    const k=.59+.41*ease(p);
    glow(c,0,0,84,'#185bff',k*.79,.5);
    for(let i=0;i<18;i++){
      const a=seed(i+24)*tau,t=(seed(i+9)+.9*p+.14*p*p)%1;
      const r=(1-t)*(72+seed(i+31)*31)+4;
      dart(c,cos(a)*r,sin(a)*r*.72,a,19*(1-t)+5,1.55,
        rgb('#83eaff',k*sin(t*PI)),2);
    }
    const r=81-71*ease(p);
    ellipse(c,r,r*.72,-f*.14,PI*1.22,3.2,'#189fff',k,.22);
    ellipse(c,r,r*.72,-f*.14,PI*.72,1.6,'#bcf7ff',.93,.22);
    ellipse(c,r*.82,r*.62,PI-f*.14,PI*.7,2.4,'#4ecaff',k,-.22);
    glow(c,0,0,20,'#72ecff',k);
    disc(c,0,0,1.5+2*p,rgb('#eeffff',k));
  },{side:'left',anchor:'sheath',y:0,...front,res:.78});
  add('entry','压鞘 · 瞬闪',touch,touch+21,1220,600,1,(c,n,f)=>{
    c.save();c.translate(-293,72);
    const flare=1-ease(f/7);
    glow(c,0,0,245,'#31a4ff',flare);
    star(c,0,0,191*flare,.06,'#69f5ff',.104);
    star(c,0,0,82*flare,.82,'#1d7dff');
    c.restore();
    c.save();c.translate(tx-490,ty-410);pulse(c,n-touch,14,-.12,161);c.restore();
    for(let j=0;j<22;j++){
      const t=clamp((n-touch)/21);if(!t)continue;
      const a=-2.87+seed(j+94)*2.7,r=324*(1-(1-t)**2)*seed(j+13);
      dart(c,tx-490+r*cos(a),ty-410+r*sin(a),a,64*(1-t),1.8,rgb('#adebff',1-t),6);
    }
  },{...at(490,410),...front,res:.68});
  add('seal','定格 · 靶心裂光消散',rupture+6,release,320,304,2,(c,n,f,p)=>{
    const k=1-ease((p-.56)/.44);
    glow(c,0,0,142,'#2062ff',.58*k);
    for(let i=0;i<12;i++){
      const a=i*tau/12+.19,r=86+seed(i+83)*24+ease(p)*21;
      const s=seed(i+18),l=(9+s*21)*k;
      dart(c,r*cos(a),r*sin(a),a+.45,l,1.5+2*s,rgb('#a0f7ff',k),4);
    }
  },{...target,...front,res:.8});
}
function cutin(){
  // 眼神和蓝色速度线沿着同一个窄斜窗掠过画面。
  add('gaze','命中 · 眼神切入',touch+1,43,1100,285,1,(c,n,f,p)=>{
    const leave=ease((n-39)/3),u=ease(f/3)*(1-leave),h=u*68;if(!h)return;
    c.save();c.rotate(-.09);
    c.save();c.beginPath();c.rect(-550,-h,1100,h*2);c.clip();
    c.fillStyle=grad(c.createLinearGradient(-550,0,550,0),[[0,'#071550'],[.39,'#1673ef'],[.83,'#010622'],[1,'#091947']]);
    c.fillRect(-550,-h,1100,2*h);
    for(let j=0;j<64;j++){
      const x=((j*97+f*33)%1350)-680,y=seed(j+21)*160-80;
      dart(c,x,y,PI,90+seed(j)*440,j%7?1:3,rgb('#74e9ff',.15+seed(j+41)*.5),26);
    }
    c.save();c.translate(190-242*ease(f/4)-43*p-364*leave,4);
    c.scale(16.2,16.2);c.translate(0,49);
    require('../../Parts/rig.js').draw(c,tex,{tilt:0,items:[]});
    c.restore();
    const X=444-840*ease((f-2)/10);
    glow(c,X,0,181,'#cef7ff',.73,.12);
    c.restore();
    for(const s of [-1,1]){
      line(c,'#22a9ff',5,[-549,h*s],[549,h*s]);
      line(c,'#dbffff',1.8,[-549,h*s],[549,h*s]);
      star(c,s*(420-880*p),s*h,55*u,.1);
    }
    c.restore();
  },{...front,...at(422,116),res:.8});
}
// 用扫过的直线剖分原始演武台。每块都是可单独滑动和翻转的凸多边形。
function divide(points,[,x,y,u,v],sign){
  const s=(a,b)=>sign*((a-x)*(v-y)-(b-y)*(u-x));
  const out=[];
  for(let i=0;i<points.length;i++){
    const a=points[i],b=points[(i+1)%points.length],p=s(...a),q=s(...b);
    if(p>=0)out.push(a);
    if((p<0)!==(q<0))out.push([mix(a[0],b[0],p/(p-q)),mix(a[1],b[1],p/(p-q))]);
  }
  return out;
}
function facets(bg){
  let planes=[{vertices:[[-239,-159],[1039,-159],[1039,639],[-239,639]],shifts:[]}];
  for(const [i,cut] of cuts.slice(0,-1).entries()){
    const [f,x,y,u,v]=cut,d=hypot(v-y,u-x);
    planes=planes.flatMap(({vertices,shifts})=>[-1,1].map(sign=>({
      vertices:divide(vertices,cut,sign),shifts:[...shifts,{f,dx:sign*((v-y)*1.4+(u-x)*(i%2?2.7:-3.6))/d,
        dy:sign*((x-u)*1.4+(v-y)*(i%2?2.7:-3.6))/d}]
    })).filter(p=>p.vertices.length>2));
  }
  const tiles=planes.map(({vertices,shifts},id)=>{
    const mid=i=>vertices.reduce((s,v)=>s+v[i],0)/vertices.length;
    const x=mid(0),y=mid(1),a=Math.atan2(y-ty,x-tx),z=.39+seed(id+3)*.87;
    return {vertices,shifts,x,y,a,z,id};
  });
  console.log('planes',tiles.length);
  add('tiles','空间 · 月与楼阁分片',firstCut,150,1280,800,2,(c,n)=>{
    const enter=ease((n-firstCut+1)/6),part=ease((n-latch)/10),breakup=ease((n-124)/20);
    if(!enter)return;
    c.translate(-400,-240);
    c.globalAlpha=enter*(1-ease((n-134)/15));
    c.fillStyle='#01041a';c.fillRect(-240,-160,1280,800);
    glow(c,570,196,812,'#253cff',.35+.65*part);
    for(const {vertices,shifts,x,y,a,z,id} of tiles){
      let dx=0,dy=0;
      for(const s of shifts){
        const k=ease((n-s.f-2)/sweep);dx+=s.dx*k;dy+=s.dy*k;
      }
      const drift=part*(11+z*23)+breakup*(38+z*117);
      const twist=(seed(id+77)-.5)*(part*.16+breakup*1.18);
      c.save();c.translate(x+dx+cos(a)*drift,y+dy+sin(a)*drift);
      c.rotate(twist);c.scale(1-.06*part-.42*z*breakup,cos(z*breakup*1.26));
      c.translate(-x,-y);c.beginPath();for(const pt of vertices)c.lineTo(...pt);c.closePath();
      c.save();c.clip();c.drawImage(bg,-240,-160,1280,800);
      c.fillStyle=rgb('#01052d',.23+seed(id+22)*.28);c.fillRect(-240,-160,1280,800);
      c.fillStyle=rgb(id%3?'#2866fb':'#93fbff',part*z*.23+breakup*.42);
      c.fillRect(-240,-160,1280,800);c.restore();
      c.strokeStyle=rgb('#72ddff',.26+part*.69);c.lineWidth=1.1+1.35*part;c.stroke();c.restore();
    }
  },{res:.61});
}
function blades(){
  add('lines','空间 · 三组交错刃线',firstCut,afterSweep+24,1280,800,1,(c,n)=>{
    c.translate(-400,-240);
    for(const [i,[stamp,x,y,u,v]] of cuts.entries()){
      const age=n-stamp;if(age<0||age>=28)continue;
      const k=1-ease((age-6)/22),travel=1-(1-clamp(age/sweep))**2;
      const a=Math.atan2(v-y,u-x),len=hypot(v-y,u-x),width=i%3===0?1.4:.98;
      const start=len*ease((age-14)/15),tip=len*travel,energy=1-ease((age-2)/6);
      if(tip<=start)continue;
      c.save();c.translate(x,y);c.rotate(a);
      const color=i%3===2?'#626aff':'#168aff';
      for(const [w,tint,opacity] of [[26,color,.14],[11,color,.43],[5,'#4dcfff',.62],[2,'#f9ffff',1]]){
        line(c,rgb(tint,k*opacity),width*w*(.62+energy*.46),[start,0],[tip,0]);
      }
      if(energy>0){
        glow(c,tip,0,177,color,energy,.22);
        dart(c,tip,0,PI,376,5*energy,'#e4ffff',19);star(c,tip,0,46*energy,.12);
        line(c,rgb('#dcffff',energy*.69),1.35,[tip-193,-8],[tip+46,-6]);
        for(let j=0;j<11;j++){
          const b=seed(33*i+j),px=tip-b*332,py=b*(seed(j*8+i)-.5)*110;
          dart(c,px,py,PI-.002*py,49*seed(j+39),1.39,rgb('#9ffaff',energy),3);
        }
      }
      c.restore();
    }
  },{...front,res:.63});
  // 飞行时逐帧扫过，最后一刀到达之后才隔帧采样余光。
  const lines=project.imported.at(-1);
  const flight=afterSweep-firstCut;
  lines.frames=lines.frames.filter((_,i)=>i<flight||(i-flight)%2===0);
  lines.times=lines.frames.map((_,i)=>sec(i<flight?1:2));
  add('main','断界 · 月心到靶心',109,146,1280,800,1,(c,n,f,p)=>{
    c.translate(tx-400,ty-240);c.rotate(Math.atan(slope));
    const k=ease(f/4)*(1-ease((f-17)/18));
    for(let i=0;i<2;i++){
      c.save();c.scale(i?-1:1,1);
      const len=1100*ease(f/5);
      for(const [w,color,op] of [[45,'#3556ff',.21],[19,'#258fff',.52],[7,'#4eefff',.9],[3,'#ffffff',1]])
        line(c,rgb(color,k*op),w,[0,0],[len,0]);
      for(let j=0;j<20;j++){
        const x=seed(i*23+j)*910,y=(seed(j+47)-.5)*min(108,f*4);
        if(x>len)continue;
        dart(c,x,y,0,seed(j+29)*106,1.1*k,rgb('#77f8ff',k*.8),13);
      }
      c.restore();
    }
    glow(c,-200,0,651,'#02d6ff',.82*k,.054);
    star(c,-hypot(tx-mx,ty-my),0,73*k,.12,'#01caff');
  },{...front,res:.66});
  add('draw','收势 · 鞘口聚光',80,111,254,208,1,(c,n,f,p)=>{
    const k=sin(PI*p)**.62,r=78-67*ease(p);
    glow(c,0,0,74,'#2586ff',.8*k);
    ellipse(c,r,r*.48,f*.19,1.45*PI,2.5,'#7cdfff',k,-.12);
    star(c,0,0,44*k,.13);
  },{side:'left',anchor:'sheath',y:0,...front,res:.83});
  add('lock','合鞘 · 横闪',108,135,1230,294,1,(c,n,f,p)=>{
    const k=ease(f/3)*(1-ease((f-4)/14)),r=k*585;
    glow(c,0,0,550,'#228cff',k,.092);glow(c,0,0,169,'#46f5ff',k,.38);
    dart(c,0,0,0,r,6*k,'#ebffff',r);star(c,0,0,129*k,.07,'#15aaff');
  },{...front,side:'left',anchor:'sheath',y:0,res:.78});
}
function explode(){
  add('prism','裂片 · 前后景冰晶',112,167,1280,800,1,(c,n,f,p)=>{
    c.translate(tx-455,ty-282);
    for(let i=0;i<86;i++){
      const t=clamp((f-seed(i+23)*15)/(31+seed(i+39)*15));if(!t||t>=1)continue;
      const a=i*2.4+seed(74+i)*.91,r=(.25+seed(2*i)*.92)*(31+865*(1-(1-t)**3));
      const x=r*cos(a),y=r*sin(a)*.77+t*t*174;
      const size=(.54+seed(i+74)*1.36)*(i%8===1?37:13)*sin(PI*t)**.77;
      c.save();c.translate(x,y);c.rotate(a+t*(seed(i+47)-.5)*6.3);
      c.scale(size,size*cos(t*8+i));c.globalAlpha=1-ease((t-.54)/.46);
      const k=sin(13*t+i);
      poly(c,k>.76?'#cdffff':i%2?'#1454df':'#2229a9',[-1.38,-.27],[.3,-.5],[1.42,.33],[-.39,.29]);
      poly(c,k<-.64?'#ecffff':'#56cbff',[-1.38,-.27],[.3,-.5],[-.39,.29]);
      line(c,'#d5fbff',.07,[-1.38,-.27],[.3,-.5],[1.42,.33]);c.restore();
    }
  },{...front,res:.62});
  add('nova','断空 · 冰蓝冲击',121,153,1280,800,1,(c,n,f,p)=>{
    c.translate(tx-400,ty-240);
    const k=ease(f/5)*(1-ease((f-6)/18)),r=ease(f/14);
    glow(c,0,0,920,'#183fff',k);glow(c,0,0,676,'#167cff',k,.78);
    for(let j=0;j<39;j++){
      const a=seed(j+37)*tau,len=234+533*seed(j+53);
      dart(c,0,0,a,len*r,k*(j%4?4:26),rgb(j%2?'#76faff':'#409aff',k*.86),14);
    }
    for(const s of [-1,1]){
      c.save();c.scale(s,1);
      for(let j=0;j<29;j++){
        const x=seed(j+39)*784*r,y=seed(j+47)*520-247;
        dart(c,x,y,.08*y/250,174+seed(j)*357,k*(j%4?.95:4.7),rgb('#7beeff',k*.6),18);
      }
      c.restore();
    }
    glow(c,0,0,396,'#afffff',k);glow(c,0,0,596,'#6eefff',k,.13);
    star(c,0,0,k*510,.23,'#2a96ff',.092);
    star(c,0,0,k*354,.23+PI/4,'#31cfff',.14);
    glow(c,0,0,171,'#ffffff',k*1.7);
  },{...front,res:.52});
  add('wake','冲击 · 横贯余波',125,163,1280,703,2,(c,n,f,p)=>{
    const k=(1-p)**1.7,r=40+755*(1-(1-p)**3);
    c.translate(tx-400,ty-240);
    ellipse(c,r,.59*r,.25,tau,11,'#2decff',k,.23);
    ellipse(c,r*.95,.56*r,.25,tau,3,'#598aff',k,.23);
    for(let j=0;j<42;j++){
      const a=seed(j+53)*tau,R=r*seed(103+j);
      dart(c,R*cos(a),R*sin(a),a,101*k,k*2.25,rgb('#dfffff',k),6);
    }
  },{...front,res:.62});
}
function score(){
  // 所有起音用分镜的触发帧。不让风声和混响跨进合鞘前的空拍。
  fs.mkdirSync(path.join(__dirname,'Audio'),{recursive:true});
  sound({directory:__dirname,scene:project,score:({clip})=>{
    clip('13-Sight',0,sec(touch+24),74,({part,air,hit,ring})=>{
      const impact=sec(touch);
      ring(0,.16,-.38,740,.18);
      air(0,impact,p=>.62-p,180,1440,.62,.77);
      part(.01,impact-.01,-.1,(t,p)=>.38*sin(tau*(87*t+108*t*t))*sin(PI*p));
      air(impact,.22,p=>p-.55,4160,175,1.23,.045);
      ring(impact,.34,-.44,2546,.25);hit(impact,.34,.26,1.34);ring(impact,.3,.21,926,.2);
    });
    const start=firstCut-1;
    clip('14-Slices',start,sec(91-start),68,({air,ring,part})=>{
      for(const [i,[f,x,y,u]] of cuts.entries()){
        const s=sec(f-start),dir=u>x?1:-1;
        air(s,.108,p=>dir*(2*p-1)*.84,4500-176*i,281+i*62,.96,.30);
        ring(s+sec(2),.144,.48*dir,1062+i*151,.17);
      }
      part(0,sec(89-start),0,(t,p)=>.21*sin(PI*p)**2*sin(tau*(88*t-26*t*t)));
    });
    clip('15-Steel',82,sec(27),55,({air,ring,part})=>{
      air(.01,.42,0,4200,633,.32,.62);ring(.05,.36,.06,1738,.101);
      part(.01,.42,0,(t,p)=>.1*sin(tau*t*(351+p*550))*sin(PI*p)**3);
    });
    clip('16-Lock',latch,.231,83,({hit,ring,air})=>{
      hit(0,.067,0,.72);ring(.007,.22,.01,2078,.41);hit(.021,.05,-.13,.42);air(0,.17,0,4172,766,.43,.135);
    });
    clip('17-Shatter',113,sec(78),89,({hit,ring,part,random,air})=>{
      const s=sec(rupture-113);
      air(0,.34,p=>.4-p,224,2061,.86,.63);
      hit(s,.76,.06,1.65);hit(s+.057,.59,-.16,.82);
      part(s,.97,.05,(t,p)=>.51*sin(tau*(54*t-12*t*t))*exp(-4*p));
      air(s,.72,p=>p-.35,4205,187,1.47,.052);
      for(let i=0;i<45;i++)ring(s+.017+.49*(i/45)**2,.36,.94*random(),1856+random()*1334,(1-i/61)*.117);
      ring(sec(release-113),.23,.44,1741,.095);
    });
  }});
}
(async()=>{
  await render(__dirname,[['rift',0,N]],poses,'Rift');
  if(process.argv.includes('--poses-only'))return;
  const bg=await loadImage(Buffer.from(base.imported[0].frames[0].split(',')[1],'base64'));
  actors();facets(bg);
  // 木人必须画在错动的楼阁前面。
  project.layers.splice(3,0,project.layers.pop());
  // 特写与首批斩线同步，眼神放在前景，避免刃线遮住瞳孔。
  blades();cutin();explode();score();
  const bytes=JSON.stringify(project);
  console.log('standalone',bytes.length,project.layers.length,poses.length);
  const file=path.join(__dirname,'Sever.vfx.json'),temp=file+'.'+process.pid+'.tmp';
  fs.writeFileSync(temp,bytes+'\n');
  fs.renameSync(temp,file);
})().catch(e=>{console.error(e);process.exitCode=1});
