// Static pose definitions. All offsets are in stage pixels, y increases downwards.
// Origin: center of the flat bottom of the ninja. No timing or game rules.
const BladeKit = (() => {
  const files = {
    body: 'Silver/Free.png', inside: 'PalmGrip.png', grip: 'Grip.png', gear: 'KatanaPair.png',
    punch: 'Emoji/oncoming-fist_1f44a.png', palm: 'Emoji/raised-fist_270a.png',
    point: 'Emoji/backhand-index-pointing-right_1f449.png'
  };
  // Texture rectangle x,y,w,h. Registration point is relative to this rectangle.
  const regions = {
    // Silver/Free.png has wide margins. Visible chest center is (650,1015).
    body:  ['body', 242,223,816,800,408,792,79.2,77.6],
    inside:['inside',250,252,744,750,377,375,24,28],
    grip:  ['grip',  56,134,1344, 856, 672, 445, 32, 24],
    punch: ['punch',  0,  0, 160, 160,  80,  80, 35, 35],
    palm:  ['palm',   0,  0, 160, 160,  80,  80, 32, 31],
    point: ['point',  0,  0, 160, 160,  61,  85, 36, 42],
    blade: ['gear',  32,218,1712, 184, 205,  93, 168, 18.5],
    hilt:  ['gear',  32,218, 420, 184, 205,  93, 420*168/1712, 18.5],
    saya:  ['gear', 212,548,1416, 120, 190,  58, 139, 13.5]
  };
  const pose=(id,name,ref,comment,tilt,items)=>({id,name,ref,comment,tilt,items});
  // A set of hand groups, registered to the center of the grip. A closed weapon
  // can be held at the scabbard mouth (carry) or the hilt (sheathed).
  const hand=(type,x,y,angle,flip=false,behind=false,sayaScale=1)=>({type,x,y,angle,flip,behind,sayaScale});
  const poses=[
    pose('Idle','压鞘待机','N1210','拳面压在鞘口，刀柄藏到肩后。',0,[
      hand('carry',-32,-7,-15,true,true,.79)]),
    pose('Guard','持刀架势','N0204','补充的持刀架势。右手刀尖略抬，左手握鞘。原片仅参考持刀高度。',0,[
      hand('saya',-32,-10,-14,true),hand('inward',44,-23,-25)]),
    pose('Draw','反手拔刀','N0343','刀鞘横向留在身后，刀身向下。',13,[
      hand('saya',-36,-12,12,true,true,.86),hand('inward',-26,-36,82)]),
    pose('Lift','斜举刀','N2823','手离开肩线，刀尖继续向右上。',0,[
      hand('inward',56,-86,-49)]),
    pose('Drop','回字斩','N1540','上手持刀，另一手握鞘。手和身体不需要手臂相连。',0,[
      hand('saya',-10,-7,90),hand('inward',7,-153,112)]),
    pose('Close','竖刀入鞘','N3486','上下两手在同一轴线上，刀口与鞘口之间保留一截白刃。',0,[
      hand('partial',0,-83,90),hand('saya',0,-14,90)]),
    pose('Fists','升龙预备','N2320','左手压鞘，另一只拳头朝外。',10,[
      hand('carry',-33,-14,6,true,true,.88),hand('palm',36,-7,-34)]),
    pose('Point','神秘之矢','N1772','指尖朝右，另一手仍压住刀鞘。',0,[
      hand('carry',-26,-7,-11,true,true,.84),hand('point',72,-38,1)]),
    pose('Win','举拳收势','N4350','左拳举到胸前，右手竖握收好的刀，鞘尖向后倾。',0,[
      hand('sheathed',49,-4,-106,false,true,.37),hand('punch',-16,-17,18,true)])
  ];
  const props=[
    ['Sword','裸刀','bladeOnly'],['Scabbard','刀鞘','sayaOnly'],
    ['GripSword','握刀','blade'],['PalmSword','反握刀','inward'],['GripScabbard','握鞘','saya'],
    ['Sheathed','带鞘握剑','sheathed'],['Carry','压鞘','carry']
  ];
  function draw(ctx,tex,state,options={}){
    const {mirror=false,body=true,hands=true,weapons=true}=options;
    const stamp=(id,x=0,y=0)=>{
      const [image,sx,sy,w,h,px,py,ow,oh]=regions[id];
      ctx.drawImage(tex[image],sx,sy,w,h,x-px*ow/w,y-py*oh/h,ow,oh);
    };
    function group(item,front){
      const {type,x,y,angle,flip,behind,sayaScale}=item;
      ctx.save();
      ctx.translate(x,y);
      ctx.rotate(angle*Math.PI/180);
      if(flip)ctx.scale(-1,1);
      if(item.size)ctx.scale(item.size,item.size);
      if(weapons && front!==behind){
        if(type==='blade'||type==='inward'||type==='bladeOnly'){
          ctx.save();
          ctx.scale(item.reach??1,1);
          stamp('blade');
          ctx.restore();
        }
        // Foreshorten only the sheath. Its mouth remains against the guard.
        if(type==='sheathed')stamp('hilt');
        if(type==='carry')stamp('hilt',-37.7);
        if(['saya','sayaOnly','sheathed','carry'].includes(type)){
          ctx.save();
          const mouth=type==='sheathed'?20:-17.7;
          ctx.translate(mouth,0);ctx.scale(sayaScale,1);stamp('saya',17.7);
          ctx.restore();
        }
        if(type==='partial'){
          const lower=state.items.find(i=>i.type==='saya');
          const inserted=Math.hypot(lower.x-x,lower.y-y)-15;
          ctx.save();ctx.beginPath();ctx.rect(-23,-14,23+inserted,28);ctx.clip();
          stamp('blade');ctx.restore();
        }
      }
      if(front && hands && !type.endsWith('Only')){
        if(['punch','point','palm'].includes(type))stamp(type);
        else if(type==='inward'||type==='partial'){
          ctx.rotate(-Math.PI/2);stamp('inside');
        } else stamp('grip');
      }
      ctx.restore();
    }
    ctx.save();
    ctx.imageSmoothingEnabled=true;
    ctx.imageSmoothingQuality='high';
    if(mirror)ctx.scale(-1,1);
    state.items.forEach(i=>group(i,false));
    if(body){
      ctx.save();
      ctx.translate(state.chestX??0,state.chestY??-38);
      ctx.rotate(state.tilt*Math.PI/180);
      ctx.translate(0,38);
      stamp('body');
      if(state.crossEyes){
        ctx.save();
        ctx.lineCap='round';
        for(const x of [-7.6,7.6]){
          const gold=ctx.createRadialGradient(x,-50,1,x,-50,7.4);
          gold.addColorStop(0,'#ffd646');gold.addColorStop(.78,'#edab15');gold.addColorStop(1,'#e0931200');
          ctx.fillStyle=gold;ctx.beginPath();ctx.ellipse(x,-50,7.2,5.5,0,0,Math.PI*2);ctx.fill();
          for(const side of [-1,1]){
            ctx.lineWidth=2.5;ctx.strokeStyle='#25171b';ctx.beginPath();
            ctx.moveTo(x-3.1,-50-3.2*side);ctx.lineTo(x+3.1,-50+3.2*side);ctx.stroke();
          }
        }
        ctx.restore();
      }
      ctx.restore();
    }
    state.items.forEach(i=>group(i,true));
    ctx.restore();
  }
  return {files,regions,poses,props,hand,draw};
})();
if(typeof module!=='undefined')module.exports=BladeKit;
