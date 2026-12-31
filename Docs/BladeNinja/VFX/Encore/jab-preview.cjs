// Only the editor's temporary author directory receives frames or scene data.
const fs=require('node:fs'),path=require('node:path');
const {render}=require('../motion.cjs');
const {track,puppet,glow}=require('../Nano/build.cjs');
const {poses,stormPoses}=require('./jab.cjs');
const slash=require('./jab-fx.cjs');
const stormArt=require('./storm.cjs');
const base=require('../Nano/Nano.vfx.json');
const sec=f=>f/60,lead=9,stop=4;
const contacts=[5,15,25,37,53],names=['鞘击','拔刀','横切','燃烧刀','独立重劈'];
// Idle.png is 76 stage pixels tall above its foot. The editor fits it to 184.
// Use the same foot-space coordinates as Unity (3.8634 game units per pixel).
const scale=184/76;

module.exports=async function preview(dir){
  // Fast J links at age 9. Skip the three single-strike idle keys.
  const sequence=[],hits=[];
  let ticks=0;
  for(const [i,pose] of poses.slice(0,60).entries()){
    if(i===9||i===19||i===29)continue;
    if(i===44)ticks+=18; // Separate K demonstration, not a fifth J input.
    sequence.push({...pose,f:ticks++});
    if(contacts.includes(i)){hits.push(lead+ticks-1);ticks+=i===53?7:stop}
  }
  // Leave a break after the standalone K. The five J taps below use
  // eight action ticks plus one hit-stop tick each, with no W double.
  ticks+=18;
  for(const beat of stormPoses){
    hits.push(lead+ticks+1);
    for(const [age,index] of beat.entries()){
      sequence.push({...poses[index],f:ticks++});
      if(age===1)ticks++;
    }
  }
  sequence.push({...poses[0],f:ticks++});
  await render(dir,[['jab',0,ticks]],sequence,'Jab');
  const frames=JSON.parse(fs.readFileSync(path.join(dir,'Clips','keys.json'),'utf8')).jab;
  const length=lead+ticks+18,duration=sec(length);
  const project={version:1,name:'刀忍 · 地面四连斩、重劈与岚刀五拍',model:base.model,rightModel:null,
    duration,hits:hits.map(sec),steps:[],targetSteps:[],audioCues:[],
    actors:{left:{action:'idle',at:0,rise:0,offsetX:-50,flip:false,cues:[{at:sec(lead),action:'jab'}]},
      right:{action:'idle',at:0,rise:0,offsetX:-50+100*scale-156,flip:false,cues:[]}},
    stage:{background:'#061833',grid:false,camera:{enabled:true,keys:[
      {at:0,zoom:.72,x:112,y:109},{at:sec(66),zoom:.72,x:112,y:109},
      {at:sec(84),zoom:.66,x:136,y:141},{at:sec(107),zoom:.66,x:136,y:141},
      {at:sec(125),zoom:.72,x:112,y:109}]}},
    layers:[{...base.layers[0],y:127,duration}],imported:[base.imported[0]]};
  const opts={scene:project,group:'jab'};
  track('dummy','静止木人',0,length,300,300,0,c=>puppet(c,0,0),{...opts,side:'right',y:0});
  track('floor','落脚阴影',0,length,340,64,0,c=>glow(c,0,0,158,'#02081f',.95,.15),
    {...opts,side:'left',anchor:'feet',y:0});
  // The Unity brush runs in real time, including each hit's held actor frames.
  // The editor places the canvas by its centre, relative to the fighter's feet.
  const cuts=await slash.makeSlashes();
  for(const [cut,hit] of hits.entries()){
    const storm=cut>=contacts.length;
    for(const behind of storm?[true,false]:[false]){
      const strip=storm?stormArt.strip(cut-contacts.length,false,behind):cuts[cut];
      const {origin,resolution}=storm?stormArt:slash,px=scale/resolution;
      const name=storm?'岚刀第 '+(cut-contacts.length+1)+' 拍':names[cut];
      if(strip?.length!==(storm?7:10))throw Error(name+' 刀光帧数不符');
      const w=strip[0].width*px,h=strip[0].height*px;
      // The editor includes both endpoints. Exclude the next action tick.
      track((behind?'wake':'trail')+cut,name+(behind?' · 后弧':' · 刀光'),hit,hit+strip.length-.001,w,h,1,
        (c,i)=>c.drawImage(strip[i],-w/2,-h/2,w,h),
        {...opts,side:'left',anchor:'feet',x:w/2-origin[0]*px,y:origin[1]*px-h/2,behind,res:1/px});
      if(storm){
        project.imported.at(-1).times[0]=sec(2);
        project.layers.at(-1).duration+=sec(1);
      }
    }
  }
  return {project,frames};
};
