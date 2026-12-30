// 在 VFX 目录运行 node Sever/check.cjs，按人解实际的逐帧取样检查合并工程。
const assert=require('node:assert/strict');
const {pathToFileURL}=require('node:url');
const path=require('node:path');
const {remix}=require('../Finale/edit.cjs');
const {connect}=require('./connect.cjs');
const first=remix(require('../Nano/Nano.vfx.json'),require('../Chain/Follow.vfx.json'),require('../Finale/Finale.vfx.json'));
const last=require('./Sever.vfx.json'),full=connect(first,last);
const root=process.env.RENGEJIETI_ROOT||path.resolve(__dirname,'../../../../../rengejieti');
async function check(){
  const {frameAt,maxLayers}=await import(pathToFileURL(path.join(root,'tools/vfx-editor/animation.mjs')));
  const {readFracture,readCameraKeys}=await import(pathToFileURL(path.join(root,'tools/vfx-editor/scene.mjs')));
  assert.ok(full.layers.length<=maxLayers);
  assert.ok(full.layers.every(l=>l.start<=8&&l.duration>=.1&&l.duration<=8));
  assert.ok(full.actors.left.cues.every(c=>c.at<=8));
  assert.ok(full.imported.every(a=>a.frames.length<=96&&a.frames.length===a.times.length));
  assert.equal(readCameraKeys(full.stage.camera.keys).length,full.stage.camera.keys.length);
  assert.deepEqual(readFracture(full.stage.fracture),full.stage.fracture);
  assert.equal(full.stage.fracture.peak,last.stage.fracture.peak+first.duration);
  assert.equal(last.hits.length,1);
  // 以 60 Hz 检查压鞘、瞬闪、定格、密集刀线和收刀没有脱拍。
  const {rift}=require('./Clips/keys.json');
  const frame=t=>Math.round(t*60);
  const touch=frame(last.hits[0]),poseAt=f=>rift.find(p=>p.pose.f<=f&&f<p.pose.f+p.hold).pose;
  assert.equal(touch,30);
  assert.equal(rift.reduce((f,p)=>{assert.equal(f,p.pose.f);return f+p.hold},0),frame(last.duration));
  for(const {pose} of rift){
    const [saya,grip]=pose.items;
    assert.equal(saya.type,'carry','大招全程不露刃');
    assert.deepEqual(pose.items.map(h=>h.type),grip?['carry','grip']:['carry']);
    if(pose.f>=4&&pose.f<touch)assert.ok(grip);
    if(grip)assert.ok(Math.abs(Math.hypot(grip.x-saya.x,grip.y-saya.y)-37.7)<1e-6,'压鞘时两手不能拉开');
  }
  assert.ok(poseAt(29).chestY>poseAt(8).chestY&&poseAt(29).items[0].y>poseAt(8).items[0].y);
  assert.equal(poseAt(touch),poseAt(touch-1),'瞬闪沿用压鞘姿势');
  assert.equal(poseAt(touch+1),poseAt(touch));
  const layer=tag=>last.layers.find(l=>l.asset==='import-rift-'+tag);
  assert.equal(layer('pressure').start,0);
  assert.equal(frame(layer('pressure').start+layer('pressure').duration),touch);
  assert.equal(frame(layer('entry').start),touch);
  assert.ok(frame(layer('gaze').start)>touch);
  const {x,y}=last.targetSteps[0];
  assert.ok(last.targetSteps.every(p=>p.x===x&&p.y===y),'目标应在原地定格');
  assert.deepEqual(last.stage.fracture.to,[265+x,237-y],'主断面须穿过定格的靶心');
  assert.equal(frame(layer('hold').start+layer('hold').duration),frame(layer('still').start));
  assert.equal(frame(layer('still').start+layer('still').duration),frame(last.duration));
  const blades=last.layers.find(l=>l.asset==='import-rift-lines');
  const samples=last.imported.find(a=>a.id===blades.asset).times;
  assert.equal(frame(blades.start),touch);
  assert.notEqual(frameAt(last.imported.find(a=>a.id===blades.asset),1/60),
    last.imported.find(a=>a.id===blades.asset).frames[0],'闪光下一帧必须出现空间斩');
  assert.equal(frame(samples.reduce((sum,t)=>sum+t,0)),frame(blades.duration));
  assert.ok(samples.slice(0,42).every(t=>t===1/60));
  assert.deepEqual(last.audioCues.map(c=>frame(c.at)),[0,touch-1,82,111,113]);
  assert.equal(full.hits.length,first.hits.length+1);
  assert.equal(full.audioCues.length,first.audioCues.length+last.audioCues.length);
  const bytes=Buffer.byteLength(JSON.stringify(full,null,2));
  assert.ok(bytes<80*1024*1024,'另存后的文件不能超出编辑器上限');
  const get=(scene,layer)=>scene.imported.find(a=>a.id===layer.asset);
  const blank=last.imported.find(a=>a.id==='import-rift-gaze').frames[0];
  for(const [scene,offset,index] of [[first,0,0],[last,first.duration,first.layers.length]]){
    scene.layers.forEach((l,i)=>{
      const actual=full.layers[i+index],a=get(scene,l),b=get(full,actual);
      assert.equal(l.asset,actual.asset);
      for(let frame=0;frame<scene.duration*60;frame++){
        const at=frame/60,dt=at-l.start,dt2=at+offset-actual.start;
        if(dt2 < -1e-8||dt2>=actual.duration-1e-8)continue;
        const expected=dt < -1e-8?blank:frameAt(a,dt);
        assert.ok(frameAt(b,dt2)===expected,l.name+' 于第 '+frame+' 帧错位');
      }
    });
  }
  console.log('OK',Math.round(60*full.duration),'frames,',full.layers.length,'layers,',full.audioCues.length,'cues,',bytes,'bytes');
}
check().catch(err=>{console.error(err);process.exitCode=1});
