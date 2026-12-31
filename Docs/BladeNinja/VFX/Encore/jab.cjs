// Ground J. Same foot origin, grip pivots and mirrored rig as the editor.
// Four contiguous strips. The contact key is exactly at windup tick 5/5/5/7.
const {pose,scab,closed,sword,hand}=require('../motion.cjs');
const poses=[];
function add(lean,x,y,...hands){poses.push(pose(poses.length,lean,x,y,...hands));}
function swing(lean,x,y,u,v,a,reach,sx,sy,sa){
  add(lean,x,y,scab(sx,sy,sa,.69),sword(u,v,a,reach));
}
const idle=()=>add(0,0,-38,closed(-32,-7,-15,.79));
const thrust=(lean,x,y,u,v,a,s,px,py)=>add(lean,x,y,
  {...scab(u,v,a,s),behind:false},hand('grip',px,py,a-180));

// Close the hands, turn the scabbard end-on, drive below the eyes.
idle();
add(-9,-4,-40,scab(-36,-13,-11,.72),hand('grip',-7,-10,-10));
add(-23,-12,-42,scab(-44,-17,-5,.57),hand('grip',-14,-16,-5));
add(-27,-14,-43,scab(-37,-17,4,.34),hand('grip',-7,-15,4));
thrust(-8,-5,-42,9,-23,174,.35,-19,-20);
thrust(17,9,-38,28,-31,180,.709,0,-30);
thrust(19,10,-38,30,-31,180,.70,2,-31);
thrust(14,7,-38,27,-29,178,.68,-1,-28);
thrust(7,3,-39,21,-25,175,.57,-7,-23);
idle();

// Draw high and cut down through the centreline.
thrust(7,3,-39,21,-25,175,.57,-7,-23);
swing(-5,-2,-40,23,-24,-28,.23,-20,-13,-8);
swing(-16,-8,-41,27,-43,-57,.39,-31,-17,-7);
swing(-21,-10,-41,22,-65,-66,.62,-36,-15,-4);
swing(3,2,-42,41,-52,-34,.72,-34,-16,-3);
swing(24,12,-38,34,-29,11,.60,-33,-24,13);
swing(29,14,-37,35,-20,16,.58,-32,-26,16);
swing(23,11,-37,34,-17,14,.57,-34,-22,10);
swing(15,8,-38,32,-14,11,.54,-31,-18,5);
idle();

// Reverse from the low guard. The grip and the tip describe different arcs.
swing(15,8,-38,32,-14,11,.54,-31,-18,5);
swing(4,2,-39,23,-13,15,.42,-34,-17,3);
swing(-14,-7,-41,11,-12,21,.32,-38,-16,6);
swing(-23,-11,-43,5,-12,12,.37,-41,-15,4);
swing(-6,-3,-42,26,-16,6,.62,-39,-19,9);
swing(16,8,-39,39,-27,-13.5,.655,-34,-22,12);
swing(24,12,-39,44,-37,-23,.65,-36,-25,12);
swing(19,9,-40,45,-47,-31,.62,-34,-23,8);
swing(9,4,-41,40,-54,-41,.57,-32,-18,4);
idle();

// Full overhead windup, then a committed diagonal cut and low follow-through.
swing(9,4,-41,40,-54,-41,.57,-32,-18,4);
swing(-3,-2,-42,32,-66,-53,.64,-31,-15,0);
swing(-16,-8,-43,14,-79,-73,.74,-30,-12,-7);
swing(-25,-12,-42,-6,-86,-95,.78,-36,-13,-8);
swing(-32,-15,-40,-23,-87,-122,.82,-42,-15,-7);
swing(-34,-16,-41,-28,-89,-129,.86,-44,-13,-4);
swing(-11,-5,-43,26,-72,-52,.85,-40,-19,7);
swing(20,9,-39,47,-33,10,.669,-37,-29,18);
swing(27,12,-38,48,-25,16,.66,-38,-32,22);
swing(32,16,-36,44,-18,12,.66,-37,-31,17);
swing(25,12,-38,42,-15,8,.63,-36,-23,11);
swing(14,7,-39,36,-18,-4,.54,-30,-13,2);
swing(3,1,-39,20,-19,-14,.32,-25,-10,-10);
idle();

// Optional K after the last storm beat. Lift with both hands, pause at
// the apex, then bring the edge down to the floor. Release into the K charge.
function cleave(lean,x,y,u,v,a,reach){
  const r=a*Math.PI/180;
  add(lean,x,y,hand('grip',u-21*Math.cos(r),v-21*Math.sin(r),a,.91),sword(u,v,a,reach));
}
cleave(10,5,-38,46,-32,-19,.61);
cleave(-3,-2,-40,45,-53,-43,.66);
cleave(-14,-7,-42,34,-72,-64,.78);
cleave(-21,-10,-44,21,-85,-81,.85);
cleave(-27,-13,-45,6,-93,-101,.85);
cleave(-32,-15,-45,-10,-96,-118,.89);
cleave(-32,-15,-45,-10,-96,-118,.89);
cleave(-21,-9,-45,13,-95,-89,.90);
cleave(1,1,-44,45,-76,-46,.85);
cleave(23,12,-37,45,-59,35,.665);
cleave(30,15,-36,51,-47,32,.605);
cleave(31,16,-36,51,-46,31,.60);
cleave(26,13,-37,48,-45,30,.58);
cleave(14,7,-38,43,-37,24,.51);
swing(5,3,-39,29,-25,-13,.38,-28,-10,-6);
idle();

