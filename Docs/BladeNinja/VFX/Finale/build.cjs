// 继承五招十字斩的定势。所有动画轨按 60 Hz 排列，数值是八招连演的绝对帧。
const fs=require('node:fs'),path=require('node:path');
const {PI,min,max,sin,cos,exp,abs,pow,sqrt}=Math,tau=PI*2,rad=PI/180;
const {track,sound,glow,disc,line,poly,dart,star,ribbon,sparks,seed,grad,rgb,ease,mix,clamp,puppet}=require('../Nano/build.cjs');
const {shade,pulse,ellipse,smoke}=require('../Chain/build.cjs');
const {join,end,hz,sec}=require('./edit.cjs');
const nano=require('../Nano/Nano.vfx.json');
const ground=493,t=f=>sec(f-join);
const flurry=[232,239,245,251,257,262,267,272,277,282],release=293,upper=318,fall=366,crash=377;
const cues=[['tempest',220,301],['ascend',301,344],['eclipse',344,421]];
const pos=(rows,isActor=false)=>rows.map(([f,x,y,snap])=>({at:t(f),x:x-(isActor?565:265),y:(isActor?342:237)-y,...(isActor?{face:-1,reach:0}:{}),...(snap?{snap:true}:{})}));
const scene={
 version:1,name:'刀忍 · 岚刀一直切至暗影魔刀',model:nano.model,rightModel:null,duration:t(end),
 actors:{left:{...nano.actors.left,action:'tempest',cues:[{action:'ascend',at:t(301)},{action:'eclipse',at:t(344)},{action:'idle',at:t(421)}]},right:nano.actors.right},
 steps:pos([[220,166,493],[225,147,493],[230,131,493],
  ...flurry.map((f,i)=>[f,(i%2?145:194)+i*2,493,1]),
  [285,186,493],[290,156,493],[293,236,493,1],[298,236,493],[302,230,493],
  [311,223,493],[316,231,493],[318,266,467,1],[323,266,467],[327,283,325],[332,302,225],[337,279,211],[341,293,209],
  [346,276,249],[352,229,258],[359,211,267],[364,216,275],[366,269,280,1],[370,269,280],
  [373,292,345],[377,328,493],[385,328,493],[396,300,493],[408,295,493],[421,288,493],[432,288,493]],true),
 targetSteps:pos([[220,363,353],[225,365,365],[231,366,387],
  ...flurry.flatMap((f,i)=>[[f,377+(i%2?7:-7),366-(i%3)*7,1],[f+2,377+(i%2?7:-7),366-(i%3)*7]]),
  [292,378,375],[293,404,341,1],[297,404,341],[303,418,327],[310,429,347],[317,427,382],
  [318,438,353,1],[323,438,353],[326,451,217],[330,466,128],[335,480,89],[342,493,91],[354,512,117],
  [365,526,163],[366,541,184,1],[370,541,184],[373,552,243],[377,578,407],[384,578,407],
  [389,594,346],[395,614,324],[400,631,343],[407,658,399],[411,668,379],[415,677,395],[420,686,392],[432,689,397]]),
 stage:{grid:false,background:'#09182e',camera:{enabled:true,keys:[
  [220,.826,35,-77],[227,.768,28,-59],[231,.775,28,-59],
  ...flurry.flatMap((f,i)=>[[f,.79+i*.003,29+(i%2?5:-5),-68-(i%3)*3],[f+2,.78+i*.003,30,-62]]),
  [289,.755,24,-53],[292,.762,24,-57],[293,.862,29,-101],[294,.87,16,-78],[296,.86,33,-96],[301,.78,25,-76],[307,.772,19,-68],
  [314,.802,28,-74],[317,.801,32,-79],[318,.863,35,-90],[320,.852,28,-77],[323,.848,30,-74],
  [326,.736,26,-6],[331,.716,15,31],[340,.736,13,50],[349,.764,7,48],[361,.755,3,37],[365,.745,1,35],
  [366,.808,-29,48],[368,.803,-23,37],[370,.799,-24,41],[374,.711,-33,1],
  [377,.826,-66,-109],[378,.82,-59,-78],[379,.814,-61,-98],[381,.803,-58,-80],[384,.794,-58,-93],
  [390,.764,-42,-63],[401,.743,-28,-50],[407,.75,-31,-62],[412,.74,-32,-49],[432,.728,-27,-36]
 ].map(([f,z,x,y])=>({at:t(f),zoom:z,x:400*(1-z)+x,y:240*(1-z)+y}))}},
 hits:[...flurry,release,upper,fall,crash].map(t),
 layers:[{...nano.layers[0],duration:t(end)}],imported:[nano.imported[0]],audioCues:[]
};
const front={behind:false},target={side:'right',y:0},foot={side:'left',anchor:'feet',y:0};
const world=(x,y)=>({x:x-400,y:276-y});
function add(id,name,a,b,w,h,step,draw,props={}){
  track(id,name,a-join,b-join,w,h,step,(c,f,p,n)=>draw(c,f,p,n+join),
    {scene,group:'last',res:.76,...props});
}
const {render,pose,closed,scab,sword,hand,draw}=require('../motion.cjs');
const slash=(f,lean,cx,cy,x,y,a,reach=1)=>pose(f,lean,cx,cy,
  scab(-37-Math.abs(cx)*.39,-15-Math.max(0,lean)*.35,lean*.29,.56),sword(x,y,a,reach));
