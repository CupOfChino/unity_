using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // The simulation owns X, Y, facing and landing. Authored tracks supply poses
        // and blade offsets only. In particular no art cue can launch a scythe user.
        const float RienUnit=Height*81/184;
        static readonly float[] MaskAngles={32.56f,33.52f,34.1f,34.55f,34.75f,34.84f,34.86f,34.86f,34.79f};
        static readonly float[] OpenAngles={-80.91f,-82.01f,-82.94f,-83.15f,-83.22f,-83.32f,-83.35f,-83.45f,-83.45f};

        // Body, weapon parts and sound share the source clock. Confirmed trails
        // finish at the contact point on a separate visual clock through hit-stop.
        static RienArt.Clip RienSample(in Fighter f,out float time)
        {
            time=0;
            if(!f.IsRien || !f.Attacking || f.R.Index<0 || f.Age<f.R.Lead)return null;
            var data=RienArt.Book;
            var wind=f.Move.Wind;
            if(f.IsSuper)
            {
                var beat=data.finale[f.R.Row];
                var clip=data.clips[beat.index];
                int age=f.Age-f.R.Lead;
                if(age<beat.prep) time=Mathf.Lerp(beat.start,beat.first,age/(float)beat.prep);
                else if(f.Age<wind) time=Mathf.Lerp(beat.first,beat.impact,(age-beat.prep)/(float)(wind-f.R.Lead-beat.prep));
                else if(f.ScytheEnd && !f.R.LegacyScythePose)
                    // Finish the rift fade with the shortened pose, even on a whiff.
                    time=Mathf.Lerp(beat.impact,beat.end-.00001f,(f.Age-wind)/(float)(f.Length-wind));
                else time=Mathf.Min(beat.end-.00001f,beat.impact+(f.Age-wind)/(float)Fight.Rate);
                return clip;
            }
            int slot=(f.R.Open?27:0)+f.R.Index*3+f.R.Pos;
            var normal=data.clips[data.regular[slot]];
            int end=f.Length-(f.R.Index==8 && f.R.Pos==2?8:0);
            time=f.Age<wind ? Mathf.Lerp(RienStartTime(f),normal.first,f.Age/(float)wind) :
                Mathf.Lerp(normal.first,normal.end-.00001f,(f.Age-wind)/(float)Math.Max(1,end-wind));
            return normal;
        }

        static bool RienPoseTime(in Fighter f,out string key,out float time)
        {
            var clip=RienSample(f,out time);
            key=clip?.key;
            return clip!=null;
        }

        static float RienStartTime(in Fighter f)
        {
            if(f.IsSuper)return RienArt.Book.finale[f.R.Row].start;
            // Masked S1-1 repeats S8-1's draw. Enter on the first weapon part.
            // The unmasked clip already starts in the ready pose.
            return !f.R.Open && f.R.Index==6 && f.R.Pos==1 ? 31f/60 : 0;
        }

        static float RienUnmaskTime(int remaining)
        {
            var keys=RienArt.Book.@short;
            float t=(1-remaining/(float)Rien.UnmaskFrames)*keys[keys.Length-1].t;
            int i=1;
            while(i<keys.Length-1 && t>keys[i].t)i++;
            return Mathf.Lerp(keys[i-1].v,keys[i].v,Mathf.InverseLerp(keys[i-1].t,keys[i].t,t));
        }

        static PoseSample RienBody(in Fighter f,bool bind)
        {
            var clip=RienSample(f,out float t);
            var frame=new PoseSample {flip=f.Face>0};
            if(clip!=null)
            {
                foreach(var p in clip.art)
                    if(p.lane==0 && p.t<=t+.000001f && p.end>t+.000001f)
                    {
                        frame.sprite=RienArt.Art(p.file);
                        return frame;
                    }
            }
            bool open=f.R.Open;
            string key=open?"open":"mask";
            if(f.Stunned)key=open?"stunopen":"stunmask";
            else if(bind || f.Mode==Motion.Guard || f.Mode==Motion.Block || f.Mode==Motion.Recoil)
                key=open?"guardopen":"guardmask";
            else if(f.Mode==Motion.Escape || f.Mode==Motion.Evade)key=open?"evadeopen":"evademask";
            else if(!f.Attacking && (f.Airborne || f.Mode==Motion.Dash || f.Mode==Motion.Walk && f.Stride!=0))
                key=open?"moveopen":"movemask";
            frame.sprite=RienArt.Art(RienArt.Find(key));
            return frame;
        }

        sealed class RienView
        {
            readonly List<SpriteRenderer> parts=new List<SpriteRenderer>();
            int n;
            public int glowAge,idleAge,cutTail;
            public RienTrail trail,steel;
            public Vector2 cutCenter;
            public readonly List<Unlock> unlocks=new List<Unlock>();
            public void Clear()
            {
                while(n>0)parts[--n].enabled=false;
            }
            public void Reset()
            {
                Clear(); unlocks.Clear(); glowAge=idleAge=cutTail=0; trail=steel=default;
            }
            public SpriteRenderer Place(Stage stage,Sprite sprite,int depth,float x,float y,bool flip,
                float sx,float sy,float degrees,Color tint)
            {
                if(n==parts.Count)parts.Add(stage.Renderer("Rien",depth));
                var r=parts[n++];
                r.enabled=true;
                r.sprite=sprite; r.flipX=flip;
                r.sortingOrder=depth;
                r.transform.SetPositionAndRotation(new Vector3(x,900-Floor+y,0),Quaternion.Euler(0,0,degrees));
                r.transform.localScale=new Vector3(sx,sy,1);
                r.color=tint;
                return r;
            }
        }
        sealed class Unlock
        {
            public int x,y,dir,age,emitted;
        }

        // A confirmed opener or link leaves one short, world-anchored stroke.
        // The next link may start before this stroke ends. Never carry a body
        // part, lunge, telegraph, sound cue or hit check into the next move.
        struct RienTrail
        {
            public RienArt.Clip clip;
            public Rien.BladeProfile edge;
            public Vector2 from,contact;
            public int face,age,duration;
            public static bool Owns(in Fighter f) =>
                f.Attacking && !f.IsSuper && f.R.Pos<2 && f.Confirm;
            public static bool Includes(RienArt.Clip clip,RienArt.Layer layer) =>
                !layer.ready && !layer.dash && !layer.core && layer.t>=clip.first-.02f;

            public void Tick(in Fighter f,in Fighter prior,in Fighter other)
            {
                if(clip!=null && ++age>=duration)clip=null;
                if(!Owns(f) || prior.Confirm)return;
                clip=RienSample(f,out _);
                edge=f.LegacyFacing?default:Rien.Edge(f);
                face=f.Face;
                from=new Vector2(f.X,f.Y);
                contact=new Vector2(other.X,other.Y+Height*.52f);
                age=0;
                duration=Mathf.Clamp(10+f.Move.Wind/3,12,15);
            }

            public int Sample(RienArt.Layer layer,int count,out float alpha)
            {
                // Preserve the relative order of multi-stroke clips. Only the
                // original contact flashes. The blade lingers through the link.
                int delay=Mathf.Max(0,Mathf.RoundToInt((layer.t-clip.first)*duration/(clip.end-clip.first)));
                int elapsed=age-delay;
                int life=(layer.hit?Mathf.Min(10,duration):duration)-delay;
                alpha=0;
                if(elapsed<0 || elapsed>=life || count==0)return -1;
                int frames=Mathf.Clamp(Mathf.RoundToInt((layer.end-layer.t)*30),1,count);
                alpha=Mathf.Clamp01((life-elapsed)/5f);
                return Mathf.Min(frames-1,elapsed*frames/life);
            }
        }

        // Stage.bytes at the keyed impact. Extents below are relative to the
        // feet after the original scale, excluding faint particles. Align each stroke
        // to the same local envelope as the hit test, never scale the body,
        // rear dash, hit spark, Mang or the target-anchored rift.
        static void FitRienStroke(RienArt.Layer layer,int n,Rien.BladeProfile edge,
            ref float sx,ref float sy,out float lift)
        {
            lift=0;
            if(edge.Reach==0 || layer.hit || layer.ready || layer.dash || layer.core)return;
            bool open=layer.index>=42;
            // The unmasked sheet omits whip return FX 38 after its layer 79.
            int id=!open?layer.index:layer.index-(layer.index>=80?41:42);
            // First two samples cover the contact. Later frames dissipate freely.
            bool next=n>0;
            (int width,int bottom,int top) bounds=id switch {
                1 => (open?(next?480:454):514,-10,560),
                3 => (452,110,520),
                5 => (next?646:open?570:626,-250,570),
                6 => (next?960:938,-95,700),
                8 => (open?(next?783:751):721,-190,699),
                9 => (next?1106:open?1070:1039,-175,480),
                10 => (open?(next?946:865):(next?1000:905),-193,750),
                13 => (open?(next?830:793):(next?767:736),-48,450),
                14 => (open?515:563,-51,550),
                15 => (740,10,440), // the early return trail, behind the second swing
                16 => (open?494:485,100,340),
                17 => (open?(next?521:495):(next?576:545),18,432),
                19 or 20 or 21 => (id==21?357:284,240,684),
                23 or 25 or 26 => (next?754:768,135,320),
                27 => (651,52,368),
                28 => (next?664:690,185,322),
                29 => (778,-60,475),
                30 => (660,-121,665),
                32 => (602,158,484),
                33 => (next&&!open?662:630,25,460),
                34 => (659,-50,710),
                35 => (694,-28,530),
                36 => (629,-110,630),
                37 => (open?1450:1410,-90,620),
                38 => (1040,-50,850),
                39 => (open?(next?1064:1032):1010,-98,780),
                40 => (next?1188:1120,62,660),
                _ => default
            };
            if(bounds.width==0)return;
            float vertical=(edge.High-edge.Low)/(float)(bounds.top-bounds.bottom);
            sx*=edge.Reach/(float)bounds.width;
            sy*=vertical;
            lift=edge.Low-bounds.bottom*vertical;
        }

        void DrawRienTrail(RienView view,RienTrail trail,bool steel=false)
        {
            if(trail.clip==null)return;
            var book=RienArt.Book;
            foreach(var layer in trail.clip.layers)
            {
                if(!RienTrail.Includes(trail.clip,layer) || steel && layer.hit)continue;
                var sequence=book.fx[layer.index].seq;
                int n=trail.Sample(layer,sequence.Length,out float alpha);
                if(n<0 || sequence[n]<0)continue;
                var info=book.files[sequence[n]];
                float scale=RienUnit*layer.scale/150;
                if(steel) { scale*=SteelScale; alpha*=.84f; }
                var origin=layer.hit?trail.contact:trail.from;
                float sy=scale;
                FitRienStroke(layer,n,trail.edge,ref scale,ref sy,out float lift);
                view.Place(this,RienArt.Art(sequence[n],true),steel?SteelLayer:6,origin.x+trail.face*info.x*scale,
                    origin.y+info.y*sy+lift,trail.face<0,scale,sy,0,new Color(1,1,1,alpha));
            }
        }
