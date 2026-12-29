using System;

namespace Duel.Core
{
    // Independent Vergilius controller. Forecasts are made on disposable value
    // snapshots of the already-settled frame, never on the live match or rival AI.
    public sealed class DotVerg : IDuelStrategy
    {
        struct Probe
        {
            public double Score;
            public bool Hit, Parry, Clash, Dodge, Took, Started;
            public int At, LifeSwing;
            public bool BlockedRival;
        }

        Key Towards(in Fighter a, in Fighter b) => a.X < b.X ? Key.Right : Key.Left;
        Key Away(in Fighter a, in Fighter b) => a.X < b.X ? Key.Left : Key.Right;

        static bool Ready(in Fighter a) =>
            a.Free || a.EarlyCounter || (a.Mode == Motion.Dash && a.Age >= 2) ||
            (!a.Stunned && !a.Attacking && a.Length > 0 && a.Age + 1 >= a.Length);

        static bool Fresh(in Fighter f, Key k) =>
            (k & (Key.Attacks | Key.Dodge | Key.Jump | Key.Down | Key.Guard) & ~f.Previous) != 0;

        static bool HasAttack(Key k) => (k & Key.Attacks) != 0;

        static Match Snapshot(in StrategyFrame m)
        {
            return new Match {
                P1=m.Self, P2=m.Opponent, Frame=m.Frame, Remaining=m.Remaining,
                Stop=m.Stop, Intro=m.Intro, IntroSide=m.IntroSide, Platforms=m.Platforms
            };
        }

        // No prediction of the opponent's new button is privileged. This model just
        // continues visible posture/footwork. The actual next decision is observed
        // again before the next frame. New attacks are considered only in an
        // explicitly hypothetical alternate forecast.
        static Key Rival(in Fighter b, in Fighter a)
        {
            if (b.Free)
            {
                if (b.Mode == Motion.Guard) return Key.Guard;
                if (b.Supplying) return Key.Special | (b.Direction < 0 ? Key.Left : b.Direction > 0 ? Key.Right : 0);
                if (b.Mode == Motion.Walk)
                    return b.Direction < 0 ? Key.Left : b.Direction > 0 ? Key.Right : 0;
            }
            if (b.Attacking && b.Skill == Skill.BloodBurst && !b.Spent &&
                (b.Previous & Key.L) != 0 && b.ChargeTicks < 16) return Key.L;
            return Key.None;
        }

        static Key Sustain(Key k)
        {
            if ((k & Key.Guard) != 0) return Key.Guard;
            if ((k & Key.Special) != 0) return k;
            if ((k & (Key.Attacks | Key.Dodge)) != 0) return Key.None;
            return k & (Key.Left | Key.Right);
        }

