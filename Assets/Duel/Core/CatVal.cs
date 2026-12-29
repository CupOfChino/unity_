using System;

namespace Duel.Core
{
    /// <summary>
    /// Valencina combat strategy: frame-exact parry/cross-up defense, whiff and stagger
    /// punishes, Palermo ammo optimization, and escape-aware route selection.
    /// </summary>
    public sealed class CatVal : IDuelStrategy
    {
        int dashTicks, waitUntil, mixup;
        Key dashDir;
        uint rng;

        public CatVal() : this(0x5A17C0DEu) { }

        public CatVal(uint seed)
        {
            rng = seed;
        }

        int Roll(int n)
        {
            rng = unchecked(rng * 1664525u + 1013904223u);
            return (int)((rng >> 8) % (uint)n);
        }

        public Key Next(StrategyFrame m)
        {
            if (m.Over || m.Knockout)
            {
                dashTicks = 0;
                waitUntil = 0;
                return Key.None;
            }

            Fighter a = m.Self;
            Fighter b = m.Opponent;

            // Keep inputs released during cut-ins so frame 0 after intro registers a fresh press.
            if (m.Intro > 0)
            {
                dashTicks = 0;
                waitUntil = 0;
                return Key.None;
            }

            // Escape multi-hit combos once opponent commits to the chase, unless saving for Execution.
            if (a.CanEscape(b))
            {
                bool saveForSuper = a.EnergyUnits >= 24000 && a.Hp > 700 && a.Load + 25 < a.LoadLimit;
                bool urgent = a.Hp <= 550 || a.Load + 28 >= a.LoadLimit;
                if ((urgent || !saveForSuper) &&
                    ((b.Chasing && !b.Spent) || (b.Confirm && !b.Move.Ender && b.Age >= b.Move.Wind + 3)))
                    return Key.Guard;
            }

            // Route continuation during hit-stop or confirm window.
            if (a.Attacking && a.Confirm && !a.Move.Ender && b.CanBeChained)
            {
                dashTicks = 0;
                Key link = ChooseComboLink(m);
                if (link != Key.None)
                {
                    if (m.Stop > 0)
                        return m.Stop == 3 ? link : Key.None;
                    if (Fight.QueuedLink(a, b) == Skill.None && (a.Buffer & Key.Attacks) == 0)
                        return (a.Previous & link) == 0 ? link : Key.None;
                }
                return Key.None;
            }

            // Defensive dodge-cancel if opponent will strike before our wind-up becomes active.
            if (a.Attacking && !a.Spent && !a.Chasing && a.Age < a.Move.Wind &&
                a.DodgeLock == 0 && (!a.Airborne || !a.AirDodgeUsed) &&
                ThreatensHit(m, out _, out int threatMinWait, out _))
            {
                int ourRem = a.Move.Wind - a.Age;
                int cCost = a.CancelCost;
                if (cCost > 0 && a.Stamina >= cCost && threatMinWait <= 3 && threatMinWait < ourRem)
                {
                    Key frontD = a.X < b.X ? Key.Right : Key.Left;
                    Key backD = a.X < b.X ? Key.Left : Key.Right;
                    return (CanPassBehind(a, b) ? frontD : backD) | Key.Dodge;
                }
            }

            if (m.Stop > 0) return Key.None;

            int d = Math.Abs(a.X - b.X);
            Key front = a.X < b.X ? Key.Right : Key.Left;
            Key back = a.X < b.X ? Key.Left : Key.Right;

            if (dashTicks > 0)
            {
                dashTicks--;
                return dashTicks == 1 ? Key.None : dashDir;
            }

            // Airborne handling: air-dodge threats or land an air-legal strike.
            if (a.Airborne)
            {
                if (a.Free && !a.AirDodgeUsed && a.DodgeLock == 0 && a.Stamina >= (a.EyeHot ? 20 : 15) &&
                    ThreatensHit(m, out _, out int airMinWait, out _) && airMinWait <= 3)
                {
                    return (CanPassBehind(a, b) ? front : back) | Key.Dodge;
                }
                if (a.EarlyCounter && a.RabbitTime > 1 && d <= 589 && HeightReachable(m, 6, 315) &&
                    !CanOppParrySoon(b, a.Ammo > 0 ? 4 : 6))
                {
                    return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
                }
                if ((a.Free || (a.Mode == Motion.Dash && a.Age >= 3)) && !b.Invincible && Math.Abs(a.Y - b.Y) < 180)
                {
                    if (a.Stamina >= 10 && d <= 590 && HeightReachable(m, a.Ammo > 0 ? 8 : 11, 192))
                        return FreshAttack(a, Key.K | (a.Ammo > 0 ? Key.Special : Key.None));
                    if (d <= 380 && HeightReachable(m, 6, 257))
                        return FreshAttack(a, Key.J);
                }
                return d > 280 ? front : Key.None;
            }

            if (a.JumpStart > 0) return d > 280 ? front : Key.None;
            if (a.LandLag > 0 && a.Free) return Key.None;

            // Grounded Rabbit counter out of Perfect Dodge or Cross-up.
            if (a.EarlyCounter && a.RabbitTime > 1 && !b.Invincible &&
                d <= 589 + (a.Riposte > 1 ? 370 : 0) - 10 &&
                HeightReachable(m, 6, 315) &&
                !CanOppParrySoon(b, a.Ammo > 0 ? 4 : 6))
            {
                return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
            }

            bool canAct = a.Free || (a.Mode == Motion.Dash && a.Age >= 3);
            if (!canAct)
            {
                waitUntil = 0;
                return Key.None;
            }

            // Priority defense: Perfect Parry -> Eye Cross-up/Evade -> Normal Guard.
            if (ThreatensHit(m, out int normalWait, out int minWait, out bool bCanBoost))
            {
                if (a.Free && a.ParryLock == 0)
                {
                    if (a.Mode == Motion.Guard)
                    {
                        if (a.Perfect && a.Age < 5) return Key.Guard;
                    }
                    else
                    {
                        bool trigger = bCanBoost ? (minWait <= 1 || normalWait <= 4) : (normalWait <= 2);
                        if (trigger)
                        {
                            if ((a.Previous & Key.Guard) != 0) return Key.None;
                            return Key.Guard;
                        }
                    }
                }

                if (a.Free && a.Mode == Motion.Guard && a.Stamina >= 8 && normalWait <= 2)
                    return Key.Guard;

                int evadeCost = a.EyeHot ? 20 : 15;
                if (a.Free && a.DodgeLock == 0 && a.Stamina >= evadeCost && minWait <= 3)
                {
                    if ((a.Previous & Key.Dodge) != 0) return Key.None;
                    return (CanPassBehind(a, b) ? front : back) | Key.Dodge;
                }

                if (a.Free && a.Stamina >= 8 && normalWait <= 2)
                    return Key.Guard;

                if (minWait >= 8 && !b.Move.LightArmor && d <= 375 && a.ParryLock > 0 && HeightReachable(m, 6, 257))
                    return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
                if (a.Mode == Motion.Guard) return Key.None;
                return d > 420 ? front : Key.None;
            }

            if (a.Mode == Motion.Guard) return Key.None;

            int riposteBonus = a.Riposte > 1 ? 370 : 0;

            // Platform control: reload on platform if safe, otherwise drop down to engage.
            if (a.OnPlatform && !b.OnPlatform && !b.Airborne)
            {
                if (a.CanResupply && a.Ammo <= 2 && !a.SpecialUsed)
                    return Key.Special | back;
                if (a.ResupplyTicks > 0 && a.NeedsAmmo)
                    return a.SpecialUsed ? Key.None : (Key.Special | back);
                if (d < 1100 && !b.Attacking)
                    return (a.Previous & Key.Down) == 0 ? Key.Down : Key.None;
            }

            // Palermo ammo reload when safe or during opponent's knockback flight.
            if (a.Free && a.CanResupply && !b.Staggered)
            {
                bool finishing = a.ResupplyTicks > 0 && (PlatformEffects.ReloadTime - a.ResupplyTicks) <= 18 && d > 580 && !b.Attacking;
                bool knockbackWindow = a.Ammo <= 2 && b.Stunned && b.Length - b.Age >= 10 && d > 700;
                bool safeStart = (a.Ammo == 0 && d > 760) || (a.Ammo <= 2 && d > 950) || (a.Ammo <= 3 && d > 1250);
                if (finishing || knockbackWindow || (safeStart && !b.Attacking) || (a.ResupplyTicks > 0 && d > 780 && !b.Attacking))
                {
                    if (a.SpecialUsed) return Key.None;
                    return Key.Special | back;
                }
            }

            // Stagger punish: single highest-damage hit (never multi-hit or super due to post-stagger Protection).
            if (b.Staggered)
            {
                int remStagger = b.Length - b.Age;
                if (a.Stamina >= 10 && d <= 606 + riposteBonus - 15 && remStagger >= 12 && HeightReachable(m, 8, 192))
                    return FreshAttack(a, Key.K | (a.Ammo > 0 ? Key.Special : Key.None));
                if (d <= 752 + riposteBonus - 15 && a.Stamina >= 15 && remStagger >= 14 && HeightReachable(m, 13, 315))
                    return FreshAttack(a, Key.L);
                if (d <= 382 + riposteBonus - 10 && remStagger >= 7 && HeightReachable(m, 6, 257))
                    return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
                if (a.Free && d > 580 && a.Stamina >= 18 && a.TapTime == 0 && remStagger >= 18)
                    return StartDash(front);
                return front;
            }

            // Guaranteed punish on Recoil, Guard Break, Whiff recovery, or Evade recovery.
            int vuln = VulnerableFrames(m);
            if (vuln > 0)
            {
                if (a.Charged && a.Stamina >= 20 && !b.Airborne)
                {
                    int execWind = a.Ammo > 0 ? 16 : 18;
                    if (vuln >= execWind + 2 && d <= 704 + riposteBonus - 20)
                        return FreshAttack(a, back | Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
                }
                int hareWind = a.Ammo > 0 ? 4 : 6;
                if (a.RabbitTime > 1 && d <= 589 + riposteBonus - 15 && vuln >= hareWind + 2 && HeightReachable(m, hareWind, 315))
                    return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
                int sweepWind = a.Ammo >= 3 ? 11 : 13;
                if (a.Stamina >= 15 && d <= 752 + riposteBonus - 20 && vuln >= sweepWind + 2 && HeightReachable(m, sweepWind, 315))
                    return FreshAttack(a, Key.L | (a.Ammo >= 3 ? Key.Special : Key.None));
                int pointWind = a.Ammo > 0 ? 8 : 11;
                if (a.Stamina >= 10 && d <= 606 + riposteBonus - 15 && vuln >= pointWind + 2 && HeightReachable(m, pointWind, 192))
                    return FreshAttack(a, Key.K | (a.Ammo > 0 ? Key.Special : Key.None));
                int cutWind = a.Ammo > 0 ? 4 : 6;
                if (vuln >= cutWind + 2 && d <= 382 + riposteBonus - 10 && HeightReachable(m, cutWind, 257))
                    return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
            }

            // Anti-air: catch falling opponent during 3-frame LandLag.
            if (b.Airborne && !b.Stunned)
            {
                if (b.SpeedY < 0)
                {
                    int land = TicksToLand(b, m.Platforms);
                    if (d <= 700 && land <= 13 && land >= 10 && a.Stamina >= 15)
                        return FreshAttack(a, Key.L);
                    if (d <= 580 && land <= 8 && land >= 6 && a.Stamina >= 10)
                        return FreshAttack(a, Key.K | (a.Ammo > 0 ? Key.Special : Key.None));
                    if (d <= 370 && land <= 6 && land >= 4)
                        return FreshAttack(a, Key.J);
                }
                if (!HeightReachable(m, 11, 315))
                    return d > 400 ? front : (d < 220 ? back : Key.None);
            }

            // Chase platform camper when not comfortably ahead.
            if (b.OnPlatform && !a.OnPlatform && !b.Attacking && a.Free && a.Hp <= b.Hp + 50)
            {
                if (Fight.AbovePlatform(a.X) && Fight.AbovePlatform(a.X + (a.X < b.X ? 120 : -120)) && a.Stamina >= 15)
                    return (a.Previous & Key.Jump) == 0 ? Key.Jump : Key.None;
                return front;
            }

            if (b.Mode == Motion.Guard && b.Perfect && b.Age < 5)
                return Key.None;

            if (a.RabbitTime > 1 && !b.Invincible && d <= 589 + riposteBonus - 15 &&
                HeightReachable(m, 6, 315) &&
                !CanOppParrySoon(b, a.Ammo > 0 ? 4 : 6))
                return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));