#if UNITY_EDITOR
        public static void VerifyRienTrails()
        {
            var book=RienArt.Book;
            // Every Furioso variant must expose a mounted pose during its own slice.
            foreach(var beat in book.finale)
            {
                if(beat.end<=beat.start)continue;
                var clip=book.clips[beat.index];
                bool mounted=false;
                foreach(var p in clip.art)
                    if(p.t<beat.end && p.end>beat.start && RienArt.MangAnchor(book.files[p.file].key)!=Vector3.zero)
                        mounted=true;
                if(!mounted)throw new InvalidOperationException("Missing Mang anchor "+clip.key);
            }
            for(int i=0;i<book.regular.Length;i++)
            {
                if(i%3==2)continue;
                var clip=book.clips[book.regular[i]];
                var trail=new RienTrail{clip=clip,duration=12};
                bool first=false,tail=false;
                foreach(var layer in clip.layers)
                {
                    if(!RienTrail.Includes(clip,layer) || layer.hit)continue;
                    var seq=book.fx[layer.index].seq;
                    for(trail.age=0;trail.age<=trail.duration;trail.age++)
                    {
                        int frame=trail.Sample(layer,seq.Length,out float alpha);
                        if(frame<0 || seq[frame]<0 || alpha<=0)continue;
                        if(trail.age==0)first=true;
                        if(trail.age>=9 && alpha<1)tail=true;
                        if(trail.age>=trail.duration)throw new InvalidOperationException("Late trail "+clip.key);
                    }
                }
                if(!first || !tail)throw new InvalidOperationException("Missing strike or fade "+clip.key);
            }
        }
