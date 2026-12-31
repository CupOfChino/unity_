using System;

namespace Duel.Core
{
    // Both examples estimate ground distance from the last visible stride.
    // Keep the observed side even if a long dash would project past us.
    internal static class GroundRead
    {
        public static int Distance(in StrategyFrame m)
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
    }

    // Reads only the supplied strategy view and emits ordinary player inputs.
    public struct Sparring : IDuelStrategy
    {
        uint random;
        int ticks, dashTicks;
        Key held, dash;
        AirTactics air;
        public Sparring(uint seed)
        {
            random = seed; ticks = dashTicks = 0; held = dash = 0;
            air = new AirTactics(seed);
        }

        int Roll(int n)
        {
            random = unchecked(random * 1664525u + 1013904223u);
            return (int)((random >> 8) % n);
        }

        Key DoubleTap(Key dir)
        {
            dash = dir;
            dashTicks = 3;
            return held = 0;
        }

        Key BladeBot(in StrategyFrame m,in Fighter f,in Fighter other)
        {
            int distance=GroundRead.Distance(m);
            if(m.Frame==0 && f.X>other.X)random^=0x6ab39be7u;
            Key toward=f.X<other.X?Key.Right:Key.Left;
            if(m.Stop>0)return held;
            if(f.Attacking)
            {
                if(f.N.Charging && f.Age<11)return Key.K;
                // Confirmation is local. The opponent snapshot trails the player by 12 ticks.
                if(!f.LegacySheath && f.N.Regrip && f.BladeBeat<Fight.RepeatFlash)return Key.J;
                if(f.N.Hold && f.BladeBeat<7 && (f.BladeStorm && f.N.Beats==5 || f.Skill==Skill.NDraw && f.Style.Rank>=4))
                    return Key.J;
                if(!f.Confirm || f.Move.Ender)return 0;
                if(f.Skill==Skill.NCross && f.N.EchoTicks==0 && f.EnergyCount>0 && f.BladeBeat==3)
                    return Key.Special;
                if(f.Skill==Skill.NCross && f.Previous==Key.Special && f.BladeBeat==4)
                    return Key.J | (f.N.ManualFace?(f.Face>0?Key.Left:Key.Right):0);
                if(f.BladeBeat!=3)return 0;
                return f.Skill switch {
                    Skill.NAirTwo when f.Airborne => Roll(100)<60?Key.K:Key.L,
                    Skill.NWheel => Key.L,
                    Skill.NPerfect => f.Airborne?Key.K:f.N.LongPin?Key.K:Key.J,
                    Skill.NSlam => Key.J|Key.K,
                    Skill.NBall => f.Charged?Key.Finale:0,
                    Skill.NPass => toward|Key.J|Key.L,
                    Skill.NRain => Key.K|Key.L,
                    Skill.NPair or Skill.NStorm when f.N.Beats==5 => 0,
                    _ => Key.J
                };
            }
            if(!f.Free)return 0;
            // Respect ledges before picking a ground opener, including when the target is below.
            if(!f.Airborne && (f.OnPlatform || other.OnPlatform) && air.Decide(m,out Key movement))return movement;
            if(f.Charged && !f.Airborne && f.Stamina>=20 && distance>550)return Key.Finale;
            if(!f.Airborne && other.Attacking && distance<=other.Move.Reach+other.TargetWidth(f) && Roll(100)<68)return Key.Guard;
            // The longer ground opener must be usable out to its tip.
            // Keep the existing aerial approach thresholds.
            int width=f.LegacyBladeReach || f.Airborne ? 0 : other.HurtHalfWidth;
            int opener=f.Airborne ? 400 : f.MoveFor(Skill.NJab).Reach+width;
            if(distance>Math.Max(opener,510))return toward;
            if(Math.Abs(f.Y-other.Y)>Fight.BodyHeight && !f.Airborne)return toward|Key.Jump;
            // Keep the existing mid-range mix even though the longer J can
            // now cover this entire interval without taking a step first.
            if(distance>400 && distance<=510)
            {
                if(f.Stamina>=5 && Roll(100)<28)return toward|Key.J|Key.L;
                if(f.Stamina>=10 && Roll(100)<55)return toward|Key.L;
                return distance<=opener ? toward|Key.J : toward;
            }
            if(distance>opener)return toward;
            if(f.EnergyCount>0 && f.N.EchoTicks==0 && Roll(100)<18)return Key.Special;
            // This bot holds K for the launcher. Keep its original approach
            // distance, since only an early release uses the longer poke.
            const int chargeDistance=345;
            return toward|(distance<=chargeDistance+width && f.Stamina>=15 && Roll(100)<28?Key.K:Key.J);
        }

