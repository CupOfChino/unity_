#define DUL9
// Public training opponent from the third Boss tournament. Based on CatBossVal.
using System;

namespace Duel.Core.Training
{

public sealed class CatTrainerVal : IDuelStrategy
{
    // --- Shared telemetry (primarily for anti-Rien & exact frame lag tracking) ---
    readonly bool[] _liveRing = new bool[32];
    int _lastFrame = -1;
    int _takenHits;
    bool _wasStunned;
    int _prevSelfAge;

    int _parryTick = -100;
    int _lastBlockFrame = -100;
    int _clashFrame = -100;
    int _clashLength;
    int _clashCount;
    int _baitUntil = -100;
    Motion _prevSelfMode;

    int _lastObsFrame = -1;
    Motion _prevEnemyMode;
    int _guardSense;
    int _dodgeSense;
    int _retreatSense;
    int _retreatDashUntil = -100;
    int _dodgeProbeUntil = -100;
    int _nextDodgeProbe;

    Role _cutInRole;
    bool _cutInBloom;
    int _cutInSide;
    int _afterCutInLive = 9999;
    int _perchUntil;

    int _v1BaitTicks;
    int _oppDodgeFrame = -100;

    void ResetIfNewMatch(in StrategyFrame m)
    {
        if (m.Frame != 0 && m.Frame > _lastFrame) return;
        Array.Clear(_liveRing, 0, _liveRing.Length);
        _takenHits = 0;
        _wasStunned = false;
        _prevSelfAge = 0;
        _parryTick = -100;
        _lastBlockFrame = -100;
        _clashFrame = -100;
        _clashLength = 0;
        _clashCount = 0;
        _baitUntil = -100;
        _prevSelfMode = Motion.Idle;
        _lastObsFrame = -1;
        _prevEnemyMode = Motion.Idle;
        _guardSense = 0;
        _dodgeSense = 0;
        _retreatSense = 0;
        _retreatDashUntil = -100;
        _dodgeProbeUntil = -100;
        _nextDodgeProbe = 0;
        _cutInRole = Role.Val;
        _cutInBloom = false;
        _cutInSide = 0;
        _afterCutInLive = 9999;
        _perchUntil = 0;
        _v1BaitTicks = 0;
        _oppDodgeFrame = -100;
    }

    int CountLiveLag(int oppFrame, int curFrame)
    {
        int lag = 0;
        int start = Math.Max(0, oppFrame + 1);
        for (int f = start; f <= curFrame; f++)
            if (_liveRing[f & 31]) lag++;
        return lag;
    }

    static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

    static int ProjectY(in Fighter f, int wind, bool platforms)
    {
        if (!f.Airborne) return f.Y;
        const int half = Fight.JumpFrames / 2;
        int y = f.Y + f.SpeedY * wind - Fight.JumpHeight * wind * (wind + 1) / (half * half);
        if (platforms && f.Y > Fight.PlatformHeight && Fight.AbovePlatform(f.X))
            return Math.Max(Fight.PlatformHeight, y);
        return Math.Max(0, y);
    }

    static int EstimateEnemyX(in Fighter b, int lag, out int vel)
    {
        int x = b.X;
        vel = 0;
        if (b.Mode == Motion.Walk && !b.Supplying)
        {
            vel = b.Direction * (b.Airborne ? 25 : b.Direction != b.Face ? Fight.BackSpeed : b.Running ? Fight.RunSpeed : Fight.WalkSpeed);
            vel = vel * (100 + b.Speed) / 100;
            x += vel * lag;
        }
        else if (b.Mode == Motion.Dash)
        {
            vel = b.Direction * Fight.DashSpeed * (100 + b.Speed) / 100;
            x += vel * Math.Min(lag, Math.Max(0, b.Length - b.Age));
        }
        else if (b.Mode == Motion.Evade && !b.Crossed)
        {
            vel = b.Direction * (b.Direction == b.Face ? 62 : 38);
            x += vel * Math.Min(lag, Math.Max(0, 12 - b.Age));
        }
        else if (b.Attacking && !b.Chasing && !b.Crossed)
        {
            var mv = b.Move;
            bool hidden = b.IsRien && b.R.Index < 0;
            int w = hidden ? (b.RouteKey == Key.J ? 10 : b.RouteKey == Key.K ? 10 : 13) : (mv?.Wind ?? 10);
            int travel = hidden ? 75 : ((mv?.Travel ?? 0) + (b.Lunging ? 370 : 0));
            if (b.IsRien && !b.IsSuper && b.R.Dir > 0)
                travel += b.RouteKey == Key.K ? 445 : b.RouteKey == Key.L ? 265 : 155;
            int half = w / 2, steps = Math.Max(1, w - half);
            int age = b.Age + lag;
            int moved = (Clamp(age - half, 0, steps) - Clamp(b.Age - half, 0, steps)) * travel / steps;
            x += b.Face * moved;
        }

        if (b.Drift.Moving)
        {
            var dr = b.Drift;
            for (int i = 0; i < lag && dr.Moving; i++)
                x += dr.Next();
        }

        return Clamp(x, Fight.Left, Fight.Right);
    }

    static Key EdgeSafe(Key desired, Key prev)
    {
        Key atk = desired & (Key.Attacks | Key.Dodge | Key.Jump | Key.Finale);
        if ((prev & atk) != 0)
            return desired & ~atk;
        return desired;
    }

    static Key Fire(in Fighter a, Key key, bool boost)
    {
        if ((a.Previous & (key & Key.Attacks)) != 0)
            return Key.None;
        if (boost && a.Ammo > 0 && (a.Previous & Key.Special) == 0)
            key |= Key.Special;
        return key;
    }

