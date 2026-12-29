using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        const float BurstLifetime=1.03f;
        readonly struct BurstPopup
        {
            public readonly int Frame;
            public readonly string Load,Damage;
            public BurstPopup(in Feedback hit,int frame)
            {
                Frame=frame;
                Load=(hit.BurstLoad/hit.Bursts).ToString();
                Damage=hit.HotBurst?hit.HotDamagePerBurst.ToString():null;
            }
        }

        // Mirror the framework's TremorBurstDisplay. Each detonation owns a row.
        // The original notice never changes. The extra icon and damage use the
        // final draw pass across both fighters, including during a stagger.
        enum BurstLayer { Notice, Load, Damage }
        void BurstOverlay(Match match,Stage stage)
        {
            if(first.Rows.Count+second.Rows.Count==0) return;
            float a=stage.ScreenX(match.P1.X), b=stage.ScreenX(match.P2.X);
            if(first.Rows.Count>0 && second.Rows.Count>0 && Mathf.Abs(a-b)<242)
            {
                float middle=Mathf.Clamp((a+b)*.5f,250,1350);
                float offset=a<=b?-121:121;
                a=middle+offset;
                b=middle-offset;
            }
            for(var layer=BurstLayer.Notice;layer<=BurstLayer.Damage;layer++)
            {
                BurstRows(stage,match.P1,first,match.Frame,a,layer);
                BurstRows(stage,match.P2,second,match.Frame,b,layer);
            }
        }

        void BurstRows(Stage stage,in Fighter f,StatusPanel panel,int frame,float x,BurstLayer layer)
        {
            var rows=panel.Rows;
            if(rows.Count==0) return;
            // Keep pairs together at either wall. Older groups move up when
            // another hit bursts within the same 1.03 second display window.
            x=Mathf.Clamp(x,122,1478);
            float center=stage.GroundY-(156+f.Drift.Height)*stage.Projection;
            float age=(frame-rows[rows.Count-1].Frame)/(float)Fight.Rate;
            float rise=24f*Mathf.Clamp01(age/BurstLifetime);
            float scaleY=Mathf.Min(1,354f/(78*rows.Count));
            float y=Mathf.Clamp(center-70-rise,317+78*scaleY*(rows.Count-1),588);
            for(int j=rows.Count-1;j>=0;j--,y-=78*scaleY)
            {
                var entry=rows[j];
                bool hot=entry.Damage!=null;
                if(layer==BurstLayer.Damage && !hot) continue;
                age=(frame-entry.Frame)/(float)Fight.Rate;
                float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,BurstLifetime,age));
                var amber=Hex(0xffd645,alpha);
                var ink=Hex(0x130d09,alpha);
                var white=new Color(1,1,1,alpha);
                if(layer==BurstLayer.Notice)
                {
                    float wobble=Mathf.Sin(age*63f)*6.67f*(1-Mathf.Clamp01(age/.44f));
                    StatusIcon(StatusKind.Burst,x+(-65+wobble)*scaleY,y+25*scaleY,21*scaleY,white);
                    Label(x+(-44+wobble)*scaleY,y+36*scaleY,111*scaleY,"震颤引爆！",
                        Mathf.RoundToInt(21*scaleY),amber,bold:true);
                    StrokeLast(ink,1.5f*scaleY);
                    continue;
                }
                float gainWidth=47+entry.Load.Length*31;
                float damageWidth=hot?42+entry.Damage.Length*27:0;
                float left=x-(gainWidth+(hot?9+damageWidth:0))*.5f*scaleY;
                if(layer==BurstLayer.Load)
                {
                    Box(left,y-22*scaleY,44*scaleY,44*scaleY,white,0,nib);
                    Label(left+47*scaleY,y,(gainWidth-47)*scaleY,entry.Load,
                        Mathf.RoundToInt(49*scaleY),ink,bold:true);
                    StrokeLast(amber,2.8f*scaleY);
                }
                else
                {
                    left+=(gainWidth+9)*scaleY;
                    StatusIcon(StatusKind.HotTremor,left,y-19*scaleY,38*scaleY,white);
                    Label(left+42*scaleY,y,(damageWidth-42)*scaleY,entry.Damage,
                        Mathf.RoundToInt(44*scaleY),Hex(0x8e241e,alpha),bold:true);
                    StrokeLast(white,3*scaleY);
                }
            }
        }
    }
}
