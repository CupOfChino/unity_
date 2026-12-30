#define DUL9
// Public training opponent from the third Boss tournament. Based on CatBossRien.
using System;

namespace Duel.Core.Training
{

public sealed class CatTrainerRien : IDuelStrategy
{
    readonly int[] _remHistory = new int[16];
    int _lastFrame = -1;
    int _lastObs = -1;
    int _lastSeenRemaining = int.MaxValue;
    int _lastJump = -100;
    int _guardWait, _guardBias, _retreatBias, _dashPhase, _firstContact;
    int _seenEvades, _forwardEvades, _backEvades, _seenJumps;
    Motion _seenMode;
    Key _seenKeys, _held;
    bool _enemyIntro;

    Role _cutInRole = Role.Rien;
    bool _cutInSideNeg;
    bool _cutInBloom;
    int _cutInAge = 9999;
    int _oppDodgeFrame = -100;
    int _vergParryTick = -100;
    int _vergSingleDodgeTick = -300;
    int _staleDamageTick;
    int _lastTotalHp = 6000;

    static int Abs(int v) => Math.Abs(v);
    static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    Key Emit(Key k) { _held = k; return k; }

    void ResetIfNewMatch(in StrategyFrame m)
    {
        if (m.Frame != 0 && m.Frame > _lastFrame) return;
        Array.Clear(_remHistory, 0, _remHistory.Length);
        _lastObs = -1;
        _lastSeenRemaining = int.MaxValue;
        _lastJump = -100;
        _guardWait = _guardBias = _retreatBias = _dashPhase = _firstContact = 0;
        _seenEvades = _forwardEvades = _backEvades = _seenJumps = 0;
        _seenMode = Motion.Idle;
        _seenKeys = _held = Key.None;
        _enemyIntro = false;
        _cutInRole = Role.Rien;
        _cutInSideNeg = false;
        _cutInBloom = false;
        _cutInAge = 9999;
        _oppDodgeFrame = -100;
        _vergParryTick = -100;
        _vergSingleDodgeTick = -300;
        _staleDamageTick = 0;
        _lastTotalHp = 6000;
    }

    static int Cost(Key k) => k == Key.J ? 5 : k == Key.K ? 10 : 15;

    static int Missing(in Fighter a, Key k)
    {
        int shift = k == Key.J ? 0 : k == Key.K ? 3 : 6;
        int v = (a.R.Mask >> shift) & 7;
        return 3 - ((v & 1) + ((v >> 1) & 1) + ((v >> 2) & 1));
    }

    static Key Farm(in Fighter a)
    {
        Key best = Key.J;
        int score = -999;
        foreach (Key k in new[] { Key.J, Key.K, Key.L })
        {
            if (a.Stamina < Cost(k) && k != Key.J) continue;
            int v = (a.R.Mask >> (k == Key.J ? 0 : k == Key.K ? 3 : 6)) & 7;
            int s = ((v & 1) == 0 ? 55 : 0) + ((v & 2) == 0 ? 30 : 0) + ((v & 4) == 0 ? 15 : 0) - Cost(k);
            if (s > score) { best = k; score = s; }
        }
        return best;
    }

    static Key Link(in Fighter a)
    {
        Key order = a.R.OrderKey;
        if (order == a.RouteKey || a.Stamina >= Cost(order) + 6) return order;
        return a.RouteKey;
    }

    Key Tap(Key k, Key dir = Key.None)
    {
        if ((_held & k) != 0) return dir;
        return dir | k;
    }