    public Key Next(StrategyFrame m)
    {
        ResetIfNewMatch(m);
        _lastFrame = m.Frame;

        if (m.Over || m.Knockout) return Key.None;

        var a = m.Self;
        var b = m.Opponent;

        bool live = m.Stop == 0 && m.Intro == 0 && m.Unmask == 0;
        _liveRing[m.Frame & 31] = live;

        if (m.Intro > 0)
        {
            _cutInRole = b.Role;
            _cutInBloom = b.BloodBloom;
            _cutInSide = m.IntroSide;
            _afterCutInLive = 0;
            return Key.None;
        }
        if (m.Unmask > 0) return Key.None;
        if (live && _afterCutInLive < 9999) _afterCutInLive++;

        if (!a.Stunned) _takenHits = 0;
        else if (!_wasStunned || a.Age < _prevSelfAge) _takenHits++;
        _wasStunned = a.Stunned;
        _prevSelfAge = a.Age;

        if (a.Mode == Motion.Block && _prevSelfMode != Motion.Block)
        {
            _lastBlockFrame = m.Frame;
            if (a.Length == 3) _parryTick = m.Frame;
        }
        if (a.Mode == Motion.Recoil && _prevSelfMode != Motion.Recoil && a.Length <= 16)
        {
            _clashFrame = m.Frame;
            _clashLength = a.Length;
            _clashCount++;
        }
        if (a.Attacking && a.Confirm) _clashCount = 0;
        _prevSelfMode = a.Mode;

        int effLag = CountLiveLag(m.OpponentFrame, m.Frame);
        if (m.OpponentFrame != _lastObsFrame)
        {
            _lastObsFrame = m.OpponentFrame;
            if (b.Mode == Motion.Evade && _prevEnemyMode != Motion.Evade)
            {
                _dodgeSense++;
                _oppDodgeFrame = m.Frame;
            }
            _prevEnemyMode = b.Mode;
            if (b.Mode == Motion.Walk && b.Direction != b.Face) _retreatSense = Math.Min(100, _retreatSense + 2);
            else if (m.OpponentFrame % 3 == 0) _retreatSense = Math.Max(0, _retreatSense - 1);
            if (b.Mode == Motion.Guard) _guardSense = Math.Min(140, _guardSense + 2);
            else if (b.Mode == Motion.Block) _guardSense = Math.Min(140, _guardSense + 1);
            else if (m.OpponentFrame % 4 == 0) _guardSense = Math.Max(0, _guardSense - 1);
        }

        // Route A: Rien 8-0 proven core
        if (b.IsRien)
            return DecideVsRien(in m, effLag);

        // Route B: Boss Valencina Aggressive Palermo/Execution/Hare Core (beats Val 8-0, beats Verg!)
        return DecideBossGeneral(in m, effLag);
    }

