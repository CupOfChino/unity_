// 纳米影刀与后四招保持独立，连演仅在启动时合成，不重复保存上一招的位图。
const first=90, end=360, hz=60, join=first/hz;
const seconds=f=>f/hz;
function compose(nano,tail){
  const full={...nano,name:'刀忍 · 纳米影刀至影分身十字斩',duration:end/hz};
  const extend=(a,b)=>[...a.filter(k=>k.at<join),...b.map(k=>({...k,at:k.at+join}))];
  full.steps=extend(nano.steps,tail.steps);
  full.targetSteps=extend(nano.targetSteps,tail.targetSteps);
  full.hits=nano.hits.concat(tail.hits.map(t=>t+join));
  full.actors={...nano.actors,left:{...nano.actors.left,
    cues:extend(nano.actors.left.cues,[{at:0,action:tail.actors.left.action},...tail.actors.left.cues])}};
  full.stage={...nano.stage,camera:{enabled:true,keys:extend(nano.stage.camera.keys,tail.stage.camera.keys)}};
  full.audioCues=extend(nano.audioCues,tail.audioCues);
  const base=nano.layers.map(l=>{
    if(l.asset==='import-nano-roofs')return {...l,duration:full.duration};
    if(l.asset==='import-nano-target')return {...l,duration:join-.00001};
    return l;
  });
  const extra=tail.layers.filter(l=>l.asset!=='import-nano-roofs').map(l=>({...l,start:l.start+join}));
  // 保留首招碎光的自然衰减，避免切分镜时消失。
  full.layers=[...base,...extra];
  full.imported=[...nano.imported,...tail.imported.filter(l=>l.id!=='import-nano-roofs')];
  if(full.layers.length>96 || full.imported.length!==new Set(full.imported.map(a=>a.id)).size)throw Error('请检查图层上限和素材编号');
  return full;
}
module.exports={first,end,hz,seconds,compose};
