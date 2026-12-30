#define DUL9
using System;

namespace Duel.Core.Defenders
{
    public sealed class DotBossRien : IDuelStrategy
    {
        Key held;
        readonly int[] remainingHistory=new int[13];
        int lastJump=-100, seenEvades, forwardEvades, backEvades, seenJumps, lastObs=-1, guardWait;
        int guardBias, retreatBias, dashPhase, firstContact, lastSeenRemaining=int.MaxValue;
        Motion seenMode;
        Key seenKeys;
        bool enemyIntro; int observedGuard,observedAttack; bool guardFirst;
        static int Abs(int v)=>Math.Abs(v);
        static int Clamp(int v,int lo,int hi)=>Math.Max(lo,Math.Min(hi,v));
        Key Emit(Key k) { held=k; return k; }
        static int Cost(Key k)=>k==Key.J?5:k==Key.K?10:15;
        static int Missing(Fighter a,Key k)
        {
            int shift=k==Key.J?0:k==Key.K?3:6;
            int v=(a.R.Mask>>shift)&7;
            return 3-((v&1)+((v>>1)&1)+((v>>2)&1));
        }
        Key Farm(Fighter a)
        {
            Key best=Key.J;
            int score=-999;
            foreach(Key k in new[]{Key.J,Key.K,Key.L})
            {
                if(a.Stamina<Cost(k) && k!=Key.J) continue;
                int v=(a.R.Mask>>(k==Key.J?0:k==Key.K?3:6))&7;
                int s=((v&1)==0?55:0)+((v&2)==0?30:0)+((v&4)==0?15:0)-Cost(k);
                if(s>score) {best=k;score=s;}
            }
            return best;
        }
        Key Link(Fighter a,int distance,bool mirror)
        {
            Key order=a.R.OrderKey; if(mirror && a.R.Count>=6 && a.Stamina>=18){Key pick=Farm(a); if(Missing(a,order)==0 && Missing(a,pick)>0)return pick;}
            if(order==a.RouteKey || a.Stamina>=Cost(order)+6)return order;
            return a.RouteKey;
        }
        Key Tap(Key k,Key dir=0)
        {
            // Fresh presses only: retain movement without repeating an old attack key.
            if((held&k)!=0)return dir;
            return dir|k;
        }
        public Key Next(StrategyFrame m)
        {
            var a=m.Self;var b=m.Opponent;
            if(m.Over||m.Knockout) return Emit(0);
            remainingHistory[m.Frame%13]=m.Remaining;
            int delay=Clamp(remainingHistory[m.OpponentFrame%13]-m.Remaining,0,12);
            if(m.OpponentFrame!=lastObs)
            {
                if(b.Mode==Motion.Evade && seenMode!=Motion.Evade)
                {
                    seenEvades++;
                    if(b.Direction==b.Face)forwardEvades++;
                    else if(!b.Crossed)backEvades++;
                }
                if((b.Previous&Key.Jump)!=0 && (seenKeys&Key.Jump)==0)seenJumps++;
                int seenRemaining=remainingHistory[m.OpponentFrame%13];
                if(b.IsRien||seenRemaining!=lastSeenRemaining)
                {
                    guardBias=Clamp(guardBias+(b.Mode==Motion.Guard?2:-1),0,80);
                    retreatBias=Clamp(retreatBias+(b.Mode==Motion.Walk&&b.Direction!=b.Face?2:-1),0,80);
                    lastSeenRemaining=seenRemaining;
                }
                if(b.Mode==Motion.Guard||b.Mode==Motion.Block){observedGuard++; if(observedAttack<8&&observedGuard>4)guardFirst=true;} if(b.Attacking)observedAttack++;
                seenMode=b.Mode;
                seenKeys=b.Previous;
                lastObs=m.OpponentFrame;
            }
            bool mirror=b.IsRien;
            bool dodgeAdapt=mirror?forwardEvades>=2||forwardEvades>0&&b.Mode==Motion.Evade:seenEvades>0;
            bool jumpAdapt=!mirror||seenJumps>=3;
            bool retreatAdapt=mirror?retreatBias>=20||backEvades>0:retreatBias>=42;
            bool geometryAdapt=!mirror||dodgeAdapt||jumpAdapt||retreatAdapt||a.EarlyCounter;
            bool guardAdapt=mirror&&guardBias>=50;
            int side=b.X>=a.X?1:-1;
            int x=b.X;
            int y=b.Y;
            int t=delay;
            if(b.Mode==Motion.Walk && !b.Supplying)
            {
                int speed=b.Airborne?25:b.Direction!=b.Face?Fight.BackSpeed:b.Running?Fight.RunSpeed:Fight.WalkSpeed;
                x+=b.Direction*speed*(100+b.Speed)/100*t;
            }
            else if(b.Mode==Motion.Dash)
            {
                x+=b.Direction*Fight.DashSpeed*(100+b.Speed)/100*Math.Min(t,Math.Max(0,b.Length-b.Age));
            }
            else if(geometryAdapt && b.Mode==Motion.Evade && !b.Crossed)
            {
                int evadeTravel=Math.Max(0,Math.Min(t,11-b.Age))*(b.Direction==b.Face?62:38);
                x+=b.Direction*evadeTravel;
                if(b.Direction==b.Face && (a.X-b.X)*b.Direction>=0 &&
                    (a.X-x)*b.Direction<=Fight.Gap && Abs(a.Y-b.Y)<Fight.BodyHeight)
                    x=a.X+b.Direction*248;
            }
            else if(b.Attacking && !b.Spent && !b.Chasing)
            {
                int w=b.Move.Wind;
                bool unknown=b.IsRien&&b.R.Index<0;
                if(unknown)w=b.RouteKey==Key.J?10:b.RouteKey==Key.K?11:13;
                int travel=(unknown?75:b.Move.Travel)+(b.Lunging?370:0);
                if(b.IsRien&&!b.IsSuper && b.R.Dir>0)travel+=b.RouteKey==Key.K?445:b.RouteKey==Key.L?265:155;
                int moved=Clamp(b.Age-w/2,0,Math.Max(1,w-w/2));
                int end=Clamp(b.Age+t-w/2,0,Math.Max(1,w-w/2));
                x+=b.Face*travel*(end-moved)/Math.Max(1,w-w/2);
            }
            else if((b.Stunned||b.Mode==Motion.Recoil||b.Mode==Motion.Block) && b.Drift.Moving)
            {
                var impulse=b.Drift;
                for(int i=0;i<t;i++)x+=impulse.Next();
            }
            x=Clamp(x,Fight.Left,Fight.Right);
            if(b.Airborne)
            {
                y=Math.Max(0,b.Y+b.SpeedY*t-5*t*(t+1)/4);
                if(m.Platforms && b.Y>=Fight.PlatformHeight && Fight.AbovePlatform(x)) y=Math.Max(Fight.PlatformHeight,y);
            }
            int raw=Abs(b.X-a.X);
            // Own facing updates every free movement tick, fresher than the opponent snapshot.
            bool sideChanged=geometryAdapt&&(a.Free||a.EarlyCounter)&&a.Face!=side && raw<1300;
            if(geometryAdapt&&(a.Free||a.EarlyCounter))side=a.Face;
            else if(geometryAdapt&&b.Mode==Motion.Evade&&!b.Crossed&&(x-a.X)*side<0)side=-side;
            Key front=side>0?Key.Right:Key.Left, back=side>0?Key.Left:Key.Right;
            int d=(x-a.X)*side;
            if(d<0)d=sideChanged?248:Fight.Gap;
            d=Math.Max(Fight.Gap,d);
            int strikeD=d;
            if((!mirror||retreatAdapt) && b.Mode==Motion.Walk && b.Direction==side && !b.Supplying)
            {
                int room=b.Direction>0?Fight.Right-x:x-Fight.Left;
                strikeD+=Math.Min(room,10*(b.Running?Fight.RunSpeed:b.Direction==b.Face?Fight.WalkSpeed:Fight.BackSpeed));
            }
            int h=Abs(a.Y-y);
            bool closeHeight=h<210;
            bool spareHeight=h<300;
            int age=b.Age+delay;
            bool hidden=b.IsRien&&b.Attacking&&b.R.Index<0;
            int ow=hidden?(b.IsSuper?24:b.RouteKey==Key.L?16:13):b.Attacking?b.Move.Wind:0;
            int oa=b.Attacking?b.Move.Active:0;
            bool recovering=b.Attacking && (b.Spent || age>=ow+oa);
            bool danger=b.Attacking&&!b.Spent&&!b.Transforming && age<=ow+oa+1;
            bool threatening=danger && spareHeight && d<=Math.Max(hidden?500:420,b.Move.Reach+110);
            bool open=b.Stunned||b.Mode==Motion.Recoil||b.Mode==Motion.Block||recovering;
            int attackReady=b.Attacking?(hidden?Math.Max(0,Math.Min(4,ow-age)):Math.Max(0,ow-age)):0;
            int dodgeLeft=Math.Max(0,b.DodgeLock-delay);
            bool dodgeThreat=dodgeAdapt && d<820 && spareHeight &&
                (b.Mode==Motion.Evade && age<24 || sideChanged || dodgeLeft==0 && !b.Stunned && !b.Protected);
            int yFuture=y;
            if(b.Airborne)
            {
                int ft=t+10;
                yFuture=Math.Max(0,b.Y+b.SpeedY*ft-5*ft*(ft+1)/4);
                if(m.Platforms&&b.Y>=Fight.PlatformHeight&&Fight.AbovePlatform(x))yFuture=Math.Max(Fight.PlatformHeight,yFuture);
            }
            int myFuture=a.Airborne?Math.Max(0,a.Y+a.SpeedY*10-137):a.Y;
            if(a.Airborne&&m.Platforms&&a.Y>=Fight.PlatformHeight&&Fight.AbovePlatform(a.X))myFuture=Math.Max(Fight.PlatformHeight,myFuture);
            int vertical=yFuture-myFuture;
            int wall=side>0?a.X-Fight.Left:Fight.Right-a.X;
            if(m.Unmask>0) return Emit(0);
            if(m.Intro>0)
            {
                enemyIntro=m.IntroSide<0;
                return Emit(0);
            }
            bool newEnemyIntro=enemyIntro;
            enemyIntro=false;
            if(a.IsSuper)return Emit(0);
            if(a.CanEscape(b)&&!a.EscapeQueued&&a.Hp<2400)return Emit(Tap(Key.Guard));
            if(a.Attacking)
            {
                if(a.Confirm&&!a.Move.Ender&&a.Age<=a.LinkEnd)
                {
                    if((a.Buffer&Key.Attacks)!=0)return Emit(0);
                    return Emit(Tap(Link(a,d,mirror),a.Face>0?Key.Right:Key.Left));
                }
                if(m.Stop>0)return Emit(0);
                if(!a.Spent&&a.Age<=a.Move.Wind/2 && !a.Chasing)
                {
                    if(dodgeAdapt && b.Mode==Motion.Evade && age<14 && a.CancelCost>0 &&
                       a.Stamina>=a.CancelCost+12 && a.DodgeLock==0 && (held&Key.Dodge)==0)
                        return Emit(front|Key.Dodge);
                    if(jumpAdapt && !a.Airborne && b.Airborne && vertical>170 && vertical<440 && d<740 && m.Frame-lastJump>25)
                    {lastJump=m.Frame;return Emit(Key.Jump|front);}
                    if(a.R.Index>=3 && a.R.Dir==0 && d>Math.Max(275,a.Move.Reach))return Emit(a.Face>0?Key.Right:Key.Left);
                    if(a.R.Dir>0)return Emit(a.Face>0?Key.Right:Key.Left);
                }
                // Buffer only the next defensive input when a committed whiff is almost over.
                if(a.Age>=a.Length-5 && threatening && !a.Airborne)return Emit(Key.Guard);
                return Emit(0);
            }
            if(m.Stop>0)return Emit(0);
            if(a.Stunned||a.Mode==Motion.Escape||a.Mode==Motion.Block||a.Mode==Motion.Recoil)
            {
                if(a.Age>=a.Length-5&&!a.Airborne)return Emit(Key.Guard);
                return Emit(0);
            }
            if(a.JumpStart>0)return Emit(front);
            if(!a.Free)dashPhase=0;
            if(a.Free&&a.LandLag>0)return Emit(0);
            if(!a.Free&&!a.EarlyCounter&&!(a.Mode==Motion.Dash&&a.Age>=3))return Emit(0);
            if((newEnemyIntro||b.IsSuper) && b.IsRien && !a.Airborne && a.Free && a.Stamina>=8)
                return Emit(Key.Guard);
            if(newEnemyIntro && !a.Airborne && a.Free && d<900 && a.Stamina>=8)
                return Emit(Key.Guard);
            // Patient neutral against a guard-first opponent. The opening style is inferred from delayed observations only.
            if (b.Role==Role.Val && !(m.Frame>180 && !guardFirst && observedAttack>25) && (a.Free || a.EarlyCounter) && !a.Airborne && !a.Protected && !b.Protected) {
                bool guard=b.Mode==Motion.Guard||b.Mode==Motion.Block;
                bool approaching=b.Mode==Motion.Walk&&b.Direction==-side||b.Mode==Motion.Dash&&b.Direction==-side;
                bool evade=a.DodgeLock==0 && a.Stamina>=22 && (held&Key.Dodge)==0;
                bool safe=b.Stunned||b.Staggered||b.Supplying||b.Attacking&&(age>=ow+oa && age+8<b.Length || b.Spent&&age+9<b.Length);
                if(a.Riposte>0 || a.EarlyCounter) {
                    if(closeHeight && d<1050 && a.Stamina>=10) return Emit(Tap(d>270?Key.K:Key.J,d>430?front:0));
                    return Emit(front);
                }
                if(a.Charged && closeHeight && (safe||d>1100||!danger && !guard && d>500)) return Emit(Tap(Key.Finale));
                if(a.CanResupply && d>1350 && !danger && (!approaching||d>1800))return Emit((held&Key.Special)!=0&&a.ResupplyTicks==0?0:Key.Special);
                if(!a.Charged && d>1250 && a.Stamina>=22 && !danger && (!approaching||d>1800))return Emit(Tap(Farm(a),0));
                if(safe && closeHeight && d<780 && a.Stamina>=10) return Emit(Tap(d>380?Key.K:Key.J,d>380?front:0));
                if(d<850 && spareHeight) {

                    if(guard && !a.Charged && wall>600 && d>450) return Emit(back);
                    if(guard && !a.Charged && d>700 && a.Stamina>=20 && !danger) return Emit(Tap(Farm(a),back));
                    if(evade && (danger) && (!guard||wall<450))
                        return Emit(front|Key.Dodge);
                    if(guard && d<360 && a.Stamina>=12 && a.ParryLock>0 && a.Hp+200<b.Hp) return Emit(Tap(Key.J));
                    if(a.Stamina>=8) {
                        return Emit(Key.Guard);
                    }
                    return Emit(wall>350?back:front);
                }
                if(a.Hp>b.Hp+15 && d>850 && m.Remaining<2000) return Emit(wall>450&&d<1500?back:0);
                if(a.Stamina<20)return Emit(wall>500?back:0);
                return Emit(front);
            }


            // Verg: keep space to gather weapons, dodge at short range, punish recovery.
            if (b.Role==Role.Verg && (a.Free || a.EarlyCounter) && !a.Airborne && !a.Protected && !b.Protected) {
                bool guard=b.Mode==Motion.Guard||b.Mode==Motion.Block;
                bool approaching=b.Mode==Motion.Walk&&b.Direction==-side||b.Mode==Motion.Dash&&b.Direction==-side;
                bool evade=a.DodgeLock==0 && a.Stamina>=22 && (held&Key.Dodge)==0;
                bool safe=b.Stunned||b.Staggered||b.Supplying||b.Attacking&&(age>=ow+oa && age+8<b.Length || b.Spent&&age+9<b.Length);
                if(a.Riposte>0 || a.EarlyCounter) {
                    if(closeHeight && d<1050 && a.Stamina>=10) return Emit(Tap(d>430?Key.K:Key.J,d>430?front:0));
                    return Emit(front);
                }
                if(a.Charged && closeHeight && (safe||d>1100||!danger && !guard && d>500)) return Emit(Tap(Key.Finale));
                if(a.CanResupply && d>1350 && !danger && (!approaching||d>1800))return Emit((held&Key.Special)!=0&&a.ResupplyTicks==0?0:Key.Special);
                if(!a.Charged && d>1000 && a.Stamina>=22 && !danger && (!approaching||d>1800))return Emit(Tap(Farm(a),0));
                if(safe && closeHeight && d<780 && a.Stamina>=10) return Emit(Tap(d>380?Key.K:Key.J,d>380?front:0));
                if(d<620 && spareHeight) {

                    if(guard && !a.Charged && wall>600 && d>450) return Emit(back);
                    if(guard && !a.Charged && d>700 && a.Stamina>=20 && !danger) return Emit(Tap(Farm(a),back));
                    if(evade && (d<520) && (!guard||wall<450))
                        return Emit(front|Key.Dodge);
                    if(guard && d<360 && a.Stamina>=12 && a.ParryLock>0 && a.Hp+200<b.Hp) return Emit(Tap(Key.J));
                    if(a.Stamina>=8) { if(a.Mode==Motion.Guard&&a.Age>24&&a.ParryLock==0&&!danger) return Emit(0);
                        if(a.Mode==Motion.Guard && a.ParryLock==0 && a.Age>25 && !danger )return Emit(0);
                        return Emit(Key.Guard);
                    }
                    return Emit(wall>350?back:front);
                }
                if(a.Hp>b.Hp+15 && d>850 && m.Remaining<2000) return Emit(wall>450&&d<1500?back:0);
                if(a.Stamina<20)return Emit(wall>500?back:0);
                return Emit(front);
            }



            // Mirror: avoid repeating advancing attacks; fall back to the original spacing against retreat or guard.
            if(mirror && (!guardFirst && !retreatAdapt) && (a.Free || a.EarlyCounter) && !a.Airborne && !a.Protected && !b.Protected && a.LandLag==0) {
                bool guard=b.Mode==Motion.Guard||b.Mode==Motion.Block;
                bool approach=b.Mode==Motion.Walk&&b.Direction==-side||b.Mode==Motion.Dash&&b.Direction==-side;
                bool canDash=a.DodgeLock==0 && a.Stamina>=24 && (held&Key.Dodge)==0;
                if(a.Riposte>0||a.EarlyCounter) {
                    if(closeHeight&&d<950&&a.Stamina>=10)return Emit(Tap(d>420?Key.K:Key.J,d>420?front:0));
                }
                if(a.Charged && closeHeight && (open || d>950 || !danger && !guard))return Emit(Tap(Key.Finale));
                if(!a.Charged && a.CanResupply && d>1400 && !danger && (!approach||d>1800))return Emit((held&Key.Special)!=0&&a.ResupplyTicks==0?0:Key.Special);
                if(!a.Charged&&a.Stamina>=22&&d>1450&&(!approach||d>1750)&&!danger)return Emit(Tap(Farm(a),0));
                if(d<800 && spareHeight && !open){
                    if(canDash&&!guard&&d<690)return Emit(front|Key.Dodge); if(guard&&wall>540&&d>450)return Emit(back); if(a.Stamina>=8&&!guard)return Emit(Key.Guard);
                }
            }


            // The ninth weapon gives a teleporting automatic route. Use it at disengaged distance
            // or on a recovery; don't let a hostile active blade hit the activation tick.
            if(a.Charged && closeHeight && !a.Airborne && !a.Protected && !b.Protected &&
               !(guardAdapt && b.Mode==Motion.Guard && a.Hp>b.Hp+5) &&
               (d>850 || open || a.Riposte>0 || !danger&&d>400))
            {
                return Emit(Tap(Key.Finale));
            }
// Self-observed recovery, movement and inventory only.
            if (b.Role==Role.Val && m.Frame>180 && !guardFirst && observedAttack>25 && a.Free && !a.Airborne && a.LandLag==0 && !b.Protected) {
                bool fresh = !danger || recovering || b.Stunned;
                bool guard = b.Mode==Motion.Guard || b.Mode==Motion.Block;
                bool near = d<810 && spareHeight;
                bool canDodge = a.DodgeLock==0 && a.Stamina>=24 && (held&Key.Dodge)==0;
                if(a.Riposte>0 && closeHeight && d<990 && a.Stamina>=10)
                    return Emit(Tap(d>360?Key.K:Key.J,d>360?front:0));
                if(a.Charged && closeHeight && !a.Protected && (fresh || d>900) &&
                    (!guard || a.Hp<b.Hp || d>1000))
                    return Emit(Tap(Key.Finale));
                if(!a.Charged && a.R.Count<9 && a.CanResupply && (d>1150 || (d>900 && guard)) && !danger)
                    return Emit((held&Key.Special)!=0&&a.ResupplyTicks==0?0:Key.Special);
                if(!a.Charged && a.Stamina>=17 && !danger && d>1100 && (b.Mode!=Motion.Walk||b.Direction==side||d>1550))
                    return Emit(Tap(Farm(a)));
                if(near && !a.Charged && !open && a.Stamina>=15) {
                    if(!guard&&a.Stamina>=8)return Emit(Key.Guard); if(guard&&wall>400)return Emit(back); if(canDodge)return Emit(front|Key.Dodge);
                }
                if(open && closeHeight && d<850 && a.Stamina>=10) return Emit(Tap(d>340?Key.K:Key.J,d>340?front:0));
            }


            if(a.Free&&!a.Airborne && a.CanResupply && a.R.Count>=6 &&
                (a.ResupplyTicks>0 && d>900 || d>1450) && !danger && !b.Staggered)
            {
                if((held&Key.Special)!=0 && a.ResupplyTicks==0)return Emit(0);
                return Emit(Key.Special);
            }
            // Keep useful stamina in reserve. Against blood-tear users a long retreat also
            // makes their independent whiffs costly.
            bool lead=a.Hp>b.Hp+180;
            if(a.Free&&a.OnPlatform&&!b.OnPlatform&&y<130)
            {
                if(d<800 || a.Charged)return Emit(Key.Down);
                return Emit(front);
            }
            if(!a.Airborne&&!a.OnPlatform&&b.OnPlatform&&d<1000 && m.Frame-lastJump>45)
            {
                lastJump=m.Frame;return Emit(Key.Jump);
            }
            if(!a.Airborne && threatening && !open && a.Riposte==0)
            {
                bool hard=b.IsSuper||b.Skill==Skill.Silence||b.Skill==Skill.BloodHeavy||b.Move.Ender;
                if(a.Stamina>=25 && a.DodgeLock==0 && (hard || a.ParryLock>0) &&
                    attackReady<=7 && (held&Key.Dodge)==0)
                    return Emit(front|Key.Dodge);
                if(a.Stamina>=8 && attackReady<=7 && (a.Mode!=Motion.Guard||a.Age<18))
                {return Emit(Key.Guard);}
            }
            if(a.Airborne && h>220)
            {
                return Emit(d>330?front:0);
            }
            if(b.Protected&&b.Protection>5)return Emit(d>580?front:0);
            if(a.Free && a.Riposte>0 && closeHeight && d<900)
            {
                if(a.Stamina>=10 && (d>380||a.R.OrderKey==Key.K))
                    return Emit(Tap(Key.K,front));
                return Emit(Tap(Key.J,d>260?front:0));
            }
            if(mirror && firstContact<24 && !retreatAdapt && !guardAdapt && a.Free && !a.Airborne && closeHeight && d<740 &&
               a.Hp>=2950 && b.Hp>=2950 && !b.Stunned && !a.Charged && a.Stamina>15)
            {
                firstContact++;
                return Emit(Key.Guard);
            }
            if(a.Free && !a.Airborne && dodgeThreat && a.Stamina>=8 && !b.Staggered && !b.Protected)
            {
                if(b.Mode==Motion.Evade&&age<24 || sideChanged || guardWait<22)
                {
                    guardWait++;
                    return Emit(Key.Guard);
                }
                // An opponent may not dodge. Avoid getting stuck guarding.
                guardWait=0;
                return Emit(Tap(Key.J,d>290?front:0));
            }
            guardWait=0;
            if(retreatAdapt && a.Free && !a.Airborne && d>(mirror&&backEvades>0?670:750) && a.Stamina>=30 && !danger && !b.Protected)
            {
                if(dashPhase==0)dashPhase=4;
                --dashPhase;
                return Emit((dashPhase&1)!=0?0:front);
            }
            if(guardAdapt && b.Mode==Motion.Guard && !a.Airborne && a.Hp>b.Hp+5)
            {
                if(wall<580 && d<650 && a.DodgeLock==0 && a.Stamina>=28 && (held&Key.Dodge)==0)
                    return Emit(front|Key.Dodge);
                if(wall>500)return Emit(d<950?back:0);
            }
            // A recurrent backward evade is a retreat, not an opening. Close only
            // once its invulnerability and movement have already been spent.
            if(mirror && backEvades>0 && a.Free && !a.Airborne && !b.Stunned &&
               (b.Mode==Motion.Evade && age<15 || dodgeLeft==0 && b.Free && d>435 && d<800))
                return Emit(front);
            if(a.Free && lead && m.Remaining<900 && !b.Stunned && !a.Charged && d>450)
            {
                if(wall>650 && d<1250)return Emit(back);
                if(d>950)return Emit(0);
            }
            if(a.Free&&a.Stamina<17&&d>460&&!b.Stunned)
            {
                if(wall>520&&d<900)return Emit(back);
                if(d>860)return Emit(0);
            }
            // Collect undiscovered weapons in safe space. Advancing skirmishers already
            // cover this distance during the wind-up, so there is no pointless idle opening.
            if(d>1050 && a.Free && !a.Airborne && !a.Charged && a.Stamina>=29 && !b.Staggered &&
                ((a.R.Count<7 && (d>1550 || b.Mode==Motion.Guard)) || (a.R.Count>=7 && d>1650 && a.EnergyCount==0)))
            {
                Key fk=Farm(a);
                return Emit(Tap(fk));
            }
            if(jumpAdapt && a.Free && !a.Airborne && b.Airborne && vertical>235 && d<750 && m.Frame-lastJump>35 && a.Stamina>16)
            {lastJump=m.Frame;return Emit(Key.Jump|front);}
            if(jumpAdapt && (vertical>185||vertical< -145) && vertical<310&&vertical> -250 && strikeD<=600 && a.Stamina>=15)
                return Emit(Tap(Key.L,front));
            if(!closeHeight||jumpAdapt&&(vertical>315||vertical< -255))return Emit(d>310?front:0);
            if(b.Mode==Motion.Guard && !a.Charged && d<395 && a.Stamina<65)
                return Emit(Tap(Key.J,d>300?front:0));
            if(mirror && !dodgeAdapt && !guardAdapt && a.Free && !a.Airborne &&
               a.DodgeLock==0 && a.Stamina>=40 && d>380 && d<640 && b.Mode==Motion.Walk && b.Direction==-side &&
               (held&Key.Dodge)==0 && !b.Protected)return Emit(front|Key.Dodge);
            if(a.Stamina>=10 && (strikeD>=405 && strikeD<=750 || strikeD<=850 && b.Mode==Motion.Walk && b.Direction==-side ||
               strikeD<=930 && b.Staggered))
            {
                return Emit(Tap(Key.K,front));
            }
            if(strikeD<420)
            {
                // The forward stab passes through at body distance; a stationary light
                // strike remains preferable when the other fighter is already recoiling.
                Key k=a.R.OrderKey;
                if(a.Stamina<Cost(k)+3)k=Key.J;
                if(!open && a.Stamina>=10 && d>=250)k=Key.K;
                if(k==Key.L && a.Stamina<25)k=Key.J;
                if(a.Stamina>=10 && Missing(a,Key.K)>0 && a.R.Count>=6 && d>285)k=Key.K;
                Key dir=k==Key.K||k==Key.L?front:d>300?front:0;
                return Emit(Tap(k,dir));
            }
            if(a.Free && d>1100 && a.Stamina>45 && b.Staggered && a.TapTime>0 && (held&front)==0)
                return Emit(front);
            return Emit(front);
        }
    }
}