// Anchors measured on the unpadded blade and scabbard in Parts/KatanaPair.
// Forward points right. The scabbard scales about its mouth, not its grip.
function edge(p){
  const weapon=p.items.find(h=>h.type==='inward')||p.items[0];
  const {x,y,angle,reach,sayaScale}=weapon;
  const a=angle*Math.PI/180,c=Math.cos(a),s=Math.sin(a);
  const at=(u,v)=>[x+u*c-v*s,y+u*s+v*c];
  return reach ? [...at(19*reach,0),...at(146.7*reach,-3.5)]
               : [...at(-12,0),...at(17.7-137*sayaScale,-1.8)];
}
// Storm uses eight actual action ticks per tap. Skip straight from anticipation
// to contact, then let the body overshoot and wind into the next cut. Each
// row moves the torso, sword hand and off hand independently of the foot.
const stormPoses=[];
function beat(...keys){
  stormPoses.push(keys.map(k=>{swing(...k);return poses.length-1}));
}
// Drop a high guard, kick the scabbard up behind the shoulder.
beat(
  [-29,-14,-42,  1,-84,-107,.74, -42,-14,-7],
  [ 39, 15,-38, 43,-38,  11,.58, -29,-38,23],
  [ 51, 23,-32, 45,-21,  11,.50, -16,-43,37],
  [ 55, 26,-30, 38,-11,   6,.46, -11,-50,43],
  [ 46, 20,-33, 23,-10,   5,.47, -20,-50,36],
  [ 27, 10,-35,  9,-11,   7,.49, -28,-40,23],
  [  4, -1,-37, -9,-13,   6,.47, -33,-31,12],
  [-13,-10,-37,-25,-16,   3,.40, -40,-22, 4]);
// Sweep across the waist from the far hip. The point outruns the glove.
beat(
  [-24,-15,-36,-33,-20,  12,.36, -38,-17, 0],
  [ 61, 24,-37, 53,-19, -10,.81, -13,-30,10],
  [ 69, 32,-34, 69,-24, -13,.72,  -8,-27,17],
  [ 59, 29,-30, 65,-34, -14,.60,  -8,-19,16],
  [ 39, 19,-34, 52,-35, -17,.45, -17,-17, 6],
  [ 23, 10,-38, 43,-31, -13,.38, -26,-13,-2],
  [  7,  3,-39, 33,-22,   1,.38, -35,-12,-6],
  [-11, -6,-39, 21,-14,  10,.44, -43,-15,-9]);
// Arch back and scoop up under the opponent. Finish above the head.
beat(
  [-23,-13,-35, 13, -8,   4,.47, -42,-17, 8],
  [-12, -3,-48, 29,-20, -25,.70, -36,-20,-8],
  [-27,-11,-53, 38,-51, -34,.71, -39,-25,-9],
  [-38,-15,-56, 31,-77, -52,.67, -37,-25,-8],
  [-45,-19,-54,  9,-90, -78,.62, -28,-22,-4],
  [-42,-18,-51,-13,-95,-107,.59, -19,-18, 0],
  [-27,-12,-46,-32,-84,-124,.56,  -7,-13, 2],
  [ -7, -3,-41,-40,-66,-140,.48,   9,-13,11]);
// Reverse grip. Throw a descending hook from above, roll through it and
// drag the point back across the chest while the empty hand swings out.
beat(
  [ 12,  3,-40,-44,-48,-153,.47,  22,-16,21],
  [ 24,  9,-44, 49,-74,  61,.55, -22,-10,-2],
  [ 35, 15,-39, 60,-55,  97,.46, -28,-10,-4],
  [ 22,  9,-39, 54,-36, 144,.44, -36,-15, 4],
  [ -6, -3,-40, 29,-21, 170,.65, -39,-24,12],
  [-27,-13,-39,  8,-15, 192,.72, -44,-30,23],
  [-37,-17,-38,-15,-14, 205,.71, -50,-27,19],
  [-31,-16,-38,-29,-16, 212,.56, -49,-21,11]);
// Only the fifth beat breaks the run. Pull into a high guard, cut
// diagonally through the gap, sink under the returning blade and stow.
beat(
  [-37,-19,-46, -4,-87,-128,.78, -35,-19, 0],
  [ 42, 15,-43, 46,-58,  36,.66, -29,-30,23],
  [ 61, 25,-34, 54,-40,  35,.56, -14,-44,31],
  [ 68, 33,-31, 61,-19,  18,.53, -12,-46,28],
  [ 49, 19,-32, 47,-10,   7,.47, -22,-39,20],
  [ 32, 13,-39, 23,-12,   6,.48, -28,-29,13],
  [ 12,  5,-40,  7,-17,   0,.41, -32,-18, 3],
  [ -6, -3,-39,-12,-18,  -8,.32, -34,-13,-6]);

// Counter strokes use a different choreography and independently painted
// planes. Pack the correspondence so the editor and player agree.
const counterOrder=[2,3,0,1,4];
module.exports={poses,edge,stormPoses,counterOrder};
