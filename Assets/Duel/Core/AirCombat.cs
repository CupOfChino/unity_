using System;
using System.Collections.Generic;

namespace Duel.Core
{
    public static partial class Fight
    {
        public const int BodyHeight=270, JumpHeight=540, JumpFrames=40;
        const int Quantum=JumpFrames*JumpFrames/4;
        internal static int JumpApex(in Fighter f) => f.LegacyMobility ? 486 : JumpHeight;

        // Keep the original two-ledge API for scripts that know only arena 1.
        public const int PlatformLeft=570, PlatformRight=1300, PlatformHeight=340;
        public static bool AbovePlatform(int x) => PlatformAt(1,x)>0;

        public readonly struct Platform
        {
            public readonly int Left, Right, Height;
            public Platform(int left,int right,int height)
            { Left=left; Right=right; Height=height; }
        }

        // Each x has at most one elevated surface. Combat, bots and scenery use the same spans.
        static readonly IReadOnlyList<Platform>[] Layouts={
            Array.Empty<Platform>(),
            Array.AsReadOnly(new[]{
                new Platform(PlatformLeft,PlatformRight,PlatformHeight),
                new Platform(Width-PlatformRight,Width-PlatformLeft,PlatformHeight)
            }),
            Array.AsReadOnly(new[]{new Platform(1350,2450,290)}),
            Array.AsReadOnly(new[]{
                new Platform(410,1190,220), new Platform(1500,2300,420), new Platform(2610,3390,220)
            })
        };

        public static IReadOnlyList<Platform> PlatformsFor(byte arena) =>
            Layouts[arena<Layouts.Length ? arena : 0];

        public static int PlatformAt(byte arena,int x)
        {
            var platforms=PlatformsFor(arena);
            for(int i=0;i<platforms.Count;i++)
            {
                var p=platforms[i];
                if(x>=p.Left && x<=p.Right) return p.Height;
            }
            return 0;
        }

        // A permission is tested when starting the beat, not continually after leaving a ledge.
        // Only the opening pose is grounded for cinematics already confirmed on the opponent.
        public static bool CanAir(Skill skill)
        {
            switch(skill)
            {
                case Skill.None: case Skill.Elephant: case Skill.Silence:
                case Skill.Sentence: case Skill.Baptism: case Skill.FuneralOne:
                case Skill.BloodHeavy: case Skill.Heel:
                    return false;
                default: return true;
            }
        }

        // Optional properties for future aerial moves. The clock counts physics ticks,
        // independently of charge length and animation age. Only a committed airborne scythe finish can postpone descent.
        public readonly struct AirMotion
        {
            public readonly int HangFrames, GravityPercent, DownSpeed;
            public AirMotion(int gravityPercent, int hangFrames=0, int downSpeed=0)
            { GravityPercent=gravityPercent; HangFrames=hangFrames; DownSpeed=downSpeed; }
        }
        public static AirMotion AirPath(Skill id)
        {
            switch(id)
            {
                case Skill.Dive: case Skill.Plunge: return new AirMotion(100,downSpeed:32);
                case Skill.Sever: return new AirMotion(100,downSpeed:18);
                default: return new AirMotion(100);
            }
        }

        static void AirControl(ref Fighter f,int dir)
        {
            if(dir!=0) f.X+=dir*StrideStep(ref f,RunSpeed*(f.LegacyMobility ? 85 : 95)/100);
        }

        static void LeaveFloor(ref Fighter f,bool jump)
        {
            f.VerticalQ=f.Y*Quantum;
            f.VelocityQ=jump ? JumpApex(f)*(JumpFrames-1) : 0;
            f.Airborne=true; f.OnPlatform=f.LaunchArc=false;
            f.AirDodgeUsed=f.Mode==Motion.Evade;
            f.ResupplyTicks=f.LandLag=f.JumpStart=f.TapTime=0;
            f.Running=false;
            if(f.Mode==Motion.Guard) Enter(ref f,Motion.Idle);
        }

        static bool TakeOff(ref Fighter f,int face)
        {
            bool jump=f.JumpRequest, drop=f.DropRequest;
            f.JumpRequest=f.DropRequest=false;
            if(f.LandLag>0) f.LandLag--;
            if(f.JumpStart>0)
            {
                if(--f.JumpStart==0) LeaveFloor(ref f,true);
                return true;
            }
            if(!f.Free || f.Airborne) return false;
            if(f.LandLag>0) return true;
            if(!(drop && f.OnPlatform) && !jump) return false;
            Enter(ref f,Motion.Idle);
            f.Face=face;
            f.TapTime=f.ResupplyTicks=0;
            if(drop && f.OnPlatform)
            {
                LeaveFloor(ref f,false);
                f.VelocityQ=-12*Quantum;
            }
            else f.JumpStart=f.LegacyMobility ? 3 : 2;
            return true;
        }

        static void TouchFloor(ref Fighter f,int floor)
        {
            f.Y=floor;
            f.OnPlatform=floor>0;
            f.Airborne=f.LaunchArc=f.AirDodgeUsed=false;
            f.VerticalQ=f.VelocityQ=f.SpeedY=0;
            // Recovery and hit-stun keep their own clocks. Never cancel them by touching down.
            f.LandLag=f.Free ? 3 : 0;
            f.Stride=0; f.Running=false;
        }

