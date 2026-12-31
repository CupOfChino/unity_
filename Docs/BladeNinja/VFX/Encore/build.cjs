// 补招沿用人解舞台。动作以脚底为原点，纯平移由 steps 驱动。
const fs=require('node:fs'),path=require('node:path');
const {pose,scab,closed,sword,render,hand,draw}=require('../motion.cjs');
const {track,sound,glow,disc,line,poly,dart,star,ribbon,sparks,seed,grad,rgb,ease,mix,clamp,puppet}=require('../Nano/build.cjs');
const {ellipse,pulse,smoke,shade}=require('../Chain/build.cjs');
const base=require('../Nano/Nano.vfx.json');
const {PI,sin,cos,abs,min,max}=Math,sec=f=>f/60;
const target={side:'right',y:0},foot={side:'left',anchor:'feet',y:0},front={behind:false};
const at=(x,y)=>({x:x-400,y:276-y}),where=(keys,self)=>keys.map(([f,x,y,snap])=>({
  at:sec(f),x:x-(self?565:265),y:(self?342:237)-y,...(self?{reach:0,face:-1}:{}),...(snap?{snap:true}:{})}));
function scene(name,len,actions,steps,enemy,hits,keys){
  const cues=actions.map(([f,action])=>({at:sec(f),action}));
  return {version:1,name:'刀忍 · '+name,model:base.model,rightModel:null,duration:sec(len),
    actors:{left:{...base.actors.left,...cues[0],cues:cues.slice(1)},right:base.actors.right},
    steps:where(steps,true),targetSteps:where(enemy,false),hits:hits.map(sec),audioCues:[],
    layers:[{...base.layers[0],duration:sec(len)}],imported:[base.imported[0]],
    stage:{background:'#061833',grid:false,camera:{enabled:true,keys:keys.map(([f,zoom,x,y])=>
      ({at:sec(f),zoom,x:400*(1-zoom)+x,y:240*(1-zoom)+y}))}}};
}
function painter(project,group){
  if(process.argv.includes('--audio-only'))return ()=>{};
  return (tag,name,start,end,w,h,stride,fn,options={})=>{
    track(tag,name,start,end-.00001,w,h,stride,fn,{scene:project,group,res:.74,...options});
    const a=project.imported.at(-1),frames=[],times=[];
    for(const [i,v] of a.frames.entries()){
      if(v===frames.at(-1))times[times.length-1]+=a.times[i];else{times.push(a.times[i]);frames.push(v)}
    }
    Object.assign(a,{times,frames});
  };
}
const idle=f=>pose(f,0,0,-38,closed(-32,-7,-15,.79));
const lift=(f,y,a,x=42)=>pose(f,-7,-4,-38,closed(-32,-7,-14),hand('point',x,y,a));
const hurt=(f,tilt,cx,cy,...items)=>({...pose(f,tilt,cx,cy,...items),crossEyes:true});
const guard=(f,x,y,a,lean)=>pose(f,lean,0,-38,
  {...scab(x,y,a,.86),behind:false},hand('grip',x-37*cos(a*PI/180),y-37*sin(a*PI/180),a));