    // =========================================================================
    // ROUTE B: DUL9 RAID BOSS VALENCINA (Val & Vergil)
    // =========================================================================
    Key DecideBossGeneral(in StrategyFrame m, int lag)
    {
        if (m.Stop > 0 && m.Stop != 3)
        {
            // Still buffer Escape during hitstop
            if (m.Self.Stunned && m.Self.EscapeReady && !m.Self.Staggered && !m.Self.Protected && !m.Self.EscapeQueued &&
                (m.Self.CanEscape(m.Opponent) || (_takenHits >= 3 && !m.Opponent.IsSuper)))
                return (m.Self.Previous & Key.Guard) == 0 ? Key.Guard : Key.None;
            return Key.None;
        }

        ref readonly var a = ref m.Self;
        ref readonly var b = ref m.Opponent;

        int facing = a.Face != 0 ? a.Face : (b.X >= a.X ? 1 : -1);
        int moveDir = b.X >= a.X ? 1 : -1;
        Key back = facing > 0 ? Key.Left : Key.Right;
        Key moveFwd = moveDir > 0 ? Key.Right : Key.Left;
        Key moveBack = moveDir > 0 ? Key.Left : Key.Right;

        int bEstX = EstimateEnemyX(b, lag, out int vel);
        int dNow = Math.Abs(a.X - b.X);
        int dEst = Math.Abs(a.X - bEstX);
        int dMin = Math.Min(dNow, dEst);
        int h = Math.Abs(a.Y - ProjectY(b, lag, m.Platforms));
        int bRecLeft = EstimateBossRecovery(in b, lag);
        int bParryLeft = Math.Max(0, b.ParryLock - lag);
        int wallSpaceBehind = moveDir > 0 ? Math.Max(0, a.X - Fight.Left) : Math.Max(0, Fight.Right - a.X);

        bool canAttack = (a.Free || a.EarlyCounter || (a.Mode == Motion.Dash && a.Age >= 2)) && a.Hp > 0;
        bool canDodge = (a.Free || a.EarlyCounter) && !a.Airborne && a.DodgeLock == 0 && a.Stamina >= (a.EyeHot ? 20 : 15);
        bool canGuard = a.Free && !a.Airborne && a.Stamina >= 14;
        bool isDUL9 = false;
#if DUL9
        isDUL9 = true;
        bool linkReady = a.LinkReady;
#else
        bool linkReady = a.Confirm;
#endif

        // 1. Cut-in counterplay
        if (_cutInSide < 0 && _afterCutInLive <= 24)
        {
            if (_cutInRole == Role.Val)
            {
                if (_afterCutInLive >= 14 && _afterCutInLive <= 18 && dMin <= 860) return Key.Guard;
                if (_afterCutInLive <= 13) return dMin < 820 ? moveBack : Key.None;
            }
            else if (_cutInRole == Role.Verg && _cutInBloom && _afterCutInLive >= 12 && _afterCutInLive <= 16 && dMin <= 1040)
                return Key.Guard;
        }

        // 2. Attack Continuation / Routes / Execution / Whiff Dodge-cancel
        if (a.Attacking)
        {
            return DecideBossAttackContinue(in m, in a, in b, moveFwd, moveBack, dMin, linkReady);
        }

        if (m.Stop > 0) return Key.None;

        // 3. Hitstun Escape (Stun & Stagger)
        if (a.Stunned)
        {
            if (a.EscapeReady && !a.Staggered && !a.Protected && !a.EscapeQueued &&
                (a.CanEscape(b) || (_takenHits >= 2 && a.Stamina >= 45) || a.Hp < a.Kit.Stats.MaxHp * 45 / 100 || b.ManualStep >= 2))
                return (a.Previous & Key.Guard) == 0 ? Key.Guard : Key.None;
            return Key.None;
        }

        // Instant Parry Riposte
        if (a.Mode == Motion.Block && a.Age >= a.Length - 2 && a.Buffer == Key.None && !b.IsSuper && h < 185 && a.Length == 3 && a.Riposte > 0)
        {
            if (a.Charged && a.Stamina >= 20 && !b.Staggered && dMin < 940)
                return AddBoostIfHelpful(back | Key.J, in a, dMin, 1);
            if (a.RabbitTime > 0 && dMin < 860)
                return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
            if (a.Stamina >= 28 && dMin < 640 && dMin > 360)
                return Key.K | (a.Ammo >= 1 ? Key.Special : Key.None);
            if (a.Stamina >= 28 && dMin <= 740)
                return Key.L | (a.Ammo >= 1 ? Key.Special : Key.None);
            if (dMin < 800)
                return Key.J | (a.Ammo >= 1 ? Key.Special : Key.None);
        }

        // Platform transitions
        if (a.Airborne)
        {
            return canAttack ? moveFwd : Key.None;
        }
        if (m.Platforms)
        {
            int estY = ProjectY(b, lag, true);
            if (a.OnPlatform && estY < 120 && Math.Abs(a.X - b.X) > 160 && !b.Airborne)
                return EdgeSafe(Key.Down, a.Previous);
            if (b.OnPlatform && !a.OnPlatform && h > 180)
            {
                if (dNow < 700 && Fight.AbovePlatform(a.X) && a.Stamina >= 10)
                    return EdgeSafe(moveFwd | Key.Jump, a.Previous);
                return moveFwd;
            }
        }

        // 4. Threat Detection
        int hitIn = EstimateBossThreat(in a, in b, lag, dNow, dEst, out bool heavyThreat, out bool guardBreakThreat);
        bool urgentThreat = hitIn >= 0 && hitIn <= 8;
        bool soonThreat = hitIn >= 0 && hitIn <= 15;

        // Continue reload if safe & nearly done
        bool midReload = a.NeedsAmmo && a.ResupplyTicks > 0;
        if (midReload && !urgentThreat && hitIn != 9 && !(b.Supplying && dMin < 920))
        {
            int ticksNeed = 42 - a.ResupplyTicks;
            if (ticksNeed <= 16 && dMin > 520 && !b.IsSuper)
                return Key.Special | (dMin < 850 && wallSpaceBehind > 260 ? moveBack : Key.None);
            if (dMin > 680 && !soonThreat)
                return Key.Special | (wallSpaceBehind > 260 ? moveBack : Key.None);
        }

        // 5. Defensive / Counter-Boss Responses (Armor Execution, Hare->Rabbit, Eye-Dodge, Parry)
        if (urgentThreat)
        {
            if (isDUL9 && canAttack && a.Charged && a.Stamina >= 25 &&
                !b.Protected && !b.Airborne && !b.IsSuper &&
                b.Mode != Motion.Guard && dMin <= 780)
            {
                return AddBoostIfHelpful(back | Key.J, in a, dMin, 1);
            }

            if (canAttack && a.RabbitTime > 0 && dMin <= 580 && !b.Protected &&
                b.Mode != Motion.Guard && !heavyThreat &&
                (b.Mode != Motion.Attack || (b.Move.Force <= 1 && hitIn >= 6)))
            {
                return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
            }

            bool preferDodge = canDodge && !a.EyeHot && a.Eye >= 8 &&
                               a.Stamina >= a.CancelCost + 18 &&
                               (guardBreakThreat || a.Stamina < 38 ||
                                (b.Role == Role.Verg && dMin < 520 && (heavyThreat || b.IsSuper)));
            if (preferDodge)
            {
                Key dodgeDir = wallSpaceBehind > 420 && (b.IsSuper || heavyThreat) ? moveFwd : (dNow < 360 ? moveFwd : moveBack);
                return Key.Dodge | dodgeDir;
            }

            if (canGuard && a.Stamina >= 22)
            {
                if (a.ParryLock == 0 || hitIn <= 6 || b.IsSuper)
                    return Key.Guard;
                if (wallSpaceBehind > 260 && hitIn >= 6)
                    return moveBack;
                return Key.Guard;
            }

            if (canDodge && a.Stamina >= a.CancelCost + 10)
                return Key.Dodge | (dNow < 420 ? moveFwd : moveBack);
        }

        // 6. Execution (Boss Super) Trigger — DUL9 unstoppable chain + OpeningArmor
        if (canAttack && a.Charged && a.Stamina >= 25 && !b.Protected && !b.Airborne && !b.IsSuper)
        {
            bool recentDodgeLocked = (m.Frame - _oppDodgeFrame <= 24) || b.DodgeLock > lag + 3;
            bool vergCantDodge = b.Role != Role.Verg || recentDodgeLocked || (b.Attacking && !b.Spent) || b.Staggered || b.Supplying || b.Mode == Motion.Recoil || b.Stamina < 20 || a.Hp <= 1050;
            bool targetBusy = b.Supplying || b.Staggered || b.Mode == Motion.Recoil || b.Mode == Motion.Broken ||
                              b.Mode == Motion.Dash || recentDodgeLocked ||
                              (b.Mode == Motion.Attack && !MoveBook.Passes(b.Skill)) ||
                              (b.Mode == Motion.Guard && (bParryLeft >= 8 || b.Age + lag >= 6) && (b.Role != Role.Verg || recentDodgeLocked || a.Hp <= 1050));
            bool safeSuperWindow = isDUL9
                ? (vergCantDodge && dNow <= 830 && (targetBusy || a.Riposte > 0 || (b.Mode != Motion.Guard && bParryLeft > 0 && dNow <= 710)))
                : (dNow <= 690 && (b.Staggered || b.Supplying || a.Riposte > 0));

            if (safeSuperWindow)
                return back | Key.J | (a.Ammo >= 4 ? Key.Special : Key.None);
        }

        // 7. Punish Opponent Resupplying (Vergil 60f shield, Val 42f ammo)
        if (b.Supplying && !b.Protected)
        {
            if (canAttack)
            {
                if (a.RabbitTime > 0 && dMin <= 590)
                    return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
                if (dMin <= 600)
                    return AddBoostIfHelpful(Key.K, in a, dMin, 1);
                if (dMin <= 740)
                    return AddBoostIfHelpful(Key.L, in a, dMin, 1);
            }
            if (a.Free && dMin > 580)
                return BossAdvance(in a, moveFwd, dMin);
        }

        // 8. Immediate Riposte / Hare->Rabbit / Whiff & Recovery Punish
        if (canAttack && !b.Protected && !b.Airborne)
        {
            bool oppGuardingOrParryReady = b.Mode == Motion.Guard ||
                                           (b.Role == Role.Verg && dMin < 640 && bParryLeft == 0 && b.Free && !b.Supplying && b.Mode != Motion.Dash);

            if (a.Riposte > 0 && dMin <= 680)
            {
                if (a.Charged && a.Stamina >= 25 && isDUL9)
                    return back | Key.J | (a.Ammo >= 3 ? Key.Special : Key.None);
                if (a.RabbitTime > 0 && dMin <= 585)
                    return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
                if (dMin <= 600 && a.Stamina >= 32)
                    return Key.K | (a.Ammo >= 1 ? Key.Special : Key.None);
                if (dMin <= 730 && a.Stamina >= 32)
                    return Key.L | (a.Ammo >= 2 ? Key.Special : Key.None);
                if (dMin <= 385)
                    return Key.J;
            }

            if (a.RabbitTime > 0 && dMin <= 575 && (!oppGuardingOrParryReady || bRecLeft >= 6))
                return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);

            if (bRecLeft >= 8 && b.Mode != Motion.Guard && dMin <= 740)
            {
                if (dMin <= 595 && a.Stamina >= 30)
                    return AddBoostIfHelpful(Key.K, in a, dMin, 1);
                if (dMin <= 740 && a.Stamina >= 34 && (bRecLeft >= 11 || b.Tremor >= 3))
                    return AddBoostIfHelpful(Key.L, in a, dMin, 1);
                if (dMin <= 385 && bRecLeft >= 6)
                    return Key.J | (a.Ammo >= 3 ? Key.Special : Key.None);
            }

            if (b.Mode != Motion.Guard && b.Mode != Motion.Block)
            {
                bool vergDodgeLocked = b.Role == Role.Verg && ((m.Frame - _oppDodgeFrame <= 18) || b.DodgeLock > lag + 4);
                bool trailingOrRetreat = a.Hp < b.Hp - 60 || b.Direction == moveDir;
                bool safeFromInstantParry = bParryLeft >= 8 || b.Mode == Motion.Dash || b.Mode == Motion.Walk || (b.Role == Role.Val && b.Free) || trailingOrRetreat || vergDodgeLocked;
                if (safeFromInstantParry && a.Stamina >= 40)
                {
                    // When rival actively react-dodges heavies (_dodgeSense >= 2), open with 6f Force-1 Cut -> Point OR bait Dodge into Execution!
                    if (_dodgeSense >= 2 && b.Role == Role.Verg && !vergDodgeLocked && dNow <= 375 && a.Stamina >= 44)
                        return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
                    if (dMin <= 585 && dNow >= 390)
                        return AddBoostIfHelpful(Key.K, in a, dMin, 1);
                    if (dMin <= 720 && dNow > 585 && (b.Mode == Motion.Dash || b.Direction == -moveDir || trailingOrRetreat))
                        return AddBoostIfHelpful(Key.L, in a, dMin, 1);
                    if (dNow <= 375)
                        return Key.J | (a.Ammo >= 3 ? Key.Special : Key.None);
                }
            }
        }

