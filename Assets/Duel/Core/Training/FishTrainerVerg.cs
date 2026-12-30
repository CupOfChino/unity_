#define DUL9
// Public training opponent from the third Boss tournament. Based on FishBossVerg.
using System;

namespace Duel.Core.Training
{
    // Boss Vergilius: armoured K strings, Drown branch, early Baptism, and a boss-grade guard/prediction shell.
    public sealed class FishTrainerVerg : IDuelStrategy
    {
        int dashes, reads, guardUntil, guardReady;
        int openingHold;
        bool openingDecided;
        int quarterStanceUntil;
        int lastProactiveDodge = -100;
        bool seeded;
        Key dash;
        uint rng = 0x85EBCA6Bu;
        AirTactics air = new AirTactics(47);

        int Roll(int n)
        {
            rng = unchecked(rng * 1664525u + 1013904223u);
            return (int)((rng >> 8) % (uint)n);
        }

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        static int ReadDistance(in StrategyFrame m)
        {
            var seen = m.Opponent;
            int dx = seen.X - m.Self.X, gap = Math.Abs(dx);
            int frames = m.Frame - m.OpponentFrame;
            if (frames <= 0 || seen.Airborne || m.Self.Airborne) return gap;
            int speed;
            if (seen.Mode == Motion.Dash)
            {
                frames = Math.Min(frames, Math.Max(0, seen.Length - seen.Age - 1));
                speed = Fight.DashSpeed;
            }
            else if (seen.Mode == Motion.Walk && !seen.Supplying)
                speed = seen.Direction != seen.Face ? Fight.BackSpeed : seen.Running ? Fight.RunSpeed : Fight.WalkSpeed;
            else return gap;
            int travel = frames * speed * (100 + seen.Speed) / 100;
            if (dx * seen.Direction < 0) return Math.Max(Fight.Gap, gap - travel);
            int room = seen.Direction > 0 ? Fight.Right - seen.X : seen.X - Fight.Left;
            return gap + Math.Min(room, travel);
        }

        static int ThreatGap(in Fighter self, in Fighter b, int age, int d)
        {
            int wind = b.Move.Wind;
            if (wind <= 0) return d;
            int steps = wind - wind / 2;
            if (steps <= 0) return d;
            int from = Clamp(b.Age - wind / 2, 0, steps);
            int to = Clamp(age - wind / 2, 0, steps);
            int extra = b.Move.Travel * (to - from) / steps;
            if (b.IsRien)
            {
                int type = b.R.Index < 0 ? 1 : b.R.Index / 3;
                int[] fwd = { 155, 445, 265 };
                if (b.R.Dir > 0) extra += fwd[type] * to / Math.Max(1, wind);
                else if (b.R.Dir < 0) extra -= fwd[type] * to / Math.Max(1, wind);
            }
            bool toward = (self.X - b.X) * b.Face > 0;
            return toward ? Math.Max(Fight.Gap, d - extra) : d + extra;
        }

        static bool Recovering(in Fighter b, int age)
        {
            if (!b.Attacking) return false;
            return age >= b.Move.Wind + b.Move.Active;
        }

        Key Confirm(in StrategyFrame m)
        {
            Fighter a = m.Self;
            if (a.ManualStep > 0)
            {
                if (a.FullRoute || !AirTactics.CanLink(m, MoveBook.Manual(a.Manual, a.ManualStep))) return Key.None;
                if (a.Manual == Route.InternalBleed && a.ManualStep == 1)
                {
                    var drown = a.Kit.Branch(a.Skill);
                    if (drown != null && a.Stamina >= drown.Cost) return drown.Chord;
                }
                return a.RouteKey;
            }
            if (a.Move.Ender) return Key.None;
            if (a.Skill == Skill.Scorch)
            {
                var silence = a.Kit.Branch(Skill.Scorch);
                if (silence != null && a.Stamina >= silence.Cost) return silence.Chord;
                return a.RouteKey;
            }
            if (a.Skill == Skill.Burn)
                return a.Stamina >= 15 ? Key.L : Key.K;
            var branch = a.Kit.Branch(a.Skill);
            if (branch != null && a.Stamina >= branch.Cost) return branch.Chord;
            return a.RouteKey;
        }

