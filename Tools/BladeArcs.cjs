// The same layered trails as the authored Nano / Eclipse shots, baked with
// separate near and far passes. Canvas coordinates are relative to blade contact.
const {createCanvas}=require("@napi-rs/canvas");
const {ribbon,glow,star,poly,dart,seed,ease,clamp,rgb,mix}=require("../Docs/BladeNinja/VFX/Nano/build.cjs");
const {PI,cos,sin,atan2,hypot}=Math;
const rad=PI/180;

// The trailing face is swept inwards, the cutting edge remains razor thin.
// The curvature is independent of the cross-section and of the scattered light.
function cut(c,path,w,opacity,reverse=false,icy=true){
    if(opacity<=.001)return;
    c.save();c.globalAlpha*=opacity;
    const sample=(t,offset)=>{
        const [x,y]=path(t),[xx,yy]=path(t+.0002),d=atan2(yy-y,xx-x);
        const b=Math.max(0,sin(t*PI))**.78*(.39+1.06*t)*w*offset*(reverse?-1:1);
        return [x-b*sin(d),y+b*cos(d),0];
    };
    function wash(a,b,ink){
        const points=[];
        for(let j=0;j<=74;j++)points.push(sample(j/74,a));
        for(let j=74;j>=0;j--)points.push(sample(j/74,b));
        poly(c,ink,...points);
    }
    wash(-1.5,9.4,"#1625ff15");
    wash(-.9,6.9,"#1b47ff26");
    wash(-.4,4.7,"#105aff3b");
    wash(-.2,3.1,icy?"#107eff77":"#543bff72");
    wash(-.4,1.9,"#038dffac");
    wash(0,.95,"#20dfff91");
    // Hairline fibres follow the wide edge. Preserve gaps between the strokes.
    for(let j=0;j<12;j++){
        const lo=seed(j+3)*.46,hi=1-seed(j+17)*.25,k=1.2+seed(j)*6.5;
        const points=[];
        for(const side of [-1,1])for(let n=0;n<=38;n++){
            const t=side<0?n/38:1-n/38;
            points.push(sample(mix(lo,hi,t),k+.22*sin(t*8+j)+side*(j%4?.042:.11)*sin(t*PI)));
        }
        poly(c,j%3?"#8bdeff60":"#5056ff96",...points);
    }
    ribbon(c,t=>sample(t,.4),w*.62,icy?"#069bff":"#3358ff",.93);
    ribbon(c,t=>sample(t,-.83),w*.105,"#5feaff",.91);
    ribbon(c,t=>sample(t,3.68),w*.072,"#397bff",.77);
    for(let i=0;i<18;i++){
        const t=seed(i+64);
        const [x,y]=sample(t,(seed(i+50)-.19)*10);
        const [xx,yy]=sample(t+.001,2);
        dart(c,x,y,atan2(yy-y,xx-x),1+seed(i+86)*4,.5+seed(i)*.72,
            i%3?"#7bdfffad":"#e8ffff",1.2);
    }
    const [x,y]=sample(.77,0);
    glow(c,x,y,w*8,"#1a8bff",.58);
    c.restore();
}

