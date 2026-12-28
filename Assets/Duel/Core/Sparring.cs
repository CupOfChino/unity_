using System;

namespace Duel.Core
{
    // Decisions are held for a short interval. Only the previous completed frame is observed.
    public struct Sparring
    {
        uint random;
        int ticks;
        Key held;
        public Sparring(uint seed) { random = seed; ticks = 0; held = 0; }
        int Roll(int n)
        {
            random = unchecked(random * 1664525u + 1013904223u);
            return (int)((random >> 8) % n);
        }

        public Key Next(Match m)
        {
            if (m.Training || m.Over) return 0;
            if (m.Stop > 0 || --ticks > 0) return held;

            Fighter self = m.P2, other = m.P1;
            ticks = 8 + Roll(9);
            int d = Math.Abs(self.X - other.X);
            var forward = self.X < other.X ? Key.Right : Key.Left;
            var away = self.X < other.X ? Key.Left : Key.Right;
            int roll = Roll(100);
            if (self.Stunned) return held = 0;
            if (self.Attacking)
            {
                if (self.Confirm && !self.Move.Ender && roll < 77)
                    return held = roll < 27 ? Key.J : roll < 50 ? Key.K : Key.L;
                return held = 0;
            }
            if (other.Attacking && !other.Spent && d < 350 && roll < 41)
                return held = roll < 10 ? Key.Dodge | away : Key.Guard;
            if (d > 404) return held = forward;
            if (d > 271 && roll < 48) return held = forward;
            if (roll > 89) return held = away;
            if (roll > 78) return held = Key.Guard;
            ticks = 13 + Roll(9);
            return held = d < 260 && roll < 39 ? Key.J : roll < 61 ? Key.K : Key.L;
        }
    }
}