        public Key Next(StrategyFrame m) => Next(m,true);

        // Probe can skip the decision itself so the bot still fights during a potential W window.
        internal Key Next(StrategyFrame m,bool allowRienSupply)
        {
            if (m.Training || m.Over || m.Knockout) return 0;
            Fighter self = m.Self, other = m.Opponent;
            if (m.Intro > 0)
            {
                if (m.Intro == 1 && self.Free && !self.Airborne && other.IsSuper)
                {
                    ticks = 22; dashTicks = 0;
                    return held = Roll(100) < 40 ? Key.Guard : 0;
                }
                return held = 0;
            }
            if(m.Unmask>0) return held=0;
            if(self.IsRien)
            {
                if(self.IsSuper) return held=0;
                if(allowRienSupply && self.Free && !self.Airborne && !self.SpecialUsed && self.EnergyCount>1 &&
                    !self.R.Ready && self.R.Count>=7 && (self.ResupplyTicks>0 || GroundRead.Distance(m)>1000))
                    return held=Key.Special;
            }
            if (self.CanEscape(other) && self.Hp <= self.MaxHp * 7 / 10 && other.Chasing && !other.Spent)
                return held = Key.Guard;
            if (self.Stunned || self.Mode == Motion.Escape || self.Mode == Motion.Recoil || self.Mode == Motion.Block)
            {
                // Release the previous attack so a fresh press after the bind can counter.
                dashTicks = ticks = 0;
                return held = 0;
            }
            if(self.IsNinja)return held=BladeBot(m,self,other);
            if (self.ManualStep > 0)
            {
                if (self.LinkReady && !self.FullRoute && m.Stop == 3)
                {
                    var fork=self.ManualStep==1 ? self.Kit.Branch(self.Skill) : null;
                    if(fork!=null && self.Stamina>=fork.Cost && Roll(2)==0) return held=fork.Chord;
                    if(!AirTactics.CanLink(m,MoveBook.Manual(self.Manual,self.ManualStep))) return held=0;
                    if(self.Manual==Route.Elephant && self.ManualStep==2 && self.Ammo>0)
                        return held=self.RouteKey|Key.Special;
                    return held=self.RouteKey;
                }
                if (self.Skill==Skill.BloodBurst && !self.Spent && other.Stamina<15 && self.ChargeTicks<16)
                    return held=Key.L;
                return held = 0;
            }
            if (self.Confirm && m.Stop == 4 && self.Kit.Branch(self.Skill) != null)
                return held = 0;
            if (self.Confirm && m.Stop == 3)
            {
                var branch = self.Kit.Branch(self.Skill);
                if (branch != null && self.Stamina >= branch.Cost && Roll(100) < 42)
                    return held = branch.Chord;
            }
            if (m.Stop > 0)
            {
                if (self.Confirm) ticks = 0;
                return held;
            }
            // Our confirm is live. Keep the buffered chord through thaw instead of
            // replacing it with another random press before the link can start.
            if (self.Confirm && (self.Buffer & Key.Attacks) != 0) return held = Key.None;
            int d = GroundRead.Distance(m);
            // A rising blade can intercept a high opponent before a flat stab could reach.
            if (self.Free && !self.Airborne && self.JumpStart==0 && self.LandLag==0 &&
                other.Airborne && !other.Stunned && other.Y>self.Y+Fight.BodyHeight && other.SpeedY>=-12 &&
                d<480 && self.Kit.Command(-1,Key.K,self.Charged)==Route.Burn &&
                self.Stamina>=Roster.RouteOf(Route.Burn).Cost)
            {
                dashTicks=ticks=0;
                return held=Key.K | (self.X<other.X?Key.Left:Key.Right);
            }
            if (air.Decide(m,out Key movement))
            {
                dashTicks=ticks=0;
                return held=movement;
            }
            if (self.Free && self.CanResupply && !other.Staggered &&
                (self.Shield == 0 && self.Kit.BloodShield || self.Kit.Weapon == Weapon.Palermo && self.Ammo <= 2) &&
                (self.ResupplyTicks > 0 || d > 1180))
            {
                dashTicks = ticks = 0;
                if(self.SpecialUsed) return held=0;
                return held = Key.Special | (self.X<other.X ? Key.Left : Key.Right);
            }
            if (other.Staggered && dashTicks == 0 && self.Stamina >= 15)
            {
                // Chase through the same dash and reach checks as a human player.
                if (self.Mode == Motion.Dash && self.Age >= 9)
                {
                    ticks = 8;
                    return held = Key.L;
                }
                if (self.Free && self.Stamina >= Fight.DashCost + 15 && other.Age < 29)
                    return DoubleTap(self.X < other.X ? Key.Right : Key.Left);
            }
            if (dashTicks > 0)
            {
                dashTicks--;
                if (dashTicks == 0) ticks = 4 + Roll(4);
                return held = dashTicks == 1 ? Key.None : dash;
            }
            if (--ticks > 0) return held;

            ticks = 7 + Roll(7);
            var forward = self.X < other.X ? Key.Right : Key.Left;
            var away = self.X < other.X ? Key.Left : Key.Right;
            int roll = Roll(100);
            if (self.Attacking)
            {
                if(self.IsRien && self.Confirm && !self.Move.Ender && roll<82)
                    return held=forward | (self.Stamina<15 ? self.RouteKey : self.R.OrderKey);
                if (self.Confirm && !self.Move.Ender && self.Airborne)
                {
                    if (AirTactics.CanLink(m,self.Move.Chain(self.RouteKey))) return held=self.RouteKey;
                    return held=self.Stamina>=5 && Fight.CanAir(self.Move.Light)?Key.J:Key.None;
                }
                if (self.Confirm && !self.Move.Ender && self.Stamina < 15)
                    return held = self.RouteKey;
                if (!self.Move.Ender && self.Spent && roll >= 91 && self.Stamina >= 40 && self.DodgeLock == 0 &&
                    (!self.Airborne || !self.AirDodgeUsed))
                    return held = Key.Dodge | away;
                if (self.Confirm && !self.Move.Ender && roll < 82)
                    return held = roll < 29 ? Key.J : roll < 56 ? Key.K : Key.L;
                return held = 0;
            }
            if (self.Airborne) return held=0;
            if (self.Free && self.Stamina < 15)
            {
                if (other.Attacking && d < 490 && roll < 65) return held = Key.Guard;
                if (d > 650) return held = forward;
                if (d < 355 && roll < 52) return held = Key.J;
                return held = roll < 77 ? away : forward;
            }
            if (self.Free && self.Charged && d <= 620 && self.Stamina >= self.Kit.Ultimate.Cost && roll < 68)
                return held = self.IsRien ? Key.Finale : (self.Kit.Ultimate.Direction < 0 ? away : forward) | self.Kit.Ultimate.Button;
            if (self.Free && d <= 355 && self.Stamina >= 15 && roll >= 70 && roll < 79)
            {
                if (self.RabbitTime > 0) return held = self.Kit.Evasion.Button;
                var routes = self.Kit.Routes;
                for (int i = 0; i < routes.Count; i++)
                {
                    var route = routes[i];
                    if (route.Direction != 0 && !route.Super && Roll(3) == 0)
                        return held = (route.Direction < 0 ? away : forward) | route.Button;
                }
            }
            if (self.Crossed && self.Age < 8) { ticks = 2; return held = 0; }
            if (self.Riposte > 0 && d < 805)
            {
                if (roll < 73) return held = roll < 46 ? Key.J : Key.K;
                return held = roll < 87 ? Key.Guard : Key.Dodge | away;
            }
            if (other.Attacking && !other.Spent && d < 495 && roll < 32)
                return held = roll < 9 ? Key.Dodge | forward : roll < 16 ? Key.Dodge | away : Key.Guard;

            int wall = self.X < other.X ? self.X - Fight.Left : Fight.Right - self.X;
            if (self.Free && d < 392 && wall > 430 && roll < 13) return DoubleTap(away);
            if (self.Free && d > 650 && roll < 74) return DoubleTap(forward);
            if (d > 675 || (d > 392 && roll < 27)) return held = forward;
            if (d < 410 && roll > 89) return held = away;
            if (d < 410 && roll > 79) return held = Key.Guard;
            var start=d <= 380 && roll < 46 ? Key.J : d < 586 && roll < 70 ? Key.K : Key.L;
            if(self.IsRien)
            {
                if(d>385) start=Key.K;
                else if(d<=355) start=self.R.OrderKey;
                if(d>Fight.Gap+20) start|=forward;
            }
            if(self.Ammo>0 && (start==Key.K || (other.Attacking && roll<64))) start|=Key.Special;
            return held=start;
        }
    }
}
