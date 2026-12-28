using System;

namespace Duel.Core
{
    // Score is presentation-only. No rank is read by damage, resources, input or AI.
    public struct Style
    {
        public const int Step = 60, MaxRank = 6;
        public int Points, Grace, Pulse, Best;
        Skill lastOpener;
        bool repeated;
        public int Rank => Points / Step;

        public void Tick()
        {
            if (Pulse > 0) Pulse--;
            if (Grace > 0) Grace--;
            else if (Points > 0) Points--;
            if (Points == 0) lastOpener = Skill.None;
        }

        public void Earn(int amount)
        {
            int old = Rank;
            Points = Math.Min(MaxRank * Step + Step - 1, Points + amount);
            Best = Math.Max(Best, Rank);
            Grace = 135;
            if (Rank > old) Pulse = 14;
        }

        public void Hit(Fighter source)
        {
            if (!source.Chasing)
            {
                repeated = lastOpener == source.Skill;
                lastOpener = source.Skill;
            }
            int gain = 28 + (source.Chasing ? 14 : 0) + (source.Lunging ? 22 : 0);
            if (source.Move.Ender) gain += 52;
            Earn(repeated ? gain / 2 : gain);
        }

        public void Hurt()
        {
            Points = Points * 2 / 3;
            Pulse = 0;
        }
    }

    public partial struct Fighter
    {
        public int InvulnerableFrames => Kit.IFrames;
        public bool Dodging => Mode == Motion.Evade && Age >= 1 && Age <= InvulnerableFrames;
        public bool EarlyCounter => Mode == Motion.Evade && Age >= 11 &&
            (Perfect || (Crossed && !CancelledAttack));
        public bool Staggered => Mode == Motion.Stagger;
        public bool Protected => Protection > 0 || Mode == Motion.Escape;
        public bool CanBeChained => Stunned && !Staggered && !Protected && Hp > 0;

        public bool CanEscape(Fighter attacker) =>
            EscapeReady && Stunned && !Protected && !Staggered && Hp > 0 && attacker.Combo >= 3 &&
            attacker.Attacking && !attacker.IsSuper && ((attacker.Confirm && !attacker.Move.Ender &&
            attacker.Age <= attacker.LinkEnd) || (attacker.Chasing && !attacker.Spent));

        public int CancelCost
        {
            get
            {
                if (!Attacking || Move.Ender || IsSuper) return 0;
                if (Age < Move.Wind)
                {
                    // The first half of a heavy wind-up is a feint. Commit before travel.
                    if (RouteKey == Key.K && Age > Move.Wind / 2) return 0;
                    return 25;
                }
                if (Age < Move.Wind + Move.Active || !Spent) return 0;
                return Confirm ? 30 : 40;
            }
        }
    }

    public static partial class Fight
    {
        public const int MaxHp = 3000, StaggerPercent = 20;
        public const int LoadLimit = MaxHp * StaggerPercent / 100, LoadDelay = 60, LoadDecay = 8;
        public const int DamagePercent = 50;
        public const int DashCost = 8, EvadeCost = 20, StunLimit = 120;
        public const int ActionBuffer = 11, GuardWindow = 5;
        public const int StaggerTime = 52, StaggerDistance = 1020, SafeTime = 18;
        const int EscapeTime = 16;

        static Key Button(Key keys) => (keys & Key.L) != 0 ? Key.L :
            (keys & Key.K) != 0 ? Key.K : keys & Key.J;

        public const int RestDelay = 12;
        static void RestAfterSpend(ref Fighter f)
        {
            f.RegenDelay = RestDelay;
            f.RegenAge = 0;
        }

        static bool Pay(ref Fighter f, int cost)
        {
            if (f.Stamina < cost) return false;
            if (cost > 0)
            {
                f.Stamina -= cost;
                RestAfterSpend(ref f);
            }
            return true;
        }

        static void Recover(ref Fighter f)
        {
            f.Style.Tick();
            if (f.LoadQuiet > 0) f.LoadQuiet--;
            else if (f.Load > 0 && !f.Staggered)
            {
                f.LoadCarry += LoadDecay;
                f.Load -= f.LoadCarry / Rate;
                f.LoadCarry %= Rate;
            }
            if (f.Protection > 0) f.Protection--;
            if (f.RegenDelay > 0) { f.RegenDelay--; return; }
            // Ramp with time since spending. Held guard cannot bank the acceleration.
            bool guard = f.Mode == Motion.Guard || f.Mode == Motion.Block;
            f.RegenAge = guard ? 0 : Math.Min(Rate, f.RegenAge + 1);
            if (f.Stamina >= 100) return;
            int rate = 30 + f.RegenAge / 2;
            if (f.Mode == Motion.Guard) f.RegenFraction += 6;
            else if (f.Mode == Motion.Idle || f.Mode == Motion.Walk) f.RegenFraction += rate;
            else if (f.Stunned || f.Mode == Motion.Recoil || f.Mode == Motion.Escape ||
                     (f.Attacking && f.Age >= f.Move.Wind + f.Move.Active + 2))
                f.RegenFraction += rate / 2;
            else return;
            f.Stamina += f.RegenFraction / Rate;
            f.RegenFraction %= Rate;
        }

