'use strict'
const $=sel=>document.querySelector(sel),main=$('#main'),dlg=$('#dialog')
const token=location.hash.slice(1)
const esc=v=>String(v??'').replace(/[&<>"']/g,t=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[t]))
const roles=['Val','Verg','Rien'],states={ready:'待发题',writing:'收稿中',review:'赛后'}
const face=(a,size='')=>`<span aria-hidden="true" class="face ${size} ${['Dot','Cat','Fish'].includes(a.code)?a.code:''}">${['Dot','Cat','Fish'].includes(a.code)?'':esc(Array.from(a.name)[0])}</span>`
const selected=(a,b)=>a===b?' selected':''
const options=(rows,key)=>rows.map(([v,t])=>`<option value="${esc(v)}"${selected(key,v)}>${esc(t)}</option>`).join('')
const disabled=test=>test?' disabled':''
const clock=t=>new Date(t).toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit',hour12:false})
const button=(act,text,cls='',block=false,code='')=>`<button type="button" class="${cls}" data-act="${act}" data-code="${esc(code)}"${disabled(block)}>${text}</button>`
const route=a=>cfg.menu.routes.find(r=>r.key===a.provider)
const external=a=>['manual','folder'].includes(a.provider)
const desc=a=>a.provider==='manual'?'手动交稿':a.provider==='folder'?(a.mailbox==='dot'?'常驻信箱 · 小 Dot':'文件信箱 · 原会话'):[route(a)?.label,a.thread?'固定 · '+a.thread.slice(-6):'独立会话',a.dshProvider,a.model,a.effort].filter(Boolean).join(' · ')
const find=code=>room.seats.find(a=>a.code===code)
const games=(n,q,draws=1)=>n*(n-1)*9*(q?1:4)*draws
let cfg,roster,room,channel='*',editing,preview,feedKey,feedback,working=false,polling=false,serverOffset=0
const drafts=new Map(),read=new Set(),reveal=new Set()
const notification=$('#toast')
dlg.addEventListener('close',()=>document.body.append(notification))
function toast(t){
 ;(dlg.open?dlg:document.body).append(notification)
 clearTimeout(feedback)
 $('#toast').hidden=false;$('#toast').textContent=t
 feedback=setTimeout(()=>$('#toast').hidden=true,4400)
}
function connected(ok){
 $('#link').textContent=ok?'本机已连接':'连接中断 · 正在重试'
 $('#link').classList.toggle('bad',!ok)
}
async function api(op,args={}){
 let r
 try{
  r=await fetch('/api',{method:'POST',headers:{'Content-Type':'application/json','X-Duel':token},body:JSON.stringify({op,...args})})
 }catch{connected(false);throw Error('联赛服务暂时离线，请重新打开「联赛大厅」')}
 const x=await r.json()
 connected(r.status!==403)
 if(!r.ok)throw Error(x.error||'请求失败')
 return x
}
function modal(title,content,cls=''){
 document.body.append(notification)
 dlg.className=cls
 dlg.innerHTML=`<div class="bar"><h2>${esc(title)}</h2><span class="grow"></span>${button('close','×','close')}</div><div class="inner">${content}</div>`
 if(!dlg.open)dlg.showModal()
}
const defaultTitle=()=>`${new Date().toLocaleDateString('zh-CN',{month:'long',day:'numeric'})} · 八角笼 #${String(cfg.rooms.length+1).padStart(2,'0')}`
function lobby(keep=false){
 dlg.close()
 const previous=room
 room=null
 if(!keep||!previous)roster=structuredClone(cfg.seats)
 else roster=previous.seats.map(({code,name,provider,model,style,effort,dshProvider,thread,threadLabel,mailbox})=>({code,name,provider,model,style,effort,dshProvider,thread,threadLabel,mailbox}))
 main.className='lobby'
 main.innerHTML=`
 <div class="hero">
  <div class="tape">PROJECT DUEL　 /　 OCTAGON SERIES</div>
  <h1>八角笼<span>联赛大厅</span></h1>
  <p>每位选手独立编写三套策略，交换站位，场上见分晓。</p>
  <div class="row">${button('demo','▷　离线试赛','glass',!cfg.dotnet||!cfg.pwsh)}${cfg.hasResults?button('import','导入现有战报 ↗','glass'):''}</div>
  <div class="fighters">${roles.map((r,i)=>`<div><img src="/${r}.png" alt=""><b>0${i+1}　${r.toUpperCase()}</b></div>`).join('')}</div>
 </div>
 <div class="setup">
  <section class="panel">
   <div class="bar"><h2>参赛阵容</h2><small id="count"></small><span class="grow"></span>${button('refresh','↻　刷新模型','bare')}</div>
   <div class="inner"><div id="roster"></div>
   <p class="hint">小 Dot 默认使用常驻信箱，首次邀请后可在原会话说「联赛查信」。其他选手也可在设置里绑定固定对话。</p></div>
  </section>
  <section class="panel"><div class="bar"><h2>赛程设置</h2><span class="grow"></span><b id="games"></b></div>
   <div class="inner form">
    <label>赛事名称<input id="title" maxlength="44" value="${esc(defaultTitle())}"></label>
    <div class="row"><label>交稿时间<select id="timed"><option value="yes">限时 20 分钟</option><option value="no">练习 · 不限时</option></select></label>
    <label>赛制<select id="quick"><option value="no">完整循环赛 · 1 签</option><option value="multi">完整循环赛 · 8 签</option><option value="yes">快速换边赛 · 1 签</option></select></label></div>
    <div class="hint" id="format"></div>
    <label class="check"><input id="auto" type="checkbox">赛后自动圆桌，允许公开比分</label>
    ${button('create','创建赛事　→','cta',!cfg.dotnet||!cfg.pwsh)}
    <small>${!cfg.dotnet||!cfg.pwsh?'未找到 .NET SDK 或 PowerShell 7，请检查组件':'创建只准备题包。进场后由你决定何时发题。'}</small>
   </div>
  </section>
 </div>`
 $('#quick').onchange=counts
 lineUp()
}
function counts(){
 const fast=$('#quick').value==='yes',n=roster.length,draws=$('#quick').value==='multi'?8:1
 $('#games').textContent=games(n,fast,draws)+' 局'
 $('#format').textContent=(fast?'单场景':'双场地 × 双出生点')+' · 每组换边两局 · 对手信息延迟 12 帧'
 $('#count').textContent=n+' / 8'
}
function lineUp(){
 $('#roster').innerHTML=roster.map((a,i)=>`<div class="person">${face(a,'big')}
 <div class="grow cut"><strong>${esc(a.name)}</strong> <small>${esc(a.code)}</small><div class="caption ${route(a)?.ready===false?'warn':''}">${esc(desc(a))}${route(a)?.ready===false?' · 未找到':''}</div></div>
 ${button('seat','设置','',false,i)}${button('remove','移除','bare',roster.length<3,i)}</div>`).join('')+button('add','＋　邀请选手','add',roster.length>=8)
 counts()
}
let binding,choices=[]
const frozen=()=>room&&!room.imported&&room.stage!=='ready'
function bindTo(t){
 binding={thread:t?.id||'',threadLabel:t?.title||''}
 const el=$('#binding')
 if(!el)return
 el.hidden=external({provider:$('#provider').value})
 const career=t?.career
 el.innerHTML=`<div class="row"><strong class="grow">${t?'固定对话':'独立会话'}</strong>
 ${frozen()?'<small>本场已锁定</small>':button('choose',t?'更换对话':'选择固定对话','bare')}${t&&!frozen()?button('unbind','解除','bare'):''}</div>
 ${t?`<div class="boundName">${esc(t.title)}<small>${esc(t.id)}</small></div>
 ${career?`<small class="ok">${esc(career.name)}　${career.games} 届　${career.w} 胜 ${career.d} 平 ${career.l} 负</small>`:''}
 <small>后续提问和稿件都会进入这条会话。圆桌发言先交你审核。</small>`:`<small>${frozen()?'沿用阵容开新赛后可绑定。':'可选已有对话或新建专属对话。独立模式每次从本场记录恢复上下文。'}</small>`}
 <div id="picker" hidden></div>`
}
async function pickThread(){
 const p=$('#provider').value,box=$('#picker')
 box.hidden=false
 box.innerHTML='<small>正在读取本机对话目录…</small>'
 let error=''
 try{choices=await api('threads',{provider:p})}catch(e){choices=[];error=e.message}
 if(!box.isConnected)return
 box.innerHTML=`<div class="row">${button('makeThread','＋ 新建专属对话','light')}<small>会发送一条签到请求</small></div>
 <input type="search" id="lookup" placeholder="搜标题、历史选手或完整 ID">
 <div id="threadList"></div><small>${esc(error||'仅展示本机可识别的会话。请选空闲的比赛专用对话，避免带入工作资料。')}</small>`
 function draw(){
  const q=$('#lookup').value.trim().toLowerCase()
  $('#threadList').innerHTML=choices.map((t,i)=>{
   const c=t.career
   if(![t.title,t.id,c?.name,c?.code].join(' ').toLowerCase().includes(q))return ''
   return `<button data-act="selectThread" data-code="${i}" class="threadRow ${t.id===binding.thread?'active':''}" ${disabled(t.blocked)}>
   <strong>${esc(t.title)}</strong>
   ${c?`<small class="ok">${esc(c.name)} · 出战 ${c.games} 届　${c.w} 胜 ${c.d} 平 ${c.l} 负</small>`:''}
   <small>${esc(new Date(t.at).toLocaleString('zh-CN'))}　${esc(t.id.slice(-12))}</small>
   ${t.blocked?`<small class="warn">${esc(t.blocked)}</small>`:''}</button>`
  }).join('')||'<small>没有匹配的本机会话</small>'
 }
 $('#lookup').oninput=draw;draw();$('#lookup').focus()
}
function editor(a,index){
 editing={...a,index}
 const locked=room?' disabled':''
 modal(room?'选手设置':index===roster.length?'邀请选手':'编辑选手',`<div class="form">
 <div class="row">${face(a,'big')}<label>选手名<input id="name" value="${esc(a.name)}" maxlength="22"${locked}></label><label>脚本代号<input id="code" value="${esc(a.code)}" maxlength="24"${locked}></label></div>
 <label>接入方式<select id="provider"${disabled(frozen()&&a.thread)}>${options([...cfg.menu.routes.map(r=>[r.key,r.label+(r.ready?'':' · 未找到')]),['folder','文件信箱 · 原来的 Dot 或其他会话'],['manual','手动交稿']],a.provider)}</select></label>
 <div class="form" id="models"></div>
 <div id="binding"></div>
 <label>打法与个性<textarea id="style" maxlength="400" placeholder="例如，擅长近身压迫，特别留意平台边缘。">${esc(a.style)}</textarea></label>
 ${button('save','保存设置','cta')}</div>`)
 $('#provider').onchange=()=>{models({});bindTo(null)}
 models(a)
 bindTo(a.thread?{id:a.thread,title:a.threadLabel}:null)
}
function models(a){
 const p=$('#provider').value,providers=cfg.menu.providers
 if(p==='folder'){
  $('#models').innerHTML=(editing.code==='Dot'&&!room?.imported?`<label class="check"><input id="dotHome" type="checkbox" ${editing.mailbox==='dot'?'checked':''} ${disabled(frozen())}>使用小 Dot 的常驻信箱与跨届手记</label>`:'')+'<small>请将邀请发给能读写本机文件的原会话。可以先签到再发题，后续需对方主动查信。大厅自动收取回信和脚本。</small>'
  return
 }
 if(p==='manual'){$('#models').innerHTML='<small>发题后，打开本席题包。收到三份 .cs 文件后一次导入。</small>';return}
 $('#models').innerHTML=(p==='deepseek'&&providers.length?`<label>供应商<select id="source">${options([['','DeepSeek 官方'],...providers.map(d=>[d.id,d.label])],a.dshProvider)}</select></label>`:'')+'<div class="row" id="pair"></div>'
 function modelFields(pref){
  const vendor=providers.find(d=>d.id===$('#source')?.value)
  const list=vendor?.models||cfg.menu.models[p]||[]
  $('#pair').innerHTML=`<label>模型${list.length?`<select id="model">${options([...(vendor?[]:[['','跟随客户端默认']]),...list.map(m=>[m.id,m.label])],pref.model)}</select>`:`<input id="model" value="${esc(pref.model)}" placeholder="默认模型，或输入 ID">`}</label><label>思考强度<select id="effort"></select></label>`
  function strengths(value){
   const m=list.find(m=>m.id===$('#model').value)
   $('#effort').innerHTML=options([['','默认'],...(m?.efforts||cfg.menu.efforts[p]||[]).map(x=>[x,({low:'低',medium:'中',high:'高',xhigh:'很高',max:'最高',off:'关',none:'无'})[x]||x])],value)
  }
  strengths(pref.effort);$('#model').onchange=()=>strengths('')
 }
 if($('#source'))$('#source').onchange=()=>modelFields({})
 modelFields(a)
}
function settings(){
 return {...binding,mailbox:$('#dotHome')?.checked&&$('#code').value.trim()==='Dot'?'dot':'',name:$('#name').value.trim(),code:$('#code').value.trim(),provider:$('#provider').value,model:$('#model')?.value.trim()||'',effort:$('#effort')?.value||'',dshProvider:$('#source')?.value||'',style:$('#style').value.trim()}
}
function enter(data){
 dlg.close()
 room=data;channel='*';feedKey=''
 main.className='desk'
 main.innerHTML=`<div class="bar match"><h2>${esc(room.title)}</h2><small>${room.imported?'历史战报':room.demo?'离线演练':room.timed?'20 分钟限时':'不限时练习'}</small><div class="grow"></div>${button('copy','沿用阵容开新赛','bare')}</div>
 <div class="floor">
  <section class="panel seats"><div class="bar"><h3>会话</h3><div class="grow"></div><small>裁判视角</small></div><div id="people"></div></section>
  <section class="panel chat">
   <div class="bar" id="heading"></div>
   <div id="feed" aria-live="polite"></div>
   <div class="compose"><div id="shortcuts"></div><textarea id="chat" rows="2" maxlength="1200"></textarea>
    <div class="row"><small id="scope" class="grow"></small>${button('note','仅留言')}${button('ask','发送','cta')}</div>
   </div>
  </section>
  <section class="panel tasks"><div class="bar"><h3>裁判台</h3><div class="grow"></div>${button('folder','文件夹 ↗','bare')}</div>
  <div class="inner" id="tasks"></div></section>
 </div>`
 $('#chat').oninput=()=>drafts.set(room.id+channel,$('#chat').value)
 $('#chat').onkeydown=e=>{if(e.key==='Enter'&&!e.shiftKey&&!e.isComposing&&e.keyCode!==229){e.preventDefault();($('#ask').hidden?main.querySelector('[data-act=note]'):$('#ask')).click()}}
 main.querySelector('[data-act=ask]').id='ask'
 apply(data)
}
function apply(data){
 if(!room||data.id&&data.id!==room.id||data.rev&&data.rev<room.rev)return
 serverOffset=data.now-Date.now()
 if(data.same&&JSON.stringify(data.busy)===JSON.stringify(room.busy))return
 room=data.same?{...room,busy:data.busy}:data
 paint()
}
const busy=k=>room.busy.find(j=>j.key===k)
const elapsed=ms=>[Math.floor(ms/60000),Math.floor(ms%60000/1000)].map(x=>String(x).padStart(2,'0')).join(':')
function tick(){
 if(!room)return
 document.querySelectorAll('[data-time]').forEach(el=>{
  const diff=Number(el.dataset.time)-Date.now()-serverOffset
  const over=diff<=0&&!el.hasAttribute('data-up')
  el.textContent=over?'已到时':elapsed(Math.abs(diff))
  el.classList.toggle('warn',over||diff>0&&diff<120000)
 })
}
function paint(){
 const s=room,review=!!s.result,pub=channel==='*',writing=s.stage==='writing'
 const eligible=s.seats.filter(a=>!external(a))
 const target=find(channel),msgs=s.messages.filter(m=>m.channel===channel)
 const changed=feedKey!==s.id+channel
 const feed=$('#feed'),tail=feed.scrollHeight-feed.scrollTop-feed.clientHeight<80
 if(changed){
  feedKey=s.id+channel
  $('#chat').value=drafts.get(feedKey)||''
 }
 for(const m of msgs)read.add(m.id)
 const locked=!!s.pending||s.busy.some(j=>j.key.startsWith('@'))
 const responding=locked||(pub?!!s.busy.length:!!busy(channel))
 const canAsk=pub?!!eligible.length:!external(target)
 const label=pub?review?'赛后圆桌':'全员通知':'私聊 · '+target.name
 const unread=c=>{
  const n=s.messages.filter(m=>m.channel===c&&!read.has(m.id)&&m.from!=='@me').length
  return n?`<i class="badge">${n}</i>`:''
 }
 $('#people').innerHTML=`<button data-act="channel" data-code="*" class="contact ${pub?'active':''}"><span class="face all">#</span>${review?'赛后圆桌':'全员通知'}${unread('*')}</button>`+
 s.seats.map(a=>`<button class="contact ${channel===a.code?'active':''}" data-act="channel" data-code="${esc(a.code)}">${face(a)}<span class="grow cut">${esc(a.name)}<small>${esc(busy(a.code)?'处理中':a.status)}</small></span>${unread(a.code)}</button>`).join('')
 $('#heading').innerHTML=`<h3>${esc(label)}</h3><div class="grow"></div>`+(pub?`<small>${review?'公开 · 顺序发言':'回复单独送达'}</small>`:`<small class="cut">${esc(desc(target))}</small>`+(s.demo?'':button('edit','设置','bare',responding,target.code)))
 feed.innerHTML=msgs.map(m=>{
  const me=m.from==='@me',a=find(m.from)
  if(m.system)return `<div class="system">${esc(m.text)}</div>`
  return `<div class="msg ${me?'mine':''}">${a?face(a):''}<div><small>${me?'我 · 裁判':esc(a?.name||m.from)}　${clock(m.at)}</small><div class="bubble">${esc(m.text)}</div></div></div>`
 }).join('')||`<div class="empty">${face(target,'big')}<h3>${esc(target.name)}</h3>只有你和这位选手能看到这里的消息。<br>发题前可交代打法，赛后可以单独复盘。</div>`
 if(changed||tail)feed.scrollTop=feed.scrollHeight
 const shortcuts=review?['哪里最值得回看？','各自总结一下得失']:['这次想用什么打法？','注意对手信息有 12 帧延迟']
 const prev=changed?'':$('#who')?.value
 $('#shortcuts').innerHTML=(pub&&review&&eligible.length?`<select aria-label="邀请发言" id="who">${options([['','全员轮流'],['@pair','录像双方'],...eligible.map(a=>[a.code,a.name])],prev)}</select>`:'')+shortcuts.map(t=>button('quick',t,'pill')).join('')
 $('#chat').placeholder=(pub?'发给所有选手':'仅发给 '+target.name)+' · Shift + Enter 换行'
 const mail=target?.provider==='folder'
 $('#scope').textContent=locked?'任务进行中':mail?'需对方主动查信':responding?'留言下次读取':review?'聊天可能揭晓比分':pub?'赛前独立回复':'聊天不改稿'
 const send=$('#ask')
 send.disabled=!!responding||!canAsk
 send.hidden=!canAsk
 send.textContent=pub?(review?'邀请发言':'通知并问询'):'私聊发送'
 main.querySelector('[data-act=note]').disabled=locked
 main.querySelector('[data-act=note]').textContent=mail?'写入信箱':'仅留言'
 const count=s.seats.filter(a=>a.ok).length
 const n=s.result?.rows.length||games(s.seats.length,s.quick,s.draws)
 $('#tasks').innerHTML=`${s.pending?button('moderate','审核发言 · '+esc(find(s.pending.code).name),'cta wide cut',!!busy('@round')):''}<div class="stat"><small>${review?'已完赛':s.stage==='ready'?'等待开场':busy('@cup')?'裁判对战中':'编译通过 '+count+' / '+s.seats.length}</small><div><b>${n}</b> 局</div></div>
 ${s.hasBoss?`<small>另有 Boss 挑战 ${s.seats.length*72} 局 · 单列成绩</small>`:''}
 ${review?button('report','查看战报与录像　→','cta wide'):writing?button('fight',s.demo?'运行样例赛':'审核并开赛','cta wide',!!s.busy.length||count!==s.seats.length):button('start',s.demo?'开始演练':'一键发题','cta wide',!!s.busy.length)}
 <p class="hint">${review?'讨论时会发送比分统计，私聊可附带本人稿件。':writing?'每人三稿。私聊提出建议后，点「重交」让选手改稿。':'发题后各席同步开始。'+(s.demo?'本次使用本地示例。':'将调用所选客户端，消耗相应额度。')}</p>
 ${s.busy.map(j=>`<div class="running"><span>${esc(j.label)}　<time data-up data-time="${j.at}"></time></span>${button('stop','停止','bare warn',false,j.key)}</div>`).join('')}
 ${s.seats.map(a=>{
  const block=!!busy(a.code)||locked
  const expired=a.deadline&&a.deadline<=Date.now()+serverOffset
  return `<div class="task">
  <div class="row"><strong class="cut">${esc(a.name)}</strong><small class="${a.ok?'ok':a.problem?'warn':''}">${esc(a.status)}</small>
  <div class="grow"></div>${writing&&a.deadline?`<time data-time="${a.deadline}"></time>`:''}</div>
  <small class="caption">${esc(s.demo?'离线样例':desc(a))}</small>
  ${a.problem?button('problem','查看异常 ↗','bare warn',false,a.code):''}
  <div class="tools">${a.hash?button('files','查看稿件','',false,a.code):''}
  ${!s.imported?button('folder','题包','',false,a.code):''}
  ${writing&&!s.demo?button('upload','导入','',block||expired,a.code):''}
  ${writing&&!external(a)?button('retry',a.hash?'重交':'重试','',block||expired,a.code):''}
  ${a.provider==='folder'?button('invite','信箱邀请','active',false,a.code):''}
  ${!s.demo?button('edit','设置','',block,a.code):''}</div>
  </div>`
 }).join('')}
 ${s.autoTalk&&!review?'<small>已开启赛后自动圆桌</small>':''}`
 tick()
}
const caution='<p class="warning">将以当前 Windows 用户权限运行这些 C# 代码。编译通过不能保证安全，请先核对源码，只运行可信稿件。</p>'
function sourceTab(role){
 $('#sourceText').textContent=preview.files[role]
 dlg.querySelectorAll('[data-act=tab]').forEach(el=>el.classList.toggle('active',el.dataset.code===role))
}
function report(boss=false){
 const data=boss?room.result.boss:room.result,unlocked=reveal.has(room.id+(boss?'-boss':''))
 const standings=arr=>arr.map((v,i)=>`<div class="rank"><small>${String(i+1).padStart(2,'0')}</small>${find(v.code)?face(find(v.code)):''}<strong class="grow cut">${esc(find(v.code)?.name||v.code)}</strong><span><b>${v.w}</b> 胜　${v.d} 平　${v.l} 负</span></div>`).join('')
 modal(boss?'Boss 挑战 · 不计入正赛':'赛事战报',`<div class="row report-head"><span class="grow">${data.rows.length} 局　·　${data.rows.filter(r=>r.replay).length} 段录像</span>${room.result.boss?button(boss?'report':'boss',boss?'返回正赛':'Boss 挑战'):''}${button('reveal',unlocked?'隐藏比分':'揭晓比分',unlocked?'':'cta',false,boss?'boss':'')}</div>
 ${boss?'<p>守擂方为小 Dot 的瓦伦希娜、维吉里乌斯和里恩。每份新稿对每位 Boss 打四种场景，左右各一次。统一使用正赛首签。</p>':''}
 ${unlocked?`<div class="board">${standings(data.table)}<details><summary>分角色战绩</summary>${standings(data.fighters)}</details></div>`:''}
 ${boss&&unlocked?bossScores(data.rows):''}
 <div class="row filters"><input id="filter" placeholder="搜索脚本、种子或 #录像号"><select id="stage">${options([['','全部场地'],...Array.from(new Set(data.rows.map(r=>r.stage)),x=>[x,x])])}</select></div>
 <small>${data.both?'首局与换边分别录像，复盘时自动配对。':'每条对应两局换边，只保留第一局录像。'}${cfg.player?'':'本机没有 Windows 播放器。'}</small>
 <div id="bouts"></div>`,'large')
 function rows(){
  const q=$('#filter').value.toLowerCase().trim(),stage=$('#stage').value
  $('#bouts').innerHTML=data.rows.map((r,i)=>{
   if(!r.replay||stage&&r.stage!==stage)return ''
   if(q.startsWith('#')?Number(q.slice(1))!==r.replay:!(r.a+' '+r.b+' '+(r.seed??'')).toLowerCase().includes(q))return ''
   const label=i%2?'换边':'首局'
   const summary=x=>`${esc(x.win==='平局'?x.win:x.win==='P1'?x.a:x.b)}${x.win==='平局'?'':' 胜'} · ${x.hp.join(' / ')} HP · ${x.frames} 帧`
   return `<div class="bout"><small>#${String(r.replay).padStart(3,'0')}</small>
    <div class="grow"><b>${esc(r.a)}</b>　<em>VS</em>　<b>${esc(r.b)}</b><small>${esc(r.stage)} · ${esc(r.start)}${data.both?' · '+label:''}${r.seed==null?'':' · 种子 '+esc(r.seed)}</small>
    ${unlocked?`<small>${label}　${summary(r)}</small>`:''}${unlocked&&!data.both?`<small>换边　${summary(data.rows[i+1])}</small>`:''}</div>
    ${boss?'':button('discuss','复盘','',false,r.replay)}${button(boss?'watchBoss':'watch','▷ 回放','',!cfg.player,r.replay)}</div>`
  }).join('')||'<p>没有匹配的录像</p>'
 }
 $('#filter').oninput=rows;$('#stage').onchange=rows;rows()
}
function bossScores(rows){
 const pairs=new Map()
 for(const r of rows){
  const reverse=r.a.startsWith('BossDot')&&roles.includes(r.a.slice(7))
  const [pilot,guard]=reverse?[r.b,r.a]:[r.a,r.b]
  if(!pairs.has(pilot))pairs.set(pilot,{})
  const score=pairs.get(pilot)[guard]??=[0,0,0]
  score[r.win==='平局'?1:r.win===(reverse?'P2':'P1')?0:2]++
 }
 return '<div class="guardScores"><table><thead><tr><th>新稿 · 胜 / 平 / 负</th><th>瓦伦希娜</th><th>维吉里乌斯</th><th>里恩</th></tr></thead><tbody>'+
   [...pairs].map(([id,v])=>'<tr><th>'+esc(id)+'</th>'+roles.map(role=>'<td>'+v['BossDot'+role].join(' / ')+'</td>').join('')+'</tr>').join('')+'</tbody></table></div>'
}
async function history(){
 cfg=await api('init')
 modal('历史赛事',cfg.rooms.map(s=>`<button class="history" data-act="load" data-code="${s.id}"><span class="grow">${esc(s.title)}<small>${esc(new Date(s.updated).toLocaleString())}${s.demo?' · 离线样例':''}</small></span><b>${states[s.stage]}　→</b></button>`).join('')||'还没有赛事。')
}
function checkOptions(a){
 if(!a.name||!/^\p{L}[\p{L}\p{Nd}_]{0,23}$/u.test(a.code))throw Error('请填名字，代号以字母或汉字开头，只含字母、数字、汉字或下划线。')
 if(roster.some((b,i)=>editing.index!==i&&['name','code'].some(k=>a[k].toLowerCase()===b[k].toLowerCase())))throw Error('选手名和代号不能重复')
}
async function act(el){
 const {act:key,code}=el.dataset,a=room&&find(code)
 const cmd=async(op,extra={})=>api(op,{id:room.id,code,...extra})
 async function update(op,extra){
  const s=await cmd(op,extra)
  apply(s);dlg.close()
 }
 switch(key){
  case 'close':dlg.close();break
  case 'home':case 'new':case 'copy':
   cfg=await api('init');lobby(key==='copy');break
  case 'history':await history();break
  case 'load':enter(await api('state',{id:code}));break
  case 'refresh':
   cfg.menu=await api('refresh');lineUp();toast(cfg.menu.notice||'模型菜单已刷新');break
  case 'seat':editor(roster[+code],+code);break
  case 'edit':editor(a);break
  case 'remove':roster.splice(+code,1);lineUp();break
  case 'add':{
   let n=roster.length+1
   while(roster.some(a=>a.code==='AI'+n))n++
   editor({name:'选手 '+n,code:'AI'+n,provider:'codex'},roster.length);break
  }
  case 'choose':await pickThread();break
  case 'selectThread':bindTo(choices[Number(code)]);break
  case 'unbind':bindTo(null);break
  case 'makeThread':{
   const v=settings()
   if(!room)checkOptions(v)
   const box=$('#picker')
   el.textContent='正在签到…'
   try{
    const t=await api('openThread',{seat:v})
    if(box.isConnected&&dlg.open){bindTo(t);toast('专属对话已创建，请保存设置')}
   }finally{el.textContent='＋ 新建专属对话'}
   break
  }
  case 'moderate':{
   const d=room.pending
   modal('圆桌待审 · '+find(d.code).name,`<p>这条发言来自固定对话。请确认没有带出私聊或不想公开的内容。</p><pre>${esc(d.text)}</pre>
   <div class="tools">${button('publish','公开并继续','cta',false,d.id)}${button('skip','略过并继续','',false,d.id)}${button('end','丢弃并结束本轮','',false,d.id)}</div>`)
   break
  }
  case 'publish':case 'skip':case 'end':await update('moderate',{draft:code,publish:key==='publish',end:key==='end'});break
  case 'save':{
   const v=settings()
   if(!room&&v.thread&&roster.some((r,i)=>i!==editing.index&&r.thread===v.thread&&r.provider===v.provider))throw Error('同一对话只能绑定一个席位')
   if(room)await update('edit',{code:v.code,seat:v})
   else{checkOptions(v);roster[editing.index]=v;dlg.close();lineUp()}
   break
  }
  case 'demo':case 'create':case 'import':{
   const title=key==='demo'?'离线演练 · 三席九稿':key==='import'?'本机战报 · '+new Date().toLocaleDateString():$('#title').value
   const args=key==='create'?{seats:roster,timed:$('#timed').value==='yes',quick:$('#quick').value==='yes',draws:$('#quick').value==='multi'?8:1,autoTalk:$('#auto').checked}:{[key]:true}
   enter(await api('create',{title,...args}))
   break
  }
  case 'channel':channel=code;paint();break
  case 'quick':$('#chat').value=el.textContent;$('#chat').oninput();$('#chat').focus();break
  case 'note':case 'ask':{
   const text=$('#chat').value
   if(!text.trim()){$('#chat').focus();return}
   const result=await cmd('message',{text,channel,reply:key==='ask',who:$('#who')?.value||''})
   if($('#who')?.value==='@pair')$('#who').value=''
   if($('#chat').value===text){$('#chat').value='';drafts.delete(feedKey)}
   apply(result);$('#feed').scrollTop=$('#feed').scrollHeight
   break
  }
  case 'start':await update(key);break
  case 'folder':await cmd(key);break
  case 'invite':{
   const invite=await cmd('invite')
   if(invite.permanent&&!invite.active){
    modal('切换小 Dot 的常驻入口',`<div class="form"><p>固定入口目前指向其他赛事。切到「${esc(room.title)}」后，其他赛事的稿件和信件仍会保留。</p>${button('pointDot','切到本届并查看邀请','cta',false,code)}</div>`)
    break
   }
   modal('给 '+a.name+' 的信箱邀请',`<div class="form"><p>${invite.permanent?'固定入口已指向本届。第一次把邀请给原来的小 Dot，以后只要提醒她「联赛查信」。':'把邀请发到你原来的对话。对方需要能读写本机文件，收到后主动查信。'}请保持本场页面打开。</p>
    <textarea id="letter" readonly rows="7">${esc(invite.text)}</textarea>
    ${button('copyLetter','复制邀请','cta')}<small>大厅会自动收取新编号的回信。不会替你发送邀请或唤醒对方。</small></div>`)
   break
  }
  case 'pointDot':await update('pointDot');await act({dataset:{act:'invite',code}});break
  case 'copyLetter':{
   const letter=$('#letter')
   letter.select()
   try{await navigator.clipboard.writeText(letter.value);toast('邀请已复制')}catch{toast('已选中邀请，可按 Ctrl+C 复制')}
   break
  }
  case 'stop':await update(key,{task:code});break
  case 'watchBoss':
  case 'watch':await cmd('watch',{round:Number(code),boss:key==='watchBoss'});break
  case 'discuss':{
   dlg.close();channel='*';paint()
   if($('#who'))$('#who').value='@pair'
   const chat=$('#chat')
   chat.value='#'+code+' '+(chat.value.replace(/^#\d+\s*/,'')||'请双方结合首局和换边数据，说说哪一次取舍最值得改？')
   chat.oninput();chat.focus();break
  }
  case 'report':report();break
  case 'boss':report(true);break
  case 'reveal':{
   const id=room.id+(code==='boss'?'-boss':'')
   if(reveal.has(id))reveal.delete(id);else reveal.add(id)
   report(code==='boss');break
  }
  case 'problem':modal(a.name+' · 反馈','<pre>'+esc(a.problem)+'</pre>');break
  case 'retry':await update(key,{hash:a.hash});break
  case 'upload':
   preview={hash:a.hash}
   modal('导入 '+a.name+' 的三稿',`<p>同时选中以下三个 UTF-8 文件，提交后将替换本届该席的稿件。</p>
    <pre>${roles.map(r=>esc(code+r)+'.cs').join('\n')}</pre>
    <input id="upload" type="file" multiple accept=".cs"><br><br>${button('submit','导入并编译','cta',false,code)}`)
   break
  case 'submit':{
   const input=Array.from($('#upload').files),files={}
   if(input.length!==3)throw Error('请选择三份 .cs 文件')
   for(const r of roles){
    const f=input.find(x=>x.name===code+r+'.cs')
    if(!f||f.size>195000)throw Error('请检查文件 '+code+r+'.cs 的名称和大小')
    files[r]=await f.text()
   }
   await update(key,{files,hash:preview.hash});break
  }
  case 'files':{
   const files=await cmd('files')
   preview={...files,approval:dlg.open&&!!$('#approval')}
   modal(a.name+' · 交稿',`<p><small>发题 ${clock(a.start)}　收稿 ${clock(a.sent)}　用时 ${elapsed(a.sent-a.start)}　版本 ${files.hash.slice(0,10)}</small></p>
    <div class="tools">${roles.map(r=>button('tab',esc(code+r)+'.cs','',false,r)).join('')}</div>
    <pre id="sourceText"></pre>${a.test?`<details><summary>自测明细</summary><pre>${esc(a.test)}</pre></details>`:''}
    ${preview.approval?button('fight','← 返回核对','cta'):a.ok&&room.stage==='writing'?caution+button('test','信任这三稿并自测 168 局','cta',!!room.busy.length,code):''}`,'large')
   sourceTab(roles[0]);break
  }
  case 'tab':sourceTab(code);break
  case 'test':await update('test',{trust:preview.hash});break
  case 'fight':{
   preview={trust:Object.fromEntries(room.seats.map(a=>[a.code,a.hash]))}
   if(room.demo){await update('fight',preview);break}
   modal('开赛前核对',`<div id="approval">${room.seats.map(a=>`<div class="rank">${face(a)}<strong class="grow">${esc(a.name)}</strong><small>${a.hash.slice(0,10)}</small>${button('files','查看稿件','',false,a.code)}</div>`).join('')}</div>${caution}${button('approve','信任以上全部稿件，开赛','cta wide')}`)
   break
  }
  case 'approve':await update('fight',{trust:preview.trust});break
 }
}
document.addEventListener('click',async event=>{
 const el=event.target.closest('[data-act]')
 if(!el||el.disabled||working)return
 working=true
 const wait=setTimeout(()=>document.body.classList.add('waiting'),250)
 try{await act(el)}catch(e){toast(e.message)}
 finally{clearTimeout(wait);working=false;document.body.classList.remove('waiting')}
})
async function poll(){
 if(working||polling||!room)return
 polling=true
 const old=room
 try{
  const x=await api('state',{id:old.id,rev:old.rev})
  if(!working&&room===old)apply(x)
 }catch(e){connected(false)}
 finally{polling=false}
}
async function init(){
 cfg=await api('init')
 if(cfg.rooms.length)enter(await api('state',{id:cfg.rooms[0].id}))
 else lobby()
 setInterval(tick,500);setInterval(poll,1100)
}
init().catch(e=>{main.textContent=e.message+'。请双击 Octagon 下的「联赛大厅」重试。'})