            if (b.Protected && b.Protection > 8)
                return d > 420 ? front : (d < 300 ? back : Key.None);

            // Preserve late-clock HP lead safely.
            if (m.Remaining <= 6 * 60 && a.Hp > b.Hp + 200 && !b.Attacking)
                return d > 750 ? Key.None : back;

            if (d > 700 + riposteBonus)
            {
                if (a.Free && d > 1050 && a.Stamina >= 35 && a.TapTime == 0 && !b.Attacking)
                    return StartDash(front);
                return front;
            }

            // Close-range footsie patience and spacing baits against parry-ready opponents.
            bool oppParryFast = CanOppParrySoon(b, 8);
            bool oppParrySlow = CanOppParrySoon(b, 13);
            if (d > 340 + riposteBonus && oppParryFast)
                return front;

            bool lateTrailing = m.Remaining < 12 * 60 && a.Hp < b.Hp;
            int patiencePct = a.Hp > b.Hp + 150 ? 86 : (lateTrailing ? 40 : 82);
            if (oppParryFast && m.Frame < waitUntil)
            {
                if (d < 320 && (m.Frame % 16) < 4 && a.X > Fight.Left + 300 && a.X < Fight.Right - 300)
                    return back;
                return d > 340 ? front : Key.None;
            }

            if (waitUntil <= m.Frame && oppParryFast && Roll(100) < patiencePct)
            {
                waitUntil = m.Frame + (a.Hp > b.Hp + 150 ? 12 : (lateTrailing ? 4 : 10)) + Roll(14);
                return d > 340 ? front : Key.None;
            }