const fist=(f,tilt,cx,cy,x,y,a,size,u,v,b)=>
  pose(f,tilt,cx,cy,closed(u,v,b,f===337?.36:.59),hand('punch',x,y,a,size));
// 一侧斩下时，另一侧举刀蓄力。留足两三帧看清每个极端姿势。
function strikes(other){
  return flurry.flatMap((f,i)=>{
    const j=Math.floor(i/2),up=(i%2===1)!==other;
    return up?[
      slash(f,-38-j*3,-14-j,-45,35-j*3,-87-j*3,-42-j*3,.9-.061*j),
      slash(f+3,-15,-5,-49,59,-83+j*2,-24,.98)
    ]:[
      slash(f,53+j*4,22+j*2,-39+j,79+j*2,-49+j*4,-3+j*3),
      slash(f+3,34,14,-36,64,-15,-5,.76)
    ];
  });
}
const poses=[
  slash(220,58,25,-35,81,-19,6),slash(223,23,9,-39,54,-31,-17),
  slash(228,-43,-19,-46,21,-94,-53,.76),slash(231,-17,-8,-43,46,-75,-36),
  ...strikes(false),
  slash(287,-46,-22,-46,6,-92,-56,.79),slash(291,-28,-13,-43,19,-68,-32,.89),
  slash(293,73,32,-32,93,-43,-6),draw(298,38,17,-35,-38,-13,-1,94),
  draw(301,14,7,-36,-33,-10,0,47),
  // 拳头向镜头送出。蓄力压在地面，挑中后先钉住拳，再让身体追上。
  fist(305,-13,-6,-40,44,-20,-8,1.02,-37,-13,-6),
  fist(310,34,12,-31,30,-7,-33,1.13,-39,-23,15),
  fist(316,62,22,-24,32,-6,-61,1.24,-46,-41,26),
  fist(317,46,21,-31,57,-22,-38,1.36,-49,-42,34),
  fist(318,-31,-11,-46,70,-56,-13,1.74,-44,-13,28),
  fist(324,-43,-16,-47,59,-101,-14,1.61,-41,-4,16),
  fist(327,-49,-21,-50,51,-128,-7,1.46,-35,5,5),
  // 空中前翻。两拳绕胸口交替经过身体上方，再接反弓蓄力。
  fist(331,-6,-3,-50,60,-118,11,1.26,-45,-16,6),
  fist(334,50,13,-50,75,-64,53,1.11,-30,-47,57),
  fist(337,117,18,-47,46,-1,104,1.09,7,-96,111),
  fist(340,189,2,-42,-43,-3,179,1.02,53,-68,186),
  fist(342,245,-9,-44,-61,-65,233,1,33,-24,249),
  draw(344,287,-20,-49,-32,-22,-47,58),
  slash(348,-51,-19,-48,32,-69,-12,.85),
  slash(352,-42,-17,-51,25,-89,-41,.67),
  slash(355,-55,-23,-53,3,-94,-88,.35),
  slash(357,-69,-28,-54,-28,-95,-139,.56),
  slash(363,-74,-30,-53,-36,-90,-147,.68),
  slash(364,-42,-20,-52,13,-91,-91,.35),
  slash(365,2,2,-48,57,-76,-43,.69),
  slash(366,59,26,-39,89,-49,-3),slash(371,75,33,-35,91,-32,17),
  slash(374,89,36,-32,79,2,25,.92),
  slash(377,78,34,-27,87,-13,5),slash(385,68,27,-31,81,-9,3),
  slash(389,43,19,-41,64,-23,-9),slash(395,14,7,-43,51,-33,-20),
  draw(400,-11,-4,-41,-39,-13,-3,89),draw(406,-22,-10,-42,-42,-17,-5,64),
  draw(411,10,5,-37,-33,-10,-4,39),pose(414,5,2,-38,closed(-33,-9,-9))
];
const mirrored=[...poses.filter(p=>p.f<232),...strikes(true),...poses.filter(p=>p.f>=287)];

