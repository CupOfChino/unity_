'use strict'
const http=require('node:http'),{spawn}=require('node:child_process')
const {fs,join,root,read,write,check,id,player,powershell,dotnet}=require('./system.cjs')
const {League,standard}=require('./league.cjs')
function launch(file,args){
 const proc=spawn(file,args,{shell:false,detached:true,stdio:'ignore',windowsHide:false})
 proc.on('error',()=>{});proc.unref()
}
const explorer=target=>launch(join(process.env.SystemRoot||'C:\\Windows','explorer.exe'),[target])
function start(league=new League()){
 const token=id()+id()
 let origin,last=Date.now()
 const server=http.createServer(async(req,res)=>{
  const send=(data,type='application/json',code=200)=>{
   res.writeHead(code,{'Content-Type':type,'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer','Content-Security-Policy':"default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'none'; style-src 'self' 'unsafe-inline'; form-action 'none'"})
   res.end(type==='application/json'?JSON.stringify(data):data)
  }
  try{
   const url=req.url
   check('http://'+req.headers.host===origin,'请从本机启动器打开')
   if(req.method==='GET'){
    if(url==='/')return send(read(join(__dirname,'index.html')),'text/html; charset=utf-8')
    if(url==='/app.js'||url==='/desk.css')return send(read(join(__dirname,url.slice(1))),url.endsWith('js')?'text/javascript; charset=utf-8':'text/css; charset=utf-8')
    if(url==='/Hall.png')return send(fs.readFileSync(join(root,'Assets/Duel/Resources/Duel/Hall.png')),'image/png')
    const art=url.match(/^\/(Dot|Cat|Fish|Val|Verg|Rien)\.png$/)
    if(art)return send(fs.readFileSync(join(root,'Assets/Duel/Resources/Duel',/Dot|Cat|Fish/.test(art[1])?'Operators':'Portraits',art[1]+'.png')),'image/png')
    return send({},'application/json',404)
   }
   if(req.method!=='POST'||url!=='/api'||req.headers.origin!==origin||req.headers['x-duel']!==token)return send({error:'请从联赛大厅重新进入'},'application/json',403)
   last=Date.now()
   let text=''
   req.setEncoding('utf8')
   for await(const chunk of req){text+=chunk;check(text.length<=520000,'提交内容过大')}
   const o=JSON.parse(text)
   if(o.op==='ping')return send({ok:true})
   if(o.op==='init'){
    const seats=standard()
    Object.assign(seats.find(a=>a.code==='Dot'),{provider:'folder',mailbox:'dot'})
    return send({menu:league.api.status(),seats,rooms:league.list(),hasResults:fs.existsSync(join(root,'Octagon','Results','rounds.csv')),player:fs.existsSync(player),dotnet:!!dotnet,pwsh:!!powershell})
   }
   if(o.op==='refresh')return send(league.api.refresh?await league.api.refresh():league.api.status())
   if(o.op==='threads')return send(await league.choices(o.provider))
   if(o.op==='openThread')return send(await league.openThread(o.seat))
   if(o.op==='create')return send(league.view(await league.create(o)))
   const s=league.load(o.id)
   if(o.op==='state'){
    league.syncMail(s)
    return send(league.view(s,o.rev))
   }
   if(o.op==='folder'){
    const a=s.seats.find(a=>a.code===o.code)
    explorer(a&&!s.imported?join(league.dir(s),'players',a.code):s.result?league.results(s):league.dir(s))
    return send({ok:true})
   }
   if(o.op==='watch'){
    const dir=o.boss?join(league.results(s),'Boss'):league.results(s)
    const data=o.boss?s.result.boss:s.result
    check(fs.existsSync(player),'未找到 Windows 独立版播放器')
    check(Number.isSafeInteger(o.round)&&o.round>0&&data?.rows.some(r=>r.replay===o.round),'录像号无效')
    launch(player,['-duelWatch',dir,'-duelRound',String(o.round)])
    return send({ok:true})
   }
   if(o.op==='start'&&league.api.verify){
    const rev=s.rev
    for(const a of s.seats.filter(x=>x.thread))await league.api.verify(a)
    check(rev===s.rev,'阵容已更新，请再确认后发题')
   }
   const result=league.command(o)
   return send(result||league.view(s))
  }catch(e){send({error:String(e.message).slice(-1200)},'application/json',400)}
 })
 return new Promise((resolve,reject)=>{
  server.on('error',reject)
  server.listen(0,'127.0.0.1',()=>{
   origin='http://127.0.0.1:'+server.address().port
   const timer=setInterval(()=>{if(!league.jobs.size&&Date.now()-last>45*60000)server.close()},30000)
   timer.unref();server.on('close',()=>clearInterval(timer))
   resolve({origin,token,server})
  })
 })
}
async function main(){
 if(process.argv.includes('--check')){
  const {origin,token,server}=await start()
  try{
   const r=await fetch(origin+'/api',{method:'POST',headers:{'X-Duel':token,Origin:origin},body:'{"op":"init"}'})
   check(r.ok,'启动检查失败')
   const {menu,player,dotnet,pwsh}=await r.json()
   console.log({node:process.versions.node,player,dotnet,pwsh,clients:menu.routes})
  }finally{server.close()}
  return
 }
 const league=new League(),session=join(league.base,'.active.json')
 if(fs.existsSync(session)){
  try{
   const {origin,token}=JSON.parse(read(session))
   if(/^http:\/\/127\.0\.0\.1:\d+$/.test(origin)&&/^[a-f0-9]{32}$/.test(token)){
    const r=await fetch(origin+'/api',{method:'POST',headers:{'X-Duel':token,Origin:origin},body:'{"op":"ping"}',signal:AbortSignal.timeout(1200),redirect:'error'})
    if(r.ok&&(await r.json()).ok){explorer(origin+'/#'+token);return}
   }
  }catch{}
 }
 const {origin,token,server}=await start(league)
 write(session,JSON.stringify({origin,token}))
 server.on('close',()=>{try{if(JSON.parse(read(session)).token===token)fs.unlinkSync(session)}catch{}})
 explorer(origin+'/#'+token)
}
if(require.main===module)main().catch(e=>{console.error(e.message);process.exitCode=1})
module.exports={start}
