using System;

namespace Duel.Core
{
    public static partial class Fight
    {
        // The second ledge is the mirror of [PlatformLeft, PlatformRight].
        public const int PlatformLeft=570, PlatformRight=1300, PlatformHeight=340;
        public const int BodyHeight=270, JumpHeight=486, JumpFrames=40;
        const int Quantum=JumpFrames*JumpFrames/4, Gravity=JumpHeight*2;
        public static bool AbovePlatform(int x)
        {
            int near = Math.Min(x,Width-x);
            return near>=PlatformLeft && near<=PlatformRight;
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

        static void LeaveFloor(ref Fighter f,bool jump)
        {
            f.VerticalQ=f.Y*Quantum;
            f.VelocityQ=jump ? JumpHeight*(JumpFrames-1) : 0;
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
            else f.JumpStart=3;
            return true;
        }

        static void TouchFloor(ref Fighter f,int floor)
        {
            f.Y=floor;
            f.OnPlatform=floor==PlatformHeight;
            f.Airborne=f.LaunchArc=f.AirDodgeUsed=false;
            f.VerticalQ=f.VelocityQ=f.SpeedY=0;
            // Recovery and hit-stun keep their own clocks. Never cancel them by touching down.
            f.LandLag=f.Free ? 3 : 0;
            f.Stride=0; f.Running=false;
        }

        // Approach a grounded opponent's floor. A jump never becomes a homing target.
        // At a ledge the attacker can overshoot the support and falls under normal gravity.
        static int RushTarget(in Fighter f) => f.Airborne ? -1 : f.OnPlatform ? PlatformHeight : 0;

        static void RushFloor(ref Fighter f,int floor,int remaining)
        {
            if(floor<0 || floor==f.Y && !f.Airborne) return;
            if(remaining==1 && (floor==0 || AbovePlatform(f.X)))
            {
                TouchFloor(ref f,floor);
                return;
            }
            if(!f.Airborne) LeaveFloor(ref f,false);
            f.VerticalQ+=(floor*Quantum-f.VerticalQ)/remaining;
            f.VelocityQ=0;
        }

        static void Support(ref Fighter f,bool platforms)
        {
            if(f.OnPlatform && !(platforms && AbovePlatform(f.X))) LeaveFloor(ref f,false);
        }

        static void Elevate(ref Fighter f,bool platforms,bool ko=false)
        {
            Support(ref f,platforms);
            if(!f.Airborne) return;
            int from=f.Y;
            if(f.LaunchArc)
            {
                f.Y=f.ArcBase+f.Drift.Height;
                if(!f.Drift.Moving)
                {
                    f.LaunchArc=false;
                    f.VerticalQ=f.Y*Quantum;
                    f.VelocityQ=Math.Min(-Gravity,(f.Y-from)*Quantum);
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
                    f.VelocityQ-=Gravity*path.GravityPercent/100;
                    f.Y=f.VerticalQ/Quantum;
                }
            }
            f.SpeedY=f.Y-from;
            // A one-way surface catches only a crossing from above. A drop starts exactly at
            // the ledge, so it cannot catch the same surface until the feet have risen again.
            if(platforms && from>PlatformHeight && f.Y<=PlatformHeight && AbovePlatform(f.X))
                TouchFloor(ref f,PlatformHeight);
            else if(f.Y<=0) TouchFloor(ref f,0);
        }

        static void Launch(ref Fighter f, int dx,int ticks,int lift,Skill attack)
        {
            int floor=f.OnPlatform ? PlatformHeight : 0;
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
