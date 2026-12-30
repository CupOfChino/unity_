'use strict'
// Share the installed model menus when available. Long C# submissions need their own text protocol.
const {fs,path,os,join,read,run,exe,check}=require('./system.cjs')
const threads=require('./threads.cjs')
const home=os.homedir(),local=process.env.LOCALAPPDATA||join(home,'AppData','Local')
const location=join(__dirname,'..','..','Octagon','联赛记录','纸境目录.txt')
const ink=process.env.PROJECTDUEL_INK||(fs.existsSync(location)?read(location).trim():'')
let menu,dsh
if(path.isAbsolute(ink)&&fs.existsSync(join(ink,'story','party-runner.js'))){
 try{menu=require(join(ink,'story','party-runner.js'));dsh=require(join(ink,'story','dsh-providers.js'))}catch{menu=null}
}
function programs(){
 const bins=join(local,'OpenAI','Codex','bin')
 const choices=fs.existsSync(bins)?fs.readdirSync(bins).map(x=>join(bins,x,'codex.exe')).filter(x=>fs.existsSync(x)).sort((a,b)=>fs.statSync(b).mtimeMs-fs.statSync(a).mtimeMs):[]
 return {
  codex:exe('codex.exe',[...choices]),
  agy:exe('agy.exe',[join(ink,'runtime','agy.exe')]),
  deepseek:exe('dsh.exe',[join(local,'InkStoryDesk','dsh-0.3.0-rc.4','node_modules','@deepseek-ai','dsh','lib','bin.js'),join(process.env.APPDATA||local,'npm','node_modules','@deepseek-ai','dsh','lib','bin.js')])
 }
}
const names={codex:'Codex',agy:'Antigravity',deepseek:'DeepSeek Harness'}
const levels={codex:['low','medium','high','xhigh'],agy:['low','medium','high'],deepseek:['off','low','high','max']}
function status(){
 const paths=programs(),library=menu?.status(true)
 return {routes:Object.entries(names).map(([key,label])=>({key,label,ready:!!paths[key]})),models:library?.models||{},efforts:library?.efforts||levels,providers:library?.dsh?.providers||[],notice:library?.dsh?.notice||''}
}
async function refresh(){
 if(menu&&programs().agy)await menu.models().catch(()=>{})
 return status()
}
function validate(a){
 check(Object.hasOwn(names,a.provider),'服务无效')
 check(!a.thread||threads.valid(a.provider,a.thread),'固定对话编号无效')
 if(menu)menu.selection(a.provider,a.model,a.effort,a.dshProvider)
 else{
  check(!a.dshProvider,'自定义供应商需要设置 PROJECTDUEL_INK')
  check(!a.model||/^[\w][\w.-]{0,96}$/.test(a.model),'请填写有效的模型 ID')
  check(!a.effort||levels[a.provider].includes(a.effort),'思考强度无效')
 }
}
function decode(provider,out,bound=false){
 const events=out.split(/\r?\n/).flatMap(line=>{try{return [JSON.parse(line)]}catch{return []}})
 let text=out
 if(provider==='agy'){
  const result=events.findLast(e=>e?.event==='result')?.result
  check(result&&result.status!=='ERROR','Antigravity 未完成，请核对登录与可用模型')
  text=result.response
 }else if(provider==='deepseek'&&bound){
  text=events.findLast(e=>e?.type==='final')?.text
 }else if(provider==='codex'){
  check(!events.some(e=>e?.type==='turn.failed'||['command_execution','file_change','mcp_tool_call','web_search'].includes(e?.item?.type)),'Codex 返回了错误或未授权工具事件')
  text=events.findLast(e=>e?.item?.type==='agent_message')?.item?.text
 }
 check(typeof text==='string'&&text.trim(),'没有收到正文')
 return text.trim()
}
async function sessions(p){
 check(Object.hasOwn(names,p),'服务无效')
 return threads.list(p,programs()[p])
}
async function verify(a){
 if(!a.thread)return
 const t=(await sessions(a.provider)).find(t=>t.id===a.thread)
 check(t,'固定对话未找到或已归档，已停止。请恢复原对话或重新选择')
 check(!t.blocked,t.blocked||'对话不可用')
 return t
}
async function ask(a,prompt,signal,ms=150000,create=false){
 validate(a)
 const {provider,model,effort,dshProvider}=a
 const original=await verify(a),bound=!!original||create
 const dir=fs.mkdtempSync(join(os.tmpdir(),'DuelDesk-'))
 const file=join(dir,'entry.yml')
 let bin=programs()[provider],args,input=prompt+'\n'
 try{
  check(bin,`${names[provider]} 未安装或未找到`)
  if(provider==='codex'){
   args=['--ask-for-approval','never','exec','-c','web_search="disabled"',...(model?['--model',model]:[]),...(effort?['-c',`model_reasoning_effort="${effort}"`]:[]),'--ephemeral','--skip-git-repo-check','--sandbox','read-only','--ignore-user-config','--no-subagents','--disable','shell_tool','--disable','hooks','--color','never','--json','-']
  }else if(provider==='agy'){
   args=['--no-server','--sandbox','--settings',JSON.stringify({toolPermission:'strict',permissions:{deny:['read_file(*)','write_file(*)','command(*)','read_url(*)','mcp(*)']}}),'--input-format','stream-json','--output-format','stream-json','--disable-slash-commands','--print-timeout',Math.max(1,Math.floor(ms/1000)-2)+'s',...(model?['--model',model]:[]),...(effort?['--effort',effort]:[])]
   input=JSON.stringify({event:'user',message:{content:prompt}})+'\n'
  }else{
   const base=join(ink,'story','party-dsh.yml')
   let config=menu&&fs.existsSync(base)?read(base):['tool-bash','tool-pwsh','tool-jobs','tool-fs','tool-fs-search','tool-web','tool-agent-team','tool-subagent','tool-workflow','agent-instructions','web-search-deepseek','mcp-resources'].map(k=>`- id: ${k}\n  disabled: true\n`).join('')
   if(dshProvider)config+=dsh.patch(dshProvider,model,effort)
   else{
    if(model)config+=`\n- id: agent-default-model\n  config:\n    provider: deepseek-official\n    model: ${JSON.stringify(model)}\n`
    if(effort)for(const k of ['llm-deepseek','llm-deepseek-account'])config+=`\n- id: ${k}\n  config:\n    reasoningEffort: ${JSON.stringify(effort)}\n`
   }
   fs.writeFileSync(file,config,{flag:'wx',mode:0o600})
   args=['--profile','headless','--patch',file,'--permission-mode','read-only','--approval-policy','never','-']
   if(!bin.endsWith('.exe')){args.unshift(bin);bin=process.execPath}
  }
  let cwd=dir
  if(bound){
   cwd=original?.cwd||threads.workspace(provider)
   if(!original?.cwd)fs.mkdirSync(cwd,{recursive:true})
   if(provider==='codex'){
    args.splice(args.indexOf('--ephemeral'),1)
    if(original){
     // --no-subagents is fresh-exec only. Disable the feature on resume.
     args.splice(args.indexOf('--no-subagents'),1,'--disable','multi_agent')
     args.splice(-1,0,'resume',original.id)
    }
   }else if(provider==='agy'){
    if(original)args.push('--conversation',original.id)
   }else args.splice(-1,0,'--json',...(original?['--session-id',original.id]:[]))
  }
  const out=await run(bin,args,{cwd,signal,input,timeout:ms,provider:true})
  if(bound){
   const id=threads.identity(provider,out)
   check(!original||id===original.id,'客户端返回了另一条对话，已拒绝使用并停止')
   const text=decode(provider,out,true)
   return create?{id,text}:text
  }
  return decode(provider,out)
 }finally{
  if(fs.existsSync(file))fs.unlinkSync(file)
  if(path.dirname(dir)===path.resolve(os.tmpdir())&&/^DuelDesk-\w{6}$/.test(path.basename(dir))&&!fs.lstatSync(dir).isSymbolicLink())fs.rmSync(dir,{recursive:true,force:true,maxRetries:8,retryDelay:120})
 }
}
module.exports={ask,status,refresh,validate,decode,names,sessions,verify}