        // 9. Safe Palermo Ammo Reload Window (keep pressure on Vergil so he never freely casts Baptism at gap > 720!)
        if (a.Free && a.NeedsAmmo && !soonThreat && !b.Supplying)
        {
            bool emptyUrgent = a.Ammo == 0 && ((b.Role != Role.Verg && dMin > 900) || (b.Role == Role.Verg && dMin > 1380) || (b.Staggered && bRecLeft >= 40) || (b.Mode == Motion.Evade && dMin > 780));
            bool topOffSafe = a.Ammo <= 1 && dMin > (b.Role == Role.Verg ? 1480 : 1180) && a.Stamina >= 45 && !b.IsSuper;
            if (emptyUrgent || topOffSafe)
            {
                Key drift = b.Role != Role.Verg && dMin < 1050 && wallSpaceBehind > 260 ? moveBack : Key.None;
                return Key.Special | drift;
            }
        }

        // Beat Opponent Evade (especially Vergil's Dodge!): Guard his EarlyCounter or punish late Evade!
        if (b.Mode == Motion.Evade && dNow <= 620 && h < 180)
        {
            int bEvAge = b.Age + lag;
            if (bEvAge < 12 && a.ParryLock == 0 && a.Stamina >= 24)
                return Key.Guard;
            if (bEvAge >= 12 && canAttack && a.Stamina >= 30 && dNow <= 590)
                return AddBoostIfHelpful(Key.K, in a, dMin, 1);
        }

        // 10. Neutral Spacing, Anti-Guard Baiting (break cornered/conserve Guard stalemates!)
        if (b.Role == Role.Verg && dMin < 540 && (b.Mode == Motion.Guard || (bParryLeft == 0 && !b.Attacking && !b.Supplying)))
        {
            _v1BaitTicks++;
            if (_v1BaitTicks >= 18 && b.Mode == Motion.Guard && canAttack)
            {
                if (a.Charged && a.Stamina >= 22 && isDUL9)
                    return back | Key.J | (a.Ammo >= 3 ? Key.Special : Key.None);
                if (dNow <= 450 && canDodge && !a.EyeHot && a.Stamina >= 36)
                    return Key.Dodge | moveFwd;
                if (dNow <= 600 && a.Stamina >= 32)
                    return AddBoostIfHelpful(Key.K, in a, dMin, 0);
            }
            if (dNow < 425 && wallSpaceBehind > 250 && _v1BaitTicks < 18)
                return moveBack;
            if (_v1BaitTicks % 24 == 0 && a.ParryLock == 0 && a.Stamina >= 40 && dNow < 480)
                return Key.Guard;
            if (dNow <= 540 && !soonThreat && _v1BaitTicks < 18)
                return a.Ammo <= 1 && dNow > 510 && b.Mode != Motion.Dash && !a.SpecialUsed ? Key.Special : Key.None;
        }
        else
        {
            _v1BaitTicks = 0;
        }

        if (dEst > 620 && (dEst > 680 || b.Direction == moveDir || a.Hp < b.Hp))
            return BossAdvance(in a, moveFwd, Math.Max(dEst, b.Direction == moveDir || a.Hp < b.Hp ? 900 : 0));
        if (dEst < 340 && !a.Attacking && a.Stamina < 30)
            return wallSpaceBehind > 240 ? moveBack : Key.None;
        if (dEst > 510)
            return moveFwd;
        if (dNow < 395 && b.Mode == Motion.Idle && bParryLeft == 0)
            return wallSpaceBehind > 200 ? moveBack : Key.None;

        return moveFwd;
    }

    static Key AddBoostIfHelpful(Key k, in Fighter a, int dist, int minAmmoReserve)
    {
        if (a.Ammo >= minAmmoReserve + 1 && dist <= 760)
            return k | Key.Special;
        return k;
    }

