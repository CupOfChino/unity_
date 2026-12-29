using System;

namespace Duel.Core
{
    // Dot's independent entry: a deterministic, receding-horizon controller.
    // All lookahead uses value copies of the completed StrategyFrame; no live match,
    // opponent strategy, non-public input, clocks, or shared mutable bot state.
    public sealed class DotVal : IDuelStrategy
    {
        const Key AttackKeys = Key.J | Key.K | Key.L;
        const Key DirectionKeys = Key.Left | Key.Right;
        bool initialized, first;
        int opponentParries, lastRecoilFrame = -100, lastFeint = -100;
        readonly Key[] choices = new Key[16];

        public Key Next(StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            if (!initialized)
            {
                initialized=true; first=a.X<b.X;
            }
            if(m.Over || m.Knockout || m.Training || m.Intro>0) return Key.None;
            Key front=a.X<b.X?Key.Right:Key.Left, back=front==Key.Right?Key.Left:Key.Right;
            int gap=Math.Abs(a.X-b.X), wall=front==Key.Right?a.X-Fight.Left:Fight.Right-a.X;
            if(a.Mode==Motion.Recoil && a.Length==24 && m.Frame-lastRecoilFrame>40)
            {
                lastRecoilFrame=m.Frame;
                opponentParries++;
            }
            bool cautious=opponentParries>=1;

            if (a.CanEscape(b))
            {
                // A fourth/fifth hit, or an incoming finisher, is worth one stock.
                // Never spend it on a route that is already over.
                if (b.ManualStep>0 || b.Chasing || a.Hp<1100 || a.Load>430)
                    return (a.Previous&Key.Guard)==0?Key.Guard:Key.None;
            }
            if(m.Stop>0) return Key.None;

            if(a.Attacking)
            {
                if(a.Confirm && !a.Move.Ender && b.CanBeChained)
                    return Combo(m);
                // A reactive parrier must commit before the blade lands. Feint into
                // an ordinary legal dodge when it has already entered its perfect
                // guard window; its lock persists while we reposition.
                if(a.CancelCost>0 && !a.Spent && a.Age<a.Move.Wind &&
                    b.Mode==Motion.Guard && b.Perfect && b.Age<5 && a.DodgeLock<=1 &&
                    (!a.Airborne||!a.AirDodgeUsed) && a.Stamina>=a.CancelCost-(a.EyeHot?0:5) &&
                    (a.Previous&Key.Dodge)==0)
                {
                    lastFeint=m.Frame;
                    return front|Key.Dodge;
                }
                // Cancel a genuinely doomed commitment (not every whiff).
                if(!a.Spent && b.Attacking && !b.Spent && a.CancelCost>0 &&
                    a.DodgeLock<=1 && (!a.Airborne || !a.AirDodgeUsed) &&
                    a.Stamina>=a.CancelCost-(a.EyeHot?0:5) &&
                    (a.Previous&Key.Dodge)==0)
                {
                    var stay=Trial(m,Key.None,0,15);
                    if(stay.Injury>8)
                    {
                        var evade=Trial(m,front|Key.Dodge,0,15);
                        var retreat=Trial(m,back|Key.Dodge,0,15);
                        if(Math.Max(evade.Value,retreat.Value)>stay.Value+18)
                            return evade.Value>=retreat.Value?front|Key.Dodge:back|Key.Dodge;
                    }
                }
                return Key.None;
            }

            if (a.Stunned || a.Staggered || a.Mode==Motion.Escape) return Key.None;
            if(a.JumpStart>0) return gap>330?front:Key.None;
            if(a.Mode==Motion.Evade && !a.EarlyCounter) return Key.None;

            bool ready=a.Free || a.EarlyCounter || (a.Mode==Motion.Dash && a.Age>=2);
            int recovery=ready?0:Math.Max(0,a.Length-a.Age);
            if(!ready && recovery>5) return Key.None;
            if(a.LandLag>1) return gap>400?front:Key.None;

            // Threat prediction uses exact engine geometry, including actual boosted
            // wind-up, opposing travel, air arc, wall constraints and whiff direction.
            bool committed=b.Attacking && !b.Spent && !b.Transforming;
            int danger=99;
            if(committed && gap<Math.Max(1250,b.Move.Reach+b.Move.Travel+400))
            {
                var hold=Trial(m,Key.None,0,26);
                danger=hold.Contact<0?99:hold.Contact;
                if(hold.Injury>0 && danger<=5 && !a.Airborne && ready &&
                    a.ParryLock<=1 && a.Mode!=Motion.Guard && (a.Previous&Key.Guard)==0)
                {
                    var defend=Trial(m,Key.Guard,0,15);
                    if(defend.Parry) return Key.Guard;
                }
                // Don't pre-hold guard outside its five-frame perfect window.
                if(hold.Injury>0 && danger>5 && danger<14 && !a.Airborne && a.ParryLock<=1 &&
                    a.Mode!=Motion.Guard && recovery<=danger-3 && a.Riposte==0)
                {
                    // A guaranteed counter-hit is still better than waiting, if
                    // acceleration or an existing lunge reaches before their edge.
                    Key quick=BestAttack(m,front,back,0,18,out double quickScore);
                    if(quick!=0 && quickScore>90) return quick;
                    return Key.None;
                }
            }

            // Never attack invulnerability; use the protected period to replenish.
            if(b.Protected && gap<1000 && !committed)
            {
                if(ready && a.Free && !a.Airborne && a.CanResupply && a.Ammo<=3 && gap>560)
                    return Supply(a,back,wall);
                return gap<420 && wall>100 ? back : Key.None;
            }

            bool dangerSoon=committed && danger<=8;
            if(!ready)
            {
                if(dangerSoon && !a.Airborne && a.Stamina>=Fight.GuardCost)
                    return Key.Guard;
                if(recovery<=4 && b.Attacking && b.Spent && gap<900 && !b.Protected)
                {
                    Key punch=BestAttack(m,front,back,0,25,out double value);
                    if(value>30) return punch;
                }
                return Key.None;
            }

            if(a.Free && !a.Airborne && a.JumpStart==0 && !dangerSoon && !b.Staggered &&
                a.CanResupply && (a.ResupplyTicks>0 || (a.Ammo<=2 && gap>1120)))
            {
                int left=PlatformEffects.ReloadTime-a.ResupplyTicks;
                bool safe=gap>900+Math.Max(0,left-14)*12 ||
                    (a.ResupplyTicks>0 && gap>850 && !committed);
                if(safe) return Supply(a,back,wall);
            }

            // Preserve a clean lead at the bell, but don't run from a stagger bonus.
            bool lead=a.Hp>b.Hp+Math.Max(25,a.Burn*10) && m.Remaining<900;
            if(lead && !dangerSoon && !b.Staggered && b.Free && wall>420 && gap>550)
                return back;

            // At long range there is no credible opener without a riposte.
            int reach=a.Riposte>0?1250:780;
            if(gap>reach && !dangerSoon)
            {
                if(a.OnPlatform && b.Y<a.Y-180 && gap<1250 && (a.Previous&Key.Down)==0) return Key.Down;
                if(!a.Airborne && a.Free && b.Y>a.Y+210 && gap<1320 &&
                    (a.Previous&Key.Jump)==0) return Key.Jump|front;
                if(a.Stamina<26 && a.Hp>=b.Hp && wall>300 && gap>1080) return Key.None;
                return front;
            }

            if(a.OnPlatform && b.Y<a.Y-210 && !dangerSoon && !b.Staggered && (a.Previous&Key.Down)==0)
                return Key.Down;
            if(!a.Airborne && a.Free && b.OnPlatform && b.Y>a.Y+210 &&
                gap<830 && (a.Previous&Key.Jump)==0 && !dangerSoon)
                return front|Key.Jump;

            // Repeated perfect parries reveal a counter-oriented adversary. Do
            // not donate more long recovery. Invite their opener and counter it;
            // when behind, probe with a cancelable heavy instead of stalling.
            if(cautious && b.Free && !dangerSoon && !b.Staggered && a.Free && !a.Airborne)
            {
                bool leading=a.Hp>=b.Hp;
                if(b.Mode==Motion.Guard && !b.Perfect && b.ParryLock>8 && gap<540 && a.Stamina>=12 && (a.Previous&Key.K)==0)
                    return a.Ammo>0 && (a.Previous&Key.Special)==0?Key.K|Key.Special:Key.K;
                if(gap>=445) return front;
                if(!leading && a.Stamina>=39 && a.DodgeLock<=1 && m.Frame-lastFeint>45 &&
                    (a.Previous&AttackKeys)==0 && gap<445)
                    return Key.L;
                // A guard with a spent parry cannot punish a stationary target.
                if(leading && gap<280 && wall>300 && a.ParryLock>0) return back;
                if(a.Stamina>=12 && gap<340 && !leading && m.Frame-lastFeint<35 && b.ParryLock>2 &&
                    (a.Previous&AttackKeys)==0) return Key.J|(a.Ammo>0 && (a.Previous&Key.Special)==0?Key.Special:Key.None);
                return Key.None;
            }

            // Known recovery / hit-stun, new offense, or a committed live blade.
            // A local forecast evaluates possible legal inputs, not the other bot.
            int profile=committed||!b.Free||b.Mode==Motion.Idle?0:1;
            if(b.Mode==Motion.Guard) profile=2;
            Key strike=BestAttack(m,front,back,profile,27,out double strikeScore);

            if(dangerSoon)
            {
                var idle=Trial(m,Key.None,0,18);
                Key best=Key.None;
                double value=idle.Value;
                if(strike!=0 && strikeScore>value) {best=strike;value=strikeScore;}
                if(!a.Airborne && (a.Stamina>=8 || a.ParryLock<=1))
                {
                    // If already holding guard, an imminent hit still merits blocking.
                    var g=Trial(m,Key.Guard,0,19);
                    if(g.Value>value) {best=Key.Guard;value=g.Value;}
                }
                if(a.DodgeLock<=1 && (!a.Airborne || !a.AirDodgeUsed) &&
                    a.Stamina>=(a.EyeHot?20:15) && (a.Previous&Key.Dodge)==0)
                {
                    var f=Trial(m,front|Key.Dodge,0,22);
                    var r=Trial(m,back|Key.Dodge,0,22);
                    if(f.Value>value) {best=front|Key.Dodge;value=f.Value;}
                    if(r.Value>value) {best=back|Key.Dodge;value=r.Value;}
                }
                if(best!=0 || idle.Injury>0) return best;
            }

            if(strike!=0 && strikeScore>(b.Staggered?0:b.Free?15:10))
                return strike;

            if(a.Free && !a.Airborne && a.CanResupply && a.Ammo<=1 &&
                !committed && gap>900 && wall>240) return Supply(a,back,wall);

            // Slow footwork, not costly attacks, when the opponent is evasive or
            // currently defending. A forward step forces a decision at blade range.
            if(a.Mode==Motion.Guard) return Key.None;
            if(a.EarlyCounter && a.RabbitTime>0 && gap>320 && gap<950)
            {
                if((a.Previous&Key.J)==0 && strikeScore>0) return Key.J;
                return Key.None;
            }
            if(a.Stamina<14 && !dangerSoon && !b.Staggered && wall>190 && a.Hp>=b.Hp)
                return back;
            if(a.Airborne) return gap>300?front:Key.None;

            if(committed && !b.Spent)
            {
                // Safely give the attack a target only when the parry is ready.
                if(danger==99 && gap>510 && a.ParryLock<=1 && a.Stamina>=8)
                    return front;
                if(danger==99 && gap>780) return front;
                return Key.None;
            }
            if(b.Staggered || b.Stunned || b.Mode==Motion.Recoil)
                return gap>280?front:Key.None;
            if(gap>330) return front;
            // When behind we must contest a defensive opponent rather than wait
            // indefinitely. Even a blocked heavy chips and pressures stamina.
            if (b.Mode==Motion.Guard && b.ParryLock>7 && a.Stamina>=18 && (a.Previous&Key.K)==0 && a.Hp<=b.Hp)
                return a.Ammo>0 && (a.Previous&Key.Special)==0?Key.K|Key.Special:Key.K;
            if(!a.Airborne && a.Free && a.Hp>b.Hp && wall>240 && gap<295 && a.ParryLock>4)
                return back;
            return Key.None;
        }