            int pick = (mixup++ + Roll(5)) % 10;
            if (d <= 365 + riposteBonus && (a.Stamina < 15 || oppParryFast || pick < 6))
                return FreshAttack(a, Key.J | (a.Ammo > 0 ? Key.Special : Key.None));
            if (d <= 580 + riposteBonus && a.Stamina >= 15 && (pick < 9 || oppParrySlow))
                return FreshAttack(a, Key.K | (a.Ammo > 0 ? Key.Special : Key.None));
            if (d <= 720 + riposteBonus && a.Stamina >= 25 && !oppParrySlow)
                return FreshAttack(a, Key.L);
            if (a.Stamina >= 10 && d <= 580 + riposteBonus)
                return FreshAttack(a, Key.K);
            if (d <= 370 + riposteBonus)
                return FreshAttack(a, Key.J);

            return front;
        }

        Key ChooseComboLink(in StrategyFrame m)
        {
            Fighter a = m.Self;
            Fighter b = m.Opponent;
            bool oppCanEscape = b.EscapeCooldown == 0 && b.EnergyUnits >= 7000;

            if (a.ManualStep > 0)
            {
                if (a.FullRoute) return Key.None;
                Skill next = MoveBook.Manual(a.Manual, a.ManualStep);
                if (!AirTactics.CanLink(m, next)) return Key.None;
                bool boost = false;
                if (a.Ammo > 0)
                {
                    if (a.Manual == Route.Elephant)
                        boost = a.ManualStep == 1 || a.ManualStep == 2 || a.ManualStep == 3;
                    else if (a.Manual == Route.Bullet)
                        boost = a.ManualStep == 1;
                    else if (a.Manual == Route.Execution)
                        boost = a.ManualStep == 4 || (a.ManualStep == 3 && a.Ammo >= 2);
                }
                return boost ? (a.RouteKey | Key.Special) : a.RouteKey;
            }

            if (a.Skill == Skill.Sweep)
            {
                // Use 4-hit Elephant unless opponent can 1-orb Escape on beat 3, in which case use un-escapable 3-hit Deer.
                if (!oppCanEscape && a.Stamina >= 10 && (!a.Airborne || AirTactics.CanLink(m, Skill.Elephant)))
                    return (a.Ammo > 0 ? Key.Special : Key.None) | Key.K | Key.L;
                return Key.L;
            }
            if (a.Skill == Skill.Point)
            {
                if (a.Stamina >= 10)
                    return (a.Ammo > 0 ? Key.Special : Key.None) | Key.J | Key.K;
                return (a.Ammo > 0 ? Key.Special : Key.None) | Key.K;
            }
            if (a.Skill == Skill.Cut || a.Skill == Skill.Rise)
            {
                if (a.Stamina >= 10)
                    return (a.Ammo > 0 ? Key.Special : Key.None) | Key.K;
                return Key.J;
            }
            if (a.Skill == Skill.Return)
                return Key.L;
            return a.RouteKey;
        }

