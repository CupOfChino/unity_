// 基础动作与悠悠球分镜可以独立打开。十招连演只在启动时合成。
const {remix,motionOnly,animations}=require('../Finale/edit.cjs');
const {connect}=require('../Sever/connect.cjs');
const extra=require('./Clips/keys.json');
const {rift}=require('../Sever/Clips/keys.json');
const yo=require('./Yo.vfx.json');
const sever=require('../Sever/Sever.vfx.json');
// 压鞘前 30 帧压到 10 帧，瞬闪以后的所有刀线仍按原速播放。
const quick=t=>t<=.5?t/3:t-20/60;
const frame=f=>Math.floor(60*quick(f/60)+1e-6);
const shortPose=rift.map(k=>({...k,hold:frame(k.pose.f+k.hold)-frame(k.pose.f)}));
const groups={...extra,yo_finish:[...extra.yo,...shortPose.filter(k=>k.hold>0)]};
function airFinish(){
  const a=require('./Air.json'),updated=new Map(a.imported.map(v=>[v.id,v]));
  const retime=list=>list.map(k=>({...k,at:quick(k.at)}));
  const fracture={...a.stage.fracture};
  for(const key of ['start','peak','end'])fracture[key]=quick(fracture[key]);
  const imported=sever.imported.map(v=>{
    const asset=updated.get(v.id)??v;
    const layer=a.layers.find(l=>l.asset===v.id);
    if(layer.start>=.5||layer.asset==='import-nano-roofs')return asset;
    let pos=layer.start;
    const times=asset.times.map(t=>{const start=pos;pos+=t;return quick(pos)-quick(start)});
    return {...asset,times};
  });
  return {...a,imported,duration:quick(a.duration),
    stage:{...a.stage,fracture,camera:{enabled:true,keys:retime(a.stage.camera.keys)}},
    steps:retime(a.steps),targetSteps:retime(a.targetSteps),audioCues:retime(a.audioCues),hits:a.hits.map(quick),
    layers:a.layers.map(l=>({...l,start:quick(l.start),duration:quick(l.start+l.duration)-quick(l.start)}))};
}
function makeTen(before){
  // 砸地后只保留撞地停顿，覆盖原来的第二次落地和收刀，还保留地面裂光与碎石。
  const begin=385/60;
  const hidden=new Set(['import-last-wood385','import-last-seal','import-chain-motes']);
  const shift=k=>({...k,at:k.at+begin});
  const merge=(a,b)=>[...a.filter(k=>k.at<begin),...b.map(shift)];
  const intro={...before,duration:begin+yo.duration,
    actors:{...before.actors,left:{...before.actors.left,cues:merge(before.actors.left.cues,[{at:0,action:'yo_finish'}])}},
    steps:merge(before.steps,yo.steps),targetSteps:merge(before.targetSteps,yo.targetSteps),
    stage:{...before.stage,camera:{enabled:true,keys:merge(before.stage.camera.keys,yo.stage.camera.keys)}},
    hits:[...before.hits,...yo.hits.map(t=>t+begin)],
    audioCues:merge(before.audioCues,yo.audioCues),
    imported:[...before.imported.filter(a=>!hidden.has(a.id)),...yo.imported.slice(1)],
    layers:[...before.layers.filter(l=>!hidden.has(l.asset)).map(l=>{
      if(l.asset==='import-nano-roofs')return {...l,duration:8};
      if(l.asset==='import-last-right')return {...l,duration:begin-l.start};
      return l;
    }),...yo.layers.map(l=>({...l,start:l.start+begin}))]};
  const out=connect(intro,airFinish());
  const backdrop=out.layers.splice(intro.layers.length,1)[0];
  if(backdrop.asset!=='import-nano-roofs')throw Error('请核对第十招的背景层');
  out.layers.unshift(backdrop);
  const end=out.layers.find(l=>l.asset==='import-rift-still');
  end.duration=intro.duration+quick(130/60)-end.start;
  end.name='完整路线 · 空中断面崩解时退场';
  out.actors.left.cues.pop();
  out.name='刀忍 · 砸地反弹、追身托空与十亿响刀落';
  return out;
}
function get(name){
  if(name==='Basics')return require('./Basics.vfx.json');
  if(name==='Yo')return yo;
  if(name==='Sever')return sever;
  if(name==='Follow')return require('../Chain/Follow.vfx.json');
  const eight=remix(require('../Nano/Nano.vfx.json'),get('Follow'),require('../Finale/Finale.vfx.json'));
  if(name==='Eight')return eight;
  if(name==='Motion')return motionOnly(eight);
  if(name==='Nine')return connect(eight,sever);
  if(name==='Ten')return makeTen(eight);
  throw Error(name);
}
function modelGroups(){
  const nano=require('../Nano/Clips/keys.json'),chain=require('../Chain/Clips/keys.json');
  return {Nano:{nano},Chain:chain,Finale:require('../Finale/Clips/keys.json'),Sever:{rift},
    Encore:extra,Fast:animations(nano,chain)};
}
module.exports={makeTen,get,groups,modelGroups};
