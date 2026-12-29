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
            ReadyLayer(view,frameArt,-4,f.X,f.Y+82*EgoUnit,scale,0,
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
                    float y=f.Y+.025f*Height;
                    // The rear sheet includes a solid floor flare. Keep that part of
                    // the ultimate aura clear of the lighter wind around the hilt.
                    if(f.ResupplyTicks==0)
                        ReadyLayer(view,readyRear[n],-2,f.X,y,Height/128f,0,1);
                    ReadyLayer(view,readyFront[n],6,f.X,y,Height/128f,0,1);
                    if(actor.sprite==poses[0]["idle"])
                    {
                        // The edge shimmer in the source atlas is cropped from (-12,286).
                        float x=f.X+(actor.flipX?-1:1)*(66-actor.sprite.pivot.x)*BodyScale;
                        float bladeY=f.Y+(actor.sprite.rect.height-369-actor.sprite.pivot.y)*BodyScale;
                        ReadyLayer(view,readyBlade[n],5,x,bladeY,BodyScale,0,1,actor.flipX);
                    }
                }
            }
            else if(f.Role==Role.Verg && f.Charged)
                DrawBloodPearls(view,f,m.Frame,rivalX-f.X);
            if(f.ResupplyTicks>0 && f.NeedsAmmo)DrawReload(view,f,actor.sprite,actor.flipX);
        }

        // The cylinder sits behind the hip. Idle and walking art face opposite ways.
        Vector2 ReloadGrip(in Fighter f,Sprite pose,bool flip)
        {
            if(pose!=null && grips.TryGetValue(pose,out var grip))
                return new Vector2(f.X+(flip?-grip.x:grip.x),f.Y+grip.y);
            return new Vector2(f.X-f.Face*(f.Mode==Motion.Walk?104:111)*BodyScale,f.Y+231*BodyScale);
        }

        // Pair the thin sweeps from the front sheet into three tilted orbits.
        // Use supply progress so hit stop also freezes the winding motion.
        void DrawReload(EgoView view,in Fighter f,Sprite pose,bool flip)
        {
            Vector2 h=ReloadGrip(f,pose,flip);
            float t=f.ResupplyTicks/(float)PlatformEffects.ReloadTime;
            float spread=Mathf.SmoothStep(0,1,t*7)*Mathf.SmoothStep(0,1,(1-t)*7);
            float spin=4*Mathf.PI*t;
            for(int i=0;i<6;i++)
            {
                int band=i/2;
                bool far=(i&1)!=0;
                float phase=spin+band*2*Mathf.PI/3+(far?Mathf.PI:0);
                float tilt=f.Face*(-16+9*Mathf.Cos(phase));
                float scale=(.38f+.7f*spread)*(1+.13f*Mathf.Sin(phase));
                float level=((band-1)*32+9*Mathf.Sin(phase))*spread;
                float x=h.x+f.Face*(level*.28f+24*Mathf.Cos(phase)*spread);
                float y=h.y+level+(far?26:-26)*scale;
                int frame=((int)(t*readyFront.Length*2)+i*7)%readyFront.Length;
                var r=EgoRenderer(view,far?3:8);
                r.sprite=readyFront[frame];
                r.flipX=(f.Face<0)!=far;
                r.flipY=far;
                float alpha=Mathf.Clamp01(t*10)*(far?.78f:1);
                Place(r,x,y,r.sprite.rect.width*scale,r.sprite.rect.height*scale,tilt,new Color(1,1,1,alpha));
            }
        }

        // Let the wind tighten on completion or fly apart on interruption.
        void FinishReload(in Fighter prior,in Fighter now,PoseSample pose)
        {
            if(prior.ResupplyTicks<5 || now.ResupplyTicks!=0 || !prior.NeedsAmmo)return;
            bool full=now.Ammo>prior.Ammo;
            Vector2 h=ReloadGrip(full?now:prior,pose.sprite,pose.flip);
            for(int i=-1;i<=1;i++)
            {
                var wind=New(h.x,h.y-15+i*(full?5:32),prior.Face,8,full?6:9);
                wind.frames=readyFront;
                wind.angle=(-16+7*i)*prior.Face;
                wind.width=full?106:215;
                wind.growth=full?-90:63;
                wind.dx=full?0:i*84*prior.Face;
                wind.dy=full?12:44*i;
                wind.linearFade=true;
                Show(wind);
            }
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
                float y=f.Y+Height*(rise*1.42f-.065f);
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
