using System;

namespace Duel.Core
{
    // The difference of two cumulative samples preserves the exact distance, including
    // rounding. Horizontal motion eases out while the feet follow a separate parabola.
    public struct Impulse
    {
        int distance, lift, length, tick, initial;
        public Impulse(int signedDistance, int frames, int height = 0, int fromHeight = 0)
        {
            distance = signedDistance; length = frames; lift = height; tick = 0; initial = fromHeight;
        }

        public bool Moving => tick < length;
        public int Height => Moving ? (4 * lift * tick + initial * (length - tick)) * (length - tick) / (length * length) : 0;
        int Offset(int t) => distance * t * (2 * length - t) / (length * length);
        public int Next()
        {
            if (!Moving) return 0;
            int from = Offset(tick);
            tick++;
            return Offset(tick) - from;
        }
    }

    public struct Fighter
    {
        public Role Role;
        public Motion Mode;
        public Skill Skill;
        public int X, Face, Age, Length, Direction;
        public Impulse Drift;
        public int Riposte;
        public bool Chasing, Lunging;
        public int Hp, Posture, Quiet, Combo, Future, AdvantageTime;
        public int ParryLock, DodgeLock, Tap, TapTime, BufferTime;
        public bool Confirm, Spent, Perfect;
        public Key Previous, Buffer;
        public Move Move => MoveBook.Get(Skill);
        public bool Attacking => Mode == Motion.Attack;
        public bool Active => Attacking && !Spent && Age >= Move.Wind && Age < Move.Wind + Move.Active;
        public bool Invincible => Mode == Motion.Evade && Age >= 1 && Age <= 10;
        public bool Free => Mode == Motion.Idle || Mode == Motion.Walk || Mode == Motion.Guard;
        public bool Stunned => Mode == Motion.Stun || Mode == Motion.Broken;
        public static Fighter New(Role role, int x, int face) =>
            new Fighter {Role = role, X = x, Face = face, Hp = 1000, Posture = 100};
    }

    // A complete snapshot has value semantics. Rendering, sound and device polling live outside it.
    public struct Match
    {
        public Fighter P1, P2;
        public int Frame, Remaining, Stop;
        public bool Training;
        public bool Knockout => P1.Hp <= 0 || P2.Hp <= 0;
        public bool Over => Stop == 0 && (Knockout ? !P1.Drift.Moving && !P2.Drift.Moving : Remaining <= 0);
        public static Match New(bool swap = false, bool training = false) => new Match {
            P1 = Fighter.New(swap ? Role.Verg : Role.Val, Fight.Width/2 - (training ? 330 : 640), 1),
            P2 = Fighter.New(swap ? Role.Val : Role.Verg, Fight.Width/2 + (training ? 330 : 640), -1),
            Remaining = 99 * Fight.Rate, Training = training
        };
    }

    public struct Feedback
    {
        public Contact Kind;
        public bool Swing1, Swing2;
        public Skill Move1, Move2;
        public int Source, X, Direction;
    }

    public static class Fight
    {
        public const int Rate = 60, Width = 3800, Left = 225, Right = Width - Left, Gap = 202;

        public static Feedback Step(ref Match m, Key one, Key two)
        {
            var eventData = new Feedback();
            if (m.Over) return eventData;
            m.Frame++;
            ref Fighter a = ref m.P1;
            ref Fighter b = ref m.P2;
            // Finish the last launch before showing the result. No extra hit or input after KO.
            if (m.Knockout)
            {
                if (m.Stop > 0) m.Stop--;
                else { Slide(ref a); Slide(ref b); }
                return eventData;
            }
            Read(ref a, one);
            Read(ref b, two);
            if (m.Stop > 0) { m.Stop--; return eventData; }
            if (!m.Training) m.Remaining--;
            int facing = a.X < b.X ? 1 : -1;
            Advance(ref a, one, facing);
            Advance(ref b, two, -facing);
            Slide(ref a); Slide(ref b);
            // Only confirmed follow-ups chase. Both targets have already moved this tick.
            Chase(ref a, b);
            Chase(ref b, a);
            Separate(ref a, ref b, facing);
            eventData.Swing1 = a.Attacking && a.Age == a.Move.Wind;
            eventData.Swing2 = b.Attacking && b.Age == b.Move.Wind;
            eventData.Move1 = a.Skill;
            eventData.Move2 = b.Skill;
            int dist = Math.Abs(a.X - b.X);
            bool hit1 = a.Active && dist <= a.Move.Reach && !b.Invincible;
            bool hit2 = b.Active && dist <= b.Move.Reach && !a.Invincible;
            if ((hit1 || hit2) && Ready(a, dist) && Ready(b, dist))
            {
                eventData.Kind = Contact.Clash;
                eventData.X = (a.X + b.X) / 2;
                int delta = a.Move.Force + a.Future - b.Move.Force - b.Future;
                eventData.Source = Math.Sign(delta);
                Rebound(ref a, delta);
                Rebound(ref b, -delta);
                m.Stop = 7;
            }
            else if (hit1 || hit2)
            {
                eventData.Source = hit1 ? 1 : -1;
                m.Stop = hit1 ? Strike(ref a, ref b, ref eventData) : Strike(ref b, ref a, ref eventData);
            }
            if (!b.Stunned) a.Combo = 0;
            if (!a.Stunned) b.Combo = 0;
            if (m.Training && !b.Stunned) b.Hp = 1000;
            return eventData;
        }