        static Key FreshAttack(in Fighter a, Key atk) => (a.Previous & atk) != 0 ? Key.None : atk;

        Key StartDash(Key dir)
        {
            dashDir = dir;
            dashTicks = 2;
            return dir;
        }

        static int ProjectY(in Fighter f, int ticks, bool platforms)
        {
            if (!f.Airborne || ticks <= 0) return f.Y;
            const int halfJump = Fight.JumpFrames / 2;
            int y = f.Y + f.SpeedY * ticks - Fight.JumpHeight * ticks * (ticks + 1) / (halfJump * halfJump);
            if (platforms && f.Y > Fight.PlatformHeight && Fight.AbovePlatform(f.X))
                return Math.Max(Fight.PlatformHeight, y);
            return Math.Max(0, y);
        }

        static int TicksToLand(in Fighter f, bool platforms)
        {
            if (!f.Airborne) return 0;
            for (int t = 1; t <= 45; t++)
            {
                int y = ProjectY(f, t, platforms);
                if (y <= 0) return t;
                if (platforms && f.Y > Fight.PlatformHeight && y <= Fight.PlatformHeight && Fight.AbovePlatform(f.X))
                    return t;
            }
            return 45;
        }

        static bool CanPassBehind(in Fighter a, in Fighter b)
        {
            int dir = a.X < b.X ? 1 : -1;
            int exit = b.X + dir * 248;
            return exit >= Fight.Left && exit <= Fight.Right;
        }

