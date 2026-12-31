// A strip of steel along a cubic, sampled in the local space of the stroke.
// Width is the full luminous face, not a line width. The dark side of the
// blade swells later and shreds into separate fibres when the point lifts.
const {PI,sin,hypot,min,max}=Math;
const {seed,clamp,grad}=require('../Nano/build.cjs');
function cubic(path,t){
  const [x,y,x1,y1,x2,y2,u,v]=path,s=1-t;
  const at=(a,b,c,d)=>s*s*s*a+3*t*s*s*b+3*t*t*s*c+t*t*t*d;
  return [at(x,x1,x2,u),at(y,y1,y2,v)];
}
function steel(c,path,width,light=1,lo=0,hi=1,far=false){
  lo=clamp(lo);hi=clamp(hi);
  if(light<.01||hi-lo<.015)return;
  c.save();c.globalAlpha*=clamp(light);
  const pts=[],N=88;
  for(let i=0;i<=N;i++){
    const s=i/N,t=lo+(hi-lo)*s;
    const [x,y]=cubic(path,t),[a,b]=cubic(path,t+.0004);
    const w=width*sin(PI*s)**.75*(.27+1.42*s)*(.98+.04*sin(s*16))/max(.00001,hypot(x-a,y-b));
    pts.push([x,y,(y-b)*w,(a-x)*w]);
  }
  function band(l,r,color,from=0,to=N,grit=0){
    c.fillStyle=color;c.beginPath();
    for(let side=0;side<2;side++)for(let j=from;j<=to;j++){
      const i=side?to+from-j:j,[x,y,u,v]=pts[i];
      const k=side?l+(r-l)*(from||to<N?sin(PI*(j-from)/(to-from)):1)+grit*(seed(i+to)-.5):l;
      c.lineTo(x+u*k,y+v*k);
    }
    c.closePath();c.fill();
  }
  const ramp=(a,b,d,e)=>grad(c.createLinearGradient(...pts[0].slice(0,2),...pts[N].slice(0,2)),
    [[0,a],[.32,b],[.72,d],[1,e]]);
  for(const [spread,alpha] of [[1.78,'0a'],[1.25,'13'],[.86,'28'],[.61,'3c']])
    band(-spread,.46+spread,(far?'#2946ff':'#138aff')+alpha);
  band(-.18,1.1,ramp('#0b199717','#081766b8','#0241abe9','#238cffbb'),0,N,.075);
  band(-.11,.89,ramp('#173bb131',far?'#1530bb':'#0054ee',far?'#1577ff':'#00bdfb','#9fffff'));
  for(let j=0;j<21;j++){
    const a=Math.floor(seed(j+45)*57),k=.34+seed(j)*.89;
    band(k,k+.012+.09*seed(j+37),j%3?'#0829b387':'#66ecffa3',a,min(87,a+9+Math.floor(seed(j+1)*30)),.018);
  }
  band(-.065,.62,ramp('#2864ff1a','#168dff',far?'#29b9ff':'#4fffff','#afffff'));
  band(-.04,.38,ramp('#4cafff38',far?'#49cfff':'#8df7ff','#eeffff','#f2ffff'));
  band(.004,far?.15:.24,ramp('#aaffff66','#ffffff','#ffffff','#fcffff'));
  band(-.22,-.18,'#b2f7ffb9',12,62);
  band(.48,.54,'#d3ffffbf',18,79);
  band(.73,.77,'#56e8ffad',43,85);
  c.restore();
}
module.exports={cubic,steel};
