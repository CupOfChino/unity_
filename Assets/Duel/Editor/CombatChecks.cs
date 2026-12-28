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
        for (int i = 0; i < 60; i++)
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
        Check(m.P1.X == before + 475 && m.P2.Hp == 1000, "fixed travel on miss");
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
            Check(!m.P1.Invincible && m.P2.Active && m.P2.Face == -direction && m.P1.Hp == 1000,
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
        Check(Fight.Step(ref m,0,0).Kind == Contact.None && m.P2.Hp==1000, "no rear hit");
        Check(m.P2.X-m.P1.X <= m.P1.Move.Reach, "rear target is in reach");
        m.P2.Mode=Motion.Attack; m.P2.Skill=Skill.Scorch; m.P2.Age=m.P2.Move.Wind-1;
        m.P2.Length=m.P2.Move.Total;
        var backHit = Fight.Step(ref m,0,0);
        Check(backHit.Kind==Contact.Hit && backHit.Source==-1, "no rear clash");
    }

    public static string Run()
    {
        Spacing();
        Footwork();
        var m = Close();
        var e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 0 && m.P1.Future == 1 && m.P1.Hp == 1000, "clash");
        for (int i = 0; i < 17; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X - m.P1.X == Fight.Gap + 456 && m.P1.Riposte > 0, "tie recoil");
        e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 1 && m.P2.Length > m.P1.Length, "future");
        for (int i = 0; i < 160; i++) Fight.Step(ref m, 0, 0);
        Check(m.P1.Future == 0, "decay");
        m = Close();
        for (int i = 0; i < 4; i++) Fight.Step(ref m, Key.J, 0);
        e = UntilContact(ref m, Key.J, Key.Guard);
        Check(e.Kind == Contact.Parry && m.P2.Hp == 1000, "parry");
        m = Close();
        e = UntilContact(ref m, Key.K, Key.Guard);
        Check(e.Kind == Contact.Block && m.P2.Posture == 72 && m.P2.Hp == 1000, "guard");
        m = Close();
        m.P2.Posture = 10;
        Check(UntilContact(ref m, Key.K, Key.Guard).Kind == Contact.Break && m.P2.Mode == Motion.Broken, "break");
        m = Close();
        for (int i = 0; i < 24; i++) Fight.Step(ref m, Key.J, Key.Dodge);
        Check(m.P2.Hp == 1000 && m.P2.DodgeLock > 0, "dodge");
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
        Check(m.P1.Hp < 1000 || m.P2.Hp < 1000, "AI engagement");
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
        return "OK: "+paths+" tap routes at center and both walls, launch, late cancel, aerial pursuit, wall recoil, clash, advantage, decay, parry, block, break, dodge, dash, tap, hold, stop, stride replay, pass, rear counter, 6 held routes, side switch, input buffer, manual route, kick timing, KO, timeout, AI and rewind";
    }
}