        static void Read(ref Fighter f, Key held)
        {
            var down = held & ~f.Previous;
            f.Previous = held;
            var action = down & (Key.Attacks | Key.Dodge);
            if (action != 0) { f.Buffer = action; f.BufferTime = 11; }
            int tap = (down & Key.Left) != 0 ? -1 : (down & Key.Right) != 0 ? 1 : 0;
            if (tap == 0) return;
            if (f.Tap == tap && f.TapTime > 0 && f.Free && f.Hp > 0)
            {
                f.TapTime = 0;
                Enter(ref f, Motion.Dash, 10);
                f.Direction = tap;
            }
            else { f.Tap = tap; f.TapTime = 13; }
        }

        static void Enter(ref Fighter f, Motion mode, int duration = 0)
        {
            f.Mode = mode; f.Length = duration; f.Age = 0;
            f.Confirm = f.Spent = f.Perfect = f.Chasing = f.Lunging = false;
            f.Skill = Skill.None;
        }

        static void Start(ref Fighter f, Skill skill, bool follow = false)
        {
            Enter(ref f, Motion.Attack, MoveBook.Get(skill).Total);
            f.Skill = skill; f.Buffer = 0;
            f.Chasing = follow;
            f.Lunging = !follow && f.Riposte > 0;
            f.Riposte = 0;
        }

        static void Advance(ref Fighter f, Key held, int facing)
        {
            f.Age++;
            if (f.Length > 0 && f.Age >= f.Length) Enter(ref f, Motion.Idle);
            if (f.TapTime > 0) f.TapTime--;
            if (f.Riposte > 0) f.Riposte--;
            if (f.ParryLock > 0) f.ParryLock--;
            if (f.DodgeLock > 0) f.DodgeLock--;
            if (f.AdvantageTime > 0 && --f.AdvantageTime == 0) f.Future = 0;
            if (f.Quiet > 0) f.Quiet--;
            else if (f.Posture < 100 && f.Age % 2 == 0) f.Posture++;
            if (f.BufferTime == 0) f.Buffer = 0;
            else f.BufferTime--;
            int dir = ((held & Key.Right) != 0 ? 1 : 0) - ((held & Key.Left) != 0 ? 1 : 0);
            if (f.Attacking && f.Confirm && f.Age >= f.Move.Wind + 4 && f.Age <= f.Move.Wind + 10)
            {
                Skill branch = f.Move.Chain(f.Buffer != 0 ? f.Buffer : held);
                if (branch != 0) Start(ref f, branch, true);
            }

            if (f.Free || (f.Mode == Motion.Dash && f.Age >= 3 && f.Buffer != 0))
            {
                f.Face = facing;
                Skill open = MoveBook.First(f.Role, f.Buffer);
                if ((f.Buffer & Key.Dodge) != 0 && f.DodgeLock == 0)
                {
                    Enter(ref f, Motion.Evade, 20);
                    f.Direction = dir == 0 ? -f.Face : dir;
                    f.DodgeLock = 46; f.Buffer = 0;
                }
                else if (open != 0) Start(ref f, open);
                else if ((held & Key.Guard) != 0)
                {
                    if (f.Mode != Motion.Guard)
                    {
                        Enter(ref f, Motion.Guard);
                        f.Perfect = f.ParryLock == 0;
                        f.ParryLock = 24;
                    }
                }
                else
                {
                    var mode = dir == 0 ? Motion.Idle : Motion.Walk;
                    if (mode != f.Mode) Enter(ref f, mode);
                    f.Direction = dir;
                    f.X += dir * (dir == facing ? 18 : 14);
                }
            }
            if (f.Mode == Motion.Dash) f.X += f.Direction * 48;
            if (f.Mode == Motion.Evade && f.Age < 12) f.X += f.Direction * 30;
            if (f.Attacking && !f.Chasing)
            {
                var move = f.Move;
                int travel = move.Travel + (f.Lunging ? 370 : 0);
                int elapsed = f.Age - move.Wind / 2;
                int steps = move.Wind - move.Wind / 2;
                if (elapsed > 0 && elapsed <= steps)
                    f.X += f.Face * (travel * elapsed / steps - travel * (elapsed - 1) / steps);
            }
        }

