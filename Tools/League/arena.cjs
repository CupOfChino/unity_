'use strict'
const {fs,path,root,join,id,sha,read,write,check,roles,powershell,dotnet,run}=require('./system.cjs')
const cs='参赛区'
const trainers=['CatTrainerVal','FishTrainerVerg','CatTrainerRien']
const defense=join(root,'Assets/Duel/Core/LocalOperators/Boss')
const hasBoss=()=>fs.existsSync(join(defense,'Lineup.cs'))
const kit=(dir,a)=>join(dir,'players',a.code)
const validCode=code=>/^\p{L}[\p{L}\p{Nd}_]{0,23}$/u.test(code)&&
 !/^(?:con|prn|aux|nul|com\d|lpt\d|大肥鱼|猫猫|白龙娘|普通电脑|BossDot|CatTrainer|FishTrainer)$/i.test(code)&&
 !['Dot','Cat','Fish'].some(k=>k.toLowerCase()===code.toLowerCase()&&k!==code)
function cleanLog(output,dir){
 return output.replaceAll(dir,'本届').replaceAll(root,'工程').split(/\r?\n/).filter(x=>x.trim()).slice(-20).join('\n').slice(-1800)
}
function verifyFiles(folder){
 const allowed=new Set(['赛前须知.md','操作说明.md','InterruptLevels.md','Trial.cs','Trial.csproj','Test.cmd','参赛区/交稿.md','样例区/Sparring.cs','样例区/WhiteDragon.cs',
  ...trainers.map(n=>'样例区/'+n+'.cs'),
  ...'AirCombat BladeGeometry CombatRules Fight FighterStats MoveBook Passives PlatformEffects Rien RienData Roster WeaponEffects Strategies'.split(' ').map(x=>'Core/'+x+'.cs')])
 for(const raw of fs.readdirSync(folder,{recursive:true})){
  const file=raw.replaceAll('\\','/'),stat=fs.lstatSync(join(folder,raw))
  check(stat.isDirectory()?['参赛区','样例区','Core'].includes(file):stat.isFile()&&allowed.delete(file),'发题包出现未列入白名单的文件 '+file)
 }
 check(!allowed.size,'发题包缺少文件')
 for(const id of trainers)check(read(join(folder,'样例区',id+'.cs'))===read(join(root,'Assets/Duel/Core/Training',id+'.cs')),'高级陪练版本不符')
}
function fingerprint(){
 const base=join(root,'Assets/Duel/Core')
 const files=fs.readdirSync(base).filter(f=>f.endsWith('.cs')).concat(fs.readdirSync(join(base,'Training')).filter(f=>f.endsWith('.cs')).map(f=>'Training/'+f))
 if(hasBoss())for(const name of ['Lineup',...roles.map(r=>'DotBoss'+r)])files.push('LocalOperators/Boss/'+name+'.cs')
 return sha(files.sort().map(f=>f+sha(read(join(base,f)))).join('|'))
}
async function prepare(dir,seats,signal){
 check(seats.every(a=>validCode(a.code)),'无效选手代号')
 const stamp=fingerprint()
 await run(powershell,['-NoProfile','-NonInteractive','-File',join(__dirname,'prepare.ps1'),'-Names',seats.map(a=>a.code).join(','),'-Destination',dir],{signal})
 for(const a of seats)verifyFiles(kit(dir,a))
 check(stamp===fingerprint(),'发题过程中核心已改变，请重新建赛')
 return stamp
}
function handout(dir,a){
 const folder=kit(dir,a)
 const doc=f=>read(join(folder,f))
 const api=doc('Core/Strategies.cs').split('    // One history per match')[0]
 const enums=doc('Core/MoveBook.cs').split('    public sealed class Move')[0]
 const types=['Fight','FighterStats','MoveBook','Rien','Roster','CombatRules'].map(f=>doc('Core/'+f+'.cs').split(/\r?\n/).filter(x=>/^\s*public (?!.*\b(class|struct) (Fight|Match)\b)/.test(x)&&x.length<230).map(x=>x.trim()).join('\n')).join('\n')
 check(enums.includes('None = 0')&&api.includes('StrategyFrame'),'发题包接口已变化，请检查按键与帧资料')
 return [doc('赛前须知.md'),doc('操作说明.md'),api,enums,'以下是 API 声明摘录，定义省略：',types.slice(0,17000),'示例：',doc('样例区/Sparring.cs')].join('\n')
}
function cleanFiles(a,files){
 const checked={}
 for(const role of roles){
  const code=files[role]
  check(typeof code==='string'&&code.trim()&&code.length<=48000&&!code.includes('\0'),`缺少或超过 48000 字的 ${a.code+role}.cs`)
  check(new RegExp(`\\bclass\\s+${a.code+role}\\s*:`).test(code),`请检查类名 ${a.code+role}`)
  checked[role]=code.trim()+'\n'
 }
 return checked
}
function parse(a,reply){
 const files={}
 for(const m of reply.matchAll(/^<<<(Val|Verg|Rien)>>>\s*\r?\n([\s\S]*?)^<<<END>>>[ \t]*\r?$/gm)){
  check(!files[m[1]],'重复的角色稿')
  files[m[1]]=m[2].trim().replace(/^```[^\n]*\n/,'').replace(/```$/,'')
 }
 if(!Object.keys(files).length){
  try{Object.assign(files,JSON.parse(reply.replace(/^```(?:json)?\s*/i,'').replace(/```$/,'')))}catch{}
 }
 return cleanFiles(a,files)
}
function sample(a,n){
 const files={}
 for(const [i,r] of roles.entries()){
  const bot=n===1&&!i?'WhiteDragon bot = new WhiteDragon()':`Sparring bot = new Sparring(${731+n*1101+i*137})`
  files[r]=`namespace Duel.Core\n{\n    public sealed class ${a.code+r} : IDuelStrategy\n    {\n        ${bot};\n        public Key Next(StrategyFrame frame) => bot.Next(frame);\n    }\n}\n`
 }
 return files
}
function put(dir,a,files){
 const dest=join(kit(dir,a),cs)
 for(const role of roles)write(join(dest,a.code+role+'.cs'),files[role])
}
function audit(dir,a){
 const dest=join(kit(dir,a),cs)
 const items=fs.readdirSync(dest).filter(x=>/\.cs$/i.test(x))
 check(items.length===3&&roles.every(k=>{
  const f=join(dest,a.code+k+'.cs')
  return fs.existsSync(f)&&fs.lstatSync(f).isFile()&&read(f)===a.files[k]
 }),a.code+' 的文件已被外部修改，请重新提交审核')
}
const build=['-c','Release','--no-incremental','--nologo','-v:q','-p:UseSharedCompilation=false','-p:RunAnalyzers=false']
async function compile(dir,a,signal,test=false){
 audit(dir,a)
 const cwd=kit(dir,a)
 try{
  await run(dotnet,['build','Trial.csproj',...build],{cwd,signal})
  if(test){
   const text=await run(dotnet,['run','--project','Trial.csproj','-c','Release','--no-build'],{cwd,signal,timeout:90000})
   check((text.match(/\d+胜 \d+负 \d+平/g)||[]).length===21,'自测报告不完整')
   return text.trim()
  }
 }catch(e){throw Error(cleanLog(e.message,dir))}
}
function score(folder,expected,boss=false){
 const csv=read(join(folder,'rounds.csv')).trim().split(/\r?\n/),cols=csv.shift().split(',')
 const lines=read(join(folder,'lineups.tsv')).trim().split(/\r?\n/)
 const both=csv.length===lines.length, numbered=cols.includes('回放号'), seeded=cols.includes('抽签种子')
 check(csv.length>0&&csv.length%2===0&&(both||csv.length===2*lines.length)&&(!expected||csv.length===expected),'战报场次或录像数不完整')
 const players={},fighters={},rows=[]
 const entry=s=>{
  const m=s.match(/^(\p{L}[\p{L}\p{Nd}_]{0,23})(Val|Verg|Rien)$/u)
  check(m&&(validCode(m[1])||boss&&m[1]==='BossDot'),'无法识别的参赛文件名')
  return m[1]
 }
 const total=(table,k,win)=>{
  if(!Object.hasOwn(table,k))table[k]={code:k,w:0,d:0,l:0}
  table[k][win===0?'d':win>0?'w':'l']++
 }
 for(let i=0;i<csv.length;i++){
  const cells=csv[i].split(','),v=k=>cells[cols.indexOf(k)]
  const a=v('P1'),b=v('P2'),win=v('胜方'),one=entry(a),two=entry(b)
  check(one!==two&&['P1','P2','平局'].includes(win)&&Number(v('对手信息延迟帧'))===12,'对战数据与 12 帧规则不符')
  const replay=both?i+1:i%2?null:i/2+1
  const seed=seeded?Number(v('抽签种子')):undefined
  if(seeded)check(v('抽签种子')!==''&&Number.isInteger(seed)&&seed>=0&&seed<=0xffffffff,'抽签种子无效')
  if(numbered)check(v('回放号')===String(replay??0),'战报回放号与录像顺序不符')
  if(replay)check(lines[replay-1]===a+'\t'+b,'录像名单与场次不匹配')
  if(i%2){
   const first=rows[i-1]
   check(first.a===b&&first.b===a&&first.stage===v('场地')&&first.start===v('赛程')&&first.seed===seed,'换边双方、场景或抽签种子不匹配')
  }
  const k=win==='P1'?1:win==='P2'?-1:0
  if(boss)check(v('赛区')==='Boss挑战'&&(i%2?one:two)==='BossDot','Boss 挑战席位不符')
  if(one!=='BossDot'){total(players,one,k);total(fighters,a,k)}
  if(two!=='BossDot'){total(players,two,-k);total(fighters,b,-k)}
  const metrics=Object.fromEntries(['命中含破防','完美格挡','普通格挡','完美闪避','主动解控','最高连击','首次命中帧'].filter(key=>cols.includes('P1'+key)&&cols.includes('P2'+key)).map(key=>[key,[+v('P1'+key),+v('P2'+key)]]))
  rows.push({a,b,win,stage:v('场地'),start:v('赛程'),hp:[+v('P1生命'),+v('P2生命')],reason:v('结果'),frames:+v('帧数'),replay,...(seeded?{seed}:{}),metrics})
 }
 const rank=t=>Object.values(t).sort((a,b)=>b.w-a.w||b.d-a.d||a.code.localeCompare(b.code))
 return {table:rank(players),fighters:rank(fighters),rows,both}
}
function result(folder,expected){
 const data=score(folder,expected)
 const sub=join(folder,'Boss')
 if(!fs.existsSync(join(sub,'rounds.csv')))return data
 const extra=score(sub,data.fighters.length*24,true)
 check(extra.both,'Boss 挑战需要完整双向录像')
 const coverage=new Set()
 for(const [i,r] of extra.rows.entries()){
  check(r.seed===data.rows[0].seed,'Boss 挑战需要和正赛首签一致')
  if(i%2===0)coverage.add([r.a,r.b,r.stage,r.start].join('/'))
 }
 for(const f of data.fighters)for(const role of roles)for(const stage of ['双平台','平地'])for(const start of ['两端','四分位'])
  check(coverage.has([f.code,'BossDot'+role,stage,start].join('/')),'Boss 挑战缺少场景或稿件')
 data.boss=extra
 return data
}
async function compete(dir,seats,stamp,quick,signal,draws=1){
 check(fingerprint()===stamp,'战斗核心已经改变，请用新题包重新开赛')
 const event=join(dir,'matches',id())
 for(const a of seats){
  audit(dir,a)
  for(const role of roles)write(join(event,cs,a.code+role+'.cs'),a.files[role])
 }
 const bin=join(event,'runner'),obj=join(event,'cache')
 try{
  await run(dotnet,['build',join(root,'Tools/Cup/Cup.csproj'),...build,'-p:CupFolder='+event,'-p:IntermediateOutputPath='+join(obj,'build')+path.sep,'-p:MSBuildProjectExtensionsPath='+obj+path.sep,'-o',bin],{signal})
  check(fingerprint()===stamp,'裁判编译时检测到战斗核心变化')
  await run(dotnet,[join(bin,'Cup.dll'),'--blind','--draws',String(draws),...(quick?['--quick']:[])],{signal,timeout:240000*draws})
  const folder=join(event,'Results')
  const data=result(folder,seats.length*(seats.length-1)/2*9*(quick?2:8)*draws)
  check(!!data.boss===hasBoss(),'Boss 挑战结果与本机名单不符')
  check(data.table.length===seats.length&&seats.every(a=>data.table.some(x=>x.code===a.code)),'上场名单不符')
  return {key:path.basename(event),data}
 }catch(e){throw Error(cleanLog(e.message,dir))}
}
module.exports={kit,validCode,prepare,handout,parse,cleanFiles,sample,put,audit,compile,score,result,hasBoss,compete}
