// 动作、镜头与声音统一使用连演的绝对帧号。独立工程从第 90 帧开始。
const fs=require('node:fs'),path=require('node:path');

const rig=require('../../Parts/rig.js');
const {first,end,hz,seconds}=require('./compose.cjs');
const {track,sound,glow,disc,line,poly,dart,star,ribbon,sparks,seed,grad,rgb,ease,mix,clamp,puppet}=require('../Nano/build.cjs');
const base=require('../Nano/Nano.vfx.json');
const {PI,cos,sin,min,max,abs,exp,sqrt}=Math,rad=PI/180,tau=2*PI;
const t=f=>seconds(f-first),file=(...p)=>path.join(__dirname,...p);
const keys=[['wheel',90,145],['flashstep',145,204],['rain',204,262],['twins',262,348]];
const ground=493,drop=112,dash=159,clash=294;
const punches=[117,129,159,165,171,177,183,189];
const pins=[235,239,243,247,251,255,259];
const lanes=[223,643,293,573,503,433,363]; // 地面坐标。生成后不读取目标位置。
const contact=pins[lanes.indexOf(363)]-2;
const pos=(arr,own=false)=>arr.map(([f,x,y])=>({at:t(f),x:x-(own?565:265),y:(own?342:237)-y,...(own?{face:f>=160?-1:1,reach:0}:{})}));
const scene={
  version:1,name:'刀忍 · 回字斩至影分身十字斩',model:base.model,rightModel:null,duration:t(end),
  actors:{left:{...base.actors.left,action:'wheel',cues:[...keys.slice(1).map(([action,f])=>({action,at:t(f)})),{at:t(348),action:'idle'}]},right:base.actors.right},
  steps:pos([[90,524,317],[93,529,335],[98,538,ground],[101,536,ground],[108,529,ground],[112,519,ground],[117,477,ground],[121,469,ground],[129,478,ground],[136,492,ground],[145,506,ground],
    [151,562,ground],[155,581,ground],[158,416,ground],[159,368,ground],[160,266,ground],[163,123,ground],[167,99,ground],[180,108,ground],
    [199,113,ground],[216,120,ground],[246,120,ground],[262,125,ground],[275,109,ground],[284,108,ground],[289,124,ground],[294,161,ground],[298,166,ground],[312,151,ground],[327,139,ground],[348,158,ground],[360,168,ground]],true),
  targetSteps:pos([[90,188,162],[96,187,151],[101,195,156],[107,219,194],[112,254,277],[117,291,361],[121,281,340],[128,282,390],[129,276,376],[134,272,385],[142,278,398],[157,278,398],
    [159,296,381],[162,318,365],[165,326,374],[168,334,350],[171,338,347],[174,343,356],[177,349,343],[180,351,352],[183,355,342],[187,359,361],[189,363,342],[195,364,357],[203,363,397],
    [222,363,397],[256,363,397],[257,363,397],[259,363,402],[261,363,399],
    [268,363,397],[280,363,397],[293,363,397],[294,363,363],[298,363,353],[303,390,314],[310,480,250],[318,589,227],[326,675,258],[333,737,325],[338,784,395],[344,816,365],[350,838,386],[354,847,399],[360,850,399]]),
  stage:{grid:false,background:'#09182e',camera:{enabled:true,keys:[
    [90,.831,40,20],[96,.764,22,-14],[98,.779,18,-32],[101,.75,14,-22],[108,.744,9,-47],[114,.78,11,-65],
    [117,.832,31,-93],[119,.822,19,-82],[125,.808,19,-79],[129,.836,27,-92],[132,.815,22,-84],[143,.794,21,-76],
    [151,.794,4,-82],[155,.812,-9,-85],[159,.858,20,-106],[161,.826,38,-91],[165,.798,60,-77],
    ...[171,177,183,189].flatMap((f,i)=>[[f,.798,72+i*4,-83],[f+2,.789,67+i*4,-74]]),
    [199,.782,83,-68],[209,.77,77,-51],[221,.762,66,-36],[234,.76,60,-31],
    ...pins.flatMap((f,i)=>[[f,.771,55+(i%2)*5,-42],[f+2,.769,56,-35]]),
    [266,.754,34,-45],[275,.733,24,-58],[284,.722,24,-56],[290,.768,25,-64],
    [294,.825,30,-77],[296,.818,26,-65],[298,.826,35,-77],[300,.827,30,-75],[303,.792,33,-70],
    [313,.748,27,-43],[326,.702,-6,-23],[338,.69,-27,-32],[341,.692,-29,-24],[351,.691,-28,-26],[360,.691,-28,-26]
  ].map(([f,zoom,x,y])=>({at:t(f),zoom,x:400*(1-zoom)+x,y:240*(1-zoom)+y}))}},
  hits:[...punches,contact,clash].map(t),
  layers:[{...base.layers[0],duration:t(end)}],imported:[base.imported[0]],audioCues:[]
};
const foot={side:'left',anchor:'feet',y:0},target={side:'right',y:0},front={behind:false};
const world=(x,y)=>({x:x-400,y:276-y});
function add(id,name,a,b,w,h,rate,draw,opts={}){
  track(id,name,a-first,b-first,w,h,rate,(c,f,p,now)=>draw(c,f,p,now+first),
    {scene,group:'chain',...opts});
}
const {render,tex,pose,closed,scab,sword,draw,hand}=require('../motion.cjs');
const poses=[
  // 回字斩：竖落时两手拉开，腰先向外拧，再贴地一圈扫回来。
  pose(90,-10,-5,-39,closed(-38,-13,-3)),
  draw(92,-23,-10,-44,-39,-14,-7,68),
  pose(94,-36,-15,-50,scab(-34,-19,-11),sword(33,-101,102)),
  pose(97,-29,-13,-51,scab(-29,-18,-11),sword(19,-151,98)),
  pose(100,23,14,-33,scab(-23,-11,-6),sword(12,-164,94)),
  pose(105,16,9,-39,scab(-26,-12,-8),sword(12,-170,102)),
  pose(108,-25,-11,-44,scab(-29,-11,1),sword(-3,-131,125)),
  pose(110,-52,-22,-46,scab(-26,-16,-8),sword(-55,-81,-39,.87)),
  pose(112,-37,-16,-36,scab(-37,-17,-10),sword(-58,-33,-14,.8)),
  pose(114,24,12,-29,scab(-40,-18,-4),sword(25,-14,-6,.83)),
  pose(116,69,30,-34,scab(-48,-42,21),sword(84,-22,-8)),
  pose(119,61,27,-37,scab(-47,-35,17),sword(93,-33,-15,.97)),
  pose(123,30,14,-46,scab(-44,-22,1),sword(85,-55,-27)),
  pose(127,-13,-6,-45,scab(-39,-17,-5),sword(46,-78,-41,.93)),
  pose(129,-41,-17,-44,scab(-37,-10,-9),sword(67,-16,-6)),
  pose(131,-34,-14,-39,scab(-39,-9,-8),sword(49,-9,-2,.8)),
  draw(134,-18,-8,-40,-39,-11,-4,78),
  draw(138,-8,-4,-38,-35,-10,-3,45),pose(142,0,0,-38,closed()),
  // 闪现：先退，穿过木人时几乎横躺。换边后刀在身前拖半拍。
  pose(145,-8,-4,-37,closed(-36,-10,-8),hand('punch',35,-12,-24)),
  pose(149,-31,-15,-40,closed(-42,-19,-2),hand('punch',26,-13,-49)),
  draw(153,30,13,-31,-38,-14,4,70),
  pose(156,65,22,-30,scab(-43,-36,13),sword(71,-23,-3,.84)),
  pose(159,81,31,-29,scab(-55,-39,15,.59),sword(94,-25,-4,.57)),
  pose(160,-82,-30,-29,scab(-36,-15,16,.52),sword(57,-16,-4,.81)),
  pose(163,-74,-25,-33,scab(-34,-15,11,.54),sword(61,-16,-5)),
  pose(166,-58,-22,-37,scab(-31,-13,2,.61),sword(77,-21,-9)),
  pose(174,-37,-14,-42,scab(-34,-11,-4,.6),sword(72,-33,-17)),
  pose(182,-14,-5,-42,scab(-35,-14,-7,.6),sword(57,-52,-25)),
  draw(190,24,11,-36,-39,-13,-2,81),draw(195,14,6,-35,-35,-12,-3,49),
  pose(200,0,0,-38,closed()),
  // 神秘之矢：手指先举过头顶，再往地面一扣。落矢仍只按 lanes、pins 运动。
  pose(204,-11,-6,-39,closed(),hand('palm',32,-20,-25)),
  pose(207,-24,-10,-42,closed(),hand('point',39,-56,-57)),
  pose(211,-35,-16,-46,closed(-37,-16,-7),hand('point',35,-89,-66,1.11)),
  pose(215,-44,-20,-48,closed(-43,-24,-11),hand('point',21,-113,-79,1.18)),
  pose(221,-41,-19,-47,closed(-41,-23,-10),hand('point',20,-115,-81,1.19)),
  pose(225,-37,-16,-45,closed(-40,-21,-8),hand('point',36,-103,-64,1.17)),
  pose(229,-8,-2,-42,closed(-39,-18,-1),hand('point',71,-77,-28,1.2)),
  pose(232,38,20,-40,closed(-42,-24,9),hand('point',90,-49,-5,1.21)),
  pose(235,59,26,-33,closed(-47,-34,16,.63),hand('point',83,-24,23,1.29)),
  pose(247,44,21,-38,closed(-43,-26,12),hand('point',79,-31,17,1.19)),
  pose(259,18,8,-39,closed(-37,-14,2),hand('point',63,-28,11)),
  // 十字斩：两侧分身同时拉弓，合击后都把刀压到身下。
  pose(262,-2,0,-37,closed(),hand('palm',43,-15,17)),
  draw(267,-16,-7,-40,-35,-14,-5,75),
  pose(272,-30,-12,-44,scab(-36,-19,-10),sword(32,-63,-17)),
  pose(277,-41,-16,-46,scab(-32,-20,-16),sword(21,-87,-42)),
  pose(282,-50,-21,-48,scab(-28,-16,-22),sword(8,-108,-57,.71)),
  pose(286,-55,-24,-49,scab(-25,-16,-26),sword(2,-115,-63,.58)),
  pose(289,-14,-7,-49,scab(-37,-17,-4,.62),sword(44,-102,-42,.87)),
  pose(291,18,9,-45,scab(-43,-20,5,.53),sword(71,-81,-24)),
  pose(293,56,24,-39,scab(-48,-32,15,.48),sword(76,-55,-2)),
  pose(295,67,30,-33,scab(-47,-37,19,.49),sword(82,-29,9)),
  pose(299,58,25,-35,scab(-46,-33,15,.53),sword(81,-19,6)),
  pose(306,43,19,-37,scab(-43,-24,11),sword(69,-18,4)),
  pose(313,23,10,-40,scab(-36,-12,0),sword(58,-25,-5)),
  pose(320,4,1,-41,scab(-33,-11,-2),sword(47,-29,-14)),
  draw(326,-10,-4,-41,-37,-12,-3,87),draw(333,-13,-6,-41,-36,-11,-3,61),
  draw(339,-5,-2,-39,-34,-10,-4,42),pose(343,0,0,-38,closed())
];

