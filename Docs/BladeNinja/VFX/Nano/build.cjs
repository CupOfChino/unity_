// 以秒保存人解工程，排动作、刀光和声音时统一按 60 Hz 标记。
const fs = require('node:fs'), path = require('node:path');
const {createHash} = require('node:crypto');
const {createCanvas} = require('@napi-rs/canvas');
const out = __dirname, file = n=>path.join(out,n);
const N=144, fps=60, impacts=[36,60,64,68,72,76,80,84];
const sec=f=>f/fps, rad=Math.PI/180, TAU=Math.PI*2;
const {sin,cos,pow,abs,sqrt,exp,min,max,PI}=Math;
const clamp=n=>max(0,min(n,1)),ease=x=>clamp(x)**2*(3-2*clamp(x));
const mix=(a,b,k)=>a+(b-a)*k;
const seed=i=>{const n=sin(78.233*i+3.437)*3456.263;return n-Math.floor(n)};
const rgb=(color,a=1)=>color+Math.round(clamp(a)*255).toString(16).padStart(2,'0');
function grad(g,list){for(const [i,c] of list)g.addColorStop(i,c);return g}
function disc(c,x,y,r,ink){
  c.fillStyle=ink;c.beginPath();c.arc(x,y,r,0,TAU);c.fill();
}
function glow(c,x,y,r,color,strength=1,aspect=1){
  if(r<=0||strength<=0)return;
  c.save();c.translate(x,y);c.scale(1,aspect);
  c.fillStyle=grad(c.createRadialGradient(0,0,0,0,0,r),[0,.14,.34,.58,1].map((t,i)=>[t,rgb(color,strength*[1,.79,.44,.16,0][i])]));
  c.fillRect(-r,-r,2*r,2*r);c.restore();
}
function poly(c,ink,...pts){
  c.beginPath();for(const p of pts)c.lineTo(...p);
  c.closePath();c.fillStyle=ink;c.fill();
}
function line(c,ink,w,...pts){
  c.strokeStyle=ink;c.lineWidth=w;c.lineJoin='round';c.beginPath();
  for(const p of pts)c.lineTo(...p);
  c.stroke();
}
function dart(c,x,y,a,r,w,ink,back=0){
  const u=cos(a),v=sin(a);
  poly(c,ink,[x-u*back,y-v*back],[x+w*v,y-w*u],[x+u*r,y+v*r],[x-w*v,y+w*u]);
}
function star(c,x,y,r,a,ink='#58edff',width=.065){
  glow(c,x,y,r*1.15,ink,.7);glow(c,x,y,r*.5,'#ffffff',.8);
  for(let i=0;i<4;i++){
    const k=i%2?.6:1;
    dart(c,x,y,a+i*PI/2,r*k,r*width,'#ffffff',r*.12);
  }
  disc(c,x,y,r*.069,'white');
}
function rows(list){return list.map(([f,x,y])=>({at:sec(f),x,y}))}
const project={
  version:1,name:'刀忍 · 纳米影刀',model:'bd1ade00000000000009',rightModel:null,
  stage:{background:'#09182e',grid:false,camera:{enabled:true,keys:[
    [0,.724,0,0],[12,.752,-5,5],[24,.804,-26,16],[31,.843,-34,21],
    [35,.856,-19,23],[36,.894,-29,30],[38,.891,-13,16],[40,.876,-18,24],[46,.848,-7,16],
    [54,.815,4,18],[59,.819,8,22],[60,.847,17,27],[62,.843,10,18],
    ...impacts.slice(2,7).flatMap((f,i)=>[[f,.847+.004*i,21+3*i,28-i%2*10],[f+2,.841+.004*i,15+3*i,21+i%2*5]]),
    [83,.848,33,24],[84,.895,22,34],[85,.892,46,13],[87,.864,34,29],[89,.841,40,18],
    [93,.8,38,24],[106,.746,29,9],[119,.724,13,-6],[144,.724,0,0]
  ].map(([f,zoom,dx,dy])=>({at:sec(f),zoom,x:400*(1-zoom)+dx,y:240*(1-zoom)+dy}))}},
  actors:{
    left:{action:'idle',at:0,rise:27,offsetX:165,flip:true,cues:[{at:sec(11),action:'nano'},{at:sec(116),action:'idle'}]},
    right:{action:'idle',at:0,rise:39,offsetX:-291,flip:false,cues:[]}
  },
  duration:sec(N),hits:impacts.map(sec),
  steps:rows([[0,0,0],[15,8,26],[24,13,39],[31,15,45],[34,-16,53],[36,-72,45],[39,-74,46],[45,-57,43],
    [55,-53,41],[61,-51,40],[78,-47,35],[84,-46,31],[94,-39,22],[110,-7,-3],[128,0,-7],[144,0,0]]),
  targetSteps:rows([[0,0,0],[18,0,-4],[35,0,-10],[36,-9,1],[40,-25,21],[47,-34,30],[59,-36,18],
    ...impacts.slice(1,7).map((f,i)=>[f,-41+i%2*8,27-i%2*10+i*3]),
    [83,-37,39],[84,-47,43],[89,-75,73],[96,-90,83],[102,-91,78],[111,-90,46],[124,-84,-28],[138,-78,-61],[144,-76,-62]]),
  layers:[],imported:[],audioCues:[]
};
function track(tag,label,start,end,w,h,sample,paint,opts={}){
  const {scene=project,group='nano',res=1,...props}=opts;
  const id='import-'+group+'-'+tag, frames=[], times=[];
  const n=sample?Math.ceil((end-start)/sample):1;
  const size=max(w,h),scale=size>650?size/600:1;
  const canvas=createCanvas(Math.round(w*res),Math.round(h*res)),c=canvas.getContext('2d');
  for(let i=0;i<n;i++){
    const f=i*sample;
    c.clearRect(0,0,canvas.width,canvas.height);
    c.save();c.scale(canvas.width/w,canvas.height/h);c.translate(w/2,h/2);
    paint(c,f,clamp(f/max(1,end-start-1)),start+f);c.restore();
    const bytes=canvas.toBuffer('image/webp',sample?91:97);
    frames.push('data:image/webp;base64,'+bytes.toString('base64'));times.push(sec(sample||end-start));
  }
  scene.imported.push({id,label,kind:'effect',loop:false,fps:fps/(sample||1),frames,times});
  scene.layers.push({asset:id,name:label,anchor:'body',side:'center',motion:'still',behind:true,start:sec(start),duration:sec(end-start),
    x:0,y:36,size:scale===1?size:600,scaleX:scale,scaleY:scale,opacity:1,angle:0,playbackRate:1,...props});
  console.log(tag,n,Math.round(frames.join('').length/1024)+' KiB');
}
const target={side:'right',y:0},caster={side:'left',y:0},front={behind:false};
const {render,pose,closed,scab,sword,draw}=require('../motion.cjs');
function animate(){
  // 先把鞘推远，身体向后让开，拔刀手从身下直接甩到肩上。
  return render(out,[['nano',11,116]],[
    pose(11,-5,-2,-38,closed(-33,-8,-12)),
    pose(15,-19,-9,-41,closed(-37,-15,-16)),
    pose(19,-32,-14,-44,closed(-42,-26,-14)),
    draw(23,-42,-17,-45,-48,-26,-11,46),
    draw(27,-47,-19,-45,-52,-25,-8,63),
    draw(30,-48,-20,-46,-53,-24,-7,72),
    pose(32,-29,-10,-41,scab(-45,-15,-4),sword(36,-15,104,.57)),
    pose(33,-4,2,-32,scab(-43,-11,3),sword(46,-2,66,.58)),
    pose(34,17,11,-30,scab(-44,-14,15),sword(63,4,34,.78)),
    pose(35,45,21,-33,scab(-47,-28,20),sword(78,-9,12,.88)),
    pose(36,64,29,-37,scab(-49,-37,23),sword(76,-26,-5,.84)),
    pose(38,61,27,-40,scab(-49,-33,16),sword(82,-46,-14,.9)),
    pose(40,44,20,-43,scab(-44,-28,9),sword(83,-58,-24,.98)),
    pose(42,25,11,-44,scab(-40,-18,1),sword(65,-76,-32,.77)),
    pose(44,4,1,-43,scab(-41,-12,-5),sword(43,-83,-51,.49)),
    draw(46,-14,-6,-39,-41,-14,-4,93),
    draw(49,-25,-11,-40,-44,-16,-5,74),
    draw(52,-28,-13,-40,-45,-17,-6,59),
    draw(55,-31,-14,-41,-46,-18,-7,52),
    pose(58,18,8,-36,closed(-31,-10,-15)),
    pose(78,11,6,-38,closed(-33,-11,-10,.65)),
    pose(87,-9,-4,-39,closed(-38,-13,-3)),
    pose(96,-7,-3,-39,closed(-36,-12,-6)),
    pose(104,-4,-2,-38,closed(-34,-10,-9)),
    pose(111,0,0,-38,closed(-32,-7,-15))
  ],'Nano');
}