function after(c,f,p,n){
  let tilt=5,kick=.1,tint;
  if(n<232){tilt=12+22*ease((n-220)/10);kick=.86;tint='#16319070'}
  if(n>=232&&n<293){
    const i=flurry.findLastIndex(f=>f<=n),d=n-flurry[i];
    tilt=(i%2?1:-1)*(18-8*ease(d/6));kick=sin(1.2*i);
    tint=d<2?'#daf6ffdd':'#18368f87';
  }else if(n>=293&&n<318){
    tilt=26-34*ease((n-297)/20);kick=.7;tint=n<297?'#a6dcffee':null;
  }else if(n>=318&&n<366){
    tilt=24+31*ease((n-323)/12)-63*ease((n-335)/30);kick=.94;
    tint=n<323?'#dcffffed':n<332?'#1d66ef9a':null;
  }else if(n>=366){
    tilt=19+57*ease((n-370)/7)+297*ease((n-384)/23)-17*ease((n-408)/15);kick=1-.86*ease((n-384)/34);
    if(n<371||n>=377&&n<382)tint='#cef6ffef';
    else if(n<377)tint='#4882cb56';
    else if(n<389)tint='#0c1557be';
  }
  puppet(c,tilt,kick,tint);
}
function behind(){
  add('shade','暗场 · 三次聚光',220,end,1280,800,3,(c,f,p,n)=>{
    const k=(a,b,s)=>ease((n-a)/8)*(1-ease((n-b)/16))*s;
    c.fillStyle=rgb('#010420',k(219,293,.43)+k(308,324,.4)+k(347,378,.8));c.fillRect(-640,-400,1280,800);
  },{res:.0625});
  for(const side of ['left','right']){
    add(side,side==='left'?'地面 · 本体投影':'地面 · 木人投影',220,end,246,46,3,(c,f,p,n)=>{
      const a=side==='left'?318:316;
      const alpha=side==='left'&&n>=316&&n<379 ? 0 : .93-.7*ease((n-a)/10)*(1-ease((n-369)/9));
      glow(c,0,0,111,'#010511',alpha,.14);
    },{side,anchor:'feet',y:side==='left'?-151:-163,res:.35});
    scene.imported.at(-1).grounded=true;
  }
  add('other','岚刀 · 对侧分身交替挥刀',220,306,1190,775,1,(c,f,p,n)=>{
    const a=.77*(1-ease((n-290)/14));
    const i=flurry.findLastIndex(s=>s<=n);
    const x=i<0?116:n>=287?135-66*ease((n-290)/3):i%2?103-i*2:154-i*2;
    shade(c,n,x,203,a,true,1,mirrored);
  },{...world(451,290),res:.56});
  add('aura','岚刀 · 双侧气流',225,307,882,542,2,(c,f,p,n)=>{
    const k=ease(f/8)*(1-ease((n-291)/16));
    glow(c,0,0,408,'#1b39e8',k*.74,.6);
    for(let i=0;i<9;i++)ellipse(c,165+19*i,68+13*i,2.4*i+.1*f,2.2,2.6,i%2?'#08cfff':'#757fff',.42*k,cos(i*3)*.29);
  },{...world(377,363),res:.59});
  add('lift','升龙 · 起跳风压',316,350,590,640,1,(c,f,p)=>{
    const k=ease(f/5)*(1-ease((f-11)/20));
    glow(c,0,0,158,'#1f70ff',k,1.9);
    for(let i=0;i<44;i++){
      const x=seed(i)*440-220,y=((i*112-f*(12+i%5)+1470)%457)-228;
      dart(c,x,y,-PI/2,29+seed(i+74)*62,i%3?1.7:4.6,rgb(i%2?'#47caff':'#c2fbff',k*(1-abs(x)/235)),18);
    }
  },{...world(374,260),res:.67});
  add('void','暗影 · 收光',344,390,803,616,1,(c,f,p,n)=>{
    const k=ease(f/12)*(1-ease((n-366)/16));
    glow(c,0,0,288,'#2a26ed',k*.91);
    glow(c,0,0,233,'#010219',k*1.48);
    for(let j=0;j<3;j++)ellipse(c,235+j*13,222+j*8,f*.078+2.09*j,2.49,3,'#656bff',k);
  },{...world(396,167),res:.63});
  add('echo','暗影 · 半空留影',360,386,990,639,2,(c,f,p)=>{
    shade(c,363,-184,63,.65*sin(PI*p),false,1,poses);
  },{...world(402,210),res:.58});
  add('rock','暗影 · 地面裂光',377,419,882,314,2,(c,f,p)=>{
    glow(c,0,0,390,'#0f36ff',.97*(1-p),.19);
    c.save();c.scale(1,.29);c.globalAlpha=1-ease((p-.4)/.6);
    for(let i=0;i<13;i++){
      const a=seed(i)*tau,r=141+seed(i+15)*211,pts=[[0,0]];
      for(let j=1;j<=7;j++){
        const q=a+(seed(j+i*23)-.5)*.26;
        pts.push([cos(q)*j*r/7,sin(q)*j*r/7]);
      }
      line(c,'#2452ff',9,...pts);line(c,'#94efff',2.35,...pts);
    }
    c.restore();
  },{...world(578,493),res:.82});
  for(const [a,b,step] of [[220,317,2],[317,385,1],[385,432,2]])
    add('wood'+a,a===220?'木人 · 连斩定势':a===317?'木人 · 挑空与下砸':'木人 · 低弹',a,b-.0007,292,292,step,after,{...target,res:.87});
}