function shade(c,f,x,y,alpha,flip=false,scale=1,sequence=poses){
  const pose=sequence.findLast(p=>p.f<=f);
  if(!pose)return;
  c.save();
  c.translate(x,y);c.scale(2.42*scale,2.42*scale);rig.draw(c,tex,pose,{mirror:flip});
  c.restore();
  c.save();c.globalCompositeOperation='source-atop';
  c.fillStyle=grad(c.createLinearGradient(x-120,y-230,x+73,y+10),[[0,'#3973ffb8'],[.54,'#00baff77'],[1,'#1f42ffda']]);
  c.fillRect(-640,-500,1280,1000);
  c.globalCompositeOperation='destination-in';
  c.fillStyle=rgb('#ffffff',alpha);c.fillRect(-640,-500,1280,1000);
  c.restore();
}
function smoke(c,f,R,life){
  for(let i=0;i<38;i++){
    const p=clamp((f-3*seed(6*i))/(life*(.5+seed(i+6)*.5)));
    if(!p||p>=1)continue;
    const sign=i%2?1:-1,x=sign*(1-(1-p)**3)*R*(.15+.8*seed(i+8)),y=-4*(p-p*p)*(8+seed(i+34)*89);
    const r=12+42*seed(i+21);
    glow(c,x,y,r,'#5999dd',.48*(1-p),.58);
    dart(c,x,y,PI*(i%2),17*(1-p),1.7,rgb('#c6f6ff',1-p),5);
  }
}
function pulse(c,f,life,angle,r,ink='#268bff'){
  if(f<0||f>=life)return;
  const k=(1-f/life)**1.72;
  c.save();c.globalAlpha=k;
  glow(c,0,0,r*1.25,ink,.93);
  glow(c,0,0,r*.69,'#71ddff',.97);
  for(let i=0;i<10;i++){
    const a=angle+i*2.4,r2=seed(i+32)*r*.66+r*.45;
    dart(c,0,0,a,r2*(.55+.45*k),k*(i%2?4:8),i%2?'#f6ffff':'#62bfff',16);
  }
  star(c,0,0,r*k,angle,'#9ef6ff',.103);
  star(c,0,0,r*k*.63,angle+PI/4,'#c3edff',.16);
  c.restore();
}
function ellipse(c,rx,ry,a,range,w,ink,alpha,tilt=0){
  ribbon(c,u=>{
    const q=a+u*range,X=rx*cos(q),Y=ry*sin(q);
    return [X*cos(tilt)-Y*sin(tilt),Y*cos(tilt)+X*sin(tilt),0];
  },w,ink,alpha);
}
function backdrop(){
  add('air','演武台 · 飘尘',90,end,1120,650,0,c=>{
    for(let i=0;i<55;i++){
      const x=seed(i)*1090-545,y=seed(i+35)*625-312;
      disc(c,x,y,1.6*seed(i+68)+.34,'#bceeffaa');glow(c,x,y,10,'#239aff',.26);
    }
  },{travelX:-78,travelY:55,motionTime:3});
  add('shade','刀势 · 暗场',90,end,1280,800,3,(c,f,p,n)=>{
    const alpha=(a,b,k)=>ease((n-a)/10)*(1-ease((n-b)/17))*k;
    c.fillStyle=rgb('#000414',alpha(96,129,.22)+alpha(143,179,.33)+alpha(201,248,.32)+alpha(257,294,.71));
    c.fillRect(-640,-400,1280,800);
  },{res:.055});
  const shadow=c=>{glow(c,0,0,130,'#030915',1,.14);glow(c,0,-5,110,'#00091c',.94,.09)};
  add('foot','刀忍 · 落脚阴影',98,end,272,46,0,shadow,foot);
  add('heel','木人 · 落脚阴影',117,end,272,46,0,shadow,{side:'right',anchor:'feet',y:0});
  scene.imported.at(-1).grounded=true;
  // 木人的脚点基准在空中。锁定地面投影，只有水平位置随目标变化。
  scene.layers.at(-1).y=-163;
  add('wind','急降 · 压风',91,113,428,556,1,(c,f,p)=>{
    c.globalAlpha=sin(PI*p);
    glow(c,0,0,128,'#147aff',.66,2.14);
    for(let i=0;i<26;i++){
      const x=(seed(i+15)-.5)*327, y=(seed(i+22)*308+f*27)%308-152;
      dart(c,x,y,1.55,66,1+2.2*seed(i+11),i%2?'#b6faff':'#3471ff',80);
    }
  },{...world(531,301),res:.75});
  add('high','回字斩 · 起点残影',90,108,660,296,2,(c,f,p)=>{
    shade(c,90,-104,83,.48*(1-p)**2,true);
  },{...world(628,234),res:.62});
  add('ground','回字斩 · 着地扬尘',98,128,660,308,1,(c,f)=>smoke(c,f,315,29),{...world(534,ground),res:.76});
  add('ringback','回字斩 · 远环',109,183,1250,380,1,(c,f,p)=>{
    const r=120+446*(1-(1-clamp(f/14))**3)+p*37;
    const k=ease(f/3)*(1-ease((p-.31)/.69));
    ellipse(c,r,r*.23,PI-.08,PI+.16,2+6*exp(-f/14),'#178aff',k);
    ellipse(c,r*.97,r*.226,PI+.35,PI-.74,1.35,'#a1e7ff',.6*k);
  },{...world(466,405),res:.75});
  add('blink','闪现 · 抽离轨迹',151,194,1150,390,1,(c,f,p)=>{
    c.globalAlpha=ease(f/7)*(1-ease((p-.33)/.67));
    glow(c,0,6,502,'#1255ff',.8,.24);
    for(let i=0;i<48;i++){
      const x=(seed(i)*770-f*(18+seed(i+45)*45)+4620)%770-385,y=seed(i+11)*194-97;
      dart(c,x,y,PI+(seed(i+44)-.5)*.052,40+seed(i+23)*154,i%3?1.45:5.7,i%4?'#3c9cffad':'#cbefffda',70);
    }
  },{...world(366,404),res:.73});
  add('decoy','闪现 · 留在右侧的影子',155,188,750,350,2,(c,f,p)=>{
    shade(c,153,67,99,.63*(1-p),true);
  },{...world(514,394),res:.72});
  add('motes','分身 · 影子重新成形',256,324,500,540,1,(c,f,p)=>{
    const k=ease(f/18)*(1-ease((f-39)/26));
    glow(c,0,4,216,'#174eff',.94*k);
    for(let i=0;i<48;i++){
      const a=i*2.4,r=70+seed(i+7)*113,x=r*cos(a+f*.017),y=((seed(i+41)*432-f*3.6+864)%432)-214;
      dart(c,x,y,-1.54,11+seed(i+3)*24,1.27,rgb('#85e9ff',k),4);
      if(i%7===0)star(c,x,y,14*k,.12,'#3283ff');
    }
  },{...world(610,370),res:.71});
  add('clone','影分身 · 右侧反向出刃',263,329,1220,744,1,(c,f,p,n)=>{
    const k=ease(f/9)*(1-ease((f-40)/24));
    const x=617-49*ease((n-289)/6)+38*ease((n-298)/18);
    shade(c,n,x-495,493-245,.78*k,true);
  },{...world(495,245),res:.65});
  add('fault','十字斩 · 靶心蓄光',269,316,750,650,1,(c,f,p,n)=>{
    const k=ease(f/22)*(1-ease((n-294)/20));
    glow(c,0,0,326,'#1142ff',.84*k);
    for(let i=0;i<2;i++)ellipse(c,269-144*ease(f/29),190-104*ease(f/29),f*.04+i*PI,PI*.83,2,'#358fff',k*.86,-.79);
  },{...world(363,360),res:.67});
}


