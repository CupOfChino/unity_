using System;

namespace Duel.Core
{
    /// <summary>
    /// Vergilius combat strategy: frame-exact parry/dodge defense, Blood Shield and Baptism
    /// tempo management, Blind-Blood / Internal-Bleed loop, and guaranteed Funeral punishes.
    /// </summary>
    public sealed class CatVerg : IDuelStrategy
    {
        int dashTicks, waitUntil, mixup;
        Key dashDir;
        uint rng;

        public CatVerg() : this(0x7E29B1A3u) { }

        public CatVerg(uint seed)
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

            if (m.Intro > 0)
            {
                dashTicks = 0;
                waitUntil = 0;
                return Key.None;
            }

            // Escape multi-hit combos unless close to Blood Baptism or Funeral.
            if (a.CanEscape(b))
            {
                bool saveForBaptism = !a.Transformed && a.EnergyUnits >= 20000 && a.Hp > 450 && a.Load + 25 < a.LoadLimit;
                bool saveForFuneral = a.Transformed && a.EnergyUnits >= 21000 && a.Hp > 750 && a.Load + 25 < a.LoadLimit;
                bool urgent = a.Hp <= 550 || a.Load + 28 >= a.LoadLimit;
                if ((urgent || (!saveForBaptism && !saveForFuneral)) &&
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

            // Charge BloodBurst only when opponent is Guard Broken (40 frames of vulnerability).
            if (a.Attacking && a.Skill == Skill.BloodBurst && !a.Spent &&
                b.Mode == Motion.Broken && b.Length - b.Age >= 25 && a.ChargeTicks < 16)
                return Key.L;

            // Defensive dodge-cancel if opponent will hit before our wind-up completes.
            if (a.Attacking && !a.Spent && !a.Chasing && a.Age < a.Move.Wind &&
                a.DodgeLock == 0 && (!a.Airborne || !a.AirDodgeUsed) &&
                ThreatensHit(m, out _, out int threatMinWait, out _))
            {
                int ourRem = a.Move.Wind - a.Age;
                int cCost = a.CancelCost;
                if (cCost > 0 && a.Stamina >= cCost && threatMinWait >= 2 && threatMinWait <= 4 && threatMinWait < ourRem)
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

            // Airborne handling.
            if (a.Airborne)
            {
                if (a.Free && !a.AirDodgeUsed && a.DodgeLock == 0 && a.Stamina >= Fight.EvadeCost &&
                    ThreatensHit(m, out _, out int airMinWait, out _) && airMinWait >= 2 && airMinWait <= 4)
                {
                    return (CanPassBehind(a, b) ? front : back) | Key.Dodge;
                }
                if ((a.Free || (a.Mode == Motion.Dash && a.Age >= 3)) && !b.Invincible && Math.Abs(a.Y - b.Y) < 180)
                {
                    if (!a.Transformed)
                    {
                        if (d <= 380 && HeightReachable(m, 6, 257)) return FreshAttack(a, Key.J);
                        if (a.Stamina >= 10 && d <= 580 && HeightReachable(m, 11, 192)) return FreshAttack(a, Key.K);
                    }
                    else
                    {
                        if (d <= 510 && HeightReachable(m, 7, 192)) return FreshAttack(a, Key.J);
                        if (a.Stamina >= 15 && d <= 900 && HeightReachable(m, 17, 257)) return FreshAttack(a, Key.L);
                    }
                }
                return d > 280 ? front : Key.None;
            }

            if (a.JumpStart > 0) return d > 280 ? front : Key.None;
            if (a.LandLag > 0 && a.Free) return Key.None;

            bool canAct = a.Free || (a.Mode == Motion.Dash && a.Age >= 3);
            if (!canAct)
            {
                waitUntil = 0;
                return Key.None;
            }

            // Priority defense: Perfect Parry -> Dodge (Age 1..10 invuln) -> Normal Guard.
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

                // Vergilius dodge is invulnerable on Age 1..10 (not Age 0), so require minWait >= 2.
                if (a.Free && a.DodgeLock == 0 && a.Stamina >= Fight.EvadeCost && minWait >= 2 && minWait <= 4)
                {
                    if ((a.Previous & Key.Dodge) != 0) return Key.None;
                    return (CanPassBehind(a, b) ? front : back) | Key.Dodge;
                }

                if (a.Free && a.Stamina >= 8 && normalWait <= 2)
                    return Key.Guard;

                if (minWait >= 8 && !b.Move.LightArmor && d <= (a.Transformed ? 500 : 375) && a.ParryLock > 0 &&
                    HeightReachable(m, a.Transformed ? 7 : 6, 257))
                    return FreshAttack(a, Key.J);
                if (a.Mode == Motion.Guard) return Key.None;
                return d > 440 ? front : Key.None;
            }

            if (a.Mode == Motion.Guard) return Key.None;

            // Transform with Blood Baptism immediately when Charged and safe on the activation tick.
            if (a.Free && !a.Transformed && a.Charged)
            {
                if (!b.Attacking || b.Spent || (b.Move.Wind - b.Age >= 3 && d > 200))
                    return FreshAttack(a, back | Key.J);
            }

            int riposteBonus = a.Riposte > 1 ? 370 : 0;

            if (a.OnPlatform && !b.OnPlatform && !b.Airborne)
            {
                if (a.CanResupply && !a.SpecialUsed && d > 650)
                    return Key.Special | back;
                if (a.ResupplyTicks > 0 && d > 580 && !b.Attacking)
                    return a.SpecialUsed ? Key.None : (Key.Special | back);
                if (d < 1100 && !b.Attacking)
                    return (a.Previous & Key.Down) == 0 ? Key.Down : Key.None;
            }

            // Re-open Blood Shield (+600) when safe or during opponent's knockback flight.
            if (a.Free && a.CanResupply && !b.Staggered)
            {
                bool finishing = a.ResupplyTicks > 0 && (PlatformEffects.ResupplyTime - a.ResupplyTicks) <= 22 && d > 600 && !b.Attacking;
                bool knockbackWindow = b.Stunned && b.Length - b.Age >= 12 && d > 750;
                if (finishing || knockbackWindow || (d > 920 && !b.Attacking) || (a.ResupplyTicks > 0 && d > 780 && !b.Attacking))
                {
                    if (a.SpecialUsed) return Key.None;
                    return Key.Special | back;
                }
            }

            // Stagger punish: single highest-damage hit.
            if (b.Staggered)
            {
                int rem = b.Length - b.Age;
                if (a.Transformed)
                {
                    if (a.Stamina >= 10 && d <= 679 + riposteBonus - 15 && rem >= 14 && HeightReachable(m, 13, 417))
                        return FreshAttack(a, Key.K);
                    if (a.Stamina >= 15 && d <= 1026 + riposteBonus - 20 && rem >= 18 && HeightReachable(m, 17, 257))
                        return FreshAttack(a, Key.L);
                    if (d <= 517 + riposteBonus - 15 && rem >= 8 && HeightReachable(m, 7, 192))
                        return FreshAttack(a, Key.J);
                }
                else
                {
                    if (a.Stamina >= 10 && d <= 592 + riposteBonus - 15 && rem >= 12 && HeightReachable(m, 11, 192))
                        return FreshAttack(a, Key.K);
                    if (a.Stamina >= 15 && d <= 661 + riposteBonus - 15 && rem >= 13 && HeightReachable(m, 12, 257))
                        return FreshAttack(a, front | Key.L);
                    if (d <= 386 + riposteBonus - 10 && rem >= 7 && HeightReachable(m, 6, 257))
                        return FreshAttack(a, Key.J);
                }
                if (a.Free && d > 580 && a.Stamina >= 18 && a.TapTime == 0 && rem >= 18)
                    return StartDash(front);
                return front;
            }

            // Guaranteed punish on Recoil, Guard Break, Whiff recovery, or Evade recovery.
            int vuln = VulnerableFrames(m);
            if (vuln > 0)
            {
                if (a.Transformed && a.Charged && a.Stamina >= 20 && !b.Airborne &&
                    vuln >= 18 && d <= 923 + riposteBonus - 20)
                    return FreshAttack(a, back | Key.J);

                if (!a.Transformed)
                {
                    if (vuln >= 8 && d <= 386 + riposteBonus - 10 && HeightReachable(m, 6, 257))
                        return FreshAttack(a, Key.J);
                    if (vuln >= 14 && a.Stamina >= 15 && d <= 661 + riposteBonus - 15 && HeightReachable(m, 12, 257))
                        return FreshAttack(a, front | Key.L);
                    if (vuln >= 13 && a.Stamina >= 10 && d <= 592 + riposteBonus - 15 && HeightReachable(m, 11, 192))
                        return FreshAttack(a, Key.K);
                }
                else
                {
                    if (vuln >= 9 && d <= 517 + riposteBonus - 15 && HeightReachable(m, 7, 192))
                        return FreshAttack(a, Key.J);
                    if (vuln >= 19 && a.Stamina >= 15 && d <= 1026 + riposteBonus - 25 && HeightReachable(m, 17, 257))
                        return FreshAttack(a, Key.L);
                    if (vuln >= 15 && a.Stamina >= 10 && d <= 679 + riposteBonus - 15 && HeightReachable(m, 13, 417))
                        return FreshAttack(a, Key.K);
                }
            }

            // Anti-air: catch landing opponent on 3-frame LandLag.
            if (b.Airborne && !b.Stunned)
            {
                if (b.SpeedY < 0)
                {
                    int land = TicksToLand(b, m.Platforms);
                    if (!a.Transformed)
                    {
                        if (d <= 540 && land <= 10 && land >= 8 && a.Stamina >= 10)
                            return FreshAttack(a, back | Key.K);
                        if (d <= 380 && land <= 6 && land >= 4)
                            return FreshAttack(a, Key.J);
                    }
                    else
                    {
                        if (d <= 670 && land <= 13 && land >= 11 && a.Stamina >= 10)
                            return FreshAttack(a, Key.K);
                        if (d <= 510 && land <= 7 && land >= 5)
                            return FreshAttack(a, Key.J);
                    }
                }
                if (!HeightReachable(m, 11, 257))
                    return d > 400 ? front : (d < 220 ? back : Key.None);
            }

            if (b.OnPlatform && !a.OnPlatform && !b.Attacking && a.Free && a.Hp <= b.Hp + 50)
            {
                if (Fight.AbovePlatform(a.X) && Fight.AbovePlatform(a.X + (a.X < b.X ? 120 : -120)) && a.Stamina >= 15)
                    return (a.Previous & Key.Jump) == 0 ? Key.Jump : Key.None;
                return front;
            }

            if (b.Mode == Motion.Guard && b.Perfect && b.Age < 5)
                return Key.None;

            if (b.Protected && b.Protection > 8)
                return d > 420 ? front : (d < 300 ? back : Key.None);

            if (m.Remaining <= 6 * 60 && a.Hp > b.Hp + 200 && !b.Attacking)
                return d > 750 ? Key.None : back;

            bool conserveBlood = a.Shield == 0 && a.Hp < 220 && a.BloodTearLock == 0;
            int closeReach = a.Transformed ? 500 : 375;

            if (d > closeReach + riposteBonus)
            {
                if (a.Transformed && d <= 920 + riposteBonus && !CanOppParrySoon(b, 17) && a.Stamina >= 15)
                    return FreshAttack(a, Key.L);
                if (!a.Transformed && d <= 620 + riposteBonus && !CanOppParrySoon(b, 12) && a.Stamina >= 15)
                    return FreshAttack(a, front | Key.L);
                if (a.Free && d > 1050 && a.Stamina >= 35 && a.TapTime == 0 && !b.Attacking)
                    return StartDash(front);
                return front;
            }

            if (conserveBlood && d > closeReach)
                return front;

            bool oppParryReady = CanOppParrySoon(b, 7);
            bool lateTrailing = m.Remaining < 12 * 60 && a.Hp < b.Hp;
            int patiencePct = a.Hp > b.Hp + 150 ? 86 : (lateTrailing ? 40 : 80);
            if (oppParryReady && m.Frame < waitUntil)
            {
                if (d < 320 && (m.Frame % 16) < 4 && a.X > Fight.Left + 300 && a.X < Fight.Right - 300)
                    return back;
                return d > 340 ? front : Key.None;
            }

            if (waitUntil <= m.Frame && oppParryReady && Roll(100) < patiencePct)
            {
                waitUntil = m.Frame + (a.Hp > b.Hp + 150 ? 12 : (lateTrailing ? 4 : 10)) + Roll(14);
                return d > 340 ? front : Key.None;
            }

            int pick = (mixup++ + Roll(5)) % 10;
            if (!a.Transformed)
            {
                if (d <= 375 + riposteBonus && (a.Stamina < 15 || pick < 6))
                    return FreshAttack(a, Key.J);
                if (d <= 570 + riposteBonus && a.Stamina >= 38 && pick < 9)
                    return FreshAttack(a, Key.K);
                if (d <= 630 + riposteBonus && a.Stamina >= 42)
                    return FreshAttack(a, front | Key.L);
                if (d <= 375 + riposteBonus)
                    return FreshAttack(a, Key.J);
            }
            else
            {
                if (d <= 500 + riposteBonus && (a.Stamina < 38 || pick < 6))
                    return FreshAttack(a, Key.J);
                if (d <= 660 + riposteBonus && a.Stamina >= 38 && pick < 8)
                    return FreshAttack(a, Key.K);
                if (d <= 920 + riposteBonus && a.Stamina >= 45 && (b.ParryLock > 0 || pick >= 8))
                    return FreshAttack(a, Key.L);
                if (d <= 500 + riposteBonus)
                    return FreshAttack(a, Key.J);
            }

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
                return a.RouteKey;
            }

            if (!a.Transformed)
            {
                if (a.Skill == Skill.Scorch)
                {
                    if (!oppCanEscape && a.Stamina >= 10 && (!a.Airborne || AirTactics.CanLink(m, Skill.Silence)))
                        return Key.K | Key.L;
                    if (a.Stamina >= 10 && (!a.Airborne || AirTactics.CanLink(m, Skill.Silence)))
                        return Key.K;
                    return Key.J;
                }
                if (a.Skill == Skill.Burn)
                    return AirTactics.CanLink(m, Skill.Silence) ? Key.K : Key.J;
                if (a.Skill == Skill.Reverse)
                    return a.Stamina >= 10 && AirTactics.CanLink(m, Skill.Silence) ? Key.K : Key.J;
                return a.RouteKey;
            }
            else
            {
                if (a.Skill == Skill.BloodThrust)
                {
                    // Apply 5 Blind Blood via Drown first, then maintain & trigger via InternalBleed.
                    if (b.Blind < 4 && a.Stamina >= 10)
                        return Key.K;
                    return Key.J;
                }
                if (a.Skill == Skill.BloodNeedles) return Key.K;
                if (a.Skill == Skill.BloodReturn) return Key.J;
                if (a.Skill == Skill.BloodDash || a.Skill == Skill.BloodBurst) return Key.L;
                return a.RouteKey;
            }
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
