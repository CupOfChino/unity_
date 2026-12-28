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
        for (uint seed = 1; seed <= rounds; seed++)
        {
            var a = new Sparring(1663 + seed * 13);
            var b = new Sparring(743 + seed * 17);
            var m = Match.New(seed % 2 == 1);
            replay.Clear();
            while (!m.Over && !m.Knockout)
            {
                // Sparring reads the world from P2. Feed both bots the same pre-tick state.
                var reverse = m;
                reverse.P2 = m.P1;
                reverse.P1 = m.P2;
                var e = Fight.Step(ref m, a.Next(reverse), b.Next(m));
                if (m.Knockout) break;
                replay.Add(new Tick {
                    Low = (m.P1.Stamina < Fight.EvadeCost ? 1 : 0) + (m.P2.Stamina < Fight.EvadeCost ? 1 : 0),
                    Stamina = m.P1.Stamina + m.P2.Stamina,
                    Kind = e.Kind
                });
            }
            for (int i = 0; i < replay.Count; i++)
                periods[i < replay.Count / 2 ? 0 : 1].Record(i, replay);
        }
        Console.WriteLine($"{rounds} CPU rounds including hit-stop, excluding KO");
        Console.WriteLine("First half  " + periods[0]);
        Console.WriteLine("Second half " + periods[1]);
    }
}
