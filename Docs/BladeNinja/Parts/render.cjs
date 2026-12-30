// Offline static sprite renderer. Run with Node and @napi-rs/canvas available.
// All paints come from the PNG layers. The composition is shared with the viewer.
const fs = require('node:fs');
const path = require('node:path');
const { createCanvas, loadImage } = require('@napi-rs/canvas');
const kit = require('./rig.js');

async function main(){
  const tex = {};
  for(const [key,file] of Object.entries(kit.files)){
    tex[key] = await loadImage(path.join(__dirname,file));
  }
  const out = path.join(__dirname,'Silver','PNG');
  fs.mkdirSync(out,{recursive:true});
  const list = [];
  function scene(state,scale,width,height,rootX,rootY){
    const cv = createCanvas(width,height), ctx = cv.getContext('2d');
    ctx.translate(rootX,rootY);
    ctx.scale(scale,scale);
    kit.draw(ctx,tex,state);
    return cv;
  }
  function exportPose(state){
    const scale=6;
    // Measure visible extents including the pivot, then draw to the final viewport.
    const layout=scene(state,2,960,960,480,480);
    const pixels=layout.getContext('2d').getImageData(0,0,960,960).data;
    let left=0,top=0,right=0,bottom=0;
    for(let y=0;y<960;y++)for(let x=0;x<960;x++){
      if(pixels[(y*960+x)*4+3]<8)continue;
      left=Math.min(left,(x-480)/2); right=Math.max(right,(x+1-480)/2);
      top=Math.min(top,(y-480)/2); bottom=Math.max(bottom,(y+1-480)/2);
    }
    if([left,top].some(t=>t<=-239)||[right,bottom].some(t=>t>=239)) throw Error(state.id+' is outside the stage');
    const rx=Math.ceil(-left+3)*scale,ry=Math.ceil(-top+3)*scale;
    const width=rx+Math.ceil(right+3)*scale,height=ry+Math.ceil(bottom+3)*scale;
    const cv=scene(state,scale,width,height,rx,ry);
    const file=state.id+'.png';
    fs.writeFileSync(path.join(out,file),cv.toBuffer('image/png'));
    const round=x=>Number(x.toFixed(7));
    list.push({file,name:state.name,group:'pose',width,height,
      reference:state.ref||null,pixelsPerStagePixel:scale,
      anchorTopLeftPx:[rx,ry],unityPivot:[round(rx/width),round(1-ry/height)]});
  }
  for(const pose of kit.poses)exportPose(pose);
  fs.writeFileSync(path.join(out,'Pivots.json'),JSON.stringify(list,null,2)+'\n');
  const board=makeBoard(tex,list);
  fs.writeFileSync(path.join(out,'..','Poses.png'),board.toBuffer('image/png'));
  console.log('Rendered',list.length,'sprites');
}

// Pose sheet. Cards frame the full extent of each pose, including sword tips.
function makeBoard(tex,metrics){
  const layout=[
    [350,[['Idle',472],['Guard',654],['Draw',434]]],
    [490,[['Lift',604],['Drop',480],['Close',476]]],
    [342,[['Fists',547],['Point',594],['Win',419]]]
  ];
  const canvas=createCanvas(1660,1346), c=canvas.getContext('2d');
  const ink='#0d1b29',paper='#f5f3e9',gold='#f0c178',aqua='#81dece';
  const text=(s,x,y,color,font,align='left')=>{
    c.font=font;c.fillStyle=color;c.textAlign=align;c.fillText(s,x,y);
  };
  c.fillStyle=ink;c.fillRect(0,0,canvas.width,canvas.height);
  text('刀忍',40,76,paper,'bold 53px "Microsoft YaHei"');
  text('小银贴版  /  九式',177,74,gold,'bold 31px "Microsoft YaHei"');
  text('PROJECT DUEL    /    POSE STUDIES      01—09',1620,69,aqua,'bold 23px Consolas','right');
  let y=104,n=0;
  for(const [height,columns] of layout){
    let x=38;
    for(const [id,width] of columns){
      const pose=kit.poses.find(p=>p.id===id);
      const m=metrics.find(p=>p.file===id+'.png');
      const [ax,ay]=m.anchorTopLeftPx, q=m.pixelsPerStagePixel;
      const strip=56, h=height-strip;
      const bg=c.createLinearGradient(0,y,0,y+h);
      bg.addColorStop(0,'#8faec4');bg.addColorStop(1,'#c0d6df');
      c.fillStyle=bg;c.fillRect(x,y,width,h);
      c.fillStyle='#1b3041';c.fillRect(x,y+h,width,strip);
      c.save();
      const scale=Math.min((width-52)*q/m.width,(h-24)*q/m.height,2.38);
      c.translate(x+width/2+(ax-m.width/2)*scale/q,y+h/2+(ay-m.height/2)*scale/q);
      c.scale(scale,scale);
      kit.draw(c,tex,pose);
      c.restore();
      text(String(++n).padStart(2,'0'),x+20,y+height-16,gold,'bold 27px Consolas');
      text(pose.name,x+75,y+height-16,paper,'bold 25px "Microsoft YaHei"');
      const secs=(Number(pose.ref.slice(1))/100).toFixed(2).padStart(5,'0');
      text(id==='Guard'?'补充姿势':'00:'+secs,x+width-18,y+height-17,aqua,
           id==='Guard'?'20px "Microsoft YaHei"':'22px Consolas','right');
      x+=width+12;
    }
    y+=height+12;
  }
  return canvas;
}
main().catch(err=>{console.error(err);process.exitCode=1});
