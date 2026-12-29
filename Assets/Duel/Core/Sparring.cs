using System;

namespace Duel.Core
{
    // Reads the previous completed frame and only emits the same buttons as a player.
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

        public Key Next(Match m) => Next(new StrategyFrame(m,false));

        public Key Next(StrategyFrame m)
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
            if (self.CanEscape(other) && self.Hp <= self.MaxHp * 7 / 10 && other.Chasing && !other.Spent)
                return held = Key.Guard;
            if (self.Stunned || self.Mode == Motion.Escape || self.Mode == Motion.Recoil || self.Mode == Motion.Block)
            {
                // Release the previous attack so a fresh press after the bind can counter.
                dashTicks = ticks = 0;
                return held = 0;
            }
            if (self.ManualStep > 0)
            {
                if (self.Confirm && !self.FullRoute && m.Stop == 3)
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
            // A rising blade can intercept a high opponent before a flat stab could reach.
            if (self.Free && !self.Airborne && self.JumpStart==0 && self.LandLag==0 &&
                other.Airborne && !other.Stunned && other.Y>self.Y+Fight.BodyHeight && other.SpeedY>=-12 &&
                Math.Abs(self.X-other.X)<480 && self.Kit.Command(-1,Key.K,self.Charged)==Route.Burn &&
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
                (self.ResupplyTicks > 0 || Math.Abs(self.X - other.X) > 1180))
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
            int d = Math.Abs(self.X - other.X);
            var forward = self.X < other.X ? Key.Right : Key.Left;
            var away = self.X < other.X ? Key.Left : Key.Right;
            int roll = Roll(100);
            if (self.Attacking)
            {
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
                return held = (self.Kit.Ultimate.Direction < 0 ? away : forward) | self.Kit.Ultimate.Button;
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
            if(self.Ammo>0 && (start==Key.K || (other.Attacking && roll<64))) start|=Key.Special;
            return held=start;
        }
    }
}
