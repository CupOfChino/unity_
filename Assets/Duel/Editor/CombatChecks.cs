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

    public static string Run()
    {
        var m = Close();
        var e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 0 && m.P1.Future == 1 && m.P1.Hp == 1000, "clash");
        for (int i = 0; i < 17; i++) Fight.Step(ref m, 0, 0);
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
        Check(m.P1.X==start-14,"retreat pace");
        m = Match.New();
        Fight.Step(ref m, Key.Right, 0);
        Fight.Step(ref m, 0, 0);
        Fight.Step(ref m, Key.Right, 0);
        Check(m.P1.Mode == Motion.Dash && m.P1.X==Fight.Width/2-640+18+48, "dash");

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
            paths+=Routes(test,MoveBook.First(test.P1.Role,key),key,1);
        }
        return "OK: "+paths+" tap routes, clash, advantage, decay, parry, block, break, dodge, dash, 6 held routes, side switch, input buffer, manual route, kick timing, KO, timeout, AI and rewind";
    }
}