    static Key DecideBossAttackContinue(
        in StrategyFrame m,
        in Fighter a,
        in Fighter b,
        Key fwd,
        Key back,
        int dMin,
        bool linkReady)
    {
        if (a.Manual == Route.Execution)
        {
            if (a.FullRoute) return Key.None;
            bool wantBoost = a.Ammo > 0 && (a.ManualStep >= 4 || a.Ammo >= 3 || (a.ManualStep == 1 && b.Shield > 0 && a.Ammo >= 2));
            if (linkReady) return Key.J | (wantBoost ? Key.Special : Key.None);
            if (a.ManualStep == 5 && !a.Boosted && a.Ammo > 0 && a.Age < a.Move.Wind / 2)
                return Key.Special;
            return Key.None;
        }

        if (a.Skill == Skill.Hare || a.Manual == Route.Rabbit)
        {
            if (!a.FullRoute && linkReady)
                return Key.J | (a.Ammo >= 1 ? Key.Special : Key.None);
            return Key.None;
        }

        if (a.Skill == Skill.Point || a.Manual == Route.Bullet)
        {
            if (a.FullRoute) return Key.None;
            if (linkReady)
            {
                if (a.ManualStep <= 1) return Key.J | Key.K | (a.Ammo >= 3 ? Key.Special : Key.None);
                return Key.K | (a.Ammo >= 1 ? Key.Special : Key.None);
            }
            return Key.None;
        }

        if (a.Skill == Skill.Sweep || a.Manual == Route.Elephant)
        {
            if (a.FullRoute) return Key.None;
            if (linkReady)
            {
                if (a.ManualStep == 0) return Key.K | Key.L | (a.Ammo >= 3 ? Key.Special : Key.None);
                bool spend = a.Ammo >= 4 || (a.ManualStep >= 2 && a.Ammo >= 1);
                return Key.L | (spend ? Key.Special : Key.None);
            }
            return Key.None;
        }

        if (linkReady)
        {
            if (a.Skill == Skill.Cut)
            {
                if (dMin <= 580 && a.Stamina >= 24) return Key.K | (a.Ammo >= 2 ? Key.Special : Key.None);
                return Key.J;
            }
            if (a.Skill == Skill.Rise) return Key.J | (a.Ammo >= 2 ? Key.Special : Key.None);
            if (a.Skill == Skill.Return) return Key.J | (a.Ammo >= 1 ? Key.Special : Key.None);
        }

        if (!linkReady && a.Spent && !a.Confirm && !a.IsSuper && a.Age >= a.Move.Wind + 3 && dMin <= 580)
        {
            // If opponent just Dodged our swing, Dodge-cancel our recovery to evade their EarlyCounter & earn RabbitTime!
            if (b.Mode == Motion.Evade && !a.Airborne && a.DodgeLock == 0 && a.Stamina >= a.CancelCost + 12)
                return EdgeSafe(Key.Dodge | fwd, a.Previous);
            if (b.Attacking && !b.Spent)
            {
                int oppHitIn = Math.Max(0, b.Move.Wind - b.Age - Math.Max(0, m.Frame - m.OpponentFrame));
                if (oppHitIn <= 8)
                {
                    if (a.Free && !a.Airborne && a.Stamina >= 24 && a.ParryLock == 0) return Key.Guard;
                    if (!a.Airborne && a.DodgeLock == 0 && a.Stamina >= a.CancelCost + 12) return EdgeSafe(Key.Dodge | fwd, a.Previous);
                }
            }
        }
        return Key.None;
    }

    static Key BossAdvance(in Fighter a, Key fwd, int dist)
    {
        if (dist > 820 && a.Stamina >= 48 && a.Mode == Motion.Walk && (a.Age & 3) == 1)
            return Key.None;
        return fwd;
    }

    static int EstimateBossRecovery(in Fighter b, int lag)
    {
        if (b.Staggered) return Math.Max(0, b.StunTicks - lag);
        if (b.Mode == Motion.Recoil || b.Mode == Motion.Broken || b.Mode == Motion.Block || b.Mode == Motion.Stun)
            return Math.Max(0, b.Length - b.Age - lag);
        if (b.Attacking)
        {
            int estAge = b.Age + lag;
            if (b.Spent || estAge >= b.Move.Wind + b.Move.Active)
                return Math.Max(0, b.Length - estAge);
        }
        return 0;
    }

    static int EstimateBossThreat(in Fighter a, in Fighter b, int lag, int dNow, int dEst, out bool heavyThreat, out bool guardBreakThreat)
    {
        heavyThreat = false;
        guardBreakThreat = false;
        if (b.Staggered || b.Supplying || b.Mode == Motion.Recoil || b.Mode == Motion.Broken || b.Mode == Motion.Stun)
            return -1;
        if (b.Attacking && !b.Spent)
        {
            var mv = b.Move;
            int estAge = b.Age + lag;
            int windLeft = mv.Wind - estAge;
            if (windLeft < -mv.Active) return -1;
            int reach = mv.Reach + mv.Travel + (b.Lunging || b.IsSuper ? 260 : 40);
            if (Math.Min(dNow, dEst) <= reach)
            {
                heavyThreat = mv.Force >= 2 || b.IsSuper;
                guardBreakThreat = (a.Stamina < 28 && !b.IsSuper) || (mv.Force >= 3 && a.Stamina < 36);
                return Math.Max(0, windLeft);
            }
        }
        if (b.Mode == Motion.Dash && b.Direction == -Math.Sign(b.X - a.X) && dEst <= 480)
            return 2;
        return -1;
    }