function tempest(){
  add('loop','岚刀 · 左右交替刀扇',227,304,844,705,1,(c,f,p,n)=>{
    for(const [i,stamp] of flurry.entries()){
      const age=n-stamp;if(age< -4||age>10)continue;
      const u=(age+4)/15,side=i%2?-1:1,k=sin(u*PI)**.76;
      c.save();c.scale(side,1);
      c.translate(-125,27);c.rotate(-.22+.34*sin(i*1.91));
      const a=-1.73+3.4*(1-(1-u)**2),len=2.81*k;
      for(let j=0;j<3;j++){
        const r=278-15*j;
        ellipse(c,r,r*.81,a-len,len,j===0?12:2.3,side===1?'#0dbaff':'#626aff',k*.97);
      }
      if(age>=0)ribbon(c,t=>[mix(-72,407,t),(i%2?-1:1)*(.33+.32*sin(i*2.7))*(t-.4)*372-37,0],
        4.7,side===1?'#33caff':'#726bff',1-ease(age/8));
      c.restore();
    }
  },{...world(377,348),...front,res:.71});
  add('tick','岚刀 · 刀口星芒',232,302,523,504,1,(c,f,p,n)=>{
    for(const [i,stamp] of flurry.entries()){
      const age=n-stamp;if(age<0||age>9)continue;
      c.save();c.translate(31*sin(i*4.2),39*cos(i*3));
      pulse(c,age,8,i*1.7,119+i%3*12,i%2?'#767aff':'#329cff');
      for(let j=0;j<9;j++){
        const a=i*.7+j*.675+.25*seed(j),r=32+age*(9+seed(i+j)*11);
        dart(c,r*cos(a),r*sin(a),a,38-age*4,1.7,rgb('#a1eaff',1-age/9),9);
      }
      c.restore();
    }
  },{...world(377,356),...front,res:.77});
  add('line','岚刀 · 拔刀横断',287,315,1086,419,1,(c,f,p,n)=>{
    const k=ease(f/6)*(1-ease((f-7)/17));
    c.rotate(-.12);
    glow(c,0,0,497,'#2567ff',k,.15);
    for(let i=0;i<2;i++){
      c.save();c.scale(i?-1:1,1);
      const x=-420+835*ease((f-1)/9);
      ribbon(c,u=>[mix(-453,x,u),-43*sin(PI*u)+16,0],11,i?'#4a8fff':'#24bcff',k);
      c.restore();
    }
    pulse(c,n-release,16,.28,164);
  },{...world(401,346),...front,res:.74});
}
function ascend(){
  add('focus','升龙 · 蓄拳',303,320,347,323,1,(c,f,p)=>{
    const k=sin(p*PI);glow(c,0,0,111,'#1564ff',k);
    for(let i=0;i<14;i++){
      const a=i*2.4+p,r=(1-p)*(73+seed(i)*67);
      dart(c,cos(a)*r,sin(a)*r,a,31*k,2.1*k,'#c2fbff',8);
    }
    star(c,0,0,k*49,p,'#5ddaff');
  },{...world(297,465),...front});
  add('dust','升龙 · 震地',317,351,660,279,2,(c,f)=>smoke(c,f,303,33),{...world(267,ground),...front});
  add('scoop','升龙 · 下挑弧',314,341,845,739,1,(c,f,p)=>{
    const a=1.27-3.62*(1-(1-p)**3.4),len=3.28*sin(p**.7*PI);
    c.save();c.translate(-45,3);
    for(let i=0;i<3;i++)ellipse(c,268-i*17,250-i*19,a+len,-len,i?2.6:15.7,'#168fff',1-p**1.9,-.2);
    c.restore();
  },{...world(275,259),...front,res:.77});
  add('rise','升龙 · 拳锋与双螺旋',316,352,565,750,1,(c,f,p,n)=>{
    const y=174-317*ease((n-319)/13);
    const k=ease(f/3)*(1-ease((f-14)/19));
    glow(c,8,y,145,'#059dff',k,.9);
    const dy=mix(208,-237,ease(f/17));
    for(let i=0;i<2;i++){
      ribbon(c,u=>[25+((i?-1:1)*sin(u*7.8+.18*f))*(53+79*u),mix(250,dy,u),0],i?5:8,'#0ecaff',k);
    }
    star(c,25,y,55*k,.16*f,'#c8ffff');
    pulse(c,n-upper,10,-.93,148);
  },{...front,...world(397,277),res:.8});
  add('launch','升龙 · 受击碎光',318,346,534,511,1,(c,f)=>{
    pulse(c,f,13,-1.14,157);sparks(c,f,53,212,true);
  },{...target,...front});
}
function slam(){
  add('glint','暗影 · 刃尖预兆',347,366,452,200,1,(c,f,p)=>{
    const k=sin(PI*p);glow(c,0,0,209,'#8169ff',k,.065);
    dart(c,0,0,0,208*k,k*1.5,'#abfaff',192*k);star(c,0,0,k*54,.13+f*.078,'#5847ff');
  },{...foot,anchor:'gun',...front});
  add('moon','魔刀 · 新月劈落',358,387,984,900,1,(c,f,p,n)=>{
    c.save();c.translate(-67,-21);
    const a=-2.04+3.98*(1-(1-p)**2.46),len=3.3*sin((p**.85)*PI);
    const k=ease(f/6)*(1-ease((f-11)/17));
    const crescent=(u,R)=>[R*cos(a-len*(1-u)),R*sin(a-len*(1-u))*.94,0];
    ribbon(c,u=>crescent(u,311),24,'#593fff',k);
    ribbon(c,u=>crescent(u,329),8,'#009eff',k);
    ribbon(c,u=>crescent(u,351),1.45,'#37d6ff',k);
    ribbon(c,u=>crescent(u,267),3,'#7871ff',k);
    const [x,y]=crescent(1,313);star(c,x,y,54*k,a,'#78caff');c.restore();
  },{...front,...world(303,234),res:.76});
  add('fall','魔刀 · 断空',364,385,603,826,1,(c,f,p,n)=>{
    const k=ease(f/3)*(1-ease((f-10)/10)),bottom=mix(-194,246,ease(f/13));
    c.save();c.rotate(-.215);
    glow(c,0,bottom,119,'#6954ff',k,1.21);
    for(let i=0;i<6;i++){
      const x=i?(i%2?-1:1)*(i*13):0;
      ribbon(c,u=>[x*(.35+.65*u),mix(-310,bottom,u),0],i?2:14,i?'#10baff':'#5953ff',k*.69);
    }
    c.restore();
    c.save();c.translate(-24,-98);pulse(c,n-fall,14,-.4,173,'#796dff');c.restore();
  },{...front,...world(552,282),res:.72});
  add('break','魔刀 · 着地环',375,411,1056,396,1,(c,f,p,n)=>{
    const u=clamp((f-2)/31);if(!u)return;
    const r=49+418*(1-(1-u)**3.55),k=(1-u)**1.5;
    ellipse(c,r,r*.155,-.14,3.45,12,'#138bff',k);
    ellipse(c,r,r*.155,PI-.09,3.34,5,'#6a65ff',k);
    ellipse(c,r*.96,r*.118,.63,3.1,2,'#5aeaff',k);
    glow(c,0,0,497,'#4099ff',k,.11);
  },{...world(563,488),...front,res:.68});
  add('shatter','魔刀 · 砸地爆发',377,422,927,671,1,(c,f,p)=>{
    c.save();c.translate(0,139);
    const k=1-ease(f/21);
    glow(c,0,0,347,'#304bff',.96*k,.66);
    for(let i=0;i<27;i++){
      const a=-.12-seed(i+299)*(PI-.24),r=(108+seed(i+87)*241);
      dart(c,0,0,a,r*(1-p),k*(i%4?6.4:18),rgb(i%2?'#4bc9ff':'#a5b3ff',k),4);
    }
    for(let i=0;i<79;i++){
      const a=-.09-seed(i+99)*(PI-.18),v=210+seed(i+201)*400;
      const x=v*p*cos(a),y=v*p*sin(a)+335*p*p;
      if(y>12)continue;
      const s=(1-p)*(.2+seed(i+135)*1.4);
      c.save();c.translate(x,y);c.rotate(i+p*7);c.scale(s,s);
      poly(c,i%3?'#152b58':'#56beff',[-12,2],[1,-6],[11,1],[4,6]);
      line(c,'#98faff',1.44,[-12,2],[1,-6],[11,1]);c.restore();
    }
    smoke(c,f,409,44);
    c.translate(0,-81);pulse(c,f,16,.18,192,'#525dff');
    c.restore();
  },{...world(578,343),...front,res:.7});
  add('seal','收鞘 · 最后一点星光',404,end,256,240,1,(c,f,p)=>{
    const k=ease(f/7)*(1-ease((f-7)/16));
    star(c,0,0,k*55,.29+.07*f,'#3bc9ff');glow(c,0,0,120,'#27deff',k,.04);
  },{...foot,anchor:'sheath',...front});
}