        // Test the live blade before a side swap moves the dodger behind the source.
        // One refund per dodge, including when the blade remains active for several ticks.
        static bool NarrowEscape(ref Fighter f, Fighter other, int facing)
        {
            if (!f.Dodging || f.Protection > 0 || f.Perfect || !other.Active) return false;
            int reach = other.Move.Reach;
            bool blade = other.Face == -facing && Math.Abs(other.X - f.X) <= reach;
            // An actual swing must intersect the body or the exact place it just vacated.
            // Cancel into empty space and crossing a mere wind-up give no perfect reward.
            int toEcho = (f.EvadeOrigin - other.X) * other.Face;
            if (!blade && (toEcho < 0 || toEcho > reach)) return false;
            f.Perfect = true;
            GainPower(ref f);
            f.Stamina = Math.Min(100, f.Stamina + 8);
            f.Style.Earn(f.CancelledAttack ? 90 : 32);
            f.Riposte = 34 - f.Age;
            if (f.Kit.Evasion != null) f.RabbitTime = 48 - f.Age;
            return true;
        }

        static void Evade(ref Fighter f, int dir)
        {
            f.RabbitTime = 0;
            bool cancel = f.Attacking;
            Enter(ref f, Motion.Evade, 20);
            f.CancelledAttack = cancel;
            f.EvadeOrigin = f.X;
            f.Direction = dir == 0 ? -f.Face : dir;
            f.DodgeLock = 46;
            f.Buffer = 0;
        }

        static int Impact(Skill skill)
        {
            if (skill == Skill.Silence) return 55;
            if (MoveBook.Get(skill).Ender) return 50;
            if (skill == Skill.Cut || skill == Skill.Scorch) return 10;
            if (skill == Skill.Point || skill == Skill.Burn) return 20;
            return 15;
        }

        static void AdvanceRecovery(ref Fighter f)
        {
            // Stagger has its own finite timer. A bonus hit ends it immediately.
            bool limit = f.Stunned && !f.Staggered && ++f.StunTicks >= StunLimit;
            if (limit || (f.Length > 0 && f.Age >= f.Length))
            {
                if (limit || f.Staggered) f.Protection = SafeTime;
                if (f.Staggered) f.Load = f.LoadCarry = 0;
                Enter(ref f, Motion.Idle);
            }
            if (!f.Stunned) f.StunTicks = 0;
        }

        static void PushAway(ref Fighter f, int direction, int distance)
        {
            f.Drift = new Impulse(direction * distance, EscapeTime - 1, 0, f.Drift.Height);
            Enter(ref f, Motion.Escape, EscapeTime);
            f.Face = -direction;
            f.EscapeQueued = false;
            f.Buffer = 0;
            f.RabbitTime = f.TapTime = f.Riposte = f.Combo = f.StunTicks = f.GuardBuffer = 0;
        }

        static void GrantShield(ref Fighter f, int value)
        {
            if (f.Kit.Barrier) f.Shield = Math.Max(f.Shield, value);
        }

        static Feedback Escape(ref Match m, bool first)
        {
            ref Fighter a = ref m.P1;
            ref Fighter b = ref m.P2;
            int side = a.X < b.X ? 1 : -1;
            int roomA = side > 0 ? a.X - Left : Right - a.X;
            int roomB = side > 0 ? Right - b.X : b.X - Left;
            int pushA = Math.Min(roomA, 400 + Math.Max(0, 400 - roomB));
            int pushB = Math.Min(roomB, 800 - pushA);
            if (first) { a.EscapeReady = false; GrantShield(ref a, 60); }
            else { b.EscapeReady = false; GrantShield(ref b, 60); }
            PushAway(ref a, -side, pushA);
            PushAway(ref b, side, pushB);
            m.Stop = 6;
            return new Feedback { Kind = Contact.Escape, Source = first ? 1 : -1,
                X = first ? a.X : b.X, Direction = first ? side : -side };
        }
    }
}