const attacks=[
  idle(0),pose(4,-26,-10,-40,scab(-41,-24,-5),hand('grip',-9,-17,-5)),
  pose(8,-35,-16,-42,scab(-58,-33,-3),hand('punch',5,-34,20)),
  // 鞘尖先入画，贴着木人胸口横敲，再反手带回。
  pose(10,37,16,-32,{...scab(30,-40,178,1),behind:false},hand('punch',57,-43,-25)),
  pose(13,32,14,-34,{...scab(29,-38,177,.91),behind:false},hand('punch',51,-40,-15)),
  pose(18,3,0,-41,scab(-28,-17,5),sword(48,-32,-27,.56)),
  pose(23,48,19,-38,scab(-28,-10,-6),sword(57,-94,-41,.76)),
  pose(27,63,31,-27,scab(-48,-44,24),sword(65,-19,6,.95)),
  pose(31,18,11,-38,scab(-40,-20,7),sword(32,-31,-27,.88)),
  pose(36,-28,-15,-43,scab(-43,-5,-13),sword(20,-70,-58,.79)),
  pose(41,-42,-19,-45,scab(-40,-6,-7),sword(-21,-82,-125,.7)),
  pose(46,54,26,-29,scab(-40,-36,17),sword(79,-25,-9)),
  pose(50,48,23,-32,scab(-40,-36,16),sword(78,-29,-13,.96)),
  pose(56,23,11,-37,scab(-34,-17,7),sword(61,-39,-22,.74)),
  draw(61,-8,-4,-41,-30,-10,-11,81),draw(65,-4,-1,-38,-31,-9,-11,46),idle(68)
];
const reel=[
  ['walk',32,[idle(0)]],
  ['brace',32,[idle(0),guard(3,34,-12,134,-7),guard(6,38,-9,110,-6),
    guard(12,31,-9,105,-19),guard(18,40,-9,111,-7),guard(25,42,-6,122,-5),idle(30)]],
  ['hurt',30,[hurt(0,-37,-16,-36,closed(-31,-8,-16),hand('palm',25,-48,15)),
    hurt(4,-47,-23,-42,closed(-34,-13,-26)),hurt(11,-23,-9,-39,closed()),hurt(19,9,5,-36,closed()),idle(25)]],
  ['dodge',22,[pose(0,16,8,-34,closed()),pose(4,64,28,-24,closed(-43,-5,6)),
    pose(9,53,23,-32,closed(-41,-6,3)),pose(16,-19,-9,-38,closed()),idle(20)]],
  ['death',49,[hurt(0,-22,-9,-43,closed()),hurt(4,-46,-19,-51,closed(-33,-10,-41)),
    hurt(10,-68,-29,-48,closed(-27,-15,-66)),hurt(15,-90,-37,-34,closed(-9,-6,1)),
    hurt(19,-78,-45,-42,closed(-9,-15,4)),hurt(25,-90,-48,-32,closed(-9,-6,0))]],
  ['triple',72,attacks],
  ['summon',32,[idle(0),pose(4,-23,-10,-40,closed(),hand('palm',28,-31,36)),
    lift(8,-61,-73),lift(18,-57,-70),lift(22,-47,-56),idle(27)]],
  ['airpair',60,[idle(0),pose(3,27,13,-30,closed(),hand('punch',35,-9,15)),
    pose(7,-20,-8,-41,closed(),hand('punch',58,-86,-83,1.34)),
    pose(14,-26,-10,-41,closed(),sword(54,-103,-79,.48)),
    pose(19,48,19,-31,scab(-42,-12,4),sword(66,-13,8,.78)),
    pose(25,26,9,-39,scab(-34,-10,-4),sword(38,-28,-19,.98)),
    pose(30,-37,-14,-43,scab(-46,-12,0),sword(2,-83,-84,.81)),
    pose(34,61,24,-30,scab(-42,-33,29),sword(72,-18,8,.96)),
    pose(38,42,21,-38,scab(-41,-24,13),sword(65,-42,-18,.75)),
    draw(45,-8,-4,-40,-37,-13,-7,63),idle(51)]],
  ['yo',96,[pose(0,66,30,-31,closed(-42,-10,-6)),pose(4,54,25,-35,closed(-52,-21,-4),hand('punch',42,-33,-23)),
    pose(7,40,18,-39,closed(-33,-13,-5),hand('point',61,-34,-36)),lift(11,-55,-76),lift(14,-64,-86),
    ...[18,30,42,54,66,78].flatMap(f=>[lift(f,-59,-88),lift(f+4,-64,-85)]),
    lift(86,-74,-89),lift(89,-61,-85),lift(92,-32,-30),idle(94)]]
];
const timeline=[],poses=[],groups={};
for(const [name,length,seq] of reel){
  const start=timeline.at(-1)?.[2]??0;
  timeline.push([name,start,start+length]);poses.push(...seq.map(p=>({...p,f:p.f+start})));groups[name]=seq;
}
const riseHits=[377,389,404],cutHits=[185,202,221,300,317,336],hits=[...cutHits,...riseHits];
const cast=258,expire=cast+180;
function basics(){
  const actions=[[0,'walk'],[32,'brace'],[64,'hurt'],[94,'dodge'],[116,'death'],[165,'idle'],[175,'triple'],[247,'idle'],
    [cast,'summon'],[290,'triple'],[362,'walk'],[370,'airpair'],[430,'idle']];
  const own=[[0,132,493],[29,333,493],[42,333,493],[46,315,493],[55,327,493],[63,327,493],[68,275,470],[80,263,493],
    [94,263,493],[100,281,493],[105,423,493],[115,451,493],[122,425,493],[131,403,493],[164,403,493],
    [165,271,493,1],[181,267,493],[185,344,493],[198,352,493],[204,378,493],[215,355,493],[221,397,493],
    [244,386,493],[258,342,493],[260,342,493],[261,762,493,1],[282,762,493],[295,767,493],[300,725,493],[317,701,493],[330,732,493],[336,688,493],
    [361,730,493],[372,734,493],[377,700,474],[385,692,327],[395,703,283],[404,679,309],[418,702,493],[450,728,493]];
  const wood=[[0,607,397],[36,604,397],[42,542,397],[48,576,397],[63,571,397],[80,594,397],[115,605,397],
    [165,551,397,1],[185,551,397],[191,575,379],[202,555,398],[211,528,349],[221,555,389],[233,708,313],[245,767,397],[255,742,375],
    [258,546,397],[300,546,397],[310,532,364],[317,544,397],[329,551,359],[336,542,389],[348,505,337],[363,529,397],
    [377,543,397],[384,524,203],[389,536,171],[395,516,146],[404,534,199],[412,485,245],[426,406,397],[433,411,367],[446,408,397]];
  const project=scene('平移 · 架鞘 · 受击 · 闪避 · 倒地 · 三刀与幻影',450,actions,own,wood,hits,
    [[0,.81,-9,-42],[32,.91,-49,-63],[44,.98,-42,-88],[66,.91,-32,-63],[105,.84,-41,-52],[133,.87,-32,-62],[165,.84,-13,-56],
     [185,.94,-38,-84],[202,.89,-57,-70],[221,.95,-77,-82],[230,.79,-55,-48],[258,.778,-81,-43],[261,.83,-130,-56],[285,.79,-105,-46],
     [300,.81,-44,-62],[317,.79,-43,-48],[336,.86,-71,-66],[365,.763,-66,-33],[377,.805,-71,-39],[388,.745,-54,14],
     [404,.77,-71,19],[425,.719,-56,-25],[450,.733,-54,-27]]);
  // W 保持原朝向。到第 282 帧玩家才点左，290 帧才按下第一次 J。
  for(const step of project.steps)if(step.at>=sec(282))step.face=1;
  const add=painter(project,'dojo');
  add('foot','落脚阴影',0,450,277,58,6,(c,f,p,n)=>glow(c,0,0,125,'#02081f',n>379&&n<417?0:.93,.13),{...foot,res:.35});
  for(let start=0;start<450;start+=150){
    add('target'+start,'木人 · 受击反馈',start,start+150,300,300,2,(c,f,p,n)=>{
      const last=hits.findLast(t=>t<=n),t=n-last,force=last===221||last===336||last===404;
      const k=last===undefined?0:1-ease(t/(force?28:14));
      puppet(c,(force?63:24)*k,k*.89,t<4?'#e2ffffcc':t<9?'#4288ff78':null);
    },{...target,res:.83});
  }
  for(const [n,x,y] of [[44,425,352],[64,320,376],[116,459,366]]){
    add('tap'+n,n===44?'架住 · 金色火星':'挨揍 · 撞击',n-6,n+12,670,337,1,(c,f,p)=>{
      if(f<8)dart(c,max(0,401-f*70),0,PI,97,8,'#fff4b4',271);
      if(f>=6){pulse(c,f-6,9,.27,107,'#ffad42');sparks(c,f-6,12,140)}
    },{...at(x,y),...front,res:.66});
  }
  add('skid','闪避 · 三道残影',97,115,644,322,1,(c,f,p)=>shade(c,4,-172+155*p,113,.65*(1-p),false,1,groups.dodge),{...at(435,380)});
  add('thud','倒下 · 落灰',131,157,494,236,1,(c,f)=>smoke(c,f,191,24),{...at(341,493),...front});
  add('cut','转场 · 一闪复位',159,171,1280,800,1,(c,f)=>{c.fillStyle=rgb('#041530',ease(f/5)*(1-ease((f-6)/5)));c.fillRect(-640,-400,1280,800)},{...front,res:.06});
  // 幻影始终在左侧索敌，等玩家按攻击键后才同步挥刀。
  add('keys','玩家输入 · 闪现 / 手动转向 / 出招',cast,expire,390,62,1,(c,f,p,n)=>{
    const key=[[258,'W'],[277,''],[282,'←'],[290,'J'],[309,'J'],[327,'J'],[350,''],[370,'K'],[383,'J'],[397,'J'],[416,'']].findLast(([t])=>n>=t)[1];
    const keys=['W','←','J','K'];
    for(let i=0;i<keys.length;i++){
      const x=-117+i*78,on=keys[i]===key;
      c.fillStyle=on?'#8bf3ff':'#061736dc';c.fillRect(x-33,-26,66,52);
      c.lineWidth=2;c.strokeStyle=on?'#fff':'#5992bc';c.strokeRect(x-33,-26,66,52);
      c.font='bold 36px "Segoe UI"';c.textAlign='center';c.textBaseline='middle';
      c.fillStyle=on?'#081f45':'#b3cde6';c.fillText(keys[i],x,-1);
    }
  },{...at(520,86),...front,res:1});
  function height(n){
    const j=own.findIndex(r=>r[0]>n);if(j<=0)return 493;
    const a=own[j-1],b=own[j];return mix(a[2],b[2],ease((n-a[0])/(b[0]-a[0])));
  }
  add('warp','W · 向前闪现',cast,cast+17,956,388,1,(c,f,p)=>{
    const k=ease(f/3)*(1-ease((f-4)/11));
    glow(c,0,0,411,'#146cff',.81*k,.15);
    for(let i=0;i<31;i++){
      const y=seed(i+99)*141-70,x=seed(i+13)*331-225+249*p;
      dart(c,x,y,0,107,1.5+2*seed(i),rgb('#75eaff',k*.8),116);
    }
    star(c,-210,0,126*k,.22);star(c,210,0,183*k,-.29);
  },{...at(552,381),...front});
  for(const [i,a,b] of [[0,cast,348],[1,348,expire]]){
    add('mirror'+i,'幻影 · 原位同步出手',a,b,1032,878,1,(c,f,p,n)=>{
      const [s,name]=actions.findLast(([t])=>t<=n);
      const alpha=(.16+.62*ease((n-cast)/7))*(1-ease((n-expire+11)/11));
      const attack=name==='triple'||name==='airpair';
      shade(c,n-s,-93,height(n)-238,alpha,false,1,attack?groups[name]:[idle(0)]);
    },{...at(435,238),res:.66});
  }
  for(const [i,s] of [cast,expire-15].entries()){
    add('wave'+i,i?'幻影 · 散去':'幻影 · 出现',s,s+22,566,480,1,(c,f,p)=>{
      const k=sin(p*PI);
      glow(c,0,0,180,'#1562ff',.5*k);
      ellipse(c,62+99*p,150-119*p,.21*f,PI*1.85,5,'#45cdff',k,.25);
      for(let j=0;j<21;j++)dart(c,(seed(j)-.5)*229,(seed(j+2)-.5)*225-54*p,-1.45,51*k,1.8,rgb('#a5f5ff',k));
    },{...at(342,382),...front});
  }
  for(const [i,n] of hits.entries()){
    const type=i%3;
    add('edge'+n,'破风 · '+(i+1),n-5,n+15,984,568,1,(c,f,p)=>{
      const a=ease(f/6),k=(1-ease((f-6)/13))*min(1,f/3);
      for(const ghost of n>cast?[true,false]:[false]){
        c.save();
        if(n>cast){
          c.translate(ghost?-36:36,height(n-5+f)-361);
          if(!ghost)c.scale(-1,1);
        }
        if(type===0&&n!==377){
          dart(c,-219+a*537,0,0,108,7*k,rgb(ghost?'#379aff':'#fff3c8',k),305);
          glow(c,-140+330*a,0,129,ghost?'#2f73ff':'#ff9b24',k,.15);
        }else{
          const direction=type===1?-1:1;
          const path=t=>{const theta=-2.5+3.63*(min(1,t*a+ease((f-6)/16)*.52));
            return [291*cos(theta)-148,direction*181*sin(theta)+(n===377?-65:9),0]};
          ribbon(c,path,ghost?12:23,ghost?'#2b6fff':'#28adff',k);
          ribbon(c,path,ghost?3:6,ghost?'#9aefff':'#efffff',k);
        }
        c.restore();
      }
    },{...(n>cast?at(542,245):{...foot,x:162,y:116}),...front,res:.63});
    add('hit'+n,'接触 · '+(i+1),n,n+18,473,430,1,(c,f)=>{
      pulse(c,f,10,i*.77,type===2?160:114,i===0?'#ffa216':'#277aff');sparks(c,f,18,179,true);
    },{...target,...front,res:.64});
  }
  sound({directory:__dirname,scene:project,score:({clip})=>{
    clip('18-Fumble',34,2.1,61);
    for(const [j,s] of [175,290,370].entries()){
      clip('19-Flow'+j,s,1.15,65,hits.slice(j*3,j*3+3).map(n=>n-s));
    }
    clip('20-Twin',cast,.56,66);
  }});
  return project;
}

