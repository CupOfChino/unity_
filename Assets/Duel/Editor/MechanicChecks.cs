using System;
using Duel.Core;

public static partial class CombatChecks
{
    static void LinkFeedback()
    {
        var m = Close();
        UntilContact(ref m, Key.L, 0);
        Fight.Step(ref m, 0, 0);
        var fork = m;
        Check(Fight.Step(ref m, Key.K, 0).Link1 == Skill.Sever, "single tap during hit-stop");
        var replay = m;
        var fx = Fight.Step(ref m, Key.K | Key.L, 0);
        Check(fx.Link1 == Skill.Thrust && fx.Link2 == Skill.None &&
            Fight.QueuedLink(m.P1, m.P2) == Skill.Thrust, "second key replaces the provisional route");
        Check(Fight.Step(ref replay, Key.K | Key.L, 0).Equals(fx) && replay.Equals(m), "restore input and cue");
        for (int ticks = m.Stop + 4; ticks > 0; --ticks)
            Check(Fight.Step(ref m, 0, 0).Link1 == Skill.None, "no echo on release or execution");
        Check(m.P1.Skill == Skill.Thrust && m.P1.Chasing, "cue matches the committed branch");
        UntilContact(ref m, 0, 0);
        Check(Fight.Step(ref m, Key.J, 0).Link1 == Skill.None, "wrong manual button");
        Check(Fight.Step(ref m, Key.L, 0).Link1 == Skill.Volley, "next manual beat");

        m = fork;
        m.P1.Stamina = 9;
        Check(Fight.Step(ref m, Key.K | Key.L, 0).Link1 == Skill.None, "unaffordable switch");
        m = fork;
        m.P1.Stamina = 0;
        Check(Fight.Step(ref m, Key.L, 0).Link1 == Skill.Return, "free same-key tap");
        m = fork;
        Ticks(ref m, m.Stop + 9);
        var late = m;
        Check(Fight.Step(ref m, Key.K | Key.L, 0).Link1 == Skill.Thrust &&
            m.P1.Skill == Skill.Thrust && m.P1.Buffer == Key.None, "direct input on last legal frame");
        Fight.Step(ref late, 0, 0);
        Check(Fight.Step(ref late, Key.K | Key.L, 0).Link1 == Skill.None, "expired link window");

        m = Close();
        UntilContact(ref m, Key.K, 0);
        for (int ticks = m.Stop + 4; ticks > 0; --ticks)
            Check(Fight.Step(ref m, Key.K, 0).Link1 == Skill.None, "automatic hold is not a fresh input");
        Check(m.P1.Skill == Skill.Pierce, "automatic pursuit unchanged");
        UntilContact(ref m, 0, 0);
        Check(Fight.Step(ref m, Key.J, 0).Link1 == Skill.None, "no link from ender");
        m = Close();
        Ticks(ref m, 5, Key.J);
        Check(Fight.Step(ref m, Key.K, 0).Link1 == Skill.None, "a buffer alone cannot confirm");
        fx = Fight.Step(ref m, 0, 0);
        Check(fx.Kind == Contact.Hit && fx.Link1 == Skill.Point, "early tap lights on hit");
        UnconfirmedLinks();
        m = ThreeHits(false);
        Check(Fight.Step(ref m, Key.L, Key.Guard).Link1 == Skill.None && m.P2.EscapeQueued,
            "fresh escape preempts a buffered continuation");
        m = Close();
        m.P2.Transformed = true;
        UntilContact(ref m, 0, Key.J);
        fx = Fight.Step(ref m, 0, Key.K);
        Check(fx.Link1 == Skill.None && fx.Link2 == Skill.BloodNeedles, "form-specific alternate on P2");
        m = Close();
        m.P1.Power = 100;
        UntilContact(ref m, Key.Left | Key.J, 0);
        Fight.Step(ref m, 0, 0);
        Check(Fight.Step(ref m, Key.J, 0).Link1 == Skill.Turn, "fresh super tap");
    }

