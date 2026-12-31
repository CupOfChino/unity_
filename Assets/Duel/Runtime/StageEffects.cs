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
            public int tick,duration,face,follow,reach;
            public float x,y,width,growth,stretch,dx,dy,pivot,texelScale;
            public Color tint;
            public bool flip,vertical,linearFade;
            public Sprite ghost;
            public float angle;
        }
        readonly Particle[] particles=new Particle[128];
        // The original timelines use local offsets from the feet. Only while
        // sampling those tracks, project them from the actor or contact plane.
        int bladeOwner,bladeY,hitOffset,bladeLimit;
        Material regular, silhouette, reflectedLight, grit;
        const string LightRamp="_LightRamp";

        void SetupEffects()
        {
            for(int i=0;i<particles.Length;i++)
                particles[i]=new Particle {renderer=Renderer("Effects "+i,5)};
            Clip("wind",34); Clip("eye",9); Clip("sheath",9);
            regular=particles[0].renderer.sharedMaterial;
            silhouette=new Material(Resources.Load<Shader>("Duel/PoseEcho"));
            reflectedLight=new Material(silhouette);
            reflectedLight.SetFloat(LightRamp,1);
            grit=new Material(silhouette);
            grit.SetFloat(LightRamp,2);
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
            if(p.renderer.sharedMaterial!=regular) p.renderer.sharedMaterial=regular;
            p.linearFade=false;
            p.frames=null; p.native=null; p.ghost=null; p.follow=bladeOwner; p.reach=0;
            p.face=face; p.x=x; p.y=y+bladeY; p.growth=p.dx=p.dy=p.angle=p.texelScale=0;
            p.duration=life; p.tick=-delay; p.stretch=1; p.tint=Color.white;
            p.flip=p.vertical=false;
            p.renderer.enabled=false;
            p.renderer.sortingOrder=order;
            return p;
        }
        // Movement and neutral contacts sample the palette once at emission.
        // Authored fire, blood and skill layers keep their own colours.
        static Color DustTint(Color tint) => Color.Lerp(new Color(.60f,.64f,.71f),tint,.16f);
        void Shade(Particle p,string id,Color tint)
        {
            bool dust=id=="dust";
            float alpha=p.tint.a;
            p.renderer.sharedMaterial=dust?grit:reflectedLight;
            p.tint=dust?DustTint(tint):tint;
            p.tint.a=alpha*(dust?.62f:id=="trail"?.78f:1f);
            if(dust)p.stretch*=.78f;
        }

        void Spawn(string id,float x,float height,int face,float width,int order=6,float rotation=0,
                   float alpha=1,int life=0,int delay=0,Color? tint=null)
        {
            var frames=clips[id];
            var p=New(x,height,face,order,life>0?life:frames.Length*2,delay);
            p.frames=frames; p.width=width; p.angle=rotation;
            p.tint.a=alpha;
            if(tint.HasValue)Shade(p,id,tint.Value);
            else if(id=="dust")Shade(p,id,Color.gray);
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
                // Keep the arc at hand height. On a miss, fit the trimmed
                // stroke between its rear trail and the actual live edge.
                float span=p.width;
                if(p.reach>0)
                {
                    float front=(f.X+f.Width*.5f)*span;
                    if(front>p.reach)span*=p.reach/front;
                }
                x+=p.face*f.X*span;
                y+=p.pivot*NativeUnit+(f.Y-p.pivot)*p.width;
                sx=f.Width*span/f.Art.rect.width;
                sy=f.Height*p.width/f.Art.rect.height;
            }
            else if(p.ghost!=null)
            {
                r.sprite=p.ghost;
                sx=sy=BodyScale;
            }
            else
            {
                // A one-to-one key track must not repeat a key when a
                // fractional time (e.g. 5/12) rounds down on the player.
                int key=p.duration==p.frames.Length?p.tick:(int)(t*p.frames.Length);
                r.sprite=p.frames[Mathf.Min(p.frames.Length-1,key)];
                // A trimmed sequence keeps its pivot and world units per texel.
                sx=p.texelScale>0 ? p.texelScale : (p.width+p.growth*(2-t)*t)/r.sprite.rect.width;
                sy=sx*p.stretch;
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
                    if(f.Attacking && f.Skill==old.Skill && f.Face==old.Face && f.Age<f.Move.Wind+f.Move.Active)
                    {
                        if(f.Age<=f.Move.Wind)p.x+=f.X-old.X;
                        p.y+=f.Y-old.Y;
                    }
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
            if(track.Group==2){p.y+=hitOffset;p.follow=0;}
            p.native=frames; p.pivot=track.Pivot;
            if(track.Group==1 && track.Layer is 3 or 4 or 7 or 8 or 9)p.reach=bladeLimit;
            p.width=NativeUnit*scale*track.Scale; p.tint.a=alpha;
            Show(p);
        }
        void Winding(Fighter f,int actor)
        {
            var prior=actor==1?last1:last2;
            if(!f.Attacking || f.Age>=f.Move.Wind || prior.Skill==f.Skill && prior.Age==f.Age)return;
            if (egoParts.ContainsKey(f.Skill) || f.Transforming) return;
            bladeOwner=actor;
            bladeY=f.Y;
            bladeLimit=f.LegacyFacing || f.IsSuper ? 0 : Fight.SteelReach(f);
            int before=f.Move.Wind-f.Age;
            if(f.Kit.Rig==0)
            {
                CutPreparation(f);
                // StageLinks attaches the two opening glints to the actual pose.
                if(before==3 && f.Move.Force>=2)
                    Native(val.Tracks(885124)[2],f.X,0,f.Face,.72f,0,.8f);
            }
            else
            {
                // Anchor the pre-swing ribbon to the advancing body.
                foreach(var c in score[f.Skill])
                    if(c.delay<0 && Mathf.Min(-c.delay,f.Move.Wind)==before)
                        VergCue(c,f.X,f.X+f.Face*190,f.Face,false,0,f.Airborne);
            }
            bladeOwner=bladeY=bladeLimit=0;
        }
        void ValStrike(Skill id,Fighter f,int target,int dir,bool connected)
        {
            if(SpecialCut(id,f,target,dir,connected))return;
            int code=id==Skill.Point || id==Skill.Pierce ?885124:
                     id==Skill.Hare || id==Skill.Rabbit ?885125:885121;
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
                case Skill.Hare: from=.41f;to=.56f;scale=.89f;break;
                case Skill.Rabbit: from=.81f;to=1.10f;scale=1.04f;break;
            }
            foreach(var tr in tracks)
            {
                if(tr.Start<from || tr.Start>to || (tr.Group==2 && !connected))continue;
                int delay=Mathf.Clamp(Mathf.RoundToInt((tr.Start-from)*30)-1,0,4);
                bool hit=tr.Group==2;
                Native(tr,hit?target:origin,hit?150:0,dir,hit?.82f:scale,delay,1);
            }
            if(id==Skill.Hare || id==Skill.Rabbit)
            {
                Native(val.Tracks(885124)[3],origin,0,dir,.79f,0,.9f);
                Spawn("spark",target,142+hitOffset,dir,455,9);
            }
        }

        void VergCue(Cue c,int actor,int target,int dir,bool hit,int wait,bool airborne)
        {
            if(c.anchor==1 && !hit)return;
            if(airborne && c.id=="dust")return;
            float factor=474*BodyScale/184f;
            bool haze=c.id=="heat" || c.id=="light";
            float x=(c.anchor==0?actor:target)+dir*c.x*factor;
            bool under=c.back || c.id=="bands" || c.id=="kick" || (c.id=="lance" && c.size<225);
            int order=under?-2:c.id=="ink"?7:c.anchor==1?9:6;
            var p=New(x,c.y*factor,dir,order,c.life,wait);
            if(c.anchor==1){p.y+=hitOffset;p.follow=0;}
            p.frames=clips[c.id]; p.angle=c.angle*dir; p.width=c.size*factor;
            p.flip=c.flip; p.vertical=c.vertical; p.stretch=c.stretch;
            p.dx=c.travel*factor*dir*.55f;p.dy=c.rise*factor*.55f;
            // A leading stroke is emitted before we know if the hit will land.
            // Keep its original rear trail, but only impact sparks may overshoot.
            if(bladeLimit>0 && c.anchor!=1 && c.id is "lance" or "bands" or "trail" or "arc" or "ink")
            {
                float offset=(p.x-actor)*dir;
                float end=offset+p.width*.5f+Mathf.Max(0,p.dx*dir);
                if(end>bladeLimit)
                {
                    float fit=(bladeLimit+100f)/(end+100f);
                    p.x=actor+dir*((offset+100f)*fit-100f);
                    p.width*=fit;
                    p.dx*=fit;
                    p.stretch/=fit;
                }
            }
            p.tint.a=c.alpha*(haze?.55f:c.id=="streak"?.68f:1);
            if(c.id=="dust")Shade(p,c.id,Color.gray);
            Show(p);
        }
        void Swing(Skill skill,Fighter f,Fighter other,Feedback e,int actor)
        {
            if (egoParts.ContainsKey(skill) || skill==Skill.Baptism) return;
            int dir=MoveBook.Passes(skill) && f.Confirm ? e.Direction:f.Face;
            int target=f.Confirm?other.X:f.X+dir*Mathf.Min(f.Move.Reach,220);
            bladeOwner=actor;
            bladeY=f.Y;
            bladeLimit=f.Confirm || f.LegacyFacing || f.IsSuper ? 0 : Fight.SteelReach(f);
            hitOffset=f.Confirm ? (e.Y>0?e.Y-150:other.Y)-bladeY : 0;
            if(f.Kit.Rig==0) ValStrike(skill,f,target,dir,f.Confirm);
            else
            {
                foreach(var c in score[skill])
                    if(c.delay>=0 && (c.delay<8 || f.Confirm))
                        VergCue(c,dir==f.Face?f.X:target-dir*150,target,dir,f.Confirm,c.delay,f.Airborne);
                if(skill==Skill.Silence && f.Confirm)launch=14;
            }
            bladeOwner=bladeY=hitOffset=bladeLimit=0;
            Voice.Sound(sounds[Beat.Of(skill).Sound],.52f);
        }
    }
}
