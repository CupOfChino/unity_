using System;

namespace Duel.Core
{
    // A repeatable drill. Only distance matters, never the opponent's buttons or attack state.
    public sealed class PracticePartner : IDuelStrategy
    {
        enum Drill { Heavy, DoubleLight, Block, Special, Light }
        const int Range = 330, Prepare = 18, Rest = 30, GuardTime = 30;
        Drill next;
        int windup, rest, guard;
        bool secondLight;

        public Key Next(StrategyFrame m)
        {
            if (m.Training || m.Over || m.Knockout || m.Intro > 0 || m.Unmask > 0) return Key.None;
            var self = m.Self;
            if (m.Stop > 0) return self.Previous;

            // Start the left seat on the guard exercise so mirrors don't trade identical blows.
            int dx = m.Opponent.X - self.X;
            if (m.Frame == 0 && dx > 0) next = Drill.Block;
            if (self.Attacking)
                return secondLight && self.Confirm && !self.Chasing ? Key.J : Key.None;
            if (!self.Free)
            {
                windup = guard = 0;
                rest = 18;
                return Key.None;
            }

            if (guard > 0) { guard--; return Key.Guard; }
            if (rest > 0) { rest--; return Key.None; }
            if (windup == 0)
            {
                if (Math.Abs(dx) > Range)
                    return dx > 0 ? Key.Right : Key.Left;
                // Commit here. A player who steps back during the pause can punish a miss.
                windup = Prepare;
                return Key.None;
            }
            if (--windup > 0) return Key.None;

            var action = next;
            next = action == Drill.Light ? Drill.Heavy : action + 1;
            rest = Rest;
            secondLight = action == Drill.DoubleLight;
            switch (action)
            {
                case Drill.Heavy: return self.Stamina >= 10 ? Key.K : Key.J;
                case Drill.Block: guard = GuardTime - 1; return Key.Guard;
                case Drill.Special: return self.Stamina >= 15 ? Key.L : Key.J;
                default: return Key.J;
            }
        }
    }
}