    // DULL permits a manually chosen beat after a miss, guard or clash. Only
    // a confirmed hit can pull the attacker along or pay hit rewards.
    static void UnconfirmedLinks()
    {
        static Match Setup(Role role,bool legacy)
        {
            var m=Match.New(role,Role.Val,seed:1,legacyDimension:legacy);
            m.P1.X=1600; m.P2.X=1820;
            return m;
        }

        static bool Second(in Fighter f,Skill next) =>
            f.Attacking && f.Skill==next && (!f.IsRien || f.R.Pos==1);

        static void NoHitBonus(in Fighter f,int energy,int score,string label,bool counter=false)
        {
            Check(!f.Confirm && !f.Chasing && f.Lunging==counter && f.Combo==0 &&
                f.EnergyUnits==energy && f.Style.Points==score,"unconfirmed beat has no chase or rewards "+label);
        }

        foreach(bool legacy in new[]{true,false})
        foreach(var role in new[]{Role.Val,Role.Verg,Role.Rien})
        {
            Skill next=role==Role.Val?Skill.Rise:role==Role.Verg?Skill.Reverse:Skill.Cut;
            foreach(bool guarded in new[]{false,true})
            {
                var m=Setup(role,legacy);
                string label=role+"/"+(guarded?"block":"whiff")+(legacy?"/DULK":"/DULL");
                if(guarded)
                {
                    Check(UntilContact(ref m,Key.J,Key.Guard).Kind==Contact.Block,"ordinary guard "+label);
                    Fight.Step(ref m,0,0); // release during block stop
                }
                else
                {
                    m.P2.X=3500;
                    Fight.Step(ref m,Key.J,0);
                    Ticks(ref m,m.P1.Move.Wind+3);
                    Check(m.P2.Hp==m.P2.MaxHp && !m.P1.Confirm,"opening misses "+label);
                }
                var fx=Fight.Step(ref m,Key.J,0);
                if(legacy) Check(fx.Link1==Skill.None,"old rules have no unconfirmed cue "+label);
                for(int wait=m.Stop+7;wait>0 && !Second(m.P1,next);wait--) Fight.Step(ref m,0,0);
                Check(Second(m.P1,next)==!legacy,"manual second beat "+label);
                if(legacy)continue;
                NoHitBonus(m.P1,0,0,label);
                if(!guarded)
                {
                    Ticks(ref m,m.P1.Move.Wind+1);
                    Check(m.P2.Hp==m.P2.MaxHp && m.P2.X==3500 && !m.P1.Confirm,
                        "miss cannot drag a distant target "+label);
                }
            }

            var parry=Setup(role,legacy);
            Fight.Step(ref parry,Key.J,0);
            Ticks(ref parry,parry.P1.Move.Wind-3);
            Check(UntilContact(ref parry,0,Key.Guard).Kind==Contact.Parry,"perfect guard "+role);
            Fight.Step(ref parry,0,0);
            Check(Fight.Step(ref parry,Key.J,0).Link1==Skill.None,"parry denies continuation "+role);
            for(int n=parry.Stop+parry.P1.Length+2;n>0;n--)
            {
                Fight.Step(ref parry,0,0);
                Check(!Second(parry.P1,next),"parry discarded the buffered link "+role);
            }
        }

        // Align actual active frames. DULK used Force and always rebounded.
        // DULL ties only on equal interrupt levels, even with different Force.
        foreach(bool legacy in new[]{true,false})
        foreach(var (role,key,other,next,frames) in new[]{
            (Role.Val,Key.K,Key.J,Skill.Pierce,4),
            (Role.Verg,Key.J,Key.J,Skill.Reverse,8),
            (Role.Val,Key.J,Key.J,Skill.Rise,8),
            (Role.Val,Key.J,Key.K,Skill.Rise,16),
            (Role.Rien,Key.J,Key.K,Skill.Cut,4)})
        {
            var m=Setup(role,legacy);
            var probe=m;
            Fight.Step(ref probe,key,other);
            int delay=probe.P1.Move.Wind-probe.P2.Move.Wind;
            Ticks(ref m,Math.Abs(delay),delay>0?key:0,delay<0?other:0);
            var e=UntilContact(ref m,key,other);
            string label=role+"/"+key+"/"+other+(legacy?"/DULK":"/DULL");
            int level=Fight.InterruptLevel(probe.P1)-Fight.InterruptLevel(probe.P2);
            if(!legacy && level!=0)
            {
                var high=level>0?m.P1:m.P2;
                var low=level>0?m.P2:m.P1;
                Check(e.Kind==Contact.Hit && e.WonClash && e.Source==Math.Sign(level) &&
                    high.Confirm && high.Combo==1 && low.Stunned && !low.ReboundReady && e.HpDamage>0,
                    "higher interrupt level hits through clashing blades "+label);
                continue;
            }
            int recoil=m.P1.Length;
            Check(e.Kind==Contact.Clash && !e.WonClash && m.Stop==7 && m.P1.Mode==Motion.Recoil &&
                recoil==(legacy?frames:8),"clash recoil "+label);
            int energy=m.P1.EnergyUnits,score=m.P1.Style.Points;
            Fight.Step(ref m,0,0);
            Fight.Step(ref m,key,0);
            Ticks(ref m,m.Stop);
            Check(m.P1.Mode==Motion.Recoil && m.P1.Age==0,"clash stop does not consume recovery "+label);
            Ticks(ref m,recoil-1);
            Check(m.P1.Mode==Motion.Recoil && m.P1.Age==recoil-1,"clash cannot skip recoil "+label);
            Fight.Step(ref m,0,0);
            Check(Second(m.P1,next)==!legacy,"clash buffer survives recovery "+label);
            if(!legacy)NoHitBonus(m.P1,energy,score,label,true);
        }
    }

    static void EnergyStocks()
    {
        Check(Fight.MaxEnergy == 3 && Fight.EscapeCost == 1, "three stocks and one-stock escape");
        var window = ThreeHits(false);
        var m = window;
        m.P2.Power = 100;
        Check(m.P2.Charged && m.P2.EnergyCount == 3 && m.P2.EnergyRemainder == 0, "legacy full-meter seed");
        // Reuse the same real third-hit window, advancing the cooldown between
        // attempts. No additional charge is earned by the defending fighter.
        for (int left = 2; left >= 0; --left)
        {
            Check(UntilContact(ref m, Key.L, Key.Guard).Kind == Contact.Escape &&
                m.P2.EnergyCount == left && m.P2.EnergyRemainder == 0 && !m.P2.Charged,
                "three exact escapes without rounding drift");
            Ticks(ref m, m.Stop + m.P2.EscapeCooldown);
            int energy = m.P2.EnergyUnits;
            m = window;
            m.P2.EnergyUnits = energy;
        }
        Check(!m.P2.CanEscape(m.P1), "no fourth escape");
        m.P2.Power = 50;
        Check(UntilContact(ref m, Key.L, Key.Guard).Kind == Contact.Escape &&
            m.P2.EnergyCount == 0 && m.P2.EnergyRemainder == Fight.EnergyUnit / 2,
            "escape preserves half a stock");

        // At 3000 HP a loss of 1 HP grants exactly 5 of 30000 energy units.
        // Rounding to a hundredth percent first would miss the threshold.
        m = Close();
        m.P2.EnergyUnits = Fight.EnergyUnit - 5;
        m.P2.Shield = Fight.Damage(m.P1, m.P2, m.P1.Kit.GetMove(Skill.Cut)) - 1;
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.EscapeReady && m.P2.EnergyCount == 1 && m.P2.EnergyRemainder == 0,
            "fractional hurt credit reaches a complete stock");