function landscape(c){
  c.translate(-400,-240);
  const sky=grad(c.createLinearGradient(0,-120,0,510),[[0,'#080e28'],[.27,'#12325c'],[.57,'#326899'],[.76,'#86b4c8'],[.93,'#e1ac87'],[1,'#824f6c']]);
  c.fillStyle=sky;c.fillRect(-260,-160,1320,820);
  glow(c,287,356,540,'#67dcfc',.33,.58);
  glow(c,132,69,180,'#9bf3ff',.36);glow(c,132,69,85,'#b8fcff',.38);
  disc(c,132,69,51,'#ecffff');disc(c,132,69,48,'#d9f5ff');
  for(let i=0;i<280;i++){
    const x=seed(i)*1200-200,y=seed(i+230)*320-110;
    disc(c,x,y,.45+seed(3*i)*1.05,rgb('#ffffff',seed(i+18)*.65));
  }
  for(let i=0;i<30;i++){
    const x=seed(21*i)*1300-250,y=seed(i+12)*400-38;
    glow(c,x,y,54+seed(i+1234)*229,'#d5f0ff',.05+.14*seed(21*i),.025+.05*seed(i+3));
  }
  for(let i=0;i<5;i++){
    let points=[];
    for(let x=-270;x<=1080;x+=6){
      const y=290+i*49-70*abs(x-400)/400+44*sin(x*.008+i*2)+12*sin(x*.032)+4*cos(x*.093+i)+seed(x+i)*6;
      points.push([x,y]);
    }
    poly(c,['#487a9a','#36658a','#25476b','#183454','#122842'][i],...points,[1090,620],[-270,620]);
  }
  function pagoda(x,y,s,floors,base){
    c.save();c.translate(x,y);c.scale(s,s);
    line(c,base,4,[0,-64],[0,40]);
    for(let i=0;i<7;i++)disc(c,0,-22-i*5,7-i*.6,base);
    for(let i=0;i<floors;i++){
      const w=65+i*9;
      c.fillStyle=base;c.fillRect(-w*.50,19,w,i===floors-1?250:52);
      for(let j=-3;j<=3;j++)c.fillRect(j*w*.20-2,26,4,32);
      c.beginPath();c.moveTo(-w,18);c.quadraticCurveTo(-w*.83,33,-7,-9);
      c.lineTo(7,-9);c.quadraticCurveTo(w*.83,33,w,18);c.lineTo(w*.8,33);
      c.quadraticCurveTo(0,39,-w*.8,33);c.fill();
      for(let j=-3;j<=3;j++){
        if(seed(i*32+j)<.27)continue;
        c.fillStyle='#ffd192';c.fillRect(j*w*.13-2,37,4,10);glow(c,j*w*.13,42,17,'#ff974a',.48);
      }
      c.translate(0,55);
    }c.restore();
  }
  pagoda(736,117,.86,4,'#173252');pagoda(60,243,.55,3,'#264568');pagoda(893,204,.45,3,'#1a3553');
  for(let i=0;i<70;i++){
    const x=-240+i*19,y=415+sin(i*.41)*17+seed(i)*28;
    c.fillStyle='#132944';c.fillRect(x-22,y,50,95);
    poly(c,'#10243e',[x-30,y+4],[x-5,y-13],[x+22,y-14],[x+32,y+4]);
    for(let j=0;j<4;j++)if(seed(i*3+j)>.58){
      c.fillStyle='#facc8c';c.fillRect(x-12+j*8,y+8,5,5);
      glow(c,x-10+j*8,y+10,14,'#ffac47',.47);
    }
  }
  glow(c,380,370,710,'#ace4fa',.29,.14);
  // 远处楼阁、近处瓦檐与护栏给空中动作留出轮廓。
  for(const [x,k] of [[-90,1],[907,-1]]){
    c.save();c.translate(x,475);c.scale(k,1);
    for(let j=-1;j<2;j++){
      c.fillStyle='#0c1830';c.fillRect(j*88,-146,15,220);
      line(c,'#284562',3,[j*88+14,-146],[j*88+14,0]);
    }
    c.fillStyle='#0d1c34';c.fillRect(-90,-136,207,27);
    poly(c,'#081328',[-210,-274],[45,-171],[123,-151],[168,-163],[136,-136],[107,-123],[-220,-157]);
    line(c,'#4e779b',3,[47,-174],[123,-153],[168,-163]);
    for(let j=-1;j<=1;j+=2){
      const x=48+j*53;
      line(c,'#09162e',3,[x,-123],[x,-63]);
      glow(c,x,-79,93,'#fd522c',.56);
      c.fillStyle='#fd623d';c.beginPath();c.roundRect(x-12,-100,24,42,10);c.fill();
      c.fillStyle='#ffbf72';c.fillRect(x-5,-97,10,34);
      for(let j=0;j<=5;j++)line(c,'#85202188',1,[x-12,-95+j*6],[x+12,-95+j*6]);
      c.fillStyle='#300e1c';c.fillRect(x-10,-102,20,5);c.fillRect(x-9,-62,18,5);
      line(c,'#fa4816',3,[x,-57],[x,-33]);
    }c.restore();
  }
  c.fillStyle='#132941';c.fillRect(-240,490,1290,198);
  for(let i=0;i<32;i++){
    c.fillStyle='#091628';c.fillRect(-217+40*i,462,6,32);
    if(i%4===0){c.fillRect(-220+40*i,447,12,57);c.fillStyle='#385870';c.fillRect(-221+40*i,447,14,2)}
  }
  for(const y of [462,471,492,499,513,535,573,633]){
    c.fillStyle='#081427';c.fillRect(-240,y,1290,4);
    c.fillStyle='#335371';c.fillRect(-240,y-2,1290,1.5);
  }
  for(let i=-6;i<=6;i++)line(c,'#081528',2,[400+i*100,494],[400+i*225,660]);
  glow(c,290,506,470,'#59b9db',.16,.065);
  const vignette=grad(c.createRadialGradient(400,226,214,400,226,665),[[0,'#02091900'],[.55,'#02091933'],[1,'#020919f7']]);
  c.fillStyle=vignette;c.fillRect(-240,-160,1280,810);
}
function block(c,x,y,w,h,angle){
  c.save();c.translate(x,y);c.rotate(angle);
  c.fillStyle=grad(c.createLinearGradient(-w/2,0,w/2,0),[[0,'#612f21'],[.2,'#874530'],[.6,'#d1874b'],[.87,'#f7b362'],[1,'#97502c']]);
  c.beginPath();c.roundRect(-w/2,-h/2,w,h,w*.18);c.fill();c.strokeStyle='#321e26';c.lineWidth=4;c.stroke();
  for(let i=0;i<7;i++){const px=(seed(i+34)-.5)*w*.9;line(c,'#3f1b242f',1.35,[px,-.42*h],[px-2,.1*h],[px+1,.29*h]);}
  c.restore();
}
function puppet(c,tilt,kick,light){
  c.save();c.rotate(tilt*rad);
  glow(c,0,5,110,'#ffcb8a',.22);
  block(c,-22,65,23,56,kick*.41);block(c,20,65,23,56,-kick*.36);
  block(c,0,-3,26,113,0);
  block(c,0,-19,26,153,PI/2+kick*.16);
  for(let j of [-1,1]){
    c.save();c.translate(j*59,-20+j*kick*9);c.rotate(-.16*j+kick*.25);
    block(c,0,0,28,45,0);c.fillStyle='#423036';c.fillRect(-15,-8,30,16);c.fillStyle='#b89357';c.fillRect(-15,-7,30,2);
    c.restore();
  }
  block(c,0,1,70,90,0);
  for(let y of [-32,32]){c.fillStyle='#322530';c.fillRect(-36,y-6,72,13);c.fillStyle='#e6ab5b';c.fillRect(-36,y-6,72,2);}
  c.save();c.translate(0,-45);c.rotate(kick*.31);
  block(c,0,-23,56,53,0);
  c.fillStyle='#352231';c.fillRect(-29,-32,58,18);
  for(let j of [-1,1])line(c,'#ffde91',4,[j*7,-20],[j*18,-24]);
  poly(c,'#b8312f',[15,-7],[-36,-13],[-63,-27-kick*12],[-89,-13-kick*25],[-56,-17],[-68,-8],[-33,-4]);
  c.fillStyle='#e84b32';c.fillRect(-31,-8,62,12);
  line(c,'#ffa159',2,[-30,-8],[28,-8]);c.restore();
  for(const [r,tint] of [[31,'#4b2331'],[27,'#fff1bd'],[22,'#c0292a'],[16,'#fff2cc'],[10,'#bf3030']])disc(c,0,0,r,tint);
  if(light){c.globalCompositeOperation='source-atop';c.fillStyle=light;c.fillRect(-119,-119,238,238)}
  c.restore();
}
function setup(){
  track('roofs','远景 · 月下演武台',0,N,1280,800,0,landscape);
  track('drift','远景 · 浮尘',0,N,1160,640,0,c=>{
    for(let i=0;i<52;i++){
      const x=(seed(i)-.5)*1140,y=(seed(i+37)-.5)*605;
      glow(c,x,y,seed(i+45)*8+4,'#8deaff',.3);disc(c,x,y,seed(i+8)*1.6+.6,'#d3faffac');
    }
  },{motionTime:2.4,travelX:-46,travelY:44});
  // 以小幅灰度序列作后景压光，避开人物边缘。
  track('dim','暗场 · 拔刀与追斩',15,103,1280,800,2,(c,f,t,now)=>{
    const a=.82*ease(f/9)*(1-ease((f-18)/13))+.52*ease((now-55)/9)*(1-ease((now-83)/19));
    c.fillStyle=rgb('#000312',a);c.fillRect(-640,-400,1280,800);
  },{res:.075});
  track('rush','冷光 · 横向风压',18,47,1280,530,1,(c,f,t)=>{
    c.globalAlpha=ease(f/4)*(1-ease((t-.55)/.45));
    glow(c,196,-12,570,'#0455ee',.82,.36);
    for(let i=0;i<95;i++){
      const x=(seed(i+4)*1550+1660-((f*(28+seed(i)*30))%1550))%1550-766,y=(seed(i+57)-.5)*385;
      const r=(.5+seed(i+122))*142;
      dart(c,x,y,PI,r,i%7?1.4:4,rgb(i%5?'#458fff':'#c5edff',(.19+seed(i)*.53)*exp(-y*y/13000)),r*.39);
    }
  },{res:.68});
}