function score(){
  sound({directory:__dirname,scene,score:({cue,clip})=>{
    function shout(id,frame,speed){cue(id,frame-join,49);scene.audioCues.at(-1).speed=speed}
    shout('102',238,1.28);
    clip('10-Storm',7,1.53,64,({air,hit,ring})=>{
      for(const [i,stamp] of flurry.entries()){
        const s=(stamp-227)/hz;air(s-.054,.136,i%2?.59:-.5,3900-173*i,221,.98,.375);
        hit(s,.116,0,.65);ring(s,.19,i%2?.29:-.32,870+i*91,.093);
      }
      air(.966,.29,0,2430,226,1.17,.44);hit(66/hz,.36,0,1.15);ring(1.1,.33,.26,1408,.17);
    });
    shout('149',307,1.3);
    clip('11-Rising',87,.888,76,({air,part,hit,ring})=>{
      air(.01,.39,-.14,1058,282,.86,.43);hit(11/hz,.49,-.15,1.29);
      air(.14,.55,.14,206,3546,.95,.45);ring(.192,.64,.11,1166,.16);
      part(.168,.43,0,(t,p)=>.22*sin(tau*t*(106+401*t))*sin(PI*p)**1.8);
    });
    shout('153',360,1.2);
    clip('12-Descent',128,1.39,79,({hit,air,ring,random})=>{
      air(0,.39,.2,366,2700,.59,.63);ring(.19,.36,.3,2094,.119);
      hit(18/hz,.35,.11,1.08);air(.276,.34,.19,3600,109,.98,.56);
      hit(29/hz,.84,.14,1.71);hit(.53,.36,-.18,1.3);
      air(.49,.74,.17,1340,127,1.18,.04);
      for(let j=0;j<28;j++)ring(.509+random()*.031+(j/28)**2*.36,.41,.7*random(),1280+818*random(),.036);
      hit(59/hz,.22,.4,.52);ring(63/hz,.304,-.39,2033,.192);
    });
  }});
}
(async()=>{
  await render(__dirname,cues,poses);
  if(process.argv.includes('--poses-only'))return;
  behind();tempest();ascend();slam();score();
  fs.writeFileSync(path.join(__dirname,'Finale.vfx.json'),JSON.stringify(scene,null,2)+'\n');
})().catch(e=>{console.error(e);process.exitCode=1});
