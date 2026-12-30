using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        // Trial order, separate from the artwork ID in the companion pack.
        static readonly int[] weaponIds={1,5,8,2,4,7,3,6,9};
        static readonly string[] handStages={"起手","衔接","收尾"};
        static readonly string[] tiers={"狂乱","狂乱 · 渐强","狂乱 · 渐强 · 安魂弥撒"};
        static string RienTier(int tier) => tiers[Mathf.Clamp(tier,0,2)];
        readonly Texture2D seal=Resources.Load<Texture2D>("Duel/RienSeal");
        readonly Texture2D petal=Resources.Load<Texture2D>("Duel/RienPetal");
        readonly Texture2D[] stars={
            null, Resources.Load<Texture2D>("Duel/RienStar1"),
            Resources.Load<Texture2D>("Duel/RienStar2"),Resources.Load<Texture2D>("Duel/RienStar3")
        };
        readonly Texture2D[,] hands=new Texture2D[2,9];
        readonly Rect[] clearRects=new Rect[2];
        bool localRien;
        int rienFrame;

        bool RienClear(Stage stage,in Fighter f,int seat)
        {
            clearRects[seat]=default;
            int age=stage.ClearAge(seat);
            if(!f.IsRien || age<0 || f.Hp==0)return false;
            float time=age/(float)Fight.Rate;
            float alpha=Mathf.Clamp01(Mathf.Min((time+1f/Fight.Rate)*12,(2.48f-time)*3));
            float height=313*stage.Projection;
            float cell=Mathf.Max(2,Mathf.Round(height*scale*1.24f/41))/scale;
            float x=Mathf.Clamp(stage.ScreenX(f.X),22*cell+8,1592-22*cell);
            float y=Mathf.Max(254+5*cell,stage.GroundY-f.Y*stage.Projection-1.19f*height);
            var sign=clearRects[seat]=new Rect(x-22*cell,y-5*cell,44*cell,10*cell);
            Box(sign.x,sign.y,sign.width,sign.height,new Color(1,1,1,alpha),0,
                RienArt.ClearSign(seat,f.R.Level,Mathf.Min(22,(int)(time*16))));
            return true;
        }

        Texture2D HandArt(int index,bool open)
        {
            int form=open?1:0;
            if(!hands[form,index]) hands[form,index]=RienArt.Texture("i"+weaponIds[index]+"f"+form);
            return hands[form,index];
        }

        // Keep the letter upright. Only the five petals and the orbiting star move.
        void OrderSeal(in Fighter f,float x,float y,bool left)
        {
            const float h=46;
            float t=rienFrame/(float)Fight.Rate;
            var r=f.R;
            string key=Layout.Buttons(r.OrderKey);
            Box(x-23,y-23,h,h,Hex(0x05111a,.96f));
            Border(x-23,y-23,h,h,Hex(0x588db0));
            float d=2.04f*h*(1+.04f*Mathf.Sin(t*3.4f));
            Box(x-d/2,y-d/2,d,d,Color.white,5*Mathf.Sin(2*t),seal);
            for(int i=0;i<3+r.Level;i++)
            {
                float seed=i*2.39996f, phase=(t*(.54f+.04f*r.Level)+i*.38f)%1, a=seed+phase*4;
                float u=(.19f+i*.618034f+.06f*Mathf.Sin(a)+.08f*phase)%1;
                float lift=(i%2==0?.5f:-.5f)+.14f+.08f*phase-.48f*phase*phase;
                bool star=i==0 && r.Level>0;
                float b=2*h*(star?.28f:.17f+.04f*Mathf.Cos(seed));
                float w=b*(star?1:.65f+.51f*Mathf.Sin(a));
                Box(x+(u-.5f)*h-w/2,y-lift*h-b/2,w,b,Hex(0xffffff,.92f*Mathf.Sin(phase*Mathf.PI)),
                    (star?12:95)*Mathf.Cos(a),star?stars[r.Level]:petal);
            }
            Label(x-22,y-1,46,key,Fit(key,32,44),Hex(0xf7fdff),TextAnchor.MiddleCenter,true,true);
            if(!r.Started)return;
            float tx=left?295:1235;
            var tint=r.Window<=Fight.Rate?Hex(0xffb387):Hex(0x9edaff);
            int tenths=(r.Window*10+Fight.Rate-1)/Fight.Rate;
            Box(tx,y-19,70,39,Hex(0x040d19,.92f));
            Label(tx,y-2,70,(tenths/10)+"."+(tenths%10)+"s",22,tint,bold:true,serif:true);
            Box(tx,y+18,70,2,Hex(0x416183));
            Box(tx,y+18,70*r.Window/(3f*Fight.Rate),2,tint);
        }

        void RienPanel(in Fighter f,bool left,bool details)
        {
            var r=f.R;
            bool own=left && localRien;
            int side=left?0:1;
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            const float y=260;
            if(!details)
            {
                float start=left?219:1075;
                for(int i=0;i<9;i++)
                {
                    bool registered=(r.Mask&(1<<i))!=0;
                    float x=start+34*i+4*(i/3);
                    Box(x,185,31,31,Hex(0x101016,.84f));
                    Box(x+1,186,29,29,registered?Color.white:Hex(0xb6bed4,.38f),0,HandArt(i,r.Open));
                    if(registered) Box(x,215,31,2,gold);
                }
                string progress=f.IsSuper?"狂乱中":f.Charged?(own?Button(DuelAction.Finale)+"  狂乱":"狂乱就绪"):
                    f.ResupplyTicks>0?"补缺中":"代行  "+r.Count+" / 9";
                float tx=left?542:919;
                Label(tx,EnergyY,139,progress,Fit(progress,19,136),f.Charged?gold:ivory,align,true);
                if(f.ResupplyTicks>0) Box(tx,217,119f*f.ResupplyTicks/Rien.SupplyFrames,3,mint);
            }
            if(!f.IsSuper && f.Hp>0) OrderSeal(f,left?249:1351,y,left);
            // The draw is private until the swing. Replays and spectators never preview a weapon.
            bool hand=f.Attacking && r.Index>=0 && (own || f.Age>=f.Move.Wind);
            if(hand)
            {
                float x=left?377:1021;
                string phase=f.IsSuper?"狂乱":r.Dir>0?"前滑":r.Dir<0?"后撤":handStages[r.Pos];
                Box(x,237,202,46,Hex(0x110f13,.92f));
                Box(x,237,2,46,gold); Box(x+200,237,2,46,gold);
                Box(x+8,240,40,40,Color.white,0,HandArt(r.Index,r.Open));
                Label(x+54,y,84,r.Hand,22,ivory,TextAnchor.MiddleLeft,true);
                Label(x+133,y,56,phase,18,gold,TextAnchor.MiddleRight,true);
            }
            string status=f.Staggered?"易伤 +25%":f.Protected?"保护":f.Mode==Motion.Broken?"破防":
                f.Mode==Motion.Guard?"防御":f.Mode==Motion.Evade?"闪避":"";
            if(status!="")Label(left?377:1021,y,202,status,23,mint,align,true);
            if(linger[side]>0)
            {
                float at=hand||status!="" ? 594 : 377;
                Label(left?at:1600-at-127,y,127,count[side]+"  连击",27,ivory,align,true);
            }
        }

        void UnmaskTitle(Match m)
        {
            float t=1-m.Unmask/(float)Rien.UnmaskFrames;
            float a=Mathf.SmoothStep(0,1,Mathf.Min(t*6,(1-t)*6));
            Box(0,0,1600,88*a,Hex(0x07070a));
            Box(0,900-117*a,1600,117*a,Hex(0x07070a));
            Box(0,900-117*a,1600,2,Hex(0x976646,a));
            Label(340,843,920,(m.UnmaskSide>0?"P1":"P2")+"   里恩    ·    摘 下 假 面",30,Hex(0xffe3ba,a),bold:true);
        }

        void RienSequence(Match m,Fighter f)
        {
            float y=m.Intro>0?810:763;
            string name=RienTier(f.R.Tier);
            Box(536,y-28,528,56,Hex(0x0c0e14,.93f));
            Border(536,y-28,528,56,brass);
            Label(548,y,270,name,Fit(name,21,268),gold,bold:true);
            for(int i=0;i<9;i++)
            {
                float x=842+i*24;
                Gem(x,y,14,i<f.ManualStep?gold:brass);
                if(i>=f.ManualStep) Gem(x,y,11,coal);
            }
        }
    }
}