        static int RemainingLunge(in Fighter f)
        {
            if (!f.Attacking || f.Chasing) return 0;
            Move mv = f.Move;
            int travel = mv.Travel + (f.Lunging ? 370 : 0);
            int half = mv.Wind / 2;
            int steps = mv.Wind - half;
            if (steps <= 0) return 0;
            int elapsed = Math.Max(0, Math.Min(steps, f.Age - half));
            return travel - travel * elapsed / steps;
        }

        static bool ThreatensHit(in StrategyFrame m, out int normalWait, out int minWait, out bool canBoost)
        {
            Fighter a = m.Self;
            Fighter b = m.Opponent;
            normalWait = 999;
            minWait = 999;
            canBoost = false;
            if (!b.Attacking || b.Spent || b.Transforming) return false;
            Move mv = b.Move;
            if (b.Age >= mv.Wind + mv.Active) return false;

            int dxSigned = (a.X - b.X) * b.Face;
            if (!b.Chasing && dxSigned < -45) return false;

            normalWait = Math.Max(0, mv.Wind - b.Age);
            canBoost = b.Role == Role.Val && b.Ammo > 0 && !b.Boosted && b.Age <= mv.Wind / 2;
            if (canBoost && normalWait > 0)
            {
                bool firearm = b.Skill == Skill.Point || b.Skill == Skill.Twin || b.Skill == Skill.Thrust ||
                    b.Skill == Skill.Volley || b.Skill == Skill.Execute || (b.Skill == Skill.Pierce && b.Prior == Skill.Point);
                int cut = firearm ? 3 : 2;
                int newWind = Math.Min(mv.Wind, Math.Max(4, mv.Wind - cut));
                int newAge = b.Age * newWind / mv.Wind;
                minWait = Math.Max(1, newWind - newAge);
            }
            else
            {
                minWait = normalWait;
            }

            int d = Math.Abs(a.X - b.X);
            int remTravel = b.Chasing ? 450 : RemainingLunge(b);
            int maxReach = mv.Reach + remTravel + (a.Mode == Motion.Walk && a.Direction == (a.X < b.X ? 1 : -1) ? 35 : 0) + 25;
            if (d > maxReach) return false;

            int yA = ProjectY(a, Math.Min(normalWait, 10), m.Platforms);
            int yB = ProjectY(b, Math.Min(normalWait, 10), m.Platforms);
            if (Math.Abs(yA - yB) > Fight.BodyHeight + 120)
            {
                Fight.StrikeBand(b, out int bl, out int bh);
                int bandLow = bl - b.Y + yB;
                int bandHigh = bh - b.Y + yB;
                if (bandHigh < yA + 4 || bandLow > yA + Fight.BodyHeight) return false;
            }
            return true;
        }