    public Key Next(StrategyFrame m)
    {
        ResetIfNewMatch(m);
        _lastFrame = m.Frame;

        var a = m.Self;
        var b = m.Opponent;
        if (m.Over || m.Knockout) return Emit(Key.None);

        _remHistory[m.Frame & 15] = m.Remaining;
        int delay = Clamp(_remHistory[m.OpponentFrame & 15] - m.Remaining, 0, 12);

        if (m.Unmask > 0) return Emit(Key.None);
        if (m.Intro > 0)
        {
            _enemyIntro = m.IntroSide < 0;
            _cutInRole = b.Role;
            _cutInSideNeg = m.IntroSide < 0;
            _cutInBloom = b.BloodBloom;
            _cutInAge = 0;
            return Emit(Key.None);
        }
        if (m.Stop == 0 && _cutInAge < 9999) _cutInAge++;

        int totalHp = a.Hp + b.Hp + b.Shield;
        if (totalHp != _lastTotalHp) { _lastTotalHp = totalHp; _staleDamageTick = 0; }
        else if (m.Stop == 0) _staleDamageTick++;

        if (m.OpponentFrame != _lastObs)
        {
            if (b.Mode == Motion.Evade && _seenMode != Motion.Evade)
            {
                _seenEvades++;
                _oppDodgeFrame = m.Frame;
                if (b.Direction == b.Face) _forwardEvades++;
                else if (!b.Crossed) _backEvades++;
            }
            if ((b.Previous & Key.Jump) != 0 && (_seenKeys & Key.Jump) == 0) _seenJumps++;
            int seenRem = _remHistory[m.OpponentFrame & 15];
            if (b.IsRien || seenRem != _lastSeenRemaining)
            {
                _guardBias = Clamp(_guardBias + (b.Mode == Motion.Guard ? 2 : -1), 0, 80);
                _retreatBias = Clamp(_retreatBias + (b.Mode == Motion.Walk && b.Direction != b.Face ? 2 : -1), 0, 80);
                _lastSeenRemaining = seenRem;
            }
            _seenMode = b.Mode;
            _seenKeys = b.Previous;
            _lastObs = m.OpponentFrame;
        }

        bool isDUL9 = false;
#if DUL9
        isDUL9 = true;
#endif

        bool mirror = b.IsRien;
        bool dodgeAdapt = mirror ? (_forwardEvades >= 2 || (_forwardEvades > 0 && b.Mode == Motion.Evade)) : _seenEvades > 0;
        bool jumpAdapt = !mirror || _seenJumps >= 3;
        bool retreatAdapt = mirror ? (_retreatBias >= 20 || _backEvades > 0) : _retreatBias >= 42;
        bool geomAdapt = !mirror || dodgeAdapt || jumpAdapt || retreatAdapt || a.EarlyCounter;
        bool guardAdapt = mirror && _guardBias >= 50;

        int side = b.X >= a.X ? 1 : -1;
        int x = b.X, y = b.Y, t = delay;
        if (b.Mode == Motion.Walk && !b.Supplying)
        {
            int spd = b.Airborne ? 25 : b.Direction != b.Face ? Fight.BackSpeed : b.Running ? Fight.RunSpeed : Fight.WalkSpeed;
            x += b.Direction * spd * (100 + b.Speed) / 100 * t;
        }
        else if (b.Mode == Motion.Dash)
            x += b.Direction * Fight.DashSpeed * (100 + b.Speed) / 100 * Math.Min(t, Math.Max(0, b.Length - b.Age));
        else if (geomAdapt && b.Mode == Motion.Evade && !b.Crossed)
        {
            int evadeTravel = Math.Max(0, Math.Min(t, 11 - b.Age)) * (b.Direction == b.Face ? 62 : 38);
            x += b.Direction * evadeTravel;
            if (b.Direction == b.Face && (a.X - b.X) * b.Direction >= 0 &&
                (a.X - x) * b.Direction <= Fight.Gap && Abs(a.Y - b.Y) < Fight.BodyHeight)
                x = a.X + b.Direction * 248;
        }
        else if (b.Attacking && !b.Spent && !b.Chasing)
        {
            int w = b.Move.Wind;
            bool unknown = b.IsRien && b.R.Index < 0;
            if (unknown) w = b.RouteKey == Key.J ? 10 : b.RouteKey == Key.K ? 11 : 13;
            int travel = (unknown ? 75 : b.Move.Travel) + (b.Lunging ? 370 : 0);
            if (b.IsRien && !b.IsSuper && b.R.Dir > 0)
                travel += b.RouteKey == Key.K ? 445 : b.RouteKey == Key.L ? 265 : 155;
            int half = w / 2, denom = Math.Max(1, w - half);
            int moved = Clamp(b.Age - half, 0, denom);
            int end = Clamp(b.Age + t - half, 0, denom);
            x += b.Face * travel * (end - moved) / denom;
        }
        else if ((b.Stunned || b.Mode == Motion.Recoil || b.Mode == Motion.Block) && b.Drift.Moving)
        {
            var imp = b.Drift;
            for (int i = 0; i < t && imp.Moving; i++) x += imp.Next();
        }
        x = Clamp(x, Fight.Left, Fight.Right);

        if (b.Airborne)
        {
            y = Math.Max(0, b.Y + b.SpeedY * t - 5 * t * (t + 1) / 4);
            if (m.Platforms && b.Y >= Fight.PlatformHeight && Fight.AbovePlatform(x))
                y = Math.Max(Fight.PlatformHeight, y);
        }

        int raw = Abs(b.X - a.X);
        bool sideChanged = geomAdapt && (a.Free || a.EarlyCounter) && a.Face != side && raw < 1300;
        if (geomAdapt && (a.Free || a.EarlyCounter)) side = a.Face;
        else if (geomAdapt && b.Mode == Motion.Evade && !b.Crossed && (x - a.X) * side < 0) side = -side;

        Key front = side > 0 ? Key.Right : Key.Left;
        Key back = side > 0 ? Key.Left : Key.Right;
        int d = (x - a.X) * side;
        if (d < 0) d = sideChanged ? 248 : Fight.Gap;
        d = Math.Max(Fight.Gap, d);

        int strikeD = d;
        if ((!mirror || retreatAdapt) && b.Mode == Motion.Walk && b.Direction == side && !b.Supplying)
        {
            int roomSide = b.Direction > 0 ? Fight.Right - x : x - Fight.Left;
            strikeD += Math.Min(roomSide, 10 * (b.Running ? Fight.RunSpeed : b.Direction == b.Face ? Fight.WalkSpeed : Fight.BackSpeed));
        }

        int h = Abs(a.Y - y);
        bool closeHeight = h < 210;
        bool spareHeight = h < 300;
        int age = b.Age + delay;
        bool hidden = b.IsRien && b.Attacking && b.R.Index < 0;
        int ow = hidden ? (b.IsSuper ? 24 : b.RouteKey == Key.L ? 16 : 13) : (b.Attacking ? b.Move.Wind : 0);
        int oa = b.Attacking ? b.Move.Active : 0;
        bool recovering = b.Attacking && (b.Spent || age >= ow + oa);
        bool danger = b.Attacking && !b.Spent && !b.Transforming && age <= ow + oa + 1;
        bool threatening = danger && spareHeight && d <= Math.Max(hidden ? 500 : 420, b.Move.Reach + 110);
        bool open = b.Stunned || b.Mode == Motion.Recoil || b.Mode == Motion.Block || recovering;
        int attackReady = b.Attacking ? (hidden ? Math.Max(0, Math.Min(4, ow - age)) : Math.Max(0, ow - age)) : 0;
        int dodgeLeft = Math.Max(0, b.DodgeLock - delay);
        bool bDodgeLocked = dodgeLeft >= 4 || (m.Frame - _oppDodgeFrame <= 16);
        bool dodgeThreat = dodgeAdapt && d < 820 && spareHeight &&
            ((b.Mode == Motion.Evade && age < 24) || sideChanged || (dodgeLeft == 0 && !b.Stunned && !b.Protected));

        int yFuture = y;
        if (b.Airborne)
        {
            int ft = t + 10;
            yFuture = Math.Max(0, b.Y + b.SpeedY * ft - 5 * ft * (ft + 1) / 4);
            if (m.Platforms && b.Y >= Fight.PlatformHeight && Fight.AbovePlatform(x))
                yFuture = Math.Max(Fight.PlatformHeight, yFuture);
        }
        int myFuture = a.Airborne ? Math.Max(0, a.Y + a.SpeedY * 10 - 137) : a.Y;
        if (a.Airborne && m.Platforms && a.Y >= Fight.PlatformHeight && Fight.AbovePlatform(a.X))
            myFuture = Math.Max(Fight.PlatformHeight, myFuture);
        int vertical = yFuture - myFuture;
        int wall = side > 0 ? a.X - Fight.Left : Fight.Right - a.X;

        bool newEnemyIntro = _enemyIntro;
        _enemyIntro = false;

        if (a.IsSuper) return Emit(Key.None);
        if (a.CanEscape(b) && !a.EscapeQueued && (a.Hp < 2400 || (b.Role == Role.Val && b.ManualStep >= 3))) return Emit(Tap(Key.Guard));

        if (a.Attacking)
        {
            if (a.Confirm && !a.Move.Ender && a.Age <= a.LinkEnd)
            {
                if ((a.Buffer & Key.Attacks) != 0) return Emit(Key.None);
                return Emit(Tap(Link(a), a.Face > 0 ? Key.Right : Key.Left));
            }
            if (m.Stop > 0) return Emit(Key.None);
            if (!a.Spent && a.Age <= a.Move.Wind / 2 && !a.Chasing)
            {
                if (dodgeAdapt && b.Mode == Motion.Evade && age < 14 && a.CancelCost > 0 &&
                    a.Stamina >= a.CancelCost + 12 && a.DodgeLock == 0 && (_held & Key.Dodge) == 0)
                    return Emit(front | Key.Dodge);
                if (jumpAdapt && !a.Airborne && b.Airborne && vertical > 170 && vertical < 440 && d < 740 && m.Frame - _lastJump > 25)
                { _lastJump = m.Frame; return Emit(Key.Jump | front); }
                bool skipVergSlide = b.Role == Role.Verg && !open && !b.Supplying && d <= 470 && b.Mode == Motion.Guard;
                if (!skipVergSlide && a.R.Index >= 3 && a.R.Dir == 0 && d > Math.Max(275, a.Move.Reach))
                    return Emit(a.Face > 0 ? Key.Right : Key.Left);
                if (!skipVergSlide && a.R.Dir > 0)
                    return Emit(a.Face > 0 ? Key.Right : Key.Left);
            }
            if (a.Age >= a.Length - 5 && threatening && !a.Airborne) return Emit(Key.Guard);
            return Emit(Key.None);
        }

        if (m.Stop > 0) return Emit(Key.None);
        if (a.Stunned || a.Mode == Motion.Escape || a.Mode == Motion.Block || a.Mode == Motion.Recoil)
        {
            if (b.Role == Role.Val && a.Mode == Motion.Block && a.Length == 3 && a.Age >= a.Length - 2 && a.Riposte > 0 && !b.IsSuper && closeHeight)
            {
                if (a.Charged && !b.Staggered && !b.Protected && d < 880) return Emit(Tap(Key.Finale));
                if (a.Stamina >= 10 && d > 320) return Emit(Tap(Key.K, front));
            }
            if (a.Age >= a.Length - 5 && !a.Airborne) return Emit(Key.Guard);
            return Emit(Key.None);
        }
        if (a.JumpStart > 0) return Emit(front);
        if (!a.Free) _dashPhase = 0;
        if (a.Free && a.LandLag > 0) return Emit(Key.None);
        if (!a.Free && !a.EarlyCounter && !(a.Mode == Motion.Dash && a.Age >= 3)) return Emit(Key.None);

        // Cut-in counterplay: Evade DUL9 Val Execution (frames 14..18) so Val whiffs!
        if (isDUL9 && _cutInRole == Role.Val && _cutInSideNeg && _cutInAge >= 12 && _cutInAge <= 20 && d <= 880 && closeHeight && !a.Airborne)
        {
            if (_cutInAge >= 14 && _cutInAge <= 18 && a.DodgeLock == 0 && a.Stamina >= 15 && (_held & Key.Dodge) == 0)
                return Emit(front | Key.Dodge);
            if (_cutInAge < 14 && d < 800) return Emit(back);
        }
        if ((newEnemyIntro || b.IsSuper) && b.IsRien && !a.Airborne && a.Free && a.Stamina >= 8)
            return Emit(Key.Guard);
        if (newEnemyIntro && !a.Airborne && a.Free && d < 900 && a.Stamina >= 8)
            return Emit(Key.Guard);

        // Furioso at verified safe / open / dodge-locked / punish / desperate windows!
        if (a.Charged && closeHeight && !a.Airborne && !a.Protected && !b.Protected && !b.IsSuper &&
            !(b.Mode == Motion.Guard && a.Hp > b.Hp - 150))
        {
            bool clearShot = open || a.Riposte > 0 || b.Supplying || bDodgeLocked ||
                             (b.Mode == Motion.Dash && d < 780) ||
                             (b.Attacking && !b.Spent && d < 720) ||
                             (b.Mode != Motion.Guard && d > 850) ||
                             (b.Role != Role.Verg && !danger && d > 440 && d < 820 && b.Mode != Motion.Guard) ||
                             (a.R.Open && a.Hp <= a.MaxHp * 24 / 100 && b.Mode != Motion.Guard && d < 780);
            if (clearShot && d < 920)
                return Emit(Tap(Key.Finale));
        }

        // Fast 30f Supply: unlock missing weapons safely after big knockback or far spacing!
        if (a.Free && !a.Airborne && a.CanResupply && !a.SpecialUsed && !danger && !b.Staggered && !b.Supplying)
        {
            bool wantSupply = (a.ResupplyTicks > 0 && d > 820) ||
                              (a.R.Count < 8 && d > 1180) ||
                              (a.R.Count >= 6 && d > 1420);
            if (wantSupply)
            {
                if ((_held & Key.Special) != 0 && a.ResupplyTicks == 0) return Emit(Key.None);
                return Emit(Key.Special);
            }
        }

        bool lead = a.Hp > b.Hp + 180;
        if (a.Free && a.OnPlatform && !b.OnPlatform && y < 130)
        {
            if (d < 800 || a.Charged) return Emit(Key.Down);
            return Emit(front);
        }
        if (!a.Airborne && !a.OnPlatform && b.OnPlatform && d < 1000 && m.Frame - _lastJump > 45)
        { _lastJump = m.Frame; return Emit(Key.Jump); }

        if (!a.Airborne && threatening && !open && a.Riposte == 0)
        {
            bool hard = b.IsSuper || b.Skill == Skill.Silence || b.Skill == Skill.BloodHeavy ||
                        b.Skill == Skill.Execute || b.Skill == Skill.Elephant || b.Move.Ender;
            if (isDUL9 && b.Role == Role.Val && b.IsSuper && a.DodgeLock == 0 && a.Stamina >= 15 && (_held & Key.Dodge) == 0)
                return Emit(front | Key.Dodge);
            if (a.Stamina >= 25 && a.DodgeLock == 0 && (hard || a.ParryLock > 0) &&
                attackReady <= 7 && (_held & Key.Dodge) == 0)
                return Emit(front | Key.Dodge);
            if (a.Stamina >= 8 && attackReady <= 7 && (a.Mode != Motion.Guard || a.Age < 18))
                return Emit(Key.Guard);
        }

        if (a.Airborne && h > 220) return Emit(d > 330 ? front : Key.None);
        if (b.Protected && b.Protection > 5) return Emit(d > 580 ? front : Key.None);

        if (a.Free && a.Riposte > 0 && closeHeight && d < 900)
        {
            if (a.Charged && !b.Protected && !b.Staggered && b.Mode != Motion.Guard) return Emit(Tap(Key.Finale));
            if (a.Stamina >= 10 && (d > 380 || a.R.OrderKey == Key.K))
                return Emit(Tap(Key.K, front));
            return Emit(Tap(Key.J, d > 260 ? front : Key.None));
        }

        // Hunt opponent Supply (Verg 60f Shield / Val 42f Ammo / Rien 30f)!
        if (b.Supplying && !a.Airborne && a.Free && !b.Protected)
        {
            if (strikeD <= 800 && a.Stamina >= 12) return Emit(Tap(Key.K, front));
            return Emit((_held & front) != 0 ? Key.None : front);
        }

        if (mirror && _firstContact < 14 && !retreatAdapt && !guardAdapt && a.Free && !a.Airborne &&
            closeHeight && d < 740 && a.Hp >= 2950 && b.Hp >= 2950 && !b.Stunned && !a.Charged && a.Stamina > 15)
        {
            _firstContact++;
            return Emit(Key.Guard);
        }

        if (a.Free && !a.Airborne && dodgeThreat && a.Stamina >= 8 && !b.Staggered && !b.Protected)
        {
            if ((b.Mode == Motion.Evade && age < 24) || sideChanged || _guardWait < 22)
            { _guardWait++; return Emit(Key.Guard); }
            _guardWait = 0;
            return Emit(Tap(Key.J, d > 290 ? front : Key.None));
        }
        _guardWait = 0;

        if ((retreatAdapt || _staleDamageTick > 160) && a.Free && !a.Airborne && d > (mirror && _backEvades > 0 ? 670 : 750) &&
            a.Stamina >= 30 && !danger && !b.Protected)
        {
            if (_dashPhase == 0) _dashPhase = 4;
            --_dashPhase;
            return Emit((_dashPhase & 1) != 0 ? Key.None : front);
        }

        // Anti-Guard Counterplay:
        // - Vs Val: Dodge behind Guard (d <= 440) -> EarlyCounter!
        // - Vs Verg holding Guard (< 470): use at most 1 Evade per 240f (never feeds dodgeBias>=2!), or Guard / Force-3 L without R.Dir>0!
        if (!a.Airborne && closeHeight && b.Mode == Motion.Guard && !b.IsSuper)
        {
            bool vergSafeSingleDodge = b.Role == Role.Verg && m.Frame - _vergSingleDodgeTick >= 240 && d <= 440;
            if (d <= 440 && a.DodgeLock == 0 && a.Stamina >= 30 && (_held & Key.Dodge) == 0 &&
                (b.Role == Role.Val || vergSafeSingleDodge || (guardAdapt && a.Hp > b.Hp + 5 && wall < 580)))
            {
                if (b.Role == Role.Verg) _vergSingleDodgeTick = m.Frame;
                return Emit(front | Key.Dodge);
            }

            if (b.Role == Role.Verg)
            {
                if (d <= 360 && b.ParryLock > delay + 6 && a.Stamina >= 15)
                    return Emit(Tap(Key.L, Key.None));
                if (d <= 470 && a.ParryLock == 0 && a.Stamina >= 16 && m.Frame - _vergParryTick > 22)
                {
                    _vergParryTick = m.Frame;
                    return Emit(Key.Guard);
                }
                if (d > 470 && d <= 580 && b.Direction == -side && a.ParryLock == 0 && a.Stamina >= 24 && m.Frame - _vergParryTick > 22)
                {
                    _vergParryTick = m.Frame;
                    return Emit(Key.Guard);
                }
                if (d <= 450) return Emit(Tap(Key.J, Key.None));
            }
        }

        if (guardAdapt && b.Mode == Motion.Guard && !a.Airborne && a.Hp > b.Hp + 5)
        {
            if (wall > 500) return Emit(d < 950 ? back : Key.None);
        }

        if (mirror && _backEvades > 0 && a.Free && !a.Airborne && !b.Stunned &&
            ((b.Mode == Motion.Evade && age < 15) || (dodgeLeft == 0 && b.Free && d > 435 && d < 800)))
            return Emit(front);

        if (a.Free && lead && m.Remaining < 900 && !b.Stunned && !a.Charged && d > 450 && _staleDamageTick < 140)
        {
            if (wall > 650 && d < 1250) return Emit(back);
            if (d > 950) return Emit(Key.None);
        }
        if (a.Free && a.Stamina < 17 && d > 460 && !b.Stunned)
        {
            if (wall > 520 && d < 900) return Emit(back);
            if (d > 860) return Emit(Key.None);
        }

        if (d > 1050 && a.Free && !a.Airborne && !a.Charged && a.Stamina >= 29 && !b.Staggered &&
            ((a.R.Count < 7 && (d > 1550 || b.Mode == Motion.Guard)) || (a.R.Count >= 7 && d > 1650 && a.EnergyCount == 0)))
            return Emit(Tap(Farm(a)));

        if (jumpAdapt && a.Free && !a.Airborne && b.Airborne && vertical > 235 && d < 750 && m.Frame - _lastJump > 35 && a.Stamina > 16)
        { _lastJump = m.Frame; return Emit(Key.Jump | front); }
        if (jumpAdapt && (vertical > 185 || vertical < -145) && vertical < 310 && vertical > -250 && strikeD <= 600 && a.Stamina >= 15)
            return Emit(Tap(Key.L, front));
        if (!closeHeight || (jumpAdapt && (vertical > 315 || vertical < -255)))
            return Emit(d > 310 ? front : Key.None);

        if (b.Mode == Motion.Guard && !a.Charged && d < 395 && a.Stamina < 65 && b.Role != Role.Verg)
            return Emit(Tap(Key.J, d > 300 ? front : Key.None));

        if (mirror && !dodgeAdapt && !guardAdapt && a.Free && !a.Airborne &&
            a.DodgeLock == 0 && a.Stamina >= 40 && d > 380 && d < 640 && b.Mode == Motion.Walk && b.Direction == -side &&
            (_held & Key.Dodge) == 0 && !b.Protected)
            return Emit(front | Key.Dodge);

        // Against Boss Val Quarters: step outside Frame 24..56 Guard or Dodge through it
        if (b.Role == Role.Val && m.Frame >= 24 && m.Frame <= 56 && d <= 470 &&
            a.DodgeLock == 0 && a.Stamina >= 28 && (_held & Key.Dodge) == 0 && !a.Airborne)
            return Emit(front | Key.Dodge);

        if (b.Role == Role.Verg && !open && strikeD >= 405 && strikeD <= 540 && b.Mode == Motion.Walk && b.Direction == -side &&
            a.ParryLock == 0 && a.Stamina >= 24 && m.Frame - _vergParryTick > 22)
        {
            _vergParryTick = m.Frame;
            return Emit(Key.Guard);
        }

        if (a.Stamina >= 10 && ((strikeD >= 405 && strikeD <= 750) || (strikeD <= 850 && b.Mode == Motion.Walk && b.Direction == -side) ||
            (strikeD <= 930 && b.Staggered)))
        {
            if (b.Role == Role.Verg && !open && strikeD <= 600 && a.Stamina >= 15 && a.R.OrderKey == Key.L)
                return Emit(Tap(Key.L, Key.None));
            return Emit(Tap(Key.K, (b.Role == Role.Verg && !open && d <= 460) ? Key.None : front));
        }

        if (strikeD < 420)
        {
            Key k = a.R.OrderKey;
            if (a.Stamina < Cost(k) + 3) k = Key.J;
            if (!open && a.Stamina >= 10 && d >= 250) k = Key.K;
            if (k == Key.L && a.Stamina < 25) k = Key.J;
            if (a.Stamina >= 10 && Missing(a, Key.K) > 0 && a.R.Count >= 6 && d > 285) k = Key.K;
            Key dir = (b.Role == Role.Verg && d <= 440)
                ? Key.None
                : ((k == Key.K || k == Key.L) ? front : (d > 300 ? front : Key.None));
            return Emit(Tap(k, dir));
        }

        if (a.Free && d > 1100 && a.Stamina > 45 && b.Staggered && a.TapTime > 0 && (_held & front) == 0)
            return Emit(front);
        return Emit(front);
    }
}
}