function reactions(){
  const wood=(c,f,p,n)=>{
    let tilt=mix(-32,-6,ease((n-90)/33)),k=.92-.8*ease((n-91)/28),tint=n<=94?'#081553c9':null;
    for(const [i,m] of [...punches,contact].entries()){
      const d=n-m;if(d<0)continue;
      const j=1-ease(d/(m<155?15:10)),sign=i%2?-1:1;
      tilt=(sign*(m>200?12:21)+4)*j;k=sign*.83*j;
      tint=d<3?(i%2?'#72c4ff93':'#dbf7ffcc'):d<6?'#1b36a3a8':null;
    }
    if(n>=260&&n<294)tilt+=6*sin((n-260)*.17);
    if(n>=294){
      tint=n<297?'#ffffffed':n<304?'#173286d5':n<309?'#3366ff63':null;
      tilt=12+40*ease((n-294)/11)+340*ease((n-304)/34)-24*ease((n-338)/16);
      k=.94*(1-ease((n-330)/26));
    }
    puppet(c,tilt+sin(n*.17)*1.75,k+.13*sin(n*.11),tint);
  };
  add('dummy','木人 · 追击与受创',90,267.999,280,280,2,wood,target);
  add('finish','木人 · 交点受击与击飞',268,end,280,280,1,wood,target);
  add('dust','击飞 · 二次落尘',338,360,492,265,1,(c,f)=>smoke(c,f,217,21),{...world(785,492),res:.69});
}
function cuts(){
  add('vertical','回字斩 · 竖刃亮光',94,112,274,520,1,(c,f,p)=>{
    const k=sin(p*PI);star(c,0,0,47*k,.19,'#1fbcff');glow(c,0,0,27,'#28bcff',k,9);
    dart(c,0,0,-PI/2,210*k,k*2,'#eefaff',164*k);
  },{...world(521,308)});
  add('spin','回字斩 · 拔刀横扫',108,135,950,526,1,(c,f,p)=>{
    const angle=-1.74+5.6*(1-(1-p)**3);
    const len=3.9*sin(PI*(p**.6));
    for(let i=0;i<3;i++)ellipse(c,338-i*13,96+i*12,angle-len,len,i?2.2:14,'#249dff',1-p,-.1);
    glow(c,0,0,417,'#38c9ff',.83*sin(PI*p)**2,.1);
  },{...front,...world(474,418),res:.8});
  add('ringfront','回字斩 · 绕身前环',109,183,1250,412,1,(c,f,p)=>{
    const r=120+446*(1-(1-clamp(f/14))**3)+p*37,k=ease(f/3)*(1-ease((p-.27)/.73));
    ellipse(c,r,r*.23,-.035,PI+.07,2.4+15*exp(-f/13),'#249eff',k);
    ellipse(c,r*.978,r*.219,.2,PI-.3,1.67,'#63deff',k*.71);
    const a=PI*(1-(f%25)/25);
    star(c,r*cos(a),r*.23*sin(a),35*k,.3,'#53dfff');
  },{...front,...world(466,405),res:.72});
  add('wheelcontact','回字斩 · 两次切入',116,147,614,538,1,(c,f,p,n)=>{
    pulse(c,n-117,14,-.32,156);pulse(c,n-129,17,.62,141);
    if(f>1)sparks(c,f-1,33,237,true);
  },{...target,...front,res:.78});
  add('prep','闪现 · 鞘光预兆',144,159,276,256,1,(c,f,p)=>{
    star(c,0,0,52*sin(PI*p),.25+f*.09,'#248cff');
    glow(c,0,0,136,'#45caff',sin(PI*p),.07);
  },{...foot,...front,anchor:'sheath'});
  add('rush','闪现 · 自右穿左',154,178,1170,352,1,(c,f,p)=>{
    const k=ease(f/4)*(1-ease((f-8)/15)),x=422-804*ease(f/10);
    glow(c,x,0,165,'#2779ff',k,.64);
    glow(c,0,11,480,'#2f77ff',1.15*k,.07);
    for(let j=0;j<4;j++){
      const a=(j-2)*.057;
      ribbon(c,u=>[mix(434,x,u),14+sin(PI*u)*a*143+(j-2)*u*11,0],j?2:12,'#54caff',k);
    }
    star(c,x,11,73*k,.3,'#71efff');
  },{...front,...world(389,437),res:.82});
  add('cuts','闪现 · 迟发刀线',155,208,701,520,1,(c,f,p,n)=>{
    for(const [j,stamp] of punches.slice(2).entries()){
      const d=n-stamp;
      if(d< -3||d>=13)continue;
      const alpha=1-ease((d-2)/11);
      c.save();c.rotate([-.03,.51,-.49,.29,-.64,-.12][j]);
      const tip=mix(274,-275,ease((d+3)/6));
      ribbon(c,u=>[mix(314,tip,u),-63*u*(1-u)+11,0],j===5?11:5,'#007dff',alpha);
      pulse(c,d,11,1.1,j===5?181:106);
      c.restore();
    }
  },{...target,...front,res:.86});
  add('flecks','闪现 · 破风余迹',183,223,638,578,1,(c,f)=>sparks(c,f,70,261),{...target,...front,res:.76});
}
function needle(c,x,y,a,k){
  c.save();c.translate(x,y);c.rotate(a);c.scale(k,k);
  glow(c,0,0,39,'#245dff',.85,2.6);glow(c,0,0,12,'#70ffff',.92,6.8);
  poly(c,'#0087ff',[-6,-16],[0,-30],[6,-16],[0,69]);
  poly(c,'#c0f6ff',[-4,-18],[0,-27],[1,62]);
  poly(c,'#ffffff',[0,-23],[4,-16],[0,68]);
  dart(c,0,-21,0,22,2,'#e4ffff',22);dart(c,0,-21,-PI*.5,28,2.5,'#a5e9ff',8);
  star(c,0,-20,17,.02,'#50baff');
  c.restore();
}
function barrage(){
  add('aim','神秘之矢 · 指尖引光',208,263,220,216,1,(c,f,p)=>{
    const k=ease(f/9)*(1-ease((f-44)/10));
    const q=(21+8*sin(f*.43))*k;
    star(c,3,0,q,.13+f*.057,'#37dbff');
    ellipse(c,14,32,f*.24,5.9,1.7,'#2e9bff',k,-.17);
  },{...foot,...front,anchor:'gun'});
  add('arrows','神秘之矢 · 七列垂落',211,264,670,690,1,(c,f,p,n)=>{
    for(const [j,stamp] of pins.entries()){
      const x=lanes[j]-433,age=n-stamp,born=n-211-Math.round(Math.abs(x)/70)*2;
      if(born<0||age>=0)continue;
      const a=-189+Math.abs(x)*.15,u=clamp((age+9)/9);
      const y=mix(a,ground-265-63,u*u);
      if(u>0)ribbon(c,v=>[x,mix(Math.max(a-12,y-273),y,v),0],5.4,'#2c80ff',u);
      needle(c,x,y,0,ease(born/5));
    }
  },{...front,...world(433,265),res:.88});
  add('hail','神秘之矢 · 定点落地',235,277,736,414,1,(c,f,p,n)=>{
    for(const [j,stamp] of pins.entries()){
      const d=n-stamp;if(d<0||d>16)continue;
      const k=1-d/16;
      c.save();c.translate(lanes[j]-433,58);
      glow(c,0,0,73,'#279fff',k,.27);
      dart(c,0,0,-PI/2,178*k,4*k,'#b3faff',3);
      ellipse(c,62-51*k,11-8*k,-.1,6.43,2.1,'#38bdff',k);
      star(c,0,-5,41*k,.1,'#3fadff');
      for(let i=0;i<8;i++){
        const r=(1-k)*(25+seed(8*j+i)*85),a=-.34-seed(117*j+i)*2.45;
        dart(c,cos(a)*r,sin(a)*r+(1-k)**2*34,a,14*k,1.8*k,'#caedff',4);
      }
      c.restore();
    }
    c.save();c.translate(363-433,-38);pulse(c,n-contact,12,-PI/2,99);c.restore();
  },{...front,...world(433,ground-58),res:.85});
}
function finish(){
  add('eyes','十字斩 · 本体亮眼',270,292,273,149,1,(c,f,p)=>{
    star(c,0,0,44*sin(PI*p),f*.08,'#299cff');
    glow(c,0,0,133,'#4abfff',sin(PI*p),.062);
  },{...front,...foot,anchor:'eye'});
  for(const sign of [-1,1]){
    const left=sign===1;
    add(left?'true':'twin',left?'十字斩 · 真身斜切':'十字斩 · 影身回切',281,319,980,798,1,(c,f,p,n)=>{
      c.save();c.scale(sign,1);
      const k=ease(f/7)*(1-ease((f-13)/23)),ink=left?'#06b8ff':'#5b63ff';
      const a=-1.8+2.92*ease(f/19);
      const span=2.31*sin(PI*p**.78);
      c.save();c.translate(-212,10);
      for(let i=0;i<3;i++)ellipse(c,305-i*14,286-i*10,a-span,a>0?span:span*.93,i===0?13:2.3,ink,k);
      c.restore();
      const d=clamp((f-7)/12),X=mix(-343,282,d),Y=mix(-270,220,d);
      if(d>0){
        const opacity=ease((f-6)/5)*(1-ease((f-17)/18));
        ribbon(c,u=>[mix(-356,X,u),mix(-280,Y,u)+6*u*(1-u),0],15,ink,opacity);
        ribbon(c,u=>[mix(-349,X,u),mix(-246,Y,u),0],2,ink,opacity*.74);
        star(c,X,Y,37*opacity,.29,ink);
      }
      c.restore();
    },{...front,...world(363,360),res:.82});
  }
  add('cross','十字斩 · 唯一交点',292,326,1020,740,1,(c,f,p,n)=>{
    if(f<2)return;
    const k=(1-p)**2;
    glow(c,0,0,366,'#0e2fff',k*.7,.81);
    for(const a of [-.674,.674]){
      c.save();c.rotate(a);
      glow(c,0,0,368,'#5bcfff',k*.71,.11);
      dart(c,0,0,0,419*k,10*k,'#edffff',401*k);c.restore();
    }
    pulse(c,n-clash,15,.66,159,'#5085ff');
    glow(c,0,0,482,'#d4f8ff',1.1*k,.04);
    glow(c,0,0,88,'#ffffff',k*1.12);
  },{...front,...world(363,360),res:.78});
  add('glass','十字斩 · 冰蓝碎片',294,344,1040,766,1,(c,f,p)=>{
    for(let i=0;i<75;i++){
      const u=clamp((f-seed(6*i)*5)/(22+seed(8*i+4)*29));if(!u||u>=1)continue;
      const a=(i%2?.67:-.67)+(i%3?PI:0)+(seed(i+8)-.5)*1.14;
      const r=(.21+seed(i+31)*.7)*465*(1-(1-u)**3);
      const x=r*cos(a),y=r*sin(a)+133*u*u;
      c.save();c.translate(x,y);c.rotate(a+u*(i%2?3:-4));c.globalAlpha=(1-u)**.86;
      const s=3+12*seed(i+506);c.scale(s,s);
      poly(c,i%2?'#1985ff':'#8eaeff',[-1,0],[.4,-.3],[1.34,0],[.74,.3]);
      poly(c,'#e0fdff',[-1,0],[.4,-.3],[1.34,0]);
      c.restore();
    }
    sparks(c,f,91,390);
  },{...front,...world(363,360),res:.72});
  add('seal','收势 · 合鞘余星',332,357,280,220,1,(c,f,p)=>{
    const k=ease(f/7)*(1-ease((f-7)/15));star(c,0,0,48*k,f*.062,'#37baff');glow(c,0,0,139,'#60e8ff',k,.039);
  },{...front,...foot,anchor:'sheath'});
}


