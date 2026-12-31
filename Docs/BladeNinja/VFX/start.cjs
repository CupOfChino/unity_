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
const nano = process.argv.includes('--nano');
const chain = process.argv.includes('--chain');
const motion = process.argv.includes('--motion');
const follow = process.argv.includes('--follow');
const finale = process.argv.includes('--finale');
const five = process.argv.includes('--five');
const sever = process.argv.includes('--sever');
const nine = process.argv.includes('--full');
const jab = process.argv.includes('--jab');
const encore = jab?97121:process.argv.includes('--basics')?97118:process.argv.includes('--yo')?97119:
  process.argv.includes('--ten')?97120:0;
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
  const marks={x,y,eye:local(pose.chestX??0,pose.chestY??-38,pose.tilt,-7.7,-11.1)};
  for(const h of pose.items) {
    const s=h.size??1;
    const offset=(u,v=0)=>local(h.x,h.y,h.angle,(h.flip?-u:u)*s,v*s);
    if(['saya','carry'].includes(h.type))marks.sheath=offset(-17.7);
    if(h.type==='sheathed')marks.sheath=offset(20);
    // 借用编辑器已有的铳剑口槽位。未露刃的姿势不挂刀尖光。
    if(['blade','inward'].includes(h.type))marks.gun=offset(146.5*(h.reach??1),-4.1);
    if(h.type==='point')marks.gun=offset(21.6,-4.9);
  }
  return marks;
}