        static Key Supply(in Fighter a,Key back,int wall)
        {
            if(a.ResupplyTicks==0 && (a.Previous&Key.Special)!=0) return Key.None;
            return (wall>35?back:Key.None)|Key.Special;
        }

        Key Combo(StrategyFrame m)
        {
            var a=m.Self;
            if(a.Age<a.Move.Wind+3 || a.Age>=a.LinkEnd) return Key.None;
            Key input=Key.None;
            Skill next=Skill.None;
            if(a.ManualStep>0)
            {
                if(a.FullRoute) return Key.None;
                input=a.RouteKey; next=MoveBook.Manual(a.Manual,a.ManualStep);
            }
            else if(a.Skill==Skill.Sweep && a.Stamina>=15 && !a.Airborne)
            {
                input=Key.K|Key.L; next=Skill.Thrust;
            }
            else if(a.Skill==Skill.Point && a.Stamina>=10)
            {
                input=Key.J|Key.K; next=Skill.Twin;
            }
            else if(a.Skill==Skill.Cut && a.Stamina>=10)
            {
                input=Key.K; next=Skill.Point;
            }
            else
            {
                // Follow the least costly available legal chain; prefer a finisher.
                Key best=Key.None;
                int score=int.MinValue;
                foreach(var k in new[]{Key.J,Key.K,Key.L})
                {
                    Skill s=a.Move.Chain(k);
                    int cost=k==a.RouteKey?0:k==Key.J?5:k==Key.K?10:15;
                    if(s==Skill.None || cost>a.Stamina || (a.Airborne&&!Fight.CanAir(s))) continue;
                    var move=a.Kit.GetMove(s);
                    int n=move.Multiplier/100+(move.Ender?35:0)-cost*3;
                    if(n>score) {best=k;score=n;next=s;}
                }
                input=best;
            }
            if(input==Key.None || next==Skill.None) return Key.None;
            if(a.Airborne && !Fight.CanAir(next)) return Key.None;
            if((a.Previous&AttackKeys)!=0) return Key.None;
            // Gunblade rounds have 30 pp value, and an accelerated final blow
            // gives a safer recovery window. Save rounds when a lighter link suffices.
            bool boost=a.Ammo>0 && (a.Previous&Key.Special)==0 &&
               (next==Skill.Thrust||next==Skill.Volley||next==Skill.Twin||next==Skill.Execute||
                next==Skill.Pierce && a.Skill==Skill.Point ||
                a.Kit.GetMove(next).Ender && (a.Ammo>=2 || a.Manual==Route.Execution));
            return input|(boost?Key.Special:Key.None);
        }

