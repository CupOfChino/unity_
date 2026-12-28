using System;
using Duel.Core;

public static class CombatChecks
{
    static void Check(bool ok, string id)
    {
        if (!ok) throw new InvalidOperationException("Combat check failed: " + id);
    }
    static Match Close(bool swap = false)
    {
        var m = Match.New(swap);
        m.P1.X = 680; m.P2.X = 900;
        return m;
    }
    static Feedback UntilContact(ref Match m, Key first, Key second)
    {
        for (int i = 0; i < 115; i++)
        {
            var fx = Fight.Step(ref m, first, second);
            if (fx.Kind != Contact.None) return fx;
        }
        throw new InvalidOperationException("Expected contact");
    }
    // Walk every legal route from hit-stop, using one tap per link.
    static int Routes(Match state, Skill skill, Key input, int depth)
    {
        Check(depth <= 8, "unexpected loop in move book");
        // Release between taps, including repeated presses of the same button.
        if(depth>1) Fight.Step(ref state,0,0);
        var hit=Fight.Step(ref state,input,0);
        if(hit.Kind==Contact.None) hit=UntilContact(ref state,0,0);
        Check(hit.Kind==Contact.Hit && hit.Move1==skill && state.P1.Combo==depth, "link "+skill);
        var move=MoveBook.Get(skill);
        if(move.Ender) return 1;
        int paths=0;
        foreach(var key in new[]{Key.J,Key.K,Key.L})
        {
            var next=move.Chain(key);
            if(next!=Skill.None) paths+=Routes(state,next,key,depth+1);
        }
        return paths;
    }

    static void Spacing()
    {
        var m = Close();
        UntilContact(ref m, Key.K, 0);
        var contact = m;
        int origin = m.P1.X, target = m.P2.X;
        for (int i = 0; i < 21; i++) Fight.Step(ref m, 0, 0);
        Check(m.P1.X == origin && m.P2.X == target + 560 && m.P2.Drift.Height == 0,
            "release to launch without chase");
        Check(!m.P1.Chasing && m.P1.Combo == 1, "no automatic follow-up");

        m = contact;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, Key.K, 0);
        Check(m.P1.X == origin && m.P2.X - m.P1.X > 645 && m.P2.Drift.Height > 104, "launch arc");
        var airborne = m;
        var hit = UntilContact(ref m, Key.K, 0);
        Check(hit.Move1 == Skill.Pierce && m.P1.Combo == 2 && m.P1.X - origin > 390
            && m.Frame - airborne.Frame == 5 && m.P2.Drift.Height > 0, "five frame air pursuit");
        UntilContact(ref airborne, Key.K, 0);
        Check(airborne.Equals(m), "mid-flight restore");
        for (int i = 0; i < 27; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X - m.P1.X >= 1150 && m.P2.Drift.Height == 0, "ender reset space");

