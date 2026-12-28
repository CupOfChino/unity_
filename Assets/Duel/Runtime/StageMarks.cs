using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        const float Height=474*BodyScale;
        SpriteRenderer eyeMark,glint,halo,veil;
        readonly Sprite[] blood=new Sprite[24];
        readonly SpriteRenderer[] drops=new SpriteRenderer[10];
        int fadeTicks,grantTicks,hitTicks;

        void SetupMarks()
        {
            eyeMark=Renderer("Foreseen",15); eyeMark.sprite=Load("foreseen");
            halo=Renderer("Eye halo",13); halo.sprite=clips["flare"][3];
            glint=Renderer("Eye line",14);
            veil=Renderer("Blood barrier",4);
            var atlas=Resources.Load<Texture2D>("Duel/Fx/field");
            for(int i=0;i<24;i++)
                blood[i]=Sprite.Create(atlas,new Rect(i%6*256,896-i/6*256,256,256),Vector2.one*.5f,1);
            var drop=Sprite.Create(atlas,new Rect(1408,48,64,64),Vector2.one*.5f,1);
            for(int i=0;i<drops.Length;i++)
            {
                drops[i]=Renderer("Blood drop",5);
                drops[i].sprite=drop;
            }
            ClearMarks();
        }
        void ClearMarks()
        {
            fadeTicks=grantTicks=hitTicks=0;
            eyeMark.enabled=halo.enabled=glint.enabled=veil.enabled=false;
            foreach(var drop in drops)drop.enabled=false;
        }
        static void Place(SpriteRenderer r,float x,float y,float width,float height,float angle,Color tint)
        {
            r.enabled=true;
            r.transform.SetPositionAndRotation(new Vector3(x,900-Floor+y,0),Quaternion.Euler(0,0,angle));
            r.transform.localScale=new Vector3(width/r.sprite.rect.width,height/r.sprite.rect.height,1);
            r.color=tint;
        }
        void UpdateMarks(Match m)
        {
            bool first=m.P1.Role==Role.Val;
            Fighter a=first?m.P1:m.P2,b=first?m.P2:m.P1,prior=first?last2:last1;
            eyeMark.enabled=halo.enabled=glint.enabled=false;
            if(a.Mode==Motion.Evade)
            {
                // Authored dodge pivot (210,477), light point (207,119). The echo never owns this mark.
                float x=a.X+a.Face*3*BodyScale,y=a.Drift.Height+358*BodyScale;
                float front=x+a.Face*.55f*Height,up=y+.1f*Height;
                float opacity=Mathf.Clamp01((19-a.Age)/6f);
                float size=.30f*Height;
                eyeMark.flipX=a.Face>0;
                Place(eyeMark,front,up,size,size,0,new Color(1,1,1,opacity));
                Place(halo,front,up,size*1.29f,size*1.29f,0,new Color(1,.23f,.23f,.24f*opacity));
                glint.sprite=clips["eye"][Mathf.Min(a.Age/2,5)];
                glint.flipX=a.Face<0;
                Place(glint,x,y,Height*2.2f,Height*.3f,0,new Color(1,1,1,.9f*opacity*Mathf.Clamp01(a.Age/5f)));
            }
            if(b.Shield>prior.Shield)grantTicks=18;
            if(b.Shield<prior.Shield)hitTicks=11;
            if(b.Shield>0)fadeTicks=12;
            else if(fadeTicks>0)fadeTicks--;
            float t=m.Frame/60f;
            float life=fadeTicks/12f;
            veil.enabled=fadeTicks>0;
            if(veil.enabled)
            {
                float size=Height*1.66f*(1-.055f*grantTicks/18f+.015f*hitTicks/11f+.008f*Mathf.Sin(t*3)+.072f*(1-life));
                veil.sprite=blood[(int)(t*16)%24];
                Place(veil,b.X,b.Drift.Height+.46f*Height,size,size,3*Mathf.Sin(t*1.9f),
                    new Color(1,1,1,life*(.83f+.15f*grantTicks/18f+.17f*hitTicks/11f)));
            }
            for(int i=0;i<drops.Length;i++)
            {
                var r=drops[i];
                if(fadeTicks==0){r.enabled=false;continue;}
                float s=Mathf.Repeat(t*(.62f+.019f*i)+i*.391f,1);
                float angle=i*2.4f+.46f*s+t*.33f;
                float radius=(.67f+.066f*s+.09f*(1-life))*Height;
                float size=(.035f+.009f*(i%5))*Height;
                Place(r,b.X+Mathf.Cos(angle)*radius,b.Drift.Height+.46f*Height+Mathf.Sin(angle)*radius,
                    size,size,0,new Color(1,1,1,Mathf.Sin(s*Mathf.PI)*.86f*life));
            }
            if(hitTicks>0)hitTicks--;
            if(grantTicks>0)grantTicks--;
        }
    }
}