        Key BestAttack(StrategyFrame m,Key front,Key back,int profile,int horizon,out double value)
        {
            var a=m.Self; var b=m.Opponent;
            value=double.NegativeInfinity;
            Key best=Key.None;
            if(b.Protected || a.Staggered || a.Mode==Motion.Escape) return best;
            int gap=Math.Abs(a.X-b.X);
            int count=0;
            if((a.Previous&AttackKeys)==0)
            {
                choices[count++]=Key.J;
                if(a.Stamina>=10) choices[count++]=Key.K;
                if(a.Stamina>=15) choices[count++]=Key.L;
                if(a.Ammo>0 && (a.Previous&Key.Special)==0)
                {
                    choices[count++]=Key.J|Key.Special;
                    if(a.Stamina>=10) choices[count++]=Key.K|Key.Special;
                    if(a.Stamina>=15) choices[count++]=Key.L|Key.Special;
                }
                // Cut-ins reset input buffers on both sides; only use a super on
                // a real punish, never against a freely reacting defender.
                if(a.Charged && a.Stamina>=20 && !a.Airborne && !b.Free &&
                    (!b.Staggered && (b.Spent||b.Mode==Motion.Recoil||b.CanBeChained)) && gap<1100)
                {
                    choices[count++]=back|Key.J;
                    if(a.Ammo>0 && (a.Previous&Key.Special)==0) choices[count++]=back|Key.J|Key.Special;
                }
            }
            for(int i=0;i<count;i++)
            {
                Key k=choices[i];
                bool super=(k&DirectionKeys)!=0;
                var t=Trial(m,k,profile,horizon);
                if(!t.Hit && !t.Blocked && !t.Clash && !t.Parry) continue;
                double v=t.Value;
                if(profile==1 && !super)
                {
                    // Plausible retreat is important when the enemy has space.
                    var alternate=Trial(m,k,3,horizon);
                    v=v*.76 + Math.Min(v,alternate.Value)*.24;
                }
                // Against proven parriers, reject a purported punish which
                // actually leaves enough time to recover and raise a fresh guard.
                if(opponentParries>0 && !b.Free && !b.Airborne && !b.Staggered &&
                    t.Hit && (b.Spent||b.Mode==Motion.Recoil||b.Mode==Motion.Block) &&
                    b.Length-b.Age<t.Contact && b.ParryLock<=t.Contact) v-=105;
                if(super && !t.Hit) continue;
                if(t.Hit && super) v+=500;
                if(v>value) {value=v;best=k;}
            }
            return best;
        }

