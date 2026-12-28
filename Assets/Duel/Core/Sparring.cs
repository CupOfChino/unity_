using System;

namespace Duel.Core
{
    // Reads the previous completed frame and only emits the same buttons as a player.
    public struct Sparring
    {
        uint random;
        int ticks, dashTicks;
        Key held, dash;
        public Sparring(uint seed)
        {
            random = seed; ticks = dashTicks = 0; held = dash = 0;
        }

        int Roll(int n)
        {
            random = unchecked(random * 1664525u + 1013904223u);
            return (int)((random >> 8) % n);
        }

        Key DoubleTap(Key dir)
        {
            dash = dir;
            dashTicks = 3;
            return held = 0;
        }

        public Key Next(Match m)
        {
            if (m.Training || m.Over || m.Knockout) return 0;
            Fighter self = m.P2, other = m.P1;
            if (self.Stunned || self.Mode == Motion.Recoil || self.Mode == Motion.Block)
            {
                // Release the previous attack so a fresh press after the bind can counter.
                dashTicks = ticks = 0;
                return held = 0;
            }
            if (m.Stop > 0)
            {
                if (self.Confirm) ticks = 0;
                return held;
            }
            if (dashTicks > 0)
            {
                dashTicks--;
                if (dashTicks == 0) ticks = 4 + Roll(4);
                return held = dashTicks == 1 ? Key.None : dash;
            }
            if (--ticks > 0) return held;

            ticks = 7 + Roll(7);
            int d = Math.Abs(self.X - other.X);
            var forward = self.X < other.X ? Key.Right : Key.Left;
            var away = self.X < other.X ? Key.Left : Key.Right;
            int roll = Roll(100);
            if (self.Attacking)
            {
                if (self.Confirm && !self.Move.Ender && roll < 82)
                    return held = roll < 29 ? Key.J : roll < 56 ? Key.K : Key.L;
                return held = 0;
            }
            if (self.Crossed && self.Age < 8) { ticks = 2; return held = 0; }
            if (self.Riposte > 0 && d < 805)
            {
                if (roll < 73) return held = roll < 46 ? Key.J : Key.K;
                return held = roll < 87 ? Key.Guard : Key.Dodge | away;
            }
            if (other.Attacking && !other.Spent && d < 495 && roll < 32)
                return held = roll < 9 ? Key.Dodge | forward : roll < 16 ? Key.Dodge | away : Key.Guard;

            int wall = self.X < other.X ? self.X - Fight.Left : Fight.Right - self.X;
            if (self.Free && d < 392 && wall > 430 && roll < 13) return DoubleTap(away);
            if (self.Free && d > 650 && roll < 74) return DoubleTap(forward);
            if (d > 675 || (d > 392 && roll < 27)) return held = forward;
            if (d < 410 && roll > 89) return held = away;
            if (d < 410 && roll > 79) return held = Key.Guard;
            return held = d <= 380 && roll < 46 ? Key.J : d < 586 && roll < 70 ? Key.K : Key.L;
        }
    }
}
