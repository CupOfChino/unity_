// 八招剪辑。按每秒 60 帧指定「新帧，原五招帧」。重复源帧压住打点，跳过中间摆手。
const {compose}=require('../Chain/compose.cjs');
const hz=60,join=220,end=432,sec=n=>n/hz;
const edit=[
  [0,0],[7,14],[12,23],[19,29],[21,32],[22,35],[23,36],[25,36],[28,41],[33,48],[39,56],[41,58],
  [43,60],[61,84],[64,85],[66,90],
  [69,96],[70,98],[73,99],[77,107],[78,110],[79,114],[81,117],[83,117],[86,124],[88,129],[90,130],[95,138],
  [100,145],[106,154],[107,157],[108,159],[110,159],[112,164],[128,189],[130,190],
  [137,204],[141,212],[146,220],[151,226],[174,259],[178,262],
  [186,270],[191,277],[197,285],[199,288],[200,291],[201,293],[202,294],[206,294],[209,295],[214,296],[220,298]
];
function sourceAt(frame){
  if(frame>join)return 298+Math.round(1.4*(frame-join));
  const i=edit.findIndex(pair=>pair[0]>=frame),[b,y]=edit[i];
  if(b===frame)return y;
  const [a,x]=edit[i-1];
  return Math.round(x+(y-x)*(frame-a)/(b-a));
}
const frameAt=src=>{
  for(let i=0;i<=join;i++)if(sourceAt(i)>=src)return i;
  return join;
};
const cuts=[['nano',11,90],['wheel',90,145],['flashstep',145,204],['rain',204,262],['twins',262,298]];
function animations(nano,chain){
  const clips={};
  for(const [key,start,stop] of cuts){
    const frames=(key==='nano'?nano:chain[key]);
    const out=[];
    const last=stop===298 ? join : frameAt(stop);
    for(let n=frameAt(start);n<last;n++){
      let at=sourceAt(n)-start;
      const sample=frames.find(k=>{if(at<k.hold)return true;at-=k.hold;return false});
      if(!sample)throw Error('缺少动作帧 '+key+' '+n);
      if(out.at(-1)?.pose.id===sample.pose.id)out.at(-1).hold++;
      else out.push({...sample,hold:1});
    }
    clips['fast_'+key]=out;
  }
  return clips;
}
function sample(keys,f,fields,linear=false){
  const at=sec(f),i=keys.findIndex(k=>k.at>at+1e-8),a=i===-1?keys.at(-1):keys[i-1];
  if(i<=0)return a??keys[0];
  const b=keys[i],p=(at-a.at)/(b.at-a.at),k=linear?p:b.snap?0:p*p*(3-2*p);
  return {...a,...Object.fromEntries(fields.map(s=>[s,a[s]+(b[s]-a[s])*k]))};
}
function cutLayer(layer,asset,limit){
  const start=Math.round(hz*layer.start),stop=Math.round(hz*(layer.start+layer.duration));
  const frames=[],times=[];
  let first=-1,count=0,prev=-1;
  for(let n=0;n<limit;n++){
    const f=sourceAt(n);
    if(f<start||f>=stop)continue;
    if(first<0)first=n;
    const id=Math.min(asset.frames.length-1,Math.floor((f-start)*(asset.fps||10)/hz+.000001));
    if(id!==prev){frames.push(asset.frames[id]);times.push(0);prev=id}
    times[times.length-1]+=1/hz;count++;
  }
  if(!count)return null;
  return [{...layer,start:sec(first),duration:sec(count)-.00001},{...asset,frames,times}];
}
const voiceEdits={'087':[4,1.17],'072':[91,1.42],'062':[136,1.26],'011':[169,1.47]};
const soundId=name=>require('node:crypto').createHash('sha256').update('角色音效 / '+name+'.wav').digest('hex').slice(0,20);
function remix(nano,chain,finale){
  const from=compose(nano,chain);
  const merge=(a,b,fields,linear=false)=>[
    ...Array.from({length:join},(_,n)=>({...sample(a,sourceAt(n),fields,linear),at:sec(n)})),
    ...b.map(k=>({...k,at:k.at+sec(join)}))];
  const out={...from,name:'刀忍 · 科目一 · 八招连演',layers:[],imported:[],duration:sec(end)};
  out.steps=merge(from.steps,finale.steps,['x','y']);
  out.targetSteps=merge(from.targetSteps,finale.targetSteps,['x','y']);
  out.stage={...from.stage,camera:{enabled:true,keys:merge(from.stage.camera.keys,finale.stage.camera.keys,['zoom','x','y'],true)}};
  out.hits=[...from.hits.map(h=>sec(frameAt(Math.round(h*hz)))),...finale.hits.map(h=>h+sec(join))];
  out.actors={...from.actors,left:{...from.actors.left,cues:[
    ...cuts.map(([key,f])=>({at:sec(frameAt(f)),action:'fast_'+key})),
    {at:sec(join),action:finale.actors.left.action},...finale.actors.left.cues.map(c=>({...c,at:sec(join)+c.at}))]}};
  const voices=new Map(Object.entries(voiceEdits).map(([name,p])=>[soundId(name),p]));
  out.audioCues=from.audioCues.map(c=>{
    const v=voices.get(c.sound);
    if(v)return {...c,at:sec(v[0]),speed:v[1],volume:Math.min(c.volume,50)};
    const f=Math.round(c.at*hz),speed=f>253?1.24:1.46;
    // 特效声按瞬态而非文件开头对齐。
    const stamp=({8:23,27:36,53:57,57:60,80:84,90:98,145:159,209:235,267:294})[f]??f;
    return {...c,at:sec(Math.max(0,frameAt(stamp)-(stamp-f)/speed)),speed};
  }).concat(finale.audioCues.map(c=>({...c,at:c.at+sec(join)}))).sort((a,b)=>a.at-b.at);
  const lingering=new Set(['cross','glass','true','twin','fault','motes']);
  for(const layer of from.layers){
    const tag=layer.asset.replace(/^import-\w+-/,'');
    if(tag==='roofs')continue;
    const hit=cutLayer(layer,from.imported.find(a=>a.id===layer.asset),lingering.has(tag)?join+28:join);
    if(hit){out.layers.push(hit[0]);out.imported.push(hit[1])}
  }
  out.layers.unshift({...finale.layers[0],start:0,duration:sec(end)});
  out.layers.push(...finale.layers.slice(1).map(l=>({...l,start:sec(join)+l.start})));
  out.imported.push(...finale.imported);
  if(out.layers.length>96||out.imported.some(a=>a.frames.length>96)||out.imported.length!==new Set(out.imported.map(a=>a.id)).size)
    throw Error('需检查编辑器限制及素材编号');
  return out;
}
// 同一份动作和机位，去掉前景光效，也不重复嵌入被隐藏的图片。
function motionOnly(full){
  const keep=new Set(['nano-roofs','nano-target','chain-foot','chain-heel','chain-clone',
    'chain-dummy','chain-finish','last-left','last-right','last-other',
    'last-wood220','last-wood317','last-wood385'].map(tag=>'import-'+tag));
  return {...full,name:'刀忍 · 科目一 · 只看动作',
    layers:full.layers.filter(l=>keep.has(l.asset)),
    imported:full.imported.filter(a=>keep.has(a.id))};
}
module.exports={remix,motionOnly,sourceAt,frameAt,animations,join,end,hz,sec};
