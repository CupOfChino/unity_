'use strict'
const fs=require('node:fs'),path=require('node:path'),os=require('node:os')
const {spawn}=require('node:child_process'),{randomBytes,createHash}=require('node:crypto')
const root=path.resolve(__dirname,'../..'),join=path.join
const id=()=>randomBytes(8).toString('hex')
const check=(ok,msg)=>{if(!ok)throw Error(msg)}
const roles=['Val','Verg','Rien']
const sha=s=>createHash('sha256').update(s).digest('hex')
function write(name,data){
 const tmp=name+'.'+id()+'.tmp'
 fs.mkdirSync(path.dirname(name),{recursive:true})
 try{fs.writeFileSync(tmp,data,{encoding:'utf8',flag:'wx'});fs.renameSync(tmp,name)}
 finally{if(fs.existsSync(tmp))fs.unlinkSync(tmp)}
}
const read=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'')
function exe(name,more=[]){
 const search=(process.env.PATH||'').split(path.delimiter).filter(path.isAbsolute).map(p=>join(p,name))
 return [...more,...search].find(p=>p&&path.isAbsolute(p)&&fs.existsSync(p)&&fs.statSync(p).isFile())
}
const cache=join(os.homedir(),'.cache','codex-runtimes','codex-primary-runtime','dependencies')
const powershell=exe('pwsh.exe',[join(cache,'native','powershell','pwsh.exe')])
const dotnet=exe('dotnet.exe',[join(process.env.ProgramFiles||'C:\\Program Files','dotnet','dotnet.exe')])
const player=join(root,'Builds','Windows','ProjectDuel.exe')
function run(bin,args,{cwd=root,input='',timeout=90000,signal,provider=false}={}){
 check(bin,'找不到所需的命令行程序，请检查本机组件。')
 const env={...process.env,NO_COLOR:'1',DOTNET_NOLOGO:'1',DOTNET_CLI_TELEMETRY_OPTOUT:'1',PROJECTDUEL_NO_WATCH:'1'}
 for(const k of Object.keys(env)){
  if(/^(CODEX_|OPENAI_|ANTHROPIC_|GEMINI_API_KEY|GOOGLE_API_KEY|DEEPSEEK_API_KEY|NODE_OPTIONS|NODE_PATH|PROJECTDUEL_INK|INK_)/i.test(k)&&k!=='CODEX_HOME')delete env[k]
 }
 return new Promise((resolve,reject)=>{
  if(signal?.aborted)return reject(Error('已停止'))
  const proc=spawn(bin,args,{cwd,env,windowsHide:true,shell:false,stdio:'pipe'})
  let out='',err='',failure='',done=false
  function stop(why){
   if(done||failure)return
   failure=why
   if(!proc.pid)return
   const kill=join(process.env.SystemRoot||'C:\\Windows','System32','taskkill.exe')
   if(process.platform==='win32'&&fs.existsSync(kill)){
    spawn(kill,['/PID',String(proc.pid),'/T','/F'],{windowsHide:true,stdio:'ignore'}).on('error',()=>proc.kill())
   }else proc.kill()
  }
  const abort=()=>stop('已停止')
  const timer=setTimeout(()=>stop('本次请求已超时'),timeout)
  signal?.addEventListener('abort',abort,{once:true})
  proc.stdout.setEncoding('utf8');proc.stderr.setEncoding('utf8')
  proc.stdout.on('data',d=>{if(out.length<3000000)out+=d;else stop('输出过长')})
  proc.stderr.on('data',d=>{err=(err+d).slice(-6000)})
  proc.stdin.on('error',()=>{});proc.stdin.end(input)
  function finish(code){
   if(done)return
   done=true;clearTimeout(timer);signal?.removeEventListener('abort',abort)
   if(failure||code!==0){
    const diag=provider?(/401|authenticat|login|not logged/i.test(err)?'请先登录对应客户端':'模型未返回有效结果，请检查服务、模型和额度'):((out+'\n'+err).trim().slice(-3000)||'命令执行失败')
    reject(Error(failure||diag))
   }else resolve(out)
  }
  proc.once('error',()=>{failure='无法启动 '+path.basename(bin);finish(1)})
  proc.once('close',finish)
 })
}
module.exports={fs,path,os,root,join,id,sha,read,write,check,roles,powershell,dotnet,player,run,exe}