// 截面沿曲线先展开再收尖，同一刀的远侧、近侧分别落在木人两边。
function ribbon(c,pathFn,thickness,hue,energy=1,split=0,depth=null){
  const sections=[];
  for(let j=0;j<=68;j++){
    const t=j/68,[x,y,z]=pathFn(t),[X,Y]=pathFn(t+.0008);
    const a=Math.atan2(Y-y,X-x),w=thickness*pow(sin(PI*t),.74)*(.39+t)*(.96+.09*cos(7*t))*(split ? .87+.23*z : 1);
    sections.push({x,y,z,u:w*sin(a),v:-w*cos(a)});
  }
  function strip(a,b,ink){
    const fill=list=>{
      if(list.length<2)return;
      const edge=(p,k)=>[p.x+p.u*k,p.y+p.v*k];
      poly(c,ink,...list.map(p=>edge(p,a)),...list.reverse().map(p=>edge(p,b)));
    };
    let list=[];
    for(const point of sections){
      if(!split||point.z*split>=-.02)list.push(point);
      else if(list.length){list.push(point);fill(list);list=[];}
    }fill(list);
  }
  c.save();c.globalAlpha*=clamp(energy);
  // 靛蓝拖影、饱和蓝刃缘、冰白刀芯。远半圈透出背景，交叉处更容易分清前后。
  const tint=(back,mid,face)=>depth
    ? grad(c.createLinearGradient(...depth),[[0,back],[.5,mid],[1,face]]) : face;
  strip(-3.4,8.2,'#2235ff18');strip(-2.4,5.7,'#164aff28');
  strip(-1.9,3.75,rgb(hue,.27));strip(-1.45,2.2,rgb(hue,.62));
  strip(-1.12,1.55,tint('#315bff','#187aff',hue));
  strip(-.97,1.07,tint('#5286ff','#74caff','#83eaff'));
  strip(-.9,.65,tint('#b5dbff','#e3f5ff','#f7ffff'));
  strip(2.8,3.05,rgb(hue,.9));strip(-1.88,-1.75,'#bffbff90');
  c.restore();
}
function orbit(a,r,t,phase,incl,offset){
  const X=r*cos(t),Y=r*incl*sin(t)+offset;
  return [cos(a)*X-sin(a)*Y,sin(a)*X+cos(a)*Y,sin(t+phase)];
}
const pattern=[[-49,218,.22,-15,1],[24,266,.28,28,-1],[-82,254,.37,-22,1],[62,215,.52,11,-1],
  [-18,254,.39,22,1],[39,285,.38,-21,1],[-37,304,.56,-5,-1]];