function clash(c,type,f,front){
    const open=1-Math.pow(1-clamp((f+1)/8),2.15);
    const life=1-ease((f-4)/11),flash=1-ease(f/8);
    const linger=clamp((f-5)/10);
    const size=.61+.27*open;
    c.save();
    c.scale(size,size);
    const arc=(angle,length,bow,width,alpha=1,dx=0,dy=0,start=0,end=1)=>{
        const a=rad*angle;
        cut(c,t=>{
            const u=mix(start+linger*.47,end*(.60+.40*open),t);
            const x=length*(u-.56),y=bow*((u-.56)**2*4-.03);
            return [dx+x*cos(a)-y*sin(a),dy+y*cos(a)+x*sin(a)];
        },width,alpha*life,bow>0,alpha>=.9);
    };
    // The rear of an inclined orbit passes behind both fighters. Its nearer
    // half catches the light as it travels across their weapons.
    const moon=(a,rx,ry,from,to,width,alpha=1,dx=0,dy=0,reverse=false)=>{
        a*=rad;
        cut(c,t=>{
            const u=mix(from+(to-from)*linger*.52,from+(to-from)*(.56+.44*open),t)*rad;
            const x=rx*cos(u),y=ry*sin(u);
            return [dx+cos(a)*x-sin(a)*y,dy+sin(a)*x+cos(a)*y];
        },width,alpha*life,reverse,alpha>=.88);
    };
    if(!front){
        glow(c,0,0,242,"#112bf1",life*.58);
        glow(c,0,0,176,"#169cff",flash*.74);
        for(let i=0;i<36;i++){
            const a=seed(i+99)*PI*2,len=58+seed(i)*132;
            dart(c,0,0,a,len,seed(44+i)*12,rgb("#3088ff",flash*.28));
        }
    }
    switch(type){
        case 0: // Scissors. Two arcs with different curvature and brush weight.
            if(front){
                arc(-38+10*open,516,111,8.5,1,0,0);
                arc(42-14*open,422,-78,5.6,.92,0,1,.12);
            }else moon(8,232,102,185,344,4.3,.55);
            break;
        case 1: // Return stroke winding around the two silhouettes.
            if(front){
                moon(-17+open*9,244,97,152,-22,9.4,1,0,-14,true);
                moon(23,185,112,223,354,3.7,.86,13,50);
            }else moon(-18+open*9,244,121,14,-191,12,.98,0,-16);
            break;
        case 2: // Foreshortened low thrust, with a wave reflected below it.
            if(front){
                arc(-11,556,-65,8.5,1,-8,-8);
                arc(-8,484,68,3.5,.85,-9,4,.08);
            }else moon(-9,196,55,108,336,7,.9,22,-23);
            break;
        case 3: // Rising hook, lower edge climbs from the floor.
            if(front){
                moon(-17,143,196,116,-74,10.6,1,-101,5,true);
                moon(-4,119,172,84,-89,3.8,.82,-13,-3,true);
            }else moon(33,218,109,235,378,7,.94,-2,4);
            break;
        case 4: // Heavy resolving cut, follow-through sweeps towards the loser.
            if(front){
                arc(16,522,-138,11.4,1,0,-15);
                arc(17,492,-105,3.4,.74,-14,-44,.14);
            }else moon(12,174,153,198,379,10,.93,29,28);
            break;
        case 5: // Broken edge, with two disjoint pieces spinning back.
            if(front){
                moon(-23,150,147,238-4*f,135-4*f,8,.96,23,7);
                moon(13,172,127,117+3*f,201+3*f,4.3,.88,41,-8,true);
            }else arc(-48,368,72,8,.76,-22,16);
            break;
    }
    c.restore();
    if(!front)return;
    for(let i=0;i<56;i++){
        const k=seed(i+type*71);
        const t=clamp((f+1-k*2)/(9+seed(i+33)*10));
        if(t<=0||t>=1)continue;
        const a=[(i%4)*90+34+k*29,k*360,(i%2)*180-24+k*42,-160+k*142,-59+k*109,108+k*127][type]*rad;
        const r=(106+156*seed(i+44))*(1-(1-t)**2.8);
        const x=cos(a)*r,y=sin(a)*r+t*t*63;
        const shard=type===5&&i%4===0;
        const len=(shard?27:3+seed(i+2)*13)*(1-t)**1.4;
        const width=(shard?4:.75+seed(i+14)*1.42)*(1-t*.7);
        const ink=i%5===0?"#fee4a5":i%3?"#32baff":"#676aff";
        glow(c,x,y,width*6,ink,.77*(1-t));
        dart(c,x,y,a+t*.4,len,width,rgb(ink,1-t),len*.66);
        dart(c,x,y,a+t*.4,len*.79,width*.45,rgb("#ffffff",1-t),len*.32);
        if(i%11===0)star(c,x,y,12*(1-t),a,"#8bcbff");
    }
    glow(c,0,0,112,"#046bff",.89*flash);
    glow(c,0,0,64,"#79efff",.87*flash);
    star(c,0,0,96*flash,.12+f*.055,"#80e6ff",.042);
}

function bakeClashes(frame){
    const ticks=[0,1,2,3,4,5,6,7,8,10,12,14];
    for(let kind=0;kind<6;kind++)for(let j=0;j<ticks.length;j++)for(let layer=0;layer<2;layer++){
        const scale=layer?1:.5;
        const c=createCanvas(624*scale,432*scale),g=c.getContext("2d");
        g.scale(scale,scale);g.translate(312,216);
        clash(g,kind,ticks[j],layer===1);
        frame(2000+kind*100+j*2+layer,312*scale,216*scale,c);
    }
}
module.exports={bakeClashes,clash};
