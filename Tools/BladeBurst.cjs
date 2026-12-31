// The anchor stays at the victim's centre. Age zero can be held in hit stop,
// so the edge is already in contact there, but the light peaks on release.
const {createCanvas}=require("@napi-rs/canvas");
const {steel,cubic}=require("../Docs/BladeNinja/VFX/Encore/edge-light.cjs");
const {glow,star,poly,seed,clamp,mix,dart,rgb}=require("../Docs/BladeNinja/VFX/Nano/build.cjs");
const {PI,sin,cos,hypot}=Math;

// Cut a moving interval out of a fixed cubic. The narrow white lip and the
// much wider wake have independent profiles so the leading point stays sharp.
function stroke(g,curve,from,to,width,alpha,shadow=false){
    from=clamp(from);to=clamp(to);
    if(to<=from || alpha<=0)return;
    const [x0,y0,x1,y1,x2,y2,x3,y3]=curve;
    const path=[];
    for(let j=0;j<=96;j++){
        const q=j/96,t=mix(from,to,q),s=1-t;
        const at=(a,b,c,d)=>s*s*s*a+3*t*s*s*b+3*t*t*s*c+t*t*t*d;
        const tangent=(a,b,c,d)=>s*s*(b-a)+2*t*s*(c-b)+t*t*(d-c);
        const dx=tangent(x0,x1,x2,x3),dy=tangent(y0,y1,y2,y3);
        const w=width*sin(q*PI)**.71*(.4+1.16*q)/hypot(dx,dy);
        path.push([at(x0,x1,x2,x3),at(y0,y1,y2,y3),-dy*w,dx*w]);
    }
    g.save();g.globalAlpha*=alpha;
    function strip(a,b,ink,start=0,end=96){
        g.fillStyle=ink;g.beginPath();
        for(const side of [0,1])for(let j=start;j<=end;j++){
            const [x,y,nx,ny]=path[side?end+start-j:j];
            const k=side ? b : a;
            g.lineTo(x+nx*k,y+ny*k);
        }
        g.closePath();g.fill();
    }
    const [x,y]=path[0],[ex,ey]=path[96];
    const gradient=g.createLinearGradient(x,y,ex,ey);
    gradient.addColorStop(0,"#08166b18");
    gradient.addColorStop(.36,shadow?"#2328bbce":"#0646d9cd");
    gradient.addColorStop(.78,shadow?"#505cff":"#08bdff");
    gradient.addColorStop(1,"#adefff");
    strip(-1.25,3.35,"#1539ff18");
    strip(-.68,2.36,"#145bff27");
    strip(-.31,1.54,shadow?"#4622dc48":"#095aff54");
    strip(-.08,1.16,gradient);
    strip(-.09,.66,shadow?"#547affb3":"#3dcfffb3");
    strip(-.07,.41,shadow?"#c1caff":"#82f4ff");
    strip(.01,.235,"#fbffff");
    strip(-.39,-.34,shadow?"#bfaaffd0":"#a9f7ffcc",30,89);
    // Split fibres on the receding edge leave the body visible in the gaps.
    for(let j=0;j<11;j++){
        const k=seed(j)*1.98+.43;
        const lo=Math.floor(seed(j+17)*49);
        strip(k,k+.018+seed(j+31)*.045,j%4?"#41beff89":"#bbeeffb8",
              lo,lo+Math.floor(11+seed(j+51)*35));
    }
    g.restore();
}

// Two distinct sprays: fragments peeling from a compressed centre, or
// outgoing splinters carried by the two descending blades.
function splinters(g,t,cross){
    for(let i=0;i<38;i++){
        const k=clamp((t+.7-2.8*seed(i+4))/(5.8+seed(i+77)*3.8));
        if(k===0 || k===1)continue;
        const side=i%2?1:-1;
        const angle=cross ? (i%5 ? PI*.5 : -PI*.5)+side*(.41+seed(i+99)*.9) : seed(i+92)*PI*2;
        const r=(1-(1-k)**2)*(70+seed(i+81)*145);
        const x=cos(angle)*r,y=sin(angle)*r+24*k*k;
        const l=(8+seed(i+37)*22)*(1-k**1.4),w=(i%4===1?.27:.085)*l;
        g.save();g.translate(x,y);g.rotate(angle+side*k*(i%4===1?2.8:.16));
        g.globalAlpha=(1-k)**.76;
        poly(g,i%3?"#259fff":"#5e61ff",[-l,0],[0,-w],[.7*l,0],[-.19*l,w*.68]);
        poly(g,"#cbfaff",[-l,0],[0,-w],[.7*l,0]);
        g.restore();
    }
}

