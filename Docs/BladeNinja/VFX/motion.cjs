// 人解动作烘焙。胸口、持鞘手和出招手各有独立坐标，脚点保持在 (0,0)。
// 站立胸口在 (0,-38)，正角度向前扑。镜像在分身或编辑器中统一处理。
const fs=require('node:fs'),path=require('node:path');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const rig=require('../Parts/rig.js'),tex={},H=rig.hand;
const pose=(f,tilt,chestX,chestY,...items)=>({f,tilt,chestX,chestY,items});
const scab=(x,y,a,s=.7)=>H('saya',x,y,a,true,true,s);
const closed=(x=-32,y=-8,a=-7,s=.72)=>H('carry',x,y,a,true,true,s);
const sword=(x,y,a,reach=1)=>({...H('inward',x,y,a),reach});
const hand=(kind,x,y,a,size=1)=>({...H(kind,x,y,a,kind==='punch'),size});
// 半出鞘时，刀和鞘共用一条轴。
const draw=(f,tilt,x,y,u,v,a,d)=>pose(f,tilt,x,y,scab(u,v,a),
  H('partial',u+d*Math.cos(a*Math.PI/180),v+d*Math.sin(a*Math.PI/180),a+180));
async function render(directory,timing,sequence,prefix='Link'){
  const file=(...p)=>path.join(directory,'Clips',...p);
  for(const [id,p] of Object.entries(rig.files))tex[id]=await loadImage(path.resolve(__dirname,'../Parts',p));
  if(process.argv.includes('--fx-only'))return;
  const clips={},k=6,pad=12,ox=1470,oy=1632,w=3132,h=2784;
  fs.mkdirSync(file(),{recursive:true});
  const canvas=createCanvas(w,h),c=canvas.getContext('2d');
  for(const [name,start,end] of timing){
    const frames=sequence.filter(p=>p.f>=start&&p.f<end);
    if(frames[0]?.f!==start)throw Error('缺少首帧 '+name);
    clips[name]=frames.map((p,i)=>{
      const hold=(frames[i+1]?.f??end)-p.f;
      const pose={...p,id:prefix+String(p.f).padStart(3,'0')};
      if(hold<1)throw Error('帧号重复或逆序 '+pose.id);
      c.clearRect(0,0,w,h);
      c.save();c.translate(ox,oy);c.scale(k,k);rig.draw(c,tex,pose);c.restore();
      const rgba=c.getImageData(0,0,w,h).data;
      let l=ox,r=ox,u=oy,d=oy;
      for(let j=3;j<rgba.length;j+=4)if(rgba[j]){
        const n=j>>2,x=n%w,y=(n/w)|0;
        l=Math.min(l,x);r=Math.max(r,x);u=Math.min(u,y);d=Math.max(d,y);
      }
      if(Math.min(l,w-1-r,u,h-1-d)<pad)throw Error('姿势越界 '+pose.id);
      const width=r-l+2*pad+1,height=d-u+2*pad+1;
      const meta={file:pose.id+'.png',width,height,anchorTopLeftPx:[ox+pad-l,oy+pad-u],pixelsPerStagePixel:k};
      const img=createCanvas(width,height);
      img.getContext('2d').drawImage(canvas,pad-l,pad-u);
      fs.writeFileSync(file(meta.file),img.toBuffer('image/png'));
      return {pose,meta,hold};
    });
  }
  fs.writeFileSync(file('keys.json'),JSON.stringify(prefix==='Nano'?clips.nano:clips,null,2)+'\n');
}
module.exports={pose,draw,scab,sword,closed,hand,render,tex};