        // Forward-simulate a small legal-input horizon. The core already models
        // sword geometry, aerial arcs, frame zero, walls, buffered keys and costs.
        static Probe Forecast(in StrategyFrame m, Key key, int horizon, bool reactive=false)
        {
            Match copy = Snapshot(m);
            Fighter a0 = copy.P1, b0 = copy.P2;
            var r = new Probe { At=horizon+1 };
            int live = 0;
            Key move = Rival(b0,a0);
            bool ownAttack = HasAttack(key);
            for (int t=0; t<horizon+260 && live<horizon && !copy.Over; t++)
            {
                Key mine = t == 0 ? key : Sustain(key);
                Key theirs = move;
                if (reactive && live >= 3 && copy.P2.Free && !copy.P2.Airborne &&
                    copy.P2.ParryLock <= 1 && copy.P1.Attacking && !copy.P1.Spent &&
                    copy.P1.Move.Wind-copy.P1.Age <= 3 &&
                    Math.Abs(copy.P1.X-copy.P2.X) < copy.P1.Move.Reach+copy.P1.Move.Travel+100)
                    theirs=Key.Guard;
                bool active=copy.Stop==0 && copy.Intro==0;
                Feedback f = Fight.Step(ref copy,mine,theirs);
                if (active) live++;
                if (copy.P1.Attacking && (!a0.Attacking || copy.P1.Skill != a0.Skill || copy.P1.Age<a0.Age))
                    r.Started = true;
                if ((f.PerfectDodges & 1) != 0)
                {
                    r.Dodge = true;
                    r.At = live;
                }
                if (f.Kind == Contact.None || f.Kind == Contact.Escape) continue;
                r.At = live;
                if (f.Kind == Contact.Parry)
                {
                    if (f.Source < 0) r.Parry = true;
                    else r.Took=true;
                }
                else if (f.Kind == Contact.Clash)
                {
                    r.Clash=true;
                }
                else if (f.Kind == Contact.Hit || f.Kind == Contact.Break)
                {
                    if (f.Source > 0) r.Hit=true;
                    else r.Took=true;
                }
                else if (f.Kind == Contact.Block) { if(f.Source < 0) r.Took = true; else r.BlockedRival=true; }
                break;
            }
            var a = copy.P1;
            var b = copy.P2;
            r.LifeSwing=(b0.Hp-b.Hp)-(a0.Hp-a.Hp);
            double shieldValue = m.Remaining < 360 ? .20 : .72;
            r.Score = (b0.Hp-b.Hp)*1.3 - (a0.Hp-a.Hp)*1.7 +
                      shieldValue*((b0.Shield-b.Shield)-(a0.Shield-a.Shield)) +
                      (a.Stamina-a0.Stamina)*1.25 + (b0.Stamina-b.Stamina)*.25 +
                      (a.EnergyUnits-a0.EnergyUnits)*.028 -
                      (b.EnergyUnits-b0.EnergyUnits)*.016 +
                      (b.Load-b0.Load)*.22 - (a.Load-a0.Load)*.25;
            if (r.Hit)
            {
                r.Score += 75 - r.At*.75;
                if (!a.Move.Ender && b.CanBeChained) r.Score += 95;
                if (a.IsSuper) r.Score += 1600;
            }
            if (r.Parry) r.Score += 145 - r.At*1.5;
            if (r.Dodge) r.Score += 42;
            if (r.Clash)
            {
                if (b.Mode == Motion.Recoil && a.Mode == Motion.Recoil)
                    r.Score += (b.Length-a.Length)*6;
                r.Score += a.Riposte > 0 ? 15 : 0;
            }
            if (r.Took && a.Stunned) r.Score-=120;
            // A whiff is particularly expensive with blood tears. Do not palm
            // off a speculative opener as good just because it moved us forward.
            if (ownAttack && !r.Started) r.Score-=45;
            if (ownAttack && !r.Hit && !r.Clash && !r.Parry) r.Score-=22;
            if (a.Hp <= 0) r.Score-=10000;
            if (b.Hp <= 0) r.Score+=10000;
            return r;
        }

        static int OpenWind(in Fighter a, Key key)
        {
            Key button=(key & Key.L)!=0 ? Key.L : (key & Key.K)!=0 ? Key.K : Key.J;
            Key dir=key & (Key.Left|Key.Right);
            int command=dir==0?0:dir==(a.Face>0?Key.Left:Key.Right)?-1:1;
            var route=a.Kit.Command(command,button,a.Charged);
            var skill=route!=Route.None ? MoveBook.Manual(route,0) : a.Kit.First(button);
            return a.Kit.GetMove(skill).Wind;
        }