async function prepare(dir) {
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
  const nanoDir=path.join(__dirname,'Nano');
  if(jab){
    // 直接从游戏使用的姿势表临时烘焙，独立启动时不复制其他连演和音频。
    const {project,frames}=await require('./Encore/jab-preview.cjs')(dir);
    const SpriteDatas=frames.map(({pose,meta,hold})=>{
      fs.copyFileSync(path.join(dir,'Clips',meta.file),path.join(dir,model,meta.file),fs.constants.COPYFILE_EXCL);
      table[meta.file]=anchors(pose,meta);
      return {ShowCount:hold,AnimSprite:{Key:pose.id}};
    });
    animationList.push({Key:'jab',IntervalTime:1/60,IsLoop:false,SpriteDatas});
    skills[encore]=project.name;
    previews[encore]='Jab.vfx.json';
    write(previews[encore],project);
  }else if(fs.existsSync(path.join(nanoDir,'Nano.vfx.json'))){
    skills[97110]='纳米影刀';
    previews[97110]='Nano.vfx.json';
    const copy=(src,dst)=>fs.copyFileSync(path.join(nanoDir,src),path.join(dir,dst),fs.constants.COPYFILE_EXCL);
    copy('Nano.vfx.json',previews[97110]);
    const keys=require('./Nano/Clips/keys.json');
    const SpriteDatas=keys.map(({pose,meta,hold})=>{
      copy('Clips/'+meta.file,model+'/'+meta.file);
      table[meta.file]=anchors(pose,meta);
      return {ShowCount:hold,AnimSprite:{Key:pose.id}};
    });
    animationList.push({Key:'nano',IntervalTime:1/60,IsLoop:false,SpriteDatas});
    const audio=path.join(nanoDir,'Audio');
    if(fs.existsSync(audio)){
      fs.mkdirSync(path.join(dir,'resource/sound'),{recursive:true});
      for(const wav of fs.readdirSync(audio).filter(name=>name.endsWith('.wav')))
        copy('Audio/'+wav,'resource/sound/'+wav);
    }
  }else if(nano)throw Error('找不到 Nano/Nano.vfx.json。请同步整个 Nano 目录。');
  const tail=path.join(__dirname,'Chain');
  if(!jab && fs.existsSync(path.join(tail,'Follow.vfx.json')) && fs.existsSync(path.join(nanoDir,'Nano.vfx.json'))){
    const {compose}=require('./Chain/compose.cjs');
    const project=require('./Chain/Follow.vfx.json');
    const keys=require('./Chain/Clips/keys.json');
    for(const [action,frames] of Object.entries(keys)){
      const SpriteDatas=frames.map(({pose,meta,hold})=>{
        fs.copyFileSync(path.join(tail,'Clips',meta.file),path.join(dir,model,meta.file),fs.constants.COPYFILE_EXCL);
        table[meta.file]=anchors(pose,meta);
        return {ShowCount:hold,AnimSprite:{Key:pose.id}};
      });
      animationList.push({Key:action,IntervalTime:1/60,IsLoop:false,SpriteDatas});
    }
    for(const name of fs.readdirSync(path.join(tail,'Audio')).filter(n=>n.endsWith('.wav')))
      fs.copyFileSync(path.join(tail,'Audio',name),path.join(dir,'resource/sound',name),fs.constants.COPYFILE_EXCL);
    skills[97111]='五招连演 · 纳米影刀至十字斩';
    previews[97111]='Chain.vfx.json';
    write(previews[97111],compose(require('./Nano/Nano.vfx.json'),project));
    skills[97112]='后四招 · 回字斩至十字斩';
    previews[97112]='Follow.vfx.json';
    fs.copyFileSync(path.join(tail,previews[97112]),path.join(dir,previews[97112]),fs.constants.COPYFILE_EXCL);
    // 八招工程按各招的命中帧剪辑。动作复用已有 PNG，原单招与五招的时间轴保留。
    const last=path.join(__dirname,'Finale');
    if(fs.existsSync(path.join(last,'Finale.vfx.json'))){
      const {animations,remix,motionOnly}=require('./Finale/edit.cjs');
      const more=require('./Finale/Clips/keys.json');
      const fast=animations(require('./Nano/Clips/keys.json'),keys);
      for(const [action,frames] of Object.entries({...fast,...more})){
        const SpriteDatas=frames.map(({pose,meta,hold})=>{
          // 各段按自己的帧号命名，注册时隔离后段，避免同帧号指向不同手势。
          if(action.startsWith('fast_'))return {ShowCount:hold,AnimSprite:{Key:pose.id}};
          const key='Final'+pose.id;
          fs.copyFileSync(path.join(last,'Clips',meta.file),path.join(dir,model,key+'.png'),fs.constants.COPYFILE_EXCL);
          table[key+'.png']=anchors(pose,meta);
          return {ShowCount:hold,AnimSprite:{Key:key}};
        });
        animationList.push({Key:action,IntervalTime:1/60,IsLoop:false,SpriteDatas});
      }
      for(const name of fs.readdirSync(path.join(last,'Audio')).filter(n=>n.endsWith('.wav')))
        fs.copyFileSync(path.join(last,'Audio',name),path.join(dir,'resource/sound',name),fs.constants.COPYFILE_EXCL);
      skills[97113]='科目一 · 八招连演';
      previews[97113]='SubjectOne.vfx.json';
      const full=remix(require('./Nano/Nano.vfx.json'),project,require('./Finale/Finale.vfx.json'));
      write(previews[97113],full);
      skills[97114]='后三招 · 岚刀至暗影魔刀';
      previews[97114]='Finale.vfx.json';
      fs.copyFileSync(path.join(last,previews[97114]),path.join(dir,previews[97114]),fs.constants.COPYFILE_EXCL);
      skills[97115]='科目一 · 只看动作';
      previews[97115]='Motion.vfx.json';
      write(previews[97115],motionOnly(full));
      const endDir=path.join(__dirname,'Sever');
      if(fs.existsSync(path.join(endDir,'Sever.vfx.json'))){
        const ending=require('./Sever/Sever.vfx.json');
        const {rift}=require('./Sever/Clips/keys.json');
        const SpriteDatas=rift.map(({pose,meta,hold})=>{
          fs.copyFileSync(path.join(endDir,'Clips',meta.file),path.join(dir,model,meta.file),fs.constants.COPYFILE_EXCL);
          table[meta.file]=anchors(pose,meta);
          return {ShowCount:hold,AnimSprite:{Key:pose.id}};
        });
        animationList.push({Key:'rift',IntervalTime:1/60,IsLoop:false,SpriteDatas});
        for(const name of fs.readdirSync(path.join(endDir,'Audio')).filter(n=>n.endsWith('.wav')))
          fs.copyFileSync(path.join(endDir,'Audio',name),path.join(dir,'resource/sound',name),fs.constants.COPYFILE_EXCL);
        skills[97116]='十亿响刀落 · 全屏斩断空间';
        previews[97116]='Sever.vfx.json';
        fs.copyFileSync(path.join(endDir,previews[97116]),path.join(dir,previews[97116]),fs.constants.COPYFILE_EXCL);
        skills[97117]='科目一 · 九招连演';
        previews[97117]='Nine.vfx.json';
        write(previews[97117],require('./Sever/connect.cjs').connect(full,ending));
        const addon=path.join(__dirname,'Encore');
        if(fs.existsSync(path.join(addon,'Basics.vfx.json'))){
          const {groups,makeTen}=require('./Encore/scenes.cjs');
          for(const [action,frames] of Object.entries(groups)){
            const SpriteDatas=frames.map(({pose,meta,hold})=>{
              if(!table[meta.file]){
                fs.copyFileSync(path.join(addon,'Clips',meta.file),path.join(dir,model,meta.file),fs.constants.COPYFILE_EXCL);
                table[meta.file]=anchors(pose,meta);
              }
              return {ShowCount:hold,AnimSprite:{Key:pose.id}};
            });
            animationList.push({Key:action,IntervalTime:1/60,IsLoop:false,SpriteDatas});
          }
          for(const wav of fs.readdirSync(path.join(addon,'Audio')).filter(n=>n.endsWith('.wav')))
            fs.copyFileSync(path.join(addon,'Audio',wav),path.join(dir,'resource/sound',wav),fs.constants.COPYFILE_EXCL);
          for(const [id,title,file] of [[97118,'基础动作 · 三刀与幻影','Basics'],[97119,'悠悠球 · 三豆奖励','Yo']]){
            skills[id]=title;previews[id]=file+'.vfx.json';
            fs.copyFileSync(path.join(addon,previews[id]),path.join(dir,previews[id]),fs.constants.COPYFILE_EXCL);
          }
          skills[97120]='科目一 · 悠悠球接大招';previews[97120]='Ten.vfx.json';
          write(previews[97120],makeTen(full));
        }
      }else if(sever||nine)throw Error('请同步 Sever 目录后再运行。');
    }else if(chain||motion||finale||sever||nine)throw Error('请同步 Finale 目录后再运行。');
  }else if(chain||motion||follow||five||finale||sever||nine)throw Error('请同步 Nano 与 Chain 两个目录后再运行。');
  if(encore&&!previews[encore])throw Error('缺少补招工程，请同步完整的 VFX 文件夹。');
  write(model+'/pose-pivots.json',table);
  write('Assets/Resources/Config/Game/RoleModel/BladeNinja.txt',
    {Data:{value:{Speaker:label,AnimationList:animationList}}});
  write('author.json',{mod:'.',role:label,modelIds:{[label]:demo.model},scanLibrary:false,
    skills,previews,note:'刀忍视觉预览。请用「保存工程」下载分镜，不在临时工作区保存音轨。'});
}

async function start(){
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
  try { await prepare(dir); } finally{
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
    const url=line+'?skill='+(encore||(nine?'97117':sever?'97116':motion?'97115':chain?'97113':finale?'97114':five?'97111':follow?'97112':nano?'97110':'97100'));
    console.log(url);
    console.log('如果弹出「工程设置」，点「取消」即可继续制作视觉分镜。');
    if(encore||nano||chain||motion||follow||five||finale||sever||nine)console.log('请关闭「挂点」，首次点「保存检查图」预加载动作和刀光，等出现「打开分镜」后播放。');
    console.log('保持此窗口运行。「保存工程」下载 .vfx.json。退出时按 Ctrl+C。');
    if(!headless && process.platform==='win32'){
      spawn('rundll32.exe',['url.dll,FileProtocolHandler',url],{windowsHide:true,stdio:'ignore'})
        .on('error',()=>console.log('请在浏览器中打开上方地址。'));
    }
  });
}
module.exports={anchors,clips,root};
if(require.main===module)start().catch(e=>{console.error(e.message);process.exitCode=1});
