// 给八招的落地站姿接上第九招，保留八招与单招各自的独立分镜。
function connect(chain,fin){
  const t=chain.duration,at=k=>({...k,at:t+k.at});
  const append=(a,b)=>[...a.filter(x=>x.at<t),...b.map(at)];
  const fracture={...fin.stage.fracture};
  for(const k of ['start','peak','end'])fracture[k]+=t;
  const out={...chain,name:'刀忍 · 科目一 · 九招连演',duration:t+fin.duration,
    steps:append(chain.steps,fin.steps),targetSteps:append(chain.targetSteps,fin.targetSteps),
    hits:[...chain.hits,...fin.hits.map(h=>h+t)],audioCues:[...chain.audioCues,...fin.audioCues.map(at)],
    actors:{...chain.actors,left:{...chain.actors.left,cues:[...chain.actors.left.cues,{at:t,action:fin.actors.left.action}]}},
    stage:{...chain.stage,fracture,camera:{enabled:true,keys:append(chain.stage.camera.keys,fin.stage.camera.keys)}},
    layers:chain.layers.map(l=>l.start+l.duration>=t?{...l,duration:t-l.start-.00001}:l),
    imported:[...chain.imported]};
  const clear=fin.imported.find(x=>x.id==='import-rift-gaze').frames[0];
  const seen=new Set(chain.imported.map(a=>a.id));
  for(const l of fin.layers){
    const asset=fin.imported.find(x=>x.id===l.asset);
    // 编辑器把图层开始时刻限在 8 秒。更晚的层在第 8 秒开始播放透明首帧。
    const delay=Math.max(0,t+l.start-8);
    if(!seen.has(l.asset)){
      out.imported.push(delay?{...asset,frames:[clear,...asset.frames],times:[delay,...asset.times]}:asset);
      seen.add(l.asset);
    }else if(l.asset!=='import-nano-roofs')throw Error('素材名重复 '+l.asset);
    out.layers.push({...l,start:Math.min(8,t+l.start),duration:l.duration+delay});
  }
  // 连续数张像素相同的画面只存一次，保持总播放时长，给另存预留空间。
  out.imported=out.imported.map(asset=>{
    const frames=[],times=[];
    asset.frames.forEach((frame,i)=>{
      const dt=asset.times[i];
      if(frames.at(-1)===frame)times[times.length-1]+=dt;
      else {frames.push(frame);times.push(dt)}
    });
    return {...asset,frames,times};
  });
  if(out.layers.length>96||out.imported.some(a=>a.frames.length>96))throw Error('九招工程超过图层或帧限制');
  return out;
}
module.exports={connect};
