using System;
using Duel.Core;

public static partial class CombatChecks
{
    static void EyeAndHeart()
    {
        var m = Match.New();
        Check(m.P1.Eye == 30 && !m.P1.EyeHot && m.P1.Speed == 3 && m.P1.DefenseLevel == 85 &&
            m.P2.Speed == 2 && m.P2.DefenseLevel == 89, "native hearts and full eye at spawn");
        Fight.Step(ref m, Key.Dodge, 0);
        Check(m.P1.Dodging && m.P1.Age == 0 && m.P1.Stamina == 85, "eye dodge first frame and cost");
        Ticks(ref m, 13);
        Check(m.P1.Dodging && m.P1.Eye == 30, "empty dodge keeps the eye");
        Fight.Step(ref m, 0, 0);
        Check(!m.P1.Dodging, "eye last protected frame is 13");

        m = Close();
        UntilContact(ref m, 0, Key.J);
        Check(m.P1.Eye == 28 && m.P1.EyeGuard == 60 && m.P1.EyeTime == 300, "one eye hit payment");
        UntilContact(ref m, 0, Key.J);
        Check(m.P1.Eye == 28 && m.P1.EyeGuard < 60 && m.P1.EyeGuard > 0 &&
            m.P1.EyeTime - m.P1.EyeGuard == 240, "a chain shares one eye penalty window");
        Ticks(ref m, m.Stop + m.P1.EyeTime - 1);
        Check(m.P1.Eye == 28 && m.P1.EyeGuard == 0, "eye recovery waits five active seconds");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Eye == 30 && !m.P1.EyeHot, "eye recovery capped");
        m = Close();
        UntilContact(ref m, Key.Guard, Key.J);
        Check(m.P1.Eye == 30 && m.P1.EyeGuard == 0, "blocking cannot spend the eye");

