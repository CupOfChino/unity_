using Duel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        // Atlas authored by Tools/BladeTitle.cjs. Each hand has its own pivot.
        // The bars clip the portrait, the title is never mirrored with the art.
        readonly Texture2D bladeTitle = Resources.Load<Texture2D>("Duel/BladeTitle");

        void BladeTitle(int tick, in Fighter actor)
        {
            int side=actor.Face;
            float enter=Mathf.SmoothStep(0,1,(tick+1)/6f);
            float exit=Mathf.SmoothStep(0,1,(tick-25)/8f);
            float show=1-exit;
            float progress=tick/(float)Stage.BladeTitleFrames;
            float draw=Mathf.SmoothStep(0,1,tick/12f)*.69f+.31f*progress;
            float flash=Mathf.Clamp01(1-Mathf.Abs(tick-25)/5f);
            float opacity=enter*show;
            float X(float x) => side>0 ? x : 1600-x;

            void Layer(int u,int v,int w,int h,float x,float y,float scale,float alpha,float angle=0)
            {
                if(alpha<=0)return;
                var layer=Widget<RawImage>(X(x)-w*scale/2,y-h*scale/2,w*scale,h*scale,
                    new Color(1,1,1,Mathf.Clamp01(alpha)),angle*side);
                layer.texture=bladeTitle;
                layer.uvRect=new Rect((side>0?u:u+w)/1792f,1-(v+h)/1600f,side*w/1792f,h/1600f);
            }

            Layer(848,0,912,816,406,458,.94f+progress*.12f,.87f*show,9-24*progress);
            float crest=1158+142*(1-enter)+exit*85;
            Layer(840,832,940,580,crest,438,1,opacity);
            float slide=-178*(1-enter)+38*progress;
            Layer(0,0,832,816,404+slide,500,.94f+.06f*progress,show);

            // The hilt slides along the blade, which stays behind the saya mouth.
            const float angle=12*Mathf.Deg2Rad;
            float left=223+slide-76*draw, height=631+16*draw;
            float gap=382+150*draw;
            float hand=left+gap*Mathf.Cos(angle), y=height-gap*Mathf.Sin(angle);
            Layer(0,832,816,330,hand-132,y+11,1,show);
            Layer(0,1178,600,355,left-50,height+12.5f,1,show);
            float glint=177+(gap-388)*Mathf.SmoothStep(0,1,(tick-4)/14f);
            Layer(864,1424,860,164,left+glint*Mathf.Cos(angle),height-glint*Mathf.Sin(angle),
                .22f+.23f*draw,show*(.86f+.14f*flash),12);

            float center=X(crest);
            Label(center-170,315,340,"刀 忍",27,Hex(0x9eeaff,opacity),bold:true);
            const string name="十 亿 响 刀 落";
            Label(center-350,442,700,name,87,Hex(0x020a19,.94f*opacity),bold:true);
            Label(center-350,436,700,name,87,Hex(0xedfcff,opacity),bold:true);
            Layer(864,1424,860,164,400+76*draw,604,.6f+1.6f*flash,flash,12);
            float bar=108*show;
            Box(0,0,1600,bar,Hex(0x020611,show));
            Box(0,900-bar,1600,bar,Hex(0x020611,show));
            Box(0,bar,1600,2,Hex(0x80ccf8,opacity));
            Box(0,898-bar,1600,2,Hex(0x80ccf8,opacity));
        }
    }
}
