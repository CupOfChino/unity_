using System;

namespace Duel.Core
{
    public partial struct Fighter
    {
        // A hurtbox never pushes the other actor or changes a dash destination.
        // Remote effects, explosions and teleports keep their own geometry.
        public int HurtHalfWidth => LegacyBladeReach ? 0 : Role switch {
            Role.Ninja => 85, Role.Rien => 55, _ => 50
        };

        public bool UsesHurtWidth => !LegacyBladeReach && Skill switch {
            Skill.None or Skill.Baptism or Skill.Volley or Skill.Twin or Skill.Execute or
            Skill.BloodMoon or Skill.BloodNeedles or Skill.BloodBurst or Skill.FuneralOne or Skill.FuneralRain or
            Skill.NPass or Skill.NRain or Skill.NDim or Skill.NPerfect or Skill.NPerfect2 or Skill.NPerfect3 or
            Skill.NBall or Skill.NFinish or Skill.NExecute => false,
            _ => true
        };

        internal int TargetWidth(in Fighter target) => UsesHurtWidth ? target.HurtHalfWidth : 0;
    }

    public static partial class Fight
    {
        // Local, tick-sampled silhouettes of the bright cutting edge. Smoke, residual
        // afterimages, blood drops and the camera have no bearing on these coordinates.
        public static void StrikeBand(in Fighter f,out int low,out int high)
        {
            low=high=f.Y;
            if(!f.Attacking || f.Transforming) return;
            if(f.IsRien && !f.LegacyFacing && f.R.Index>=0)
            {
                var edge=Rien.Edge(f);
                low+=edge.Low;
                high+=edge.High;
                return;
            }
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

        static bool BladeAt(in Fighter actor,int feet,int distance,out int contact,int width=0)
        {
            if(!actor.LegacyFacing && SteelContact(actor,feet,distance,width,out contact))return true;
            contact=0;
            if(distance>actor.Move.Reach+width)return false;
            int low,high;
            if(actor.IsRien && !actor.LegacyFacing && actor.R.Index>=0)
            {
                Rien.Edge(actor).Band(distance-width,out low,out high);
                low+=actor.Y; high+=actor.Y;
            }
            else StrikeBand(actor,out low,out high);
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
            if(actor.IsNinja)return BladeTouches(actor,victim,out contact);
            int width=actor.TargetWidth(victim);
            int dx=(victim.X-actor.X)*actor.Face, reach=SteelReach(actor)+width;
            // The blade starts at zero. Test the target interval against it,
            // including a body still straddling the root, exactly once.
            if(dx>=-width && dx<=reach && BladeAt(actor,victim.Y,Math.Max(0,dx),out contact,width))return true;
            if(teleport || dx0< -width || dx0<dx || dx>reach || width>0 && dx< -width)return false;
            // On the first live tick, a rising opponent who already cleared the blade
            // cannot be hit retroactively at their height from the wind-up.
            if(actor.Age==actor.Move.Wind && (dx>=-width && dx0<=reach || !actor.LegacyPushbox && dx< -width))return false;
            int dy=victim.Y-actor.Y;
            // Clip the swept segment to the forward reach before testing its vertical extent.
            int travel=dx0-dx;
            if(travel==0) return false;
            int from=Math.Max(0,dx0-reach), to=Math.Min(dx0+width,travel);
            if(from>to) return false;
            int startY=actor.Y+y0+(dy-y0)*from/travel;
            int endY=actor.Y+y0+(dy-y0)*to/travel;
            if(BladeAt(actor,startY,Math.Max(0,dx0-from),out contact,width))return true;
            return BladeAt(actor,endY,Math.Max(0,dx0-to),out contact,width);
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