function dimension(g,t){
    // A high hook folds over the first cut. The returning low sweep breaks
    // the silhouette before a thin last slash breaks out of the fold.
    const flash=[.5,.86,.91,.67,.48,.25,.15,.06,0,0][t];
    glow(g,0,0,181,"#242dff",.51*flash);
    glow(g,0,0,103,"#168eff",.67*flash);
    stroke(g,[-182,83,-293,-62,239,-169,205,-36],
        .146*t,.89+.11*t,7.5,.77-.13*t,true);
    stroke(g,[-84,188,-106,124,92,-187,107,-173],
        .105*t,.95+.05*t,14.2,.96-.14*t);
    stroke(g,[-141,-62,-242,-265,260,159,68,143],
        .163*(t-2),.41+.26*t,-10.6,Math.min(.93,.4+.41*t,1.49-.24*t),true);
    stroke(g,[209,-54,248,43,-139,172,-202,42],
        .21*(t-4),.31*(t-1),13.6,Math.min(.92,1.67-.21*t));
    splinters(g,t,false);
    star(g,0,0,51*flash,-1,"#9befff",.054);
    if(t>=4){
        const life=[.85,1,.64,.38,.18,.06][t-4];
        stroke(g,[-268,69,-83,-1,95,-7,277,-64],
            .12*(t-4),.79+.21*(t-4),-7.4*life,life);
        glow(g,0,0,123*life,"#7abfff",.53*life,.13);
    }
}

function cross(g,t){
    // Keep a single intersection at (0,0). Two short wakes sit *behind*
    // the X. Only the outgoing halves remain when the blades separate.
    const flash=[.36,.82,1,.62,.35,.13,.04,0,0,0][t];
    glow(g,0,0,190,"#174cff",.53*flash);
    for(const sign of [1,-1]){
        const echo=sign<0,age=t-(echo?.85:0);
        g.save();g.scale(sign,1);
        stroke(g,[-251,-83,-90,-273,59,-88,39,36],
            .16*(age+.42),.85+.22*age,11.8,.73-.15*age,echo);
        g.restore();
    }
    splinters(g,t,true);
    for(const sign of [1,-1]){
        const echo=sign<0,age=t-(echo?.78:0);
        g.save();g.scale(sign,1);
        const life=Math.min(1,1.25-.16*age);
        // Control points sum to zero with cubic weights 1:3:3:1.
        stroke(g,[-279,-171,-65,-85,65,86,279,168],
            .075*age+.045*Math.max(0,age-3),.77+.154*age,15.4*life,life,echo);
        stroke(g,[-201,-154,-50,-72,106,88,278,190],
            .13*age,.65+.17*age,-3.1,.76*life,echo);
        g.restore();
    }
    glow(g,0,0,158,"#66d8ff",.55*flash,.068);
    star(g,0,0,81*flash,-.12,"#b3faff",.055);
}

// This release is tied to the two raised blades, seven display ticks after
// contact. Painting it at contact would finish the X before the arms lift.
function release(g,t,pair){
    const rise=[103,103,103,103,103,99,35,-50,-62,-69,-74,-78,-82][t];
    const burn=[.84,1,.64,.39,.19,.43,.75,1,.91,.63,.35,.17,.05][t];
    g.translate(0,rise);
    glow(g,0,0,252,'#163cff',.69*burn,.81);
    if(t<6){
        const s=[.36,.82,1,.89,.61,.28][t];
        const slice=[-416,32,-291,8,232,-13,438,-30];
        steel(g,slice,29*s,.94,.04*t,.74+.13*t);
        glow(g,0,0,347,'#03abff',burn,.095);
        // Draw the arc tight at waist height before opening the two axes.
        steel(g,[159,37,100,-147,-107,-167,-168,33],-25,burn,.15*t,.44+t*.24,true);
        star(g,0,0,87*burn,-.12,'#58daff');
        if(t<5)return;
    }
    const a=t-5;
    const start=[.13,.03,.01,.025,.063,.15,.27,.45][a],end=[.49,.81,1,1,1,1,1,1][a];
    const k=[.31,.85,1,.94,.77,.48,.27,.11][a];
    const near=[-543,288,-209,196,194,-186,588,-318];
    const far=[493,353,297,119,-272,-139,-568,-293];
    function sweep(path,w,echo){
        const m=echo?-.14:.1;
        const last=echo&&a<2?end-.16:end;
        // Layered blue wake with a separate outer lip on the underside.
        g.save();
        g.translate(0,14-3*a);
        steel(g,path,w*1.8*k,k*.39,start+.04,last-.03,true);
        g.restore();
        steel(g,path,w*k,k,start,last,echo);
        g.save();g.translate(7,w*m*4);
        steel(g,path,w*.13,k*.83,start+.14,last-.035);
        g.restore();
        for(let i=0;i<28;i++){
            const j=i+(echo?53:0),u=.16+.75*seed(j+177);
            const [x,y]=cubic(path,u);
            const b=(echo?3.72:-.57)+(seed(j+43)-.5)*.7;
            const r=a*(2+seed(j+71)*13);
            dart(g,x+cos(b)*r,y+sin(b)*r+100*(seed(j+6)-.5),b,
                47*seed(j+36)+5,(.9+seed(j)*3)*k,rgb(i%3?'#8affff':'#faffff',k),11);
        }
    }
    if(pair)sweep(far,61,true);
    sweep(near,-65,false);
    if(a<2){
        steel(g,[-23,107,115,120,336,36,388,-173],-18,k);
        if(pair)steel(g,[32,91,-204,143,-344,-20,-393,-153],15,k*.83);
    }
    // A clear white intersection and a short lens glint, not a permanent star.
    glow(g,0,0,260,'#009aff',.9*burn,.42);
    glow(g,0,0,141,'#66faff',burn);
    glow(g,0,0,284,'#85ffff',burn,.057);
    star(g,0,0,103*burn,.07,'#c4ffff',.092);
}

