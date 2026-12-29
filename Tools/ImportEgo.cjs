// node Tools/ImportEgo.cjs D:\rengejieti  (requires sharp in NODE_PATH)
// Input: user mod, master ed5bd2d902896892e401b52415ad4453e4457468.
// Keep original pivots, tracks and hit marks. Only the texture resolution changes.
'use strict'
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')
if (!process.argv[2]) throw Error('Specify the rengejieti checkout')
const source = path.join(process.argv[2], 'mods/维吉尔/resource')
const art = path.join(source, 'vfx/vergilius')
const output = path.resolve(__dirname, '../Assets/Duel/Resources/Duel/Ego')
const json = file => JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''))
const materials = json(path.join(art, 'materials.json'))
const gaits = json(path.join(art, 'ego-move/index.json'))
const manifest = {pages:[], frames:[], clips:[], boards:[]}
const pictures = []
function picture(file, pivot, ratio=1, region) {
    const image = fs.readFileSync(path.join(art, file))
    const [left,top,w,h] = region || [0,0,image.readUInt32BE(16),image.readUInt32BE(20)]
    const [x,y] = pivot || [w/2,h/2]
    const width = Math.round(w*ratio), height = Math.round(h*ratio)
    manifest.frames.push({width,height,px:x/w,py:1-y/h,ppu:width/w})
    pictures.push({image,region,left,top,w,h,ratio,index:pictures.length})
}
function clip(name, sources, fps=0) {
    if (manifest.clips.some(x=>x.name===name)) throw Error('Duplicate clip '+name)
    manifest.clips.push({name,first:pictures.length,count:sources.length,fps})
    for (const args of sources) picture(...args)
}
const poses = new Set(['ego-brace','ego-idle','ego-sink'])
const effects = new Set()
const frame = seconds => Math.round(seconds*30)
for (const id of [887406,887407,887408,887409,887419,-2]) {
    const {board:b} = json(path.join(source,'skills',id+'.json'))
    const actor=b.actors.left
    const cues = id===-2 ? [] : [actor,...actor.cues].map(c=>{
        const name=c.action.replace(/^vg_/,'')
        if (name.startsWith('ego-') || name==='trail') poses.add(name)
        return {at:frame(c.at),name}
    })
    // The stage already draws both fighters' shadows. Keep every authored FX track.
    const layers=b.layers.filter(x=>x.asset!=='vg-shadow').map(x=>{
        const name=x.asset.replace(/^vg-/,'')
        effects.add(name)
        const {x:dx,y,size,angle,opacity,behind,flipX,flipY,scaleX,scaleY,travelX,travelY,turn,playbackRate}=x
        return {name,side:x.side,start:frame(x.start),duration:frame(x.duration),
                motionTime:frame(x.motionTime),x:dx,y,size,angle,opacity,behind,flipX,flipY,
                scaleX,scaleY,travelX,travelY,turn,playbackRate}
    })
    manifest.boards.push({id,duration:frame(b.duration),hits:b.hits.map(frame),cues,layers})
}
for (const name of poses) clip(name,[['poses/'+name+'.png',materials.poses[name]]])
for (const [name,gait] of Object.entries(gaits.clips))
    clip(name,gait.frames.map(f=>['ego-move/'+f.file,[f.x,f.y],.74]),gait.fps)
const {torso,mantle,file}=gaits.idle, idle=path.join('ego-move',file)
clip('torso',[[idle,[torso.x,torso.y],1,torso.rect]])
clip('mantle',mantle.rects.map(r=>[idle,[mantle.x*r[2]/mantle.size,mantle.y*r[3]/mantle.size],1,r]),gaits.idle.fps)
for (const name of effects) {
    const [,count,fps]=materials.effects[name]
    clip(name,Array.from({length:count},(_,i)=>['fx/'+name+'-'+i+'.png',null,.72]),fps)
}

// Shelf packing with a 2px transparent gutter on every side. No Unity slicing metadata.
const limit=1792, gap=2, pages=[]
const frameAt = pic => manifest.frames[pic.index]
pictures.sort((a,b)=>frameAt(b).height-frameAt(a).height)
for (const pic of pictures) {
    const f=frameAt(pic)
    let page=pages.at(-1)
    if (page && page.x+f.width+gap>limit) { page.x=gap; page.y=page.height+gap }
    if (!page || page.y+f.height+gap>limit) {
        page={x:gap,y:gap,width:0,height:0,items:[]}
        pages.push(page)
    }
    Object.assign(f,{page:pages.length-1,x:page.x,y:page.y})
    page.items.push(pic)
    page.width=Math.max(page.width,page.x+f.width+gap)
    page.height=Math.max(page.height,page.y+f.height+gap)
    page.x+=f.width+gap*2
}
async function bake() {
    fs.mkdirSync(output,{recursive:true})
    let total=0
    for (const [i,page] of pages.entries()) {
        const layers=await Promise.all(page.items.map(async pic=>{
            const f=frameAt(pic)
            const img=sharp(pic.image)
            if (pic.region) img.extract({left:pic.left,top:pic.top,width:pic.w,height:pic.h})
            if (pic.ratio!==1) img.resize(f.width,f.height,{fit:'fill'})
            const input=await img.ensureAlpha().raw().toBuffer()
            return {input,raw:{width:f.width,height:f.height,channels:4},left:f.x,top:f.y}
        }))
        const name='sheet'+String(i).padStart(2,'0')
        const bytes=await sharp({create:{width:page.width,height:page.height,channels:4,background:'#00000000'}})
            .composite(layers).png({compressionLevel:8}).toBuffer()
        if (bytes.length>=5000000) throw Error('Reduce atlas size: '+name)
        manifest.pages.push(name)
        fs.writeFileSync(path.join(output,name+'.png'),bytes)
        total+=bytes.length
    }
    fs.writeFileSync(path.join(output,'index.json'),JSON.stringify(manifest)+'\n')
    console.log(pictures.length,'frames',pages.length,'pages',total,'bytes')
}
bake().catch(e=>{ console.error(e); process.exitCode=1 })
