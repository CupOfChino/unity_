// 在 VFX 文件夹运行 node Encore/render.cjs Basics。直接调用人解的分镜、运镜和切屏绘制。
// Node 20+、@napi-rs/canvas、ffmpeg。输出 800 × 480，和人解的原生画布一致。
const fs=require('node:fs'),path=require('node:path'),{pathToFileURL}=require('node:url');
const {execFileSync,spawn}=require('node:child_process'),{once}=require('node:events'),assert=require('node:assert/strict');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const home=path.resolve(__dirname,'..'),local=(...p)=>path.join(home,...p);
const {get,modelGroups}=require('./scenes.cjs');
const {anchors,root}=require('../start.cjs');
const ff=process.env.FFMPEG||'ffmpeg';
async function retry(fn){
  for(let i=0;;i++){
    try{return fn()}
    catch(e){
      if(i>=16||!['EBUSY','EPERM','EACCES','UNKNOWN'].includes(e.code))throw e;
      await new Promise(resolve=>setTimeout(resolve,350));
    }
  }
}
const call=(args,o={})=>execFileSync(ff,['-v','error',...args],{windowsHide:true,maxBuffer:8*1024*1024,...o});
const presets={
  Basics:['Encore/Basics',[23,46,69,106,146,185,202,221,272,301,380,406]],
  Yo:['Encore/Yo',[4,13,18,32,54,79,85,94]],
  Ten:['Encore/Ten',[87,110,138,190,202,318,377,391,411,469,494,580]],
  Storm:['Encore/Storm',[14,68,84,91,98,117,134,151]],
  Nine:['Sever/Nine',[26,114,163,239,335,377,462,552]],
  Eight:['Chain/Chain',[26,85,110,155,202,244,320,376]],
  Motion:['Chain/Motion',[26,85,110,155,202,244,320,376]],
  Follow:['Encore/Freeze',[7,26,31,44,50,52,55,61]]
};
async function renderer(name){
  const tool=s=>import(pathToFileURL(path.join(root,'tools/vfx-editor',s+'.mjs')));
  const {actorFrame,drawScene}=await tool('scene');
  const {visibleSpriteRows,frameAt}=await tool('animation');
  const project=get(name),assets=new Map(project.imported.map(a=>[a.id,a]));
  const idle=local('../Parts/Silver/PNG/Idle.png'),m={frames:[idle],loop:true,feet:{},clips:{}};
  const pic=await loadImage(idle),tmp=createCanvas(pic.width,pic.height).getContext('2d');
  tmp.drawImage(pic,0,0);
  const rows=visibleSpriteRows(tmp.getImageData(0,0,pic.width,pic.height).data,pic.width,pic.height);
  const {anchorTopLeftPx:[x,y]}=require('../../Parts/Silver/PNG/Pivots.json').find(p=>p.file==='Idle.png');
  m.feet[idle]={x,y};const scale=184/(y-rows.top);
  const groups=modelGroups();assets.set(project.model,m);
  for(const [dir,dict] of Object.entries(groups))for(const [action,list] of Object.entries(dict)){
    const folder=dir==='Fast'?(action==='fast_nano'?'Nano':'Chain'):dir;
    m.clips[action]={frames:list.map(({pose,meta})=>{
      const file=local(folder,'Clips',meta.file);
      m.feet[file]=anchors(pose,meta);return file;
    }),times:list.map(k=>k.hold/60),loop:false};
  }
  const finish=require('./scenes.cjs').groups.yo_finish;
  m.clips.yo_finish={frames:finish.map(k=>local(k.pose.id.startsWith('Rift')?'Sever':'Encore','Clips',k.meta.file)),
    times:finish.map(k=>k.hold/60),loop:false};
  const canvas=createCanvas(800,480);canvas.ownerDocument={createElement:()=>createCanvas(800,480)};
  const ctx=canvas.getContext('2d'),images=new Map([[idle,pic]]);
  function layoutActor(model,actor,feet,t,elapsed,flip){
    if(!model)return;
    const url=actorFrame(model,actor,t,elapsed),p=model.feet[url],img=images.get(url);
    if(!p)return;
    const sign=(flip??actor.flip)?-1:1,points={};
    for(const k of ['eye','sheath','gun'])if(p[k])points[k]={x:feet.x+(p[k].x-p.x)*scale*sign,y:feet.y+(p[k].y-p.y)*scale};
    return {img,points,sign,x:-p.x*scale,y:-p.y*scale,w:img.width*scale,h:img.height*scale};
  }
  function drawActor(c,model,actor,feet,t,elapsed,a){
    if(!a)return;
    c.save();c.translate(feet.x,feet.y);c.scale(a.sign,1);c.imageSmoothingEnabled=true;
    c.drawImage(a.img,a.x,a.y,a.w,a.h);c.restore();
  }
  async function frame(n){
    const t=(n+.000001)/60;
    const need=new Set([idle,actorFrame(m,project.actors.left,t,t)]);
    for(const l of project.layers){
      if(t+1e-5<l.start||t>l.start+l.duration+.0001)continue;
      need.add(frameAt(assets.get(l.asset),Math.max(0,(t-l.start)*(l.playbackRate??1))));
    }
    for(const k of images.keys())if(!need.has(k))images.delete(k);
    await Promise.all([...need].filter(k=>k&&!images.has(k)).map(async k=>images.set(k,await loadImage(k))));
    drawScene(ctx,project,t,t,{assetFor:id=>assets.get(id),imageFor:id=>images.get(id),layoutActor,drawActor});
    return canvas;
  }
  return {frame,project};
}
function mix(project,len,slow=false,noVoices=slow){
  const data=new Float32Array(1470*len),paths=new Map();
  for(const folder of ['Nano','Chain','Finale','Sever','Encore']){
    for(const f of fs.readdirSync(local(folder,'Audio')).filter(f=>f.endsWith('.wav'))){
      paths.set(require('node:crypto').createHash('sha256').update('角色音效 / '+f).digest('hex').slice(0,20),local(folder,'Audio',f));
    }
  }
  for(const cue of project.audioCues){
    const wav=paths.get(cue.sound);assert.ok(wav,'缺少声音 '+cue.sound);
    if(noVoices&&/^\d+\.wav$/i.test(path.basename(wav)))continue;
    const factor=slow?2:1;
    const pcm=call(['-i',wav,'-af','atempo='+Math.max(.5,cue.speed/factor),'-ar','44100','-ac','2','-f','f32le','pipe:1']);
    for(let j=0,x=Math.round(cue.at*factor*44100)*2;j<pcm.length/4&&x+j<data.length;j++)
      data[x+j]+=pcm.readFloatLE(j*4)*(cue.volume/100);
  }
  const out=Buffer.alloc(data.length*2);
  data.forEach((v,i)=>out.writeInt16LE(Math.round(30800*Math.tanh(1.43*v)),i*2));
  return out;
}
// 短片从十字斩喊招中间开始，单独听双侧刀声，进出点各做一次短淡化。
function stormAudio(project){
  const pcm=mix(project,320,false,true).subarray(164*2940);
  const count=pcm.length/4;
  for(let i=0;i<count;i++){
    const gain=Math.min(1,i/1323,(count-1-i)/2205);
    if(gain===1)continue;
    for(const pos of [4*i,4*i+2])pcm.writeInt16LE(Math.round(pcm.readInt16LE(pos)*gain),pos);
  }
  return pcm;
}
// 仅在教学短片上标记输入。原分镜不叠 UI，按每对刀光的第一刀提示按 J。
function stormKeys(c,n){
  const ctx=c.getContext('2d'),keys=[229,242,254,264,274];
  const pairs=keys.filter(k=>k<=n).length;
  const holding=n>=274&&n<291,release=n>=291;
  const tag=n<186?'神秘之矢':n<229?'影分身十字斩':release?'精准松刀':'岚刀一直切';
  const prompt=n<186?'J + L':n<229?'K + L':release?'松开 J':holding?'按住 J':'连续点按';
  ctx.save();ctx.translate(400,443);
  ctx.fillStyle='#030d22df';ctx.beginPath();ctx.roundRect(-325,-28,650,58,13);ctx.fill();
  ctx.textBaseline='middle';ctx.textAlign='center';ctx.font='bold 22px "Microsoft YaHei"';
  ctx.fillStyle='#e3f7ff';ctx.fillText(tag,-224,-1);
  ctx.fillStyle=holding?'#ffdf8a':'#82dfff';ctx.fillText(prompt,229,-1);
  for(let i=0;i<5;i++){
    const x=-109+i*56,active=n>=keys[i]&&(i===4?holding:n<keys[i]+5);
    ctx.fillStyle=active?(holding?'#ffdf8a':'#a6f8ff'):i<pairs?'#15589c':'#192841';
    ctx.beginPath();ctx.roundRect(x-21,-20,42,40,7);ctx.fill();
    ctx.fillStyle=active?'#062040':i<pairs?'#e8fcff':'#7087aa';
    ctx.font='bold 24px Arial';ctx.fillText('J',x,0);
  }
  ctx.restore();
  return c;
}
async function run(name,review){
  const lesson=name==='Storm',offset=lesson?164:0;
  const {project,frame:raw}=await renderer(lesson?'Ten':name),[file,stamps]=presets[name],out=local(file);
  const frame=async n=>lesson?stormKeys(await raw(n+offset),n+offset):raw(n);
  const N=lesson?156:Math.round(project.duration*60),list=review?review.split(',').map(Number):stamps;
  const w=review?320:480,h=w*.6,cols=review?4:2;
  const sheet=createCanvas(w*cols,(h+23)*Math.ceil(list.length/cols)),g=sheet.getContext('2d');
  g.fillStyle='#091429';g.fillRect(0,0,sheet.width,sheet.height);
  function tile(c,n){
    const i=list.indexOf(n);if(i<0)return;
    const x=i%cols*w,y=Math.floor(i/cols)*(h+23);
    g.drawImage(c,x,y,w,h);g.fillStyle='#9ae2ff';g.font='14px Consolas';
    g.fillText('#'+String(n).padStart(3,'0')+'    '+(n/60).toFixed(2)+' s',x+10,y+h+16);
  }
  if(review){for(const n of list)tile(await frame(n),n);console.log(sheet.toBuffer('image/jpeg',84).toString('base64'));return}
  const audio=out+'.'+process.pid+'.s16',tmp=out+'.'+process.pid+'.mp4';
  const isEight=name==='Eight',gif=['Basics','Yo','Motion','Eight','Follow','Storm'].includes(name);
  try{
    const pcm=lesson?stormAudio(project):mix(project,N);
    fs.writeFileSync(audio,isEight?Buffer.concat([pcm,mix(project,N*2,true)]):pcm,{flag:'wx'});
    const filters=isEight?['-filter_complex','[0:v]split[a][b];[a]setpts=PTS-STARTPTS[c];[b]setpts=2*(PTS-STARTPTS),tpad=stop_mode=clone:stop_duration=0.05,fps=60,trim=end_frame=864[d];[c][d]concat=n=2:v=1:a=0,fps=60[v]','-map','[v]','-map','1:a']:[];
    const fd=fs.openSync(tmp,'wx+');
    const proc=spawn(ff,['-v','error','-f','rawvideo','-pix_fmt','rgba','-s','800x480','-r','60','-i','pipe:0',
      '-f','s16le','-ar','44100','-ac','2','-i',audio,...filters,'-c:v','libx264','-preset','veryfast','-threads','4','-crf','15',
      '-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-f','mp4','-fd','1','fd:'],{stdio:['pipe',fd,'inherit'],windowsHide:true});
    fs.closeSync(fd);
    const done=once(proc,'close');
    try{
      for(let i=0;i<N;i++){
        const canvas=await frame(i);tile(canvas,i);
        if(!proc.stdin.write(Buffer.from(canvas.data())))await once(proc.stdin,'drain');
      }
    }finally{proc.stdin.end()}
    assert.equal((await done)[0],0);
    const report=call(['-xerror','-i',tmp,'-progress','pipe:1','-f','null','-']).toString();
    assert.equal(Number([...report.matchAll(/frame=(\d+)/g)].at(-1)[1]),N*(isEight?3:1));
    const blink=name==='Basics';
    if(name==='Ten'){
      // 短预览均直接从同一部成片截取，便于逐段检查起落和受击衔接。
      for(const [file,from,seconds] of [['Relay',1.23,2.42],['Finish',5.94,2.92]]){
        fs.writeFileSync(local('Encore/'+file+'.gif'),call(['-i',tmp,'-ss',String(from),'-t',String(seconds),
          '-vf','fps=24,scale=500:300:flags=lanczos,split[x][y];[x]palettegen=stats_mode=diff[p];[y][p]paletteuse=dither=bayer:bayer_scale=3',
          '-loop','0','-f','gif','pipe:1'],{maxBuffer:18*1024*1024}));
      }
    }
    if(gif)fs.writeFileSync(blink?local('Encore/Blink.gif'):out+'.gif',call(['-i',tmp,'-ss',blink?'4.10':'0','-t',String(N/60),'-vf','fps=30,scale=600:360:flags=lanczos,split[x][y];[x]palettegen=stats_mode=diff[p];[y][p]paletteuse=dither=bayer:bayer_scale=3','-loop','0','-f','gif','pipe:1'],{maxBuffer:48*1024*1024}));
    if(name!=='Motion'){
      await retry(()=>fs.renameSync(tmp,out+'.mp4'));
      fs.writeFileSync(name==='Eight'?local('Chain/Beats.png'):out+'-Beats.png',sheet.toBuffer('image/png'));
    }
    console.log(name,N,project.layers.length,project.audioCues.length,'OK');
  }finally{for(const f of [tmp,audio])if(fs.existsSync(f))await retry(()=>fs.unlinkSync(f))}
}
if(require.main===module)run(process.argv[2],process.argv[3]).catch(e=>{console.error(e);process.exitCode=1});
module.exports={renderer,mix,retry,presets,stormAudio};