function audio(){
  sound({directory:__dirname,scene,score:({cue,clip})=>{
    clip('06-Descend',0,1.08,71,({hit,air,ring})=>{
      air(0,.31,.26,2840,127,.86,.41);hit(8/hz,.47,.27,1.0);
      air(.244,.38,p=>.53-p,2976,122,.97,.43);
      for(const [i,f] of [117,129].entries()){
        const at=t(f);hit(at,.30,-.25,.91);ring(at,.39,-.14,771+199*i,.21);
      }
    });
    cue('072',141-first,48);
    clip('07-Shift',145-first,1.22,64,({hit,air,ring})=>{
      air(.032,.41,p=>.8-1.6*p,1582,257,.98,.45);
      ring(.107,.29,.42,1492,.127);
      punches.slice(2).forEach((f,i)=>{
        const at=(f-145)/hz;air(at-.046,.146,-.17,3573+i*170,211,1.02,.29);
        hit(at,.206,-.18,i===5?1.21:.76);ring(at,.33,(i-3)*.12,1172+i*43,.079);
      });
    });
    cue('062',204-first,54);
    clip('08-Volley',209-first,1.27,69,({hit,air,ring})=>{
      for(let j=0;j<4;j++)ring(.045+j*.055,.405,j%2?.55:-.55,[987,1245,1480,1975][j],.15);
      pins.forEach((f,j)=>{
        const at=(f-209)/hz;air(at-.115,.19,.1,4100,785,.69,.51);
        hit(at,.123,0,.74);ring(at,.27,.1,2077-j*128,.13);
      });
    });
    cue('011',256-first,58);
    clip('09-Mirror',267-first,1.52,85,({air,hit,ring,random})=>{
      for(const s of [-1,1]){
        air(.03,.58,p=>s*(1-p),690,2421,.56,.61);
        air(.31,.28,p=>s*(.68-p),3680,340,1.09,.49);
        ring(.119,.46,.59*s,1250+49*s,.11);
      }
      hit(.45,.8,0,1.8);hit(.488,.57,.09,.95);
      air(.45,.73,.11,1935,175,.99,.025);ring(.453,.81,0,674,.225);
      for(let i=0;i<38;i++)ring(.47+.52*(i/38)**2,.33,random()*.88,1744+773*random(),.028);
      hit(71/hz,.261,.62,.75);ring(72/hz,.29,-.54,1959,.24);
    });
  }});
}
module.exports={shade,pulse,ellipse,smoke};
if(require.main===module)(async()=>{
  if(process.argv.includes('--audio-only')){
    Object.assign(scene,require('./Follow.vfx.json'),{audioCues:[]});
  }else{
    await render(__dirname,keys,poses);
    if(process.argv.includes('--poses-only'))return;
    backdrop();reactions();cuts();barrage();finish();
  }
  audio();
  fs.writeFileSync(file('Follow.vfx.json'),JSON.stringify(scene,null,2)+'\n');
})().catch(e=>{console.error(e);process.exitCode=1});