    // =========================================================================
    // ROUTE A: PROVEN 8-0 ANTI-RIEN ENGINE
    // =========================================================================
    Key ConfirmFollowRien(in StrategyFrame m)
    {
        var a = m.Self;
        bool linkReady = a.Confirm;
#if DUL9
        if (a.IsSuper && !a.IsRien && !a.FullRoute) linkReady = a.LinkReady;
#endif
        if (!linkReady || a.Move.Ender || a.FullRoute) return Key.None;
        if ((a.Buffer & Key.Attacks) != 0) return Key.None;
        if (m.Stop > 0 && m.Stop != 3) return Key.None;
        if (a.Age > a.LinkEnd - 1) return Key.None;

        Key k = Key.None;
        Skill next = Skill.None;
        bool useAmmo = false;
        if (a.ManualStep > 0)
        {
            next = MoveBook.Manual(a.Manual, a.ManualStep);
            k = a.RouteKey;
            useAmmo = a.Ammo > 0 && (next == Skill.Thrust || next == Skill.Volley || next == Skill.Execute ||
                (a.Manual == Route.Bullet && next == Skill.Twin));
            if (a.Manual == Route.Execution && a.Ammo > 1 && (next == Skill.Turn || next == Skill.Pursuit))
                useAmmo = true;
        }
        else
        {
            switch (a.Skill)
            {
                case Skill.Cut:
                    if (a.Stamina >= 20 && !a.Airborne) { k = Key.K; next = Skill.Point; useAmmo = true; }
                    else { k = Key.J; next = Skill.Rise; }
                    break;
                case Skill.Rise:
                    if (a.Stamina >= 10 && a.Ammo >= 2) { k = Key.K; next = Skill.Pierce; }
                    else { k = Key.J; next = Skill.Sever; }
                    useAmmo = a.Ammo > 0 && m.Opponent.Hp < 320;
                    break;
                case Skill.Point:
                    k = Key.J | Key.K; next = Skill.Twin; useAmmo = true;
                    break;
                case Skill.Sweep:
                    if (a.Stamina >= 17 && !a.Airborne && (a.Ammo >= 2 || a.Stamina >= 45) && (!m.Opponent.EscapeReady || m.Opponent.Hp < 450))
                    {
                        k = Key.K | Key.L; next = Skill.Thrust; useAmmo = true;
                    }
                    else { k = Key.L; next = Skill.Return; }
                    break;
                case Skill.Return:
                    k = Key.L; next = Skill.Sever; useAmmo = a.Ammo >= 3;
                    break;
                default:
                    k = a.RouteKey; next = a.Move.Chain(k);
                    break;
            }
        }
        if (next == Skill.None || (a.Airborne && !Fight.CanAir(next))) return Key.None;
        return Fire(a, k, useAmmo);
    }