function smile(c,n){
  for(let i=0;i<12;i++){
    const a=2*PI*i/12+n*.11;
    dart(c,21*cos(a),21*sin(a),a,12+cos(i*17+n*.2)*4,7,'#228cff',7);
  }
  disc(c,0,0,28,grad(c.createRadialGradient(-6,-6,1,0,0,29),[[0,'#bffcff'],[.65,'#329dff'],[1,'#1539db']]));
  for(const side of [-1,1]){
    disc(c,side*9,-4,5,'#eeffff');disc(c,side*9,-4,3.1,'#041348');disc(c,side*9-1,-5,1.2,'#ffffff');
    disc(c,side*15,4,3,'#12dfff');
  }
  c.beginPath();c.arc(0,1,9,.15*PI,.85*PI);c.strokeStyle='#001856';c.lineWidth=2.3;c.stroke();
}
module.exports={smile};
function yoyo(){
  // 砸地停顿结束的首帧接入。木人向右弹，真身贴地抢到落点下方。
  const beats=[18,30,42,54,66,78],last=beats.at(-1),N=96;
  const project=scene('纳米悠悠球 · 追身托空',N,[[0,'yo']],
    [[0,328,493],[3,343,493],[6,415,493],[9,476,493],[13,498,493],[18,488,493],
      [78,488,493],[85,471,493],[94,438,493],[96,438,493]],
    [[0,578,406],[3,585,346],[6,595,299],[9,604,269],[12,611,251],[15,615,247],[18,616,255],
      ...beats.slice(0,-1).flatMap(f=>[[f+2,616,246],[f+5,615,219],[f+8,616,227],[f+12,616,255]]),
      [81,618,208],[85,620,170],[90,621,152],[96,621,165]],
    beats,[[0,.794,-58,-93],[6,.762,-86,-55],[14,.813,-101,-43],[31,.86,-114,-48],[74,.86,-114,-48],
      [78,.91,-128,-52],[81,.79,-99,-10],[86,.737,-53,13],[96,.728,-27,-36]]);
  const add=painter(project,'yo');
  add('dash','追身 · 抢在落点前',0,18,712,305,1,(c,f,p)=>{
    const strength=sin(PI*p),tip= -90+182*ease(f/10);
    for(let j=0;j<17;j++){
      const r=seed(j+13),x=tip-43-r*132,y=91-seed(j+44)*113;
      dart(c,x,y,0,62+39*r,1.4+2*seed(j),rgb('#84e8ff',strength*.79),83*r);
    }
    glow(c,tip-98,53,170,'#197fff',.77*strength,.23);
  },{...at(395,389),res:.62});
  add('body','托空 · 六次接触',0,N,275,281,2,(c,f,p)=>{
    const t=f<18?20:(f<last?(f-18)%12:f-last),u=1-ease(t/9);
    const tilt=f<18?76-87*ease(f/18):f<last?12*u-4:19*(1-ease((f-last)/18));
    puppet(c,tilt,f<18?1-ease(f/18):.63*u,t<3?'#c6f7ffcd':null);
  },{...target,res:.72});
  add('spin','指尖 · 蓝色笑脸绕手',9,96,583,433,1,(c,f,p,n)=>{
    const fade=ease(f/6)*(1-ease((n-85)/11));
    const home=clamp((n-78)/18),theta=(n-18)*PI/6;
    const lap=t=>[56-56*cos(t),-32+21*sin(t)];
    const [x,y]=lap(theta);c.translate(-13,-1);
    const peak=n>=18&&n<84?1-ease(((n-18)%12)/5):0;
    c.save();c.globalAlpha=fade;
    // 细线先在指尖绷紧，笑脸始终朝向镜头。
    line(c,'#87eaffcf',1.6,[-10,19],[x,y]);
    for(let i=0;i<18;i++){
      const [u,v]=lap(theta-i*.107);
      glow(c,u,v,24,'#1d61ff',.21*(1-i/18));
      disc(c,u,v,2.2,rgb('#a6f8ff',1-i/18));
    }
    c.translate(x,y);c.rotate(.32*sin(theta));const scale=(.85+.21*sin(theta)+.3*peak)*(1-.86*home);
    c.scale(scale,scale);glow(c,0,0,66,'#135dff',.96);
smile(c,n);c.restore();
    if(peak>0){
      star(c,-13,-45,65*peak,.42,'#55eaff');
      for(let i=0;i<10;i++){
        const a=i*2.4+n*.14,d=(1-peak)*83;
        dart(c,-13+d*cos(a),-45+d*sin(a),a,19*peak,2,rgb('#90f3ff',peak));
      }
    }
    if(n>=last){pulse(c,n-last,12,.23,140,'#138dff');sparks(c,n-last,17,147,true)}
  },{...foot,x:144,y:132,...front,res:.7});
  sound({directory:__dirname,scene:project,score:({clip})=>{
    clip('21-Smile',0,sec(N),66,beats);
  }});
  return project;
}

async function build(){
  fs.mkdirSync(path.join(__dirname,'Audio'),{recursive:true});
  if(process.argv.includes('--audio-only')){basics();yoyo();return}
  await render(__dirname,timeline,poses,'Dojo');
  const save=(name,data)=>fs.writeFileSync(path.join(__dirname,name+'.vfx.json'),JSON.stringify(data)+'\n');
  if(!process.argv.includes('--ball'))save('Basics',basics());
  if(!process.argv.includes('--basics'))save('Yo',yoyo());
}
if(require.main===module)build().catch(e=>{console.error(e);process.exitCode=1});
