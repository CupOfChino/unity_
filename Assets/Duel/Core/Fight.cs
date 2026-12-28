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

    public partial struct Fighter
    {
        public Style Style;
        public int Stamina, RegenDelay, RegenAge, RegenFraction, Load, StunTicks, Protection;
        public Key RouteKey;
        public int ChordTime, Power;
        public Skill Prior;
        public FighterKit Kit => Roster.Get(Role);
        public bool Charged => Power >= Fight.MaxPower && Kit.Ultimate != null;
        public bool IsSuper => Manual != 0 && Roster.RouteOf(Manual).Super;
        public int LinkEnd => Move.Wind + (IsSuper ? 14 : 10);
        public int DodgeDirection, EvadeOrigin, GuardBuffer, LoadQuiet, LoadCarry;
        public bool CancelledAttack, GuardPressed;
        public int CommandDirection, RabbitTime, Shield;
        public Route Manual;
        public int RouteLength => MoveBook.Length(Manual);
        public int ManualStep;
        public bool FullRoute => ManualStep > 0 && ManualStep == RouteLength;
        public bool EscapeReady, EscapeQueued;
        public Role Role;
        public Motion Mode;
        public Skill Skill;
        public int X, Face, Age, Length, Direction;
        public Impulse Drift;
        public int Riposte, Stride;
        public bool Running;
        public bool Chasing, Lunging, Crossed;
        public int Hp, Posture, Quiet, Combo, Future, AdvantageTime;
        public int ParryLock, DodgeLock, Tap, TapTime, BufferTime;
        public bool Confirm, Spent, Perfect;
        public Key Previous, Buffer;
        public Move Move => MoveBook.Get(Skill);
        public bool Attacking => Mode == Motion.Attack;
        public bool Active => Attacking && !Spent && Age >= Move.Wind && Age < Move.Wind + Move.Active;
        public bool Invincible => Protected || Dodging;
        public bool Free => Mode == Motion.Idle || Mode == Motion.Walk || Mode == Motion.Guard;
        public bool Stunned => Mode == Motion.Stun || Mode == Motion.Broken || Staggered;
        public static Fighter New(Role role, int x, int face) =>
            new Fighter {Role = role, X = x, Face = face, Hp = Fight.MaxHp, Posture = 100, Stamina = 100, EscapeReady = true};
    }

    // A complete snapshot has value semantics. Rendering, sound and device polling live outside it.
    public struct Match
    {
        public Fighter P1, P2;
        public int Frame, Remaining, Stop, Intro, IntroSide;
        public bool Training;
        public bool Knockout => P1.Hp <= 0 || P2.Hp <= 0;
        public bool Over => Stop == 0 && (Knockout ? !P1.Drift.Moving && !P2.Drift.Moving : Remaining <= 0);
        public static Match New(bool swap = false, bool training = false) =>
            New(swap ? Role.Verg : Role.Val, swap ? Role.Val : Role.Verg, training);
        public static Match New(Role one, Role two, bool training = false) => new Match {
            P1 = Fighter.New(one, Fight.Width/2 - (training ? 330 : 640), 1),
            P2 = Fighter.New(two, Fight.Width/2 + (training ? 330 : 640), -1),
            Remaining = 99 * Fight.Rate, Training = training
        };
    }

    public struct Feedback
    {
        public Contact Kind;
        public bool Swing1, Swing2, StaggerHit;
        public Skill Move1, Move2;
        public int Source, X, Direction, Pass, Cancels, PerfectDodges, GuardDelta;
    }

    public static partial class Fight
    {
        public const int MaxPower = 100, PowerPerHit = 1, HeavyPower = 2;
        public const int Rate = 60, Width = 3800, Left = 225, Right = Width - Left, Gap = 202;
        public const int WalkSpeed = 22, RunSpeed = 30, BackSpeed = 18, DashSpeed = 68;
        public const int RunAt = 11, RunClearance = 9 * RunSpeed;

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
            // A cut-in freezes simulation. Sample releases, never queue attacks across it.
            if (m.Intro > 0)
            {
                m.Intro--;
                a.Previous = one; b.Previous = two;
                return eventData;
            }
            // Only a fresh guard press inside a live window may spend the match charge.
            // Queue it through impact freeze, including a tap released before the thaw.
            if ((one & ~a.Previous & Key.Guard) != 0 && a.CanEscape(b)) a.EscapeQueued = true;
            if ((two & ~b.Previous & Key.Guard) != 0 && b.CanEscape(a)) b.EscapeQueued = true;
            Read(ref a, one);
            Read(ref b, two);
            if (m.Stop > 0) { m.Stop--; return eventData; }
            if (a.EscapeQueued || b.EscapeQueued) return Escape(ref m, a.EscapeQueued);
            if (!m.Training) m.Remaining--;
            int startA = a.X, startB = b.X;
            int facing = startA < startB ? 1 : -1;
            // Sample the same pre-step positions for both players. If both are approaching,
            // allow for the other player's stride before switching to a running pose.
            int room = Math.Abs(startA - startB) - Gap;
            bool runwayA = HasRunway(room, b), runwayB = HasRunway(room, a);
            bool followA = b.CanBeChained, followB = a.CanBeChained;
            if (Advance(ref a, one, facing, runwayA, followA)) eventData.Cancels |= 1;
            if (Advance(ref b, two, -facing, runwayB, followB)) eventData.Cancels |= 2;
            bool show1 = a.IsSuper && a.ManualStep == 1 && a.Age == 0;
            bool show2 = b.IsSuper && b.ManualStep == 1 && b.Age == 0;
            if (show1 || show2)
            {
                m.IntroSide = show1 ? 1 : -1;
                m.Intro = (show1 ? a : b).Kit.Ultimate.Intro;
                a.Buffer = b.Buffer = 0;
                a.TapTime = b.TapTime = 0;
            }
            if (!b.Stunned) a.Combo = 0;
            if (!a.Stunned) b.Combo = 0;
            Slide(ref a); Slide(ref b);
            // Only confirmed follow-ups chase. Both targets have already moved this tick.
            bool through = CrossBeforeStrike(ref a, ref b) || CrossBeforeStrike(ref b, ref a);
            if (through) facing = -facing;
            Chase(ref a, b);
            Chase(ref b, a);
            if (NarrowEscape(ref a, b, facing)) eventData.PerfectDodges |= 1;
            if (NarrowEscape(ref b, a, -facing)) eventData.PerfectDodges |= 2;
            if (eventData.PerfectDodges != 0) m.Stop = 4;
            eventData.Pass = PassBehind(ref a, ref b, facing);
            if (eventData.Pass != 0) facing = -facing;
            if (facing > 0) Separate(ref a, ref b, startA, startB);
            else Separate(ref b, ref a, startB, startA);
            RecordStride(ref a, startA);
            RecordStride(ref b, startB);
            eventData.Swing1 = a.Attacking && a.Age == a.Move.Wind;
            eventData.Swing2 = b.Attacking && b.Age == b.Move.Wind;
            eventData.Move1 = a.Skill;
            eventData.Move2 = b.Skill;
            int dist = Math.Abs(a.X - b.X);
            bool hit1 = a.Active && a.Face == facing && dist <= a.Move.Reach && !b.Invincible;
            bool hit2 = b.Active && b.Face == -facing && dist <= b.Move.Reach && !a.Invincible;
            if ((hit1 || hit2) && a.Face == facing && b.Face == -facing && Ready(a, dist) && Ready(b, dist))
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
                // A rear hit may interrupt the other blade on its first active frame.
                eventData.Swing1 &= a.Attacking;
                eventData.Swing2 &= b.Attacking;
            }
            if (m.Training && !b.Stunned) b.Hp = MaxHp;
            return eventData;
        }

        static void Read(ref Fighter f, Key held)
        {
            var down = held & ~f.Previous;
            if (f.ChordTime > 0) f.ChordTime--;
            f.Previous = held;
            f.GuardPressed = (down & Key.Guard) != 0 && f.Free;
            if (f.Staggered || f.Mode == Motion.Escape) return;
            var action = down & (Key.Attacks | Key.Dodge);
            if (action != 0)
            {
                Key tapped = action & Key.Attacks;
                if (tapped != 0 && f.ChordTime > 0 && f.Confirm && f.ManualStep == 0)
                    action |= held & f.Buffer & Key.Attacks;
                f.ChordTime = tapped != 0 ? 3 : 0;
                f.Buffer = action;
                f.BufferTime = ActionBuffer;
                Key away = f.Face > 0 ? Key.Left : Key.Right;
                Key direction = held & (Key.Left | Key.Right);
                f.CommandDirection = direction == away ? -1 : direction == Key.Left || direction == Key.Right ? 1 : 0;
                f.GuardBuffer = 0;
            }
            else if ((down & Key.Guard) != 0 && !f.Free && !f.EscapeQueued)
            {
                f.GuardBuffer = GuardWindow;
                f.Buffer = 0;
            }
            int tap = (down & Key.Left) != 0 ? -1 : (down & Key.Right) != 0 ? 1 : 0;
            if ((action & Key.Dodge) != 0)
            {
                f.DodgeDirection = ((held & Key.Right) != 0 ? 1 : 0) - ((held & Key.Left) != 0 ? 1 : 0);
                f.TapTime = 0;
                return;
            }
            if (tap == 0 || (action & Key.Attacks) != 0) return;
            if (f.Tap == tap && f.TapTime > 0 && f.Free && f.Hp > 0 && Pay(ref f, DashCost))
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
            f.CancelledAttack = false;
            f.ManualStep = 0;
            f.Manual = Route.None;
            f.GuardBuffer = 0;
            f.Stride = 0; f.Running = false;
            f.Confirm = f.Spent = f.Perfect = f.Chasing = f.Lunging = f.Crossed = false;
            f.Skill = Skill.None;
        }

        static bool Start(ref Fighter f, Skill skill, Key key, bool follow = false, int manualStep = 0, Route route = Route.None)
        {
            int cost = follow && key == f.RouteKey ? 0 : key == Key.L ? 15 : key == Key.K ? 10 : 5;
            if (route != 0 && (!follow || f.ManualStep == 0)) cost = Roster.RouteOf(route).Cost;
            if (!follow && key == Key.J && (route == 0 || Roster.RouteOf(route).Dodge)) cost = Math.Min(cost, f.Stamina);
            if (!Pay(ref f, cost)) { f.Buffer = 0; return false; }
            f.Prior = follow ? f.Skill : 0;
            if (!follow && route != 0 && Roster.RouteOf(route).Super) f.Power = 0;
            f.RouteKey = key;
            f.Protection = 0;
            Enter(ref f, Motion.Attack, MoveBook.Get(skill).Total);
            f.Skill = skill; f.Buffer = 0;
            f.Manual = route;
            f.ManualStep = manualStep;
            f.RabbitTime = 0;
            f.Chasing = follow;
            f.Lunging = !follow && f.Riposte > 0;
            f.Riposte = 0;
            return true;
        }

        static bool HasRunway(int room, Fighter other)
        {
            bool closing = other.Mode == Motion.Walk && other.Direction == other.Face;
            return room >= (closing ? 2 * RunClearance : RunClearance);
        }

        // Stride is actual ground covered in the current gait. It never advances during
        // hit-stop, against a wall, or when pushing against a stationary fighter.
        static void RecordStride(ref Fighter f, int start)
        {
            if (f.Mode != Motion.Walk && f.Mode != Motion.Dash) return;
            int step = (f.X - start) * f.Direction;
            if (step <= 0) { f.Stride = 0; f.Running = false; return; }
            if (f.Running && step < RunSpeed)
            {
                f.Running = false;
                f.Stride = 0;
            }
            f.Stride += step;
        }

        static bool Advance(ref Fighter f, Key held, int facing, bool runway, bool canFollow)
        {
            bool cancelled = false;
            bool endingAttack = f.Attacking && f.Age + 1 >= f.Length;
            if (endingAttack && (f.Buffer & Key.Dodge) != 0) f.Buffer = 0;
            Recover(ref f);
            f.Age++;
            bool guard = (held & Key.Guard) != 0 || f.GuardBuffer > 0;
            if (f.GuardBuffer > 0) f.GuardBuffer--;
            AdvanceRecovery(ref f);
            if (f.TapTime > 0) f.TapTime--;
            if (f.Riposte > 0) f.Riposte--;
            if (f.RabbitTime > 0) f.RabbitTime--;
            if (f.ParryLock > 0) f.ParryLock--;
            if (f.DodgeLock > 0) f.DodgeLock--;
            if (f.AdvantageTime > 0 && --f.AdvantageTime == 0) f.Future = 0;
            if (f.Quiet > 0) f.Quiet--;
            else if (f.Posture < 100 && f.Age % 2 == 0) f.Posture++;
            if (f.BufferTime == 0) f.Buffer = 0;
            else f.BufferTime--;
            int dir = ((held & Key.Right) != 0 ? 1 : 0) - ((held & Key.Left) != 0 ? 1 : 0);
            if (f.Attacking && (f.Buffer & Key.Dodge) != 0)
            {
                int cost = f.CancelCost;
                if (cost > 0 && f.DodgeLock == 0 && Pay(ref f, cost))
                {
                    f.Face = facing;
                    Evade(ref f, f.DodgeDirection);
                    cancelled = true;
                }
                else if (f.Move.Ender || f.DodgeLock > 0 ||
                         f.Age >= f.Move.Wind + f.Move.Active) f.Buffer = 0;
            }
            if (canFollow && f.Attacking && f.Confirm && f.Age >= f.Move.Wind + 4 && f.Age <= f.LinkEnd)
            {
                var branchData = f.ManualStep == 0 ? f.Kit.Branch(f.Skill) : null;
                if (branchData != null && f.Buffer == branchData.Chord)
                {
                    Start(ref f, branchData.Beats[1], branchData.Button, true, 2, branchData.Id);
                }
                else if (f.ManualStep > 0)
                {
                    // Every beat requires a fresh press of the starter button.
                    if (!f.FullRoute && f.Buffer == f.RouteKey)
                        Start(ref f, MoveBook.Manual(f.Manual, f.ManualStep), f.RouteKey, true, f.ManualStep + 1, f.Manual);
                }
                else
                {
                    Key link = Button(f.Buffer != 0 ? f.Buffer : guard ? Key.None : held);
                    Skill branch = f.Move.Chain(link);
                    if (branch != 0) Start(ref f, branch, link, true);
                }
            }

            bool counter = f.EarlyCounter && (f.Buffer & Key.Attacks) != 0;
            if (f.Free || counter || (f.Mode == Motion.Dash && f.Age >= 3 && f.Buffer != 0))
            {
                bool turned = f.Face != facing;
                f.Face = facing;
                Key key = Button(f.Buffer);
                Route route = MoveBook.Select(f.Role, f.CommandDirection, key);
                if (route != 0 && Roster.RouteOf(route).Super && !f.Charged) route = 0;
                var dodgeRoute = f.Kit.Evasion;
                if (dodgeRoute != null && f.RabbitTime > 0 && key == dodgeRoute.Button && route == Route.None)
                    route = dodgeRoute.Id;
                bool special = route != Route.None;
                Skill open = special ? MoveBook.Manual(route, 0) : MoveBook.First(f.Role, key);
                bool dodged = (f.Buffer & Key.Dodge) != 0 && f.DodgeLock == 0 && Pay(ref f, EvadeCost);
                if (dodged) Evade(ref f, f.DodgeDirection);
                bool opened = !dodged && open != 0 && Start(ref f, open, key, manualStep: special ? 1 : 0, route: route);
                // A failed attack input during a dash or evade must never unlock guard.
                if (!dodged && !opened && f.Free && guard)
                {
                    if (f.Mode != Motion.Guard)
                    {
                        Enter(ref f, Motion.Guard);
                        f.Perfect = f.GuardPressed && f.ParryLock == 0;
                        f.ParryLock = 24;
                    }
                }
                else if (!dodged && !opened && f.Free)
                {
                    var mode = dir == 0 ? Motion.Idle : Motion.Walk;
                    if (mode != f.Mode || dir != f.Direction || turned) Enter(ref f, mode);
                    f.Direction = dir;
                    if (dir == facing && !f.Running && runway && f.Age >= RunAt && f.Stride >= RunAt * WalkSpeed)
                    {
                        f.Running = true;
                        f.Stride = 0;
                    }
                    f.X += dir * (dir != facing ? BackSpeed : f.Running ? RunSpeed : WalkSpeed);
                }
            }
            if (f.Mode == Motion.Dash) f.X += f.Direction * DashSpeed;
            if (f.Mode == Motion.Evade && !f.Crossed && f.Age < 12)
                f.X += f.Direction * (f.Direction == f.Face ? 62 : 38);
            if (f.Attacking && !f.Chasing)
            {
                var move = f.Move;
                int travel = move.Travel + (f.Lunging ? 370 : 0);
                int elapsed = f.Age - move.Wind / 2;
                int steps = move.Wind - move.Wind / 2;
                if (elapsed > 0 && elapsed <= steps)
                    f.X += f.Face * (travel * elapsed / steps - travel * (elapsed - 1) / steps);
            }
            return cancelled;
        }

        static void Slide(ref Fighter f)
        {
            f.X = Math.Max(Left, Math.Min(Right, f.X + f.Drift.Next()));
        }

        // A confirmed through-dash has a reserved exit even at the wall. Close
        // the gap, then move both feet atomically to keep hurtboxes separated.
        // The turn is non-damaging. The thrust still has to connect on its own.
        static bool CrossBeforeStrike(ref Fighter f, ref Fighter target)
        {
            if (!f.Chasing || !target.CanBeChained || f.Crossed) return false;
            int frame = f.Move.CrossAt;
            if (frame == 0 || f.Age > frame) return false;
            int dir = f.Face;
            int exit = Math.Min(f.Move.Reach - 22, Gap + 82);
            int landing = Math.Max(Left, Math.Min(Right, target.X + dir * exit));
            if (f.Age < frame)
            {
                int left = frame - f.Age;
                if (left > 6) return false;
                int room = Math.Max(0, (target.X - f.X) * dir - Gap);
                f.X += dir * ((room + left - 1) / left);
                return false;
            }
            f.Direction = dir;
            f.X = landing;
            target.X = landing - dir * exit;
            f.Face = -dir;
            target.Face = dir;
            f.Crossed = true;
            f.Drift = default;
            target.Drift = new Impulse(0, f.Move.Wind - frame, 18, target.Drift.Height);
            return true;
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

        // Keep an attack's original facing through recovery. Only a forward evade
        // may pass through a body. A backstep, dash or blocked exit preserves sides.
        static bool Passing(Fighter f, int facing) =>
            f.Dodging && !f.Crossed && f.Direction == facing && f.Face == facing;

        static int PassBehind(ref Fighter a, ref Fighter b, int facing)
        {
            if ((b.X - a.X) * facing > Gap) return 0;
            bool first = Passing(a, facing), second = Passing(b, -facing);
            if (first && second)
            {
                int middle = Math.Max(Left + 142, Math.Min(Right - 142, (a.X + b.X) / 2));
                a.X = middle + facing * 142;
                b.X = middle - facing * 142;
                a.Face = -facing; b.Face = facing;
                a.Crossed = b.Crossed = true;
                return 2;
            }
            if (first && Pass(ref a, b, facing)) return 1;
            if (second && Pass(ref b, a, -facing)) return -1;
            return 0;
        }

        static bool Pass(ref Fighter f, Fighter other, int direction)
        {
            int exit = other.X + direction * 248;
            if (exit < Left || exit > Right) return false;
            f.X = exit;
            f.Face = -direction;
            f.Crossed = true;
            if (!f.CancelledAttack && other.Attacking && !other.Spent && other.Age < other.Move.Wind + other.Move.Active)
            {
                f.Riposte = 25 - f.Age;
                f.Style.Earn(36);
            }
            return true;
        }

        // Only consume available space. A stationary wind-up must not slide when
        // walked into. Two advancing fighters share the gap according to their travel.
        static void Separate(ref Fighter a, ref Fighter b, int startA, int startB)
        {
            if (b.X - a.X >= Gap) return;
            int travelA = a.X - startA, travelB = startB - b.X;
            if (travelA <= 0) b.X = a.X + Gap;
            else if (travelB <= 0) a.X = b.X - Gap;
            else
            {
                int open = startB - startA - Gap;
                a.X = startA + open * travelA / (travelA + travelB);
                b.X = a.X + Gap;
            }
        }

        static bool Ready(Fighter f, int distance) => f.Attacking && !f.Spent &&
            f.Age >= f.Move.Wind - 3 && f.Age < f.Move.Wind + f.Move.Active && distance <= f.Move.Reach + 45;

        static void GainPower(ref Fighter f, int amount = PowerPerHit)
        {
            f.Power = Math.Min(MaxPower, f.Power + amount);
        }

        static void Charge(ref Fighter f)
        {
            if (!f.Kit.Future) return;
            f.Future = Math.Min(f.Future + 1, 3);
            f.AdvantageTime = 150;
        }

        static void Rebound(ref Fighter f, int advantage)
        {
            Charge(ref f);
            GainPower(ref f);
            f.Stamina = Math.Min(100, f.Stamina + 6);
            f.Style.Earn(advantage > 0 ? 42 : 22);
            Enter(ref f, Motion.Recoil, advantage > 0 ? 4 : advantage < 0 ? 16 : 8);
            int distance = advantage > 0 ? 112 : advantage < 0 ? 350 : 228;
            f.Drift = new Impulse(-f.Face * distance, Math.Min(10, f.Length - 1));
            f.Riposte = f.Length + 14;
            f.Buffer = 0;
        }

        static int Strike(ref Fighter src, ref Fighter dst, ref Feedback data)
        {
            var move = src.Move;
            data.StaggerHit = dst.Staggered;
            data.X = dst.X - src.Face * 37;
            data.Direction = src.Face;
            src.Spent = true;
            int previousHeight = dst.Drift.Height;
            src.Drift = dst.Drift = default;
            dst.Riposte = dst.RabbitTime = 0;
            if (dst.Mode == Motion.Guard || dst.Mode == Motion.Block)
            {
                if (dst.Perfect && dst.Age < 5)
                {
                    data.Kind = Contact.Parry;
                    GainPower(ref dst);
                    Enter(ref src, Motion.Recoil, 24);
                    src.Drift = new Impulse(-src.Face * 268, 8);
                    dst.Riposte = 17;
                    Charge(ref dst);
                    dst.Style.Earn(52);
                    GrantShield(ref dst, 40);
                    data.GuardDelta = Math.Min(10, 100 - dst.Stamina);
                    dst.Stamina += data.GuardDelta;
                    Enter(ref dst, Motion.Block, 3);
                    return 8;
                }
                data.GuardDelta = -Math.Min(8, dst.Stamina);
                dst.Stamina += data.GuardDelta;
                RestAfterSpend(ref dst);
                dst.Posture = Math.Max(0, dst.Posture - move.Pressure);
                dst.Quiet = 80;
                if (dst.Posture > 0)
                {
                    data.Kind = Contact.Block;
                    GainPower(ref dst);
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
                // Leave time for both non-damaging turns and for the last legal tap.
                int nextWind = src.ManualStep > 0 && !src.FullRoute
                    ? MoveBook.Get(MoveBook.Manual(src.Manual, src.ManualStep)).Wind : 0;
                Enter(ref dst, Motion.Stun, move.Ender ? 21 : Math.Max(24, nextWind + (src.IsSuper ? 15 : 11)));
            }
            dst.Face = -src.Face;
            src.Confirm = true;
            src.Combo++;
            if (move.Ender) src.Stamina = Math.Min(100, src.Stamina + 5);
            src.Style.Hit(src);
            if (src.FullRoute) src.Style.Earn(src.IsSuper ? 100 : 48);
            // One confirmed damage event, one increment. A super cannot fund itself.
            if (!src.IsSuper) GainPower(ref src, src.RouteKey == Key.K ? HeavyPower : PowerPerHit);
            dst.Style.Hurt();
            int scale = Math.Max(60, 110 - src.Combo * 10);
            int bonus = data.StaggerHit ? 125 : src.FullRoute ? 110 : 100;
            int damage = (int)((long)move.Damage * scale * bonus * DamagePercent / 1000000);
            int absorbed = Math.Min(dst.Shield, damage);
            dst.Shield -= absorbed;
            dst.Hp = Math.Max(0, dst.Hp - (damage - absorbed));
            dst.Load = Math.Min(LoadLimit, dst.Load + Impact(src.Skill));
            dst.LoadQuiet = LoadDelay;
            if (data.StaggerHit)
            {
                // No new branch, hit-stun loop or second stagger off this opening.
                // The victim is protected through the short recoil, then free to move.
                dst.Protection = SafeTime + move.Flight + 1;
                dst.Length = move.Flight + 1;
                dst.Load = dst.LoadCarry = dst.StunTicks = 0;
                src.Style.Earn(36);
            }
            // Carry pressure across exchanges. Only a finisher can spend a full
            // gauge, so a light poke cannot interrupt a route or start a stagger.
            else if (dst.Load >= LoadLimit && move.Ender && dst.Hp > 0)
            {
                Enter(ref dst, Motion.Stagger, StaggerTime);
                dst.TapTime = 0;
            }
            dst.Buffer = 0;
            if (MoveBook.Passes(src.Skill))
            {
                int behind = dst.X + src.Face * (Gap + 66);
                if (behind >= Left && behind <= Right)
                {
                    src.X = behind; src.Face *= -1; dst.Face = -src.Face;
                }
            }
            // Resolve after a side switch. At a wall the unused distance recoils onto
            // the attacker, leaving room to dash back in even on a corner combo.
            int ticks = dst.Staggered ? 22 : move.Flight;
            int distance = dst.Staggered ? StaggerDistance : move.Knockback;
            int lift = dst.Staggered ? 196 : move.Lift;
            int room = src.Face > 0 ? Right - dst.X : dst.X - Left;
            int knock = Math.Min(distance, room);
            dst.Drift = new Impulse(src.Face * knock, ticks, lift, previousHeight);
            if (knock < distance)
                src.Drift = new Impulse(-src.Face * (distance - knock), ticks);
            if (src.IsSuper) return src.FullRoute ? 18 : src.ManualStep == src.RouteLength - 1 ? 20 : 13;
            return src.Skill == Skill.Silence ? 14 : src.Skill == Skill.Elephant ? 11 :
                src.Skill == Skill.Volley ? 9 : move.Ender ? 8 : 5;
        }
    }
}
