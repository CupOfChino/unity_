using System;

namespace Duel.Core
{
    public static partial class Fight
    {
        // Local, tick-sampled silhouettes of the bright cutting edge. Smoke, residual
        // afterimages, blood drops and the camera have no bearing on these coordinates.
        public static void StrikeBand(in Fighter f,out int low,out int high)
        {
            low=high=f.Y;
            if(!f.Attacking || f.Transforming) return;
            int span=Math.Max(1,f.Move.Active-1);
            int t=Math.Max(0,Math.Min(span,f.Age-f.Move.Wind))*100/span;
            switch(f.Skill)
            {
                case Skill.Burn: case Skill.Point: case Skill.Pierce: case Skill.Thrust:
                case Skill.Gouge: case Skill.Round: case Skill.Rabbit: case Skill.Impale:
                case Skill.Brand: case Skill.BloodThrust: case Skill.BloodReturn:
                case Skill.BloodDash: case Skill.Reprise:
                    low+=122; high+=192; break;
                case Skill.Rise: case Skill.Reverse: case Skill.Sear: case Skill.BloodLift:
                case Skill.FuneralThree:
                    low+=-30+t*3; high+=224+t*3; break;
                case Skill.Dive: case Skill.Plunge: case Skill.Sever: case Skill.Crush:
                case Skill.BloodHeavy:
                    low+=106-t*3; high+=417-t*3; break;
                case Skill.Return: case Skill.Elephant: case Skill.BloodCleave:
                case Skill.FuneralEnd:
                    low+=-83; high+=446; break;
                case Skill.Silence: case Skill.Heel:
                    low+=65+t/2; high+=192+t/2; break;
                case Skill.FuneralOne: case Skill.FuneralTwo:
                    low+=-20; high+=149; break;
                case Skill.FuneralRain:
                    low-=60; high+=860; break;
                case Skill.Execute: case Skill.BloodBurst: case Skill.BloodMoon:
                    low-=170; high+=492; break;
                case Skill.Volley: case Skill.Twin: case Skill.Bullet:
                case Skill.Barrage: case Skill.BloodNeedles:
                    low+=62; high+=272; break;
                case Skill.Hare: case Skill.Pursuit: case Skill.Sweep: case Skill.Tusk:
                    low+=18; high+=315; break;
                default:
                    low+=50; high+=257; break;
            }
        }

        static bool BladeAt(in Fighter actor,int feet,int distance,out int contact)
        {
            StrikeBand(actor,out int low,out int high);
            // Round effects taper toward the far rim of the explosion or moon.
            if(actor.Skill==Skill.BloodMoon || actor.Skill==Skill.BloodBurst ||
               actor.Skill==Skill.Execute || actor.Skill==Skill.Hare || actor.Skill==Skill.Pursuit)
            {
                int radius=Math.Max(1,actor.Move.Reach);
                int offset=Math.Min(radius,Math.Abs(distance-radius/2)*2);
                int inset=(high-low)*offset*offset/(6*radius*radius);
                low+=inset; high-=inset;
            }
            low=Math.Max(low,feet+4);
            high=Math.Min(high,feet+BodyHeight);
            contact=(low+high)/2;
            return high>=low;
        }

        // Sweep relative positions between logic samples as well as testing the final point.
        // A genuine side switch (scripted cross/dodge) must never leave a blade through the arena.
        static bool Touches(in Fighter actor,in Fighter victim,int dx0,int y0,bool teleport,out int contact)
        {
            contact=0;
            if(!actor.Active || victim.Invincible) return false;
            int dx=(victim.X-actor.X)*actor.Face, reach=actor.Move.Reach;
            if(dx>=0 && dx<=reach && BladeAt(actor,victim.Y,dx,out contact)) return true;
            if(teleport || dx0<0 || dx0<dx || dx>reach) return false;
            // On the first live tick, a rising opponent who already cleared the blade
            // cannot be hit retroactively at their height from the wind-up.
            if(actor.Age==actor.Move.Wind && dx>=0 && dx0<=reach) return false;
            int dy=victim.Y-actor.Y;
            // Clip the swept segment to the forward reach before testing its vertical extent.
            int travel=dx0-dx;
            if(travel==0) return false;
            int from=Math.Max(0,dx0-reach), to=Math.Min(dx0,travel);
            if(from>to) return false;
            int startY=actor.Y+y0+(dy-y0)*from/travel;
            int endY=actor.Y+y0+(dy-y0)*to/travel;
            if(BladeAt(actor,startY,dx0-from,out contact)) return true;
            return BladeAt(actor,endY,dx0-to,out contact);
        }

        static bool BladesMeet(in Fighter a,in Fighter b,out int height)
        {
            StrikeBand(a,out int al,out int ah);
            StrikeBand(b,out int bl,out int bh);
            int low=Math.Max(al,bl), high=Math.Min(ah,bh);
            height=(low+high)/2;
            return low<=high;
        }
    }
}