        public Key Next(StrategyFrame m)
        {
            Fighter a = m.Self, b = m.Opponent;
            // The competition entry sat out free training. This copy is a sparring partner too.
            if (m.Over || m.Knockout) return Key.None;
            if (m.Frame == 0)
            {
                dashes = reads = guardUntil = guardReady = 0;
                openingHold = 0;
                openingDecided = false;
                quarterStanceUntil = 0;
                lastProactiveDodge = -100;
            }
            if (!seeded)
            {
                seeded = true;
                // Use a different fixed opening rhythm on flat edge starts.
                if (!m.Platforms && Math.Min(a.X, Fight.Width - a.X) <= Fight.Left)
                    rng = 0x27D4EB2Fu;
            }
            int d = ReadDistance(m);
            int lag = m.Frame - m.OpponentFrame;
            int oppAge = b.Age + lag;
            Key front = a.X < b.X ? Key.Right : Key.Left;
            Key back = a.Face > 0 ? Key.Left : Key.Right;
            Key away = a.X < b.X ? Key.Left : Key.Right;

            if (m.Unmask > 0) { dashes = 0; guardUntil = 0; return Key.None; }
            if (m.Intro > 0)
            {
                dashes = 0;
                if (m.Intro == 1 && !a.Airborne && m.IntroSide < 0 && a.Free)
                {
                    guardUntil = m.Frame + 32;
                    return Key.Guard;
                }
                return Key.None;
            }

            if (a.CanEscape(b) && !a.EscapeQueued && !b.Spent)
            {
                dashes = 0; guardUntil = 0;
                return Key.Guard;
            }
            if (!openingDecided && m.Frame == 0)
            {
                openingDecided = true;
                bool quarter = Math.Abs(b.X - a.X) <= 2100;
                openingHold = b.Role == Role.Val ? (quarter ? 20 : 0)
                    : b.Role == Role.Verg ? (quarter ? 10 : 0) : (quarter ? 40 : 22);
                quarterStanceUntil = quarter && b.Role != Role.Rien ? 120 : 0;
            }
            if (m.Frame < openingHold && a.Free) return Key.Guard;
            if (m.Frame < quarterStanceUntil && a.Free && !a.Airborne && b.Role != Role.Rien && d < 950 &&
                !b.Stunned && !b.Staggered && !b.Protected &&
                !Recovering(b, oppAge) && !(b.Attacking && b.Spent))
            {
                dashes = 0; guardUntil = 0;
                return Key.Guard;
            }
            bool ready = a.Confirm;
#if DUL9
            if (a.IsSuper && !a.FullRoute) ready = a.LinkReady;
#endif
            if (ready && m.Stop == 3)
            {
                Key chain = Confirm(m);
                if (chain != Key.None) { dashes = 0; guardUntil = 0; }
                return chain;
            }
            if (m.Stop > 0)
                return a.Mode == Motion.Block && guardUntil > 0 ? Key.Guard : Key.None;
            if (a.IsSuper) return Key.None;

            if ((a.Airborne || a.OnPlatform || b.Airborne || b.OnPlatform) &&
                air.Decide(m, out Key movement))
            { dashes = 0; guardUntil = 0; return movement; }

            if (a.Free && b.IsRien && !b.Protected && !b.Stunned && !b.Staggered &&
                !b.Attacking && !Recovering(b, oppAge) && d >= 450 && d <= 820 &&
                a.Stamina >= 30 && a.DodgeLock == 0 && !a.EyeHot &&
                m.Frame - lastProactiveDodge > 55)
            {
                lastProactiveDodge = m.Frame;
                dashes = 0;
                return front | Key.Dodge;
            }

            bool threatened = false;
            bool enemySuper = b.IsSuper && !b.Transforming;
            if (!b.Protected && !b.Transforming && b.Hp > 0)
            {
                if (b.IsRien)
                {
                    if (((b.Attacking && !b.Spent) || b.IsSuper) && d <= 1300) threatened = true;
                }
                else if (b.Attacking && !b.Spent)
                {
                    int end = b.Move.Wind + b.Move.Active + 1;
                    if (oppAge <= end && b.Move.Wind - oppAge <= 3)
                    {
                        int gap = ThreatGap(a, b, oppAge, d);
                        if (gap <= b.Move.Reach + 130) threatened = true;
                    }
                }
            }
            if (enemySuper) threatened = true;
            if (enemySuper && a.Free && !a.Airborne && a.Stamina >= 8)
            {
                dashes = 0; guardUntil = 0;
                return Key.Guard;
            }
            if (threatened)
            {
                guardUntil = 0;
                if (a.Mode == Motion.Guard || a.Mode == Motion.Block) { dashes = 0; return Key.Guard; }
                if (a.Attacking && !a.Confirm && !a.IsSuper && !a.Move.Ender &&
                    a.DodgeLock == 0 && a.Stamina >= 30 && a.Age < a.Move.Wind &&
                    !(a.RouteKey == Key.K && a.Age > a.Move.Wind / 2))
                {
                    dashes = 0;
                    return Key.Dodge;
                }
                if (a.Free || (a.Mode == Motion.Dash && a.Age >= 2))
                {
                    dashes = 0;
                    reads++;
                    bool canDodge = a.Stamina >= 27 && a.DodgeLock == 0 &&
                        (!a.Airborne || !a.AirDodgeUsed) && !(b.IsRien && b.Attacking && b.R.Index < 0);
                    if (canDodge && (reads % 3 != 1 || b.IsSuper))
                        return front | Key.Dodge;
                    return Key.Guard;
                }
            }
            if (a.Mode == Motion.Block) { dashes = 0; return Key.Guard; }
            if (guardUntil > 0)
            {
                if (m.Frame < guardUntil && a.Free)
                {
                    if (a.Mode == Motion.Guard && b.IsRien && b.IsSuper && a.Stamina < 20 &&
                        a.DodgeLock == 0 && a.Stamina >= 20)
                        return front | Key.Dodge;
                    dashes = 0;
                    return Key.Guard;
                }
                guardUntil = 0;
            }
            if (a.Mode == Motion.Evade)
            {
                if (a.EarlyCounter && d < 850 && a.Stamina >= 5)
                {
                    dashes = 0;
                    return Key.J;
                }
                return Key.None;
            }
            if (a.Free && a.EarlyCounter && d < 820 && a.Stamina >= 5)
            {
                dashes = 0;
                return Key.J;
            }

            if (a.Free && a.CanResupply && !b.Staggered && (a.ResupplyTicks > 0 || d > 1050))
            {
                dashes = 0; guardUntil = 0;
                return a.SpecialUsed ? Key.None : Key.Special | back;
            }

            bool ripe = a.Riposte > 1;
            int bonus = ripe ? 370 : 0;
            bool blood = a.Transformed;

            if (!blood && a.Charged && !a.Airborne && a.Free)
            {
                dashes = 0; guardUntil = 0;
                return back | Key.J;
            }
            if (blood && a.Charged && !a.Airborne && a.Stamina >= a.Kit.Ultimate.Cost &&
                d <= 740 + bonus &&
                (b.Staggered || b.Stunned || b.Mode == Motion.Recoil || b.Mode == Motion.Block ||
                 Recovering(b, oppAge) ||
                 (!b.Attacking && !b.Protected && (b.Mode != Motion.Guard || b.Stamina < 26))))
            {
                dashes = 0; guardUntil = 0;
                return back | Key.J;
            }

            if (!a.Free && !(a.Mode == Motion.Dash && a.Age >= 2)) return Key.None;

            if (dashes > 0)
            {
                dashes--;
                return dashes == 0 ? dash : Key.None;
            }

            if (b.Protected && b.Protection > 6)
            {
                dashes = 0;
                return d > 420 ? front : Key.None;
            }
            bool dodging = b.Mode == Motion.Evade && b.InvulnerableFrames - oppAge > 0;
            if (dodging)
            {
                dashes = 0;
                return d > 520 ? front : Key.None;
            }

            int jmax = (blood ? 532 : 392) + bonus;
            int kmax = (blood ? 700 : 604) + bonus;
            int lmax = (blood ? 1055 : 682) + bonus;
            if (!a.Airborne && b.Airborne && Math.Abs(a.Y - b.Y) > 90)
            {
                dashes = 0;
                if (d <= jmax && Math.Abs(a.Y - b.Y) < 155 && !b.Rising && a.Stamina >= 5)
                    return Key.J;
                return d > 360 ? front : Key.None;
            }

            if (b.Staggered)
            {
                int remain = b.Length - oppAge;
                if (remain > 3)
                {
                    if (d <= lmax && a.Stamina >= 15)
                    {
                        dashes = 0; guardUntil = 0;
                        return Key.L;
                    }
                    if (d <= kmax && a.Stamina >= 10)
                    {
                        dashes = 0; guardUntil = 0;
                        return Key.K;
                    }
                    if (d <= jmax && a.Stamina >= 5)
                    {
                        dashes = 0; guardUntil = 0;
                        return Key.J;
                    }
                    if (a.Free && d > 700 && d < 1250 && remain > 15 && a.Stamina >= 38)
                        return StartDash(front);
                    if (d > 300) return front;
                    return Key.None;
                }
            }

            if (d > 830 + bonus)
            {
                if (a.Free && d > 920 && a.Stamina > 38 && a.TapTime == 0)
                    return StartDash(front);
                return front;
            }

            if (!ripe && a.Stamina < 15 && !b.Stunned && !Recovering(b, oppAge))
            {
                if (d <= jmax && a.Stamina >= 5) return Key.J;
                if (d < 480 && a.Stamina < 10 && a.X > 430 && a.X < 3370) return away;
                if (d > jmax) return front;
            }

            if (a.Free && b.IsRien && m.Frame >= guardReady && d < 560 && a.Stamina >= 24 &&
                !b.Staggered && !b.Stunned && !Recovering(b, oppAge) && !(b.Attacking && b.Spent))
            {
                guardUntil = m.Frame + 8 + Roll(4);
                guardReady = guardUntil + 1 + Roll(4);
                dashes = 0;
                return Key.Guard;
            }
            int guardChance = blood ? 24 : 32;
            int guardRange = blood ? 430 : 350;
            if (!b.IsRien && a.Free && d < guardRange && a.Stamina >= 24 && Roll(100) < guardChance)
            {
                guardUntil = m.Frame + 5 + Roll(5);
                dashes = 0;
                return Key.Guard;
            }

            int roll = Roll(100);
            if (!blood)
            {
                if (d <= jmax && a.Stamina >= 5)
                {
                    if (a.Stamina >= 10 && (b.IsRien ? roll < 82 : roll < 34)) return Key.K;
                    return Key.J;
                }
                if (d <= kmax && a.Stamina >= 10)
                {
                    if (roll < 18 && d > 560) return Key.L;
                    return Key.K;
                }
                if (d <= lmax && a.Stamina >= 15) return Key.L;
            }
            else
            {
                if (d <= jmax && a.Stamina >= 5)
                {
                    if (a.Stamina >= 10 && (b.IsRien ? roll < 72 : roll < 18)) return Key.K;
                    return Key.J;
                }
                if (d <= kmax && a.Stamina >= 10 && roll < 72) return Key.K;
                if (d <= lmax && a.Stamina >= 15) return Key.L;
            }
            if (a.Stamina < 10) return d < 950 ? front : Key.None;
            return front;
        }

        Key StartDash(Key dir)
        {
            dash = dir;
            dashes = 2;
            guardUntil = 0;
            return dir;
        }
    }
}
