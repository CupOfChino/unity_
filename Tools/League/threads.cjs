'use strict'
// Only session metadata is used for the picker. Conversation content stays in its client.
const {fs,os,path,join,run,check}=require('./system.cjs')
const home=os.homedir()
const uuid='[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'
const valid=(p,id)=>typeof id==='string'&&new RegExp('^'+(p==='deepseek'?'session-':'')+uuid+'$','i').test(id)
const workspace=p=>join(process.env.LOCALAPPDATA||join(home,'AppData','Local'),'ProjectDuel','Seats',p)
const label=v=>String(v||'未命名会话').replace(/\s+/g,' ').slice(0,84)
function codex(){
 const base=process.env.CODEX_HOME||join(home,'.codex')
 const dbName=fs.readdirSync(base).filter(n=>/^state_\d+\.sqlite$/.test(n)).sort((a,b)=>parseInt(b.slice(6))-parseInt(a.slice(6)))[0]
 if(dbName){
  let db
  try{
   const {DatabaseSync}=require('node:sqlite')
   db=new DatabaseSync(join(base,dbName),{readOnly:true})
   const found=db.prepare(`SELECT id,coalesce(nullif(name,''),title) title,updated_at,rollout_path FROM threads
    WHERE archived=0 AND source in ('cli','exec','vscode','appServer','app_server') AND coalesce(thread_source,'') NOT IN ('automation','subagent','guardian_review')
    ORDER BY updated_at DESC`).all()
   return found.filter(x=>valid('codex',x.id)&&(fs.existsSync(x.rollout_path)||fs.existsSync(x.rollout_path+'.zst'))).map(x=>({id:x.id,title:label(x.title),at:x.updated_at*1000}))
  }catch{}finally{db?.close()}
 }
 const index=join(base,'session_index.jsonl'),folder=join(base,'sessions')
 check(fs.existsSync(index)&&fs.existsSync(folder),'找不到 Codex 本机会话索引，请先在客户端建立普通会话')
 const saved=new Set(fs.readdirSync(folder,{recursive:true}).map(f=>f.match(new RegExp('('+uuid+')\\.jsonl(?:\\.zst)?$','i'))?.[1]))
 const items=new Map()
 for(const line of fs.readFileSync(index,'utf8').split('\n')){
  let v
  try{v=JSON.parse(line)}catch{continue}
  if(valid('codex',v.id)&&saved.has(v.id))items.set(v.id,{id:v.id,title:label(v.thread_name),at:Date.parse(v.updated_at)})
 }
 return [...items.values()]
}
async function agy(bin){
 const out=await run(bin,['conversations','list','--limit','0'],{cwd:home,timeout:20000,provider:true})
 const regex=new RegExp(`^(${uuid})\\s+[\\d.]+\\s*\\w+\\s+(\\d{4}-\\d\\d-\\d\\d \\d\\d:\\d\\d)\\s+(\\S+)\\s*(.*)$`,'i')
 return out.split(/\r?\n/).flatMap(line=>{
  const m=line.match(regex)
  return m?[{id:m[1],at:Date.parse(m[2].replace(' ','T')),title:label(m[4]),blocked:m[3]==='idle'?'':'客户端状态 '+m[3]}]:[]
 })
}
async function header(file){
 const input=fs.createReadStream(file,{end:131071})
 const stream=file.endsWith('.zstd')?require('node:zlib').createZstdDecompress():input
 try{
  if(stream!==input)input.on('error',err=>stream.destroy(err)).pipe(stream)
  const buf=[]
  let n=0
  for await(const piece of stream){
   const end=piece.indexOf(10),part=end<0?piece:piece.subarray(0,end)
   n+=part.length
   if(n>65536)return null
   buf.push(part)
   if(end>=0)return JSON.parse(Buffer.concat(buf).toString('utf8'))
  }
 }finally{input.destroy();stream.destroy()}
}
async function deepseek(){
 const base=join(home,'.dsh','sessions'),rows=[]
 if(!fs.existsSync(base))return rows
 check(require('node:zlib').createZstdDecompress,'读取 DSH 的本地索引需要 Node.js 24 或更新版本')
 for(const parent of fs.readdirSync(base,{withFileTypes:true})){
  if(!parent.isDirectory()||/Temp-(?:Ink-Role|DuelDesk)-/i.test(parent.name))continue
  const dir=join(base,parent.name)
  for(const child of fs.readdirSync(dir,{withFileTypes:true})){
   if(!child.isDirectory()||!valid('deepseek',child.name))continue
   const log=['session.v4.jsonl.zstd','session.v4.jsonl'].map(f=>join(dir,child.name,f)).find(fs.existsSync)
   if(!log)continue
   try{
    if(!fs.lstatSync(log).isFile())continue
    const h=await header(log)
    if(!h||h.id!==child.name||h.origin==='subagent'||h.delegationDepth>0)continue
    const cwd=h.cwd,exists=typeof cwd==='string'&&/^[A-Za-z]:[\\/]/.test(cwd)&&fs.existsSync(cwd)&&fs.statSync(cwd).isDirectory()
    const blocked=h.agentPreset?'此预设不能用无界面客户端续接':!exists?'原工作目录不可用':''
    rows.push({id:h.id,cwd,title:label(h.title||path.basename(cwd||'')||'DSH'),at:fs.statSync(log).mtimeMs,blocked})
   }catch{}
  }
 }
 return rows
}
async function list(provider,bin){
 check(bin,'未检测到客户端')
 const items=provider==='codex'?codex():provider==='agy'?await agy(bin):provider==='deepseek'?await deepseek():[]
 return items.sort((a,b)=>b.at-a.at)
}
function identity(provider,out){
 const ids=new Set()
 for(const raw of out.split(/\r?\n/)){
  let m
  try{m=JSON.parse(raw)}catch{continue}
  if(provider==='agy'&&['init','result'].includes(m?.event))ids.add(m.conversation_id||m.result?.conversation_id)
  if(provider==='codex'&&m?.type==='thread.started')ids.add(m.thread_id)
  if(provider==='deepseek'&&['session','final'].includes(m?.type))ids.add(m.sessionId)
 }
 const id=[...ids][0]
 check(ids.size===1&&valid(provider,id),'客户端未确认唯一的对话编号，已停止，未采用回复')
 return id
}
module.exports={list,valid,workspace,identity}
