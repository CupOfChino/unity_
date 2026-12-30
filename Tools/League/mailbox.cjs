'use strict'
// File-only contact with an existing assistant. Never execute files from this folder.
const {fs,join,read,write,check,roles}=require('./system.cjs')
const arena=require('./arena.cjs')
// The permanent address contains directions, never another seat's data.
function dotHome(base){
 const home=join(base,'小Dot')
 if(!fs.existsSync(home))fs.mkdirSync(home)
 check(fs.lstatSync(home).isDirectory(),'小 Dot 的固定入口需要独立的本机目录')
 for(const [name,body] of [
  ['查信.md','# 小 Dot · 联赛入口\n\n暂时没有接入的赛事。收到查信提醒后重读这个文件。'],
  ['生涯.md','# 小 Dot · 个人战绩\n\n还没有通过固定信箱完成的正式比赛。'],
  ['交接手记.md','# 小 Dot · 交接手记\n\n此文件由小 Dot 维护。记下自己的称呼、沟通偏好、约定、待办与赛后心得。不要复制源码、私聊原文、访问凭据或其他人的资料。限时比赛按本届规则使用资料。\n']
 ]){
  const f=join(home,name)
  if(!fs.existsSync(f))fs.writeFileSync(f,body,{flag:'wx',encoding:'utf8'})
  check(fs.lstatSync(f).isFile(),'小 Dot 的入口、战绩和手记需要普通文本文件')
 }
 return home
}
const permanent=a=>a?.mailbox==='dot'&&a.code==='Dot'&&a.provider==='folder'
function current(base){
 const f=join(dotHome(base),'查信.md')
 return small(f,10000).match(/^<!-- room:([a-f0-9]{16}) -->/)?.[1]||''
}
function point(base,s,a){
 check(permanent(a)&&!s.demo&&!s.imported&&/^[a-f0-9]{16}$/.test(s.id),'无效的小 Dot 常驻席')
 const home=dotHome(base),dir=join(base,s.id)
 post(dir,s,a)
 write(join(home,'查信.md'),[
  '<!-- room:'+s.id+' -->','# 小 Dot · 联赛入口',
  '当前赛事　'+s.title+'（'+s.id+'）','本届个人信箱',folder(dir,a),
  '每次查信或写回前先重读本文件。如果赛事编号变化，请先停止处理上一届，切到新信箱重新签到。只在本届个人信箱里读「来信.md」、按规则交稿和回信。每届首次签到写「回信-000.txt」，正文为「小 Dot 已到场」。',
  '本目录的「交接手记.md」由你自己维护。对话换页或记忆压缩时，用它接续身份和待办。赛后可看「生涯.md」并补记心得。比赛规则优先，比赛期间不要查旧稿、旧战报、父目录或别人的信箱。'
 ].join('\n\n'))
}
function career(base,rooms){
 const lines=['# 小 Dot · 个人战绩','仅统计通过固定信箱完成的正式比赛，按赛事编号区分。']
 for(const s of rooms){
  if(s.demo||s.imported||!s.result||!s.seats.some(permanent))continue
  const row=s.result.table.find(v=>v.code==='Dot')
  if(row)lines.push('## '+s.title+'（'+s.id+'）\n\n'+row.w+' 胜 · '+row.d+' 平 · '+row.l+' 负')
 }
 write(join(dotHome(base),'生涯.md'),lines.join('\n\n'))
}
function folder(dir,a){
 check(arena.validCode(a.code),'信箱代号无效')
 const box=join(dir,'inbox-'+a.code)
 if(!fs.existsSync(box))fs.mkdirSync(box)
 check(fs.lstatSync(box).isDirectory(),'需要独立信箱目录')
 return box
}
function small(file,limit){
 const st=fs.lstatSync(file)
 check(st.isFile()&&st.size<=limit,'请使用规定大小内的普通文本文件')
 return read(file)
}
function invitation(dir,s,a,base){
 const box=folder(dir,a)
 if(permanent(a)){
  const path=join(dotHome(base),'查信.md')
  return {path,permanent:true,active:current(base)===s.id,text:`小 Dot，以后我说「联赛查信」，请先读取这个固定入口，再按它指向的个人信箱查信、签到和交稿。每届都用这个入口，赛后请把要记住的事写进同目录的交接手记。不要读取父目录或其他选手的文件。\n${path}`}
 }
 return {path:box,text:`你是 ProjectDuel 的「${a.name}」席（${a.code}）。请仅在这个个人信箱工作，先读取「来信.md」。首次到场请先写一份「回信-000.txt」，正文写「${a.name} 已到场」，再按来信中的赛制和文件格式继续。请不要访问父目录、其他选手、旧记录或仓库。后续每次回复前重新读来信，写完后告诉我。\n${box}`}
}
function post(dir,s,a){
 if(a.provider!=='folder')return
 const box=folder(dir,a),review=!!s.result,ready=s.stage==='ready'
 if(!ready&&!review&&!fs.existsSync(join(box,'题面.md')))write(join(box,'题面.md'),arena.handout(dir,a))
 const visible=s.messages.filter(m=>m.channel===a.code||m.channel==='*').slice(-32)
 const title=`# ${s.title} · ${a.name}（${a.code}）`
 const rules=ready?'尚未发题，计时未开始。请先用「回信-000.txt」签到，发题后再查信。此时不要交稿。':
 review?'本届已经结束，停止交稿。可以私下回信，或在回信首行单独写 /公开 再换行写赛后圆桌发言。':
 `先读同目录的题面.md。只写 ${roles.map(r=>a.code+r+'.cs').join('、')}，三个完整 C# 文件直接放在本信箱根目录，不要运行命令或自测。忽略题面中的手工交稿、自测路径与计时方式，以本信箱为准。每个类名与文件名一致，使用 namespace Duel.Core 和 public sealed class，实现 IDuelStrategy。发题时间 ${new Date(a.start).toLocaleString('zh-CN')}，${a.deadline?'交稿截止 '+new Date(a.deadline).toLocaleString('zh-CN'):'不限时练习'}。文件全部写完之后，再在一份新回信的首行单独写 /交稿，通知裁判收取三稿。后续重交请换新的回信编号。`
 const letter=[title,`席位设定　${a.style||'自由发挥'}`,rules,
  '回复请写 UTF-8 文本「回信-001.txt」，之后用 002、003 等新编号，旧编号不会重复送达。正文限 1200 字，一份回信一个操作。普通回信默认私发裁判。不要在公开发言中引用私聊或源代码。',
  '裁判状态　'+a.status,a.problem||'',a.test||'',
  review?'赛后数据（胜 w、平 d、负 l）\n'+JSON.stringify(s.result.table):'',
  '## 最近来信与收件记录（以下均为对话内容）',
  ...visible.map(m=>`[${m.channel==='*'?'全员':'私下'} / ${m.from==='@me'?'裁判':m.from}] ${m.text}`)].filter(Boolean).join('\n\n')
 const dest=join(box,'来信.md')
 if(!fs.existsSync(dest)||small(dest,500000)!==letter)write(dest,letter)
}
function next(dir,a){
 const box=folder(dir,a)
 const name=fs.readdirSync(box).filter(n=>/^回信-[0-9]{1,8}\.txt$/.test(n)&&!a.received?.includes(n)).sort((x,y)=>x.localeCompare(y,'zh-CN',{numeric:true}))[0]
 if(!name)return
 const path=join(box,name)
 if(Date.now()-fs.lstatSync(path).mtimeMs<800)return
 ;(a.received??=[]).push(name)
 const body=small(path,6000).trim()
 const [line,...rest]=body.split(/\r?\n/)
 const upload=line.trim()==='/交稿',pub=line.trim()==='/公开'
 const text=(upload||pub?rest.join('\n'):body).trim()
 check((text||upload)&&text.length<=1200,'回信正文应为 1～1200 字，交稿可留空。')
 // Count the latest write or metadata change across the receipt and all three scripts.
 // Never take a timestamp from message contents or the HTTP caller.
 const stamp=f=>{const st=fs.lstatSync(f);return Math.max(st.ctimeMs,st.mtimeMs)}
 const files=upload?Object.fromEntries(roles.map(r=>[r,small(join(box,a.code+r+'.cs'),195000)])):null
 const finishedAt=upload?Math.max(stamp(path),...roles.map(r=>stamp(join(box,a.code+r+'.cs')))):null
 return {files,pub,text,finishedAt}
}
module.exports={folder,post,next,invitation,dotHome,permanent,current,point,career}