        // Pick the strongest feasible opening, reacting to committed attack,
        // recoil, dodge or movement; exact reach rather than guessed ranges.
        Key Opening(in StrategyFrame m, Key front, Key back, bool threatening, out double score)
        {
            var a=m.Self; var b=m.Opponent;
            Key best=Key.None; score=double.NegativeInfinity;
            for (int i=0; i<(a.Transformed?4:6); i++)
            {
                Key k = i==0?Key.J : i==1?Key.K : i==2?Key.L :
                    i==3?back|Key.J : i==4?back|Key.K : front|Key.L;
                if (i==3 && (a.Transformed || a.Charged) && (a.Airborne || a.Stamina<a.Kit.Ultimate.Cost)) continue;
                if (i==3 && a.Transformed && !a.Charged) continue;
                if (!Fresh(a,k)) continue;
                if ((k & Key.K)!=0 && a.Stamina<10 || (k & Key.L)!=0 && a.Stamina<15) continue;
                int gap=Math.Abs(a.X-b.X);
                if (i==3 && a.Charged && !a.Transformed) continue; // Safe form change handled separately.
                if (gap>1200 && i!=3) continue;
                int horizon=OpenWind(a,k)+8;
                Probe p=Forecast(m,k,horizon);
                bool desperate = a.Hp < b.Hp && m.Remaining < 1200;
                bool chip = p.BlockedRival && p.LifeSwing>0 && desperate;
                if (!p.Started || (!p.Hit && !p.Clash && p.Score<0 && !chip)) continue;
                double v=p.Score;
                if(chip) v+=75+p.LifeSwing*1.5;
                if (p.Took) v-=60;
                if (b.Free && !b.Staggered && !b.Protected && a.Hp>b.Hp+80 && a.Riposte==0) v-=20;
                // An idle rival could still choose a parry. Don't invest a super
                // into a standing defender unless their action is committed.
                if (i==3 && a.Charged && a.Transformed)
                {
                    if (!p.Hit || b.Protected) continue;
                    if (b.Free || b.Length-b.Age<p.At+1 || (b.Attacking && b.CancelCost>0 && b.DodgeLock==0 && b.Stamina>=b.CancelCost)) continue;
                    v+=150;
                }
                if (b.Free && !b.Airborne && b.ParryLock<=OpenWind(a,k)+3 && !threatening && !b.Supplying) { if(b.Stamina>=8) v-=desperate ? 55 : a.Hp<b.Hp && m.Remaining<2400 ? 155 : 240; }
                if (b.Free && b.Mode!=Motion.Guard && b.Previous != Key.Special &&
                    !b.Airborne && !a.IsSuper && b.ParryLock==0 && !threatening)
                {
                    // Favor a fast, low-commitment opener over a leisurely startup.
                    v-=OpenWind(a,k)*1.8;
                }
                if (a.Transformed && (k & Key.L)!=0 && p.Hit && b.CanBeChained) v+=12;
                if (v>score) {score=v;best=k;}
            }
            return best;
        }

        // Explicitly tap the correct next beat. Attack input is released first,
        // even during hit stop; this avoids losing a chord on held buttons.
        Key Link(in StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            if (!a.Attacking || !a.Confirm || a.Move.Ender || !b.CanBeChained ||
                b.EscapeQueued || a.Age>=a.LinkEnd) return Key.None;
            if (a.Buffer!=Key.None) return Key.None;
            if ((a.Previous&Key.Attacks)!=0) return Key.None;
            if (m.Stop>3) return Key.None;
            if (a.ManualStep>0 && a.FullRoute) return Key.None;
            Key chosen=Key.None;
            Skill next=Skill.None;
            var fork = a.ManualStep==0 || a.ManualStep==1 ? a.Kit.Branch(a.Skill) : null;
            if (fork!=null && a.Stamina>=fork.Cost &&
                (!a.Airborne || Fight.CanAir(fork.Beats[1])))
            {
                chosen=fork.Chord;next=fork.Beats[1];
            }
            if (chosen==0 && a.ManualStep>0)
            {
                chosen=a.RouteKey;next=MoveBook.Manual(a.Manual,a.ManualStep);
            }
            if (chosen!=0)
            {
                // Delayed landing may make a ground-only finisher available.
                // Let the actual simulation determine whether the buffered press connects.
                var p = Forecast(m,chosen,a.Kit.GetMove(next).Wind+15);
                if (p.Hit) return chosen;
                if (a.Age < a.LinkEnd-2 && a.Airborne && !Fight.CanAir(next)) return 0;
                if (a.ManualStep>0 && p.Started) return chosen;
                if (a.ManualStep>0) return 0;
            }
            Key best=0;double score=double.NegativeInfinity;
            for(int i=0;i<3;i++)
            {
                Key k=i==0?Key.J:i==1?Key.K:Key.L;
                Skill s=a.Move.Chain(k);
                if (s==0 || (k!=a.RouteKey && a.Stamina<(i==0?5:i==1?10:15))) continue;
                if(a.Airborne && !Fight.CanAir(s)) continue;
                var p=Forecast(m,k,a.Kit.GetMove(s).Wind+15);
                if (!p.Hit) continue;
                double v=p.Score+(s==Skill.Silence?18:0);
                if(v>score){score=v;best=k;}
            }
            return best;
        }