// A tap of K carries a closed fist (pose 503). Compress the air on
// the outer knuckles and split the pressure front above and below them.
function poke(g,t){
    const energy=[.86,1,.77,.58,.4,.26,.14,.05][t],d=1-(1-t/8)**3;
    const x=37+105*d;
    glow(g,x,-6,132,'#008bff',.97*energy,.8);
    for(const [side,len] of [[-1,1],[1,.78]]){
        const h=side*len;
        steel(g,[-88,h*51,x+58,h*135,x+63,h*47,x,0],
            -h*31,energy,.066*t,1);
        steel(g,[-192,h*46,-88,h*61,-14,h*55,x,h*13],h*13,energy,.098*t,1,true);
    }
    for(let i=0;i<27;i++){
        const a=-.96+1.92*seed(i+9),r=d*(65+111*seed(i+6));
        dart(g,55+cos(a)*r,sin(a)*r,a,21+16*seed(60+i),3*energy,
            rgb(i%3?'#68deff':'#ffffff',energy),21);
    }
    star(g,x+18,-4,73*energy,-.08,'#bffbff');
}

// The outgoing blade travels beyond the old footprint in one tick.
// Keep the waist-high cut narrow as the two sheets of air tear apart.
function pass(g,t){
    const k=[1,1,.84,.66,.5,.39,.29,.14,.06][t];
    const l=[0,.018,.047,.09,.2,.33,.44,.62,.76][t];
    glow(g,-66,2,411,'#0162ff',k,.26);
    glow(g,173,-2,282,'#41eaff',.86*k,.12);
    steel(g,[-602,44,-234,-24,185,30,597,-14],-27*k,k,l);
    steel(g,[-561,-66,-205,-116,183,35,474,-11],-46*k,.89*k,l,.84+t*.08,true);
    steel(g,[-537,101,-296,39,59,37,365,-3],28*k,k,l*.85);
    steel(g,[-351,71,-197,3,41,24,476,-33],-7,.78*k,l);
    for(let i=0;i<57;i++){
        const q=seed(i+23),u=-470+743*seed(i+49)+t*(13+15*q);
        const y=(29+99*(1-k))*(seed(i+7)*2-1);
        dart(g,u,y,-.08+Math.sign(y)*(1-k)*.22,25+86*q,(1.3+q*3)*k,
            rgb(i%3?'#6bdaff':'#fcffff',k),18);
    }
    glow(g,368,-4,153,'#33eaff',k,.45);
    star(g,335+24*t,-4-t,72*k,-.069,'#89efff');
}

function bakeBursts(frame){
    for(const [start,n,w,h,draw] of [[3640,8,720,544,poke],[3650,9,1240,336,pass]]){
        for(let t=0;t<n;t++){
            const c=createCanvas(w*.75,h*.75),g=c.getContext('2d');
            g.translate(c.width/2,c.height/2);g.scale(.75,.75);
            draw(g,t);
            frame(start+t,c.width/2,c.height/2,c);
        }
    }
    for(const pair of [false,true])for(let t=0;t<13;t++){
        const c=createCanvas(1008,792),g=c.getContext('2d');
        g.translate(504,396);g.scale(.75,.75);
        release(g,t,pair);
        frame((pair?3620:3600)+t,504,396,c);
    }
    for(const [first,paint] of [[3200,dimension],[3210,cross]]){
        for(let t=0;t<10;t++){
            const canvas=createCanvas(680,540),g=canvas.getContext("2d");
            g.translate(340,270);
            paint(g,t);
            frame(first+t,340,270,canvas);
        }
    }
}
module.exports={bakeBursts};