#endif

        readonly RienView[] rienViews={new RienView(),new RienView()};
        static void AdvanceRien(RienView view,in Fighter f,in Fighter prior,in Fighter other)
        {
            if(!f.IsRien)return;
            view.trail.Tick(f,prior,other);
            if(view.steel.clip!=null && ++view.steel.age>=view.steel.duration)view.steel=default;
            // Follow the launch, then leave the slash where the defender recovered.
            // Sampling in Tick keeps this anchor identical on a skipped draw and F3.
            view.cutTail=f.ScytheEnd && f.Confirm && other.Hp==0 ? view.cutTail+1 : 0;
            if(f.ScytheEnd && f.Confirm && (!prior.Confirm || other.Stunned || other.Hp==0))
                view.cutCenter=new Vector2(other.X,other.Y+Height*.52f);
            view.glowAge=f.R.Ready && prior.R.Ready ? view.glowAge+1 : 0;
            view.idleAge=f.R.Grin && prior.R.Grin && f.Mode==Motion.Idle ? view.idleAge+1 : 0;
            var list=view.unlocks;
            for(int n=list.Count-1;n>=0;n--) if(++list[n].age>=113)list.RemoveAt(n);
            if(f.ResupplyTicks==1 && prior.ResupplyTicks==0)
                list.Add(new Unlock { x=f.X, y=f.Y, dir=f.Face });
            if(list.Count>0 && f.ResupplyTicks>0)list[list.Count-1].emitted=f.ResupplyTicks;
        }

        // Emit at a fixed foot anchor for the first half second. A cancelled supply
        // stops new petals but does not erase particles already in flight.
        void DrawUnlock(RienView view)
        {
            foreach(var p in view.unlocks)
            for(int i=0;i<6;i++)
            {
                float t=p.age/(float)Fight.Rate-i*.085f;
                if(t<0 || i*.085f>=p.emitted/(float)Fight.Rate)break;
                if(t>=1.38f)continue;
                bool bright=(i+1)%4==0;
                float phase=(i+1)*2.39996f,a=phase+t*4;
                float size=Height*(bright?.127f:(.034f+.012f*Mathf.Cos(phase))*2.32f);
                float dx=.29f*Mathf.Sin(phase)+.14f*Mathf.Sin(a)+.15f*t;
                float dy=.85f+.13f*Mathf.Cos(2*phase)+.08f*t-.48f*t*t;
                var sprite=bright?RienArt.Art(RienArt.Find("unlock")):RienArt.Petal;
                float opacity=.93f*Mathf.Min(1,(1.38f-t)*2);
                view.Place(this,sprite,11,p.x+p.dir*Height*dx,p.y+Height*dy,p.dir<0,
                    size/sprite.rect.width*(bright?1:.65f+.51f*Mathf.Sin(a)),size/sprite.rect.height,
                    p.dir*(bright?12:95)*Mathf.Cos(a),new Color(1,1,1,opacity));
            }
        }

        void DrawInk(int seat,in Fighter f,int age,bool smile)
        {
            var view=rienViews[seat];
            var actor=body[seat];
            // The original ready clip stores back and front stacked vertically.
            // Its foot is (426,369) on an 800x480 layer, independent of the idle bob.
            const float scale=Height*1.5f/184;
            for(int j=0;j<2;j++)
            {
                var art=RienArt.Aura(age/2%109,j==1);
                view.Place(this,art,actor.sortingOrder+(j==0?-1:1),f.X+26*f.Face*scale,f.Y+129*scale,
                    f.Face>0,800*scale/art.rect.width,480*scale/art.rect.height,0,actor.color);
            }
            if(!smile)return;
            float t=(view.idleAge/(float)Fight.Rate)%2.5f;
            float alpha=Mathf.SmoothStep(0,1,t/.25f)*Mathf.SmoothStep(0,1,(2-t)/.25f);
            float h=actor.transform.localScale.y*474;
            float z=h*87/469/40;
            view.Place(this,RienArt.Smile(),actor.sortingOrder+1,f.X+f.Face*h/177,f.Y+h*.806f,
                f.Face>0,z,z,0,new Color(1,1,1,alpha*actor.color.a));
        }

        void DrawRien(int seat,in Match m,in Fighter f,in Fighter other)
        {
            var view=rienViews[seat];
            view.Clear();
            if(!f.IsRien || m.Unmask>0)return;
            var actor=body[seat];
            bool intro=m.Intro>0 && (seat==0)==(m.IntroSide>0);
            if(intro)
            {
                // Show the stage-ready pose during the short title, then start
                // the actual weapon at frame zero when the simulated intro ends.
                actor.sprite=RienArt.Art(RienArt.Find(f.R.Open?"open":"mask"));
                actor.flipX=f.Face>0;
                DrawInk(seat,f,view.glowAge+f.IntroFrames-m.Intro,f.R.Tier>0);
                return;
            }
            DrawUnlock(view);
            DrawRienTrail(view,view.trail);
            DrawRienTrail(view,view.steel,true);
            if(f.R.Ready && f.Hp>0 && f.Mode==Motion.Idle)DrawInk(seat,f,view.glowAge,f.R.Grin);
            bool contact=HeldAtSteel(seat,f);
            if(!f.Attacking && !contact)return;
            if(f.IsSuper && f.Age<f.R.Lead)
            {
                float fade=1-Mathf.Sin(f.Age*Mathf.PI/f.R.Lead);
                actor.color=new Color(1,1,1,fade);
                return;
            }
            var clip=RienSample(contact?WeaponAtSteel(seat,f):f,out float time);
            if(clip==null)return;
            float poseTime=time+.000001f;
            bool cut=f.ScytheEnd && clip.rift>0;
            if(cut && view.cutTail>0)
                time=Mathf.Min(clip.end-.00001f,clip.rift+(view.cutTail-1)/(float)Fight.Rate);
            if(cut && m.Intro==0)DrawRift(seat,f,clip,time);
            var book=RienArt.Book;
            int topLane=-1;
            string weapon=null;
            foreach(var p in clip.art)
            {
                if(p.t>poseTime || p.end<=poseTime)continue;
                var layer=book.files[p.file];
                if(p.lane>=topLane) { topLane=p.lane; weapon=layer.key; }
                if(p.lane==0)continue;
                float scale=BodyScale/layer.ppu;
                view.Place(this,RienArt.Art(p.file),actor.sortingOrder+p.lane,
                    f.X-f.Face*layer.x*scale,f.Y+layer.y*scale,f.Face>0,
                    BodyScale,BodyScale,0,actor.color);
            }
            if(contact)return;
            foreach(var layer in clip.layers)
            {
                if(RienTrail.Owns(f) && RienTrail.Includes(clip,layer))continue;
                if(time<layer.t || time>=layer.end || layer.dash && clip.rift>0 && time<clip.rift)continue;
                // Impact art is target-bound only for a confirmed blow or a
                // valid early Furioso pulse. A miss may still have a visible trail.
                if(layer.hit && !f.Confirm &&
                    !(f.IsSuper && !f.Spent && other.Stunned && Math.Abs(f.X-other.X)<=f.Move.Reach))continue;
                int n=Mathf.FloorToInt((time-layer.t)*30+.00001f)-1;
                // Begin the slash on the contact frame even on a whiff or a guard.
                if(!f.LegacyFacing && n<0 && f.Age>=f.Move.Wind && !layer.hit &&
                    !layer.core && !layer.ready && !layer.dash)n=0;
                var sequence=book.fx[layer.index].seq;
                if(n<0 || n>=sequence.Length || sequence[n]<0)continue;
                var info=book.files[sequence[n]];
                float scale=RienUnit*layer.scale/150;
                Vector2 origin=layer.hit?new Vector2(other.X,other.Y+Height*.52f):new Vector2(f.X,f.Y);
                if(cut && layer.core && f.Confirm)origin=view.cutCenter;
                float tilt=layer.core?f.Face*((f.R.Open?OpenAngles:MaskAngles)[Math.Min(8,n)]-CutAngle):0;
                float sy=scale;
                FitRienStroke(layer,n,f.LegacyFacing?default:Rien.Edge(f),ref scale,ref sy,out float lift);
                Vector2 local=Quaternion.Euler(0,0,tilt)*new Vector3(f.Face*info.x*scale,info.y*sy+lift,0);
                var c=actor.color;
                if(layer.ready)c.a*=.55f;
                view.Place(this,RienArt.Art(sequence[n],true),layer.dash?-2:6,origin.x+local.x,origin.y+local.y,
                    f.Face<0,scale,sy,tilt,c);
            }
            if(!f.IsSuper)return;
            var anchor=RienArt.MangAnchor(weapon);
            if(anchor==Vector3.zero)return;
            const float size=Height*.245f/100, unit=Height/184;
            float angle=f.Face>0 ? 180-anchor.z : anchor.z;
            var axis=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
            var center=new Vector2(f.X-f.Face*anchor.x*unit,f.Y+anchor.y*unit);
            for(int n=0;n<=f.R.Tier;n++)
            {
                var point=center+axis*((n-f.R.Tier*.5f)*unit*6);
                view.Place(this,RienArt.Halo,8,point.x,point.y,false,size,size,angle,actor.color);
            }
        }

        // Cut away from the simulation for a fixed number of ticks. Compose the
        // actual arena camera anew every Draw, without writing character positions.
        Sprite curtain;
        void DrawUnmask(in Match m)
        {
            int seat=m.UnmaskSide>0?0:1;
            var f=seat==0?m.P1:m.P2;
            var actor=body[seat];
            var view=rienViews[seat];
            float t=1-m.Unmask/(float)Rien.UnmaskFrames;
            float focus=Mathf.SmoothStep(0,1,Mathf.Min(t*6,(1-t)*6));
            float width=Mathf.SmoothStep(1020,858,t);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,width*9/32,focus);
            var aim=new Vector3(f.X+f.Face*width*.05f,900-Floor+f.Y+172,-10);
            cam.transform.position=Vector3.Lerp(cam.transform.position,aim,focus);
            if(!curtain)curtain=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            view.Place(this,curtain,95,cam.transform.position.x,cam.transform.position.y-(900-Floor),
                false,1600/Projection,900/Projection,0,new Color(.035f,.03f,.052f,.81f*focus));
            float source=RienUnmaskTime(m.Unmask);
            var poses=RienArt.Book.un;
            int pos=0;
            while(pos+1<poses.Length && poses[pos+1].t<=source)pos++;
            actor.sprite=RienArt.Art(poses[pos].file);
            actor.sortingOrder=100;
            actor.flipX=f.Face>0;
            actor.color=Color.white;
            actor.transform.localScale=Vector3.one*BodyScale;
            actor.transform.localRotation=Quaternion.identity;
            // RienCinema.MaskEffects: steam, the mask striking the floor,
            // and the final fine red strands. Coordinates mirror with the actor.
            const float unit=Height/469;
            int sign=actor.flipX?-1:1;
            void Mist(float x,float y,float w,float h,Color color,float z=0)
                =>view.Place(this,RienArt.Mist,101,f.X+sign*x*unit,f.Y+y*unit,false,w*unit/100,h*unit/100,z,color);
            for(int i=0;i<6;i++)
            {
                float p=Mathf.Repeat(i/6f+source*.57f,1),w=9+37*p;
                Mist(11+13*p+Mathf.Sin(5*p+i*.2f)*5,384+121*p,w,w*1.48f,new Color(.93f,.94f,.93f,.32f*(1-p)));
            }
            if(source>=24 && source<24.25f)
                Mist(104,2,170,8,new Color(1,1,1,1-Mathf.SmoothStep(0,1,(source-24)*4)));
            float age=(source-29.98f)/.86f;
            if(age<0 || age>=1)return;
            for(int i=0;i<9;i++)
            {
                float u=age*(93+37*Mathf.Sin(i*52));
                Mist(11+u,367-u*Mathf.Sin(i*8.5f)*.42f-age*age*53,
                    18*(1-age),5,new Color(.73f,.01f,.014f,1-age),-sign*(Mathf.Sin(i*8.5f)*24+45*age));
            }
        }

        void DisposeRien()
        {
            rift?.Dispose();
            rift=null;
            if(curtain)
            {
                if(Application.isPlaying)UnityEngine.Object.Destroy(curtain);
                else UnityEngine.Object.DestroyImmediate(curtain);
            }
            RienArt.Dispose();
        }
    }
}
