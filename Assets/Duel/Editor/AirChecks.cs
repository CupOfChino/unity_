using System;
using Duel.Core;

public static partial class CombatChecks
{
    static Match Midair(int ticks=23,bool both=false,bool ledges=false)
    {
        var m=Match.New();
        m.Platforms=ledges;
        Fight.Step(ref m,Key.Jump,both?Key.Jump:0);
        Ticks(ref m,ticks-1);
        return m;
    }

    static void AirChecks()
    {
        var m=Midair(3);
        Check(m.P1.Y==0 && m.P1.JumpStart==1,"three grounded takeoff frames");
        Ticks(ref m,20,Key.Jump);
        Check(m.P1.Y==Fight.JumpHeight && m.P1.Airborne && m.P1.Stamina==100,"free jump apex");
        var snapshot=m;
        Ticks(ref m,20,Key.Jump);
        Check(!m.P1.Airborne && m.P1.Y==0 && m.P1.LandLag==3,"flat landing");
        Ticks(ref m,14,Key.Jump);
        Check(m.P1.Y==0 && m.P1.JumpStart==0,"no auto repeat");
        Ticks(ref snapshot,34,Key.Jump);
        Check(snapshot.Equals(m),"jump replay from apex");

        m=Midair(44,true,true);
        Check(m.P1.OnPlatform && m.P2.OnPlatform && m.P1.Y==Fight.PlatformHeight &&
            m.P2.Y==Fight.PlatformHeight && !m.P1.Airborne,"land through mirrored ledges");
        Fight.Step(ref m,Key.Down,Key.Jump);
        Ticks(ref m,22);
        Check(m.P1.Y==0 && !m.P1.OnPlatform && m.P2.Y==Fight.PlatformHeight+Fight.JumpHeight,"drop / second floor leap");
        Ticks(ref m,24);
        Ticks(ref m,24,0,Key.Left);
        Check(!m.P2.OnPlatform && m.P2.Y==0,"walk off platform and fall");

        m=Midair(12);
        m.P1.X=1620; m.P2.X=2050;
        Ticks(ref m,18,0,Key.K);
        Check(!m.P1.Stunned && m.P1.Hp==m.P1.MaxHp && !m.P2.Confirm,"low thrust misses jump");
        // Delay the same jump by one tick. Only the second timing still intersects
        // the live blade, even though both bodies were in range during wind-up.
        for(int delay=4;delay<=5;delay++)
        {
            m=Close();
            Ticks(ref m,delay,0,Key.K);
            Fight.Step(ref m,Key.Jump,0);
            Ticks(ref m,11-delay);
            Check(m.P1.Stunned==(delay==5),"one tick thrust threshold");
        }
        m=Midair(12);
        m.P1.X=1620; m.P2.X=2050;
        Ticks(ref m,9,0,Key.K);
        Ticks(ref m,5,Key.Dodge);
        Check(!m.P1.Perfect && m.P1.RabbitTime==0,"no echo reward above blade");
        m=Midair(12);
        m.P1.X=1620; m.P2.X=2050;
        var e=UntilContact(ref m,0,Key.Right|Key.K);
        Check(e.Move2==Skill.Sear && e.Kind==Contact.Hit && m.P1.Stunned &&
              e.Y>=m.P1.Y && m.P1.JumpStart==0,"rising cut catches jump");
        int y=m.P1.Y;
        Ticks(ref m,m.Stop);
        Check(m.P1.Y==y,"hitstop suspends flight");
        Ticks(ref m,46);
        Check(m.P1.Y==0 && !m.P1.Airborne,"knocked out of jump");

        m=Midair(13,true);
        m.P1.X=1710; m.P2.X=2090;
        e=UntilContact(ref m,Key.J,Key.J);
        Check(e.Kind==Contact.Clash && e.Y>Fight.JumpHeight && m.P1.Airborne && m.P2.Airborne,"air clash");
        y=m.P1.Y;
        Ticks(ref m,m.Stop+8);
        Check(m.P1.Y<y && m.P1.Y>0,"gravity resumes after clash");
        m=Midair(22);
        m.P1.X=1700; m.P2.X=1950;
        Ticks(ref m,13,Key.Right);
        Check(m.P1.X>m.P2.X,"leap over opponent");
        Ticks(ref m,15);
        Check(m.P1.X-m.P2.X>=Fight.Gap,"landing separates bodies");

        m=Midair(12);
        m.P1.Ammo=2;
        Ticks(ref m,5,Key.Special);
        Check(m.P1.ResupplyTicks==0,"cannot reload midair");
        Ticks(ref m,3,Key.Guard);
        Check(m.P1.Mode!=Motion.Guard,"no air guard");
        Fight.Step(ref m,Key.Dodge,0);
        Check(m.P1.Mode==Motion.Evade && m.P1.AirDodgeUsed,"one air dodge");
        Ticks(ref m,27);
        Check(!m.P1.AirDodgeUsed && !m.P1.Airborne,"air dodge restored by landing");

        m=Midair(12);
        m.P1.Power=100;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.P1.Power==100 && !m.P1.Attacking && m.Intro==0,"cinematic grounded");
        Ticks(ref m,33);
        Check(m.Intro==0 && m.P1.Power==100,"expired command cannot spend on landing");
        m=Midair(39);
        m.P1.Power=100;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.Intro==0 && m.P1.Power==100,"buffer without spending in air");
        Ticks(ref m,7);
        Check(m.Intro>0 && m.P1.Power==0 && !m.P1.Airborne,"legal buffered command on landing");
        m=Midair(12,true);
        m.P1.X=1620; m.P2.X=1850;
        m.P1.Hp=1;
        UntilContact(ref m,0,Key.J);
        Check(m.Knockout && !m.Over && m.P1.Y>0,"KO leaves both in air");
        Ticks(ref m,65);
        Check(m.Over && m.P1.Y==0 && m.P2.Y==0,"air KO settles both sides");
        m=Midair(11);
        Fight.Step(ref m,Key.L|Key.Special,0);
        Check(m.P1.Skill==Skill.Sweep && m.P1.Boosted,"aerial W cut");
        Ticks(ref m,11);
        Check(m.P1.Y==Fight.JumpHeight,"air skill has no hover");
        m=Midair(39);
        Fight.Step(ref m,Key.K,0);
        Ticks(ref m,4);
        Check(m.P1.Attacking && m.P1.Y==0 && m.P1.Age==4,"landing keeps windup");
        Ticks(ref m,10,Key.Jump);
        Check(m.P1.Attacking && m.P1.Y==0 && m.P1.JumpStart==0,"jump cannot cancel recovery");
        Check(!Fight.CanAir(Skill.Elephant) && !Fight.CanAir(Skill.Silence) &&
              Fight.CanAir(Skill.BloodDash) && Fight.CanAir(Skill.Rabbit),"air permissions");
    }
}