function delayed(c,f,t,now,split){
  pattern.forEach(([angle,radius,tilt,offset,dir],i)=>{
    const age=now-impacts[i+1];
    if(age< -3||age>15)return;
    const p=(age+3)/18;
    const a=angle*rad+dir*p*.46;
    const a1=mix(-2.8,2.75,1-(1-p)**2.2);
    const a0=-3.3+4.95*p**1.78;
    const r=radius*(.79+.32*ease(p*2.24));
    const draw=(dr,off,w,color,k)=>{
      // 沿椭圆短轴给刀刃上色，两层交界处的光色连续。
      const axis=d=>[-sin(a)*d,cos(a)*d];
      const span=.72*r*dr*tilt;
      const depth=[...axis(offset+off-span),...axis(offset+off+span)];
      ribbon(c,t=>orbit(a,r*dr,dir*mix(a0,a1,t)+i*PI,0,tilt,offset+off),w,color,
        (1-ease((p-.34)/.65))*k,split,depth);
    };
    draw(.98,9,i===6?3.3:1.4,'#3444ff',.66);
    draw(1,0,i===6?9.2:6.6,'#088dff',split>0 ? 1 : .88);
    const [X,Y,z]=orbit(a,r,dir*a1+i*PI,0,tilt,offset);
    if(split*z>0)star(c,X,Y,25*(1-p),a+.2,'#55caff');
  });
}
function sparks(c,f,amount,radius,opening=false){
  for(let i=0;i<amount;i++){
    const t=(f-seed(i+84)*4)/(12+seed(i+333)*30);
    if(t<=0||t>1)continue;
    const angle=(i%3?-.61+PI*(i%2)+(seed(i+37)-.5)*1.26:seed(33+i)*TAU);
    const distance=(.24+seed(i+109)*.74)*radius*(1-(1-t)**3);
    const x=distance*cos(angle),y=distance*sin(angle)+t*t*42;
    const a=angle+t*.26*(i%2?1:-1);
    const length=(.36+seed(i+78))*26*(1-t)**2+1;
    const width=(1.7+seed(i+132)*1.9)*(1-t);
    const hue=opening?['#5fccff','#c2fbff','#6e83ff','#207aff'][i%4]:['#39bcff','#4974ff','#9ff9ff'][i%3];
    c.save();c.globalAlpha=clamp(1.5-1.65*t);
    glow(c,x,y,width*6,hue,.72);dart(c,x,y,a,length,width,hue,length*.68);
    dart(c,x,y,a,length*.89,width*.68,'#eaffff',length*.43);
    if(i%15===0)star(c,x,y,4+10*sin(t*PI),a,hue,.12);
    c.restore();
  }
}
function layers(){
  setup();
  track('halo','蓄势 · 蓝环与碎星',18,56,640,640,1,(c,f,t)=>{
    const r=33+139*ease(f/10)+78*ease((f-12)/19);
    c.globalAlpha=ease(f/6)*(1-ease((t-.38)/.62));
    glow(c,0,0,r*1.54,'#0a57ff',.96);
    const shade=grad(c.createRadialGradient(0,0,0,0,0,r),[[0,'#1066ff7a'],[.66,'#196aff2c'],[.89,'#4288ff74'],[.98,'#72d4ffdc'],[1,'#a1dbff00']]);disc(c,0,0,r,shade);
    for(let i=0;i<4;i++){
      const a=i*1.64+f*.112;
      ribbon(c,u=>orbit(0,r*(1+.034*i),a+1.68*u,0,1,0),i%2?1.05:3.2,'#247fff');
    }
    for(let i=0;i<48;i++){
      const q=seed(i*31)*TAU+.7*t,rho=r*(.53+.72*seed(i+79)),x=cos(q)*rho,y=sin(q)*rho;
      dart(c,x,y,q-1.53,4+seed(i+12)*24,2.2,'#b3e4ff',4);
      if(i%5===0)star(c,x,y,10+seed(i+30)*8,q,'#77b8ff');
    }
  },caster);
  track('impact','追斩 · 靶心反光',56,104,640,640,1,(c,f,t,now)=>{
    const k=(1-ease((now-84)/17))*ease(f/5);
    glow(c,0,0,302,'#1523dc',k*.63);glow(c,0,0,177,'#0479fe',k*.76);
    for(let i=0;i<6;i++){
      const a=i*PI/3+.23+sin(i)*.35;
      dart(c,0,0,a,245+42*cos(i),23,rgb('#5285ff',.13*k),87);
    }
  },{...target,res:.6});
  track('far','追斩 · 靛蓝远弧',57,101,788,788,1,(...args)=>delayed(...args,-1),target);
  const states=[[0,35,-3,0],[36,38,-24,.9,'#e7f9ffea'],[39,41,-28,.86,'#1614589d'],[42,48,-19,.6],
    [49,59,-11,.3],[60,63,12,.8,'#77bcff91'],[64,67,-17,-.6,'#0a1c71ae'],[68,71,15,.7,'#86dcff88'],
    [72,75,-23,-.4,'#142383b0'],[76,79,18,.5,'#83cbff70'],[80,83,-14,-.9,'#0a1363bc'],
    [84,87,-11,.6,'#dcfafff6'],[88,94,-32,1,'#081553c9'],[95,110,-27,.86],[111,128,-21,.48],[129,144,-8,.25]];
  track('target','训练木人 · 击空／受创',0,N,280,280,2,(c,f)=>{
    const [, ,angle,kick,light]=states.findLast(([a])=>a<=f);
    puppet(c,angle+sin(f*.17)*2,kick+.16*sin(f*.11),light);
  },target);
  track('saya','刀鞘 · 提气',17,35,320,320,1,(c,f,t)=>{
    const k=sin(t*PI)**1.4;
    star(c,0,0,94*k,f*.11,'#2094ff');
    glow(c,0,0,150,'#70cdff',.8*k,.046);
    for(let i=0;i<16;i++){
      const a=i*2.82+t*2.1,r=(134-i*3)*(1-t);
      dart(c,r*cos(a),r*sin(a),a,21*k,1.6*k,'#9adfff',6*k);
    }
  },{...front,...caster,anchor:'sheath'});
  track('eye','目光 · 一线冷芒',22,36,470,170,1,(c,f,t)=>{
    const k=sin(t*PI);
    glow(c,0,0,212,'#329eff',k,.042);
    dart(c,0,0,PI,211*k,2.4*k,'#f5ffff',94*k);star(c,0,0,44*k,.19,'#259cff');
  },{...front,...caster,anchor:'eye'});
  track('sweep','拔刀 · 青白刀扇',31,48,832,832,1,(c,f,t)=>{
    const a=-1.27+2.06*(1-(1-t)**4.6);
    const theta=-1.4+2.1*(1-(1-t)**1.7);
    // 轴心在拔刀手。出刃时从右下卷起，在木人前方上挑。
    for(let i=0;i<3;i++){
      const r=322-i*14;
      ribbon(c,u=>{const q=mix(theta,a,u);return [-cos(q)*r,-sin(q)*r,0]},i?2:11,'#2384ff',1-t);
    }
  },{...front,...caster,x:-89,y:-21});
  track('cut','首斩 · 白刃破空',32,51,1050,610,1,(c,f,t)=>{
    const peak=ease((f+1)/4)*(1-ease((f-4)/12));
    c.rotate(-.51);
    const tip=mix(308,-453,1-(1-clamp(f/6))**2);
    const end=mix(482,-249,t*t);
    ribbon(c,u=>[mix(end,tip,u),-18*u*(1-u),0],9*peak,'#5fbeff',peak);
    ribbon(c,u=>[mix(end-84,tip*1.12,u),11-15*u,0],1.6,'#164bff',peak);
    glow(c,tip,0,84,'#409dff',peak);
    if(f>2)star(c,tip,0,38*peak,.22);
  },{...front,...target,x:42});
  track('hit','首斩 · 交叉火花',36,56,580,580,1,(c,f,t)=>{
    c.globalAlpha=(1-t)**1.8;
    glow(c,0,0,206,'#175bff',.94);
    for(let i=0;i<16;i++){
      const a=i*2.4,l=(80+seed(i+700)*166)*(1-.53*t);
      dart(c,0,0,a,l,2+9*seed(i+4),i%2?'#4a98ff':'#adf4ff',26);
    }
    star(c,0,0,202*(1-t),.96,'#27abff',.097);star(c,0,0,139*(1-t),.19,'#bdefff',.16);
  },{...front,...target});
  track('flakes','首斩 · 滞空碎屑',36,78,740,720,1,(c,f)=>sparks(c,f,93,327,true),{...front,...target,res:.83});
  track('lock','回鞘 · 银蓝闪光',53,72,340,340,1,(c,f,t)=>{
    const k=ease(f/4)*(1-ease((f-4)/14));
    glow(c,0,0,76,'#123cff',.82*k);
    star(c,0,0,68*k,PI*.46,'#28b7ff',.073);glow(c,0,0,160,'#97ebff',k,.053);
    for(let i=0;i<12;i++){
      const a=i*2.4,r=(1-(1-t)**2)*(50+seed(i+31)*82);
      dart(c,r*cos(a),r*sin(a),a,16*k,2*k,'#b4eaff',4*k);
    }
  },{...front,...caster,anchor:'sheath'});
  track('near','追斩 · 七重冰蓝前弧',57,101,788,788,1,(...args)=>delayed(...args,1),{...front,...target});
  track('needles','追斩 · 刃口迸射',60,96,670,670,1,(c,f,t,now)=>{
    impacts.slice(1).forEach((stamp,i)=>{
      const dt=now-stamp;
      if(dt<0||dt>12)return;
      const p=dt/12;
      for(let j=0;j<18;j++){
        const n=17*i+j,angle=pattern[i][0]*rad+(j%2)*PI+(seed(n+43)-.5)*1.42;
        const r=(.19+seed(n+801)*.81)*253*(1-(1-p)**3);
        const x=cos(angle)*r,y=sin(angle)*r;
        const len=(10+seed(n+209)*77)*(1-p)**2;
        dart(c,x,y,angle,len,(1-p)*1.7,rgb('#d2f9ff',1-p),len*1.36);
        if(j%3===0)glow(c,x,y,12,'#4c95ff',.92*(1-p));
      }
    });
  },{...front,...target,res:.81});
  track('burst','追斩 · 七连刀芯',59,104,640,640,1,(c,f,t,now)=>{
    for(let i=0;i<7;i++){
      const age=now-impacts[i+1];
      if(age<0||age>=17)continue;
      const k=(1-age/17)**1.97;
      c.save();
      c.globalAlpha=clamp(k*1.46);
      const r=i===6?236:115+i*4;
      c.translate(13*sin(i*3.8),19*cos(i*2.2));c.rotate((i*27+19)*rad);
      glow(c,0,0,r*1.18,'#2450ff',.97);
      for(let j=0;j<9;j++){
        const a=j*TAU/9-.18,len=(.55+.75*seed(j+30*i))*r;
        dart(c,0,0,a,len,k*16,j%2?'#4888ff':'#8bdeff',len*.2);
      }
      star(c,0,0,r*k,0,'#489fff',.13);star(c,0,0,r*k*.75,.89,'#b1eaff',.15);
      glow(c,0,0,(i===6?157:104)*sqrt(k),'#b9f5ff',1.3);
      glow(c,0,0,(i===6?92:54)*sqrt(k),'#ffffff',1.48);
      dart(c,0,0,.28,r*k*.75,4*k,'#faffff',r*k*.95);
      c.restore();
    }
  },{...front,...target});
  track('wake','绝斩 · 扩散气环',84,107,800,800,1,(c,f,t)=>{
    const r=42+315*(1-(1-t)**3);
    c.globalAlpha=(1-t)**1.9;
    for(let i=0;i<5;i++)ribbon(c,u=>orbit(0,r-i*2.4,i*1.28+u*1.48+t*.36,0,1,0),2+6*(1-t),'#3896ff');
    glow(c,0,0,370,'#4899ff',.78*(1-t)**3,.44);
    glow(c,0,0,385,'#ffffff',.93*(1-t)**3,.05);
  },{...front,...target,res:.84});
  track('ember','绝斩 · 寒光碎片',84,129,800,800,1,(c,f)=>sparks(c,f,126,373),{...front,...target,res:.84});
  track('flash','绝斩 · 瞬时反照',83,96,780,700,1,(c,f,t)=>{
    const k=Math.sin(PI*Math.sqrt(t));
    glow(c,0,0,242,'#218bff',1.12*k);
    glow(c,0,0,133,'#85e7ff',1.08*k);
    glow(c,0,0,95,'#ffffff',1.4*k);
    glow(c,0,0,375,'#cbf9ff',.85*k,.045);
  },{...front,...target,res:.55});
}


