#define DUL9
using System;

namespace Duel.Core.Defenders
{
    public sealed class DotBossVerg : IDuelStrategy
    {
        readonly int[] remaining = new int[13];
        int clashRun, lastEnemyHp, lastEnemyFrame=-1;
        int failRun, lastStart=-999, ownAttackHits, lastRecoilLength;
        Motion lastMode, lastEnemyMode;
        int lastHitTime=-999, lastBlockTime=-999;
        int guardBias, dodgeBias, lastSeenDodge=-999;
        int refillDash, chaseDash, backDodgeBias, backSeen=-999, retreatBias;
        Key outKey;
        static int Clamp(int x,int lo,int hi)=>Math.Max(lo,Math.Min(hi,x));
        static Key Direction(int d)=>d>0?Key.Right:Key.Left;
        Key Send(Key k) { outKey=k;return k; }
        Key Fresh(Key k)
        {
            Key buttons=k&(Key.Attacks|Key.Dodge|Key.Guard|Key.Special|Key.Jump|Key.Down);
            if((outKey&buttons)==buttons && buttons!=0) return Send(Key.None);
            return Send(k);
        }

        static int Travel(in Fighter b,int start,int end)
        {
            if(!b.Attacking || b.Chasing || b.IsSuper && b.Manual==Route.Baptism)return 0;
            int wind=b.Move.Wind, midpoint=wind/2, n=Math.Max(1,wind-midpoint);
            int mag=b.Move.Travel+(b.Lunging?370:0);
            return (Clamp(end-midpoint,0,n)-Clamp(start-midpoint,0,n))*mag/n*b.Face;
        }
        static int PredictX(in Fighter b,int ticks)
        {
            int x=b.X;
            if(b.Mode==Motion.Dash)
                x+=b.Direction*Fight.DashSpeed*(100+b.Speed)/100*Math.Min(ticks,Math.Max(0,b.Length-b.Age));
            else if(b.Mode==Motion.Evade && b.Direction!=b.Face && !b.Crossed) x+=b.Direction*38*Math.Min(ticks,Math.Max(0,11-b.Age));
            else if(b.Mode==Motion.Walk)
                x+=b.Direction*(b.Airborne?25:b.Supplying?12:b.Direction!=b.Face?Fight.BackSpeed:b.Running?Fight.RunSpeed:Fight.WalkSpeed)*(100+b.Speed)/100*ticks;
            else if(b.Attacking)
                x+=Travel(b,b.Age,b.Age+ticks);
            if(b.Drift.Moving)
            {
                var drift=b.Drift;
                for(int i=0;i<ticks;i++)x+=drift.Next();
            }
            return Clamp(x,Fight.Left,Fight.Right);
        }
        static int PredictY(in Fighter b,int ticks,bool platforms)
        {
            if(!b.Airborne)return b.Y;
            int y=b.Y+b.SpeedY*ticks-486*ticks*(ticks+1)/400;
            if(platforms && b.Y>340 && b.SpeedY<=0 && Fight.AbovePlatform(b.X))return Math.Max(340,y);
            return Math.Max(0,y);
        }
        static bool AirLink(in Fighter a,Skill s)=>s!=Skill.None && (!a.Airborne||Fight.CanAir(s));

        Key Chain(in StrategyFrame m)
        {
            var a=m.Self;
            if(a.Skill==Skill.BloodBurst&&!a.Spent)
            {
                // Only charge against confirmed stun, never extend the wind-up against a free enemy.
                // Uncharged continuation guarantees that the preceding stun covers the last wind-up.
                return Send(Key.None);
            }
            bool ready=a.Confirm;
#if DUL9
            if(a.IsSuper && !a.IsRien && !a.FullRoute) ready=a.LinkReady;
#endif
            if(!ready||a.Move.Ender||a.FullRoute)return Send(Key.None);
            if(a.Buffer!=Key.None && a.BufferTime>=Math.Max(1,a.Move.Wind+4-a.Age))return Send(Key.None);
            Key k=Key.None;Skill next=Skill.None;
            if(a.ManualStep>0)
            {
                if(a.Manual==Route.InternalBleed&&a.ManualStep==1 && a.Stamina>=15)
                {
                    // Blind blood is more valuable against active opponents; same form is immune.
                    if(m.Opponent.Role!=Role.Verg||!m.Opponent.Transformed)
                    {k=Key.K;next=Skill.BloodNeedles;}
                }
                if(k==Key.None){k=a.RouteKey;next=MoveBook.Manual(a.Manual,a.ManualStep);}
            }
            else if(a.Skill==Skill.Scorch && a.Stamina>=10 && !a.Airborne)
            {k=Key.K|Key.L;next=Skill.Reprise;}
            else if(a.Skill==Skill.Scorch || a.Skill==Skill.Reverse)
            {k=Key.J;next=a.Move.Light;}
            else if(a.Skill==Skill.Flow||a.Skill==Skill.Dive||a.Skill==Skill.Burn)
            {
                // A three-hit normal sequence is better than one expensive tap; pick same-button when exhausted.
                k=a.Stamina>=5?Key.J:a.RouteKey;
                next=a.Move.Chain(k);
            }
            else {k=a.RouteKey;next=a.Move.Chain(k);}
            if(!AirLink(a,next))
            {
                if(a.ManualStep>0)return Send(Key.None);
                k=Key.J;next=a.Move.Light;
                if(!AirLink(a,next)){k=Key.K;next=a.Move.Heavy;}
                if(!AirLink(a,next))return Send(Key.None);
            }
            if(a.Age<=a.LinkEnd && a.Age>=a.Move.Wind-1)return Fresh(k);
            return Send(Key.None);
        }

