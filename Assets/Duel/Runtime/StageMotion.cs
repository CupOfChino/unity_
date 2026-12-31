using System;
using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed partial class Stage
    {
        [Serializable] class StrideFrame { public string key; public int x,y,ticks; }
        [Serializable] class Stride { public string name; public StrideFrame[] frames; }
        [Serializable] class Gaits { public Stride[] clips; }
        readonly Sprite[,][] motion=new Sprite[2,2][];
        Fighter last1,last2;

        void SetupMotion()
        {
            var sets=JsonUtility.FromJson<Gaits>(Resources.Load<TextAsset>("Duel/motion").text);
            foreach(var sequence in sets.clips)
            {
                int role=sequence.name.StartsWith("A/")?0:1;
                int type=sequence.name.EndsWith("/walk")?0:1;
                int size=0;
                foreach(var frame in sequence.frames)size+=frame.ticks;
                var sprites=motion[role,type]=new Sprite[size];
                int t=0;
                foreach(var frame in sequence.frames)
                {
                    Sprite pose=Load("Motion/"+sequence.name[0]+"/"+frame.key,frame.x,frame.y);
                    for(int j=0;j<frame.ticks;j++) sprites[t++]=pose;
                }
            }
        }

        static bool Mirrored(Fighter f) => f.Kit.Rig==0?f.Face>0:f.Face<0;
        const int WalkCycle=990, RunCycle=1200;

        Sprite Gait(Fighter f)
        {
            if(f.Stride==0)return null;
            if(costumes.TryGetValue(f.Role,out var skin))
            {
                var cycleOverride=f.Running || f.Mode==Motion.Dash ? skin.run : skin.walk;
                if(cycleOverride!=null && (f.Mode==Motion.Walk || f.Mode==Motion.Dash))
                {
                    int n=f.Mode==Motion.Dash ? 0 : f.Stride%(f.Running?RunCycle:WalkCycle)*cycleOverride.Length/(f.Running?RunCycle:WalkCycle);
                    return cycleOverride[f.Direction==f.Face ? n : cycleOverride.Length-1-n];
                }
            }
            if(f.Mode==Motion.Dash)
            {
                // A dash is one burst; hold an extended stride until the dash ends.
                return motion[f.Kit.Rig,1][f.Kit.Rig==0?10:35];
            }
            if(f.Mode!=Motion.Walk)return null;
            var cycle=motion[f.Kit.Rig,f.Running?1:0];
            int length=f.Running?RunCycle:WalkCycle;
            int index=(f.Stride%length)*cycle.Length/length;
            return cycle[f.Direction==f.Face?index:cycle.Length-1-index];
        }

        static float Lean(Fighter f)
        {
            // Pitch tracks velocity, not absolute altitude. Standing on a balcony
            // must not cause a permanent knockback angle.
            if(f.Airborne && (f.Mode==Motion.Idle || f.Mode==Motion.Walk))
                return f.Face*Mathf.Clamp(7+f.SpeedY*.31f,-9,21);
            float lift=f.Airborne && f.Stunned ? Mathf.Min(27,f.Drift.Height*.17f):0;
            if(!f.Staggered)return f.Face*lift;
            float landing=Mathf.Max(0,f.Age-22);
            float stagger=f.Kit.Rig==0?7:11;
            return f.Face*(lift+stagger*Mathf.Exp(-landing*.077f)*Mathf.Cos(landing*.34f));
        }

        struct PoseSample
        {
            public Sprite sprite;
            public bool flip;
        }
        readonly PoseSample[] snapshots=new PoseSample[2];

        PoseSample Appearance(int seat,Fighter f,bool bind,bool touching)
        {
            if(HeldAtSteel(seat,f))return ContactPose(seat,f);
            if(f.IsNinja)return new PoseSample{sprite=NinjaArt.Get(NinjaPose(f)),flip=f.Face<0};
            if(f.IsRien)return RienBody(f,bind);
            if(!bind && (f.Mode==Motion.Idle || f.Mode==Motion.Walk) &&
                (f.Airborne || f.JumpStart>0 || f.LandLag>0))
            {
                // Reserve sword swings, guard and hit poses for actual actions.
                // The leap holds a single tucked stride instead of running in air.
                if(f.BloodBloom)
                    return new PoseSample {flip=f.Face<0,sprite=EgoSprite(
                        !f.Airborne?"ego-brace":f.Rising?"ego-run":"ego-sink")};
                bool val=f.Kit.Rig==0;
                string key=val ? (f.Rising?"dash1":f.Airborne?"dash2":"finish_dash") :
                    (!f.Airborne?"brace":f.Rising?"run":"sink");
                return new PoseSample {sprite=ResolvePose(f,key),flip=Mirrored(f)};
            }
            if (f.BloodRitual) return EgoAppearance(f,bind,touching);
            var pose=bind?(f.Kit.Rig==0?"guard":"edge"):Beat.PoseOf(f);
            bool moving=f.Mode==Motion.Walk || f.Mode==Motion.Dash;
            bool pressing=moving && touching && f.Stride==0 && f.Direction==f.Face;
            if(pressing) pose=f.Kit.Rig==0?"draw":"set";
            else if(moving && f.Stride==0) pose="idle";
            var gait=pressing?null:Gait(f);
            return new PoseSample {
                sprite=gait ?? ResolvePose(f,pose),
                flip=gait!=null ? f.Face<0 : Mirrored(f)
            };
        }

        // Like the mod's SampleAttackPose, leave the *departing* pose where it was.
        // Sample per combat tick, even if multiple ticks occur between rendered frames.
        void Echo(int seat,Fighter f,PoseSample pose,int life,float opacity,bool linear=false)
        {
            var p=New(f.X,f.Y,pose.flip?-1:1,-1,life);
            p.ghost=pose.sprite;
            p.angle=Lean(f);
            p.linearFade=linear;
            p.renderer.sharedMaterial=silhouette;
            p.tint=TraceTint(seat,f);
            p.tint.a=opacity;
            Show(p);
        }

        void Movement(int index,Fighter now,ref Fighter previous,int tick,bool bind,bool touching)
        {
            PoseSample prior=snapshots[index],current=Appearance(index,now,bind,touching);
            snapshots[index]=current;
            // Fast taps overlap the previous echo by three frames. For a
            // delayed tap, advance by the actual interval to avoid rewinding it.
            if(now.IsNinja && now.Attacking && now.BladeStorm && now.Age==0)
                previousStormLength[index]=previous.BladeStorm ? previous.Age+1 : StormTicks;
            int travel=now.X-previous.X;
            Color accent=TraceTint(index,now);
            if(previous.Airborne && !now.Airborne)
            {
                bool crash=previous.Stunned && previous.SpeedY<-28;
                for(int sign=-1;sign<=1;sign+=2)
                    Spawn("dust",now.X+sign*41,now.Y+24,sign,crash?470:272,-1,0,crash?.96f:.72f,17,tint:accent);
            }
            if(previous.JumpStart>0 && now.Rising)
            {
                Spawn("dust",previous.X,previous.Y+22,-now.Face,385,-1,0,.87f,18,tint:accent);
                Spawn("trail",previous.X,previous.Y+78,1,286,-2,90,.36f,8,tint:accent);
            }
            if(prior.sprite!=null)
            {
                bool passed=now.Crossed && (!previous.Crossed ||
                    now.Skill==Skill.FuneralEnd && now.Face!=previous.Face);
                bool branch=previous.Attacking && now.Attacking && previous.Skill!=now.Skill;
                bool poseChange=(!now.IsNinja || now.Age%3==0) && prior.sprite!=current.sprite && previous.Mode!=Motion.Idle &&
                    (now.Attacking || previous.Attacking || now.Mode==Motion.Evade);
                bool step=now.Running && (!previous.Running ||
                    now.Stride/(RunCycle/2)!=previous.Stride/(RunCycle/2));
                bool quick=travel!=0 && (Math.Abs(travel)>=36 || now.Mode==Motion.Dash || now.Mode==Motion.Evade);
                bool chase=now.Attacking && (now.Chasing || now.Lunging) && now.Age<=now.Move.Wind;

                // One still per fighter per tick. Separate short pose transitions from
                // the longer echo needed to see a branch after its wind-up.
                // BreakableEcho owns the origin of a dodge or an active escape.
                bool departure=now.Mode==Motion.Evade && previous.Mode!=Motion.Evade;
                if(now.Mode==Motion.Escape && previous.Mode!=Motion.Escape)
                {
                    if(!escaping[index]) Echo(index,previous,prior,12,.48f,true);
                }
                else if(passed) Echo(index,previous,prior,10,.36f,true);
                else if(now.IsNinja && now.Attacking && now.BladeStorm)
                {
                    // A single, short take-off silhouette. Long blue copies of
                    // the sword would obscure the return cut three ticks later.
                    if(now.Age==1 && previous.Age==0 && !HeldAtSteel(index,now))
                        Echo(index,previous,prior,4,.18f,true);
                }
                else if(branch && previous.IsNinja && previous.BladeStorm) Echo(index,previous,prior,5,.19f);
                else if(branch && now.IsNinja && GroundStroke(now.Skill)>=0) Echo(index,previous,prior,9,.36f);
                else if(branch && now.IsNinja && (HasBladeStrip(now.Skill) || HasBladeStrip(previous.Skill)))
                    Echo(index,previous,prior,6,.23f,true);
                else if(branch) Echo(index,previous,prior,18,.61f);
                else if(poseChange && !departure && !HeldAtSteel(index,now))
                {
                    bool brush=now.IsNinja && (GroundStroke(now.Skill)>=0 || HasBladeStrip(now.Skill));
                    Echo(index,previous,prior,brush?5:8,brush?.22f:.44f);
                }
                else if(quick && !departure && !now.Stunned && (now.Age%5==0 || chase && now.Age==now.Move.Wind-3))
                    Echo(index,previous,prior,18,.36f,true);
                else if(quick && now.Stunned && now.Age%3==1)
                    Echo(index,previous,prior,7,.25f);

                // Keep only the original silhouette under the silver ink stroke.
                if(passed && now.ScytheEnd) { previous=now; return; }
                if(passed && now.Attacking)
                {
                    // A brief intermediate silhouette spans the single simulation
                    // step that changes sides. The target remains readable behind it.
                    Fighter middle=previous;
                    middle.X=(now.X+previous.X)/2;
                    Echo(index,middle,prior,8,.62f,true);
                    Spawn("trail",middle.X,middle.Y+152,now.Direction,970,4,0,.86f,11,tint:accent);
                    Spawn("streak",middle.X,middle.Y+146,now.Direction,1150,8,now.Direction*4,.93f,10,tint:accent);
                    if(!now.IsRien)Voice.Sound(sounds["rush"],.51f);
                }
                if(passed)
                {
                    Spawn("streak",(previous.X+now.X)*.5f,now.Y+118,now.Direction,790,-1,0,.92f,12,tint:accent);
                    if(!now.Airborne)Spawn("dust",now.X,now.Y+31,now.Direction,350,-2,0,.92f,16,tint:accent);
                }
                if(chase && !previous.Airborne && Math.Abs(travel)>=38 && previous.Age==now.Move.Wind-5)
                    Spawn("dust",previous.X,previous.Y+40,now.Face,410,-1,0,.88f,14,tint:accent);
                if(quick && (tick%3==0 || Math.Abs(travel)>105))
                {
                    int sign=Math.Sign(travel);
                    float span=Mathf.Max(320,Mathf.Abs(travel)+125);
                    Spawn("trail",now.X-sign*span*.43f,115+now.Y,sign,span,-2,0,chase?.73f:.42f,8,tint:accent);
                    if(chase && Math.Abs(travel)>70)
                        Spawn("streak",now.X-sign*span*.66f,now.Y+84+tick%3*35,sign,span*1.6f,-1,0,.55f,7,tint:accent);
                }
                if(step && travel!=0 && !touching && !previous.Airborne)
                    Spawn("dust",previous.X-60*now.Face,previous.Y+23,now.Face,215,-2,0,.70f,18,tint:accent);
            }
            previous=now;
        }
    }
}
