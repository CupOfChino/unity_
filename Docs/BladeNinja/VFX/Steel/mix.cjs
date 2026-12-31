// 按各音效片段内的 60 Hz 命中帧对齐刀声峰值。钢声来自独立拟音，低频冲击单独控制。
const fs=require('node:fs'),path=require('node:path');
const samples=new Map();
for(const [key,[start,peak]] of Object.entries(require('./prepare.cjs'))){
  const wav=fs.readFileSync(path.join(__dirname,key+'.wav'));
  const data=Float32Array.from({length:(wav.length-44)/2},(_,i)=>wav.readInt16LE(44+2*i)/32768);
  samples.set(key,{data,offset:peak-start});
}
module.exports=function steel(name,beats,part,random){
  // 低频只随接触出现。保留相邻轻刀的空隙，砸地与断屏才展开低音尾部。
  function weight(f,gain=1,len=.19,pan=0){
    let a=0,b=0;
    const freq=len>.29?54:81;
    part(f/60,len,pan,(t,p)=>{
      const noise=random();
      a+=.21*(noise-a);b+=.044*(a-b);
      const body=Math.sin(2*Math.PI*(freq*t+.62*(1-Math.exp(-65*t))));
      return gain*(1-Math.exp(-t*700))*(.68*body*Math.exp(-6*p)+
        (2.6*b+.48*(a-b))*Math.exp(-4*p));
    });
  }
  function play(key,f,rate,gain,pan=0,tail=.35){
    const {data,offset}=samples.get(key),lead=offset/rate;
    const start=f/60-lead,skip=Math.max(0,-start);
    const length=Math.min(data.length/48000/rate,lead+tail)-skip;
    part(Math.max(0,start),length,pan,t=>{
      const x=(t+skip)*48000*rate,j=Math.floor(x);
      const value=data[j]+((data[j+1]||0)-data[j])*(x-j);
      const dt=t+skip-lead;
      return gain*value*(dt<=0?1:Math.exp(-2.4*dt/tail));
    });
  }
  // 先到的刀风向一侧掠过，刀口短响落在判定帧。回刀比正刀轻、亮。
  function cut(f,i,level=1,spread=.44,bright=.48){
    weight(f,level*.67,.16);
    const side=i%2?1:-1,rate=[.91,1.14,1.03,1.22,.94,1.08,.86,1.16,1,1.24][i%10];
    const x=side*spread;
    play(i%2?'right':'left',f-.7,rate,level*1.23,p=>x*(1.5-p),.105);
    play(i%3===0?'guard':'clash',f,rate*(i%2?1.06:.83),level*bright,x,.098);
    play('sweep',f+.32,rate*.68,level*.43,-x*.3,.108);
  }
  function strike(f,level=1,side=0,pitch=1){
    weight(f,level*1.07,.34);
    play('draw',f-.9,.85*pitch,1.18*level,p=>side+.49-p,.23);
    play('sweep',f,.59*pitch,.78*level,-side,.26);
    play('clash',f,.81*pitch,1.14*level,side,.42);
    play('lock',f+.82,1.18*pitch,.43*level,-side,.2);
  }
  switch(name){
    case '01-Rise':
      play('guard',4,.89,.78,.24);play('draw',15,.69,.76,.19);break;
    case '02-Draw': strike(9,1.22,-.22);break;
    case '03-Sheath': play('lock',3.7,.88,1.47,.21);break;
    case '04-Cuts': for(let i=0;i<6;i++)cut(3+i*4,i,i%2?.66:.91,.43,i%2?.28:.49);break;
    case '05-Break': weight(5,.73,.42);strike(4,1.14,-.18,.77);play('guard',8,.48,.58,.34);break;
    case '06-Descend':
      weight(8,.88,.31);play('sweep',8,.62,.64);cut(27,1,1.14);cut(39,0,.97);
      play('lock',52,1.02,1.6,.24);break;
    case '07-Shift':
      play('draw',11,.69,.79,p=>.8-1.5*p);
      beats.forEach((f,i)=>cut(f,i,[1,.74,.89,.66,.95,1.19][i],.34,i===5?.88:.37));break;
    case '08-Volley':
      beats.forEach((f,i)=>{
        const x=(i%3-1)*.36,r=[1.3,1.46,1.22,1.18,1.42,1.34,1.1][i];
        play(i%2?'right':'left',f-1.4,r,.57,x,.08);
        play('clash',f,r,i%3?.46:.98,x,.16);weight(f,i%3?.29:.64,.15,x);
      });break;
    case '09-Mirror':
      weight(27,1.24,.4);play('sweep',25,.64,1.14,p=>p-.76);play('draw',27,.88,1.28,p=>.76-p);
      play('clash',27,.81,1.17,-.22);play('lock',28,1.19,.86,.27);
      play('left',71,1.08,.38,.49);break;
    case '10-Storm':
      beats.forEach((f,i)=>cut(f,i,i%2?.93:1.13,.61,i%2?.86:.68));
      strike(66,1.32,0,1.16);break;
    case '11-Rising':
      weight(11,1.52,.38);play('sweep',10,.51,1.27,p=>p-.44);
      play('guard',11,.7,.95,.14);play('right',14,.84,.72);break;
    case '12-Descent':
      cut(18,1,1.12);strike(29,1.12,.12,.69);weight(30,1.06,.72);
      play('guard',32,.55,.79,-.3);break;
    case '13-Sight': case '22-QuickDraw': {
      const f=beats[0];
      play('guard',2,.82,.82,-.3,.17);strike(f,1.17);break;
    }
    case '14-Slices':
      beats.forEach((f,i)=>cut(f,i,i%3?.63:1.06,.63,i%3?.26:.72));break;
    case '15-Steel': play('draw',10,.56,.76,-.14);break;
    case '16-Lock': play('lock',.75,.91,1.64);play('guard',1.7,.61,.63);break;
    case '17-Shatter':
      strike(beats[0],1.19,0,.83);weight(beats[0]+1,1.23,.98);
      play('clash',16,.51,1.08,-.26);play('sweep',19,.38,.74,p=>p-.5);
      for(let i=0;i<18;i++){
        const t=beats[0]+2+41*(i/18)**2;
        play(i%2?'clash':'guard',t,1.23+random()*.55,.51-.024*i,random()*.91,.19);
      }
      break;
    case '18-Fumble':
      [10,30,82,97,107].forEach(f=>weight(f,1.13,.25,-.17));
      play('left',63,.6,1.02);play('clash',10,.88,1.3);play('guard',10.8,.78,.88);break;
    case '19-Flow0': case '19-Flow1': case '19-Flow2':
      beats.forEach((f,i)=>{
        cut(f,i,i===2?1.29:1.12);
        if(!name.endsWith('0'))play('guard',f+.43,1.21+i*.04,.72,.48,.14);
      });break;
    case '20-Twin': play('sweep',4,.78,1.3,p=>1.7*p-.87);play('guard',3,1.14,.68,-.6);break;
    case '21-Smile':
      play('left',6,.77,1.1,p=>p-.58);
      beats.forEach((f,i)=>{
        const x=i%2?.25:-.25;
        weight(f,i===5?1.02:.56,.18,x);
        play(i%2?'right':'left',f-.5,[1.12,1.24,1.29,1.19,1.34,.91][i],i===5?1.07:.84,p=>x*(1-2*p));
        play('guard',f,1.18-.05*i,i===5?.79:.39,x,.14);
      });break;
    default: throw Error('缺少刀声编排 '+name);
  }
};