        static bool IsRecoveringAttack(in Fighter b) =>
            b.Attacking && !b.Confirm && (b.Spent || b.Age >= b.Move.Wind + b.Move.Active);

        static int VulnerableFrames(in StrategyFrame m)
        {
            Fighter b = m.Opponent;
            if (b.Protected || b.Invincible) return 0;
            if (b.Mode == Motion.Recoil || b.Mode == Motion.Broken) return Math.Max(0, b.Length - b.Age);
            if (b.Stunned && !b.Staggered) return Math.Max(0, b.Length - b.Age);
            if (IsRecoveringAttack(b)) return Math.Max(0, b.Length - b.Age);
            if (b.Mode == Motion.Evade && b.Age > b.InvulnerableFrames) return Math.Max(0, b.Length - b.Age);
            if (b.Mode == Motion.Dash && b.Age < 3) return 3 - b.Age;
            if (b.LandLag > 0 && b.Free) return b.LandLag;
            return 0;
        }

        static bool HeightReachable(in StrategyFrame m, int wind, int maxBladeOffset)
        {
            int yA = ProjectY(m.Self, wind, m.Platforms);
            int yB = ProjectY(m.Opponent, wind, m.Platforms);
            return yB + 4 <= yA + maxBladeOffset && yB + Fight.BodyHeight >= yA;
        }

        static bool CanOppParrySoon(in Fighter b, int ourWind)
        {
            int margin = ourWind + 2;
            if (b.ParryLock > margin || b.Airborne) return false;
            if (b.Free) return b.ParryLock == 0;
            int rem = 999;
            if (b.Mode == Motion.Recoil || b.Mode == Motion.Broken || b.Stunned ||
                IsRecoveringAttack(b) || b.Mode == Motion.Evade)
                rem = Math.Max(0, b.Length - b.Age);
            else if (b.Mode == Motion.Dash)
                rem = Math.Max(0, 10 - b.Age);
            return rem <= margin && b.ParryLock <= margin;
        }
    }
}
