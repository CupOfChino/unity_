using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // Match the three source sheets and their independent pivots from
        // mods/boss战 瓦伦希娜/src/ExecutionReadyEffect.cs.
        readonly Sprite[] readyRear=ReadyFrames("rear",320,176,160,106);
        readonly Sprite[] readyFront=ReadyFrames("front",224,88,112,73);
        readonly Sprite[] readyBlade=ReadyFrames("weapon",156,166,78,83);
        readonly Sprite[] heartFire=HeartFrames();

        // Both mod checkouts use the very same glow sequence. The editor attaches it
        // to the floor under a living fighter, never to a pose echo or a weapon bone.
        static Sprite[] HeartFrames()
        {
            var frames=new Sprite[20];
            for(int n=0;n<frames.Length;n++)
                frames[n]=Load("Ego/Heart/xin_glow_"+(n+1).ToString("00"));
            return frames;
        }

        void DrawHeart(EgoView view,Match m,Fighter f,SpriteRenderer actor)
        {
            if(f.Hp<=0 || (f.Role!=Role.Val && f.Role!=Role.Verg))return;
            // 18 fps, y=82, max dimension=249 in the 148-unit source stage.
            // Preserve the transparent foot margin. The front plane belongs to the
            // face and weapon, with the barrier and charged effects outside the glow.
            int frame=(m.Frame*18/Fight.Rate+(f.Role==Role.Val?0:9))%heartFire.Length;
            var frameArt=heartFire[frame];
            float scale=249*EgoUnit/Mathf.Max(frameArt.rect.width,frameArt.rect.height);
            float opacity=m.Intro>0?.18f:f.Attacking||f.Stunned?.33f:
                          f.Charged?.54f:f.Shield>0?.68f:.76f;
            ReadyLayer(view,frameArt,-4,f.X,f.Drift.Height+82*EgoUnit,scale,0,
                       opacity*actor.color.a,f.Face<0);
        }

        static Sprite[] ReadyFrames(string name,int w,int h,int x,int y)
        {
            var sheet=Resources.Load<Texture2D>("Duel/Ego/valenna_ready_"+name);
            var result=new Sprite[48];
            for(int n=0;n<result.Length;n++)
                result[n]=Sprite.Create(sheet,new Rect(n%6*w,(7-n/6)*h,w,h),
                    new Vector2(x/(float)w,1-y/(float)h),1,0,SpriteMeshType.FullRect);
            return result;
        }

        void ReadyLayer(EgoView view,Sprite image,int order,float x,float y,
                        float scale,float rotation,float opacity,bool flip=false)
        {
            var r=EgoRenderer(view,order);
            r.sprite=image;
            r.flipX=flip;
            Place(r,x,y,image.rect.width*scale,image.rect.height*scale,rotation,
                  new Color(1,1,1,opacity));
        }

        void DrawReadiness(EgoView view,Match m,Fighter f,int rivalX,SpriteRenderer actor)
        {
            DrawHeart(view,m,f,actor);
            if(m.Intro>0 || f.Hp<=0)return;
            if(f.Role==Role.Val)
            {
                if(f.Charged)
                {
                    int n=m.Frame*16/Fight.Rate%48;
                    float y=f.Drift.Height+.025f*Height;
                    ReadyLayer(view,readyRear[n],-2,f.X,y,Height/128f,0,1);
                    ReadyLayer(view,readyFront[n],6,f.X,y,Height/128f,0,1);
                    if(actor.sprite==poses[0]["idle"])
                    {
                        // The edge shimmer in the source atlas is cropped from (-12,286).
                        float x=f.X+(actor.flipX?-1:1)*(66-actor.sprite.pivot.x)*BodyScale;
                        float bladeY=f.Drift.Height+(actor.sprite.rect.height-369-actor.sprite.pivot.y)*BodyScale;
                        ReadyLayer(view,readyBlade[n],5,x,bladeY,BodyScale,0,1,actor.flipX);
                    }
                }
                if(f.ResupplyTicks>0 && f.NeedsAmmo)DrawReload(view,f);
            }
            else if(f.Role==Role.Verg && f.Charged)
                DrawBloodPearls(view,f,m.Frame,rivalX-f.X);
        }

        void DrawReload(EgoView view,Fighter f)
        {
            // The idle sprite faces left. Both movement cycles face right.
            // Anchor the small vortex to the grip rather than the tip of the scabbard.
            bool running=f.Mode==Motion.Walk && f.Running;
            float progress=f.ResupplyTicks/(float)PlatformEffects.ReloadTime;
            int frame=(int)(progress*48)%48;
            float x=f.X-f.Face*(running?108:124)*BodyScale;
            float y=f.Drift.Height+(running?222:246)*BodyScale;
            float scale=.58f+.25f*Mathf.Sin(progress*Mathf.PI);
            float spin=progress*2*Mathf.PI;
            float rise=y-19+progress*36;
            float tilt=f.Face*(18+9*Mathf.Sin(spin));
            ReadyLayer(view,readyRear[frame],7,x,rise,scale,tilt,1,f.Face<0);
            ReadyLayer(view,readyFront[frame],9,x,rise,scale,tilt,1,f.Face<0);
            // The travelling glint makes the half-second refill legible while running.
            float arc=Mathf.Cos(spin)*56;
            ReadyLayer(view,clips["flare"][3],8,x+f.Face*arc,rise+19*Mathf.Sin(spin)+arc*.31f,
                .24f,spin*35,.96f);
        }

        void DrawBloodPearls(EgoView view,Fighter f,int tick,int gap)
        {
            // Leave the close, circular barrier readable. The ultimate mark has
            // independently rising outer streams with a specular core and small wake.
            float seconds=tick/(float)Fight.Rate;
            for(int i=0;i<12;i++)
            {
                int side=(i&1)==0?-1:1;
                float seed=i*2.39996f;
                float rise=Mathf.Repeat(seconds*(.33f+.024f*(i%4))+i*.415f,1);
                float phase=rise*5.3f+seed;
                float depth=Mathf.Cos(phase);
                float fade=Mathf.Clamp01(Mathf.Min(rise,1-rise)*7);
                float pulse=.5f+.5f*Mathf.Sin(7.4f*seconds+seed);
                float width=Height*(.22f+.11f*pulse+.06f*(i%3));
                // Keep the inside stream between the fighters at close range.
                float radius=.87f+.215f*Mathf.Sin(phase)+.085f*Mathf.Cos(seed);
                float squeeze=side*gap<=0?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1.6f,Mathf.Abs(gap)/Height));
                float x=f.X+side*Height*radius*(1-.62f*squeeze);
                width*=1-.28f*squeeze;
                float y=f.Drift.Height+Height*(rise*1.42f-.065f);
                float opacity=fade*(f.Attacking?.72f:1f);
                int order=depth>0 && squeeze<.6f?6:-2;
                var pearl=EgoSprite("ego-pearl",5+(int)(pulse*15));
                ReadyLayer(view,pearl,order,x,y,width/pearl.rect.width,phase*52,opacity);
                ReadyLayer(view,clips["flare"][3],order+1,x-width*.043f,y+width*.051f,
                    width*.00174f,phase*32,opacity*(.68f+.32f*pulse));
                var wake=marks[0].drops[0].sprite;
                float lean=side*depth;
                ReadyLayer(view,wake,order,x-lean*13,y-width*.30f,width*.003f,-lean*24,opacity*.95f);
                ReadyLayer(view,wake,order,x-lean*22,y-width*.47f,width*.0019f,-lean*24,opacity*.65f);
            }
        }
    }
}
