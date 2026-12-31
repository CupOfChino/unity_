using System;

namespace Duel.Core
{
    public static partial class Fight
    {
        // DULK. Extend contact only to the solid weapon on the hit pose. Keep
        // Move.Reach unchanged for pursuit, cross-through and stop distances.
        public static int SteelReach(in Fighter f)
        {
            int reach=f.Move.Reach;
            // On a two-blade pose the first edge is the longest.
            return SteelEdge(f,0,out _,out _,out int tip,out _,out _)?Math.Max(reach,tip):reach;
        }

        // Shared by gameplay and the training overlay. Both endpoints are
        // relative to the actor's feet. Positive X faces forward, Y faces up.
        public static bool SteelEdge(in Fighter f,int index,out int x0,out int y0,
            out int x1,out int y1,out int radius)
        {
            x0=y0=x1=y1=radius=0;
            if(f.LegacyFacing || !f.UsesHurtWidth)return false;
            // A/aim_double has two separate gunblades. Ignore rays, the hit
            // flare, delayed wounds and other trails painted over the blade.
            if(index==1 && (f.Skill==Skill.Round || f.Skill==Skill.Bullet))
            {
                (x0,y0,x1,y1,radius)=(230,110,411,117,2);
                return true;
            }
            if(index!=0)return false;
            (x0,y0,x1,y1,radius)=f.Skill switch {
                Skill.Round or Skill.Bullet => (230,194,433,197,2),
                Skill.Thrust or Skill.Rabbit => (210,148,377,154,2), // A/aim
                Skill.Burn or Skill.Brand or Skill.Rush => (140,239,242,274,4), // B/lunge
                Skill.Gouge => (135,206,268,236,4), // B/stab
                Skill.Reprise => (137,200,188,273,4), // B/edge
                Skill.BloodThrust or Skill.BloodDash => (140,230,284,279,4), // ego-lunge
                Skill.BloodReturn => (140,208,f.Age==f.Move.Wind?310:304,244,4), // ego-jab-b / ego-jab
                _ => (0,0,0,0,0)
            };
            return radius>0;
        }

        // Sampled blade endpoints in foot-relative world units, before camera
        // projection. Clip the steel to the target's horizontal interval first:
        // an angled tip never creates a tall rectangle around the whole swing.
        static bool EdgeSection(int feet,int distance,int width,int x0,int y0,int x1,int y1,int radius,out int contact)
        {
            contact=0;
            int from=Math.Max(distance-width,x0), to=Math.Min(distance+width,x1);
            if(from>to)return false;
            int a=y0+(y1-y0)*(from-x0)/(x1-x0);
            int b=y0+(y1-y0)*(to-x0)/(x1-x0);
            int bottom=Math.Max(feet+4,Math.Min(a,b)-radius);
            int top=Math.Min(feet+BodyHeight,Math.Max(a,b)+radius);
            if(bottom>top)return false;
            contact=(bottom+top)/2;
            return true;
        }

        internal static bool SteelContact(in Fighter actor,int feet,int distance,int width,out int contact)
        {
            contact=0;
            for(int i=0;SteelEdge(actor,i,out int x0,out int y0,out int x1,out int y1,out int r);i++)
                if(EdgeSection(feet,distance,width,x0,actor.Y+y0,x1,actor.Y+y1,r,out contact))return true;
            return false;
        }
    }
}