        foreach (bool guide in new[] { false, true })
        {
            m = Close(guide);
            m.P1.EnergyUnits = Fight.EnergyCapacity - 1;
            Fight.Step(ref m, Key.Left | Key.J, 0);
            Check(!m.P1.IsSuper && m.Intro == 0 && m.P1.EnergyCount == 2 &&
                m.P1.EnergyRemainder == Fight.EnergyUnit - 1, "one unit short keeps the ordinary attack free");
        }
    }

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
        Check(m.P1.Boosted && m.P1.Ammo == 4 && m.P1.Move.Wind == 4 && m.P1.Move.Multiplier == 4294 &&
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
            m.P1.Move.Multiplier == 7824, "late W in early wind-up");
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
        Ticks(ref m, 26, Key.Left | Key.Special);
        Check(m.P1.Ammo == 1 && m.P1.ResupplyTicks == 41, "no partial ammunition before tick 42");
        var guard = m;
        Fight.Step(ref guard, Key.Special | Key.Guard, 0);
        Check(guard.P1.ResupplyTicks == 0 && guard.P1.Ammo == 1, "guard cancels the final reload tick");
        Fight.Step(ref m, Key.Left | Key.Special, 0);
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
                Check(fx.HotBurst && fx.Bursts == 3 && fx.BurstLoad == 30 && fx.HotDamagePerBurst == 30 && m.P2.HotTremor &&
                    m.P2.Tremor == 7 && m.P1.Move.Wind == 21 && m.P1.Move.Multiplier == 93941 &&
                    m.P1.Ammo == 4 && m.P2.Length == 21, "boosted execute keeps super stun and grouped hot burst");
        }
    }

    static void BoostedFinish()
    {
        var m = Close();
        UntilContact(ref m, Key.L, 0);
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.Special | Key.K | Key.L, 0);
        Check(m.P1.Skill == Skill.Thrust && m.P1.Move.Multiplier == 6882, "firearm thrust adds 30 points");
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.Special | Key.L, 0);
        Check(m.P1.Skill == Skill.Volley && m.P1.Move.Multiplier == 6706 && m.P2.Length == 33,
            "volley does not extend the manual continuation");
        Fight.Step(ref m, 0, 0);
        var plain = m;
        UntilContact(ref plain, Key.L, 0);
        UntilContact(ref m, Key.Special | Key.L, 0);
        Check(m.P1.Skill == Skill.Elephant && m.P1.Move.Multiplier == 9353 &&
            m.P2.Length == 24 && plain.P2.Length == 21 && m.Stop == 11 && plain.Stop == m.Stop,
            "boosted final slash adds three ticks of hit-stun only");
        Ticks(ref m, m.Stop + 22);
        Check(m.P1.Free && m.P2.Stunned && m.P2.Length - m.P2.Age == 2, "two-tick initiative on boosted finish");

        m = Close();
        UntilContact(ref m, Key.K, 0);
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.K | Key.Special, 0);
        Check(m.P1.Skill == Skill.Pierce && m.P1.Move.Multiplier == 10353 && m.P2.Length == 24,
            "pierce after point gets the firearm bonus and ender stun");

        // Delay until the continuation window expires. A new attack must be blockable.
        m = Close();
        UntilContact(ref m, Key.Special | Key.J, 0);
        Check(m.P2.Length == 24 && m.P1.LinkEnd == m.P1.Move.Wind + 10, "no extra stun or link window on jab");
        Ticks(ref m, m.Stop + 12, 0, Key.Guard);
        Check(UntilContact(ref m, Key.Special | Key.L, Key.Guard).Kind == Contact.Block &&
            !m.P1.Chasing && m.P1.Boosted, "defend against a fresh boosted opener");
    }

    // Start immediately after L, L, L leaves two hot stacks. Chase and fire
    // K, J+K, K using only combat inputs. None of those three moves recolors.
    static void PersistentTremor(Match m)
    {
        var decay = m;
        Ticks(ref decay, decay.Stop + decay.P2.TremorTime);
        Check(decay.P2.HotTremor && decay.P2.Tremor == 1 && decay.P2.TremorTime == PlatformEffects.Duration,
            "natural decay preserves hot tremor while any stacks remain");
        Ticks(ref decay, PlatformEffects.Duration);
        Check(!decay.P2.HotTremor && decay.P2.Tremor == 0 && decay.P2.TremorTime == 0,
            "natural decay clears color on the last stack");

        ApproachAfterBurst(ref m);
        var plain = m;
        plain.P2.HotTremor = false;
        var point = UntilContact(ref m, Key.K, 0);
        UntilContact(ref plain, Key.K, 0);
        Check(point.Move1 == Skill.Point && !point.HotBurst && point.Bursts == 0 &&
            m.P2.Hp == plain.P2.Hp && m.P2.Tremor == 3 && m.P2.HotTremor,
            "first uncolored stacking hit gains no hot damage");
        Fight.Step(ref m, 0, 0);
        Fight.Step(ref plain, 0, 0);
        var twin = UntilContact(ref m, Key.J | Key.K, 0);
        UntilContact(ref plain, Key.J | Key.K, 0);
        Check(twin.Move1 == Skill.Twin && !twin.HotBurst && twin.Bursts == 0 &&
            m.P2.Hp == plain.P2.Hp && m.P2.Tremor == 4 && m.P2.HotTremor,
            "second stacking hit joins the hot pool without extra damage");
        Fight.Step(ref m, 0, 0);
        int hp = m.P2.Hp;
        int direct = Fight.Damage(m.P1, m.P2, m.P1.Kit.GetMove(Skill.Bullet), 80, 110);
        var last = m;
        var bullet = UntilContact(ref m, Key.K, 0);
        Fight.Step(ref plain, 0, 0);
        var cold = UntilContact(ref plain, Key.K, 0);
        Check(cold.Move1 == Skill.Bullet && cold.Bursts == 1 && cold.BurstLoad == 4 &&
            cold.HotDamagePerBurst == 0 && hp - plain.P2.Hp == direct,
            "ordinary burst only displays stagger gain");
        Check(bullet.Move1 == Skill.Bullet && bullet.HotDamagePerBurst == 12 && bullet.BurstLoad == 4 &&
            m.P2.Tremor == 3 && m.P2.HotTremor && hp - m.P2.Hp == direct + 12,
            "bullet inherits hot damage and leaves the remaining stacks hot");

        // Isolate the one-stack boundary without changing the attack.
        last.P2.Tremor = 1;
        var final = UntilContact(ref last, Key.K, 0);
        Check(final.HotDamagePerBurst == 3 && hp - last.P2.Hp == direct + 3 &&
            last.P2.Tremor == 0 && last.P2.TremorTime == 0 && !last.P2.HotTremor,
            "last hot stack deals damage then clears color");
        ApproachAfterBurst(ref last);
        UntilContact(ref last, Key.J, 0);
        Check(last.P2.Tremor == 1 && !last.P2.HotTremor && last.P2.TremorTime == PlatformEffects.Duration,
            "fresh tremor after depletion starts uncolored");
    }

    static void ApproachAfterBurst(ref Match m)
    {
        Ticks(ref m, m.Stop + 40);
        for (int i = 0; i < 80 && Math.Abs(m.P1.X - m.P2.X) > 245; i++)
            Fight.Step(ref m, m.P1.X < m.P2.X ? Key.Right : Key.Left, 0);
        Fight.Step(ref m, 0, 0);
    }

    static void ExecutionArmor()
    {
        Match Opener(bool boost=false, bool legacy=false, bool modern=false)
        {
            var m=Match.New(Role.Val,Role.Verg,legacyRules:legacy,legacyFinales:!modern);
            m.P1.X=680; m.P2.X=900; m.P1.Power=Fight.MaxPower;
            Fight.Step(ref m,Key.Left|Key.J|(boost?Key.Special:0),0);
            Check(m.Intro==42 && m.P1.OpeningArmor==(modern?m.P1.Move.Wind:0) && m.P1.Power==0,"activation armor");
            Ticks(ref m,42);
            Check(m.Intro==0 && m.P1.OpeningArmor==(modern?m.P1.Move.Wind:0) && m.P1.Age==0,"pose does not spend armor");
            return m;
        }

        // A simultaneous W and a W during the wind-up both keep their original speedup.
        for(int mode=0;mode<3;mode++)
        {
            var m=Opener(mode==1);
            int strike=mode==0?18:mode==1?16:17;
            for(int tick=1;tick<=strike;tick++)
            {
                var fx=Fight.Step(ref m,mode==2 && tick==8?Key.Special:0,0);
                Check(m.P1.OpeningArmor==Math.Max(0,13-tick),"12 ticks regardless of W "+mode+"/"+tick);
                Check(tick==strike?fx.Kind==Contact.Hit:fx.Kind==Contact.None,"actual opening contact");
            }
            Check(m.P1.Ammo==(mode==0?5:4) && m.P1.Boosted==(mode!=0),"opening ammo and boost");
        }
        for(int mode=0;mode<3;mode++)
        {
            var m=Opener(mode==1,modern:true);
            int strike=mode==0?18:mode==1?16:17;
            for(int tick=1;tick<=strike;tick++)
            {
                var fx=Fight.Step(ref m,mode==2 && tick==8?Key.Special:0,0);
                Check(m.P1.OpeningArmor==m.P1.Move.Wind-m.P1.Age,"armor follows actual wind-up");
                Check(tick==strike ? fx.Kind==Contact.Hit && m.P1.OpeningArmor==0 :
                    Fight.ResistanceLevel(m.P1,m.P2)==100,"protected until first swing "+mode+"/"+tick);
            }
        }
        SuperDefense();
        SuperClashDamage();
        var first=Opener();
        var jab=Close();
        Ticks(ref jab,6,0,Key.J);
        first.P2=jab.P2;
        var activation=jab;
        activation.P1.Power=Fight.MaxPower;
        var early=Fight.Step(ref activation,Key.Left|Key.J,0);
        Check(early.Armored && activation.P1.IsSuper && activation.Intro==42 && activation.P1.Hp<activation.P1.MaxHp,"activation tick pays damage but keeps the opener");
        var lethal=first;
        lethal.P1.Hp=1;
        Check(!Fight.Step(ref lethal,0,0).Armored && lethal.Knockout && !lethal.P1.IsSuper,"lethal armor hit");
        var rear=first;
        rear.P1.Face=-1;
        Check(Fight.Step(ref rear,0,0).Armored && rear.P1.Face==-1,"armor preserves facing");
        var hit=Fight.Step(ref first,0,0);
        Check(Fight.ResistanceLevel(first.P1,first.P2)==100,"opening super armor level");
        Check(hit.Armored && hit.HeatDamage>0 && first.P1.Hp<first.P1.MaxHp && first.P1.Load>0 &&
            first.P1.OpeningArmor==12 && !first.P1.Drift.Moving && !first.P1.CanBeChained &&
            first.P2.Confirm && !first.P1.ArmorSpent,"armor pays damage and keeps startup");
        Ticks(ref first,first.Stop);
        Check(first.P1.OpeningArmor==12 && first.P1.Age==1,"hit stop freezes armor");
        first.P2=jab.P2;
        Check(Fight.Step(ref first,0,0).Armored && first.P1.OpeningArmor==11,"persistent during window");
        Ticks(ref first,first.Stop);
        var answer=UntilContact(ref first,0,0);
        Check(answer.Source==1 && first.P1.Confirm && first.P1.Skill==Skill.Sentence,"strike after bracing");

        foreach(bool boost in new[]{false,true})
        {
            var m=Opener(boost);
            Ticks(ref m,5);
            var hit12=UntilContact(ref m,0,Key.J);
            Check(hit12.Armored && m.P1.Age==12 && m.P1.OpeningArmor==1,"last protected tick");
            m=Opener(boost);
            Ticks(ref m,6);
            var hit13=UntilContact(ref m,0,Key.J);
            // DUL8 preserved a three-tick pre-swing clash window.
            Check(!hit13.Armored && m.P1.OpeningArmor==0 && !m.P1.IsSuper &&
                (boost ? hit13.Kind==Contact.Clash : m.P1.Stunned && m.P1.Power==0),"tick 13 open");
        }
        var heavy=Opener();
        Check(UntilContact(ref heavy,0,Key.K).Armored && heavy.P1.Age==12,"heavy at boundary");
        var clash=Opener();
        Ticks(ref clash,8);
        Check(UntilContact(ref clash,0,Key.J).Kind==Contact.Clash && !clash.P1.IsSuper,"DUL8 late clash still works");
        var old=Opener(legacy:true);
        Check(!UntilContact(ref old,0,Key.J).Armored && old.P1.Stunned,"DUL2 opener still interrupted");
    }

    static void SuperDefense()
    {
        foreach(var role in new[]{Role.Val,Role.Verg,Role.Rien})
        foreach(int face in new[]{1,-1})
        for(byte arena=0;arena<=3;arena++)
        for(int floor=0;floor<Math.Max(1,2*Fight.PlatformsFor(arena).Count);floor++)
        {
            var m=Match.New(role,Role.Val,seed:3);
            m.Arena=arena;
            m.P1.Power=Fight.MaxPower;
            m.P1.Transformed=role==Role.Verg;
            if(role==Role.Rien) m.P1.R.Mask=511;
            m.P1.Face=face; m.P2.Face=-face;
            m.P1.X=face>0?Fight.Left:Fight.Right;
            m.P2.X=face>0?Fight.Right:Fight.Left;
            if(arena!=0)
            {
                var p=Fight.PlatformsFor(arena)[floor/2];
                ref var high=ref (floor%2==0 ? ref m.P2 : ref m.P1);
                high.OnPlatform=true; high.Y=p.Height;
                high.X=(p.Left+p.Right)/2;
            }
            var key=role==Role.Rien?Key.Finale:(face>0?Key.Left:Key.Right)|Key.J;
            Fight.Step(ref m,key,0);
            Ticks(ref m,m.Intro);
            Check(UntilContact(ref m,0,0).Kind==Contact.Hit && m.P1.ManualStep==1,
                "first strike closes distance "+role+"/"+face+"/"+arena+"/"+floor);
        }
        // Holding U pays five separate times. A well-timed forward dodge still gets behind.
        foreach(var role in new[]{Role.Val,Role.Verg,Role.Rien})
        foreach(bool evade in new[]{false,true})
        {
            var m=Match.New(role,Role.Val,seed:3);
            m.P1.Power=Fight.MaxPower;
            m.P1.Transformed=role==Role.Verg;
            m.P1.X=Fight.Left; m.P2.X=Fight.Right;
            if(role==Role.Rien) m.P1.R.Mask=511;
            Fight.Step(ref m,role==Role.Rien?Key.Finale:Key.Left|Key.J,0);
            int blocks=0;
            for(int i=0;i<1200 && m.P1.IsSuper && (!evade || m.P1.ManualStep==1);i++)
            {
                var a=m.P1;
                Key input=!a.IsRien && a.DefendedLink && m.Stop==3 ? Key.J : 0;
                Key answer=!evade ? Key.Guard : m.Intro==0 && a.Move.Wind-a.Age==3 ? Key.Left|Key.Dodge : 0;
                var e=Fight.Step(ref m,input,answer);
                if(e.Kind==Contact.None)continue;
                Check(e.Kind==Contact.Block && e.GuardDelta==-Fight.GuardCost && e.HpDamage>0 &&
                    !m.P1.Confirm && m.P1.ManualStep==++blocks,"each guarded beat pays separately "+role);
            }
            if(evade) Check(m.P2.Hp==m.P2.MaxHp && blocks==0,"dodge still beats a rush "+role);
            else Check(blocks==(role==Role.Rien?9:5) && !m.P2.Stunned && !m.P1.DefendedLink,"full guard "+role);
        }
        foreach(var role in new[]{Role.Val,Role.Verg})
        {
            var duel=Match.New(role,role);
            duel.P1.Transformed=duel.P2.Transformed=role==Role.Verg;
            duel.P1.Power=duel.P2.Power=Fight.MaxPower;
            Fight.Step(ref duel,Key.Left|Key.J,Key.Right|Key.J);
            int contacts=0;
            for(int i=0;duel.P1.IsSuper && i<480;i++)
            {
                var input=duel.P1.DefendedLink && duel.Stop==3 ? Key.J : 0;
                var e=Fight.Step(ref duel,input,input);
                if(e.Kind==Contact.None)continue;
                contacts++;
                Check(e.Kind==Contact.Clash && !e.WonClash && duel.P1.ManualStep==contacts &&
                    duel.P2.ManualStep==contacts && duel.P1.Spent && duel.P2.Spent,
                    "one clash per mirrored beat "+role);
            }
            Check(contacts==5 && duel.P1.Hp==duel.P1.MaxHp && duel.P2.Hp==duel.P2.MaxHp,
                "five symmetric clashes "+role);
        }

        foreach(var role in new[]{Role.Val,Role.Verg})
        foreach(var defense in new[]{Contact.Clash,Contact.Parry,Contact.Block})
        {
            // The old jab vs. super clash remains replayable only on DULK
            // and earlier. DULL resolves it as damage in SuperClashDamage.
            var m=Match.New(role,Role.Val,legacyDimension:defense==Contact.Clash);
            m.P1.X=680; m.P2.X=900;
            m.P1.Transformed=role==Role.Verg;
            m.P1.Power=Fight.MaxPower;
            Fight.Step(ref m,Key.Left|Key.J,0);
            Ticks(ref m,m.Intro);
            int wind=m.P1.Move.Wind;
            if(defense==Contact.Clash) Ticks(ref m,wind-7);
            if(defense==Contact.Parry) Ticks(ref m,wind-3);
            var e=UntilContact(ref m,0,defense==Contact.Clash?Key.J:Key.Guard);
            Check(e.Kind==defense && m.P1.IsSuper && m.P1.Spent && m.P1.SuperLink==defense &&
                !m.P1.Confirm && m.P1.Combo==0 && !m.P2.Stunned,"defended beat "+role+"/"+defense);
            Check(defense==Contact.Block ? m.P2.Hp<m.P2.MaxHp && e.GuardDelta==-Fight.GuardCost :
                m.P2.Hp==m.P2.MaxHp,"defense payment "+defense);
            var stop=m;
            for(int i=0;i<55;i++)
                Check(Fight.Step(ref stop,0,0).Kind==Contact.None,"spent blade cannot hit twice");
            Check(!stop.P1.IsSuper,"no free continuation");
            var next=MoveBook.Manual(m.P1.Manual,1);
            Check(Fight.Step(ref m,Key.J,0).Link1==next && Fight.QueuedLink(m.P1,m.P2)==next,"buffer J "+defense);
            for(int i=0;i<25 && m.P1.ManualStep==1;i++) Fight.Step(ref m,0,0);
            Check(m.P1.ManualStep==2 && m.P1.Skill==next && !m.P1.DefendedLink &&
                !m.P1.Chasing && !m.P2.Stunned,"manual restart "+role+"/"+defense);
            if(defense!=Contact.Clash)
                Check(UntilContact(ref m,0,0).Kind==Contact.Hit,"second beat reaches idle defender "+role+"/"+defense);
        }
    }

    static void SuperClashDamage()
    {
        // Use real inputs through the full route. The guard holds the first
        // beats, then drops and times a jab to strike on the tested frame.
        foreach(var role in new[]{Role.Val,Role.Verg})
        foreach(int beat in new[]{1,4,5})
        {
            var m=Match.New(role,Role.Val);
            m.P1.X=Fight.Right-280; m.P2.X=Fight.Right;
            m.P1.Power=Fight.MaxPower;
            m.P1.Transformed=role==Role.Verg;
            Fight.Step(ref m,Key.Left|Key.J,0);
            int count=0;
            string label=role+"/"+beat;
            for(int i=0;i<480 && m.P1.IsSuper && count<beat;i++)
            {
                var a=m.P1;
                Key input=a.DefendedLink && m.Stop==3 ? Key.J : 0;
                bool jab=m.Intro==0 && m.Stop==0 && a.ManualStep==beat && a.Age==a.Move.Wind-7;
                Key answer=count<beat-1 ? Key.Guard : jab ? Key.J : 0;
                int hp=m.P2.Hp;
                int jabLevel=Fight.InterruptLevel(m.P2);
                bool aligned=a.Age+1==a.Move.Wind && m.P2.Attacking && m.P2.Age+1==m.P2.Move.Wind;
                var e=Fight.Step(ref m,input,answer);
                if(e.Kind==Contact.None)continue;
                if(++count<beat)
                {
                    Check(e.Kind==Contact.Block,"guard to reach later beat "+label);
                    continue;
                }
                int level=beat==5 || role==Role.Verg && beat==4 ? 4 : 3;
                Check(aligned && jabLevel==1 && Fight.InterruptLevel(a)==level &&
                    e.Move1==MoveBook.Manual(role==Role.Val?Route.Execution:Route.Funeral,beat-1) &&
                    e.Move2==Skill.Cut,"super and jab share their first active frame "+label);
                Check(e.WonClash && e.Kind==Contact.Hit && e.Source==1 && m.P1.Confirm &&
                    m.P1.Combo==1 && m.P2.Stunned && !m.P2.ReboundReady && e.HpDamage>0 && m.P2.Hp<hp,
                    "super beats jab and actually damages target "+label);
            }
            Check(count==beat,"super clash reached tested beat "+label);
        }
    }

    static void StarterArmor()
    {
        SegmentLevels();
        // Land a six-frame jab on the first protected frame of each starter.
        foreach (var skill in new[] { Skill.Point, Skill.Sweep, Skill.Burn, Skill.BloodHeavy, Skill.BloodDash })
        {
            var m = Close(skill == Skill.Point || skill == Skill.Sweep);
            m.P2.Transformed = skill == Skill.BloodHeavy || skill == Skill.BloodDash;
            var key = skill == Skill.Sweep || skill == Skill.BloodDash ? Key.L : Key.K;
            int lead = (m.P2.Kit.GetMove(skill).Wind + 1) / 2 - 6;
            Ticks(ref m, lead, 0, key);
            Ticks(ref m, 6, Key.J, key);
            int life = m.P2.Hp + m.P2.Shield;
            var spent = m;
            spent.P2.ArmorSpent = true;
            var fx = Fight.Step(ref m, 0, 0);
            var unspent=m.P2;
            unspent.ArmorSpent=false;
            Check(Fight.InterruptLevel(m.P1)==1 && Fight.ResistanceLevel(unspent,m.P1)==unspent.Move.ResistanceCap,
                "starter resistance "+skill);
            Check(fx.Armored && m.P2.ArmorSpent && m.P2.Attacking && m.P2.Skill == skill &&
                m.P2.Hp + m.P2.Shield < life && !m.P2.Drift.Moving, "absorb a front jab without recoil " + skill);
            Check(!Fight.Step(ref spent, 0, 0).Armored && spent.P2.Stunned, "armor only once " + skill);
            var armored = m;
            Check(Fight.Step(ref armored, Key.K, 0).Link1 == Skill.None, "armor cannot confirm a chain " + skill);
            Ticks(ref m, m.Stop + 1, 0, Key.Dodge);
            Check(m.P2.Attacking && m.P2.Skill == skill, "no dodge feint after absorbing a jab " + skill);
        }

        var early = Close();
        Fight.Step(ref early, Key.J, 0);
        Check(!UntilContact(ref early, 0, Key.K).Armored && early.P2.Stunned, "before halfway a jab interrupts");
        var heavy = Close();
        heavy.P2.Transformed = true;
        Check(UntilContact(ref heavy, Key.K, Key.L).Armored && heavy.P2.ArmorSpent, "level 2 blood dash tie");
        var pierce=Close();
        Ticks(ref pierce,4,Key.K);
        Check(!UntilContact(ref pierce,0,Key.K).Armored && pierce.P2.Stunned,"level 2 beats 1 on burn");
        // No pre-swing clash. A live jab meets armor on the final three
        // startup ticks. Old replays still clash on those ticks.
        foreach(bool legacy in new[]{false,true})
        for(int before=1;before<=3;before++)
        {
            var clash=Match.New(Role.Val,Role.Verg,legacyDimension:legacy);
            clash.P1.X=680; clash.P2.X=900;
            Ticks(ref clash,5-before,0,Key.K);
            var contact=UntilContact(ref clash,Key.J,Key.K);
            Check(legacy ? contact.Kind==Contact.Clash && !contact.Armored :
                contact.Kind==Contact.Hit && !contact.WonClash && contact.Armored && clash.P2.Attacking &&
                clash.P2.Move.Wind-clash.P2.Age==before,"jab before live blade "+legacy+"/"+before);
        }
        var rear = Close();
        Ticks(ref rear, 6, Key.J, Key.K);
        rear.P2.Face = 1;
        Check(!Fight.Step(ref rear, 0, 0).Armored && rear.P2.Stunned, "rear jab bypasses armor");
        var lethal = Close();
        lethal.P1.Hp = 1;
        UntilContact(ref lethal, Key.K, Key.J);
        Check(lethal.P1.Hp == 0 && lethal.Knockout, "armor cannot prevent knockout");
    }

    static void SegmentLevels()
    {
        // Use the runtime variants and route step numbers, including non-damaging shifts.
        int fours=0;
        foreach(Skill id in Enum.GetValues(typeof(Skill)))
        {
            if(id==Skill.None)continue;
            var move=MoveBook.Get(id);
            bool valid=move.Active==0 ? move.InterruptLevel==0 :
                move.Ender ? move.InterruptLevel==3 : move.InterruptLevel>=1 && move.InterruptLevel<=2;
            Check(valid && move.ResistanceCap>=0 && move.ResistanceCap<=3,"segment profile "+id);
        }
        foreach(var route in new[]{Route.Execution,Route.Funeral,Route.Furioso})
        {
            var a=Fighter.New(route==Route.Execution?Role.Val:route==Route.Funeral?Role.Verg:Role.Rien,1000,1);
            a.Mode=Motion.Attack;
            a.Manual=route;
            for(int step=1;step<=a.RouteLength;step++)
            {
                a.ManualStep=step;
                a.Skill=MoveBook.Manual(route,step-1);
                if(Fight.InterruptLevel(a)==4)fours++;
            }
        }
        Check(fours==4,"four exceptional beats");
        var m=Close();
        Fight.Step(ref m,Key.K|Key.Special,0);
        m.P1.Age=m.P1.Move.Wind-1;
        Check(m.P1.Boosted && m.P1.Move.Wind==8 && Fight.InterruptLevel(m.P1)==2 &&
            Fight.ResistanceLevel(m.P1,m.P2)==0,"boost shortens brace without changing interrupt");
        var v=Fighter.New(Role.Verg,900,-1);
        v.Transformed=true;
        v.Mode=Motion.Attack;
        v.Skill=Skill.BloodBurst;
        v.Age=v.Move.Wind-6;
        v.ChargeTicks=8;
        Check(Fight.ResistanceLevel(v,m.P1)==2,"holding at 2");
        v.Age++;
        Check(Fight.ResistanceLevel(v,m.P1)==3,"charged release at 3");
        v.ArmorSpent=true;
        Check(Fight.ResistanceLevel(v,m.P1)==0,"no refresh on release");
    }

    static void ShieldAtLowHealth()
    {
        foreach (int hp in new[] { 1, 240, 599, 600, 601 })
        {
            var m = Close();
            m.P2.Shield = 0;
            m.P2.Hp = hp;
            Ticks(ref m, Fight.Rate, 0, Key.Special);
            Check(m.P2.Shield == 600 && m.P2.Hp == hp && !m.P2.CanResupply,
                "reopening grants 600 shield even when current life is lower");
        }

        var low = Close();
        low.P2.Hp = 50;
        low.P2.Shield = low.P2.MaxHp + 1;
        Check(low.P2.Shield == low.P2.MaxHp, "shield cap uses max HP, independent of current life");
        low.P2.Shield = 50;
        UntilContact(ref low, Key.J, 0);
        Check(low.P2.Shield == 19 && low.P2.Hp == 50, "partial absorption at low HP");
        UntilContact(ref low, Key.J, 0);
        Check(low.P2.Shield == 0 && low.P2.Hp == 38 && low.P2.ShieldLock == PlatformEffects.LockDuration,
            "only overflow hurts HP when a shield breaks");

        // Seed blind blood after the opening fee. The same swing will both
        // lose HP to bleeding and recover some from a successful attack.
        var bleed = Close(true);
        Fight.Step(ref bleed, Key.J, 0);
        int before = bleed.P1.Shield;
        bleed.P1.Hp = 240;
        bleed.P1.Blind = 5;
        bleed.P1.BleedTime = 300;
        UntilContact(ref bleed, Key.J, 0);
        Check(bleed.P1.Shield == before && bleed.P1.Hp > 225 && bleed.P1.Hp < 240 && bleed.P1.ShieldLock == 0,
            "bleed and same-tick healing change only life, not shield");
    }

    static void BloodTearRules()
    {
        foreach (bool bloom in new[]{false,true})
        foreach (int hp in new[]{2251,2250,2249,1})
        {
            var fee = Close(true);
            fee.P1.Transformed = bloom;
            fee.P1.Hp = hp;
            fee.P1.Shield = 20;
            Fight.Step(ref fee, Key.J, 0);
            Check(fee.P1.Shield == 0 && fee.P1.Hp == Math.Max(1,hp-(hp>2250?60:45)+20),
                "blood fee based on HP before the hit, shield first, nonlethal");
        }
        // Clash on tick 6, recoil ends on tick 14. A fresh opener on
        // tick 15 pays again in DULK. A DULL continuation remains a free follow-up.
        var m = Close(true);
        Check(UntilContact(ref m, Key.J, Key.J).Kind == Contact.Clash && m.P1.BloodTearLock == 9,
            "opening fee starts a 15-tick protection");
        m.Intro = 3;
        Ticks(ref m, m.Stop + m.Intro);
        Check(m.P1.BloodTearLock == 9, "intro and clash freeze preserve blood tear lock");
        Ticks(ref m, 7);
        var delayed = m;
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Attacking && m.P1.Shield == 540 && m.P1.BloodTearLock == 1,
            "immediate riposte is free and does not refresh protection");
        Fight.Step(ref delayed, 0, 0);
        var restart=delayed;
        Fight.Step(ref delayed, Key.J, 0);
        Check(delayed.P1.Attacking && delayed.P1.Skill==Skill.Reverse &&
            delayed.P1.Shield==540 && delayed.P1.BloodTearLock==0,"tied clash follows without another fee");
        Ticks(ref restart,7);
        Fight.Step(ref restart,Key.J,0);
        Check(restart.P1.Skill==Skill.Scorch && restart.P1.Shield==480 && restart.P1.BloodTearLock==15,
            "new opener pays after clash link expires");
        var old=Match.New(Role.Verg,Role.Val,legacyDimension:true);
        old.P1.X=680; old.P2.X=900;
        Check(UntilContact(ref old,Key.J,Key.J).Kind==Contact.Clash,"DULK jab clash");
        Ticks(ref old,old.Stop+8);
        Fight.Step(ref old,Key.J,0);
        Check(old.P1.Skill==Skill.Scorch && old.P1.Shield==480 && old.P1.BloodTearLock==15,
            "DULK new fee on first unprotected tick");

        foreach (bool transformed in new[] { false, true })
        foreach (int hp in new[] { 1500, 1499, 749 })
        {
            m = Close(true);
            m.P1.Transformed = transformed;
            m.P1.Hp = hp;
            var hit = UntilContact(ref m, Key.J, 0);
            int loss = transformed ? 78 : 71;
            Check(hit.HeatDamage == 30 && m.P2.MaxHp - m.P2.Hp == loss && m.P1.Shield == 555 &&
                m.P1.Hp == hp + loss * (hp < 1500 ? 15 : 10) / 100, "direct bonus, unscaled heat and two leech tiers");
            if (transformed || hp != 1499) continue;
            Fight.Step(ref m, 0, 0);
            UntilContact(ref m, Key.J, 0);
            // First hit heals 10.65, then 5.4 at the regular rate.
            Check(m.P1.Hp == 1515 && m.P1.Shield == 555 && m.P1.BloodTearLock == 0,
                "crossing half HP preserves leech fractions, delayed follow-ups remain free");
        }
        m = Close(true);
        m.P1.Transformed = true;
        m.P1.Skill = Skill.BloodBurst;
        m.P1.ChargeTicks = 16;
        var unit = new Move("base", 1, 1, 2, 1, 0, Move.MultiplierScale, 0, 0, 0, 0);
        Check(Fight.Damage(m.P1, m.P2, unit) == 144, "charged blood slash combines heart, blood tears and levels before rounding");
    }

    static void BloodAndHeat()
    {
        var m = Close(true);
        m.P1.Transformed = true;
        Check(m.P1.Speed == 5 && m.P1.AttackLevel == 98 && m.P1.DefenseLevel == 94,
            "transformation adds speed and levels to heart");
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Bleed == 1 && m.P2.Burn == 0 && m.P1.Power == 4 && m.P1.Shield == 540,
            "transformed direct strike, double meter and blood fee");
        Fight.Step(ref m, 0, 0);
        Check(UntilContact(ref m, Key.K, 0).BlindHits == 0, "conversion alone does not trigger blind blood");
        Check(m.P2.Blind == 3 && m.P2.Bleed == 0 && m.P2.BleedTime == 300, "needles upgrade all three stacks");
        Fight.Step(ref m, 0, 0);
        UntilContact(ref m, Key.K, 0);
        Check(m.P2.Blind == 5 && m.P2.Bleed == 0 && m.P2.BleedTime == 300 && m.P1.Shield == 540,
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
        Check(UntilContact(ref m, Key.J, Key.Guard).BlindHits == 1, "blind pulse on blocked attack");
        Check(Fight.Step(ref m, 0, 0).BlindHits == 0, "blind pulse does not repeat in hit-stop");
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
        Check(UntilContact(ref m, Key.J, 0).BlindHits == 0, "immune actor has no blind pulse");
        Check(m.P1.Hp == 3000 && m.P1.Blind == 5 && m.P1.Shield == 540, "baptism ignores bleed, not the fee");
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
        Check(fx.HotBurst && fx.Bursts == 2 && fx.HotDamagePerBurst == 12 && fx.BurstLoad == 8 && shield - m.P2.Shield == direct + 24 &&
            m.P2.Hp == m.P2.MaxHp && m.P2.HotTremor, "deer hot damage absorbed before HP");
    }
}