        public Key Next(StrategyFrame m)
        {
            Fighter a=m.Self,b=m.Opponent;
            if (m.Over || m.Knockout || m.Training || m.Intro>0) return Key.None;
            Key front=Towards(a,b),back=Away(a,b);
            int d=Math.Abs(a.X-b.X);
            int wall=a.X<b.X?a.X-Fight.Left:Fight.Right-a.X;
            if(a.CanEscape(b) && !a.EscapeQueued &&
                (a.Load>=a.LoadLimit-50 || a.Hp<350 || (a.Transformed && !a.Charged) ||
                 (!a.Transformed && a.EnergyCount==1 && a.Hp<a.MaxHp/2)))
                return Fresh(a,Key.Guard)?Key.Guard:Key.None;

            if (a.Attacking)
            {
                if(a.Confirm && !a.Move.Ender) return Link(m);
                // Guard buffer is for defense upon leaving recovery, never to
                // erase our own active attack. A legal feint may avoid a clear loss.
                if(m.Stop==0 && b.Attacking && !b.Spent && b.Age < b.Move.Wind+b.Move.Active && !a.Confirm && a.CancelCost>0 &&
                    a.DodgeLock<=1 && a.Stamina>=a.CancelCost && (!a.Airborne || !a.AirDodgeUsed) &&
                    Fresh(a,Key.Dodge) && d<1000)
                {
                    var stand=Forecast(m,Key.None,Math.Min(18,b.Move.Wind-b.Age+5));
                    if(stand.Took && !stand.Hit)
                    {
                        var evade=Forecast(m,front|Key.Dodge,14);
                        if(evade.Score>stand.Score+40) return front|Key.Dodge;
                    }
                }
                if(a.Skill==Skill.BloodBurst && !a.Spent && a.ChargeTicks<16 &&
                    a.Age<a.Move.Wind-6 && b.Stunned && b.Length-b.Age>a.Move.Wind-a.Age+20)
                    return Key.L;
                return Key.None;
            }
            if(m.Stop>0) return Key.None;
            if(a.Stunned || a.Mode==Motion.Escape || a.JumpStart>0 || a.LandLag>1) return Key.None;
            if(!Ready(a)) return Key.None;

            bool incoming=b.Attacking && !b.Spent && !b.Transforming && b.Age < b.Move.Wind+b.Move.Active && d< b.Move.Reach+b.Move.Travel+480;
            // Read only the settled state; then choose a new guard press on the
            // actual timing window. Neutral forecast follows the committed blade.
            if(incoming)
            {
                int wind=Math.Max(1,b.Move.Wind-b.Age);
                if(wind<25 || d<950)
                {
                    var stand=Forecast(m,Key.None,Math.Min(30,wind+7));
                    if(stand.Took)
                    {
                        bool dodgeOk=a.DodgeLock<=1 && a.Stamina>=Fight.EvadeCost &&
                            (!a.Airborne||!a.AirDodgeUsed) && Fresh(a,Key.Dodge);
                        if(!a.Airborne && stand.At<=4 &&
                           (a.Mode!=Motion.Guard && a.ParryLock<=1 && Fresh(a,Key.Guard)))
                            return Key.Guard;

                        Key defense=Key.None;
                        double def=stand.Score;
                        if(!a.Airborne && stand.At<=6 && a.Stamina>=Fight.GuardCost)
                        {
                            var p=Forecast(m,Key.Guard,Math.Min(18,wind+6));
                            if(p.Score>def+10){def=p.Score;defense=Key.Guard;}
                        }
                        if(dodgeOk && stand.At<=10)
                        {
                            var f=Forecast(m,front|Key.Dodge,Math.Min(22,wind+11));
                            var r=Forecast(m,back|Key.Dodge,Math.Min(22,wind+11));
                            if(f.Score>def+15){def=f.Score;defense=front|Key.Dodge;}
                            if(r.Score>def+15){def=r.Score;defense=back|Key.Dodge;}
                        }
                        var counter=Opening(m,front,back,true,out double c);
                        if(counter!=Key.None && c>def+180 && !b.IsSuper) return counter;
                        if(defense!=0) return defense;
                        // Preserve a usable new guard press rather than holding
                        // guard too early and missing the perfect window.
                        if(stand.At>4 && !a.Airborne && a.ParryLock<=stand.At) return Key.None;
                        if(!a.Airborne && stand.At<=1) return Key.Guard;
                        return wall>170?back:Key.None;
                    }
                    // A committed slash that misses can be punished immediately.
                    var punish=Opening(m,front,back,true,out double c2);
                    if(punish!=0 && c2>75) return punish;
                    if(wind<=8) return Key.None;
                }
            }

            if(a.Charged && !a.Transformed && !a.Airborne && a.JumpStart==0 && a.LandLag<=1 &&
                Fresh(a,Key.J) && !incoming)
                return back|Key.J;

            // Shield replaces a large amount of effective HP. Recharge while
            // the opponent is far away, not while an active blade can interrupt.
            if(a.CanResupply && !a.Airborne && a.LandLag<=1 && !incoming && !b.Staggered &&
                (a.ResupplyTicks>0 ? d>650 : d>1120) &&
                (a.SpecialUsed==false || a.ResupplyTicks>0))
                return Key.Special | (wall>15?back:Key.None);
            if(a.CanResupply && a.SpecialUsed && !incoming && d>1100) return Key.None;

            if(b.Protected && b.Protection>7)
                return d>700?front:Key.None;

            if(d<1250)
            {
                Key best=Opening(m,front,back,false,out double val);
                // A visible recovery is more trustworthy than speculative
                // pressure. A hit after a parry earns a full manual route.
                double threshold=b.Free?65:30;
                if(a.Hp>b.Hp+80 && b.Free && a.Riposte==0) threshold+=35;
                if(a.Shield==0 && a.Hp<=90 && b.Free) threshold+=60;
                if(a.Hp<b.Hp && m.Remaining<1200) threshold-=35;
                if(b.Staggered || a.Riposte>0) threshold-=20;
                if(best!=0 && val>threshold) return best;
            }

            // If the two bodies occupy distinct floors, change levels only when
            // horizontal proximity offers a useful attack. A grounded parry is
            // preferable to jumping at every threat.
            if(a.OnPlatform && !b.Airborne && !b.OnPlatform && d<750 && Fresh(a,Key.Down))
                return Key.Down;
            if(b.OnPlatform && !a.OnPlatform && !a.Airborne && d<700 && Fresh(a,Key.Jump))
                return front|Key.Jump;
            if(a.Airborne) return d>300?front:Key.None;

            bool ahead=a.Hp>b.Hp+45;
            bool safeLead=a.Hp>b.Hp+120 && m.Remaining<1200;
            if(!incoming && !b.Staggered && (safeLead || (a.CanResupply && !b.Free) ||
                (ahead && a.Stamina<32))) return wall>40 && d<1350?back:Key.None;
            if(!incoming && a.CanResupply && wall>40 && d<1150 && b.Free) return back;
            if(!incoming && a.Stamina<18 && !b.Staggered && d<600)
                return wall>90?back:Key.None;
            if(b.Mode==Motion.Guard && b.Stamina>=8 && a.Hp>=b.Hp && d<650)
                return wall>120?back:Key.None;
            if(b.Staggered && d>650 && a.Stamina>=Fight.DashCost+10 && !a.Airborne && a.Free)
            {
                // Fresh tap, release, tap again inside the actual dash window.
                if((a.Previous&front)!=0 && a.TapTime>2) return Key.None;
                return front;
            }
            if(d>355 || b.Supplying) return front;
            // Keep our parry key released and accumulate stamina. The next
            // visible swing is an opportunity to earn meter and a punish.
            return Key.None;
        }
    }
}

