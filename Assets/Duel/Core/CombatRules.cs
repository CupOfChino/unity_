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
        public bool Dodging => Mode == Motion.Evade && Age >= 1 && Age <= 10;
        public bool Staggered => Mode == Motion.Stagger;
        public bool Protected => Protection > 0 || Mode == Motion.Escape;

        public bool CanEscape(Fighter attacker) =>
            EscapeReady && Stunned && !Protected && !Staggered && Hp > 0 && attacker.Combo >= 3 &&
            attacker.Attacking && ((attacker.Confirm && !attacker.Move.Ender &&
            attacker.Age <= attacker.Move.Wind + 10) || (attacker.Chasing && !attacker.Spent));

        public int CancelCost
        {
            get
            {
                if (!Attacking || Move.Ender) return 0;
                if (Age < Move.Wind) return 25;
                if (Age < Move.Wind + Move.Active || !Spent) return 0;
                return Confirm ? 30 : 40;
            }
        }
    }

    public static partial class Fight
    {
        public const int DashCost = 8, EvadeCost = 20, LoadLimit = 100, StunLimit = 120;
        public const int StaggerTime = 52, StaggerDistance = 1020, SafeTime = 18;
        const int EscapeTime = 16;

        static Key Button(Key keys) => (keys & Key.L) != 0 ? Key.L :
            (keys & Key.K) != 0 ? Key.K : keys & Key.J;

        static bool Pay(ref Fighter f, int cost)
        {
            if (f.Stamina < cost) return false;
            if (cost > 0)
            {
                f.Stamina -= cost;
                f.RegenDelay = 30;
            }
            return true;
        }

        static void Recover(ref Fighter f)
        {
            f.Style.Tick();
            if (f.Protection > 0) f.Protection--;
            if (f.RegenDelay > 0) f.RegenDelay--;
            if (f.Stamina >= 100) return;
            if (f.RegenDelay > 0) return;
            else if (f.Mode == Motion.Guard) f.RegenFraction += 6;
            else if (f.Mode == Motion.Idle || f.Mode == Motion.Walk) f.RegenFraction += 18;
            else return;
            f.Stamina += f.RegenFraction / Rate;
            f.RegenFraction %= Rate;
        }

        // Test the live blade before a side swap moves the dodger behind the source.
        // One refund per dodge, including when the blade remains active for several ticks.
        static bool NarrowEscape(ref Fighter f, Fighter other, int facing)
        {
            if (!f.Dodging || f.Protection > 0 || f.Perfect || !other.Active ||
                other.Face != -facing || Math.Abs(other.X - f.X) > other.Move.Reach) return false;
            f.Perfect = true;
            f.Stamina = Math.Min(100, f.Stamina + 8);
            f.Style.Earn(32);
            return true;
        }

        static void Evade(ref Fighter f, int dir)
        {
            Enter(ref f, Motion.Evade, 20);
            f.Direction = dir == 0 ? -f.Face : dir;
            f.DodgeLock = 46;
            f.Buffer = 0;
        }

        static int Impact(Skill skill)
        {
            if (skill == Skill.Silence) return LoadLimit;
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
                Enter(ref f, Motion.Idle);
            }
            if (!f.Stunned) f.Load = f.StunTicks = 0;
        }

        static void PushAway(ref Fighter f, int direction, int distance)
        {
            f.Drift = new Impulse(direction * distance, EscapeTime - 1, 0, f.Drift.Height);
            Enter(ref f, Motion.Escape, EscapeTime);
            f.Face = -direction;
            f.EscapeQueued = false;
            f.Buffer = 0;
            f.TapTime = f.Riposte = f.Combo = f.Load = f.StunTicks = 0;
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
            if (first) a.EscapeReady = false;
            else b.EscapeReady = false;
            PushAway(ref a, -side, pushA);
            PushAway(ref b, side, pushB);
            m.Stop = 6;
            return new Feedback { Kind = Contact.Escape, Source = first ? 1 : -1,
                X = first ? a.X : b.X, Direction = first ? side : -side };
        }
    }
}
