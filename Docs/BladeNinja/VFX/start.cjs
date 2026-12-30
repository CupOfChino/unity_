// 启动原版编辑器。只准备刀忍角色资料，不修改上游脚本和用户的作者配置。
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { createInterface } = require('node:readline');
const kit = require('../Parts/rig.js');
const pictures = path.resolve(__dirname, '../Parts/Silver/PNG');
const pivots = require('../Parts/Silver/PNG/Pivots.json');
const demo = require('./Ninja.vfx.json');
const label = '小银贴刀忍';
const clips = { Idle:'idle', Guard:'guard', Draw:'attack', Lift:'strike', Drop:'cast',
  Close:'sp_idle', Fists:'windup', Point:'shoot', Win:'battle_idle' };
const root = process.env.RENGEJIETI_ROOT || path.resolve(__dirname, '../../../../rengejieti');
const entry = path.resolve(root,'tools/vfx-editor/server.mjs');

function anchors(pose,meta) {
  const [x,y] = meta.anchorTopLeftPx, k = meta.pixelsPerStagePixel;
  function local(ax,ay,degrees,dx,dy) {
    const a=degrees*Math.PI/180, c=Math.cos(a), s=Math.sin(a);
    const point={x:Math.round(x+k*(ax+c*dx-s*dy)),y:Math.round(y+k*(ay+s*dx+c*dy))};
    if(point.x<0 || point.y<0 || point.x>=meta.width || point.y>=meta.height)
      throw Error('请核对挂点与 PNG 的对应关系 '+meta.file);
    return point;
  }
  const marks={x,y,eye:local(0,-38,pose.tilt,-7.7,-11.1)};
  for(const h of pose.items) {
    const offset=(u,v=0)=>local(h.x,h.y,h.angle,h.flip?-u:u,v);
    if(['saya','carry'].includes(h.type))marks.sheath=offset(-17.7);
    if(h.type==='sheathed')marks.sheath=offset(20);
    // 借用编辑器已有的铳剑口槽位。未露刃的姿势不挂刀尖光。
    if(['blade','inward'].includes(h.type))marks.gun=offset(146.5,-4.1);
    if(h.type==='point')marks.gun=offset(21.6,-4.9);
  }
  return marks;
}

function prepare(dir) {
  const write=(name,data)=>{
    const f=path.join(dir,name);
    fs.mkdirSync(path.dirname(f),{recursive:true});
    fs.writeFileSync(f,JSON.stringify(data,null,2)+'\n',{flag:'wx'});
  };
  const model='Assets/Resources/Texture/RoleModel/'+label;
  const table={referenceIdle:'Idle.png'}, animationList=[];
  const skills={97100:'九式挂点检查'}, previews={97100:'Ninja.vfx.json'};
  write(previews[97100],demo);
  fs.mkdirSync(path.join(dir,model),{recursive:true});
  for(const [index,pose] of kit.poses.entries()){
    const filename=pose.id+'.png', action=clips[pose.id];
    const meta=pivots.find(p=>p.file===filename);
    if(!meta || !action)throw Error('缺少姿势或锚点 '+pose.id);
    fs.copyFileSync(path.join(pictures,filename),path.join(dir,model,filename),fs.constants.COPYFILE_EXCL);
    table[filename]=anchors(pose,meta);
    animationList.push({Key:action,IntervalTime:1,IsLoop:true,
      SpriteDatas:[{ShowCount:1,AnimSprite:{Key:pose.id}}]});
    const id=97101+index;
    skills[id]=pose.name;
    previews[id]=pose.id+'.vfx.json';
    const still=structuredClone(demo);
    still.name='刀忍 · '+pose.name;
    still.duration=1;
    still.actors.left.action=action;
    still.actors.left.cues=[];
    still.layers=[];
    const px=184/(76*meta.pixelsPerStagePixel);
    const zoom=Math.min(1,720/(meta.width*px),407/(meta.height*px));
    const [ax,ay]=meta.anchorTopLeftPx;
    still.stage.camera.keys=[{at:0,zoom,x:400-zoom*(400+(meta.width/2-ax)*px),
      y:240-zoom*(369+(meta.height/2-ay)*px)}];
    write(previews[id],still);
  }
  write(model+'/pose-pivots.json',table);
  write('Assets/Resources/Config/Game/RoleModel/BladeNinja.txt',
    {Data:{value:{Speaker:label,AnimationList:animationList}}});
  write('author.json',{mod:'.',role:label,modelIds:{[label]:demo.model},scanLibrary:false,
    skills,previews,note:'刀忍视觉预览。请用「保存工程」下载分镜，不在临时工作区保存音轨。'});
}

function start(){
  if(Number(process.versions.node.split('.')[0])<20)throw Error('需要 Node.js 20 或更高版本。');
  if(!fs.existsSync(entry))throw Error('未找到 '+entry+'。请按 README 设置 RENGEJIETI_ROOT，确认人解仓库使用 master 分支。');
  const dir=fs.mkdtempSync(path.join(os.tmpdir(),'ProjectDuel-BladeNinja-'));
  const owned=[];
  function record(folder){
    for(const item of fs.readdirSync(folder,{withFileTypes:true})){
      const f=path.join(folder,item.name);
      if(item.isDirectory())record(f);
      else if(item.isFile())owned.push([f,fs.statSync(f).mtimeMs]);
    }
    owned.push([folder,null]);
  }
  try { prepare(dir); } finally{
    record(dir);
    process.once('exit',()=>{
      // 仅回收本次启动时生成且未修改的文件。保留编辑期间新增的文件。
      for(const [file,time] of owned){
        try{
          if(time===null)fs.rmdirSync(file);
          else if(fs.lstatSync(file).mtimeMs===time)fs.unlinkSync(file);
        }catch{}
      }
      if(fs.existsSync(dir))console.log('本次临时目录仍有内容，保留在 '+dir);
    });
  }
  const child=spawn(process.execPath,[entry,'--no-browser'],{cwd:path.resolve(root),windowsHide:true,
    env:{...process.env,VFX_PORT:'0',VFX_AUTHOR_CONFIG:path.join(dir,'author.json')},
    stdio:['ignore','pipe','inherit']});
  const stop=()=>{if(child.exitCode===null)child.kill()};
  process.once('SIGINT',stop);
  process.once('SIGTERM',stop);
  child.once('error',e=>{console.error(e.message);process.exitCode=1});
  child.once('close',code=>{if(code)process.exitCode=code});
  const headless=process.argv.includes('--no-browser');
  if(headless)process.stdin.on('data',d=>{if(String(d).trim()==='stop'){stop();process.stdin.pause()}});
  createInterface({input:child.stdout}).on('line',line=>{
    if(!/^http:\/\/127\.0\.0\.1:\d+\/$/.test(line)){console.log(line);return}
    const url=line+'?skill=97100';
    console.log(url);
    console.log('如果弹出「工程设置」，点「取消」即可继续制作视觉分镜。');
    console.log('保持此窗口运行。「保存工程」下载 .vfx.json。退出时按 Ctrl+C。');
    if(!headless && process.platform==='win32'){
      spawn('rundll32.exe',['url.dll,FileProtocolHandler',url],{windowsHide:true,stdio:'ignore'})
        .on('error',()=>console.log('请在浏览器中打开上方地址。'));
    }
  });
}
try{start()}catch(e){console.error(e.message);process.exitCode=1}
