using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        [Serializable] class Cue
        {
            public string id;
            public int delay,anchor,life;
            public float x,y,size,angle,alpha,stretch,travel,rise;
            public bool back,flip,vertical;
        }
        [Serializable] class Sequence { public string name; public Cue[] effects; }
        [Serializable] class Timeline { public Sequence[] clips; }
        readonly Dictionary<Skill,Cue[]> score=new Dictionary<Skill,Cue[]>();
        readonly ValencinaLayers val=new ValencinaLayers();

        sealed class Particle
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public ValencinaLayers.Frame[] native;
            public int tick,duration,face,follow;
            public float x,y,width,growth,stretch,dx,dy,pivot;
            public Color tint;
            public bool flip,vertical,linearFade;
            public Sprite ghost;
            public float angle;
        }
        readonly Particle[] particles=new Particle[128];
        int windingBody;
        Material regular, silhouette;

        void SetupEffects()
        {
            for(int i=0;i<particles.Length;i++)
                particles[i]=new Particle {renderer=Renderer("Effects "+i,5)};
            // Expanding shock front, drawn behind the combatants during a guard escape.
            var ring=new Texture2D(256,256,TextureFormat.RGBA32,false);
            for(int x=0;x<256;x++)
            for(int y=0;y<256;y++)
            {
                float d=119-new Vector2(x-127.5f,y-127.5f).magnitude;
                float edge=Mathf.Clamp01(1-Mathf.Abs(d)*.6f);
                float tail=d<0?0:.4f*Mathf.Exp(-d*.085f);
                ring.SetPixel(x,y,new Color(.55f+edge*.45f,.95f,1,Mathf.Clamp01(edge+tail)));
            }
            ring.Apply();
            clips.Add("ring",new[]{Sprite.Create(ring,new Rect(0,0,256,256),new Vector2(.5f,.5f),1)});
            regular=particles[0].renderer.sharedMaterial;
            silhouette=new Material(Resources.Load<Shader>("Duel/PoseEcho"));
            Clip("arc",16); Clip("dust",17); Clip("flare",12); Clip("kick",12);
            Clip("lance",13); Clip("spark",15); Clip("streak",12); Clip("trail",10);
            Clip("bands",13); Clip("needle",8); Clip("light",1); Clip("ink",16); Clip("heat",10);
            var sheet=JsonUtility.FromJson<Timeline>(Resources.Load<TextAsset>("Duel/vergilius").text);
            foreach(var sequence in sheet.clips) score.Add((Skill)Enum.Parse(typeof(Skill),sequence.name),sequence.effects);
        }

        Particle New(float x,float y,int face,int order,int life,int delay=0)
        {
            var p=particles[slot];
            slot=(slot+1)%particles.Length;
            if(p.ghost!=null) p.renderer.sharedMaterial=regular;
            p.linearFade=false;
            p.frames=null; p.native=null; p.ghost=null; p.follow=windingBody;
            p.face=face; p.x=x; p.y=y; p.growth=p.dx=p.dy=p.angle=0;
            p.duration=life; p.tick=-delay; p.stretch=1; p.tint=Color.white;
            p.flip=p.vertical=false;
            p.renderer.enabled=false;
            p.renderer.sortingOrder=order;
            return p;
        }
        void Spawn(string id,float x,float height,int face,float width,int order=6,float rotation=0,
                   float alpha=1,int life=0,int delay=0)
        {
            var frames=clips[id];
            var p=New(x,height,face,order,life>0?life:frames.Length*2,delay);
            p.frames=frames; p.width=width; p.angle=rotation;
            p.tint.a=alpha;
            Show(p);
        }
        void Pulse(float x,float height,float growth,float stretch,float alpha,int delay)
        {
            var p=New(x,height,1,-1,22,delay);
            p.frames=clips["ring"];
            p.width=160; p.growth=growth; p.stretch=stretch; p.tint.a=alpha;
            Show(p);
        }

        static void Show(Particle p)
        {
            var r=p.renderer;
            if(p.tick<0 || p.tick>=p.duration){r.enabled=false;return;}
            float t=p.tick/(float)p.duration;
            float x=p.x+p.dx*t, y=p.y+p.dy*t;
            float sx,sy;
            if(p.native!=null)
            {
                // The source coordinates are relative to the attacker's feet or the impact point.
                var f=p.native[Mathf.Min(p.native.Length-1,(int)(p.tick*.68f))];
                if(f.Art==null){r.enabled=false;return;}
                r.sprite=f.Art;
                x+=p.face*f.X*p.width;
                y+=p.pivot*NativeUnit+(f.Y-p.pivot)*p.width;
                sx=f.Width*p.width/f.Art.rect.width;
                sy=f.Height*p.width/f.Art.rect.height;
            }
            else if(p.ghost!=null)
            {
                r.sprite=p.ghost;
                sx=sy=BodyScale;
            }
            else
            {
                r.sprite=p.frames[Mathf.Min(p.frames.Length-1,(int)(t*p.frames.Length))];
                sx=(p.width+p.growth*(2-t)*t)/r.sprite.rect.width; sy=sx*p.stretch;
            }
            r.enabled=true;
            r.flipX=(p.face<0)!=p.flip; r.flipY=p.vertical;
            r.transform.SetPositionAndRotation(new Vector3(x,900-Floor+y,0),Quaternion.Euler(0,0,p.angle));
            r.transform.localScale=new Vector3(sx,sy,1);
            Color c=p.tint;
            c.a*=p.linearFade?1-t:p.ghost!=null?(1-t)*(1-t):Mathf.Clamp01((1-t)*3.2f);
            r.color=c;
        }
        // Attach anticipation to the moving body until impact. Sparks and spent arcs
        // stay in world space, including when a crossing cut reverses the attacker.
        void AdvanceEffects(Match m)
        {
            foreach(var p in particles)
            {
                if(p.duration<=0)continue;
                if(p.follow!=0)
                {
                    var f=p.follow==1?m.P1:m.P2;
                    var old=p.follow==1?last1:last2;
                    if(f.Attacking && f.Skill==old.Skill && f.Face==old.Face && f.Age<=f.Move.Wind)
                        p.x+=f.X-old.X;
                    else p.follow=0;
                }
                if(++p.tick>=p.duration){p.duration=0;p.renderer.enabled=false;}
                else Show(p);
            }
        }

        const float NativeUnit=474*BodyScale/(184f/78f);
        void Native(ValencinaLayers.Track track,float origin,float elevation,int face,float scale,int delay,float alpha)
        {
            var frames=val.Frames(track.Layer);
            int count=Mathf.Min(frames.Length,Mathf.Max(1,Mathf.CeilToInt(track.Duration*30)));
            int life=Mathf.Max(2,Mathf.CeilToInt(count/.68f));
            // Keep the broad red wash behind the fighters. The cutting edge stays in front.
            int order=track.Group==2?10:track.Layer==4 || track.Layer==8?-2:5;
            var p=New(origin,elevation,face,order,life,delay);
            p.native=frames; p.pivot=track.Pivot;
            p.width=NativeUnit*scale*track.Scale; p.tint.a=alpha;
            Show(p);
        }
        void Winding(Fighter f,int actor)
        {
            if(!f.Attacking || f.Age>=f.Move.Wind)return;
            windingBody=actor;
            int before=f.Move.Wind-f.Age;
            if(f.Role==Role.Val)
            {
                if(f.Age==0)
                {
                    var t=val.Tracks(885121);
                    Native(t[0],f.X,0,f.Face,.88f,0,.95f);
                    Native(t[1],f.X,0,f.Face,.75f,2,.88f);
                }
                if(before==3 && f.Move.Force>=2)
                    Native(val.Tracks(885124)[2],f.X,0,f.Face,.72f,0,.8f);
            }
            else
            {
                // Anchor the pre-swing ribbon to the advancing body.
                foreach(var c in score[f.Skill])
                    if(c.delay<0 && Mathf.Min(-c.delay,f.Move.Wind)==before)
                        VergCue(c,f.X,f.X+f.Face*190,f.Face,false,0);
            }
            windingBody=0;
        }
        void ValStrike(Skill id,Fighter f,int target,int dir,bool connected)
        {
            if(id>=Skill.Tusk && id<=Skill.Elephant)
            {
                // Split the original 885128 tracks at the player-controlled beats.
                var elephant=val.Tracks(885128);
                int fromTrack=id==Skill.Tusk?2:id==Skill.Volley?4:id==Skill.Orbit?13:16;
                int endTrack=id==Skill.Tusk?4:id==Skill.Volley?13:id==Skill.Orbit?16:19;
                for(int i=fromTrack;i<endTrack;i++)
                {
                    var tr=elephant[i];
                    bool hit=tr.Group==2;
                    if(hit && !connected)continue;
                    int delay=Mathf.RoundToInt((tr.Start-elephant[fromTrack].Start)*27);
                    Native(tr,hit?target:f.X,hit?149:0,dir,hit?.8f:.87f,delay,.93f);
                }
                if(id==Skill.Volley)
                    for(int n=0;n<3;n++)Spawn("streak",f.X+dir*180,143+n*18,dir,850,8,n*2-2,.8f,8,n*3);
                if(id==Skill.Elephant)
                {
                    if(connected) Native(elephant[8],target,140,dir,1.2f,1,1);
                    Spawn("arc",f.X+dir*174,162,dir,960,7,-dir*19,.89f,22);
                    Spawn("streak",f.X+dir*260,161,dir,1230,9,dir*13,.84f,12);
                }
                return;
            }
            int code=id==Skill.Point || id==Skill.Pierce ?885124:
                     id==Skill.Sweep || id==Skill.Return || id==Skill.Sever ?885125:885121;
            var tracks=val.Tracks(code);
            float origin=dir!=f.Face?target-dir*109:f.X;
            // Slice the authored timelines at consecutive contacts so a manual cancel
            // can choose the next cut without replaying the preceding wind-up.
            float from=0,to=0,scale=1;
            switch(id)
            {
                case Skill.Cut: from=.46f;to=.54f;scale=.72f;break;
                case Skill.Rise: from=.55f;to=.70f;scale=.80f;break;
                case Skill.Point: from=.60f;to=.69f;scale=.78f;break;
                case Skill.Pierce: from=1.19f;to=1.30f;scale=1.02f;break;
                case Skill.Sweep: from=.05f;to=.2f;scale=.86f;break;
                case Skill.Return: from=.41f;to=.56f;scale=.73f;break;
                case Skill.Sever: from=.81f;to=1.10f;scale=.97f;break;
            }
            foreach(var tr in tracks)
            {
                if(tr.Start<from || tr.Start>to || (tr.Group==2 && !connected))continue;
                int delay=Mathf.Clamp(Mathf.RoundToInt((tr.Start-from)*30)-1,0,4);
                bool hit=tr.Group==2;
                Native(tr,hit?target:origin,hit?150:0,dir,hit?.82f:scale,delay,1);
            }
            if(id==Skill.Sweep || id==Skill.Return)
            {
                Native(val.Tracks(885124)[3],origin,0,dir,.79f,0,.9f);
                Spawn("spark",target,142,dir,455,9);
            }
        }

        void VergCue(Cue c,int actor,int target,int dir,bool hit,int wait)
        {
            if(c.anchor==1 && !hit)return;
            float factor=474*BodyScale/184f;
            bool haze=c.id=="heat" || c.id=="light";
            float x=(c.anchor==0?actor:target)+dir*c.x*factor;
            bool under=c.back || c.id=="bands" || c.id=="kick" || (c.id=="lance" && c.size<225);
            int order=under?-2:c.id=="ink"?7:c.anchor==1?9:6;
            var p=New(x,c.y*factor,dir,order,c.life,wait);
            p.frames=clips[c.id]; p.angle=c.angle*dir; p.width=c.size*factor;
            p.flip=c.flip; p.vertical=c.vertical; p.stretch=c.stretch;
            p.dx=c.travel*factor*dir*.55f;p.dy=c.rise*factor*.55f;
            p.tint.a=c.alpha*(haze?.55f:c.id=="streak"?.68f:1);
            Show(p);
        }
        void Swing(Skill skill,Fighter f,Fighter other,Feedback e)
        {
            int dir=skill==Skill.Sweep && f.Confirm ? e.Direction:f.Face;
            int target=f.Confirm?other.X:f.X+dir*Mathf.Min(f.Move.Reach,220);
            if(f.Role==Role.Val) ValStrike(skill,f,target,dir,f.Confirm);
            else
            {
                foreach(var c in score[skill])
                    if(c.delay>=0 && (c.delay<8 || f.Confirm))
                        VergCue(c,f.X,target,dir,f.Confirm,c.delay);
                if(skill==Skill.Silence && f.Confirm)launch=14;
            }
            audio.PlayOneShot(sounds[Beat.Of(skill).Sound],.52f);
        }
    }
}
