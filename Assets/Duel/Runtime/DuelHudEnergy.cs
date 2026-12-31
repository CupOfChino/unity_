using Duel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        readonly Texture2D socketFace=Jewel(0), crystal=Jewel(1), sunstone=Jewel(2);

        // All slots share three baked faces. The fill is a cropped face, never
        // a squashed gem, so its top edge tracks the amount still being earned.
        static Texture2D Jewel(int style)
        {
            const int n=96;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                float u=(i+.5f)*2/n-1, v=(j+.5f)*2/n-1;
                float x=Mathf.Abs(u), y=Mathf.Abs(v), d=x+y;
                if(d>=1) continue;
                float light=.5f+.45f*(v-u);
                var rim=Color.Lerp(Hex(0x95603a),Hex(0xffedbd),light);
                Color c;
                if(style==0)
                {
                    c=d>.94f?Hex(0x181018):d>.8f?rim:d>.67f?Hex(0x09070e):
                        Color.Lerp(Hex(0x161723),Hex(0x39303c),.5f-.6f*v);
                }
                else
                {
                    if(d>.77f) continue;
                    var baseColor=style==1?Hex(0x087c88):Hex(0xcd601b);
                    var bright=style==1?Hex(0x4ff8ed):Hex(0xffd350);
                    float facet=x>y?(u<0?.93f:.60f):(v>0?1:.37f);
                    c=Color.Lerp(baseColor,bright,facet);
                    if(d<.41f) c=Color.Lerp(bright,Color.white,.44f+.93f*v);
                    if(d>.68f || (u<0 && v>0 && d>.42f)) c=Color.Lerp(c,Color.white,.65f);
                }
                c.a=Mathf.Clamp01(((style==0?1:.77f)-d)*n*.5f);
                pixels[j*n+i]=c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        const float EnergyY=201, EnergyX=66, GemSize=43, GemSpacing=44;
        const float EnergyWidth=GemSize+GemSpacing*(Fight.MaxEnergy-1);

        void ExplainEnergy(in Fighter f)
        {
            float x=hoverFirst?64:891;
            Box(x,232,645,94,Hex(0x120e14,.98f));
            Border(x,232,645,94,brass);
            string progress=f.EnergyCount==Fight.MaxEnergy?"已满":"下一颗 "+(f.EnergyRemainder*100/Fight.EnergyUnit)+"%";
            string title=$"能量    {f.EnergyCount} / {Fight.MaxEnergy}    ·    {progress}";
            string hint="被连击 3 次后按 "+Button(DuelAction.Guard)+" 解控，消耗 1 颗";
            if(f.EscapeCooldown>0) hint+="（冷却 "+Cooldown(f)+"）";
            if(f.IsRien) hint+="    ·    长按 "+Button(DuelAction.Special)+" 半秒耗 1 颗补缺，集齐九把按 "+Button(DuelAction.Finale);
            else if(f.IsNinja)hint+=Layout.Hint("    ·    W 花 1 豆留影，满 3 豆按 F");
            else if(f.Kit.Ultimate!=null) hint+="    ·    满 3 颗，"+Command(f.Kit.Ultimate)+" 发动"+ShortName(f.Kit.Ultimate);
            Label(x+19,258,607,title,21,f.Charged?gold:mint,TextAnchor.MiddleLeft,true);
            Label(x+19,297,607,hint,Fit(hint,18,607),ivory,TextAnchor.MiddleLeft);
        }

        void EnergyRow(in Fighter f,bool left,StatusPanel panel)
        {
            const float size=GemSize, top=EnergyY-size*.5f;
            float origin=left?EnergyX:1600-EnergyX-EnergyWidth;
            if(new Rect(origin,top,EnergyWidth,size).Contains(pointer))
            {
                hoverEnergy=true;
                hoverFirst=left;
            }
            int whole=f.EnergyCount;
            bool ready=f.Charged;
            for(int i=0;i<Fight.MaxEnergy;i++)
            {
                float x=origin+size*.5f+GemSpacing*(left?i:Fight.MaxEnergy-1-i);
                Box(x-size*.5f,top,size,size,Color.white,0,socketFace);
                if(i>whole || (i==whole && f.EnergyRemainder==0)) continue;
                float h=1;
                if(i==whole)
                {
                    // Equal areas represent equal gains, including near either tip.
                    float fraction=f.EnergyRemainder/(float)Fight.EnergyUnit;
                    float fill=fraction<.5f?Mathf.Sqrt(fraction*.5f):1-Mathf.Sqrt((1-fraction)*.5f);
                    h=.115f+.77f*fill;
                }
                var image=Widget<RawImage>(x-size*.5f,top+size*(1-h),size,size*h,i==whole?Hex(0x72d5df):Color.white);
                image.texture=ready?sunstone:crystal;
                image.uvRect=new Rect(0,0,1,h);
                if(i<whole)
                {
                    Gem(x,EnergyY,6,Hex(0xfffdfa,.82f));
                    if(i==whole-1 && panel.Glow>0)
                    {
                        float flash=panel.Glow/15f;
                        var light=Hex(0xfffcdf,flash);
                        Box(x-19,EnergyY-1,38,2,light);
                        Box(x-1,EnergyY-18,2,36,light);
                        Gem(x,EnergyY,11*flash,light);
                    }
                }
            }
        }

        void Meter(float x,float y,float width,float ratio,Color tint,bool left,int steps)
        {
            Box(x-2,y-2,width+4,14,Hex(0x0e0b0f,.96f));
            Box(x,y,width,10,Hex(0x403335));
            float amount=width*Mathf.Clamp01(ratio);
            float start=left?x+width-amount:x;
            if(amount>0)
            {
                Box(start,y,amount,10,tint);
                Box(start,y,amount,2,Hex(0xffffff,.36f));
            }
            for(int i=1;i<steps;i++) Box(x+i*width/steps,y,2,10,coal);
        }
    }
}