        static void Slide(ref Fighter f)
        {
            f.X = Math.Max(Left, Math.Min(Right, f.X + f.Drift.Next()));
        }

        static void Chase(ref Fighter f, Fighter target)
        {
            if (!f.Chasing || !target.Stunned) return;
            int remaining = f.Move.Wind - f.Age + 1;
            if (remaining < 1 || remaining > 5) return;
            int standOff = Math.Max(Gap, f.Move.Reach - 29);
            int gap = (target.X - f.X) * f.Face - standOff;
            if (gap > 0) f.X += f.Face * Math.Min(152, (gap + remaining - 1) / remaining);
        }

        static void Separate(ref Fighter a, ref Fighter b, int facing)
        {
            if (facing < 0) { Separate(ref b, ref a, 1); return; }
            if (b.X - a.X >= Gap) return;
            // An unopposed lunge stops on contact instead of shoving a passive target.
            bool rushA = a.Attacking || a.Mode == Motion.Dash;
            bool rushB = b.Attacking || b.Mode == Motion.Dash;
            int left = rushA == rushB ? (a.X + b.X - Gap) / 2 : rushA ? b.X - Gap : a.X;
            a.X = Math.Max(Left, Math.Min(Right - Gap, left));
            b.X = a.X + Gap;
        }

        static bool Ready(Fighter f, int distance) => f.Attacking && !f.Spent &&
            f.Age >= f.Move.Wind - 3 && f.Age < f.Move.Wind + f.Move.Active && distance <= f.Move.Reach + 45;

        static void Charge(ref Fighter f)
        {
            if (f.Role != Role.Val) return;
            f.Future = Math.Min(f.Future + 1, 3);
            f.AdvantageTime = 150;
        }

        static void Rebound(ref Fighter f, int advantage)
        {
            Charge(ref f);
            Enter(ref f, Motion.Recoil, advantage > 0 ? 4 : advantage < 0 ? 16 : 8);
            int distance = advantage > 0 ? 112 : advantage < 0 ? 350 : 228;
            f.Drift = new Impulse(-f.Face * distance, Math.Min(10, f.Length - 1));
            f.Riposte = f.Length + 14;
            f.Buffer = 0;
        }

        static int Strike(ref Fighter src, ref Fighter dst, ref Feedback data)
        {
            var move = src.Move;
            data.X = dst.X - src.Face * 37;
            data.Direction = src.Face;
            src.Spent = true;
            int previousHeight = dst.Drift.Height;
            src.Drift = dst.Drift = default;
            dst.Riposte = 0;
            if (dst.Mode == Motion.Guard || dst.Mode == Motion.Block)
            {
                if (dst.Perfect && dst.Age < 5)
                {
                    data.Kind = Contact.Parry;
                    Enter(ref src, Motion.Recoil, 24);
                    src.Drift = new Impulse(-src.Face * 268, 8);
                    dst.Riposte = 17;
                    Charge(ref dst);
                    Enter(ref dst, Motion.Block, 3);
                    return 8;
                }
                dst.Posture = Math.Max(0, dst.Posture - move.Pressure);
                dst.Quiet = 80;
                if (dst.Posture > 0)
                {
                    data.Kind = Contact.Block;
                    Enter(ref dst, Motion.Block, 10);
                    dst.Drift = new Impulse(src.Face * 158, 8);
                    src.Drift = new Impulse(-src.Face * 98, 6);
                    return 4;
                }
                data.Kind = Contact.Break;
                dst.Posture = 48;
                Enter(ref dst, Motion.Broken, 40);
            }
            else
            {
                data.Kind = Contact.Hit;
                Enter(ref dst, Motion.Stun, move.Ender ? 21 : 24);
            }
            src.Confirm = true;
            src.Combo++;
            dst.Hp = Math.Max(0, dst.Hp - move.Damage * Math.Max(60, 110 - src.Combo * 10) / 100);
            dst.Buffer = 0;
            if (src.Skill == Skill.Sweep)
            {
                int behind = dst.X + src.Face * (Gap + 66);
                if (behind >= Left && behind <= Right)
                {
                    src.X = behind; src.Face *= -1; dst.Face = -src.Face;
                }
            }
            // Resolve after a side switch. At a wall the unused distance recoils onto
            // the attacker, leaving room to dash back in even on a corner combo.
            int ticks = move.Flight;
            int room = src.Face > 0 ? Right - dst.X : dst.X - Left;
            int knock = Math.Min(move.Knockback, room);
            dst.Drift = new Impulse(src.Face * knock, ticks, move.Lift, previousHeight);
            if (knock < move.Knockback)
                src.Drift = new Impulse(-src.Face * (move.Knockback - knock), ticks);
            return src.Skill == Skill.Silence ? 14 : move.Ender ? 8 : 5;
        }
    }
}