        // An impact on the first frame consumes the last six layers. This very dodge
        // must still have full invulnerability and grant Rabbit despite the overheat.
        m = Close();
        m.P1.X = Fight.Left;
        m.P2.X = Fight.Left + 220;
        m.P1.Eye = 6; m.P1.EyeTime = 72;
        Ticks(ref m, 6, 0, Key.J);
        var fx = Fight.Step(ref m, Key.Dodge, 0);
        Check(fx.PerfectDodges == 1 && m.P1.Eye == 0 && m.P1.EyeHot && m.P1.EyeTime == 300 &&
            m.P1.RabbitTime > 0 && m.P1.Dodging, "last use primes Rabbit and starts overheat");
        var rabbit = m;
        Ticks(ref rabbit, rabbit.Stop + 13);
        Check(rabbit.P1.Dodging, "last use preserves full invulnerability");
        Fight.Step(ref rabbit, Key.J, 0);
        Check(rabbit.P1.Skill == Skill.Hare, "last use can still begin Rabbit");
        Ticks(ref m, m.Stop + 300);
        Check(m.P1.Eye == 10 && m.P1.EyeHot, "overheat recovery first step");
        Ticks(ref m, 599);
        Check(m.P1.Eye == 20 && m.P1.EyeHot, "no benefits before full recovery");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Eye == 30 && !m.P1.EyeHot, "overheat clears at full eye");

        m = Close();
        m.P1.X = Fight.Left; m.P2.X = Fight.Left + 220;
        m.P1.EyeHot = true; m.P1.Eye = 10; m.P1.EyeTime = 200;
        Fight.Step(ref m, Key.Dodge, Key.J);
        Check(!m.P1.Dodging && m.P1.Stamina == 80, "overheat uses normal dodge");
        Ticks(ref m, 6);
        Check(m.P1.Perfect && m.P1.RabbitTime == 0 && m.P1.Eye == 10, "normal perfect dodge without Rabbit");
        Ticks(ref m, m.Stop + 5);
        Check(!m.P1.Dodging, "normal invulnerability ends after frame 10");
    }

    static void AcceleratorRounds()
    {
        var m = Close();
        var before = m;
        Fight.Step(ref m, Key.Special | Key.J, 0);
        Check(m.P1.Boosted && m.P1.Ammo == 4 && m.P1.Move.Wind == 4 && m.P1.Move.Multiplier == 3623 &&
            m.P1.Length == 19, "ordinary W strike");
        Fight.Step(ref before, Key.Special | Key.J, 0);
        Check(m.Equals(before), "adjusted move survives deterministic replay");
        Fight.Step(ref m, 0, 0);
        Fight.Step(ref m, Key.Special, 0);
        Check(m.P1.Ammo == 4 && m.P1.Move.Wind == 4, "no double boost");
        m = Close();
        Fight.Step(ref m, Key.K, 0);
        Check(m.P1.Ammo == 5 && !m.P1.Boosted, "unmodified gun strike costs no ammo");
        Fight.Step(ref m, Key.Special, 0);
        Check(m.P1.Ammo == 4 && m.P1.Boosted && m.P1.Move.Wind == 8 &&
            m.P1.Move.Multiplier == 5789, "late W in early wind-up");
        Fight.Step(ref m, Key.Dodge, 0);
        Check(m.P1.Mode == Motion.Evade && m.P1.Ammo == 4 && !m.P1.Boosted,
            "committed charge is not refunded on cancellation");
        m = Close();
        Ticks(ref m, 8, Key.K);
        Fight.Step(ref m, Key.Special, 0);
        Check(m.P1.Ammo == 5 && !m.P1.Boosted, "cannot boost after the lunge starts");

        m = Match.New();
        m.P1.Ammo = 1;
        Ticks(ref m, 60, Key.Guard);
        Check(m.P1.Ammo == 1 && m.P1.ResupplyTicks == 0, "guard is not resupply");
        int start = m.P1.X;
        Ticks(ref m, 15, Key.Right | Key.Special);
        Check(m.P1.X - start == 185 && !m.P1.Running && m.P1.ResupplyTicks == 15, "slow walk during reload");
        var leading = m;
        Fight.Step(ref leading, Key.J | Key.Special, 0);
        Check(!leading.P1.Boosted && leading.P1.ResupplyTicks == 0, "interrupted reload does not consume a round");
        Ticks(ref m, 15, Key.Left | Key.Special);
        Check(m.P1.Ammo == 5 && m.P1.ResupplyTicks == 0, "reload survives changing directions");
        Fight.Step(ref m, Key.Special | Key.J, 0);
        Check(!m.P1.Boosted && m.P1.Ammo == 5, "holding W after reload must not spend a round");
        m = Close();
        m.P1.Ammo = 1;
        Ticks(ref m, 2, Key.Special);
        Fight.Step(ref m, Key.Special | Key.L, 0);
        Check(m.P1.Boosted && m.P1.Ammo == 0 && m.P1.ResupplyTicks == 0, "W may lead the attack slightly");

        foreach (int count in new[] { 2, 3, 5 })
        {
            m = Close();
            m.P1.Future = count; m.P1.AdvantageTime = 200;
            UntilContact(ref m, Key.K, 0);
            Check(m.P1.Move.Wind == (count == 5 ? 9 : count == 3 ? 10 : 11) && m.P1.Speed == 3 + count,
                "future affects speed and the opening wind-up");
            UntilContact(ref m, Key.K, 0);
            Check(m.P1.Move.Wind == 10 && m.P1.Ammo == 5, "future does not shorten a pursuit");
        }
        m = Close();
        m.P1.Power = Fight.MaxPower;
        m.P1.Future = 5; m.P1.AdvantageTime = 300;
        Fight.Step(ref m, Key.Left | Key.J, 0);
        Check(m.P1.Move.Wind == 18, "future does not shorten a super");
        UntilContact(ref m, 0, 0);
        for (int i = 1; i <= 4; i++)
        {
            Fight.Step(ref m, 0, 0);
            var fx = UntilContact(ref m, i == 4 ? Key.J | Key.Special : Key.J, 0);
            if (i == 3) Check(m.P2.HotTremor && m.P2.Tremor == 8, "impale primes eight hot stacks");
            if (i == 4)
                Check(fx.HotBurst && fx.Bursts == 3 && fx.BurstLoad == 30 && !m.P2.HotTremor &&
                    m.P2.Tremor == 7 && m.P1.Move.Wind == 21 && m.P1.Move.Multiplier == 92941 &&
                    m.P1.Ammo == 4, "execute single round, capped boost and grouped hot burst");
        }
    }

    static void BloodAndHeat()
    {
        var m = Close(true);
        m.P1.Transformed = true;
        Check(m.P1.Speed == 5 && m.P1.AttackLevel == 98 && m.P1.DefenseLevel == 94,
            "transformation adds speed and levels to heart");
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Bleed == 1 && m.P2.Burn == 0 && m.P1.Power == 4 && m.P1.Shield == 555,
            "transformed direct strike, double meter and blood fee");
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.K, 0);
        Check(m.P2.Blind == 3 && m.P2.Bleed == 0 && m.P2.BleedTime == 300, "needles upgrade all three stacks");
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.K, 0);
        Check(m.P2.Blind == 5 && m.P2.Bleed == 0 && m.P2.BleedTime == 300 && m.P1.Shield == 555,
            "follow-up merges into blind blood and refreshes it");
        int hp = m.P2.Hp;
        Ticks(ref m, m.Stop + 80, 0, Key.Right);
        Check(m.P2.Hp == hp, "launch and movement do not trigger blood");
        Ticks(ref m, m.P2.BleedTime - 1);
        Check(m.P2.Blind == 5, "blind stacks persist until expiry");
        Fight.Step(ref m, 0, 0);
        Check(m.P2.Blind == 0 && m.P2.Bleed == 0, "blind expires without restoring ordinary bleed");

        m = Match.New();
        m.P1.Bleed = 3; m.P1.BleedTime = 300;
        Ticks(ref m, 6, Key.J);
        Check(m.P1.Hp == 3000, "bleed waits through wind-up");
        Fight.Step(ref m, 0, 0);
        Ticks(ref m, 25);
        Check(m.P1.Hp == 2994 && m.P1.Bleed == 3, "one ordinary pulse per swing even on miss");
        Fight.Step(ref m, Key.K, 0);
        Fight.Step(ref m, Key.Dodge, 0);
        Ticks(ref m, 28);
        Check(m.P1.Hp == 2994, "a cancelled wind-up is not a swing");

        m = Close();
        m.P1.Blind = 5; m.P1.BleedTime = 300;
        UntilContact(ref m, Key.J, Key.Guard);
        Check(m.P1.Hp == 2985 && m.P1.Shield == 0 && m.P1.Power == 0, "blind trigger on block without meter");
        m = Close();
        m.P1.Hp = m.P2.Hp = 2;
        m.P1.Bleed = m.P2.Bleed = 1; m.P1.BleedTime = m.P2.BleedTime = 100;
        Ticks(ref m, 7, Key.J, Key.J);
        Check(m.P1.Hp == 0 && m.P2.Hp == 0 && m.Knockout && m.P1.Power == 0 && m.P2.Power == 0,
            "both lethal bleed triggers resolve before either strike");
        m = Close(true);
        m.P1.Transformed = true;
        m.P1.Blind = 5; m.P1.BleedTime = 300;
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Hp == 3000 && m.P1.Blind == 5 && m.P1.Shield == 555, "baptism ignores bleed, not the fee");
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.J, 0);
        hp = m.P2.Hp;
        Fight.Step(ref m, 0, 0);
        var fx = UntilContact(ref m, Key.J, 0);
        int direct = Fight.Damage(m.P1, m.P2, m.P1.Move, 80, 110);
        Check(m.P2.Bleed == 3 && hp - m.P2.Hp == direct + fx.HeatDamage + 6,
            "blood moon triggers one extra bleed on updated stacks");

        m = Close();
        UntilContact(ref m, Key.L, 0);
        UntilContact(ref m, Key.L, 0);
        int shield = m.P2.Shield;
        fx = UntilContact(ref m, Key.L, 0);
        var preBurst = m.P1;
        preBurst.OffenseUp = default;
        direct = Fight.Damage(preBurst, m.P2, m.P1.Move, 80);
        Check(fx.HotBurst && fx.Bursts == 2 && fx.BurstLoad == 8 && shield - m.P2.Shield == direct + 24 &&
            m.P2.Hp == m.P2.MaxHp && !m.P2.HotTremor, "deer hot damage absorbed before HP");
    }
}