        struct Result
        {
            public double Value;
            public int Injury, Contact;
            public bool Hit, Blocked, Clash, Parry;
        }

        // Enemy forecast policies: 0 hold/recover a committed move, 1 move to
        // engage, 2 persist in its shown guard, 3 step back. No access to its bot.
        static Key Forecast(in Fighter foe,in Fighter me,int profile,int tick)
        {
            if(foe.Attacking)
            {
                if(foe.Skill==Skill.BloodBurst && foe.ChargeTicks>0 && (foe.Previous&Key.L)!=0 && foe.ChargeTicks<16)
                    return Key.L;
                return Key.None;
            }
            if(!foe.Free && !foe.EarlyCounter) return Key.None;
            if(foe.Airborne) return Key.None;
            Key forward=foe.X<me.X?Key.Right:Key.Left;
            if(profile==2) return Key.Guard;
            if(profile==3) return forward==Key.Right?Key.Left:Key.Right;
            if(profile==1 && Math.Abs(me.X-foe.X)>Fight.Gap+40) return forward;
            return Key.None;
        }

        Result Trial(StrategyFrame frame,Key key,int profile,int horizon)
        {
            // Construct a private value snapshot (P1/P2 order follows original seating).
            var a0=frame.Self; var b0=frame.Opponent;
            var sim=new Match {
                P1=first?a0:b0, P2=first?b0:a0, Frame=frame.Frame, Remaining=frame.Remaining,
                Platforms=frame.Platforms, Stop=frame.Stop, Intro=frame.Intro,
                IntroSide=first?frame.IntroSide:-frame.IntroSide
            };
            var result=new Result{Contact=-1};
            bool isAttack=(key&AttackKeys)!=0;
            bool isGuard=(key&Key.Guard)!=0;
            bool movement=!isAttack && !isGuard && (key&Key.Dodge)==0;
            int effective=0, real=0;
            // Freeze/intro frames do not consume the forecasting horizon.
            while(effective<horizon && real<horizon+110 && !sim.Over)
            {
                var a=first?sim.P1:sim.P2; var b=first?sim.P2:sim.P1;
                Key self=real==0?key:isGuard?Key.Guard:movement?key:Key.None;
                Key foe=Forecast(b,a,profile,effective);
                if(sim.Intro>0){self=Key.None;foe=Key.None;}
                if(sim.Stop==0 && sim.Intro==0) effective++;
                var f=first?Fight.Step(ref sim,self,foe):Fight.Step(ref sim,foe,self);
                real++;
                bool ours=first?f.Source>0:f.Source<0;
                if(f.Kind==Contact.Clash)
                {
                    result.Clash=true;
                    result.Contact=effective;
                    result.Value+=f.Source==0?17:ours?65:-32;
                    break;
                }
                if(f.Kind==Contact.Parry)
                {
                    result.Contact=effective;
                    if(!ours){result.Parry=true;result.Value+=125;} else result.Value-=145;
                    break;
                }
                if(f.PerfectDodges!=0)
                {
                    bool escaped=(f.PerfectDodges&(first?1:2))!=0;
                    if(escaped) {result.Value+=105;result.Contact=effective;break;}
                    result.Value-=48;
                }
                if(f.Kind==Contact.Hit || f.Kind==Contact.Block || f.Kind==Contact.Break)
                {
                    result.Contact=effective;
                    if(ours)
                    {
                        result.Blocked=f.Kind==Contact.Block;
                        result.Hit=!result.Blocked;
                        if(result.Hit)
                        {
                            var hit=first?sim.P1:sim.P2;
                            // An opener that confirms a route is worth more than a
                            // one-off poke, unless the victim is already staggered.
                            result.Value+=hit.Move.Ender?32:b0.Staggered?30:110;
                            if(hit.Skill==Skill.Sweep || hit.Skill==Skill.Point) result.Value+=24;
                            if(hit.Skill==Skill.Hare) result.Value+=15;
                            if(f.Armored) result.Value-=100;
                        }
                    }
                    else result.Value-=f.Kind==Contact.Block?10:80;
                    break;
                }
                if(isAttack && real>=3 && a.Free && a.Buffer==0 && !a.Attacking) break;
            }
            var af=first?sim.P1:sim.P2; var bf=first?sim.P2:sim.P1;
            result.Injury=Math.Max(0,a0.Hp-af.Hp);
            result.Value+=(b0.Hp-bf.Hp)*1.20+(b0.Shield-bf.Shield)*0.82
                -(a0.Hp-af.Hp)*2.0-(a0.Shield-af.Shield)*1.0;
            result.Value+=(af.Stamina-a0.Stamina)*.65-(bf.Stamina-b0.Stamina)*.32;
            result.Value+=(af.EnergyUnits-a0.EnergyUnits)*.004-(bf.EnergyUnits-b0.EnergyUnits)*.0015;
            result.Value+=(af.Ammo-a0.Ammo)*12;
            result.Value+=(bf.Load-b0.Load)*.12-(af.Load-a0.Load)*.2;
            if(bf.Hp==0) result.Value+=4000;
            if(af.Hp==0) result.Value-=6000;
            return result;
        }
    }
}