    Key DecideVsRien(in StrategyFrame m, int effLag)
    {
        var a = m.Self;
        var b = m.Opponent;

        int estX = EstimateEnemyX(b, effLag, out int vel);
        int side = estX >= a.X ? 1 : -1;
        int d = Math.Abs(estX - a.X);
        if (Math.Abs(a.Y - b.Y) < Fight.BodyHeight) d = Math.Max(Fight.Gap, d);
        if (a.Free && Math.Abs(a.Y - b.Y) < Fight.BodyHeight && a.Face != side && d < 1000)
        {
            side = a.Face;
            d = Math.Min(500, d);
            estX = Clamp(a.X + side * d, Fight.Left, Fight.Right);
        }

        int estY = ProjectY(b, effLag, m.Platforms);
        int h = Math.Abs(a.Y - estY);
        Key front = side > 0 ? Key.Right : Key.Left;
        Key away = side > 0 ? Key.Left : Key.Right;
        Key back = a.Face > 0 ? Key.Left : Key.Right;
        int wall = side > 0 ? a.X - Fight.Left : Fight.Right - a.X;
        int oppAge = b.Age + effLag;

        if (a.Stunned && a.EscapeReady && !a.Staggered && !a.Protected && !a.EscapeQueued &&
            (a.CanEscape(b) || (_takenHits >= 3 && !b.IsSuper) || a.Load >= a.LoadLimit * 80 / 100))
            return (a.Previous & Key.Guard) == 0 ? Key.Guard : Key.None;

        if (a.Attacking)
        {
            bool canLink = a.Confirm;
#if DUL9
            if (a.IsSuper && !a.IsRien && !a.FullRoute) canLink = a.LinkReady;
#endif
            if (canLink && !a.Move.Ender && !a.FullRoute)
                return ConfirmFollowRien(m);
        }

        if (m.Stop > 0) return Key.None;

        bool grounded = !a.Airborne && a.JumpStart == 0 && a.LandLag <= 1;
        if (a.JumpStart > 0) return front;
        if (a.Free && a.LandLag > 1) return Key.None;

        int bonus = a.Riposte > 1 ? 370 : 0;
        if (a.Mode == Motion.Block && a.Age >= a.Length - 2 && a.Buffer == Key.None && !b.IsSuper && h < 180)
        {
            if (a.Riposte > 0 && a.Charged && a.Stamina >= 20 && a.Length == 3 && !b.Staggered && d < 960)
                return Fire(a, back | Key.J, a.Ammo > 1);
            // Block-punish Rien Rapier/Awl/Spear cleanly with Point(K -> Twin -> Bullet!) just like DotVal!
            if (a.Stamina >= 10 && d < 660 && (d >= 340 || a.Length == 10))
                return Fire(a, Key.K, a.Ammo > 0);
            if ((a.Length == 3 && d < 820) || d < 350)
                return Fire(a, Key.J, a.Ammo > 0);
        }
        if (a.Mode == Motion.Recoil && a.Age >= a.Length - 1 && a.Length == 16 && d < 760 && a.Stamina >= 8)
            return Key.Guard;

        bool enemyHiddenRien = b.Attacking && b.R.Index < 0;
        int enemyWind = enemyHiddenRien ? (b.RouteKey == Key.J ? 10 : b.RouteKey == Key.K ? 10 : 13) : (b.Attacking ? b.Move.Wind : 0);
        int enemyTravel = enemyHiddenRien ? 75 + (b.R.Dir > 0 ? (b.RouteKey == Key.K ? 445 : b.RouteKey == Key.L ? 265 : 155) : 0)
            : (b.Attacking ? b.Move.Travel + (b.Lunging ? 370 : 0) : 0);
        int enemyReach = enemyHiddenRien ? 320 : (b.Attacking ? b.Move.Reach : 0);
        int threatRange = Math.Max(enemyReach, 220) + Math.Max(0, enemyTravel * Math.Max(0, enemyWind - oppAge) / Math.Max(1, enemyWind - enemyWind / 2));
        bool threat = b.Attacking && !b.Spent && !b.Transforming && oppAge < enemyWind + b.Move.Active + 2;
        int threatWind = enemyWind - oppAge;
        bool safeRecover = b.Attacking && (!b.Confirm && (b.Spent || oppAge >= enemyWind + b.Move.Active)) && oppAge + 3 < b.Length;
        bool safeState = safeRecover || ((b.Mode == Motion.Recoil || b.Stunned || b.Mode == Motion.Block) && oppAge < b.Length - 2 && b.Mode != Motion.Escape && !b.Staggered);
        bool danger = threat && d < threatRange + 115 && h < 205;

        if (a.Attacking)
        {
            if (!a.Spent && !a.Confirm && a.CancelCost >= 25 && a.Stamina >= 42 && a.DodgeLock == 0 &&
                threat && threatWind <= 2 && d < threatRange + 80 && h < 160 &&
                a.Age + Math.Max(0, threatWind) < a.Move.Wind - 2 && b.IsSuper)
                return EdgeSafe(front | Key.Dodge, a.Previous);
            return Key.None;
        }

        if (a.Mode == Motion.Dash && (a.Age < 2 || (m.Frame < _retreatDashUntil && a.Hp > b.Hp)))
            return Key.None;

        if (!a.Free && !a.EarlyCounter && a.Mode != Motion.Dash)
            return Key.None;

        bool evasion = a.DodgeLock == 0 && (grounded || (a.Airborne && !a.AirDodgeUsed)) && a.Stamina >= (a.EyeHot ? 20 : 15);

        if (grounded && b.IsSuper && b.Spent && b.R.Tier < 2 && !b.ScytheGuard &&
            a.Charged && a.Stamina >= 20 && b.Length - oppAge >= 22 && d < 690 + bonus && h < 170)
            return Fire(a, back | Key.J, a.Ammo > 1);
        if (b.IsSuper && !b.Spent && d < 980 && h < 210)
        {
            if (evasion && threatWind <= 2 && a.Mode != Motion.Guard && a.Stamina >= 28)
                return EdgeSafe(front | Key.Dodge, a.Previous);
            if (!a.Airborne && a.Stamina >= 8)
                return Key.Guard;
        }

        if (a.Airborne)
        {
            if (h > 240 && Math.Abs(ProjectY(a, 8, m.Platforms) - ProjectY(b, Math.Max(0, oppAge - b.Age) + 8, m.Platforms)) > 220)
                return d > 280 ? front : Key.None;
            if (evasion && threat && threatWind < 3 && d < threatRange + 65 && h < 160)
                return EdgeSafe(front | Key.Dodge, a.Previous);
            if (a.RabbitTime > 1 && d < 570 + bonus && h < 160) return Fire(a, Key.J, false);
            if (d < 350 + bonus && h < 185) return Fire(a, Key.J, a.Ammo > 3 && b.Attacking);
            if (d < 565 + bonus && h < 150 && a.Stamina >= 10) return Fire(a, Key.K, a.Ammo > 0);
            if (d < 710 + bonus && h < 205 && a.Stamina >= 15) return Fire(a, Key.L, false);
            return front;
        }
        if (m.Platforms)
        {
            if (a.OnPlatform && estY < 120 && Math.Abs(a.X - b.X) > 160 && !b.Airborne)
            {
                if (_perchUntil == 0) _perchUntil = m.Frame + 5;
                if (d > 600 && m.Frame < _perchUntil) return front;
                return EdgeSafe(Key.Down, a.Previous);
            }
            if (!a.OnPlatform) _perchUntil = 0;
            if (b.OnPlatform && !a.OnPlatform && h > 180)
            {
                if (d < 700 && Fight.AbovePlatform(a.X) && a.Stamina >= 10)
                    return EdgeSafe(front | Key.Jump, a.Previous);
                return front;
            }
        }
        if (h > 250 && b.Airborne && !b.Stunned && Math.Abs(a.Y - ProjectY(b, Math.Max(0, oppAge - b.Age) + 9, m.Platforms)) > 190)
            return d > 380 ? front : d < 310 && wall > 260 ? away : Key.None;

        if (m.Frame <= _baitUntil && a.Free && d < 920 && a.Stamina >= 8 && m.Frame - _parryTick > 7)
            return Key.Guard;
        if (a.Riposte > 1 && h < 175 && d < 925 && !b.IsSuper)
        {
            if (a.Charged && a.Stamina >= 20 && !b.Staggered && m.Frame - _parryTick < 38 && d < 960)
                return Fire(a, back | Key.J, a.Ammo > 1);
            if (a.RabbitTime > 1 && d < 900) return Fire(a, Key.J, a.Ammo >= 3);
            if (_clashCount >= 2 && evasion && a.Stamina >= 38 && d <= 520 && !b.IsSuper)
                return EdgeSafe(front | Key.Dodge, a.Previous);
            if (_clashCount >= 1 && a.ParryLock == 0 && _clashLength >= 8 && m.Frame - _clashFrame < 40 &&
                d < 855 && a.Mode != Motion.Guard && a.Stamina >= 8 && !b.Stunned && _guardSense < 38)
            {
                _baitUntil = m.Frame + 7;
                return Key.Guard;
            }
            if (a.Stamina >= 10 && d > 365) return Fire(a, Key.K, a.Ammo > 0);
            if (d < 735) return Fire(a, Key.J, a.Ammo > 0);
            if (a.Stamina >= 15) return Fire(a, Key.L, a.Ammo >= 4);
        }
        if (m.Frame - _lastBlockFrame < 26 && _lastBlockFrame > 0 && !b.IsSuper && h < 160 && a.Free && d < 690 && a.Stamina >= 10)
            return Fire(a, Key.K, a.Ammo > 0);

        if (danger && threatWind <= 3)
        {
            if (a.Mode == Motion.Guard || (a.ParryLock == 0 && a.Stamina >= 8)) return Key.Guard;
            if (evasion && a.Stamina >= 24 && (a.ParryLock > 0 || a.Stamina >= 55)) return EdgeSafe(front | Key.Dodge, a.Previous);
            if (a.Mode != Motion.Dash) return Key.Guard;
        }
        if (danger && threatWind > 3 && threatWind < 9)
        {
            if (a.ParryLock == 0 && threatWind <= 6 && a.Stamina >= 8) return Key.Guard;
            if (evasion && threatWind < 6 && a.ParryLock > 0 && a.Stamina > 35) return EdgeSafe(front | Key.Dodge, a.Previous);
            if (wall > 180 && d > 390 && !safeState) return away;
        }

        int remain = Math.Max(0, b.Length - oppAge);
        if (a.Charged && a.Stamina >= 20 && h < 120 && !b.Staggered &&
            ((d < 665 + bonus && bonus > 0 && (m.Frame - _parryTick < 30 || (b.Mode == Motion.Recoil && remain >= 12))) ||
             (d < 540 && safeState && remain >= 18 && b.Mode != Motion.Guard) ||
             (d < 420 && b.Stamina < 8 && !threat) ||
             (d < 500 && a.Hp < 420 && b.Mode != Motion.Guard && !threat)))
            return Fire(a, back | Key.J, a.Ammo > 1);

        if (a.RabbitTime > 1 && d < 575 + bonus && h < 165 && (a.Riposte > 0 || safeState))
            return Fire(a, Key.J, a.Ammo > 2);

        if (b.Protected && b.Protection > effLag + 3)
            return d > 520 ? front : wall > 350 ? away : Key.None;

        bool winning = a.Hp > b.Hp + 15;
        int towardVel = -side * vel;
        int expected = Math.Max(Fight.Gap, d - towardVel * 8);
        if (d > 1140 && a.Ammo <= 1 && !b.Staggered && a.Free && !a.SpecialUsed &&
            (vel * side >= 0 || d > 1540 || a.ResupplyTicks >= 13) && !threat)
            return Key.Special | (winning && wall > 240 ? away : Key.None);
        if (a.ResupplyTicks > 0 && a.Free && d > 870 && !danger && !a.SpecialUsed)
            return Key.Special | (wall > 240 ? away : Key.None);
        if (a.Free && a.SpecialUsed && a.Ammo == 0 && d > 850)
            return Key.None;

        if (m.Frame >= 24 && m.Frame <= 56 && d < 900 && !a.Airborne && a.Free && m.OpponentFrame < 50)
        {
            if (a.ParryLock == 0 && a.Stamina >= 8) return Key.Guard;
            if (evasion && a.Stamina >= 30 && m.Frame >= 34) return EdgeSafe(front | Key.Dodge, a.Previous);
        }

        bool defensive = _guardSense >= 38 || _dodgeSense >= 2;
        bool preserve = (a.Hp - b.Hp >= 120) && (defensive || m.Remaining < 300 || (a.Hp - b.Hp > 140 && m.Remaining < 900) || (a.Hp < 450 && a.Hp - b.Hp > 60));
        if (preserve && !safeState && bonus == 0 && !b.Staggered)
        {
            if (wall < 460)
            {
                if (d < 680 && evasion) return EdgeSafe(front | Key.Dodge, a.Previous);
                if (d > 850) return a.Ammo < 5 && a.Free && !a.SpecialUsed ? Key.Special : Key.None;
                if (a.ParryLock == 0 && a.Stamina >= 8 && d < 700) return Key.Guard;
            }
            if (wall > 630 && d < 1150 && a.Stamina >= 36 && a.Free)
            {
                _retreatDashUntil = m.Frame + 13;
                return (a.Previous & away) != 0 ? Key.None : away;
            }
            if (wall > 300 && d < 1150) return away;
            if (d > 850) return a.Ammo < 5 && a.Free && !a.SpecialUsed ? Key.Special : Key.None;
        }

        if (a.Stamina < 23 && bonus == 0 && !safeState && d > 370 && d < 1050 && !b.Staggered)
        {
            if (a.Mode == Motion.Guard && danger) return Key.Guard;
            if (wall > 210) return away;
            if (a.Stamina >= 8 && d < 540 && a.ParryLock == 0) return Key.Guard;
        }

        if (b.Mode == Motion.Evade && oppAge < 21 && h < 190)
        {
            if (oppAge < 10) return d > 420 ? front : Key.None;
            if ((b.Direction == b.Face || b.Crossed) && a.ParryLock == 0 && a.Stamina >= 10 && d < 660)
            {
                _baitUntil = m.Frame + 4;
                return Key.Guard;
            }
        }
        if (_dodgeSense >= 2 && !safeState && !threat && !b.Stunned && b.DodgeLock <= effLag + 4 &&
            h < 180 && d > 420 && d < 880 && a.Riposte == 0 && a.Stamina >= 12 && _guardSense < 38)
        {
            if (m.Frame < _dodgeProbeUntil) return d > 655 ? Key.None : Key.Guard;
            if (m.Frame >= _nextDodgeProbe)
            {
                if (d > 680) return towardVel > 10 ? Key.None : front;
                _dodgeProbeUntil = m.Frame + 11;
                _nextDodgeProbe = m.Frame + 32;
                return Key.Guard;
            }
        }
        if (b.Mode == Motion.Guard && h < 165)
        {
            if (d <= 430 && evasion && a.Stamina >= 44 && m.Frame % 29 < 4)
                return EdgeSafe(front | Key.Dodge, a.Previous);
            if (d > 380) return front;
            int phase = 24 - b.ParryLock + effLag;
            int wind = a.Ammo > 0 ? 4 : 6;
            int impact = (phase + wind + 1) % 25;
            bool safePoke = (_guardSense >= 18 && impact > 6 && impact < 24) || b.Age >= 28 || b.Stamina < 8;
            if (!safePoke && b.Stamina >= 8) return Key.None;
            return Fire(a, Key.J, a.Ammo >= 3);
        }

        if (!safeState && h < 185 && a.Mode != Motion.Dash && !b.IsSuper && !b.Stunned &&
            d < 785 && d > 360 && a.Stamina >= 12 && (towardVel > 4 || b.Free || b.Attacking))
        {
            if (a.ParryLock == 0 && (d < 640 || (towardVel > 12 && d < 800)) && a.Mode != Motion.Guard)
                return Key.Guard;
            if (a.Mode == Motion.Guard && a.Age < 8 && !safeState) return Key.Guard;
            if (evasion && a.Stamina >= 45 && d < 515 && a.ParryLock > 0 && !safeState)
                return EdgeSafe(front | Key.Dodge, a.Previous);
        }
        if (_retreatSense >= 18 && towardVel < -4 && b.Mode == Motion.Walk && h < 170 && !threat && !safeState)
        {
            if (d > 530) return front;
            if (d > 385 && a.Stamina >= 15) return Fire(a, Key.L, a.Ammo > 0);
            if (d > 275 && a.Stamina >= 10) return Fire(a, Key.K, a.Ammo > 0);
        }
        if (h < 150 && d < 465 && !safeState && a.Stamina >= 10 && a.Ammo > 0)
            return Fire(a, Key.K, true);

        if (h < 160 && d < 360 + bonus && (safeState || !b.Attacking || threatWind > 6))
            return Fire(a, Key.J, a.Ammo > 0);
        if (h < 155 && a.Stamina >= 10 && (d < 630 + bonus || (towardVel > 5 && expected < 620 && d < 935)))
            return Fire(a, Key.K, a.Ammo > 0);
        if (h < 205 && a.Stamina >= 15 && (d < 690 + bonus || (d < 870 && towardVel > 15 && expected < 645)))
            return Fire(a, Key.L, false);
        if (d < 380 && h < 170)
            return Fire(a, Key.J, a.Ammo > 0 && a.Stamina < 12);

        if (d > 1050 && d < 1600 && towardVel > 14 && a.Free && !b.Staggered && a.Stamina >= 30 && !preserve)
            return a.Ammo <= 2 && !a.SpecialUsed ? Key.Special : Key.None;

        if (d > 350) return front;
        return Key.Guard;
    }
}
}