        m = contact;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, 0, 0);
        Fight.Step(ref m, Key.L, 0); // W+10, last possible cancel to the longest startup.
        hit = UntilContact(ref m, 0, Key.Guard);
        Check(hit.Kind == Contact.Hit && hit.Move1 == Skill.Sweep && m.P1.Combo == 2
            && m.P1.X > m.P2.X, "late pursuit and side switch");
        int crossed = m.P2.X;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X < crossed - 350, "knockback follows new facing");

        m = Close();
        m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right;
        UntilContact(ref m, Key.K, 0);
        for (int i = 0; i < 14; i++) Fight.Step(ref m, Key.K, 0);
        Check(m.P2.X == Fight.Right && m.P2.X - m.P1.X > 645, "corner recoil");
        Check(UntilContact(ref m, Key.K, 0).Move1 == Skill.Pierce && m.P1.Combo == 2,
            "corner chase");

        m = Match.New();
        int before = m.P1.X;
        for (int i = 0; i < 40; i++) Fight.Step(ref m, Key.L, 0);
        Check(m.P1.X == before + 475 && m.P2.Hp == Fight.MaxHp, "fixed travel on miss");
        m = Close();
        UntilContact(ref m, Key.K, Key.Guard);
        for (int i = 0; i < 19; i++) Fight.Step(ref m, Key.K, Key.Guard);
        Check(m.P2.X - m.P1.X >= 450 && !m.P1.Chasing, "block creates distance");

        m = Close();
        m.P2.Hp = 1;
        UntilContact(ref m, Key.K, 0);
        target = m.P2.X;
        for (int i = 0; i < 20; i++) Fight.Step(ref m, Key.K, Key.J);
        Check(!m.Over && m.P1.Combo == 1 && !m.P1.Chasing, "finish launch before KO");
        Fight.Step(ref m, Key.K, Key.J);
        Check(m.Over && m.P2.X == target + 560 && !m.P2.Drift.Moving, "KO lands");
    }

    static void Footwork()
    {
        var m = Match.New();
        int start = m.P1.X;
        for (int i = 1; i <= 11; i++)
        {
            Fight.Step(ref m, Key.Right, 0);
            Check(!m.P1.Running && m.P1.Mode == Motion.Walk && m.P1.X == start + 22*i
                && m.P1.Stride == 22*i, "immediate walk before hold threshold");
        }
        Fight.Step(ref m,Key.Right,0);
        Check(m.P1.Mode == Motion.Walk && m.P1.Running && m.P1.Stride == 30
            && m.P1.X == start + 272, "hold accelerates in same movement state");
        Match repeat = m;
        for (int i = 0; i < 9; i++) Fight.Step(ref m,Key.Right,0);
        Check(m.P1.Stride == 300, "actual run distance");
        for (int i = 0; i < 9; i++) Fight.Step(ref repeat,Key.Right,0);
        Check(m.Equals(repeat), "restore stride mid-run");
        Fight.Step(ref m,Key.Left,0);
        Check(!m.P1.Running && m.P1.Stride == 18 && m.P1.Age == 0, "turn resets stride");
        int here=m.P1.X;
        Fight.Step(ref m,0,0);
        Check(m.P1.X==here && m.P1.Stride==0 && m.P1.Mode==Motion.Idle, "stop on release");
        for (int i=0; i<90; i++) Fight.Step(ref m, Key.Left,0);
        Check(m.P1.X==Fight.Left && !m.P1.Running && m.P1.Stride==0, "no steps against wall");

        m=Match.New(training:true);
        int dummy=m.P2.X;
        for (int i=0; i<35; i++)
        {
            Fight.Step(ref m,Key.Right,0);
            Check(!m.P1.Running, "no brief sprint during close approach");
        }
        Check(m.P2.X==dummy && m.P1.X==dummy-Fight.Gap && m.P1.Stride==0,
            "blocked walk does not slide defender");
        Fight.Step(ref m,Key.Right,Key.Right);
        Check(!m.P1.Running && m.P1.Stride==Fight.BackSpeed, "blocked time gives no free sprint");
        m=Close();
        int wind=m.P2.X;
        for (int i=0; i<5; i++) Fight.Step(ref m,Key.Right,Key.K);
        Check(m.P2.X==wind && m.P1.Stride==0, "cannot push winding attacker");
        m=Match.New();
        for (int i=0; i<18; i++) Fight.Step(ref m,Key.Right,Key.Left);
        Check(m.P1.Running && m.P2.Running && m.P1.Stride==m.P2.Stride, "both run");
        Fight.Step(ref m,Key.J,Key.K);
        Check(!m.P1.Running && m.P1.Stride==0 && m.P2.Stride==0, "attack interrupts gait");

        foreach (bool mirror in new[]{false,true})
        {
            m = Match.New(training:true);
            int direction = mirror ? -1 : 1;
            if (mirror) { m.P1.X=2230; m.P2.X=1570; }
            Key forward = mirror ? Key.Left : Key.Right;
            int passes = 0;
            Match earlier = m;
            for (int i = 0; i < 12; i++)
            {
                var e = Fight.Step(ref m,forward|Key.Dodge,Key.K);
                if (e.Pass == 1) passes++;
                Check(e.Kind == Contact.None, "pass without contact");
                Check(Math.Abs(m.P1.X-m.P2.X) >= Fight.Gap, "pass separation");
            }
            Check(passes == 1 && m.P1.Crossed && (m.P1.X-m.P2.X)*direction > 0, "pass once");
            Check(m.P1.Invincible && m.P2.Active && m.P2.Face == -direction && m.P1.Hp == Fight.MaxHp,
                "thrust continues in old direction");
            for (int i = 0; i < 12; i++) Fight.Step(ref earlier,forward|Key.Dodge,Key.K);
            Check(m.Equals(earlier), "pass replay");
            var counter = UntilContact(ref m, Key.J, 0);
            Check(counter.Source == 1 && counter.Kind == Contact.Hit && m.P1.Face == -direction
                && m.P1.Lunging && m.P1.DodgeLock > 0, "turn and punish");
        }

        m = Close();
        m.P1.X=Fight.Right-220; m.P2.X=Fight.Right;
        for (int i = 0; i < 20; i++) Fight.Step(ref m,Key.Right|Key.Dodge,0);
        Check(m.P1.X == Fight.Right-Fight.Gap && m.P2.X == Fight.Right, "no exit at wall");
        m = Close();
        for (int i = 0; i < 12; i++) Fight.Step(ref m,0,Key.Left|Key.Dodge);
        Check(m.P2.Crossed && m.P2.X<m.P1.X, "second player can pass");
        m = Close();
        for (int i = 0; i < 12; i++) Fight.Step(ref m,Key.Right|Key.Dodge,Key.Left|Key.Dodge);
        Check(m.P1.Crossed && m.P2.Crossed && m.P1.X>m.P2.X && m.P1.Face==-1 && m.P2.Face==1,
            "simultaneous pass");

        // A blade that is still active must miss a close target behind it, even
        // without any invulnerability, and cannot start a backwards clash.
        m = Close();
        m.P1.X=m.P2.X-Fight.Gap;
        m.P1.Mode=Motion.Attack; m.P1.Skill=Skill.Cut; m.P1.Face=-1;
        m.P1.Age=m.P1.Move.Wind-1; m.P1.Length=m.P1.Move.Total;
        Check(Fight.Step(ref m,0,0).Kind == Contact.None && m.P2.Hp==Fight.MaxHp, "no rear hit");
        Check(m.P2.X-m.P1.X <= m.P1.Move.Reach, "rear target is in reach");
        m.P2.Mode=Motion.Attack; m.P2.Skill=Skill.Scorch; m.P2.Age=m.P2.Move.Wind-1;
        m.P2.Length=m.P2.Move.Total;
        var backHit = Fight.Step(ref m,0,0);
        Check(backHit.Kind==Contact.Hit && backHit.Source==-1, "no rear clash");
    }

    static void Ticks(ref Match m, int n, Key a = 0, Key b = 0)
    {
        for (int i = 0; i < n; i++) Fight.Step(ref m, a, b);
    }

    static void Resources()
    {
        var m = Match.New();
        m.P1.Stamina = m.P2.Stamina = 20;
        Ticks(ref m, 60, 0, Key.Guard);
        Check(m.P1.Stamina == 65 && m.P2.Stamina == 26, "rest and passive guard recovery");
        m = Close();
        Check(UntilContact(ref m, Key.K, Key.Guard).Kind == Contact.Block &&
            m.P2.Stamina == 92 && m.P2.Posture == 72, "block spends both resources once");
        Ticks(ref m, 14, 0, Key.Guard);
        Check(m.P2.Stamina == 92, "block-stun lockout");
        m = Close();
        m.P2.Stamina = 3;
        Check(UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Block &&
            m.P2.Stamina == 0 && m.P2.Hp == Fight.MaxHp, "exhausted guard clamps");
        m = Close();
        m.P2.Stamina = 38;
        m.P2.RegenDelay = 30;
        Ticks(ref m, 4, Key.J);
        Check(UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Parry &&
            m.P2.Stamina == 48 && m.P2.Posture == 100 && m.P2.Style.Points > 0, "precise guard refund");
        m = Close();
        m.P2.X = Fight.Right;
        m.P1.X = Fight.Right - 220;
        Ticks(ref m, 15, Key.J, Key.Dodge);
        Check(m.P2.Perfect && m.P2.Power==1 && m.P2.Stamina == 88 && m.P2.Hp == Fight.MaxHp, "live blade refunds once");
        m = Match.New();
        Ticks(ref m, 11, Key.J, Key.Dodge);
        Check(m.P2.Stamina == 80 && !m.P2.Perfect && m.P1.Style.Points == 0, "no reward for empty air");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Stamina == 95, "same key link free");
        UntilContact(ref m, Key.K, 0);
        Check(m.P1.Stamina == 90, "pay for new button and regain five on finish");
        m = Close();
        m.P1.Stamina = 0;
        Fight.Step(ref m, Key.K, 0);
        Check(!m.P1.Attacking, "no heavy at zero");
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 15, Key.L);
        Check(m.P1.Skill == Skill.Cut && m.P1.Stamina < 5, "free light, no unfunded switch");
        m = Match.New();
        Fight.Step(ref m, Key.Right, 0); Fight.Step(ref m, 0, 0); Fight.Step(ref m, Key.Right, 0);
        Check(m.P1.Stamina == 92, "dash cost");
        m = Match.New();
        m.P1.Stamina = 19;
        Ticks(ref m, 1, Key.Dodge);
        Check(m.P1.Free, "dodge cost required");
    }

    static void Cancels()
    {
        var m = Close();
        Fight.Step(ref m, Key.L, 0);
        var e = Fight.Step(ref m, Key.Dodge, 0);
        Check(e.Cancels == 1 && m.P1.Stamina == 60 && m.P1.Mode == Motion.Evade, "startup cancel");
        m = Close();
        Ticks(ref m, 6, Key.J);
        e = Fight.Step(ref m, Key.Right | Key.Dodge, 0);
        Check(e.Kind == Contact.Hit && e.Cancels == 0 && m.P1.Stamina == 95, "active blade committed");
        Ticks(ref m, 8);
        Check(m.P1.Attacking && m.P1.Age == 9, "cannot dodge active frames");
        e = Fight.Step(ref m, 0, 0);
        Check(e.Cancels == 1 && m.P1.Stamina == 65 && m.P1.Direction == 1, "buffered directional cancel");
        m = Close();
        UntilContact(ref m, Key.K, Key.Guard);
        Ticks(ref m, 8, Key.Dodge, Key.Guard);
        Check(m.P1.Stamina == 50 && m.P1.Mode == Motion.Evade, "blocked cancel");
        m = Close();
        m.P1.Stamina = 34;
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 9, Key.Dodge);
        Check(m.P1.Attacking && m.P1.Stamina == 29, "no partial payment");
        m = Match.New();
        Ticks(ref m, 9, Key.J);
        Ticks(ref m, 14, Key.Dodge);
        Check(m.P1.DodgeLock == 0 && m.P1.Free, "no whiff cancel");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 9, Key.J);
        Check(m.P1.Move.Ender, "entered ender");
        Ticks(ref m, 2, Key.Dodge);
        Check(m.P1.Attacking, "committed finish");
        UntilContact(ref m, 0, 0);
        Ticks(ref m, 16, Key.Dodge);
        Check(m.P1.Attacking && m.P1.Stamina == 100, "no ender recovery cancel");
    }

    static Match ThreeHits(bool wall, bool holdEarly = false)
    {
        Match m = Close();
        if (wall) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.K, Key.Guard);
        Check(!m.P2.CanEscape(m.P1), "too soon");
        UntilContact(ref m, Key.J, holdEarly ? Key.Guard : 0);
        Check(m.P2.CanEscape(m.P1) && !m.P2.EscapeQueued, "third hit opens escape");
        return m;
    }

    static void Protection()
    {
        var m = ThreeHits(false, true);
        Ticks(ref m, 11, Key.L, Key.Guard);
        Check(m.P2.EscapeReady && m.P1.Chasing, "holding guard never spends escape");
        Fight.Step(ref m, Key.L, 0);
        Check(Fight.Step(ref m, Key.L, Key.Guard).Kind == Contact.Escape, "fresh guard on pursuit");
        foreach (bool corner in new[]{false,true})
        {
            m = ThreeHits(corner);
            m.P2.Stamina = 0;
            int hp = m.P2.Hp, score = m.P1.Style.Points;
            Fight.Step(ref m, Key.L, Key.Guard);
            Check(m.P2.EscapeQueued && m.P2.EscapeReady, "tap saved during freeze");
            var copy = m;
            Ticks(ref m, 5);
            Check(!m.P2.EscapeReady && m.P1.EscapeReady && m.P1.Combo == 0 &&
                m.P1.Style.Points == score && m.P2.Hp == hp && m.P2.Stamina == 0, "one escape with no damage");
            Ticks(ref m, 22);
            Check(m.P1.Free && m.P2.Free && m.P2.X - m.P1.X >= 1000, "space at wall after escape");
            Ticks(ref copy, 27);
            Check(copy.Equals(m), "escape rewind");
            var again = ThreeHits(corner);
            again.P2.EscapeReady = m.P2.EscapeReady;
            Ticks(ref again, 12, Key.L, Key.Guard);
            Check(again.P1.Chasing && !again.P2.EscapeQueued, "no second charge");
        }
        m = ThreeHits(false);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Move.Ender && !m.P2.CanEscape(m.P1), "ender locks escape");
        Ticks(ref m, 12, 0, Key.Guard);
        Check(m.P2.EscapeReady, "late guard costs nothing");

        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        {
            m = Close(swap);
            if (side == 1) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
            if (side == -1) { m.P1.X = Fight.Left + 220; m.P2.X = Fight.Left; }
            m.P2.EscapeReady = false;
            m.P2.Load = Fight.LoadLimit - 100; m.P2.LoadQuiet = Fight.LoadDelay;
            foreach (Key key in new[]{Key.J,Key.K,Key.J,Key.L,Key.J,Key.K})
                UntilContact(ref m, key, m.P1.Combo == 0 ? Key.None : Key.Guard);
            Check(m.P1.Combo == 6 && m.P2.Staggered && m.P1.Style.Rank >= 4 &&
                m.P2.Hp == Fight.MaxHp - (swap ? 175 : 164), "six hit damage");
            Ticks(ref m, m.Stop + 22, 0, Key.J);
            Check(m.P2.Staggered && m.P2.Drift.Height == 0 && !m.P2.Invincible &&
                Math.Abs(m.P1.X - m.P2.X) >= Fight.StaggerDistance + Fight.Gap, "stagger flight and corner recoil");
            var chase = m;
            for (int i = 0; i < 8 && !chase.P1.Free; i++) Fight.Step(ref chase, 0, 0);
            Key dir = chase.P1.X < chase.P2.X ? Key.Right : Key.Left;
            Fight.Step(ref chase, dir, 0); Fight.Step(ref chase, 0, 0);
            Ticks(ref chase, 9, dir);
            int prior = chase.P2.Hp;
            chase.P2.EscapeReady = true;
            var bonus = UntilContact(ref chase, Key.L, 0);
            Check(bonus.StaggerHit && chase.P1.Combo == 7 && chase.P2.Invincible &&
                !chase.P2.CanBeChained && prior - chase.P2.Hp == chase.P1.Move.Damage * 60 * 125 / 20000, "one manual stagger bonus");
            Check(!chase.P2.CanEscape(chase.P1), "cannot waste escape after stagger cashout");
            Ticks(ref chase, 30, Key.L, Key.Guard);
            Check(chase.P2.Free && chase.P2.Invincible && chase.P2.EscapeReady && !chase.P1.Chasing &&
                chase.P2.Hp == prior - (swap ? 28 : 29), "no second bonus or follow");
            Ticks(ref m, Fight.StaggerTime - 23, 0, Key.Guard);
            Check(m.P2.Staggered && !m.P2.Free, "cannot act during stagger");
            Fight.Step(ref m, 0, Key.Guard);
            Check(m.P2.Mode == Motion.Guard && m.P2.Invincible && m.P1.Combo == 0, "guard on recovery");
            m.P1.X = 680; m.P2.X = 900;
            var protectedState = m;
            Ticks(ref protectedState, 12, Key.J);
            Check(protectedState.P2.Hp == m.P2.Hp, "no hit during white flash");
            var attack = m;
            Fight.Step(ref attack, 0, Key.J);
            Check(attack.P2.Attacking && !attack.P2.Invincible, "offense ends protection");
            Ticks(ref m, 18, 0, Key.Guard);
            Check(!m.P2.Invincible && UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Block,
                "actual guard after wakeup");
        }
        m = ThreeHits(false);
        m.P2.StunTicks = Fight.StunLimit - 1;
        Ticks(ref m, 30, Key.L);
        Check(m.P2.Free, "continuous stun cap");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        int first = m.P1.Style.Points;
        Ticks(ref m, 34);
        m.P1.X = 680; m.P2.X = 900;
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Style.Points == first + first / 2, "repeated opener discount");
        int scoreBefore = m.P1.Style.Points;
        Ticks(ref m, m.Stop + 140);
        Check(m.P1.Style.Points < scoreBefore, "inactivity decay");
    }

    static void Timing()
    {
        var m = Close();
        Ticks(ref m, 6, Key.K);
        var e = Fight.Step(ref m, Key.Dodge, 0);
        Check(e.Cancels == 0 && m.P1.Attacking && m.P1.Stamina == 90, "heavy already committed");
        m = Close();
        Ticks(ref m, 3, Key.K);
        Fight.Step(ref m, Key.Right | Key.Dodge, 0);
        Ticks(ref m, 10);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.CancelledAttack && m.P1.Crossed && !m.P1.EarlyCounter && !m.P1.Perfect,
            "cancel crossing alone cannot reattack");
        Ticks(ref m, 8);
        Check(!m.P1.Attacking && !m.P1.Invincible, "punishable dodge recovery");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Attacking, "buffer triggers only at frame 20");

        m = Close();
        m.P2.X = m.P1.X + 352;
        Ticks(ref m, 3, Key.K, Key.J);
        Fight.Step(ref m, Key.Dodge | Key.Right, 0);
        Ticks(ref m, 2);
        var replay = m;
        e = Fight.Step(ref m, 0, 0);
        Check(e.PerfectDodges == 1 && m.P1.CancelledAttack && m.P1.Perfect && m.P1.Crossed &&
            m.P1.Stamina == 73 && m.P1.Style.Points == 90, "blade breaks departing pose");
        Fight.Step(ref replay, 0, 0);
        Check(m.Equals(replay), "echo intersection replay");
        Ticks(ref m, m.Stop + 7);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Attacking && !m.P1.Invincible && m.P1.Lunging, "perfect counter frame 11");

        m = Match.New();
        Ticks(ref m, 12, Key.Dodge, Key.Dodge);
        Check(m.P1.Dodging && !m.P2.Dodging, "foreseen extends invulnerability");
        Ticks(ref m, 3);
        Check(!m.P1.Dodging, "foreseen expires");
        m = Match.New();
        Ticks(ref m, 17, Key.J);
        Fight.Step(ref m, Key.Guard, 0);
        Ticks(ref m, 3);
        Check(m.P1.Attacking && m.P1.GuardBuffer == 1, "guard never cancels recovery");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Mode == Motion.Guard && !m.P1.Perfect, "buffered guard without parry");
        m = Match.New();
        Ticks(ref m, 16, Key.J);
        Fight.Step(ref m, Key.Guard, 0);
        Ticks(ref m, 5);
        Check(m.P1.Mode == Motion.Idle, "early guard tap expires");
        m = Match.New();
        Ticks(ref m, 15, Key.Dodge);
        Ticks(ref m, 5, Key.Guard);
        Check(m.P1.Mode == Motion.Evade, "guard never skips dodge recovery");
        m = Close(true);
        UntilContact(ref m, Key.K, 0);
        UntilContact(ref m, Key.K, 0);
        Check(m.P2.Load == 75 && !m.P2.Staggered, "one kick no longer staggers");
        Ticks(ref m, m.Stop + Fight.LoadDelay);
        Check(m.P2.Load == 75, "pressure survives neutral");
        Ticks(ref m, 60);
        Check(m.P2.Load == 75 - Fight.LoadDecay, "quiet recovery");
        m = Close();
        m.P2.Load = Fight.LoadLimit - 1;
        UntilContact(ref m, Key.J, 0);
        Check(!m.P2.Staggered && m.P2.Load == Fight.LoadLimit, "poke cannot cause stagger");
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Staggered, "finisher spends full pressure");
        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        {
            m = Close(swap);
            if (side == 1) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
            if (side == -1) { m.P1.X = Fight.Left + 220; m.P2.X = Fight.Left; }
            m.P1.Face = side < 0 ? -1 : 1;
            UntilContact(ref m, swap ? Key.J : Key.L, 0);
            Fight.Step(ref m,0,0);
            UntilContact(ref m,Key.K|Key.L,0);
            var hold = m;
            Ticks(ref hold, 48, Key.L);
            Check(hold.P2.Hp == m.P2.Hp, "holding never auto-completes manual route");
            for(int i=2;i<4;i++)
            {
                Fight.Step(ref m, 0, 0);
                e = UntilContact(ref m, Key.L, 0);
                Check(e.Move1 == MoveBook.Manual(m.P1.Manual,i) && m.P1.Combo == i+1, "manual beat");
            }
            Check(m.P1.FullRoute && m.P1.Stamina == (swap ? 90 : 80) && !m.P2.Staggered &&
                m.P2.Hp == Fight.MaxHp - (swap ? 149 : 147) && m.P1.Power==4*Fight.PowerPerHit, "four taps and finish reward");
        }
    }

    static void Extensions()
    {
        var m = Match.New();
        m.P1.Stamina = 0;
        m.P1.RegenDelay = Fight.RestDelay;
        Ticks(ref m, Fight.RestDelay);
        Check(m.P1.Stamina == 0, "rest delay");
        Ticks(ref m, 30);
        int first = m.P1.Stamina;
        Ticks(ref m, 30);
        Check(first > 0 && m.P1.Stamina - first > first, "accelerating recovery");
        Fight.Step(ref m, Key.Dodge, 0);
        Check(m.P1.RegenAge == 0 && m.P1.RegenDelay == Fight.RestDelay, "spend resets acceleration");
        Ticks(ref m, 190);
        Check(m.P1.Stamina == 100, "rest cap");

        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        foreach (var button in new[]{Key.J,Key.K,Key.L})
        foreach (var dir in new[]{-1,1})
        {
            m = Close(swap);
            m.P1.Power=Fight.MaxPower;
            var route = MoveBook.Select(m.P1.Role, dir, button);
            if (route == Route.None) continue;
            Check(route != Route.Rabbit, "no directional rabbit");
            if (side == 1) { m.P1.X=Fight.Right-220; m.P2.X=Fight.Right; }
            if (side == -1) { m.P1.X=Fight.Left+220; m.P2.X=Fight.Left; m.P1.Face=-1; }
            var key = (m.P1.Face * dir > 0 ? Key.Right : Key.Left) | button;
            UntilContact(ref m,key,0);
            for (int i=1;i<MoveBook.Length(route);i++)
            {
                Check(m.P1.Manual == route && m.P1.ManualStep == i, "route start "+route);
                Ticks(ref m,m.Stop+(m.P1.IsSuper?13:9));
                var hit = UntilContact(ref m, button, 0);
                Check(hit.Kind == Contact.Hit && m.P1.Combo == i+1 && hit.Move1 == MoveBook.Manual(route,i),
                    "last legal continuation "+route+" "+i);
            }
            Check(m.P1.FullRoute && m.P1.Move.Ender, "complete "+route);
        }
        m = Close();
        UntilContact(ref m,Key.L,0);
        Check(m.P1.Skill == Skill.Sweep && m.P1.Manual == Route.None, "L opens deer");
        m = Match.New();
        Ticks(ref m, 21, Key.Dodge);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Skill == Skill.Cut && m.P1.RabbitTime == 0 && m.P1.Power == 0, "empty dodge cannot grant rabbit");
        m = Close();
        Ticks(ref m,3,Key.K,Key.J);
        Fight.Step(ref m, Key.Right | Key.Dodge,0);
        Ticks(ref m,4);
        Check(m.P1.RabbitTime > 0, "perfect dodge primes rabbit");
        var timeout = m;
        Ticks(ref timeout, 60);
        Check(timeout.P1.RabbitTime == 0, "rabbit expires");
        Ticks(ref m, 9);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Skill == Skill.Hare && m.P1.RabbitTime == 0, "J spends perfect rabbit");
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.J,0);
        Check(m.P1.Skill == Skill.Rabbit && m.P1.FullRoute, "rabbit pass");
        foreach (var route in new[]{Route.Bullet,Route.Elephant,Route.Silence})
        {
            m = Close(route == Route.Silence);
            var open = route == Route.Silence ? Key.J : route == Route.Bullet ? Key.K : Key.L;
            var chord = route == Route.Bullet ? Key.J | Key.K : Key.K | Key.L;
            UntilContact(ref m,open,0);
            int cost = m.P1.Stamina;
            Fight.Step(ref m,0,0);
            Fight.Step(ref m,chord & ~open,0);
            Fight.Step(ref m,chord,0);
            UntilContact(ref m,0,0);
            Check(m.P1.Manual == route && m.P1.ManualStep == 2 && m.P1.Stamina == cost-10, "linked "+route);
        }
        m = Close();
        m.P1.Stamina = 16;
        UntilContact(ref m,Key.K,0);
        Fight.Step(ref m,0,0);
        Fight.Step(ref m,Key.J | Key.K,0);
        Ticks(ref m,11);
        Check(m.P1.Manual == Route.None && m.P1.Skill == Skill.Point && m.P1.Stamina < 10, "no unfunded branch");
        m = Close();
        UntilContact(ref m,Key.K,Key.K);
        Check(m.P1.Stamina == 96 && m.P2.Stamina == 96, "both recover six on clash");
        m = ThreeHits(false);
        Fight.Step(ref m,0,Key.Guard);
        Ticks(ref m,30);
        Check(m.P2.Shield == 60 && !m.P2.EscapeReady, "escape veil");
        m.P1.X=m.P2.X-220;
        int hp=m.P2.Hp;
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 32 && m.P2.Hp == hp && m.P2.Stunned, "shield absorbs, keeps reaction");
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 5 && m.P2.Hp == hp, "shield remains");
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 0 && m.P2.Hp == hp-39, "shield overflow");
    }

    static void SuperCorners()
    {
        foreach(int face in new[]{-1,1})
        foreach(bool cpu in new[]{false,true})
        foreach(bool late in new[]{false,true})
        {
            var m=Match.New(cpu);
            ref Fighter actor=ref (cpu?ref m.P2:ref m.P1);
            ref Fighter target=ref (cpu?ref m.P1:ref m.P2);
            actor.Power=Fight.MaxPower;
            actor.Face=face; target.Face=-face;
            target.X=face>0?Fight.Right:Fight.Left;
            actor.X=target.X-face*Fight.Gap;
            int swaps=0,hits=0;
            bool entered=false;
            for(int n=0;n<360;n++)
            {
                Key key=n==0?(face==1?Key.Left:Key.Right)|Key.J:0;
                if(actor.Confirm && !actor.FullRoute && (late ? actor.Age==actor.LinkEnd-1 : m.Stop==3))
                    key=Key.J;
                int old=actor.Face;
                var e=Fight.Step(ref m,cpu?0:key,cpu?key:0);
                Check(Math.Abs(actor.X-target.X)>=Fight.Gap && Math.Min(actor.X,target.X)>=Fight.Left &&
                    Math.Max(actor.X,target.X)<=Fight.Right,"wall limits during cross");
                if(old!=actor.Face)
                {
                    swaps++;
                    Check(actor.Skill==Skill.Impale && actor.Age<actor.Move.Wind && !actor.Spent &&
                        e.Kind==Contact.None && hits==3 && actor.Face==-face &&
                        actor.X==(face>0?Fight.Right:Fight.Left),"switch before thrust");
                    entered=true;
                }
                if(e.Kind==Contact.Hit)
                {
                    hits++;
                    if(hits==4) Check(entered && actor.Skill==Skill.Impale && target.Drift.Moving,"stab from behind");
                    if(hits==5)
                    {
                        Check(actor.Skill==Skill.Execute && (target.Drift.Next()*face)<0,"blast toward centre");
                        break;
                    }
                }
            }
            Check(hits==5 && swaps==1 && target.Hp==Fight.MaxHp-700 && actor.Power==0,"five hits at walls");
        }
    }

    static void Signatures()
    {
        Check(Fight.MaxHp==3000 && Fight.LoadLimit==600,"stagger scales with max hp");
        SuperCorners();
        var m=Close();
        foreach(var key in new[]{Key.J,Key.K,Key.L})
        {
            m=Close();
            Fight.Step(ref m,Key.Left|key,0);
            Check(m.P1.Manual==0 && m.P1.Skill==m.P1.Kit.First(key),"no direct or unfunded branch "+key);
        }
        m=Close(true);
        Fight.Step(ref m,Key.Left|Key.L,0);
        Check(m.P1.Manual==0,"no shortcut to kick route");
        m=Close();
        Ticks(ref m,85,Key.J);
        Check(m.P1.Power==3*Fight.PowerPerHit,"light route earns per hit");
        m=Close();
        Ticks(ref m,85,Key.L);
        Check(m.P1.Power==3*Fight.PowerPerHit,"same charge for deer");
        m=Close();
        m.P1.Power=Fight.MaxPower-1;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(!m.P1.IsSuper && m.P1.Power==99,"full power required");
        m=Close();
        m.P1.Power=Fight.MaxPower-3*Fight.HeavyPower;
        UntilContact(ref m,Key.K,0);
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.J|Key.K,0);
        Check(m.P1.Power==98,"partial branch charges per hit");
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.K,0);
        Check(m.P1.Charged && m.P1.Power==Fight.MaxPower,"K branch earns 2 per hit");
        foreach(bool swap in new[]{false,true})
        {
            m=Close(swap);
            UntilContact(ref m,Key.K,Key.Guard);
            Check(m.P1.Power==0 && m.P2.Power==1,"block charges only defender");
            m=Close(swap);
            UntilContact(ref m,Key.J,Key.J);
            Check(m.P1.Power==1 && m.P2.Power==1,"clash charges both once");
            m=Close(swap);
            UntilContact(ref m,0,Key.J);
            Ticks(ref m,m.Stop+2);
            Check(m.P2.Power==Fight.PowerPerHit && m.P1.Power==0,"hit stop awards once, attacker only");
        }
        m=Close();
        m.P1.Power=Fight.MaxPower; m.P1.Stamina=19;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.Intro==0 && m.P1.Power==Fight.MaxPower,"failed activation keeps power");
        m=Close();
        m.P1.Power=Fight.MaxPower;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.Intro==42 && m.P1.Power==0 && m.P1.Stamina==80,"pay on activation");
        var enemy=m;
        int remaining=m.Remaining;
        Ticks(ref m,42,Key.J,Key.Guard);
        Check(m.Remaining==remaining && m.P1.Age==0 && m.P2.Age==enemy.P2.Age,"camera freezes both");
        Check(UntilContact(ref m,0,Key.Guard).Kind==Contact.Block && m.P1.Power==0 && m.P2.Hp==Fight.MaxHp,"block consumes");
        m=enemy;
        Ticks(ref m,42);
        var punish=UntilContact(ref m,0,Key.J);
        Check(punish.Source==-1 && m.P1.Stunned && !m.P1.IsSuper && m.P1.Power==0,"interrupt consumes");
        m=enemy;
        m.P2.X=Fight.Right;
        Ticks(ref m,90);
        Check(m.P1.Power==0 && m.P2.Hp==Fight.MaxHp,"miss consumes");
        m=enemy;
        UntilContact(ref m,Key.J,0);
        var miss=m;
        Ticks(ref miss,55,Key.J);
        Check(miss.P1.Power==0 && miss.P2.Hp==Fight.MaxHp-55,"held opener cannot chain");
        Ticks(ref m,55,Key.K);
        Check(m.P1.Power==0 && m.P2.Hp==Fight.MaxHp-55,"wrong key ends super");
        m=enemy;
        for(int n=0;n<250 && !(m.P1.FullRoute && m.P1.Confirm);n++)
        {
            Fight.Step(ref m,m.P1.Confirm && m.Stop==3?Key.J:0,0);
            Check(!m.P2.CanEscape(m.P1),"no mid-super escape");
        }
        Check(m.P2.Hp==Fight.MaxHp-700 && m.P1.Power==0 && m.P1.Combo==5,"execution damage");
        m=Match.New(Role.Val,Role.Val);
        m.P2.Power=Fight.MaxPower;
        Fight.Step(ref m,0,Key.Right|Key.J);
        Check(m.IntroSide==-1 && m.Intro==42 && m.P2.Power==0,"mirror cut-in");
    }

    public static string Run()
    {
        Signatures();
        Extensions();
        Timing();
        Resources();
        Cancels();
        Protection();
        Spacing();
        Footwork();
        var m = Close();
        var e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 0 && m.P1.Future == 1 && m.P1.Hp == Fight.MaxHp, "clash");
        for (int i = 0; i < 17; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X - m.P1.X == Fight.Gap + 456 && m.P1.Riposte > 0, "tie recoil");
        e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 1 && m.P2.Length > m.P1.Length, "future");
        for (int i = 0; i < 160; i++) Fight.Step(ref m, 0, 0);
        Check(m.P1.Future == 0, "decay");
        m = Close();
        for (int i = 0; i < 4; i++) Fight.Step(ref m, Key.J, 0);
        e = UntilContact(ref m, Key.J, Key.Guard);
        Check(e.Kind == Contact.Parry && m.P2.Power==1 && m.P1.Power==0 && m.P2.Hp == Fight.MaxHp, "parry");
        m = Close();
        e = UntilContact(ref m, Key.K, Key.Guard);
        Check(e.Kind == Contact.Block && m.P2.Posture == 72 && m.P2.Hp == Fight.MaxHp, "guard");
        m = Close();
        m.P2.Posture = 10;
        Check(UntilContact(ref m, Key.K, Key.Guard).Kind == Contact.Break && m.P1.Power==2 && m.P2.Power==0 && m.P2.Mode == Motion.Broken, "break");
        m = Close();
        for (int i = 0; i < 24; i++) Fight.Step(ref m, Key.J, Key.Dodge);
        Check(m.P2.Hp == Fight.MaxHp && m.P2.DodgeLock > 0, "dodge");
        m = Match.New();
        int start=m.P1.X;
        Fight.Step(ref m,Key.Left,0);
        Check(m.P1.X==start-18,"retreat pace");
        m = Match.New();
        Fight.Step(ref m, Key.Right, 0);
        Fight.Step(ref m, 0, 0);
        Fight.Step(ref m, Key.Right, 0);
        Check(m.P1.Mode == Motion.Dash && m.P1.X==Fight.Width/2-640+22+68, "dash");

        foreach (bool swap in new[]{false,true})
        foreach (var key in new[]{Key.J,Key.K,Key.L})
        {
            m = Close(swap);
            int hits = 0;
            for (int i = 0; i < 130; i++)
                if (Fight.Step(ref m, key, 0).Kind == Contact.Hit) hits++;
            int expected = key == Key.K || (swap && key == Key.L) ? 2 : 3;
            Check(hits == expected, "held " + swap + key + " got " + hits);
            if (key == Key.L && !swap) Check(m.P1.X > m.P2.X, "cross-up");
        }
        m = Close(true);
        UntilContact(ref m, Key.J, 0);
        Fight.Step(ref m, Key.K, 0);
        Check(UntilContact(ref m, 0, 0).Move1 == Skill.Burn, "buffer in freeze");
        e = UntilContact(ref m, Key.L, 0);
        Check(e.Move1 == Skill.Flow, "manual chain");
        e = UntilContact(ref m, Key.K, 0);
        Check(e.Move1 == Skill.Silence && m.Stop == 14, "kick");
        int x = m.P2.X, hp = m.P2.Hp;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X == x && m.P2.Hp == hp, "freeze");
        Fight.Step(ref m, 0, 0);
        Check(m.P2.X > x && m.P2.Hp == hp, "launch once");
        m = Close();
        m.P2.Hp = 1;
        UntilContact(ref m, Key.J, 0);
        for (int i = 0; i < 30; i++) Fight.Step(ref m, Key.J, 0);
        Check(m.Over && m.P2.Hp == 0, "KO");
        m = Match.New();
        m.Remaining = 1;
        Fight.Step(ref m, 0, 0);
        Check(m.Over, "timeout");

        m = Match.New();
        Check(m.P2.X-m.P1.X==1280, "opening space");
        for(int i=0;i<150;i++) Fight.Step(ref m,Key.Left,Key.Right);
        Check(m.P1.X==Fight.Left && m.P2.X==Fight.Right, "arena bounds");
        m.P1.X=Fight.Right-220;
        UntilContact(ref m,Key.L,0);
        Check(m.P1.X < m.P2.X && m.P2.X<=Fight.Right, "no wall cross");
        var bot = new Sparring(321);
        m = Match.New();
        Match past = default;
        var keys = new Key[360];
        for (int i = 0; i < keys.Length; i++)
        {
            if (i == 97) past = m;
            keys[i] = bot.Next(m);
            Fight.Step(ref m, i % 54 < 30 ? Key.Right : Key.J, keys[i]);
            Check(Math.Abs(m.P2.X - m.P1.X) >= Fight.Gap, "separation");
        }
        Check(m.P1.Hp < Fight.MaxHp || m.P2.Hp < Fight.MaxHp, "AI engagement");
        for (int i = 97; i < keys.Length; i++)
            Fight.Step(ref past, i % 54 < 30 ? Key.Right : Key.J, keys[i]);
        Check(past.Equals(m), "snapshot playback");
        int paths=0;
        foreach (bool swap in new[]{false,true})
        foreach (var key in new[]{Key.J,Key.K,Key.L})
        {
            var test=Close(swap);
            Skill first=MoveBook.First(test.P1.Role,key);
            int count=Routes(test,first,key,1);
            paths+=count;
            test.P1.X=Fight.Right-220; test.P2.X=Fight.Right;
            Check(count==Routes(test,first,key,1), "right corner routes");
            test.P1.X=Fight.Left+220; test.P2.X=Fight.Left;
            Check(count==Routes(test,first,key,1), "left corner routes");
        }
        return "OK: "+paths+" tap routes at center and both walls, launch, late cancel, aerial pursuit, wall recoil, clash, advantage, decay, parry, block, break, dodge, dash, tap, hold, stop, stride replay, pass, rear counter, 6 held routes, side switch, input buffer, manual route, kick timing, KO, timeout, AI, rewind, stamina, style, cancel gates, guard escape, wall reset, stagger chase protected recovery, guard buffer, perfect echo, decay, manual finish, ramp, shield, rabbit, shared starters, cinematic, payment, interruption, block, manual super, 1/2 meter, defensive gains, mirrored wall pass before thrust and blast";
    }
}
