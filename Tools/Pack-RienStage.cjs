// 从本机试招页已经整理过的原始图层、分镜和模组原图生成正式资源。
// node Tools/Pack-RienStage.cjs <伙伴模组目录> <新的目标文件> [独立试招目录]
// 仅更新演出时需要运行。运行游戏和打包都只读取 StreamingAssets/Rien/Stage.bytes。
'use strict'
const fs = require('node:fs'), path = require('node:path')
const [, , mod, out, trial = path.resolve(__dirname, '../UserSettings/RienTrial')] = process.argv
if (!mod || !out || fs.existsSync(out)) throw Error('请提供素材目录和未使用的目标文件路径')
const read = file => fs.readFileSync(path.resolve(trial, file), 'utf8')
const { arms, furiosoBeat } = require(path.resolve(trial, 'rules.js'))
const [pictures, data] = read('sprites.js').split('const effects=')
const textures = Object.assign({}, ...JSON.parse('[' + pictures.slice(pictures.indexOf('{'), pictures.lastIndexOf('}') + 1) + ']'))
const { moves, frames, unmask, short } = JSON.parse(data.trim().replace(/;$/, ''))
const blobs = [], files = [], ids = new Map()
let offset = 0
function add(key, config = {}, png = Buffer.from(textures[key], 'base64')) {
    if (ids.has(key)) return ids.get(key)
    if (png.readUInt32BE(0) !== 0x89504e47) throw Error('无效纹理 ' + key)
    const width = png.readUInt32BE(16), height = png.readUInt32BE(20)
    const id = files.length
    ids.set(key, id)
    files.push({key, offset, length:png.length, px:width/2, py:height/2, ppu:1, ...config})
    blobs.push(png)
    offset += png.length
    return id
}
const body = (key, x, y, ppu = 1, png = Buffer.from(textures[key], 'base64')) =>
    add(key, {px:x ?? png.readUInt32BE(16)/2, py:y, ppu}, png)
for (const name of ['mask','open']) body(name,null,0,Buffer.from(textures[name],'base64').readUInt32BE(20)/474)
for (const [type, x, mask, open] of [
    ['stun',145,'dmg_#3941','dmg'], ['guard',235,'gud','gud_#6990'],
    ['evade',75,'miss_#4351','miss_#9338'], ['move',159,'move','move_#4196']
]) {
    for (const [form, name] of [['mask',mask],['open',open]])
        body(type+form,x,1,469/474,fs.readFileSync(path.join(mod,'resource/sd/左脸/基础动作',name+'.png')))
}
for (const key of ['face','grin','smile',...Object.keys(textures).filter(k=>/^i\d+f[01]$/.test(k))]) add(key)
const aura = Array.from({length:109},(_,i)=>add('aura'+i))
const un = unmask.map(([t, , x], i)=>{
    const key='un'+i
    return { t, file:body(key,x,Buffer.from(textures[key],'base64').readUInt32BE(20)-450,469/474) }
})
add('unlock',{},Buffer.from(read('trial.js').match(/unlockImage\.src='data:image\/png;base64,([^']+)'/)[1],'base64'))
const clips = [], regular = [], finale = [], fx = []
const clipKeys = Object.keys(moves), fxKeys = Object.keys(frames).filter(id=>!id.startsWith('p'))
for (const id of fxKeys) {
    const seq = frames[id].map(([x,y,w,h],i)=>w&&h ? add(id+'_'+i,{x:x+w/2,y:-y-h/2}) : -1)
    fx.push({seq})
}
for (const key of clipKeys) {
    const m = moves[key]
    const art = m.art.map(({t,end,lane,id,px,py,ppu})=>{
        const [, , w,h]=frames[id][0]
        const file = lane===0 ? body(id+'_0',px,py,2*ppu/(474*81/184)) :
            add(id+'_0',{x:w/2-px,y:h/2-py,ppu:2*ppu/(474*81/184)})
        return {t,end,lane,file}
    })
    const layers = m.layers.map(({id,...props})=>{
        const index=fxKeys.indexOf(id)
        if (index<0) throw Error('特效未找到 ' + id)
        return { ...props,index }
    })
    clips.push({key,art,layers,end:m.end,first:m.first,rift:m.rift})
}
for (const open of [false,true]) for (const arm of arms) {
    for (const code of arm.codes) regular.push(clipKeys.indexOf((open?'1348-':'1347-')+code))
    for(let k=0;k<6;k++){
        const last = {i:8, code:k===4?'S3-1':k===5?'S3-3':''}
        const b = furiosoBeat(open,arm.index,k===0?0:k<3?1:8,k===2,last,moves)
        const beats = moves[b.id].beats.filter(v=>v.t>=b.from-1e-5&&v.t<b.end-1e-6)
        finale.push({index:clipKeys.indexOf(b.id),start:b.from,end:b.end,prep:b.prep,
            first:beats[0].t,impact:beats[beats.length-1].t})
    }
}
if (regular.length!==54 || regular.includes(-1) || finale.length!==108 || finale.some(p=>p.index<0)) throw Error('动作索引不完整')
const header=Buffer.from(JSON.stringify({files,un,aura,short:short.map(([t,v])=>({t,v})),fx,clips,regular,finale}))
const signature=Buffer.alloc(8)
signature.write('RNS1')
signature.writeUInt32LE(header.length,4)
const fd = fs.openSync(out,'wx')
try {
    for (const block of [signature,header,...blobs]) fs.writeFileSync(fd,block)
} finally { fs.closeSync(fd) }
console.log(clips.length+' clips, '+files.length+' PNG, '+fs.statSync(out).size+' bytes')
