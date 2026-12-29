using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        const float Height=474*BodyScale;
        readonly Sprite[] blood=new Sprite[24];
        readonly MarkSet[] marks={new MarkSet(),new MarkSet()};
        sealed class MarkSet
        {
            public SpriteRenderer eyeMark,glint,halo,veil;
            public readonly SpriteRenderer[] drops=new SpriteRenderer[10];
            public int fadeTicks,grantTicks,hitTicks,blindTicks;
            public bool blindFlip;
        }
        void SetupMarks()
        {
            var atlas=Resources.Load<Texture2D>("Duel/Fx/field");
            for(int i=0;i<24;i++)
                blood[i]=Sprite.Create(atlas,new Rect(i%6*256,896-i/6*256,256,256),Vector2.one*.5f,1);
            var drop=Sprite.Create(atlas,new Rect(1408,48,64,64),Vector2.one*.5f,1);
            foreach(var mark in marks)
            {
                mark.eyeMark=Renderer("Foreseen",15); mark.eyeMark.sprite=Load("foreseen");
                mark.halo=Renderer("Eye halo",13); mark.halo.sprite=clips["flare"][3];
                mark.glint=Renderer("Eye line",14);
                mark.veil=Renderer("Blood barrier",4);
                for(int i=0;i<mark.drops.Length;i++)
                {
                    mark.drops[i]=Renderer("Blood drop",5);
                    mark.drops[i].sprite=drop;
                }
            }
            ClearMarks();
        }
        void ClearMarks()
        {
            foreach(var mark in marks)
            {
                mark.fadeTicks=mark.grantTicks=mark.hitTicks=mark.blindTicks=0;
                mark.eyeMark.enabled=mark.halo.enabled=mark.glint.enabled=mark.veil.enabled=false;
                foreach(var drop in mark.drops)drop.enabled=false;
            }
        }
        static void Place(SpriteRenderer r,float x,float y,float width,float height,float angle,Color tint)
        {
            r.enabled=true;
            r.transform.SetPositionAndRotation(new Vector3(x,900-Floor+y,0),Quaternion.Euler(0,0,angle));
            r.transform.localScale=new Vector3(width/r.sprite.rect.width,height/r.sprite.rect.height,1);
            r.color=tint;
        }
        // Board -2 attaches to the victim's feet after 0.1 s, then plays once for
        // 0.8 s. A new hit restarts the same layer instead of stacking silhouettes.
        const int BlindDelay=Fight.Rate/10, BlindDuration=Fight.Rate*4/5;
        void DrawBlind(EgoView view,MarkSet mark,Fighter f)
        {
            int remaining=mark.blindTicks;
            if(remaining<=0 || remaining>BlindDuration || f.Transforming || f.Transformed)return;
            var frames=clips["blind"];
            var art=frames[(BlindDuration-remaining)*frames.Length/BlindDuration];
            float scale=252*EgoUnit*art.pixelsPerUnit/Mathf.Max(art.rect.width,art.rect.height);
            ReadyLayer(view,art,6,f.X,f.Drift.Height+105*EgoUnit,scale,0,
                       .92f*Mathf.Clamp01(remaining/7f),mark.blindFlip);
        }
        void UpdateMarks(Match m,Feedback e)
        {
            UpdateMark(m.Frame,marks[0],m.P1,last1,(e.BlindHits&1)!=0);
            UpdateMark(m.Frame,marks[1],m.P2,last2,(e.BlindHits&2)!=0);
        }
        void UpdateMark(int frame,MarkSet mark,Fighter a,Fighter prior,bool blindHit)
        {
            mark.eyeMark.enabled=mark.halo.enabled=mark.glint.enabled=false;
            if(a.Kit.Evasion!=null && a.Mode==Motion.Evade && (a.Role!=Role.Val || a.Foresaw))
            {
                // Authored dodge pivot (210,477), light point (207,119). The echo never owns this mark.
                float x=a.X+a.Face*3*BodyScale,y=a.Drift.Height+358*BodyScale;
                float front=x+a.Face*.55f*Height,up=y+.1f*Height;
                float opacity=Mathf.Clamp01((19-a.Age)/6f);
                float size=.30f*Height;
                mark.eyeMark.flipX=a.Face>0;
                Place(mark.eyeMark,front,up,size,size,0,new Color(1,1,1,opacity));
                Place(mark.halo,front,up,size*1.29f,size*1.29f,0,new Color(1,.23f,.23f,.24f*opacity));
                mark.glint.sprite=clips["eye"][Mathf.Min(a.Age/2,5)];
                mark.glint.flipX=a.Face<0;
                Place(mark.glint,x,y,Height*2.2f,Height*.3f,0,new Color(1,1,1,.9f*opacity*Mathf.Clamp01(a.Age/5f)));
            }
            // Read the effective dodge, including the last one before overheating.
            // Other cues are edges, so a hit stop cannot spawn the same flash twice.
            if(a.EyeHot && !prior.EyeHot)
                Spawn("heat",a.X+a.Face*Height*.54f,Height*.84f,a.Face,165,12,0,.91f,14);
            if(a.Attacking && a.Boosted && (!prior.Boosted || prior.Skill!=a.Skill || a.Age<prior.Age))
            {
                Spawn("streak",a.X-115*a.Face,118,a.Face,760,-1,4*a.Face,.91f,12);
                Spawn("spark",a.X+65*a.Face,132,a.Face,305,7,13*a.Face,.88f,11);
            }
            if(a.Transformed || a.Transforming)mark.blindTicks=0;
            else if(blindHit)
            {
                mark.blindTicks=BlindDelay+BlindDuration;
                // The original right-side victim faces left. Lock that orientation
                // through a crossing cut while the foot anchor follows the fighter.
                mark.blindFlip=a.Face>0;
            }
            else if(mark.blindTicks>0)mark.blindTicks--;
            if(a.HotTremor && !prior.HotTremor)
                Spawn("heat",a.X,Height*.42f,a.Face,465,-1,0,.83f,16);
            if(a.Shield>prior.Shield)mark.grantTicks=18;
            if(a.Shield<prior.Shield)mark.hitTicks=11;
            if(a.Shield>0)mark.fadeTicks=12;
            else if(mark.fadeTicks>0)mark.fadeTicks--;
            float t=frame/60f;
            float life=mark.fadeTicks/12f;
            mark.veil.enabled=mark.fadeTicks>0;
            if(mark.veil.enabled)
            {
                float size=Height*1.66f*(1-.055f*mark.grantTicks/18f+.015f*mark.hitTicks/11f+.008f*Mathf.Sin(t*3)+.072f*(1-life));
                mark.veil.sprite=blood[(int)(t*16)%24];
                Place(mark.veil,a.X,a.Drift.Height+.46f*Height,size,size,3*Mathf.Sin(t*1.9f),
                    new Color(1,1,1,life*(.83f+.15f*mark.grantTicks/18f+.17f*mark.hitTicks/11f)));
            }
            for(int i=0;i<mark.drops.Length;i++)
            {
                var r=mark.drops[i];
                if(mark.fadeTicks==0){r.enabled=false;continue;}
                float s=Mathf.Repeat(t*(.62f+.019f*i)+i*.391f,1);
                float angle=i*2.4f+.46f*s+t*.33f;
                float radius=(.67f+.066f*s+.09f*(1-life))*Height;
                float size=(.035f+.009f*(i%5))*Height;
                Place(r,a.X+Mathf.Cos(angle)*radius,a.Drift.Height+.46f*Height+Mathf.Sin(angle)*radius,
                    size,size,0,new Color(1,1,1,Mathf.Sin(s*Mathf.PI)*.86f*life));
            }
            if(mark.hitTicks>0)mark.hitTicks--;
            if(mark.grantTicks>0)mark.grantTicks--;
        }
    }
}
