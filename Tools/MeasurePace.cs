using System;
using System.Collections.Generic;
using Duel.Core;

public static class PaceReport
{
    struct Tick
    {
        public int Low, Stamina;
        public Contact Kind;
    }
    sealed class Period
    {
        long frames, both, single, stamina, contacts, clashes;
        public void Record(int i, List<Tick> replay)
        {
            var sample = replay[i];
            frames++;
            if (sample.Low == 2) both++;
            single += sample.Low;
            stamina += sample.Stamina;
            if (sample.Kind != Contact.None) contacts++;
            if (sample.Kind == Contact.Clash) clashes++;
        }
        public override string ToString() =>
            $"{frames} ticks, mean stamina {stamina * .5 / frames:F2}, both below evade cost {both * 100.0 / frames:F2}%, " +
            $"per fighter {single * 50.0 / frames:F2}%, contacts/s {contacts * 60.0 / frames:F3}, clashes/s {clashes * 60.0 / frames:F3}";
    }
    public static void Run(int rounds)
    {
        var periods = new[]{new Period(), new Period()};
        var replay = new List<Tick>();
        int valReady=0, vergReady=0, attempts=0, repeats=0, staggers=0, timeouts=0;
        int transformed=0,afterWins=0,funerals=0,vergWins=0;
        int escapeVal=0,escapeVerg=0,roundsWithEscape=0;
        long frames=0;
        for (uint seed = 1; seed <= rounds; seed++)
        {
            var a = new Sparring(1663 + seed * 13);
            var b = new Sparring(743 + seed * 17);
            var views = new StrategyViews();
            var m = Match.New(seed % 2 == 1);
            replay.Clear();
            bool ready=false, otherReady=false, funeral=false;
            int casts=0;
            bool escaped=false;
            while (!m.Over && !m.Knockout)
            {
                views.Read(m,out var one,out var two);
                var e = Fight.Step(ref m,a.Next(one),b.Next(two));
                if(e.Kind==Contact.Escape)
                {
                    escaped=true;
                    if((e.Source>0?m.P1:m.P2).Role==Role.Val) escapeVal++;
                    else escapeVerg++;
                }
                if((e.Kind==Contact.Hit || e.Kind==Contact.Break) &&
                   (e.Source>0?m.P1:m.P2).Skill==Skill.FuneralEnd) funeral=true;
                if (m.Knockout) break;
                var val=seed%2==1?m.P2:m.P1;
                var verg=seed%2==1?m.P1:m.P2;
                ready |= val.EnergyCount==Fight.MaxEnergy;
                otherReady |= verg.EnergyCount==Fight.MaxEnergy;
                if (m.Intro>0 && m.IntroSide==(seed%2==1?-1:1) && m.Intro==val.Kit.Ultimate.Intro) casts++;
                if ((e.Kind==Contact.Hit || e.Kind==Contact.Break) && (e.Source>0?m.P2:m.P1).Staggered)
                    staggers++;
                replay.Add(new Tick {
                    Low = (m.P1.Stamina < PlatformEffects.EyeCost(m.P1,Fight.EvadeCost) ? 1 : 0) + (m.P2.Stamina < PlatformEffects.EyeCost(m.P2,Fight.EvadeCost) ? 1 : 0),
                    Stamina = m.P1.Stamina + m.P2.Stamina,
                    Kind = e.Kind
                });
            }
            Fighter guide=seed%2==1?m.P1:m.P2;
            bool won=guide.Hp>(seed%2==1?m.P2:m.P1).Hp;
            if(won) vergWins++;
            if(guide.Transformed) { transformed++; if(won) afterWins++; }
            if(escaped) roundsWithEscape++;
            if(funeral) funerals++;
            if(ready) valReady++;
            if(otherReady) vergReady++;
            if(casts>0) attempts++;
            if(casts>1) repeats++;
            if(!m.Knockout) timeouts++;
            frames+=m.Frame;
            for (int i = 0; i < replay.Count; i++)
                periods[i < replay.Count / 2 ? 0 : 1].Record(i, replay);
        }
        Console.WriteLine($"{rounds} CPU rounds including hit-stop, excluding KO");
        Console.WriteLine($"Mean length {frames/(double)rounds/Fight.Rate:F2}s, timeouts {timeouts}, staggers {staggers/(double)rounds:F2} per match");
        Console.WriteLine($"Full before KO: Val {valReady}, Verg {vergReady}, matches with Execution {attempts}, multiple {repeats}");
        Console.WriteLine($"One-orb escapes: Val {escapeVal}, Verg {escapeVerg}, in {roundsWithEscape} matches, {(escapeVal+escapeVerg)/(double)rounds:F2} per match");
        Console.WriteLine($"Verg wins {vergWins}, transformed {transformed}, wins after shift {afterWins}, Funeral finishes {funerals}");
        Console.WriteLine("First half  " + periods[0]);
        Console.WriteLine("Second half " + periods[1]);
    }
}
