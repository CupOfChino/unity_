// node Steel/remix.cjs Ten Storm 或 node Steel/remix.cjs --all。只替换声音，无损保留画面。
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {execFileSync}=require('node:child_process');
const {mix,retry,presets,stormAudio}=require('../Encore/render.cjs');
const {get}=require('../Encore/scenes.cjs');
const files={...presets,Nano:['Nano/Nano'],Sever:['Sever/Sever']};
delete files.Motion;
const ff=(args,options={})=>execFileSync(process.env.FFMPEG||'ffmpeg',['-v','error',...args],
  {windowsHide:true,maxBuffer:16*1024*1024,...options});
const raw=['-f','s16le','-ar','44100','-ac','2','-i','pipe:0'];
function exportSteel(p,n){
  const input=mix(p,n,false,true);
  for(const ext of ['wav','mp3']){
    const fd=fs.openSync(path.join(__dirname,'BladeNinja.'+ext),'w+');
    const codec=ext==='wav'?['-c:a','pcm_s16le']:['-c:a','libmp3lame','-q:a','2'];
    try{ff([...raw,...codec,'-f',ext,'-fd','1','fd:'],{input,stdio:['pipe',fd,'inherit']})}
    finally{fs.closeSync(fd)}
  }
}
async function dub(name){
  const p=name==='Nano'?require('../Nano/Nano.vfx.json'):get(name==='Storm'?'Ten':name);
  const src=path.resolve(__dirname,'..',files[name][0]+'.mp4'),tmp=src+'.'+process.pid+'.tmp';
  const n=Math.round(p.duration*60);
  const full=()=>mix(p,n);
  const input=name==='Storm'?stormAudio(p):
    ['Eight','Nano','Sever'].includes(name)?Buffer.concat([full(),mix(p,2*n,true)]):full();
  if(name==='Ten')exportSteel(p,n);
  const fd=fs.openSync(tmp,'wx+');
  try{
    try{ff(['-i',src,...raw,'-map','0:v:0','-map','1:a:0','-c:v','copy','-c:a','aac','-b:a','224k','-f','mp4','-fd','1','fd:'],
      {input,stdio:['pipe',fd,'inherit']})}finally{fs.closeSync(fd)}
    const report=ff(['-xerror','-i',tmp,'-map','0:v:0','-map','0:a:0','-progress','pipe:1','-f','null','-']).toString();
    const frames=Number([...report.matchAll(/^frame=(\d+)/gm)].at(-1)[1]);
    assert.equal(frames,input.length/2940,name+' 音画长度');
    await retry(()=>fs.renameSync(tmp,src));
    console.log(name,frames,'frames OK');
  }finally{if(fs.existsSync(tmp))await retry(()=>fs.unlinkSync(tmp))}
}
(async()=>{
  for(const name of (process.argv.includes('--all')?Object.keys(files):process.argv.slice(2)))await dub(name);
})().catch(e=>{console.error(e);process.exitCode=1});