        public Key Next(StrategyFrame m)
        {
            var a=m.Self;var b=m.Opponent;
            if(m.Over||m.Knockout)return Send(Key.None);
            int lag=m.Frame-m.OpponentFrame;
            int effective=lag;
            if(m.Frame>=lag&&lag>0)
                effective=Clamp(remaining[m.OpponentFrame%13]-m.Remaining,0,lag);
            remaining[m.Frame%13]=m.Remaining;
            int now=5940-m.Remaining;
            int projected=PredictX(b,effective), gap=Math.Abs(projected-a.X);
            int side=projected>a.X?1:-1;
            if(Math.Abs(b.X-a.X)<Fight.Gap+50) {side=a.Face; gap=Math.Max(Fight.Gap,gap);}
            var front=Direction(side);var back=Direction(-side);var facedBack=Direction(-a.Face);
            int age=b.Age+effective;
            int by=PredictY(b,effective,m.Platforms);
            int height=by-a.Y;
            int remainingAttack=b.Attacking?b.Length-age:0;
            bool near=Math.Abs(height)<200;
            bool enemyCommitted=b.Attacking&&!b.Transforming&&age<b.Length;
            bool enemyRecovering=enemyCommitted&&(b.Spent||age>=b.Move.Wind+b.Move.Active);
            bool enemySuper=b.IsSuper&&!b.Transforming;
            bool approach=b.Mode==Motion.Walk&&b.Direction==-side||b.Mode==Motion.Dash&&b.Direction==-side;
            int futureGap= (PredictX(b,effective+9)-a.X)*side;
            bool away=b.Mode==Motion.Walk&&b.Direction==side||b.Mode==Motion.Dash&&b.Direction==side;
            int room=side>0?a.X-Fight.Left:Fight.Right-a.X;
            if(a.Mode==Motion.Attack&&lastMode!=Motion.Attack)
            {lastStart=now;ownAttackHits=0;}
            if(a.Confirm) {ownAttackHits=1;clashRun=0;failRun=0;}
            if(lastMode==Motion.Attack&&a.Mode!=Motion.Attack&&ownAttackHits==0)
            {
                if(a.Mode==Motion.Recoil)clashRun++;
                else failRun++;
            }
            if(a.Mode==Motion.Block&&lastMode!=Motion.Block) {lastBlockTime=now;clashRun=0;failRun=0;}
            if(a.Mode==Motion.Recoil&&lastMode!=Motion.Recoil)lastRecoilLength=a.Length;
            if(b.Hp<lastEnemyHp&&m.Frame>0)lastHitTime=now;
            if(m.OpponentFrame!=lastEnemyFrame)
            {
                guardBias=Clamp(guardBias+(b.Mode==Motion.Guard?3:b.Mode==Motion.Block?(b.IsRien?1:3):b.Attacking?-3:-1),0,135);
                if(b.Mode==Motion.Evade&&lastEnemyMode!=Motion.Evade)
                {
                    dodgeBias=Math.Min(5,dodgeBias+1);lastSeenDodge=now;
                    if(b.Direction!=b.Face){backDodgeBias=Math.Min(6,backDodgeBias+1);backSeen=now;}
                    else backDodgeBias=Math.Max(0,backDodgeBias-1);
                }
                else if(now-lastSeenDodge>220&&dodgeBias>0){dodgeBias--;lastSeenDodge=now;}
                if(now-backSeen>180&&backDodgeBias>0){backDodgeBias--;backSeen=now;}
                retreatBias=Clamp(retreatBias+((b.Mode==Motion.Walk||b.Mode==Motion.Dash)&&b.Direction!=b.Face?2:b.Attacking?-2:-1),0,140);
                lastEnemyMode=b.Mode;lastEnemyFrame=m.OpponentFrame;
            }
            lastMode=a.Mode;
            lastEnemyHp=b.Hp;
            int lead=a.Hp-b.Hp;
            bool guardedRival=guardBias>=65;
            bool dodgingRival=dodgeBias>=2;
            bool retreatingMirror=b.Role==Role.Verg&&(retreatBias>=78||backDodgeBias>=3);
            bool likelyDodge=dodgingRival&&b.DodgeLock<=effective&&near&&gap<760&&b.Stamina>=20;
            bool conserve=lead>75 && (m.Remaining<1800||!b.IsRien&&(failRun>=2||clashRun>=2||a.Shield==0||guardedRival));
            if(retreatingMirror&&lead>15)conserve=true;
            bool hurt=a.Hp<400; bool pushQuiet=b.Role==Role.Verg&&lead>=0&&now-Math.Max(lastHitTime,lastStart)>550&&(a.Hp>1500||lead>650&&a.Hp>600)&&m.Remaining>300&&guardBias>70; if(pushQuiet)conserve=false;
            if(m.Unmask>0)return Send(Key.None);
            if(m.Intro>0)
            {
                // Preserve fresh press for the cut-in's final frames.
                if(m.IntroSide<0&&m.Intro<=2&&!a.Airborne&&!a.Attacking&&a.Stamina>=8)return Send(Key.Guard);
                return Send(Key.None);
            }
            if(a.Stunned)
            {
                // The delayed foe may not reveal current combo. Attempt legal escape only if already hurt.
                if(a.EscapeReady&&(!a.Charged||a.Hp<900)&&(a.CanEscape(b)||a.StunTicks>40))
                    return Fresh(Key.Guard);
                return Send(Key.None);
            }
            if(a.Mode==Motion.Escape||a.Staggered)return Send(Key.None);
            if(a.Attacking)return Chain(m);
            if(m.Stop>0)return Send(Key.None);

            // An actual guard/recoil state tells us more than the delayed opponent.
            bool afterBlock=a.Mode==Motion.Block;
            bool afterRecoil=a.Mode==Motion.Recoil;
            bool canBuffer=(afterBlock||afterRecoil)&&a.Length-a.Age<=2;
            if((afterBlock||afterRecoil)&&!canBuffer)return Send(Key.None);
            if(a.Mode==Motion.Evade&&!a.EarlyCounter&&a.Length-a.Age>2)return Send(Key.None);
            if(!a.Free&&!a.EarlyCounter&&!canBuffer&&a.Mode!=Motion.Dash)return Send(Key.None);
            if(a.JumpStart>0||a.LandLag>0)return Send(front); if(pushQuiet&&a.Free&&!a.Airborne&&!enemyCommitted&&near&&!b.Protected&&a.Stamina>=15){if(gap<350)return Fresh(Key.J); if(gap<570&&a.Stamina>=25&&b.Mode!=Motion.Evade)return Fresh(Key.L); return Send(front);}
            if(m.Frame<8 && b.IsRien && gap<760 && a.Free && !a.Airborne && a.Stamina>=15) return Fresh(Key.L);
            if(m.Frame<7 && b.Role==Role.Verg && gap<1000 && a.Free && !a.Airborne) return Send(back);

            if(a.Charged&&!a.Transformed&&a.Free&&!a.Airborne)
            {
                // The transformation has no hitbox: do not spend it into a live blade.
                if(gap>850||enemyRecovering||(!near&&gap>360)||b.IsRien&&a.Riposte>0)
                    return Fresh(facedBack|Key.J);
            }

            if(a.OnPlatform&&!b.OnPlatform&&!b.Airborne)
            {
                if(gap<1050||a.Free&&lead<0)return Fresh(front|Key.Down);
            }
            if(b.OnPlatform&&!a.OnPlatform&&!a.Airborne&&gap<800)
            {
                if(a.CanResupply&&lead>=0)return Send(Key.Special|back);
                if(lead<25||a.Stamina>=35)return Fresh(front|Key.Jump);
            }

            // Rebuild the full 600 shield during a real distance window. Need 60 continuous eligible ticks.
            if(a.Free&&!a.Airborne&&a.CanResupply&&!a.SpecialUsed)
            {
                int needed=60-a.ResupplyTicks;
                bool enough=gap>1100&&(away||b.Supplying||!approach&&gap>1900);
                if(a.ResupplyTicks>0&&gap>720 &&(!approach || gap>needed*20+650))enough=true;
                if(gap>2200&&room>400)enough=true;
                if(a.ResupplyTicks==0&&gap>780&&gap<2200&&room>780&&a.Stamina>=20&&
                   (enemyRecovering||away||gap>1120)&&(!enough||refillDash>0))
                {
                    // Use visible own double-tap state to win a full shield-sized retreat window.
                    if(refillDash==0) {refillDash=2;return Send(back);}
                    if(refillDash==2){refillDash=1;return Send(Key.None);}
                    refillDash=0;return Send(back);
                }
                refillDash=0;
                if(enough || (gap>1350&&room>900&&enemyRecovering&&a.ResupplyTicks>20))
                   return Send(Key.Special|(room>100?back:Key.None));
            }

            // A riposte created by a true parry can turn into a large safe combo or Funeral.
            bool punish=a.Riposte>0&&(afterBlock||a.Mode==Motion.Idle||a.EarlyCounter||a.Mode==Motion.Walk);
            bool niceCounter=punish&&(clashRun<2||now-lastBlockTime<18||a.EarlyCounter);
            if(b.IsRien&&a.R.Reclash>0&&lastRecoilLength>=8&&a.Stamina>=8&&near&&gap<1050)
                return Send(Key.Guard);
            // A hidden Rien opener reveals its category and slide direction, not its exact weapon.
            // Respect the broad threat envelope rather than counter a fictitious precise wind-up.
            if(b.IsRien&&!b.IsSuper&&b.Attacking&&!b.Spent&&b.R.Index<0&&b.R.Dir>0&&
                age<=19&&gap<850&&Math.Abs(height)<260&&a.Stamina>=8&&!niceCounter)
                return Send(Key.Guard);
            bool cleanRecovery=enemyRecovering&&remainingAttack>=9&&!b.Confirm&&!enemySuper;
            bool freshRecovery=afterBlock&&now-lastBlockTime<=12&&a.Riposte==0 && gap<720;
            // When an aggressive dodge has become a habit, block the crossing counter instead
            // of spending blood into its invulnerability. Only a live punish overrides this.
            if(dodgingRival&&!(retreatingMirror&&backDodgeBias>=3)&&near&&gap<790&&a.Stamina>=12&&
                (b.Mode==Motion.Evade&&age<24||likelyDodge&&!enemyRecovering&&!afterBlock&&!niceCounter))
                return Send(Key.Guard);
            // The opponent may have moved 12 frames, but a block guarantees their swing is freshly spent.
            bool stunWindow=b.Staggered&&age<35;
            bool easyHit=(b.Stunned&&!b.Protected&&age<b.Length-6)||stunWindow;
            if(b.Protected&&b.Protection>effective+5&&!punish)
            {
                if(gap<850&&room>150)return Send(back);
                return Send(gap>1050?front:Key.None);
            }
            if(!a.Airborne&&a.Charged&&a.Stamina>=20&&near&&a.Transformed&&(gap<850||b.IsRien&&gap>1100))
            {
                // With no opening armor, Fortune requires a known punish or large recoil window.
                if(niceCounter&&(now-lastBlockTime<18||a.EarlyCounter)&&gap<820
                    || easyHit&&gap<750&&b.Length-age>=18
                    || cleanRecovery&&remainingAttack>=19&&gap<700 || b.IsRien&&gap>1100&&!b.IsSuper&&!b.Protected&&!a.Protected)
                    return Fresh(facedBack|Key.J);
            }

            int windJ=a.Transformed?7:6, windL=a.Transformed?17:9;
            int jreach=a.Transformed?517:386, lreach=a.Transformed?1026:661, kre=a.Transformed?679:592;
            int bonus=niceCounter?370:0;
            bool canJ=!a.Airborne||Fight.CanAir(a.Kit.Light);
            bool canK=a.Stamina>=10&&(!a.Airborne||Fight.CanAir(a.Kit.Heavy));
            bool canL=a.Stamina>=15;
            bool angleJ=Math.Abs(PredictY(b,effective+windJ,m.Platforms)-PredictY(a,windJ,m.Platforms))<145;
            bool angleL=Math.Abs(PredictY(b,effective+windL,m.Platforms)-PredictY(a,windL,m.Platforms))<205;
            bool angleK=Math.Abs(PredictY(b,effective+10,m.Platforms)-PredictY(a,10,m.Platforms))<205;
                        int rivalRoom=side>0?Fight.Right-projected:projected-Fight.Left;
            bool knownPunish=niceCounter&&(now-lastBlockTime<18||a.EarlyCounter||lastRecoilLength==4)||
                freshRecovery&&gap<jreach-20||
                cleanRecovery&&remainingAttack>=16&&!b.Confirm&&b.DodgeLock>effective+8||
                easyHit&&b.Length-age>=13;
            // High-confidence repeated kiting: prioritize own blood and press toward the wall.
            // Force an actual attack, defend it, and only spend on a live counter.
            if(retreatingMirror&&!knownPunish&&!enemySuper&&!a.Airborne&&a.Free&&!pushQuiet)
            {
                if(conserve)
                {
                    if(gap<650&&a.Stamina>=8)return Send(Key.Guard);
                    return Send(room>160&&gap<1050?back:Key.None);
                }
                bool backEvade=b.Mode==Motion.Evade&&b.Direction!=b.Face&&age<22;
                if(a.Stamina>=24&&gap>850&&rivalRoom>360&&(away||backEvade))
                {
                    if(chaseDash==0){chaseDash=1;return Send(Key.None);}
                    if(chaseDash==1){chaseDash=2;return Send(front);}
                    if(chaseDash==2){chaseDash=3;return Send(Key.None);}
                    chaseDash=0;return Send(front);
                }
                chaseDash=0;
                if (enemyCommitted&&!enemyRecovering&&gap<850 || rivalRoom<470&&gap<700 ||
                    !away&&!backEvade&&b.DodgeLock>effective&&gap<590)
                    return Send(a.Stamina>=8?Key.Guard:room>100?back:Key.None);
                if(a.Mode==Motion.Guard&&a.ParryLock==0&&gap>470&&enemyRecovering)
                    return Send(front);
                return Send(gap>Fight.Gap+30?front:Key.Guard);
            }
            chaseDash=0;
            if(niceCounter||cleanRecovery||freshRecovery||easyHit)
            {
                if(a.Transformed&&canJ&&angleJ&&gap<jreach+bonus-30 && (!easyHit||gap<jreach+bonus-65))
                    return Fresh(Key.J);
                if(!a.Transformed&&canJ&&angleJ&&gap<jreach+bonus-24 && clashRun<2)
                    return Fresh(Key.J);
                if(canL&&angleL&&gap<lreach+bonus-46&&(!a.Transformed||niceCounter||remainingAttack>15||easyHit))
                    return Fresh(Key.L);
                if(canK&&angleK&&gap<kre+bonus-42)return Fresh(Key.K);
            }

            if(a.Mode==Motion.Dash)return Send(Key.None);
            if(a.Airborne)
            {
                if(canL&&angleL&&gap<lreach-120&&near && (!enemyCommitted||enemyRecovering))return Fresh(Key.L);
                if(canJ&&angleJ&&gap<jreach-40&&near&&!enemySuper)return Fresh(Key.J);
                if(a.Stamina>=20&&a.DodgeLock==0&&!a.AirDodgeUsed&&enemyCommitted&&gap<500&&!enemyRecovering)return Fresh(front|Key.Dodge);
                return Send(gap>300?front:Key.None);
            }

            // Do not repeatedly pay blood for mirrors and contacts we cannot win.
            bool wary=clashRun>=2||failRun>=3||hurt||guardedRival;
            bool threat=enemyCommitted&&!enemyRecovering && gap <= b.Move.Reach+b.Move.Travel+200 && near;
            if(enemySuper&&gap<1150&&near)
            {
                if(a.Stamina>=8&&!a.Airborne)return Send(Key.Guard);
                if(a.DodgeLock==0&&a.Stamina>=20)return Fresh(front|Key.Dodge);
                return Send(back);
            }
            if(a.Stamina<18 && gap<900)
            {
                if(room>150 && (gap>450||!threat))return Send(back);
                if(a.Stamina>=8&&gap<560)return Send(Key.Guard);
                if(a.DodgeLock==0&&a.Stamina>=20)return Fresh(front|Key.Dodge);
                return Send(room>30?back:Key.None);
            }
            if(a.DodgeLock==0&&a.Stamina>=(b.Role==Role.Val?26:34)&&near&&gap<=(b.Role==Role.Val?650:430)&&(!enemyRecovering)&&
                (wary||conserve||a.Mode==Motion.Guard&&a.Age>32)&& !guardedRival && !dodgingRival)
            {
                // Crossing the opponent's committed movement gives an early recovery counter.
                return Fresh(front|Key.Dodge);
            }

            if(b.Role==Role.Verg && !a.Transformed && a.Free && near && gap<740 && approach && room>300 && !enemyCommitted && a.Stamina>=15) return Send(back);
            if(m.Frame<18 && b.Role==Role.Val && gap<720 && a.Free && room>300) return Send(back);
            if(b.Role==Role.Val && a.Free && !a.Airborne && b.Mode==Motion.Guard && near && gap<850 && a.Stamina>=18 && lead<=0 && b.Age>=6) return gap>350?Send(front):Fresh(Key.J);
            if(b.Role==Role.Val && a.Free && !a.Airborne && near && gap<720 && a.Stamina>=28 && a.DodgeLock==0 && !enemyRecovering && !b.Protected && !niceCounter && !enemySuper) return Fresh(front|Key.Dodge);
            // Lead incoming footsteps by one attack wind-up, but don't repeatedly collide at close range.
            if(!wary&&!conserve&&!enemyCommitted&&!b.Invincible&&a.Stamina>=23&&near)
            {
                if(approach&&!a.Transformed&&canL&&angleL&&gap>420&&gap<800&&futureGap<570)
                    return Fresh(Key.L);
                if(approach&&a.Transformed&&canJ&&angleJ&&gap>340&&gap<640&&futureGap<460)
                    return Fresh(Key.J);
                if(approach&&a.Transformed&&canL&&angleL&&gap>850&&gap<1100&&futureGap<780)
                    return Fresh(Key.L);
                if(!approach&&!away&&gap>340&&gap<520&&canL&&angleL&&now-lastStart>65)
                    return Fresh(a.Transformed?Key.J:Key.L);
            }
            // Advance carefully through midrange if behind or both players have done nothing.
            bool stale=now-Math.Max(lastStart,lastHitTime)>150;
            if(!conserve && (!wary||stale)&&!guardedRival&&!likelyDodge&&!enemySuper&&!threat&&angleJ&& gap<jreach-35&&
               a.Stamina>=23&&(!away||gap<300)&& (stale||lead<0))
                return Fresh(Key.J);

                        // Adapt to a guard-cycle rival: force their own opener. Do not feed a rolling parry.
            // If behind late, attack a sufficiently exhausted held guard rather than wait out a loss.
            if(pushQuiet&&a.Free&&!a.Airborne&&!enemyCommitted&&near&&a.Stamina>=15){if(gap<jreach-15)return Fresh(Key.J);return Send(front);} if(guardedRival && !enemyCommitted && !punish && near)
            {
                if(b.Mode==Motion.Guard&&b.Stamina<23&&a.Stamina>=24&&lead<20&&
                   b.ParryLock>effective+windJ&&gap<jreach-18)
                    return Fresh(Key.J);
                if(lead<=0&&m.Remaining<1000&&b.Mode==Motion.Guard&&a.Stamina>20&&
                   b.ParryLock>effective+windJ&&gap<jreach-18)
                    return Fresh(Key.J);
                if(gap>455&&!conserve)return Send(front);
                if(a.Mode==Motion.Guard&&a.ParryLock==0&&b.Mode==Motion.Guard&&!approach)
                    return Send(Key.None);
                if(gap<560&&a.Stamina>=8)return Send(Key.Guard);
                return Send(room>100&&a.Stamina<35?back:Key.None);
            }
            // Guard the unseen rapid wind-up; refresh only in an observable safe period.
            if(a.Stamina>=8&&near&& (gap<470||threat|| (approach&&gap<735)))
            {
                if(a.Mode==Motion.Guard&&a.ParryLock==0&&enemyRecovering&&remainingAttack>10&&gap>350)
                    return Send(back);
                return Send(Key.Guard);
            }
            if(conserve)
            {
                if(room>180&&gap<1150)return Send(back);
                if(gap<500&&a.Stamina>=24&&a.DodgeLock==0)return Fresh(front|Key.Dodge);
                return Send(Key.None);
            }

            if(a.Stamina<30 && room>180 && gap<1300)return Send(back);
            if(gap>550)
            {
                if(wary&&now-lastStart<55&&lead>=0)return Send(room>150?back:Key.None);
                return Send(front);
            }
            if(gap>350)return Send(front);
            return Send(Key.Guard);
        }
    }
}