        // Approach a grounded opponent's floor. A jump never becomes a homing target.
        // At a ledge the attacker can overshoot the support and falls under normal gravity.
        static int RushTarget(in Fighter f) => f.Airborne ? -1 : f.OnPlatform ? f.Y : 0;

        static void RushFloor(ref Fighter f,int floor,int remaining,byte arena)
        {
            if(floor<0 || floor==f.Y && !f.Airborne) return;
            if(remaining==1 && (floor==0 || PlatformAt(arena,f.X)==floor))
            {
                TouchFloor(ref f,floor);
                return;
            }
            if(!f.Airborne) LeaveFloor(ref f,false);
            f.VerticalQ+=(floor*Quantum-f.VerticalQ)/remaining;
            f.VelocityQ=0;
        }

        static void Support(ref Fighter f,byte arena)
        {
            if(f.OnPlatform && PlatformAt(arena,f.X)!=f.Y) LeaveFloor(ref f,false);
        }

        static void Elevate(ref Fighter f,byte arena,bool ko=false)
        {
            Support(ref f,arena);
            if(!f.Airborne) return;
            int from=f.Y, gravity=JumpApex(f)*2;
            if(!ko && f.N.Hang>0)
            {
                f.N.Hang--;
                if(f.N.RiseTime>0)
                {
                    int left=f.N.RiseTime--;
                    int delta=f.N.Goal-f.Y;
                    f.Y+=f.N.Slowing ? delta*2/(left+1) : delta/left;
                }
                f.SpeedY=f.Y-from;
                f.VerticalQ=f.Y*Quantum;
                // A confirmed downstroke touches the floor before rebounding.
                // Leaving hit stun clears the hold, including on a manual escape.
                if(f.N.Hang==0 && f.N.BounceFace!=0)
                {
                    int side=f.N.BounceFace;
                    f.N.BounceFace=0;
                    BladeGround(ref f,arena);
                    Launch(ref f,side*200,12,180,Skill.NSlam);
                }
                return;
            }
            if(f.LaunchArc)
            {
                f.Y=f.ArcBase+f.Drift.Height;
                if(!f.Drift.Moving)
                {
                    f.LaunchArc=false;
                    f.VerticalQ=f.Y*Quantum;
                    f.VelocityQ=Math.Min(-gravity,(f.Y-from)*Quantum);
                }
            }
            else
            {
                var path=AirPath(f.Attacking&&!ko ? f.Skill : Skill.None);
                // A ground finisher never initiates flight. Preserve the jump's rise and
                // hold only the falling half, until recovery or cancellation releases it.
                if(!ko && f.IsRien && f.Attacking && f.R.HoldScythe && f.VelocityQ<=0)
                {
                    f.SpeedY=0;
                    return;
                }
                if(!f.Attacking || f.AirAge++>=path.HangFrames)
                {
                    if(path.DownSpeed>0 && f.Age>=f.Move.Wind/2 && f.Age<=f.Move.Wind)
                        f.VelocityQ=Math.Min(f.VelocityQ,-path.DownSpeed*Quantum);
                    f.VerticalQ+=f.VelocityQ;
                    f.VelocityQ-=gravity*path.GravityPercent/100;
                    f.Y=f.VerticalQ/Quantum;
                }
            }
            f.SpeedY=f.Y-from;
            // A one-way surface catches only a crossing from above. A drop starts exactly at
            // the ledge, so it cannot catch the same surface until the feet have risen again.
            int surface=PlatformAt(arena,f.X);
            if(surface>0 && from>surface && f.Y<=surface) TouchFloor(ref f,surface);
            else if(f.Y<=0) TouchFloor(ref f,0);
        }

        static void Launch(ref Fighter f, int dx,int ticks,int lift,Skill attack)
        {
            int floor=f.OnPlatform ? f.Y : 0;
            int initial=f.Y-floor;
            if(initial>0)
            {
                // Cancel takeoff. Horizontal thrusts descend; rising cuts can lift again.
                switch(attack)
                {
                    case Skill.Dive: case Skill.Plunge: case Skill.Sever: case Skill.Crush:
                        lift=0; ticks=Math.Min(10,ticks); break;
                    case Skill.Rise: case Skill.Reverse: case Skill.Sear: case Skill.BloodLift:
                    case Skill.FuneralThree:
                        lift+=initial/4; break;
                    default:
                        lift=Math.Min(lift,initial/4+32); break;
                }
            }
            f.Drift=new Impulse(dx,ticks,lift,initial);
            f.ArcBase=floor;
            f.JumpStart=f.LandLag=f.SpeedY=0;
            f.JumpRequest=f.DropRequest=false;
            f.Airborne=f.LaunchArc=lift>0 || initial>0;
            if(f.Airborne) f.OnPlatform=false;
        }

        // Dash, echo, and recoil may replace the old horizontal impulse. Preserve altitude
        // when switching back to ordinary gravity instead of snapping the body to the floor.
        static void ReleaseArc(ref Fighter f)
        {
            if(!f.LaunchArc) return;
            f.LaunchArc=false;
            f.VerticalQ=f.Y*Quantum;
            f.VelocityQ=Math.Min(0,f.SpeedY)*Quantum;
        }
    }
}