// 分轨只在编辑器预览。首斩、追斩分别落在 36 帧和 60–84 帧。
function sound({directory=out,scene=project,score}={}){
  const sr=44100;
  function cue(name,frame,volume){
    const sound=createHash('sha256').update('角色音效 / '+name+'.wav').digest('hex').slice(0,20);
    scene.audioCues.push({sound,at:sec(frame),volume,speed:1,group:0,subtitle:''});
  }
  function clip(name,frame,seconds,volume,paint){
    const count=Math.round(sr*seconds);
    const tracks=[new Float32Array(count),new Float32Array(count)];
    let id=77;
    const random=()=>((id=Math.imul(id,1664525)+1013904223>>>0)/2147483648)-1;
    function part(at,len,pan,fn){
      for(let i=0;i<len*sr;i++){
        const j=Math.round(at*sr)+i;if(j>=count)break;
        const t=i/sr,p=t/len,amp=fn(t,p)*min(1,i/9,(count-j)/145,(len*sr-i)/143);
        const pos=typeof pan==='function'?pan(p):pan;
        tracks[0][j]+=amp*sqrt(.5-.5*pos);tracks[1][j]+=amp*sqrt(.5+.5*pos);
      }
    }
    function air(at,len,pan,start,end,amp,attack=.39){
      let phase=0,low=0,mid=0,band=0;
      part(at,len,pan,(t,p)=>{
        const freq=mix(start,end,p),q=2*sin(PI*freq/sr);
        const n=random();low+=.63*(n-low);mid+=q*band;band+=q*(low-mid-.54*band);
        phase+=TAU*freq/sr;
        return (band*1.9+sin(phase)*.069+(n-low)*.11)*amp*
          (p<attack?pow(p/attack,2):exp(-5*(p-attack)/(1-attack)));
      });
    }
    function ring(at,len,pan,base,amp){
      for(const [ratio,level,damp] of [[1,1,5],[1.013,.68,6],[1.823,.67,8],[2.77,.33,14],[3.51,.31,31]]){
        part(at,len,pan,(t,p)=>amp*level*sin(TAU*(base*ratio*t+.65*(1-exp(-t*78))))*exp(-p*damp));
      }
    }
    function hit(at,len,pan,amp){
      let low=0;
      part(at,len,pan,(t,p)=>{
        const n=random();low+=.132*(n-low);
        const pitch=TAU*(52*t+5.04*(1-exp(-39*t)));
        return amp*(.72*sin(pitch)*exp(-p*6.1)+sin(2.07*pitch)*.17*exp(-p*13)
          +low*.9*exp(-p*11)+n*.54*exp(-p*83));
      });
    }
    paint({part,air,ring,hit,random});
    for(let ch=0;ch<2;ch++){
      for(let j=0;j<count;j++){
        const reflected=(tracks[1-ch][j-3449]||0)*.095+(tracks[ch][j-5623]||0)*.065;
        tracks[ch][j]=Math.tanh(tracks[ch][j]+reflected);
      }
    }
    const b=Buffer.alloc(44+4*count);
    b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);b.writeUInt32LE(16,16);
    b.writeUInt16LE(1,20);b.writeUInt16LE(2,22);b.writeUInt32LE(sr,24);b.writeUInt32LE(sr*4,28);
    b.writeUInt16LE(4,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(4*count,40);
    for(let j=0;j<count;j++)for(let c=0;c<2;c++)b.writeInt16LE(Math.round(tracks[c][j]*32200*min(1,(count-j)/700)),44+4*j+c*2);
    fs.writeFileSync(path.join(directory,'Audio',name+'.wav'),b);
    cue(name,frame,volume);
  }
  if(score)return score({cue,clip});
  clip('01-Rise',8,.68,65,({air,part,ring})=>{
    air(0,.53,.35,266,1887,.83,.595);
    part(.04,.43,.2,(t,p)=>.29*sin(TAU*(72*t+248*t*t))*sin(PI*p)**2);
    ring(.249,.418,.37,1564,.15);
  });
  cue('087',16,57);
  clip('02-Draw',27,.74,73,({air,ring,hit})=>{
    air(0,.26,p=>.65-p*1.6,3500,251,1.12,.48);
    air(.051,.24,-.3,4120,1490,.97,.4);
    hit(.15,.52,-.26,1.36);ring(.15,.565,-.28,986,.29);
  });
  clip('03-Sheath',53,.39,75,({air,ring,hit})=>{
    air(0,.11,.35,4503,387,.73,.58);
    hit(.061,.068,.39,.6);ring(.067,.28,.34,2199,.32);
  });
  clip('04-Cuts',57,.76,67,({hit,air,ring})=>{
    for(let i=0;i<6;i++){
      const t=i/15,pan=i%2?.19:-.62;
      air(t,.144,p=>mix(pan,-.24,p),[3207,1550,2567,4170,1250,3657][i],330+i*85,1.43,.3);
      air(t+.042,.086,pan,5000,2308,.43,.05);
      hit(t+.05,.17,-.3,.68);ring(t+.05,.225,pan,924+seed(i)*1263,.102);
    }
  });
  clip('05-Break',80,1.05,92,({hit,air,ring,random})=>{
    air(0,.24,-.21,2321,83,1.6,.225);hit(4/60,.9,-.19,1.56);hit(.083,.28,-.4,.91);
    ring(.072,.89,-.22,756,.21);air(.068,.71,-.29,1322,170,.88,.02);
    for(let i=0;i<28;i++)ring(.092+random()*.02+.34*(i/28)**2,.32,random()*.76,1360+887*random(),.033);
  });
}
async function build(){
  fs.mkdirSync(file('Clips'),{recursive:true});
  if(process.argv.includes('--poses-only'))return animate();
  if(process.argv.includes('--audio-only')){
    Object.assign(project,require('./Nano.vfx.json'),{audioCues:[]});
  }else{
    if(!process.argv.includes('--fx-only'))await animate();
    layers();
  }
  sound();
  fs.writeFileSync(file('Nano.vfx.json'),JSON.stringify(project,null,2)+'\n');
}
module.exports={track,sound,glow,disc,line,poly,dart,star,ribbon,sparks,seed,grad,rgb,ease,mix,clamp,puppet};
if(require.main===module)build().catch(e=>{console.error(e);process.exitCode=1});
