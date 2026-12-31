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

    // Only route metadata survives a tied clash. Positions, resources,
    // guard state and timers are always those of the live fighter.
    internal struct ReboundRoute
    {
        internal readonly Skill Skill;
        internal readonly Route Route;
        internal readonly Key Key;
        internal readonly Move Move;
        internal readonly int Step, Beats;
        internal ReboundRoute(in Fighter f)
        {
            Skill=f.Skill; Route=f.Manual; Key=f.RouteKey; Move=f.Move;
            Step=f.ManualStep; Beats=f.N.Beats;
        }
    }

    public partial struct Fighter
    {
        public RienState R;
        public BladeState N;
        public int Ammo, ShotAmmo, ShieldLock, ResupplyTicks, HeatCooldown, BloodTearLock;
        public int Burn, BurnTime, Tremor, TremorTime;
        public TimedLevels OffenseUp, DefenseDown;
        internal int BurnPulse, HealCarry;
        public Style Style;
        public int Stamina, RegenDelay, RegenAge, RegenFraction, Load, StunTicks, Protection;
        public Key RouteKey;
        public int ChordTime, EscapeCooldown;
        // Exact thirds live in the snapshot. Only explicit seed/reset operations
        // discard sub-unit damage credit; spending a stock never rounds it away.
        int energyUnits;
        internal int HurtPowerCarry, SpeedCarry;
        public int EnergyUnits
        {
            get => energyUnits;
            set { energyUnits = Math.Min(Fight.EnergyCapacity, Math.Max(0, value)); HurtPowerCarry = 0; }
        }
        public int EnergyCount => energyUnits / Fight.EnergyUnit;
        public int EnergyRemainder => energyUnits % Fight.EnergyUnit;
        internal void CreditEnergy(int units)
        {
            energyUnits = Math.Min(Fight.EnergyCapacity, energyUnits + units);
            if (energyUnits == Fight.EnergyCapacity) HurtPowerCarry = 0;
        }
        internal void SpendEnergy(int count) => energyUnits -= count * Fight.EnergyUnit;

        // Legacy input tapes initialize a percentage. Percentage readouts are
        // truncated projections only; never feed them back into combat logic.
        public int Power
        {
            get => energyUnits / (Fight.PowerScale * Fight.MaxEnergy);
            set => EnergyUnits = Math.Min(Fight.MaxPower, Math.Max(0, value)) * Fight.PowerScale * Fight.MaxEnergy;
        }
        public int PowerFraction => energyUnits / Fight.MaxEnergy % Fight.PowerScale;
        public int MaxHp => Kit.Stats.MaxHp;
        public int LoadLimit => Math.Max(1, MaxHp * Fight.StaggerPercent / 100);
        public Skill Prior;
        public FighterKit Kit => Transformed ? Roster.Get(Role).NextForm : Roster.Get(Role);
        public bool Charged => IsRien ? R.Ready : EnergyCount == Fight.MaxEnergy && (IsNinja || Kit.Ultimate != null);
        public bool IsSuper => Manual != 0 && Roster.RouteOf(Manual).Super;
        public int LinkEnd => Move.Wind + (IsSuper ? 14 : 10);
        public int DodgeDirection, EvadeOrigin, GuardBuffer, LoadQuiet, LoadCarry;
        internal bool ShortEvade;
        public bool CancelledAttack, GuardPressed;
        public bool Transformed;
        // DUL2/3 replays use the old flat fee and permanent energy bonus.
        internal bool LegacyBlood;
        internal bool LegacyFinales;
        internal bool LegacyRabbit;
        public bool LegacyMobility { get; internal set; }
        public bool LegacyBladeFlow { get; internal set; }
        public bool LegacyGroundSpin { get; internal set; }
        public bool LegacyPushbox { get; internal set; }
        public bool LegacyBladeReach { get; internal set; }
        public bool LegacyGuardRegen { get; internal set; }
        public bool LegacyFacing { get; internal set; }
        public bool LegacyDimension { get; internal set; }
        public bool LegacySheath { get; internal set; }
        // The player controls the blade. SideTo still defines "forward" for commands.
        internal bool ManualFacing;
        internal int Aim(int dir,int toward) => ManualFacing ? (dir==0 ? Face : dir) : toward;
        // A shared coordinate has no left/right order. Remember the last
        // nonzero one separately from poses that deliberately face away.
        internal int LastSide;
        internal int SideTo(int x) => X==x && !LegacyPushbox ? LastSide : X<x ? 1 : -1;
        public bool GroundSpin => IsNinja && Skill==Skill.NThird && !LegacyGroundSpin;
        internal int BloomAge;
        public int BloomBoostRemaining => BloodBloom && !LegacyBlood ? Fight.BloomBoostDuration - BloomAge : 0;
        public int EnergyGainMultiplier => BloodBloom && (LegacyBlood || BloomBoostRemaining > 0) ? Kit.EnergyGainMultiplier : 1;
        public bool Transforming => Manual != 0 && Roster.RouteOf(Manual).Shift;
        // The cut-in belongs to the destination card. Its passives start only after the switch.
        public bool Baptizing => Transforming && Kit.NextForm?.BloodBloom == true;
        public bool BloodBloom => Transformed && Kit.BloodBloom;
        public bool BloodRitual => BloodBloom || Baptizing;
        public int ChargeTicks;
        public int Eye, EyeTime, EyeGuard, Bleed, Blind, BleedTime;
        public bool EyeHot, HotTremor, Boosted;
        public Move AdjustedMove;
        public bool Foresaw;
        internal bool SpecialUsed, BufferedBoost, TapBoost;
        internal int CrossCount, SpecialAge;
        public bool Supplying => !Airborne && JumpStart==0 && LandLag==0 && !SpecialUsed && CanResupply && (Previous & Key.Special)!=0 &&
            (Mode==Motion.Idle || Mode==Motion.Walk);
        public int CommandDirection, RabbitTime;
        public Route Manual;
        public int RouteLength => MoveBook.Length(Manual);
        public int ManualStep;
        public bool FullRoute => ManualStep > 0 && ManualStep == RouteLength;
        public bool EscapeQueued;
        public Role Role;
        public Motion Mode;
        public Skill Skill;
        public int X, Face, Age, Length, Direction;
        // Y is the world height of the feet, including launches and one-way platforms.
        public int Y, JumpStart, LandLag, SpeedY;
        public bool Airborne, OnPlatform, AirDodgeUsed;
        public bool Rising => Airborne && SpeedY > 0;
        internal int VerticalQ, VelocityQ, ArcBase, EvadeOriginY, AirAge;
        internal bool LaunchArc, JumpRequest, DropRequest;
        public Impulse Drift;
        public int Riposte, Stride;
        public bool Running;
        internal bool RunAfterDash;
        public bool Chasing, Lunging, Crossed;
        // A shield uses the fighter's maximum health as its scale. A wounded
        // fighter can still earn more shield than their remaining life.
        int shield;
        public int Shield
        {
            get => shield;
            set => shield = Math.Max(0, Math.Min(MaxHp, value));
        }
        public int Hp, Combo, Future, AdvantageTime;
        public int ParryLock, DodgeLock, Tap, TapTime, BufferTime;
        public bool Confirm, Spent, Perfect, ArmorSpent;
        // Until the first swing. DUL3–8 count down a fixed duration instead.
        public int OpeningArmor;
        // A defended beat can still take a fresh manual input without granting a hit.
        public Contact SuperLink;
        internal ReboundRoute ReboundRoute;
        internal bool BlockedStrike;
        // Branch permission is distinct from a hit. Never grant a chase,
        // stun extension, cancel, combo credit or a hit passive on this path.
        internal bool OrdinaryBranch => !LegacyDimension && Attacking && !IsSuper && !BladeFinale &&
            !Transforming && !DimensionCut && (ManualStep>0 ? !FullRoute : !Move.Ender);
        public bool OpenLink => OrdinaryBranch && !Confirm && (!Spent || BlockedStrike);
        public bool ReboundReady => ReboundRoute.Skill!=Skill.None;
        public bool DefendedLink => SuperLink != Contact.None;
        public bool LinkReady => Confirm || DefendedLink;
        public Key Previous, Buffer;
        // A replay's attack preview, hit test and clash use the same template.
        internal Move MoveFor(Skill skill) => !IsNinja || !LegacyFacing &&
            !(LegacyDimension && (skill==Skill.NExecute || skill>=Skill.NDim && skill<=Skill.NPerfect3)) ? Kit.GetMove(skill) :
            LegacyBladeReach ? MoveBook.LegacyBlade(skill,LegacyMobility) : MoveBook.LegacyAirBlade(skill);
        public Move Move => AdjustedMove ?? MoveFor(Skill);
        public bool Attacking => Mode == Motion.Attack;
        public bool Active => Attacking && !Spent && Age >= Move.Wind && Age < Move.Wind + Move.Active;
        public bool Invincible => Protected || Dodging || BladeUntouchable ||
            (IsRien && IsSuper && R.Lead==Rien.SwitchFrames && Age<R.Lead);
        public bool Free => Mode == Motion.Idle || Mode == Motion.Walk || Mode == Motion.Guard;
        public bool Stunned => Mode == Motion.Stun || Mode == Motion.Broken || Staggered;
        public static Fighter New(Role role, int x, int face, bool legacyBlood = false)
        {
            var kit = Roster.Get(role);
            var f = new Fighter {Role = role, LegacyBlood = legacyBlood, X = x, Face = face, LastSide = face, Hp = kit.Stats.MaxHp, Stamina = 100,
                Ammo = kit.Weapon == Weapon.Palermo ? PlatformEffects.Magazine : 0,
                Shield = kit.BloodShield ? PlatformEffects.ShieldMax : 0};
            PlatformEffects.Init(ref f);
            if(f.IsNinja) f.Style.BladeSeed((uint)x);
            if(f.IsRien) f.R.Seed(0);
            return f;
        }
    }

    // A complete snapshot has value semantics. Rendering, sound and device polling live outside it.
    public struct Match
    {
        public Fighter P1, P2;
        public int Frame, Remaining, Stop, Intro, IntroSide;
        public int Unmask, UnmaskSide;
        public uint RienSeed { get; private set; }
        public void SeedRien(uint seed)
        {
            if(Frame!=0) throw new InvalidOperationException("Set the weapon seed before advancing the match.");
            RienSeed=seed;
            if(P1.IsNinja) P1.Style.BladeSeed(unchecked(0x861fd3d9u+seed*2654435769u));
            if(P2.IsNinja) P2.Style.BladeSeed(unchecked(0x305c2a1bu+seed*2654435769u));
            if(P1.IsRien) P1.R.Seed(unchecked(7039u+seed*719u));
            if(P2.IsRien) P2.R.Seed(unchecked(7039u+seed*719u+(P1.IsRien?0x9e3779b9u:0u)));
        }
        public bool Training;
        public byte Arena;
        // Pre-DULD scenarios select the hall with or without its balconies.
        public bool Platforms
        {
            get => Arena!=0;
            set => Arena=(byte)(value?1:0);
        }
        public bool LegacyRules { get; private set; }
        public bool LegacyScythe { get; private set; }
        public bool LegacySever { get; private set; }
        public bool LegacyPushbox => P1.LegacyPushbox;
        public bool LegacyGuardRegen => P1.LegacyGuardRegen;
        public bool LegacyFacing => P1.LegacyFacing;
        public bool LegacyDimension => P1.LegacyDimension;
        public bool LegacySheath => P1.LegacySheath;
        internal SeverLock Sever;
        public int SeverSide => Sever.Side;
        public int SeverAge => Sever.Side==0 ? -1 : Fight.SeverDuration-Stop;
        public bool Knockout => P1.Hp <= 0 || P2.Hp <= 0;
        public bool Over => Stop == 0 && (Knockout ? !P1.Drift.Moving && !P2.Drift.Moving &&
            !P1.Airborne && !P2.Airborne : Remaining <= 0);
        public static Match New(bool swap = false, bool training = false) =>
            New(swap ? Role.Verg : Role.Val, swap ? Role.Val : Role.Verg, training);
        public static Match New(Role one, Role two, bool training = false, bool legacyRules = false, bool legacyBlood = false, uint seed = 0,
            bool legacyScythe = false, bool legacyWeapons = false, bool legacyFurioso = false, bool legacyWound = false,
            bool legacyFinales = false, bool legacyRabbit = false, bool legacyScythePose = false, bool legacyMobility = false,
            bool legacyBladeFlow = false, bool legacySever = false, bool legacyGroundSpin = false, bool legacyPushbox = false, bool legacyBladeReach = false,
            bool legacyGuardRegen = false, bool legacyFacing = false, bool legacyDimension = false, bool legacySheath = false)
        {
            var match = new Match {
                P1 = Fighter.New(one, Fight.Width/2 - (training ? 330 : 640), 1, legacyRules || legacyBlood),
                P2 = Fighter.New(two, Fight.Width/2 + (training ? 330 : 640), -1, legacyRules || legacyBlood),
                Remaining = 99 * Fight.Rate, Training = training, LegacyRules = legacyRules, LegacyScythe = legacyScythe
            };
            match.SeedRien(seed);
            match.P1.R.LegacyWeapons=match.P2.R.LegacyWeapons=legacyScythe || legacyWeapons;
            match.P1.R.LegacyFurioso=match.P2.R.LegacyFurioso=match.P1.R.LegacyWeapons || legacyFurioso;
            match.P1.R.LegacyWound=match.P2.R.LegacyWound=match.P1.R.LegacyFurioso || legacyWound;
            match.P1.LegacyFinales=match.P2.LegacyFinales=legacyFinales || match.P1.R.LegacyWound || legacyRules || legacyBlood;
            match.P1.LegacyRabbit=match.P2.LegacyRabbit=legacyRabbit || match.P1.LegacyFinales;
            match.P1.R.LegacyScythePose=match.P2.R.LegacyScythePose=legacyScythePose || match.P1.LegacyRabbit;
            match.P1.LegacyMobility=match.P2.LegacyMobility=legacyMobility || match.P1.R.LegacyScythePose;
            match.P1.LegacyBladeFlow=match.P2.LegacyBladeFlow=legacyBladeFlow || match.P1.LegacyMobility;
            match.LegacySever=legacySever || match.P1.LegacyBladeFlow;
            match.P1.LegacyGroundSpin=match.P2.LegacyGroundSpin=legacyGroundSpin || match.LegacySever;
            match.P1.LegacyPushbox=match.P2.LegacyPushbox=legacyPushbox || match.P1.LegacyGroundSpin;
            match.P1.LegacyBladeReach=match.P2.LegacyBladeReach=legacyBladeReach || match.P1.LegacyPushbox;
            match.P1.LegacyGuardRegen=match.P2.LegacyGuardRegen=legacyGuardRegen || match.P1.LegacyBladeReach;
            match.P1.LegacyFacing=match.P2.LegacyFacing=legacyFacing || match.P1.LegacyGuardRegen;
            match.P1.LegacyDimension=match.P2.LegacyDimension=legacyDimension || match.P1.LegacyFacing;
            match.P1.LegacySheath=match.P2.LegacySheath=legacySheath || match.P1.LegacyDimension;
            return match;
        }
    }

    public struct Feedback
    {
        public Contact Kind;
        public bool Swing1, Swing2, StaggerHit, Armored, WonClash;
        public int HotDamagePerBurst;
        public bool HotBurst => HotDamagePerBurst > 0;
        public Skill Move1, Move2;
        // One pulse per accepted manual input, including taps consumed on the same tick.
        public Skill Link1, Link2;
        public int Source, X, Y, Direction, Pass, Cancels, PerfectDodges, GuardDelta;
        public int HeatDamage, BurstLoad, Bursts;
        // Actual direct loss, including guard chip. Excludes overkill, self-costs and status damage.
        public int HpDamage, ShieldDamage;
        public int BlindHits; // Actual blind-blood damage this tick. P1 = 1, P2 = 2.
    }

    public static partial class Fight
    {
        public const int MaxPower = 100, PowerScale = 100, PowerPerHit = 2, HeavyPower = 3;
        public const int MaxEnergy = 3, EnergyUnit = MaxPower * PowerScale, EnergyCapacity = MaxEnergy * EnergyUnit;
        public const int DefensePower = 1, PerfectPower = 3, FinisherPower = 2;
        public const int GuardCost = 8, GuardBreakFrames = 40;
        public const int BloomBoostDuration = 10 * Rate;
        public const int Rate = 60, Width = 3800, Left = 225, Right = Width - Left, Gap = 202;
        public const int WalkSpeed = 22, RunSpeed = 30, BackSpeed = 18, DashSpeed = 68;
        public const int RunAt = 11, RunClearance = 9 * RunSpeed;

        public static Feedback Step(ref Match m, Key one, Key two)
        {
            var previous1 = QueuedLink(m.P1, m.P2);
            var previous2 = QueuedLink(m.P2, m.P1);
            var data = Simulate(ref m, one, two);
            // Check all damage sources, including burn and the attacker's own bleed.
            // A cinematic in progress keeps its original costume and finishes first.
            if(m.SeverSide==0 && !m.Knockout && !m.Over && m.Intro==0 && m.Unmask==0)
            {
                if(!m.P1.IsSuper && Rien.Unmask(ref m.P1)) m.UnmaskSide=1;
                else if(!m.P2.IsSuper && Rien.Unmask(ref m.P2)) m.UnmaskSide=-1;
                if(m.UnmaskSide!=0) m.Unmask=Rien.UnmaskFrames;
            }
            // A tap can be queued in hit-stop or consumed immediately by Advance.
            // Do not replay its cue on thaw, on release or on automatic held chains.
            if (m.Knockout || m.Over) data.Link1 = data.Link2 = Skill.None;
            else
            {
                if (data.Link1 == Skill.None) data.Link1 = QueuedLink(m.P1, m.P2);
                if (data.Link2 == Skill.None) data.Link2 = QueuedLink(m.P2, m.P1);
                if (data.Link1 == previous1) data.Link1 = Skill.None;
                if (data.Link2 == previous2) data.Link2 = Skill.None;
            }
            return data;
        }

        // Remove the movement profile before a key reaches Previous, a command
        // buffer or the ninja's press/release history. Releasing even for one
        // tick disarms the transition, but does not cancel the committed dash.
        static bool ManualMovement(ref Fighter f,ref Key held,bool frozen)
        {
            bool manual=!f.LegacyMobility && (held&Key.ManualMove)!=0;
            held &= ~Key.ManualMove;
            if(manual && !f.LegacyFacing && (held&(Key.Left|Key.Right)) is Key.Left or Key.Right)
                f.ManualFacing=true;
            if(!manual || frozen || held!=(f.Direction<0?Key.Left:Key.Right)) f.RunAfterDash=false;
            if(manual && frozen) f.TapTime=0;
            return manual;
        }

        static Feedback Simulate(ref Match m, Key one, Key two)
        {
            var eventData = new Feedback();
            if (m.Over) return eventData;
            m.Frame++;
            ref Fighter a = ref m.P1;
            ref Fighter b = ref m.P2;
            bool frozen=m.Stop>0 || m.Intro>0 || m.Unmask>0;
            bool manualA=ManualMovement(ref a,ref one,frozen), manualB=ManualMovement(ref b,ref two,frozen);
            // A locked blade owns the clock, including the post-shatter KO tail.
            if(m.SeverSide!=0)return AdvanceSever(ref m,one,two);
            // Finish the last launch before showing the result. No extra hit or input after KO.
            if (m.Knockout)
            {
                if (m.Stop > 0) m.Stop--;
                else
                {
                    Slide(ref a); Slide(ref b);
                    Elevate(ref a,m.Arena,true); Elevate(ref b,m.Arena,true);
                }
                return eventData;
            }
            // A cut-in freezes simulation. Sample releases, never queue attacks across it.
            if (m.Unmask > 0)
            {
                if(--m.Unmask==0) m.UnmaskSide=0;
                a.Previous=one; b.Previous=two;
                if ((one & Key.Special)==0) ReleaseSpecial(ref a);
                if ((two & Key.Special)==0) ReleaseSpecial(ref b);
                return eventData;
            }
            if (m.Intro > 0)
            {
                m.Intro--;
                a.Previous = one; b.Previous = two;
                if ((one & Key.Special) == 0) ReleaseSpecial(ref a);
                if ((two & Key.Special) == 0) ReleaseSpecial(ref b);
                if (m.Intro == 0)
                {
                    FinishTransformation(ref a);
                    FinishTransformation(ref b);
                    m.IntroSide=0;
                }
                return eventData;
            }
            // Only a fresh guard press inside a live window may queue an escape.
            // Queue it through impact freeze, including a tap released before the thaw.
            if ((one & ~a.Previous & Key.Guard) != 0 && a.CanEscape(b)) a.EscapeQueued = true;
            if ((two & ~b.Previous & Key.Guard) != 0 && b.CanEscape(a)) b.EscapeQueued = true;
            Read(ref a, one, manualA, frozen, a.SideTo(b.X));
            Read(ref b, two, manualB, frozen, b.SideTo(a.X));
            if (m.Stop > 0) { m.Stop--; return eventData; }
            if (a.EscapeQueued || b.EscapeQueued) return Escape(ref m, a.EscapeQueued);
            if (!m.Training) m.Remaining--;
            bool lockedA = a.ShieldLock > 0, lockedB = b.ShieldLock > 0;
            // Resolve both sides before checking KO, including simultaneous lethal pulses.
            PlatformEffects.Tick(ref a);
            PlatformEffects.Tick(ref b);
            Rien.Tick(ref a); Rien.Tick(ref b);
            if (m.Knockout) return eventData;
            int startA = a.X, startB = b.X, yDelta = b.Y-a.Y;
            int facing = a.SideTo(startB);
            if(!m.LegacyPushbox)
            {
                a.LastSide=facing;
                b.LastSide=-facing;
            }
            // Before DULH both approaching strides used the same remaining runway.
            int room = Math.Abs(startA - startB) - Gap;
            bool runwayA = !m.LegacyPushbox || HasRunway(room, a, b);
            bool runwayB = !m.LegacyPushbox || HasRunway(room, b, a);
            bool followA = b.CanBeChained, followB = a.CanBeChained;
            if (!m.LegacyRules && a.LegacyFinales)
            {
                TickLegacyOpeningArmor(ref a);
                TickLegacyOpeningArmor(ref b);
            }
            var originalA = a;
            if (Advance(ref a, one, facing, runwayA, manualA, followA, b, out eventData.Link1)) eventData.Cancels |= 1;
            if (Advance(ref b, two, -facing, runwayB, manualB, followB, originalA, out eventData.Link2)) eventData.Cancels |= 2;
            if(!m.LegacyPushbox && Math.Abs(yDelta)<BodyHeight)
                AimLunges(ref a,ref b,startA,startB,facing);
            // Include the activation tick. Re-read Wind after any W acceleration.
            OpeningProtection(ref a);
            OpeningProtection(ref b);
            // Extend stun for slow custom links only after the next attack actually starts.
            CoverFollowUp(a, ref b); CoverFollowUp(b, ref a);
            if(a.IsNinja) BladeMotion(ref a,ref b,m.Arena,ref eventData,1);
            if(b.IsNinja) BladeMotion(ref b,ref a,m.Arena,ref eventData,-1);
            if(m.Knockout)return eventData;
            if (!b.Stunned) a.Combo = 0;
            if (!a.Stunned) b.Combo = 0;
            Slide(ref a); Slide(ref b);
            // Sample both openers before either rush moves. Never turn through an evade.
            int aimX=b.X, aimFloor=RushTarget(b), otherFloor=RushTarget(a);
            RushOpener(ref b, a.X, otherFloor, m.Arena);
            RushOpener(ref a, aimX, aimFloor, m.Arena);
            Rien.Warp(ref a,b);
            Rien.Warp(ref b,a);
            if (a.IsRien && a.R.Warped && Rushes(a)) RushFloor(ref a, aimFloor, 1, m.Arena);
            if (b.IsRien && b.R.Warped && Rushes(b)) RushFloor(ref b, otherFloor, 1, m.Arena);
            if(!m.LegacyScythe)
            {
                Rien.FollowScythe(ref a,ref b);
                Rien.FollowScythe(ref b,ref a);
            }
            bool warped = a.R.Warped || b.R.Warped;
            if(warped || (m.LegacyPushbox ? a.IsNinja || b.IsNinja : a.BladeWarped || b.BladeWarped))
                facing=a.SideTo(b.X);
            bool through = CrossBeforeStrike(ref a, ref b) || CrossBeforeStrike(ref b, ref a);
            if (through) facing = -facing;
            Chase(ref a, b);
            Chase(ref b, a);
            Elevate(ref a,m.Arena);
            Elevate(ref b,m.Arena);
            if (NarrowEscape(ref a, b, facing)) eventData.PerfectDodges |= 1;
            if (NarrowEscape(ref b, a, -facing)) eventData.PerfectDodges |= 2;
            if (eventData.PerfectDodges != 0) m.Stop = 4;
            if(Math.Abs(a.Y-b.Y)<BodyHeight)
            {
                eventData.Pass = PassBehind(ref a, ref b, facing);
                if (eventData.Pass != 0) facing = -facing;
                if(m.LegacyPushbox)
                {
                    if (facing > 0) Separate(ref a, ref b, startA, startB);
                    else Separate(ref b, ref a, startB, startA);
                }
                Support(ref a,m.Arena); Support(ref b,m.Arena);
            }
            else if(a.X!=b.X) facing = a.X<b.X ? 1 : -1;
            if(!m.LegacyPushbox)
            {
                facing=a.SideTo(b.X);
                FaceAfterMove(ref a,facing);
                FaceAfterMove(ref b,-facing);
            }
            RecordStride(ref a, startA);
            RecordStride(ref b, startB);
            eventData.Swing1 = a.Attacking && !a.Spent && a.Age == a.Move.Wind;
            eventData.Swing2 = b.Attacking && !b.Spent && b.Age == b.Move.Wind;
            if (eventData.Swing1) WeaponEffects.Swing(ref a, ref eventData, 1);
            if (eventData.Swing2) WeaponEffects.Swing(ref b, ref eventData, 2);
            eventData.Move1 = a.Skill;
            eventData.Move2 = b.Skill;
            // A lethal bleed pays for both simultaneous swings before contact.
            if(m.Knockout) return eventData;
            int dist = Math.Abs(a.X - b.X);
            bool warp=warped || through || eventData.Pass!=0;
            bool hit1=Touches(a,b,(startB-startA)*a.Face,yDelta,warp,out int height1);
            bool hit2=Touches(b,a,(startA-startB)*b.Face,-yDelta,warp,out int height2);
            if(hit1 && a.IsNinja) BladeSide(ref a,b);
            if(hit2 && b.IsNinja) BladeSide(ref b,a);
            int dirA=AttackDirection(a,b.X), dirB=AttackDirection(b,a.X);
            bool blades = !a.BladeFinale && !b.BladeFinale && !a.BladeRemote && !b.BladeRemote &&
                dirA==-dirB && (dirA==facing || dist<=a.TargetWidth(b) && dist<=b.TargetWidth(a) && dist>0) &&
                Ready(a,b,dist) && Ready(b,a,dist);
            int crossing=0;
            if(!hit1 && !hit2)
            {
                if(Rien.Pulse(a,b)) Enter(ref b, Motion.Stun, Rien.PulseStun);
                if(Rien.Pulse(b,a)) Enter(ref a, Motion.Stun, Rien.PulseStun);
            }
            bool meet=blades && (hit1 || hit2 || (a.Active && b.Active && a.Y!=b.Y)) &&
                BladesMeet(a,b,out crossing);
            // Two simultaneous body contacts can straddle separate edges at different
            // heights. Resolve them symmetrically instead of granting seat one priority.
            if(meet || (hit1 && hit2))
            {
                eventData.Kind = Contact.Clash;
                eventData.Y = meet ? crossing : (height1+height2)/2;
                eventData.X = (a.X + b.X) / 2;
                int delta = m.LegacyDimension ? a.Move.Force-b.Move.Force :
                    InterruptLevel(a)-InterruptLevel(b);
                eventData.Source = Math.Sign(delta);
                int levels = (a.AttackLevel - b.AttackLevel) / 3;
                bool furioso = a.IsRien && a.IsSuper || b.IsRien && b.IsSuper;
                bool quick = !furioso && (a.IsRien || b.IsRien);
                if(m.LegacyDimension || delta==0)
                {
                    Rebound(ref a, delta, Math.Max(0, levels), furioso, quick, dirA);
                    Rebound(ref b, -delta, Math.Max(0, -levels), furioso, quick, dirB);
                    m.Stop = 7;
                }
                else
                {
                    // Decide only this pair of live blades. If only the shorter
                    // blade reached a body, a win cannot create a ranged hit.
                    ClashReward(ref a,delta,Math.Max(0,levels));
                    ClashReward(ref b,-delta,Math.Max(0,-levels));
                    ref Fighter lost=ref (delta>0 ? ref b : ref a);
                    Enter(ref lost,Motion.Recoil,8);
                    Rien.DropLink(ref lost);
                    lost.Drift=default;
                    eventData.WonClash=true;
                    eventData.Swing1 &= delta>0;
                    eventData.Swing2 &= delta<0;
                    if(delta>0?hit1:hit2)
                    {
                        eventData.Y=delta>0?height1:height2;
                        m.Stop=Math.Max(7,Strike(ref m,ref eventData));
                        Support(ref a,m.Arena); Support(ref b,m.Arena);
                    }
                    else m.Stop=7;
                }
            }
            else if (hit1 || hit2)
            {
                eventData.Source = hit1 ? 1 : -1;
                eventData.Y = hit1 ? height1 : height2;
                m.Stop = Strike(ref m,ref eventData);
                Support(ref a,m.Arena); Support(ref b,m.Arena);
                // A rear hit may interrupt the other blade on its first active frame.
                eventData.Swing1 &= a.Attacking;
                eventData.Swing2 &= b.Attacking;
            }
            if(m.SeverSide==0) BeginOpener(ref m);
            Supply(ref a, one, lockedA);
            Supply(ref b, two, lockedB);
            // Only completed action frames count. Rewards on frame 600 are still doubled.
            if(m.SeverSide==0) { TickBloom(ref a); TickBloom(ref b); }
            if (m.Training && !b.Stunned) b.Hp = b.MaxHp;
            return eventData;
        }

        static void BeginOpener(ref Match m)
        {
            ref Fighter a=ref m.P1;
            ref Fighter b=ref m.P2;
            // Only a surviving opener can start its cut-in.
            bool show1 = a.IsSuper && a.ManualStep == 1 && a.Age == 0;
            bool show2 = b.IsSuper && b.ManualStep == 1 && b.Age == 0;
            if (!m.Knockout && (show1 || show2))
            {
                // If both spend on the same tick, show the longer cut-in once.
                if(show1 && show2) show1=a.IntroFrames >= b.IntroFrames;
                m.IntroSide = show1 ? 1 : -1;
                m.Intro = (show1 ? a : b).IntroFrames;
                a.Buffer = b.Buffer = 0;
                a.JumpRequest = b.JumpRequest = a.DropRequest = b.DropRequest = false;
                a.TapTime = b.TapTime = 0;
                a.BufferedBoost = b.BufferedBoost = false;
            }
        }

        static void TickBloom(ref Fighter f)
        {
            if (f.BloomBoostRemaining > 0) f.BloomAge++;
        }

        static void CoverFollowUp(in Fighter attacker, ref Fighter target)
        {
            if (attacker.IsNinja || attacker.IsRien && attacker.IsSuper) return;
            if (!attacker.Chasing || attacker.Age != 0 || target.Mode != Motion.Stun) return;
            // Finite cinematic routes can last longer than the normal anti-loop timer.
            if(attacker.IsSuper) target.StunTicks=0;
            target.Length = Math.Max(target.Length, target.Age + attacker.Move.Wind + 1);
        }

        static void FinishTransformation(ref Fighter f)
        {
            if(!f.Transforming) return;
            f.Transformed=true;
            f.BloomAge=0;
            f.EnergyUnits=f.Kit.ShiftEnergy;
            Enter(ref f, Motion.Idle);
            f.Buffer=Key.None;
            f.Riposte=f.Combo=0;
        }

        static void ReleaseSpecial(ref Fighter f)
        {
            f.ResupplyTicks=0;
            f.SpecialUsed=false;
            f.SpecialAge=0;
        }

        static void Supply(ref Fighter f, Key held, bool locked)
        {
            if((held&Key.Special)!=0 && (!f.Free || f.Mode==Motion.Guard || f.Airborne || f.JumpStart>0 || f.LandLag>0)) f.SpecialUsed=true;
            if(f.IsRien) Rien.Supply(ref f,held);
            else PlatformEffects.Resupply(ref f, f.SpecialUsed?Key.None:held, locked);
        }

        static void Read(ref Fighter f, Key held, bool manual, bool frozen,int toward)
        {
            var down = held & ~f.Previous;
            if(f.IsNinja)
            {
                f.N.Press|=down;
                f.N.Release|=f.Previous & ~held;
            }
            if (f.ChordTime > 0) f.ChordTime--;
            f.Previous = held;
            // W belongs to either one attack input or one supply attempt until release.
            bool press=(down & Key.Special)!=0;
            // A small lead is a chord. A deliberate reload interrupted by an attack
            // must not spend a round. Holding W never enhances subsequent attacks.
            bool lead=(held&Key.Special)!=0 && !f.SpecialUsed && f.SpecialAge<=ActionBuffer;
            if ((held & Key.Special)!=0 && f.SpecialAge<=ActionBuffer) f.SpecialAge++;
            if ((held & Key.Special) == 0) ReleaseSpecial(ref f);
            else if ((held & (Key.Attacks|Key.Guard|Key.Dodge))!=0 || !f.Free)
            {
                f.SpecialUsed=true;
                f.ResupplyTicks=0;
            }
            f.GuardPressed = (down & Key.Guard) != 0 && f.Free;
            if (f.Staggered || f.Mode == Motion.Escape) return;
            if(f.Free && !f.Airborne && f.JumpStart==0 && f.LandLag==0)
            {
                f.JumpRequest|=(down&Key.Jump)!=0;
                f.DropRequest|=f.OnPlatform && (down&Key.Down)!=0;
            }
            if(f.IsRien && f.Attacking && !f.IsSuper && f.Age<f.Move.Wind/2+1 &&
                !f.Airborne && f.LandLag==0 && (down&Key.Jump)!=0) f.JumpRequest=true;
            var action = down & (Key.Attacks | Key.Dodge);
            if(f.IsRien && f.Charged && (down&Key.Finale)!=0) action=Key.Finale;
            if (action != 0)
            {
                Key tapped = action & Key.Attacks;
                bool canBranch=f.Confirm || f.OpenLink || f.ReboundReady;
                bool chord=tapped!=0 && f.ChordTime>0 && canBranch && (held&f.Buffer&Key.Attacks)!=0;
                f.BufferedBoost=tapped!=0 && (press || lead || (chord&&f.BufferedBoost));
                if (!f.IsNinja && tapped != 0 && f.ChordTime > 0 && canBranch && f.ManualStep == 0)
                    action |= held & f.Buffer & Key.Attacks;
                f.ChordTime = tapped != 0 ? 3 : 0;
                f.Buffer = action;
                f.BufferTime = !f.LegacyMobility && f.Mode==Motion.Stun && action==Key.Dodge
                    ? RecoveryDodgeBuffer : ActionBuffer;
                if(f.ReboundReady && f.Mode==Motion.Recoil && tapped!=0 && (action&Key.Dodge)==0)
                    f.BufferTime=Math.Max(f.BufferTime,f.Length-f.Age);
                Key away = (f.ManualFacing?toward:f.Face) > 0 ? Key.Left : Key.Right;
                Key direction = held & (Key.Left | Key.Right);
                f.CommandDirection = direction == away ? -1 : direction == Key.Left || direction == Key.Right ? 1 : 0;
                f.GuardBuffer = 0;
            }
            else if ((down & Key.Guard) != 0 && !f.Free && !f.EscapeQueued)
            {
                f.GuardBuffer = GuardWindow;
                f.Buffer = 0;
            }
            if(!f.IsNinja && press && action==0 && (held&Key.Guard)==0)
            {
                if((f.Buffer&Key.Attacks)!=0)
                {
                    f.BufferedBoost=true;
                    f.SpecialUsed=true;
                }
                else if(f.Attacking && f.Age<f.Move.Wind) f.TapBoost=true;
            }
            int tap = (down & Key.Left) != 0 ? -1 : (down & Key.Right) != 0 ? 1 : 0;
            if ((action & Key.Dodge) != 0)
            {
                f.DodgeDirection = ((held & Key.Right) != 0 ? 1 : 0) - ((held & Key.Left) != 0 ? 1 : 0);
                f.TapTime = 0;
                return;
            }
            // Directional chords, jump steering and buffered commands do not
            // count as either half of a player's double tap.
            if(manual && (frozen || (held!=Key.Left && held!=Key.Right) ||
                (f.Mode!=Motion.Idle && f.Mode!=Motion.Walk) || f.Airborne ||
                f.JumpStart>0 || f.LandLag>0 || f.JumpRequest || f.DropRequest ||
                f.Buffer!=0 || f.GuardBuffer>0))
            {
                f.TapTime=0;
                return;
            }
            if (tap == 0 || (action & (Key.Attacks|Key.Finale)) != 0 || f.Airborne || f.JumpRequest ||
                f.DropRequest || f.JumpStart>0 || f.LandLag>0) return;
            if (f.Tap == tap && f.TapTime > 0 && f.Free && f.Hp > 0 && Pay(ref f, DashCost))
            {
                f.TapTime = 0;
                Enter(ref f, Motion.Dash, 10);
                f.Direction = tap;
                if(f.ManualFacing)f.Face=tap;
                f.RunAfterDash = manual;
            }
            else { f.Tap = tap; f.TapTime = 13; }
        }

        static void Enter(ref Fighter f, Motion mode, int duration = 0)
        {
            if(mode!=Motion.Attack && f.IsNinja) BladeEnd(ref f,mode);
            if(mode!=Motion.Attack) { f.N.Hang=f.N.BounceFace=0; f.N.Slowing=false; }
            f.OpeningArmor = 0;
            f.SuperLink = Contact.None;
            f.BlockedStrike=false;
            if(mode!=Motion.Idle || f.Mode!=Motion.Recoil)f.ReboundRoute=default;
            f.AirAge=0;
            if(mode!=Motion.Idle && mode!=Motion.Walk) f.JumpStart=0;
            f.Mode = mode; f.Length = duration; f.Age = 0;
            f.ShotAmmo = f.ChargeTicks = f.CrossCount = 0;
            f.AdjustedMove=null;
            f.Boosted=f.TapBoost=false;
            if(mode!=Motion.Walk && mode!=Motion.Idle) f.ResupplyTicks = 0;
            f.CancelledAttack = false;
            f.ShortEvade = false;
            f.ManualStep = 0;
            f.Manual = Route.None;
            f.GuardBuffer = 0;
            f.Stride = 0; f.Running = f.RunAfterDash = false;
            f.ArmorSpent = f.Confirm = f.Spent = f.Perfect = f.Chasing = f.Lunging = f.Crossed = false;
            f.Skill = Skill.None;
        }

        static int StartCost(in Fighter f, Key key, bool follow, Route route)
        {
            int cost = follow && key == f.RouteKey ? 0 : key == Key.L ? 15 : key == Key.K ? 10 : 5;
            if (route != 0 && (!follow || f.ManualStep == 0 || f.Manual!=route)) cost = Roster.RouteOf(route).Cost;
            if (!follow && key == Key.J && (route == 0 || Roster.RouteOf(route).Dodge || Roster.RouteOf(route).Starter)) cost = Math.Min(cost, f.Stamina);
            return cost;
        }

        static bool Start(ref Fighter f, Skill skill, Key key, bool follow = false, int manualStep = 0, Route route = Route.None)
        {
            if (f.Airborne && !CanAir(skill)) return false;
            if (!Pay(ref f, StartCost(f, key, follow, route))) { f.Buffer = 0; f.BufferedBoost=false; return false; }
            bool shift=route!=0 && Roster.RouteOf(route).Shift;
            if (!follow && !shift) PlatformEffects.OnOpener(ref f);
            f.Prior = follow ? f.Skill : 0;
            if (!follow && !f.IsRien && route != 0 && Roster.RouteOf(route).Super) f.EnergyUnits = 0;
            f.RouteKey = key;
            f.Protection = 0;
            bool boost=f.Buffer!=0 && f.BufferedBoost;
            Enter(ref f, Motion.Attack);
            f.Skill = skill; f.Buffer = 0;
            f.Manual = route;
            f.ManualStep = manualStep;
            f.RabbitTime = 0;
            f.Chasing = follow;
            f.BufferedBoost=false;
            if(f.IsRien) Rien.Prepare(ref f,follow);
            else if(!shift) PlatformEffects.Prepare(ref f, boost);
            if(f.R.Reclash>0 && !follow && route==Route.None)
            {
                int wind=f.IsRien?5:f.Role==Role.Val?4:3;
                f.AdjustedMove=PlatformEffects.Faster(f.Move,Math.Max(0,f.Move.Wind-wind),0,wind);
            }
            f.R.Reclash=0;
            f.Length=f.Move.Total;
            f.Lunging = !follow && f.Riposte > 0;
            f.Riposte = 0;
            return true;
        }

        static int Distance(Fighter f, int units) => units * (100 + f.Speed) / 100;

        // Carry sub-pixel travel in the snapshot. +1% must survive even at 22 units/tick.
        static int StrideStep(ref Fighter f, int units)
        {
            int scaled = units * (100 + f.Speed) + f.SpeedCarry;
            f.SpeedCarry = scaled % 100;
            return scaled / 100;
        }

        static bool HasRunway(int room, Fighter self, Fighter other)
        {
            bool closing = other.Mode == Motion.Walk && other.Direction == other.Face;
            return room >= Distance(self, RunClearance) + (closing ? Distance(other, RunClearance) : 0);
        }

        // Crossing changes relative commands immediately. Only automatic
        // controls and a raised guard also turn to track the opponent.
        static void FaceAfterMove(ref Fighter f,int side)
        {
            f.LastSide=side;
            if(f.ManualFacing && f.Mode!=Motion.Guard)return;
            if((f.Free || f.Mode==Motion.Dash) && !(f.IsNinja && f.N.ManualFace))f.Face=side;
        }

        // A lunge aims short of the target. Trim only the attacking step,
        // never a walk, a dash, a pull, or the opponent's position. Starting
        // closer than Gap costs no space and does not displace either fighter.
        static void AimLunges(ref Fighter a,ref Fighter b,int startA,int startB,int facing)
        {
            int stepA=(a.X-startA)*facing, stepB=(startB-b.X)*facing;
            bool moveA=stepA>0 && AimedStep(a,b.X,facing);
            bool moveB=stepB>0 && AimedStep(b,a.X,-facing);
            if(moveA && moveB)
            {
                int room=Math.Max(0,Math.Abs(startA-startB)-Gap);
                if(stepA+stepB<=room)return;
                int first=room*stepA/(stepA+stepB);
                a.X=startA+facing*first;
                b.X=startB-facing*(room-first);
            }
            else if(moveA) a.X=startA+facing*Math.Clamp((b.X-startA)*facing-Gap,0,stepA);
            else if(moveB) b.X=startB-facing*Math.Clamp((startB-a.X)*facing-Gap,0,stepB);
        }

        static bool AimedStep(in Fighter f,int targetX,int side)
        {
            if(!f.Attacking || f.Face!=side || f.BladeWarped)return false;
            int exit=targetX+side*Gap;
            return !Rien.CanPass(f,side) || exit<Left || exit>Right;
        }

        // Stride is actual ground covered in the current gait. It never advances during
        // hit-stop or against a wall.
        static void RecordStride(ref Fighter f, int start)
        {
            if (f.Airborne || (f.Mode != Motion.Walk && f.Mode != Motion.Dash)) return;
            int step = (f.X - start) * f.Direction;
            if (step <= 0) { f.Stride = 0; f.Running = f.RunAfterDash = false; return; }
            if (f.Running && step < Distance(f, RunSpeed))
            {
                f.Running = false;
                f.Stride = 0;
            }
            f.Stride += step;
        }

        const int LinkDelay = 4;
        static int OpenDelay(in Fighter f) => f.BlockedStrike ? LinkDelay : Math.Max(LinkDelay,f.Move.Active);

        // Store a fresh tap during the bind. Once recoil has completed, the
        // normal branch selector gets the same seven-tick window as a whiff.
        static bool ResumeRebound(ref Fighter f,in Fighter target,Key held,int dir,int facing,out Skill direct)
        {
            direct=Skill.None;
            if(f.Mode==Motion.Recoil)return false;
            if(!f.Free || f.Age>6){ f.ReboundRoute=default; return false; }
            if((f.Buffer&Key.Attacks)==0 || (f.Buffer&Key.Dodge)!=0)return false;
            var route=f.ReboundRoute;
            f.ReboundRoute=default;
            var next=f;
            next.Mode=Motion.Attack;
            next.Skill=route.Skill;
            next.Manual=route.Route;
            next.ManualStep=route.Step;
            next.RouteKey=route.Key;
            next.AdjustedMove=route.Move;
            next.Age=route.Move.Wind+LinkDelay+f.Age;
            next.Riposte=0;
            if(next.IsNinja)
            {
                next.N.Beats=route.Beats;
                if(next.BladeStorm)next.Age+=StormDelay;
                next.N.Press=next.Buffer&Key.Attacks;
                if(!BladeInput(ref next,target,held,dir,facing,false,out direct))return false;
            }
            else
            {
                var branch=NextLink(next,Key.None,out var key,out int step,out var manual);
                if(branch==Skill.None || !Start(ref next,branch,key,true,step,manual))return false;
                direct=branch;
            }
            // Preserve the same fixed counterstep as restarting from recoil.
            // It does not follow a retreat or extend anyone's hit-stun.
            next.Chasing=false;
            next.Lunging=f.Riposte>0;
            f=next;
            return true;
        }

        // Preview the same branch and cost as an actual link, with no held-key fallback.
        // Confirm alone also covers hits absorbed by armor and the protected stagger bonus.
        public static Skill QueuedLink(in Fighter f, in Fighter target)
        {
            if(f.IsNinja)return Skill.None;
            bool open=f.OpenLink && f.Age>=f.Move.Wind;
            if (!(f.LinkReady || open) || !f.Attacking || f.Hp <= 0 || (f.Buffer & Key.Attacks) == 0 || (f.Buffer & Key.Dodge) != 0 ||
                (f.Confirm && (!target.CanBeChained || target.EscapeQueued)) || f.Age >= f.LinkEnd) return Skill.None;
            int wait = Math.Max(1, f.Move.Wind + (open?OpenDelay(f):LinkDelay) - f.Age);
            if (f.BufferTime < wait || f.Age + wait >= f.Length ||
                (f.Confirm && (target.Age + wait > target.Length || target.StunTicks + wait > StunLimit))) return Skill.None;
            var link = NextLink(f, Key.None, out var button, out _, out var route);
            return link != Skill.None && (!f.Airborne || CanAir(link)) &&
                f.Stamina >= StartCost(f, button, true, route) ? link : Skill.None;
        }

        static Skill NextLink(in Fighter f, Key held, out Key button, out int step, out Route route)
        {
            var alternate = f.ManualStep == 0 || (f.ManualStep == 1 && Roster.RouteOf(f.Manual).Starter)
                ? f.Kit.Branch(f.Skill) : null;
            if (alternate != null && f.Buffer == alternate.Chord)
            {
                button = alternate.Button;
                step = 2;
                route = alternate.Id;
                return alternate.Beats[1];
            }
            if (f.ManualStep > 0)
            {
                button = f.RouteKey;
                step = f.ManualStep + 1;
                route = f.Manual;
                return !f.FullRoute && f.Buffer == button ? MoveBook.Manual(route, f.ManualStep) : Skill.None;
            }
            button = Button(f.Buffer != 0 ? f.Buffer : held);
            step = 0;
            route = Route.None;
            return f.Move.Chain(button);
        }

        static void OpeningProtection(ref Fighter f)
        {
            if (!f.LegacyFinales && f.Manual==Route.Execution && f.ManualStep==1)
                f.OpeningArmor = f.Spent ? 0 : Math.Max(0, f.Move.Wind - f.Age);
        }

        // DUL3–DUL8 use a fixed window starting after the cut-in.
        static void TickLegacyOpeningArmor(ref Fighter f)
        {
            if (f.OpeningArmor > 0) f.OpeningArmor--;
            else if (f.Attacking && f.Age == 0 && f.ManualStep == 1 && f.IsSuper)
                f.OpeningArmor = Roster.RouteOf(f.Manual).OpeningArmorFrames;
        }

        static bool Advance(ref Fighter f, Key held, int facing, bool runway, bool manual, bool canFollow, in Fighter target, out Skill directLink)
        {
            directLink = Skill.None;
            bool cancelled = false;
            bool endingAttack = f.Attacking && f.Age + 1 >= f.Length;
            if (endingAttack && (f.Buffer & Key.Dodge) != 0) f.Buffer = 0;
            // Stamina is normally available for spending on this tick. Guard
            // only takes effect later, after higher-priority inputs are tried.
            int beforeRest=f.Stamina, beforeFraction=f.RegenFraction;
            Recover(ref f);
            if(f.IsNinja) BladeTick(ref f,held,canFollow);
            if(f.TapBoost)
            {
                f.TapBoost=false;
                // No rewinding the lunge once its travel has begun.
                if(f.Attacking && !f.Boosted && f.Age<=f.Move.Wind/2)
                {
                    int wind=f.Move.Wind;
                    if(PlatformEffects.Boost(ref f))
                    {
                        f.Age=f.Age*f.Move.Wind/wind;
                        f.Length=f.Move.Total;
                    }
                }
            }
            if(f.Attacking && f.Skill==Skill.BloodBurst && f.Age==f.Move.Wind-6 &&
                (held&Key.L)!=0 && f.ChargeTicks<16) f.ChargeTicks++;
            else f.Age++;
            if (f.OpeningArmor > 0 && f.Age >= f.Move.Wind) f.OpeningArmor = 0;
            bool guard = !f.Airborne && ((held & Key.Guard) != 0 || f.GuardBuffer > 0);
            if (f.GuardBuffer > 0) f.GuardBuffer--;
            if(f.IsRien && f.IsSuper) Rien.AdvanceBeat(ref f);
            bool fromDash=f.Mode==Motion.Dash && f.RunAfterDash && f.Age>=f.Length;
            // Both seats see the attacker's state before this tick. Only the
            // added NBall -> F pose pauses the 180-tick counter, never resets it.
            AdvanceRecovery(ref f,target.HoldingExecution);
            if (f.TapTime > 0) f.TapTime--;
            if (f.Riposte > 0) f.Riposte--;
            if (f.RabbitTime > 0) f.RabbitTime--;
            if (f.ParryLock > 0) f.ParryLock--;
            if (f.DodgeLock > 0) f.DodgeLock--;
            if (f.BufferTime == 0) {f.Buffer = 0; f.BufferedBoost=false;}
            else f.BufferTime--;
            int dir = ((held & Key.Right) != 0 ? 1 : 0) - ((held & Key.Left) != 0 ? 1 : 0);
            if(f.IsRien && f.IsSuper) return false;
            if(f.IsRien && f.Attacking && f.Age<=(f.Move.Wind+1)/2)
            {
                if(dir!=0) f.R.Dir=dir*f.Face;
                if(f.JumpRequest && !f.Airborne && f.LandLag==0)
                {
                    LeaveFloor(ref f,true);
                    f.R.HoldScythe=f.R.Index==8 && f.R.Pos==2;
                }
            }
            if(TakeOff(ref f,f.Aim(dir,facing)))
            {
                if(f.ManualFacing && f.Free && dir!=0)f.Face=dir;
                if(!f.LegacyMobility && f.Airborne) AirControl(ref f,dir);
                return false;
            }
            bool mayDodge = !f.Airborne || !f.AirDodgeUsed;
            if (f.Attacking && (f.Buffer & Key.Dodge) != 0)
            {
                int cost = PlatformEffects.EyeCost(f, f.CancelCost);
                if (cost > 0 && mayDodge && f.DodgeLock == 0 && Pay(ref f, cost))
                {
                    f.Face = facing;
                    Evade(ref f, f.DodgeDirection);
                    cancelled = true;
                }
                else if (f.Move.Ender || f.DodgeLock > 0 ||
                         f.Age >= f.Move.Wind + f.Move.Active) f.Buffer = 0;
            }
            if(f.ReboundReady && f.Mode==Motion.Recoil)return cancelled;
            if(f.ReboundReady && ResumeRebound(ref f,target,held,dir,facing,out directLink))return cancelled;
            if(f.IsNinja && BladeInput(ref f,target,held,dir,facing,canFollow,out directLink))return cancelled;
            bool loose=f.OpenLink && (f.Buffer&Key.Attacks)!=0 && (f.Buffer&Key.Dodge)==0;
            if (!f.IsNinja && (loose || f.DefendedLink || canFollow && f.Confirm) && f.Attacking &&
                f.Age >= f.Move.Wind + (loose?OpenDelay(f):LinkDelay) && f.Age <= f.LinkEnd)
            {
                var branch = NextLink(f, guard || loose ? Key.None : held, out var button, out var step, out var route);
                bool tapped = f.Buffer != Key.None;
                bool afterDefense = f.DefendedLink || loose;
                if (branch != Skill.None && Start(ref f, branch, button, true, step, route))
                {
                    // A free opponent can move. Use the move's own stride, never a forced chase.
                    if (afterDefense) f.Chasing = false;
                    if (tapped) directLink = branch;
                }
            }

            bool counter = f.EarlyCounter && (f.Buffer & Key.Attacks) != 0;
            if (f.Free || counter || (f.Mode == Motion.Dash && f.Age >= 3 && f.Buffer != 0))
            {
                int aim=f.Aim(dir,facing);
                bool turned=f.Face!=aim;
                f.Face=f.IsNinja && f.N.ManualFace ? (dir==0?f.Face:dir) : aim;
                Key key = f.Buffer==Key.Finale ? Key.Finale : Button(f.Buffer);
                Route route = f.Kit.Command(f.CommandDirection,key,f.Charged);
                var dodgeRoute = f.Kit.Evasion;
                if (dodgeRoute != null && f.RabbitTime > 0 && key == dodgeRoute.Button && route == Route.None)
                    route = dodgeRoute.Id;
                bool special = route != Route.None;
                Skill open = special ? MoveBook.Manual(route, 0) : f.Kit.First(key);
                bool dodged = (f.Buffer & Key.Dodge) != 0 && mayDodge && f.DodgeLock == 0 && Pay(ref f, PlatformEffects.EyeCost(f,EvadeCost));
                if(f.ManualFacing && (dodged || special && (Roster.RouteOf(route).Direction!=0 || Roster.RouteOf(route).Super)
                    || f.IsRien && open!=0 && f.CommandDirection!=0))f.Face=facing;
                if (dodged) Evade(ref f, f.DodgeDirection);
                bool opened = !dodged && open != 0 && Start(ref f, open, key, manualStep: special ? 1 : 0, route: route);
                // A failed attack input during a dash or evade must never unlock guard.
                if (!dodged && !opened && f.Free && guard)
                {
                    if(f.ManualFacing)f.Face=facing;
                    if (f.Mode != Motion.Guard)
                    {
                        // Include the first guard tick, including a buffered
                        // guard leaving hit-stun. Do not erase earlier fractions.
                        if(!f.LegacyGuardRegen)
                        {
                            f.Stamina=beforeRest;
                            f.RegenFraction=beforeFraction;
                            f.RegenAge=0;
                        }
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
                    if(f.Airborne)
                    {
                        AirControl(ref f,dir);
                        return cancelled;
                    }
                    if(f.Supplying) f.Running=false;
                    bool heldRun=!manual && dir==facing && runway && f.Age>=RunAt && f.Stride>=Distance(f,RunAt*WalkSpeed);
                    if (!f.Supplying && !f.Running && (fromDash || heldRun))
                    {
                        f.Running = true;
                        f.Stride = 0;
                    }
                    if (dir != 0) f.X += dir * StrideStep(ref f, f.Supplying ? 12 :
                        f.Running && (manual || dir==facing) ? RunSpeed : dir!=facing ? BackSpeed : WalkSpeed);
                }
            }
            if (f.Mode == Motion.Dash) f.X += f.Direction * StrideStep(ref f, DashSpeed);
            if (f.Mode == Motion.Evade && !f.Crossed && f.Age < 12)
            {
                int speed=f.LegacyMobility && f.Direction!=f.Face ? 38 :
                    f.ShortEvade ? NeutralEvadeSpeed : DirectionalEvadeSpeed;
                f.X += f.Direction * speed;
            }
            if(f.IsRien && f.Attacking && !f.IsSuper) Rien.Slide(ref f);
            if (f.Attacking && !f.Chasing && !Rushes(f))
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
            int passes=f.Skill==Skill.FuneralEnd ? 3 : 1;
            if (!f.Chasing || !target.CanBeChained || f.CrossCount>=passes ||
                Math.Abs(f.Y-target.Y)>=BodyHeight) return false;
            int frame = f.Move.CrossAt * (f.CrossCount+1);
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
            f.CrossCount++;
            f.Drift = default;
            target.Drift = new Impulse(0, f.Move.Wind - frame, 18, Math.Max(0,target.Y-target.ArcBase));
            return true;
        }

        static bool Rushes(in Fighter f) => !f.LegacyFinales && f.ManualStep==1 && f.IsSuper && !f.Spent;

        // Spend the approach in the wind-up, with the final two frames committed.
        // An opener never pulls the defender, reserves a hit, or turns around.
        static void RushOpener(ref Fighter f, int targetX, int floor, byte arena)
        {
            if(!Rushes(f) || f.IsRien || f.Age==0) return; // Furioso has its own blink.
            int remaining=f.Move.Wind-f.Age-1;
            if(remaining<1 || remaining>6) return;
            int distance=(targetX-f.X)*f.Face;
            if(distance<0) return;
            int room=Math.Max(0,distance-Gap);
            f.X+=f.Face*((room+remaining-1)/remaining);
            RushFloor(ref f,floor,remaining,arena);
        }

        static void Chase(ref Fighter f, Fighter target)
        {
            if (f.IsNinja || !f.Chasing || !target.Stunned || f.IsRien && (f.IsSuper || f.R.Dir<0)) return;
            int remaining = f.Move.Wind - f.Age + 1;
            if (remaining < 1 || remaining > 5) return;
            int standOff = Math.Max(Gap, (f.IsRien ? Rien.ChaseReach(f) : f.Move.Reach) - 29);
            int gap = (target.X - f.X) * f.Face - standOff;
            if (gap > 0) f.X += f.Face * Math.Min(152, (gap + remaining - 1) / remaining);
        }

        // A forward evade or a committed point/slash slide can change sides.
        static bool Passing(Fighter f, int facing) =>
            Rien.CanPass(f,facing) || f.Dodging && !f.Crossed && f.Direction == facing && f.Face == facing;

        static int PassBehind(ref Fighter a, ref Fighter b, int facing)
        {
            // At point blank the movement on an evade's startup frame can
            // already cross X. Its first invulnerable tick still uses the
            // committed entrance side. A walk or dash never earns this pass.
            if(!a.LegacyPushbox && Math.Abs(b.X-a.X)<=Gap+2*DirectionalEvadeSpeed)
            {
                if(a.Mode==Motion.Evade && a.Age==1 && !a.Crossed && a.Direction==a.Face)facing=a.Face;
                else if(b.Mode==Motion.Evade && b.Age==1 && !b.Crossed && b.Direction==b.Face)facing=-b.Face;
            }
            if ((b.X - a.X) * facing > Gap) return 0;
            // Wait for both pass windows when a simultaneous forward evade has
            // different invulnerability startup. Frame-zero perfect dodges still count.
            if(a.Mode==Motion.Evade && b.Mode==Motion.Evade && a.Age==0 && b.Age==0 &&
                a.Direction==facing && b.Direction==-facing && a.Dodging!=b.Dodging) return 0;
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
            int exit = other.X + direction * (f.Attacking?Gap:248);
            if (exit < Left || exit > Right) return false;
            f.X = exit;
            f.Face = -direction;
            f.Crossed = true;
            if (!f.Attacking && !f.CancelledAttack && other.Attacking && !other.Spent && other.Age < other.Move.Wind + other.Move.Active)
            {
                f.Riposte = 25 - f.Age;
                // An early read earns the route only. A later blade/echo contact
                // still goes through NarrowEscape once, on the original clock.
                if (!f.LegacyRabbit && f.Role == Role.Val && f.Foresaw && !f.Perfect)
                    f.RabbitTime = EvasionWindow - f.Age;
                f.Style.Earn(36);
            }
            return true;
        }

        // Legacy DULG and earlier. A stationary wind-up must not slide when
        // walked into. Two advancing fighters share the gap according to their travel.
        static void Separate(ref Fighter a, ref Fighter b, int startA, int startB)
        {
            if (b.X - a.X >= Gap) return;
            if(startB-startA<Gap)
            {
                // Descending onto the other body, including a shared X at either wall.
                int left=Math.Max(Left,Math.Min(Right-Gap,(a.X+b.X-Gap)/2));
                a.X=left; b.X=left+Gap;
                return;
            }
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

        // The 45-unit clash margin already covers part of the body. Do not
        // stack both allowances onto the same edge.
        static bool Ready(in Fighter f,in Fighter target,int distance) => f.Attacking && !f.Transforming && !f.Spent &&
            f.Age >= f.Move.Wind - (f.LegacyDimension?3:0) && f.Age < f.Move.Wind + f.Move.Active &&
            distance <= SteelReach(f) + Math.Max(45,f.TargetWidth(target));

        // Sample rank before contact changes the score. Keep the authored
        // hundredth-percent rounding for hits, clashes and defensive rewards.
        static void GainPower(ref Fighter f, int amount, int bonusPercent = 0)
        {
            int units = amount * PowerScale * (100 + bonusPercent) * f.Style.PowerEfficiency;
            int hundredths = (units + 5000) / 10000;
            GrantEnergy(ref f,hundredths * MaxEnergy * f.EnergyGainMultiplier);
        }

        // Losing 2% of max HP to direct attacks gives 1% at rank D. Scale
        // before division so 1/3 of a gauge is spendable at exactly that point.
        static void GainHurtPower(ref Fighter f, int lost)
        {
            if (lost <= 0) return;
            long scaled = f.HurtPowerCarry + (long)lost * 50 * f.Style.PowerEfficiency * MaxEnergy * f.EnergyGainMultiplier;
            f.HurtPowerCarry = (int)(scaled % f.MaxHp);
            GrantEnergy(ref f,(int)(scaled / f.MaxHp));
        }

        static void ContinueSuper(ref Fighter f, Contact defense)
        {
            if(f.IsRien) { Rien.Carry(ref f); return; }
            Rien.DropLink(ref f);
            f.Spent=true;
            f.SuperLink=f.FullRoute ? Contact.None : defense;
            f.OpeningArmor=0;
            f.Drift=default;
        }

        static void ClashReward(ref Fighter f,int advantage,int bonusPercent)
        {
            PlatformEffects.Charge(ref f);
            GainPower(ref f, DefensePower, bonusPercent);
            f.Stamina = Math.Min(100, f.Stamina + 6);
            f.Style.Earn(advantage > 0 ? 42 : 22);
        }

        static void Rebound(ref Fighter f, int advantage, int bonusPercent, bool furioso, bool quick, int direction)
        {
            ClashReward(ref f,advantage,bonusPercent);
            if (!f.LegacyFinales && f.IsSuper)
            {
                ContinueSuper(ref f,Contact.Clash);
                return;
            }
            if(furioso)
            {
                if(f.IsRien && f.IsSuper) { Rien.Carry(ref f); return; }
                Rien.DropLink(ref f);
            }
            var resume=f.OrdinaryBranch ? new ReboundRoute(f) : default;
            Enter(ref f, Motion.Recoil, advantage > 0 ? 4 : advantage < 0 ? 16 : 8);
            f.ReboundRoute=resume;
            int distance = advantage > 0 ? 112 : advantage < 0 ? 350 : 228;
            f.Drift = new Impulse(-direction * distance, Math.Min(10, f.Length - 1));
            f.Riposte = furioso ? 0 : f.Length + 14;
            f.R.Reclash = quick ? f.Riposte : 0;
            f.Buffer = 0;
        }

        // Compare only after resolving clashes. Force belongs exclusively to
        // blade contact here. Damage and stagger still apply on a resisted hit.
        public const int SuperArmorLevel=100;
        public static int InterruptLevel(in Fighter src)
        {
            if(!src.Attacking || src.Transforming)return 0;
            if(src.IsNinja && src.Skill==Skill.NRise && src.ChargeTicks==30)return 3;
            if(src.IsNinja && src.Skill==Skill.NCleave)return 2;
            if(!src.IsSuper)return src.Move.InterruptLevel;
            var route=Roster.RouteOf(src.Manual);
            return src.ManualStep>route.Beats.Count-route.LevelFourFinishers?4:3;
        }

        public static int ResistanceLevel(in Fighter dst,in Fighter src)
        {
            if(!dst.Attacking)return 0;
            if(dst.OpeningArmor>0)return SuperArmorLevel;
            if(dst.IsRien && dst.IsSuper)return Rien.FuriosoResistance(dst);
            if(dst.ScytheGuard)return 3;
            int origin=AttackOrigin(src);
            if(dst.ArmorSpent || dst.Face!=-AttackDirection(src,dst.X) ||
                (dst.LegacyPushbox ? (origin-dst.X)*dst.Face<=0 : dst.Face!=dst.SideTo(origin)))return 0;
            if(dst.IsNinja) return dst.Age<dst.Move.Wind && (dst.BladeFinale ||
                dst.Skill==Skill.NRise && dst.ChargeTicks==30 && dst.Age>=30) ? 1 : 0;
            if(dst.IsRien)return Rien.WindupResistance(dst);
            if(dst.Airborne || dst.Transforming)return 0;
            var move=dst.Move;
            if(dst.Age*2<move.Wind || dst.Age>=move.Wind)return 0;
            // W and clash shortcuts can shorten or remove the brace. A held
            // Blood Burst cannot refresh it by staying on the charge frame.
            int limit=move.Wind>=18?3:move.Wind>=12?2:move.Wind>=9?1:0;
            if(dst.Skill==Skill.BloodBurst && (dst.ChargeTicks<8 || dst.Age<=move.Wind-6))
                limit=Math.Min(limit,2);
            return Math.Min(limit,move.ResistanceCap);
        }

        static void ApplyContactDamage(ref Fighter dst, int damage, ref Feedback data)
        {
            int remaining=PlatformEffects.Absorb(ref dst,damage);
            data.ShieldDamage=damage-remaining;
            data.HpDamage=Math.Min(dst.Hp,remaining);
            dst.Hp-=data.HpDamage;
        }

        static int Strike(ref Match m,ref Feedback data)
        {
            ref Fighter src=ref (data.Source>0 ? ref m.P1 : ref m.P2);
            ref Fighter dst=ref (data.Source>0 ? ref m.P2 : ref m.P1);
            // A second hit can move the recovery frame. Preserve only the
            // remaining ticks of an existing dodge, never refresh it on contact.
            bool pendingDodge=!dst.LegacyMobility && dst.Mode==Motion.Stun &&
                dst.Buffer==Key.Dodge && dst.BufferTime>0;
            var move = src.Move;
            bool echoOnly=src.IsNinja && src.N.EchoOnly;
            int direction=AttackDirection(src,dst.X);
            bool brace,armoredOpening;
            if(dst.R.LegacyWeapons)
            {
                armoredOpening=dst.OpeningArmor>0 || Rien.LegacyResists(ref dst,src);
                brace=armoredOpening || dst.Attacking && !dst.Airborne && !dst.ArmorSpent &&
                    !dst.Chasing && !dst.IsSuper && dst.Move.LightArmor && dst.Age*2>=dst.Move.Wind &&
                    dst.Age<dst.Move.Wind && dst.Face==-direction && src.RouteKey==Key.J &&
                    move.Force==1 && !src.IsSuper && !move.Ender;
            }
            else
            {
                int resistance=ResistanceLevel(dst,src);
                brace=resistance>=InterruptLevel(src);
                armoredOpening=brace && (resistance==SuperArmorLevel || dst.ScytheGuard || dst.IsRien && dst.IsSuper);
            }
            data.StaggerHit = dst.Staggered;
            data.X = dst.X - direction * 37;
            data.Direction = direction;
            src.Spent = true;
            src.Drift = dst.Drift = default;
            dst.Riposte = dst.RabbitTime = 0;
            if (!dst.Airborne && (dst.Mode == Motion.Guard || dst.Mode == Motion.Block))
            {
                if (dst.Perfect && dst.Age < 5)
                {
                    data.Kind = Contact.Parry;
                    GainPower(ref dst, PerfectPower);
                    if(src.IsSuper && (src.IsRien || !src.LegacyFinales)) ContinueSuper(ref src,Contact.Parry);
                    else
                    {
                        Enter(ref src, Motion.Recoil, 24);
                        src.Drift = new Impulse(-direction * 268, 8);
                    }
                    dst.Riposte = 17;
                    dst.Style.Earn(52);
                    PlatformEffects.OnParry(ref dst);
                    data.GuardDelta = Math.Min(10, 100 - dst.Stamina);
                    dst.Stamina += data.GuardDelta;
                    Enter(ref dst, Motion.Block, 3);
                    return 8;
                }
                int debit=StaminaCost(dst,GuardCost);
                bool held = dst.Stamina >= debit;
                data.GuardDelta = -Math.Min(debit, dst.Stamina);
                if(held) SpendStamina(ref dst,GuardCost,debit);
                else dst.Stamina=0;
                RestAfterSpend(ref dst);
                if (held)
                {
                    // Guard damage can break a shield, but never confirms a hit or procs a weapon.
                    int direct = Damage(src, dst, move, Math.Max(60, 100 - src.Combo * 10), src.FullRoute ? 110 : 100);
                    int chip = direct > 0 ? Math.Max(1, direct / 5) : 0;
                    ApplyContactDamage(ref dst,chip,ref data);
                    data.Kind = Contact.Block;
                    GainPower(ref dst, DefensePower);
                    Enter(ref dst, Motion.Block, 10);
                    dst.Drift = new Impulse(direction * 158, 8);
                    if(!src.LegacyFinales && src.IsSuper) ContinueSuper(ref src,Contact.Block);
                    else if(src.OrdinaryBranch)src.BlockedStrike=true;
                    src.Drift = new Impulse(-direction * 98, 6);
                    return 4;
                }
                data.Kind = Contact.Break;
                Enter(ref dst, Motion.Broken, GuardBreakFrames);
            }
            else
            {
                data.Kind = Contact.Hit;
                if(src.Skill==Skill.NCleave && !brace && !data.StaggerHit && CleavePincer(src,dst))
                    move=src.AdjustedMove=MoveBook.PairedCleave(src.LegacyBladeReach);
                // Leave time for both non-damaging turns and for the last legal tap.
                int nextWind = src.ManualStep > 0 && !src.FullRoute
                    ? src.Kit.GetMove(MoveBook.Manual(src.Manual, src.ManualStep)).Wind : 0;
                // Extra recovery belongs to the last boosted hit only. Extending a jab
                // would let a fresh opener bypass the normal link window.
                if(src.IsRien && src.IsSuper) dst.StunTicks=0;
                int stun = src.IsRien ? src.R.Stun : move.Ender ? 21 : Math.Max(24, nextWind + (src.IsSuper ? 15 : 11));
                if (move.Ender && src.Boosted && !src.IsSuper && !data.StaggerHit) stun += 3;
                if (!brace && (!echoOnly || !dst.Stunned))
                    Enter(ref dst, Motion.Stun, echoOnly?6:stun);
            }
            if (!armoredOpening) dst.Face = -direction;
            if(src.BladeFinale && !m.LegacySever)
            {
                // A parry or successful block has already returned. Lock reaction
                // and defence here, but award no hit, bonus, launch or damage yet.
                m.Sever=new SeverLock { Side=data.Source, X=data.X, Y=data.Y, Kind=data.Kind,
                    Stagger=data.StaggerHit, Brace=brace, Armored=armoredOpening };
                data.Kind=Contact.None;
                data.StaggerHit=false;
                LockSeverInput(ref src);
                LockSeverInput(ref dst);
                return SeverDuration;
            }
            return ResolveStrike(ref src,ref dst,ref data,m.LegacyScythe,m.Arena,brace,armoredOpening,pendingDodge);
        }

        static int ResolveStrike(ref Fighter src,ref Fighter dst,ref Feedback data,bool legacyScythe,
            byte arena,bool brace,bool armoredOpening,bool pendingDodge)
        {
            var move=src.Move;
            bool echoOnly=src.IsNinja && src.N.EchoOnly;
            src.Confirm = !echoOnly;
            if(!echoOnly)src.Combo++; // Phantom-only contact does not advance the real chain.
            if (move.Ender && !echoOnly) src.Stamina = Math.Min(100, src.Stamina + 5);
            if (!src.IsSuper && !src.BladeFinale && !echoOnly)
            {
                int gain = src.RouteKey == Key.K ? HeavyPower : PowerPerHit;
                if (move.Ender && src.Combo >= 3) gain += FinisherPower;
                GainPower(ref src, gain);
            }
            int scale = Math.Max(60, 110 - src.Combo * 10);
            if(src.IsNinja)scale=echoOnly?40:src.N.Double?scale*14/10:scale;
            int bonus = data.StaggerHit ? 125 : src.FullRoute ? 110 : 100;
            int damage = Damage(src, dst, move, scale, bonus);
            if(!echoOnly)src.Style.Hit(src);
            if (src.FullRoute) src.Style.Earn(src.IsSuper ? 100 : 48);
            if(src.BladeFinale && src.N.Armed && !brace && data.Kind==Contact.Hit)
                damage=dst.Hp+dst.Shield;
            PlatformEffects.OnHitTaken(ref dst);
            ApplyContactDamage(ref dst,damage,ref data);
            GainHurtPower(ref dst, data.HpDamage);
            dst.Style.Hurt();
            if(src.IsNinja)dst.DefenseDown.Apply(EffectSource.Blade,2);
            WeaponEffects.OnHit(ref src, ref dst, ref data);
            PlatformEffects.RecoverBlood(ref src, data.HpDamage + data.HeatDamage);
            dst.Load = Math.Min(dst.LoadLimit, dst.Load + Impact(src) + data.BurstLoad);
            dst.LoadQuiet = LoadDelay;
            if (brace)
            {
                // Normal damage, passives, hit credit and stagger buildup still apply.
                // Only the hit reaction and displacement are suppressed on survival.
                if (dst.Hp>0)
                {
                    if (!armoredOpening) dst.ArmorSpent = true;
                    data.Armored = true;
                    return HitStop(src);
                }
                Enter(ref dst, Motion.Stun, 24);
            }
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
            else if (dst.Load >= dst.LoadLimit && move.Ender && dst.Hp > 0)
            {
                Enter(ref dst, Motion.Stagger, StaggerTime);
                dst.TapTime = 0;
            }
            // Only a connected final scythe locks both sides through the pose.
            // Both clocks freeze during hit-stop. Late contacts pay only the remainder.
            if (!src.LegacyFinales && src.IsRien && src.IsSuper && src.FullRoute && dst.Hp>0)
            {
                dst.Length = Math.Max(dst.Length, src.Length-src.Age);
                dst.StunTicks = 0;
                if (data.StaggerHit) dst.Protection = dst.Length + SafeTime;
            }
            if(!pendingDodge || dst.Mode!=Motion.Stun) dst.Buffer = 0;
            if(src.IsNinja && !data.StaggerHit && !dst.Staggered && data.Kind==Contact.Hit &&
                BladeHit(ref src,ref dst,arena))return HitStop(src);
            // The finale cuts on impact. A lethal regular hit cannot advance to its later cut.
            bool backCut=!legacyScythe && src.ScytheEnd && (src.IsSuper || dst.Hp==0);
            if(backCut)
                Rien.CrossScythe(ref src,ref dst);
            else if (MoveBook.Passes(src.Skill))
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
            if(src.IsRien && !dst.Staggered) distance=Rien.Pull(src,dst,distance);
            int lift = dst.Staggered ? 196 : move.Lift;
            // Launch away from the exit independently of the back-facing pose.
            int launchDir=backCut ? -src.Face : src.GroundSpin ? data.Direction : src.Face;
            int room = launchDir > 0 ? Right - dst.X : dst.X - Left;
            int knock = Math.Min(distance, room);
            Launch(ref dst,launchDir*knock,ticks,lift,src.Skill);
            if (knock < distance)
                src.Drift = new Impulse(-launchDir * (distance - knock), ticks);
            return HitStop(src);
        }
    }
}
