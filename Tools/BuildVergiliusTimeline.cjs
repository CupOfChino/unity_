const fs=require("fs"),path=require("path")
// Run with Node and a source checkout. Only read the four user-authored VFX timelines.
if(!process.argv[2]) throw new Error("Provide the rengejieti checkout directory")
const src=path.resolve(process.argv[2],'mods/维吉尔/resource/vfx')
const r=v=>Math.round(v*100)/100
const clips=[]
for(let [name,film,hit,t0,t1,sign,cx] of [
 ['Scorch',2,0,0,.29,1,0],['Reverse',2,1,.29,.72,1,0],
 ['Gouge',2,2,.76,1.4,1,0],['Burn',1,2,.76,1.4,1,0],
 ['Flow',3,1,1,1.56,-1,74],['Dive',3,2,2,2.51,-1,74],['Silence',5,3,2.94,3.79,1,0]]){
 let json=JSON.parse(fs.readFileSync(path.join(src,'88540'+film+'.vfx.json'),'utf8').replace(/^\uFEFF/,''))
 const effects=[]
 for(let l of json.layers){
  let id=l.asset.slice(3)
  if(l.start<t0 || l.start>=t1 || /^echo|^shadow/.test(id))continue
  let anchor=l.side=='left'?0:l.side=='right'?1:2
  let offset=(l.start-json.hits[hit])
  let delay=offset<0?Math.round(offset*36): Math.round(offset*(name=="Silence" ? 33 : 43))
  effects.push({id,delay,anchor,x:r((l.x-(anchor==2?cx:0))*sign),y:r(l.y),size:r(l.size*l.scaleX),angle:r(l.angle*sign),alpha:r(l.opacity),stretch:r(l.scaleY/l.scaleX),back:l.behind,flip:l.flipX!=(sign<0),vertical:l.flipY,life:Math.max(5,Math.round(l.duration*43)),travel:r(l.travelX*sign),rise:r(l.travelY)})
 }
 console.log(name,effects.length,Array.from(new Set(effects.map(a=>a.id))).join(' '))
 clips.push({name,source:885400+film,hit:hit+1,effects})
}
fs.writeFileSync(path.resolve(__dirname,'../Assets/Duel/Resources/Duel/vergilius.json'),JSON.stringify({clips},null,1)+'\n')
