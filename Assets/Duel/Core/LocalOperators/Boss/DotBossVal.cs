#define DUL9
using System;

namespace Duel.Core.Defenders
{
    public sealed class DotBossVal : IDuelStrategy
    {
        // Store public clock history to discount freezes from the observed twelve-frame delay.
        readonly int[] clock = new int[32];
        int parryTick=-100;
        int failCount, lastBlock; int clashFrame=-100, clashCount, clashKind, baitUntil, guardSense, guardObs=-1, retreatDashUntil, retreatSense;
        Motion prevMode, prevOtherMode; int rivalDodges, lightRipostes, heavyRipostes, dodgeProbeUntil, nextDodgeProbe; readonly DotBossValPlan vergPlan = new DotBossValPlan();
        struct Read
        {
            public int X, Y, Age, D, Side, Velocity, ThreatRange, ThreatWind, Remain;
            public bool Busy, Threat, Safe, Gone;
        }
        static int Clamp(int n,int lo,int hi) => Math.Max(lo,Math.Min(hi,n));
        static int Sign(int n) => n >= 0 ? 1 : -1;
        static Key Direction(int side) => side > 0 ? Key.Right : Key.Left;
        static bool hZero(Fighter a,Fighter b)=>Math.Abs(a.Y-b.Y)<Fight.BodyHeight;
        static int Height(Fighter b,int frames,int x,bool platforms)
        {
            if (!b.Airborne) return b.OnPlatform && !Fight.AbovePlatform(x) ? Math.Max(0,b.Y-frames*12) : b.Y;
            int y=b.Y+b.SpeedY*frames-Fight.JumpHeight*frames*(frames+1)/400;
            if (platforms && b.Y>Fight.PlatformHeight && Fight.AbovePlatform(x)) return Math.Max(Fight.PlatformHeight,y);
            return Math.Max(0,y);
        }
        Read Observe(in StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            int elapsed=Math.Max(0,Math.Min(12,m.Frame-m.OpponentFrame));
            if (elapsed>0 && m.OpponentFrame>=0) elapsed=Clamp(clock[m.OpponentFrame%32]-m.Remaining,0,elapsed);
            int x=b.X, v=0, age=b.Age+elapsed;
            if (b.Free && b.Mode==Motion.Walk)
            {
                v=b.Direction*(b.Supplying?12:b.Direction!=b.Face?Fight.BackSpeed:b.Running?Fight.RunSpeed:Fight.WalkSpeed);
                if(b.Airborne) v=b.Direction*25;
                v=v*(100+b.Speed)/100;
                x+=v*elapsed;
            }
            else if(b.Mode==Motion.Dash)
            {
                v=b.Direction*Fight.DashSpeed*(100+b.Speed)/100;
                x+=v*Math.Min(elapsed,Math.Max(0,b.Length-b.Age));
            }
            else if(b.Mode==Motion.Evade)
            {
                v=b.Crossed?0:b.Direction*(b.Direction==b.Face?62:38);
                x+=v*Math.Min(elapsed,Math.Max(0,12-b.Age));
            }
            int threatRange=0, threatWind=0;
            bool busy=false, threat=false, safe=false, gone=false;
            if(b.Attacking)
            {
                var z=b.Move;
                bool blind=b.IsRien && b.R.Index<0;
                int w=blind?(b.RouteKey==Key.J?10:b.RouteKey==Key.K?10:13):z.Wind;
                int travel=blind?(b.RouteKey==Key.J?65:b.RouteKey==Key.K?80:70):z.Travel+(b.Lunging?370:0);
                int range=blind?(b.RouteKey==Key.K?330:b.RouteKey==Key.J?310:320):z.Reach;
                if(b.IsRien && !b.IsSuper && !b.Crossed)
                {
                    if(b.R.Dir>0) travel+=b.RouteKey==Key.K?445:b.RouteKey==Key.L?265:155;
                    else if(b.R.Dir<0) travel-=45;
                }
                if(!b.Chasing && !b.Crossed)
                {
                    int half=w/2, steps=w-half;
                    x+=b.Face*travel*(Clamp(age-half,0,steps)-Clamp(b.Age-half,0,steps))/Math.Max(1,steps);
                }
                busy=age<b.Length;
                threat=!b.Spent && age<w+z.Active+2;
                threatRange=Math.Max(range,220)+Math.Max(0,travel*(w-age)/Math.Max(1,w-w/2));
                threatWind=w-age;
                // Opponent could already be recovering (or could have taken a confirmed link).
                safe=(!b.Confirm && (b.Spent || age>=w+z.Active)) && age+3<b.Length;
            }
            else if(b.Mode==Motion.Recoil || b.Stunned || b.Mode==Motion.Block || b.Mode==Motion.Escape)
            {
                busy=age<b.Length;
                safe=busy && b.Mode!=Motion.Escape && !b.Staggered;
            }
            var drift=b.Drift;
            for(int i=0;i<elapsed;i++) x+=drift.Next();
            x=Clamp(x,Fight.Left,Fight.Right);
            if (Math.Abs(a.Y-b.Y)<Fight.BodyHeight && (x-a.X)*(b.X-a.X)<=0 && Math.Abs(b.X-a.X)>0)
            {
                // A Rien slide or forward dodge can truly cross; otherwise the gap prevents crossing.
                if(!b.IsRien && b.Mode!=Motion.Evade) x=Clamp(a.X+Sign(b.X-a.X)*Fight.Gap,Fight.Left,Fight.Right);
            }
            int side=Sign(x-a.X), d=Math.Abs(x-a.X);
                        if(Math.Abs(a.Y-b.Y)<Fight.BodyHeight) d=Math.Max(Fight.Gap,d);
            // Our immediate free-state facing can contradict a delayed cross/dodge.
            if(a.Free && hZero(a,b) && a.Face!=side && d<1000)
            {
                side=a.Face;d=Math.Min(500,d);x=Clamp(a.X+side*d,Fight.Left,Fight.Right);
            }
            int y=Height(b,elapsed,x,m.Platforms);
            gone=b.Protected && b.Protection>elapsed+3;
            return new Read {X=x,Y=y,Age=age,D=d,Side=side,Velocity=v,ThreatRange=threatRange,ThreatWind=threatWind,
                Remain=Math.Max(0,b.Length-age),Busy=busy,Threat=threat,Safe=safe,Gone=gone};
        }
        Key Emit(Key k)
        {
            return k;
        }
        Key Press(Fighter a,Key chord,bool boost=false)
        {
            if ((a.Previous & (chord & (Key.Attacks|Key.Dodge|Key.Jump|Key.Down))) == (chord & (Key.Attacks|Key.Dodge|Key.Jump|Key.Down)))
                return Emit(Key.None);
            if(boost && a.Ammo>0 && (a.Previous&Key.Special)==0) chord|=Key.Special;
            return Emit(chord);
        }
        Key Fire(Fighter a,Key key,bool boost)
        {
            if((a.Previous&key&Key.Attacks)!=0) return Emit(Key.None);
            return Press(a,key,boost);
        }
        static bool Link(Fighter a) {
#if DUL9
            if(a.IsSuper && !a.IsRien && !a.FullRoute) return a.LinkReady;
#endif
            return a.Confirm; }
        Key Follow(in StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            if(!Link(a) || a.Move.Ender || a.FullRoute) return 0;
            if((a.Buffer&Key.Attacks)!=0) return 0;
            if (m.Stop>0 && m.Stop!=3) return 0;
            if (a.Age>a.LinkEnd-1) return 0;
            Key k=0; Skill s=0; bool w=false;
            if(a.ManualStep>0)
            {
                s=MoveBook.Manual(a.Manual,a.ManualStep);
                k=a.RouteKey;
                w=a.Ammo>0 && (s==Skill.Thrust || s==Skill.Volley || s==Skill.Execute || (a.Manual==Route.Bullet && s==Skill.Twin));
                // Reserve the last round for the high impact execution finisher.
                if(a.Manual==Route.Execution && a.Ammo>1 && (s==Skill.Turn || s==Skill.Pursuit)) w=true;
            }
            else
            {
                switch(a.Skill)
                {
                    case Skill.Cut:
                        if(a.Stamina>=20 && !a.Airborne) { k=Key.K;s=Skill.Point;w=true; }
                        else { k=Key.J;s=Skill.Rise; }
                        break;
                    case Skill.Rise:
                        if(a.Stamina>=10 && a.Ammo>=2) { k=Key.K;s=Skill.Pierce; }
                        else { k=Key.J;s=Skill.Sever; }
                        w=a.Ammo>0 && b.Hp<300;
                        break;
                    case Skill.Point:
                        if(a.Stamina>=23 && !a.Airborne && (!b.EscapeReady || b.IsRien || a.Ammo>=2)) { k=Key.J|Key.K;s=Skill.Twin;w=true; }
                        else {k=Key.K;s=Skill.Pierce;w=true;}
                        break;
                    case Skill.Sweep:
                        if(a.Stamina>=17 && !a.Airborne && (a.Ammo>=2 || a.Stamina>=45) && (!b.EscapeReady || b.Hp<450))
                            { k=Key.K|Key.L;s=Skill.Thrust;w=true; }
                        else {k=Key.L;s=Skill.Return;}
                        break;
                    case Skill.Return:
                        k=Key.L;s=Skill.Sever;w=a.Ammo>0 && a.Ammo>=3;break;
                    default:
                        k=a.RouteKey;s=a.Move.Chain(k);break;
                }
            }
            if (s==Skill.None || !AirTactics.CanLink(m,s)) return 0;
            if((a.Previous&k)==k) return Emit(Key.None);
            return Press(a,k,w && a.Ammo>0);
        }

        public Key Next(StrategyFrame m)
        {
            if(m.Opponent.Role==Role.Verg) return vergPlan.Next(m);
            var a=m.Self; var b=m.Opponent;
            clock[m.Frame%32]=m.Remaining;
            if(m.Over || m.Knockout) return Emit(0);
            if(m.Unmask>0) return Emit(0);
            if(m.Intro>0)
                return Emit(0); // establish a new guard press on the thaw, not at cut-in.
            var r=Observe(m);
            if(m.OpponentFrame!=guardObs)
            {
                guardObs=m.OpponentFrame;
                if(b.Mode==Motion.Evade && prevOtherMode!=Motion.Evade) rivalDodges++;
                if(b.Attacking && prevOtherMode!=Motion.Attack && !b.Chasing && b.Lunging)
                {
                    if(b.RouteKey==Key.J) lightRipostes++;
                    else heavyRipostes++;
                }
                prevOtherMode=b.Mode;
                if(b.Mode==Motion.Walk && b.Direction!=b.Face) retreatSense=Math.Min(100,retreatSense+2);
                else if(m.OpponentFrame%3==0) retreatSense=Math.Max(0,retreatSense-1);
                if(b.Mode==Motion.Guard) guardSense=Math.Min(140,guardSense+2);
                else if(b.Mode==Motion.Block) guardSense=Math.Min(140,guardSense+1);
                else if(m.OpponentFrame%4==0) guardSense=Math.Max(0,guardSense-1);
            }
            int d=r.D, side=r.Side, raw=Math.Abs(a.X-b.X);
            Key front=Direction(side), away=Direction(-side), back=a.Face>0?Key.Left:Key.Right;
            int wall=side>0?a.X-Fight.Left:Fight.Right-a.X;
            int bonus=a.Riposte>1?370:0;
            int h=Math.Abs(a.Y-r.Y);
            if(a.Mode==Motion.Block && a.Age==0 && prevMode!=Motion.Block) {lastBlock=m.Frame; if(a.Length==3) parryTick=m.Frame;}
                        if(a.Mode==Motion.Recoil && a.Age==0 && prevMode!=Motion.Recoil)
            {
                if(a.Length<=16){clashFrame=m.Frame;clashKind=a.Length;clashCount++;}
            }
            prevMode=a.Mode;
            if(a.Attacking && a.Confirm) {failCount=0;clashCount=0;}
            if(a.Mode==Motion.Recoil && a.Age==0 && b.Role==Role.Verg) failCount=Math.Min(5,failCount+1);
            // Escape presses are retried across freezes because the enemy view is delayed.
            if(a.Stunned && a.EscapeReady && !a.Staggered && !a.Protected && !a.EscapeQueued &&
                (a.CanEscape(b) || b.IsRien && b.Combo>=2 && !b.IsSuper || b.Combo>=3 && !b.IsSuper))
                return Emit((a.Previous&Key.Guard)==0?Key.Guard:Key.None);
            if(a.Attacking && Link(a) && !a.Move.Ender && !a.FullRoute)
                return Emit(Follow(m));
            if(m.Stop>0) return Emit(0);
            bool grounded=!a.Airborne && a.JumpStart==0 && a.LandLag<=1;
            if(a.JumpStart>0) return Emit(front);
            if(a.Free && a.LandLag>1) return Emit(0);
            if(a.Mode==Motion.Block && a.Age>=a.Length-2 && a.Buffer==0 && !b.IsSuper)
            {
                if(a.Riposte>0 && a.Charged && a.Stamina>=20 && a.Length==3 && !b.Staggered)
                    return Press(a,back|Key.J,a.Ammo>1);
                if(a.Length==3 && d<750+bonus/4 || d<340)
                    return Press(a,Key.J,a.Ammo>0);
                if(a.Stamina>=10) return Press(a,Key.K,a.Ammo>0);
            }
                        if(a.Mode==Motion.Recoil && a.Age>=a.Length-1 && a.Length==16 && d<760 && a.Stamina>=8)
                return Emit(Key.Guard);
            if(!(a.Free || a.EarlyCounter || a.Mode==Motion.Dash))
            {
                if(a.Attacking && !a.Spent && !a.Confirm && a.CancelCost>=25 && a.Stamina>=45 && a.DodgeLock==0 &&
                    r.Threat && r.ThreatWind<=2 && d<r.ThreatRange+80 && h<160 &&
                    a.Age+Math.Max(0,r.ThreatWind)<a.Move.Wind-2 &&
                    (!b.IsRien || b.IsSuper))
                    return Press(a,front|Key.Dodge);
                return Emit(0);
            }
            if(a.Mode==Motion.Dash && (a.Age<2 || m.Frame<retreatDashUntil && a.Hp>b.Hp)) return Emit(0);
            bool evasion=a.DodgeLock==0 && (grounded || a.Airborne && !a.AirDodgeUsed) &&
                a.Stamina>=(!a.EyeHot?15:20);
            if(grounded && b.IsRien && b.IsSuper && b.Spent && b.R.Tier<2 && !b.ScytheGuard &&
                a.Charged && a.Stamina>=20 && r.Remain>=22 && d<690+bonus && h<170)
                return Fire(a,back|Key.J,a.Ammo>1);
            if(grounded && b.IsRien && b.IsSuper && !b.Spent)
            {
                if(evasion && (a.Stamina<14 || a.ParryLock>0) && r.ThreatWind<=2) return Press(a,front|Key.Dodge);
                return Emit(Key.Guard);
            }
            if(a.Airborne)
            {
                if(h>240 && Math.Abs(Height(a,8,a.X,m.Platforms)-Height(b,Math.Max(0,r.Age-b.Age)+8,r.X,m.Platforms))>220)
                    return Emit(d>280?front:Key.None);
                if(evasion && r.Threat && r.ThreatWind<3 && d<r.ThreatRange+65 && h<160) return Press(a,front|Key.Dodge);
                if(a.RabbitTime>1 && d<570+bonus && h<160) return Fire(a,Key.J,false);
                if(d<345+bonus && h<185) return Fire(a,Key.J,a.Ammo>3 && b.Attacking);
                if(d<565+bonus && h<150 && a.Stamina>=10) return Fire(a,Key.K,a.Ammo>0);
                if(d<710+bonus && h<205 && a.Stamina>=15) return Fire(a,Key.L,false);
                return Emit(front);
            }
            // Cover newly visible cinematic even when the opponent action is still hidden.
            if(b.IsSuper && !b.Spent && r.Threat && d<r.ThreatRange+240 && h<210)
            {
                if(evasion && r.ThreatWind<=2 && a.Mode!=Motion.Guard && a.Stamina>=28) return Press(a,front|Key.Dodge);
                return Emit(Key.Guard);
            }
            if(a.OnPlatform && r.Y<120 && raw>160 && !b.Airborne)
            {
                if(d>600 || b.Mode==Motion.Walk && b.Direction==side) return Emit(front);
                return Press(a,Key.Down);
            }
            if(b.OnPlatform && !a.OnPlatform && h>180)
            {
                if(d<700 && a.Stamina>=10) return Press(a,front|Key.Jump);
                return Emit(front);
            }
            if(h>250 && b.Airborne && !b.Stunned)
            {
                int landing=Height(b,Math.Max(0,r.Age-b.Age)+9,r.X,m.Platforms);
                if(Math.Abs(a.Y-landing)>190)
                    return Emit(d>380?front:d<310 && wall>260?away:Key.None);
            }
            bool winning=a.Hp>b.Hp+15;
            bool needAmmo=a.Ammo<=1;
            int towardVel=-side*r.Velocity;
            int expected=Math.Max(Fight.Gap,d-towardVel*8);
            bool rest=a.Stamina<23 && bonus==0;
            // Verg's opener explicitly costs shield or health. Do not feed endless clashes.
            bool verg=b.Role==Role.Verg;
            bool danger=r.Threat && d<r.ThreatRange+115 && h<205 && (b.Face==-side || b.IsRien || b.X==a.X);
            #if DUL9
            if(a.Free && a.Charged && a.Stamina>=20 && !a.Airborne && !b.Protected && !b.IsSuper && h<180 && d<1200) return Fire(a,back|Key.J,a.Ammo>1);
#endif
            if(b.IsRien && a.Free && !r.Safe && bonus==0 && h<210 && d<1000 && a.Stamina>=8 && !b.Staggered && !b.Protected) return Emit(Key.Guard);
            // A long equal-HP standstill calls for a measured late approach, not an
            // early rush into a prepared parry. Save ammunition and stamina until then.
            if(b.Role==Role.Val && a.Free && grounded && a.Hp==b.Hp && a.Hp>=2950 && m.Remaining<600 && h<185 && !b.IsSuper)
            {
                if(d>1100 && a.Stamina>35) return Emit((a.Previous&front)!=0?Key.None:front);
                if(d>800) return Emit(front);
                if(m.Remaining>18)
                {
                    if(d<675 && b.Mode!=Motion.Guard && a.Stamina>=8) return Emit(Key.Guard);
                    if(d>700) return Emit(front);
                    return Emit(0);
                }
                if(d<740 && a.Stamina>=15) return Fire(a,Key.L,a.Ammo>0);
                if(d<620 && a.Stamina>=10) return Fire(a,Key.K,a.Ammo>0);
                return Emit(front);
            }
            if(b.Role==Role.Val && a.Free && !r.Safe && bonus==0 && h<185 && !b.Protected && !b.Staggered && !b.IsSuper) { if(a.Hp>=b.Hp && d<900 && wall>250) return Emit(away); if(d<660 && a.Stamina>=10 && b.Mode!=Motion.Guard) return Emit(Key.Guard); if(d>900 && a.Hp>=b.Hp) return Emit(a.Ammo<5&&!a.SpecialUsed?Key.Special:Key.None); }
            // The current parry/evade reward is stronger evidence than an old opponent wind-up.
                        if(m.Frame<=baitUntil && a.Free && d<920 && a.Stamina>=8 && m.Frame-parryTick>7) return Emit(Key.Guard);
            if(a.Riposte>1 && h<175 && d<925 && !b.IsSuper)
            {
                if(a.Charged && a.Stamina>=20 && !b.Staggered && m.Frame-parryTick<38 && d<970)
                    return Fire(a,back|Key.J,a.Ammo>1);
                if(a.RabbitTime>1 && d<900) return Fire(a,Key.J,a.Ammo>=3);
                if(clashCount>=1 && a.ParryLock==0 && heavyRipostes<=lightRipostes+1 && clashKind>=8 && m.Frame-clashFrame<40 &&
                    d<855 && a.Mode!=Motion.Guard && a.Stamina>=8 && !b.Stunned && guardSense<38)
                {
                    baitUntil=m.Frame+7;return Emit(Key.Guard);
                }
                if(!b.IsRien && d<740 && (heavyRipostes<=lightRipostes+1 || d<420)) return Fire(a,Key.J,a.Ammo>0);
                if(a.Stamina>=10 && d>365) return Fire(a,Key.K,a.Ammo>0);
                if(d<735) return Fire(a,Key.J,a.Ammo>0);
                if(a.Stamina>=15) return Fire(a,Key.L,a.Ammo>=4);
            }            // If foe is now in recoverable range after a block, press before delayed reads.
            if(m.Frame-lastBlock<26 && lastBlock>0 && !b.IsSuper && h<160 && a.Free && d<690 && a.Stamina>=10)
                return Fire(a,Key.K,a.Ammo>0);
            if(danger && r.ThreatWind<=3)
            {
                if(a.Mode==Motion.Guard) return Emit(Key.Guard);
                if(a.ParryLock==0 && !a.Airborne && a.Stamina>=8) return Emit(Key.Guard);
                if(evasion && a.Stamina>=24 && (a.ParryLock>0 || a.Stamina>=55)) return Press(a,front|Key.Dodge);
                if(a.Mode!=Motion.Dash) return Emit(Key.Guard);
            }
            if(danger && r.ThreatWind>3 && r.ThreatWind<9)
            {
                if(a.ParryLock==0 && r.ThreatWind<=6 && a.Stamina>=8) return Emit(Key.Guard);
                if(evasion && r.ThreatWind<6 && a.ParryLock>0 && a.Stamina>35) return Press(a,front|Key.Dodge);
                // Stay just outside a live blade, then punish on its recovery.
                if(wall>180 && d>390 && !r.Safe) return Emit(away);
            }
            if(a.Charged && !a.Airborne && a.Stamina>=20 && h<115 && !b.Staggered &&
                (d<665+bonus && bonus>0 && (m.Frame-parryTick<30 || b.Mode==Motion.Recoil && r.Remain>=12) ||
                d<535 && r.Safe && r.Remain>=18 && b.Mode!=Motion.Guard ||
                d<420 && b.Stamina<8 && !r.Threat ||
                d<500 && a.Hp<420 && b.Mode!=Motion.Guard && !r.Threat))
                return Fire(a,back|Key.J,a.Ammo>1);
            if(a.RabbitTime>1 && d<575+bonus && h<165 && (a.Riposte>0 || r.Safe))
                return Fire(a,Key.J,a.Ammo>2);
            if(r.Gone) return Emit(d>520?front:wall>350?away:Key.None);
            if(d>1140 && needAmmo && !b.Staggered && a.Free && (!a.SpecialUsed) &&
                (r.Velocity*side>=0 || d>1540 || a.ResupplyTicks>=13) && !r.Threat)
                return Emit(Key.Special|(winning && wall>240?away:Key.None));
            if(a.ResupplyTicks>0 && a.Free && d>870 && !danger && (!a.SpecialUsed))
                return Emit(Key.Special|(wall>240?away:Key.None));
            if(a.Free && a.SpecialUsed && a.Ammo==0 && d>850) return Emit(0);
            // Special escape is an actual input maneuver, not a blind perpetual walk.
            int lead=a.Hp-b.Hp;
            bool defensive=guardSense>=38 || rivalDodges>=2;
            bool preserve=lead>0 && (defensive || m.Remaining<300 || (lead>60 && m.Remaining<900) ||
                (verg && b.Shield==0 && lead>260 && b.Hp<2250) || (a.Hp<450 && lead>30));
            if(preserve && !r.Safe && bonus==0 && !b.Staggered)
            {
                if(wall<460)
                {
                    if(d<680 && evasion) return Press(a,front|Key.Dodge);
                    if(d>850) return Emit(a.Ammo<5 && a.Free && !a.SpecialUsed?Key.Special:Key.None);
                    if(a.ParryLock==0 && a.Stamina>=8 && d<700) return Emit(Key.Guard);
                }
                if(wall>630 && d<1150 && a.Stamina>=36 && a.Free)
                {
                    retreatDashUntil=m.Frame+13;
                    return Emit((a.Previous&away)!=0?Key.None:away);
                }
                if(wall>300 && d<1150) return Emit(away);
                if(d>850) return Emit(a.Ammo<5 && a.Free && !a.SpecialUsed?Key.Special:Key.None);
            }            if(rest && !r.Safe && d>370 && d<1050 && !b.Staggered)
            {
                if(a.Mode==Motion.Guard && danger) return Emit(Key.Guard);
                if(wall>210) return Emit(away);
                if(a.Stamina>=8 && d<540 && !a.Airborne && a.ParryLock==0) return Emit(Key.Guard);
            }
            if(b.Staggered && r.Remain<4) return Emit(d>620?front:Key.None);
            if(a.Mode==Motion.Guard && !danger && b.Attacking && !r.Safe && h<150 && d<650 && r.ThreatWind<4)
                return Emit(Key.Guard);
            if(a.Riposte>0 && d<870 && h<160)
            {
                if(!b.IsRien && d<735 && (heavyRipostes<=lightRipostes+1 || d<420)) return Fire(a,Key.J,a.Ammo>0);
                if(a.Ammo>0 && a.Stamina>=10 && d>420) return Fire(a,Key.K,true);
                if(d<690) return Fire(a,Key.J,a.Ammo>0);
                if(a.Stamina>=15) return Fire(a,Key.L,false);
            }
            // Handle a delayed dodge landing; our true facing is immediate.
            if(b.Mode==Motion.Evade && r.Age<21 && h<190)
            {
                if(r.Age<10)
                {
                    if(d>660) return Emit(front);
                    return Emit(d>420?front:Key.None);
                }
                if((b.Direction==b.Face || b.Crossed) && a.ParryLock==0 && a.Stamina>=10 && d<660)
                {baitUntil=m.Frame+4;return Emit(Key.Guard);}
            }
            if(rivalDodges>=2 && !r.Safe && !r.Threat && !b.Stunned && b.DodgeLock<=Math.Max(0,r.Age-b.Age)+4 &&
                h<180 && d>420 && d<880 && a.Riposte==0 && a.Stamina>=12 && guardSense<38)
            {
                if(m.Frame<dodgeProbeUntil) return Emit(d>655?Key.None:Key.Guard);
                if(m.Frame>=nextDodgeProbe)
                {
                    if(d>680) return Emit(towardVel>10?Key.None:front);
                    dodgeProbeUntil=m.Frame+11;nextDodgeProbe=m.Frame+32;
                    return Emit(Key.Guard);
                }
            }
            if(b.Mode==Motion.Guard && h<165)
            {
                if(d>380) return Emit(front);
                int elapsed=Math.Max(0,r.Age-b.Age);
                int phase=24-b.ParryLock+elapsed;
                int wind=a.Ammo>0?4:6;
                int impact=(phase+wind+1)%25;
                bool safe=guardSense>=18 && (impact>6 && impact<24) || b.Age>=28 || b.Stamina<8;
                if(!safe && b.Stamina>=8) return Emit(0);
                return Fire(a,Key.J,a.Ammo>=3);
            }
            if(b.IsRien && retreatSense>=18 && towardVel<-4 && b.Mode==Motion.Walk && h<170 && !r.Threat && !r.Safe)
            {
                // Don't spend a short-range stab on a moving-away body. Close first,
                // with a long sweep only when projected end of its startup is in range.
                if(d>530) return Emit(front);
                if(d>385 && a.Stamina>=15) return Fire(a,Key.L,a.Ammo>0);
                if(d>275 && a.Stamina>=10) return Fire(a,Key.K,a.Ammo>0);
            }
            if(b.IsRien && h<150 && d<465 && !r.Safe && a.Stamina>=10 && a.Ammo>0)
                return Fire(a,Key.K,true);            if(h<160 && d<360+bonus && (r.Safe || !b.Attacking || r.ThreatWind>6))
                return Fire(a,Key.J,a.Ammo>0 && (b.IsRien || b.Attacking || a.Stamina>=40));
                        // Start long swing before an approaching enemy enters its shorter opener range.
            if(h<200 && a.Stamina>=15 && !r.Safe && !r.Threat && d>=450 && b.Mode!=Motion.Guard &&
                (d<750+bonus || towardVel>6 && expected<740 && d<1040) && !b.IsRien)
                return Fire(a,Key.L,a.Ammo>0 && a.Stamina>=23);
            // Rien can close with a hidden, very fast sliding stab. Make the approach
            // expensive by parrying at the likely contact distance; punish confirmed recovery.
            if (b.IsRien && !r.Safe && h<185 && a.Mode!=Motion.Dash && !b.IsSuper && !b.Stunned &&
                d<785 && d>360 && a.Stamina>=12 && (towardVel>4 || b.Free || b.Attacking))
            {
                if (a.ParryLock==0 && (d<640 || towardVel>12 && d<800) && a.Mode!=Motion.Guard)
                    return Emit(Key.Guard);
                if(a.Mode==Motion.Guard && a.Age<8 && !r.Safe) return Emit(Key.Guard);
                if(evasion && a.Stamina>=45 && d<515 && a.ParryLock>0 && !r.Safe) return Press(a,front|Key.Dodge);
            }
            if(h<155 && a.Stamina>=10 && (d<630+bonus || (towardVel>5 && expected<620 && d<935)))
            {
                if(verg && failCount>=2 && !r.Safe && bonus==0 && a.ParryLock==0 && d<480 && b.Stamina>=12)
                    return Emit(Key.Guard);
                return Fire(a,Key.K,a.Ammo>0);
            }
            if(h<205 && a.Stamina>=15 && (d<690+bonus || d<870 && towardVel>15 && expected<645))
                return Fire(a,Key.L,false);
            if(d<380 && h<170) return Fire(a,Key.J,a.Ammo>0 && a.Stamina<12);
            if(d>960 && towardVel<-6 && !winning && a.Stamina>=40 && a.Free)
                return Emit((a.Previous&front)!=0?Key.None:front);
            if(d>1050 && d<1600 && towardVel>14 && a.Free && !b.Staggered && a.Stamina>=30 && !preserve) return Emit(a.Ammo<=2 && !a.SpecialUsed ? Key.Special : Key.None);
            if(d>800 || d>680 && rest) return Emit(front);
            if(d>350) return Emit(front);
            return Emit(Key.Guard);
        }
    }
}


namespace Duel.Core.Defenders
{
    internal sealed class DotBossValPlan : IDuelStrategy
    {
        // Store public clock history to discount freezes from the observed twelve-frame delay.
        readonly int[] clock = new int[32];
        int parryTick=-100; bool longApproach;
        int failCount, lastBlock; int clashFrame=-100, clashCount, clashKind, baitUntil=0;
        Motion prevMode;
        struct Read
        {
            public int X, Y, Age, D, Side, Velocity, ThreatRange, ThreatWind, Remain;
            public bool Busy, Threat, Safe, Gone;
        }
        static int Clamp(int n,int lo,int hi) => Math.Max(lo,Math.Min(hi,n));
        static int Sign(int n) => n >= 0 ? 1 : -1;
        static Key Direction(int side) => side > 0 ? Key.Right : Key.Left;
        static bool hZero(Fighter a,Fighter b)=>Math.Abs(a.Y-b.Y)<Fight.BodyHeight;
        static int Height(Fighter b,int frames,int x,bool platforms)
        {
            if (!b.Airborne) return b.OnPlatform && !Fight.AbovePlatform(x) ? Math.Max(0,b.Y-frames*12) : b.Y;
            int y=b.Y+b.SpeedY*frames-Fight.JumpHeight*frames*(frames+1)/400;
            if (platforms && b.Y>Fight.PlatformHeight && Fight.AbovePlatform(x)) return Math.Max(Fight.PlatformHeight,y);
            return Math.Max(0,y);
        }
        Read Observe(in StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            int elapsed=Math.Max(0,Math.Min(12,m.Frame-m.OpponentFrame));
            if (elapsed>0 && m.OpponentFrame>=0) elapsed=Clamp(clock[m.OpponentFrame%32]-m.Remaining,0,elapsed);
            int x=b.X, v=0, age=b.Age+elapsed;
            if (b.Free && b.Mode==Motion.Walk)
            {
                v=b.Direction*(b.Supplying?12:b.Direction!=b.Face?Fight.BackSpeed:b.Running?Fight.RunSpeed:Fight.WalkSpeed);
                if(b.Airborne) v=b.Direction*25;
                v=v*(100+b.Speed)/100;
                x+=v*elapsed;
            }
            else if(b.Mode==Motion.Dash)
            {
                v=b.Direction*Fight.DashSpeed*(100+b.Speed)/100;
                x+=v*Math.Min(elapsed,Math.Max(0,b.Length-b.Age));
            }
            else if(b.Mode==Motion.Evade)
            {
                v=b.Crossed?0:b.Direction*(b.Direction==b.Face?62:38);
                x+=v*Math.Min(elapsed,Math.Max(0,12-b.Age));
            }
            int threatRange=0, threatWind=0;
            bool busy=false, threat=false, safe=false, gone=false;
            if(b.Attacking)
            {
                var z=b.Move;
                bool blind=b.IsRien && b.R.Index<0;
                int w=blind?(b.RouteKey==Key.J?10:b.RouteKey==Key.K?10:13):z.Wind;
                int travel=blind?(b.RouteKey==Key.J?65:b.RouteKey==Key.K?80:70):z.Travel+(b.Lunging?370:0);
                int range=blind?(b.RouteKey==Key.K?330:b.RouteKey==Key.J?310:320):z.Reach;
                if(b.IsRien && !b.IsSuper && !b.Crossed)
                {
                    if(b.R.Dir>0) travel+=b.RouteKey==Key.K?445:b.RouteKey==Key.L?265:155;
                    else if(b.R.Dir<0) travel-=45;
                }
                if(!b.Chasing && !b.Crossed)
                {
                    int half=w/2, steps=w-half;
                    x+=b.Face*travel*(Clamp(age-half,0,steps)-Clamp(b.Age-half,0,steps))/Math.Max(1,steps);
                }
                busy=age<b.Length;
                threat=!b.Spent && age<w+z.Active+2;
                threatRange=Math.Max(range,220)+Math.Max(0,travel*(w-age)/Math.Max(1,w-w/2));
                threatWind=w-age;
                // Opponent could already be recovering (or could have taken a confirmed link).
                safe=(!b.Confirm && (b.Spent || age>=w+z.Active)) && age+3<b.Length;
            }
            else if(b.Mode==Motion.Recoil || b.Stunned || b.Mode==Motion.Block || b.Mode==Motion.Escape)
            {
                busy=age<b.Length;
                safe=busy && b.Mode!=Motion.Escape && !b.Staggered;
            }
            var drift=b.Drift;
            for(int i=0;i<elapsed;i++) x+=drift.Next();
            x=Clamp(x,Fight.Left,Fight.Right);
            if (Math.Abs(a.Y-b.Y)<Fight.BodyHeight && (x-a.X)*(b.X-a.X)<=0 && Math.Abs(b.X-a.X)>0)
            {
                // A Rien slide or forward dodge can truly cross; otherwise the gap prevents crossing.
                if(!b.IsRien && b.Mode!=Motion.Evade) x=Clamp(a.X+Sign(b.X-a.X)*Fight.Gap,Fight.Left,Fight.Right);
            }
            int side=Sign(x-a.X), d=Math.Abs(x-a.X);
                        if(Math.Abs(a.Y-b.Y)<Fight.BodyHeight) d=Math.Max(Fight.Gap,d);
            // Our immediate free-state facing can contradict a delayed cross/dodge.
            if(a.Free && hZero(a,b) && a.Face!=side && d<1000)
            {
                side=a.Face;d=Math.Min(500,d);x=Clamp(a.X+side*d,Fight.Left,Fight.Right);
            }
            int y=Height(b,elapsed,x,m.Platforms);
            gone=b.Protected && b.Protection>elapsed+3;
            return new Read {X=x,Y=y,Age=age,D=d,Side=side,Velocity=v,ThreatRange=threatRange,ThreatWind=threatWind,
                Remain=Math.Max(0,b.Length-age),Busy=busy,Threat=threat,Safe=safe,Gone=gone};
        }
        Key Emit(Key k)
        {
            return k;
        }
        Key Press(Fighter a,Key chord,bool boost=false)
        {
            if ((a.Previous & (chord & (Key.Attacks|Key.Dodge|Key.Jump|Key.Down))) == (chord & (Key.Attacks|Key.Dodge|Key.Jump|Key.Down)))
                return Emit(Key.None);
            if(boost && a.Ammo>0 && (a.Previous&Key.Special)==0) chord|=Key.Special;
            return Emit(chord);
        }
        Key Fire(Fighter a,Key key,bool boost)
        {
            if((a.Previous&key&Key.Attacks)!=0) return Emit(Key.None);
            return Press(a,key,boost);
        }
        static bool Link(Fighter a) {
#if DUL9
            if(a.IsSuper && !a.IsRien && !a.FullRoute) return a.LinkReady;
#endif
            return a.Confirm; }
        Key Follow(in StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            if(!Link(a) || a.Move.Ender || a.FullRoute) return 0;
            if((a.Buffer&Key.Attacks)!=0) return 0;
            if (m.Stop>0 && m.Stop!=3) return 0;
            if (a.Age>a.LinkEnd-1) return 0;
            Key k=0; Skill s=0; bool w=false;
            if(a.ManualStep>0)
            {
                s=MoveBook.Manual(a.Manual,a.ManualStep);
                k=a.RouteKey;
                w=a.Ammo>0 && (s==Skill.Thrust || s==Skill.Volley || s==Skill.Execute || (a.Manual==Route.Bullet && s==Skill.Twin));
                // Reserve the last round for the high impact execution finisher.
                if(a.Manual==Route.Execution && a.Ammo>1 && (s==Skill.Turn || s==Skill.Pursuit)) w=true;
            }
            else
            {
                switch(a.Skill)
                {
                    case Skill.Cut:
                        if(a.Stamina>=20 && !a.Airborne) { k=Key.K;s=Skill.Point;w=true; }
                        else { k=Key.J;s=Skill.Rise; }
                        break;
                    case Skill.Rise:
                        if(a.Stamina>=10 && a.Ammo>=2) { k=Key.K;s=Skill.Pierce; }
                        else { k=Key.J;s=Skill.Sever; }
                        w=a.Ammo>0 && b.Hp<300;
                        break;
                    case Skill.Point:
                        if(a.Stamina>=23 && !a.Airborne && (!b.EscapeReady || b.IsRien || a.Ammo>=2)) { k=Key.J|Key.K;s=Skill.Twin;w=true; }
                        else {k=Key.K;s=Skill.Pierce;w=true;}
                        break;
                    case Skill.Sweep:
                        if(a.Stamina>=17 && !a.Airborne && (a.Ammo>=2 || a.Stamina>=45) && (!b.EscapeReady || b.Hp<450))
                            { k=Key.K|Key.L;s=Skill.Thrust;w=true; }
                        else {k=Key.L;s=Skill.Return;}
                        break;
                    case Skill.Return:
                        k=Key.L;s=Skill.Sever;w=a.Ammo>0 && a.Ammo>=3;break;
                    default:
                        k=a.RouteKey;s=a.Move.Chain(k);break;
                }
            }
            if (s==Skill.None || !AirTactics.CanLink(m,s)) return 0;
            if((a.Previous&k)==k) return Emit(Key.None);
            return Press(a,k,w && a.Ammo>0);
        }

        public Key Next(StrategyFrame m)
        {
            var a=m.Self; var b=m.Opponent;
            if(m.Frame==0) longApproach=Math.Abs(a.X-b.X)>2700;
            clock[m.Frame%32]=m.Remaining;
            if(m.Over || m.Knockout) return Emit(0);
            if(m.Unmask>0) return Emit(0);
            if(m.Intro>0)
                return Emit(0); // establish a new guard press on the thaw, not at cut-in.
            var r=Observe(m);
            int d=r.D, side=r.Side, raw=Math.Abs(a.X-b.X);
            Key front=Direction(side), away=Direction(-side), back=a.Face>0?Key.Left:Key.Right;
            int wall=side>0?a.X-Fight.Left:Fight.Right-a.X;
            int bonus=a.Riposte>1?370:0;
            int h=Math.Abs(a.Y-r.Y);
            if(a.Mode==Motion.Block && a.Age==0 && prevMode!=Motion.Block) {lastBlock=m.Frame; if(a.Length==3) parryTick=m.Frame;}
                        if(a.Mode==Motion.Recoil && a.Age==0 && prevMode!=Motion.Recoil)
            {
                if(a.Length<=16){clashFrame=m.Frame;clashKind=a.Length;clashCount++;}
            }
            prevMode=a.Mode;
            if(a.Attacking && a.Confirm) {failCount=0;clashCount=0;}
            if(a.Mode==Motion.Recoil && a.Age==0 && b.Role==Role.Verg) failCount=Math.Min(5,failCount+1);
            // Escape presses are retried across freezes because the enemy view is delayed.
            if(a.Stunned && a.EscapeReady && !a.Staggered && !a.Protected && !a.EscapeQueued &&
                (a.CanEscape(b) || b.IsRien && b.Combo>=2 && !b.IsSuper || b.Combo>=3 && !b.IsSuper))
                return Emit((a.Previous&Key.Guard)==0?Key.Guard:Key.None);
            if(a.Attacking && Link(a) && !a.Move.Ender && !a.FullRoute)
                return Emit(Follow(m));
            if(m.Stop>0) return Emit(0);
            bool grounded=!a.Airborne && a.JumpStart==0 && a.LandLag<=1;
            if(a.JumpStart>0) return Emit(front);
            if(m.Frame<18 && a.Free && d<1200 && wall>200) return Emit(away);
            if(a.Free && a.LandLag>1) return Emit(0);
            if(a.Mode==Motion.Block && a.Age>=a.Length-2 && a.Buffer==0 && a.Stamina>=10 && !b.IsSuper) { if(a.Riposte>0 && a.Charged && a.Stamina>=20) return Press(a,back|Key.J,a.Ammo>1); return Press(a,Key.K,a.Ammo>0); }
                        if(a.Mode==Motion.Recoil && a.Age>=a.Length-1 && a.Length==16 && d<760 && a.Stamina>=8)
                return Emit(Key.Guard);
            if(!(a.Free || a.EarlyCounter || a.Mode==Motion.Dash))
            {
                if(a.Attacking && !a.Spent && !a.Confirm && a.CancelCost>=25 && a.Stamina>=45 && a.DodgeLock==0 &&
                    r.Threat && r.ThreatWind<=2 && d<r.ThreatRange+80 && h<160 &&
                    a.Age+Math.Max(0,r.ThreatWind)<a.Move.Wind-2 &&
                    (!b.IsRien || b.IsSuper))
                    return Press(a,front|Key.Dodge);
                return Emit(0);
            }
            if(a.Mode==Motion.Dash && a.Age<2) return Emit(0);
            bool evasion=a.DodgeLock==0 && (grounded || a.Airborne && !a.AirDodgeUsed) &&
                a.Stamina>=(!a.EyeHot?15:20);
            if(grounded && b.IsRien && b.IsSuper && !b.Spent)
            {
                if(evasion && (a.Stamina<14 || a.ParryLock>0) && r.ThreatWind<=2) return Press(a,front|Key.Dodge);
                return Emit(Key.Guard);
            }
            if(a.Airborne)
            {
                if(h>240 && Math.Abs(Height(a,8,a.X,m.Platforms)-Height(b,Math.Max(0,r.Age-b.Age)+8,r.X,m.Platforms))>220)
                    return Emit(d>280?front:Key.None);
                if(evasion && r.Threat && r.ThreatWind<3 && d<r.ThreatRange+65 && h<160) return Press(a,front|Key.Dodge);
                if(a.RabbitTime>1 && d<570+bonus && h<160) return Fire(a,Key.J,false);
                if(d<345+bonus && h<185) return Fire(a,Key.J,a.Ammo>3 && b.Attacking);
                if(d<565+bonus && h<150 && a.Stamina>=10) return Fire(a,Key.K,a.Ammo>0);
                if(d<710+bonus && h<205 && a.Stamina>=15) return Fire(a,Key.L,false);
                return Emit(front);
            }
            // Cover newly visible cinematic even when the opponent action is still hidden.
            if(b.IsSuper && !b.Spent && r.Threat && d<r.ThreatRange+240 && h<210)
            {
                if(evasion && r.ThreatWind<=2 && a.Mode!=Motion.Guard && a.Stamina>=28) return Press(a,front|Key.Dodge);
                return Emit(Key.Guard);
            }
            if(a.OnPlatform && r.Y<120 && raw>160 && !b.Airborne)
            {
                if(d>600 || b.Mode==Motion.Walk && b.Direction==side) return Emit(front);
                return Press(a,Key.Down);
            }
            if(b.OnPlatform && !a.OnPlatform && h>180)
            {
                if(d<700 && a.Stamina>=10) return Press(a,front|Key.Jump);
                return Emit(front);
            }
            if(h>250 && b.Airborne && !b.Stunned)
            {
                int landing=Height(b,Math.Max(0,r.Age-b.Age)+9,r.X,m.Platforms);
                if(Math.Abs(a.Y-landing)>190)
                    return Emit(d>380?front:d<310 && wall>260?away:Key.None);
            }
            bool winning=a.Hp>b.Hp+15;
            bool needAmmo=a.Ammo<=1;
            int towardVel=-side*r.Velocity;
            int expected=Math.Max(Fight.Gap,d-towardVel*8);
            bool rest=a.Stamina<23 && bonus==0;
            // Verg's opener explicitly costs shield or health. Do not feed endless clashes.
            bool verg=b.Role==Role.Verg;
            bool danger=r.Threat && d<r.ThreatRange+115 && h<205 && (b.Face==-side || b.IsRien || b.X==a.X);
            #if DUL9
            if(a.Free && a.Charged && a.Stamina>=20 && !a.Airborne && !b.Protected && !b.IsSuper && h<180 && d<1200) return Fire(a,back|Key.J,a.Ammo>1);
#endif
            if(!longApproach && a.Free && b.Mode==Motion.Guard && h<170 && d<850 && a.Stamina>=15 && a.Hp<=b.Hp && b.Age>=6) return d>360?Emit(front):Fire(a,Key.J,a.Ammo>0);
            if(longApproach && a.Free && !r.Safe && bonus==0 && h<185 && !b.Protected && !b.Staggered && !b.IsSuper) { if(a.Hp>=b.Hp && d<900 && wall>250) return Emit(away); if(d<660 && a.Stamina>=10 && b.Mode!=Motion.Guard) return Emit(Key.Guard); if(d>900 && a.Hp>=b.Hp) return Emit(a.Ammo<5&&!a.SpecialUsed?Key.Special:Key.None); }
            if(!longApproach && a.Free && !r.Safe && bonus==0 && h<185 && !b.Staggered && !b.Protected && !b.IsSuper) { if(d<720 && wall>250 && towardVel>0) return Emit(away); if(d<560 && a.Stamina>=8) return Emit(Key.Guard); if(d<950 && towardVel>8) return Emit(Key.None); }
            // The current parry/evade reward is stronger evidence than an old opponent wind-up.
                        if(m.Frame<=baitUntil && a.Free && d<920 && a.Stamina>=8) return Emit(Key.Guard);
            if(a.Riposte>1 && h<175 && d<925 && !b.IsSuper)
            {
                if(a.Charged && a.Stamina>=20 && !b.Staggered && m.Frame-parryTick<38 && d<970)
                    return Fire(a,back|Key.J,a.Ammo>1);
                if(a.RabbitTime>1 && d<900) return Fire(a,Key.J,a.Ammo>=3);
                if(a.Stamina>=10 && d>520) return Fire(a,Key.K,a.Ammo>0);
                if(d<725) return Fire(a,Key.J,a.Ammo>0 && d>410);
                if(a.Stamina>=15) return Fire(a,Key.L,a.Ammo>=4);
            }
            // If foe is now in recoverable range after a block, press before delayed reads.
            if(m.Frame-lastBlock<26 && lastBlock>0 && !b.IsSuper && h<160 && a.Free && d<690 && a.Stamina>=10)
                return Fire(a,Key.K,a.Ammo>0);
            if(danger && r.ThreatWind<=3)
            {
                if(a.Mode==Motion.Guard) return Emit(Key.Guard);
                if(a.ParryLock==0 && !a.Airborne && a.Stamina>=8) return Emit(Key.Guard);
                if(evasion && a.Stamina>=24 && (a.ParryLock>0 || a.Stamina>=55)) return Press(a,front|Key.Dodge);
                if(a.Mode!=Motion.Dash) return Emit(Key.Guard);
            }
            if(danger && r.ThreatWind>3 && r.ThreatWind<9)
            {
                if(a.ParryLock==0 && r.ThreatWind<=6 && a.Stamina>=8) return Emit(Key.Guard);
                if(evasion && r.ThreatWind<6 && a.ParryLock>0 && a.Stamina>35) return Press(a,front|Key.Dodge);
                // Stay just outside a live blade, then punish on its recovery.
                if(wall>180 && d>390 && !r.Safe) return Emit(away);
            }
            if(a.Charged && !a.Airborne && a.Stamina>=20 && h<115 &&
                (d<665+bonus && bonus>0 && (m.Frame-parryTick<30 || b.Mode==Motion.Recoil && r.Remain>=12) ||
                d<535 && r.Safe && r.Remain>=18 && b.Mode!=Motion.Guard ||
                d<580 && b.Staggered && r.Remain>=18 ||
                d<420 && b.Stamina<8 && !r.Threat ||
                d<500 && a.Hp<420 && b.Mode!=Motion.Guard && !r.Threat))
                return Fire(a,back|Key.J,a.Ammo>1);
            if(a.RabbitTime>1 && d<575+bonus && h<165 && (a.Riposte>0 || r.Safe))
                return Fire(a,Key.J,a.Ammo>2);
            if(r.Gone) return Emit(d>520?front:wall>350?away:Key.None);
            if(d>1140 && needAmmo && !b.Staggered && a.Free && (!a.SpecialUsed) &&
                (r.Velocity*side>=0 || d>1540 || a.ResupplyTicks>=13) && !r.Threat)
                return Emit(Key.Special|(winning && wall>240?away:Key.None));
            if(a.ResupplyTicks>0 && a.Free && d>870 && !danger && (!a.SpecialUsed))
                return Emit(Key.Special|(wall>240?away:Key.None));
            if(a.Free && a.SpecialUsed && a.Ammo==0 && d>850) return Emit(0);
            // Special escape is an actual input maneuver, not a blind perpetual walk.
            int lead=a.Hp-b.Hp;
            bool preserve=lead>85 && (m.Remaining<650 || (verg && b.Shield==0 && lead>300 && b.Hp<2250) ||
                (a.Hp<450 && lead>30));
            if(preserve && !r.Safe && bonus==0 && !b.Staggered)
            {
                if(wall<450 && d<860 && evasion) return Press(a,front|Key.Dodge);
                if(wall>300 && d<970) return Emit(away);
                if(d>850) return Emit(a.Ammo<5 && a.Free && !a.SpecialUsed?Key.Special:Key.None);
            }
            if(rest && !r.Safe && d>370 && d<1050 && !b.Staggered)
            {
                if(a.Mode==Motion.Guard && danger) return Emit(Key.Guard);
                if(wall>210) return Emit(away);
                if(a.Stamina>=8 && d<540 && !a.Airborne && a.ParryLock==0) return Emit(Key.Guard);
            }
            if(b.Staggered && r.Remain<4) return Emit(d>620?front:Key.None);
            if(a.Mode==Motion.Guard && !danger && b.Attacking && !r.Safe && h<150 && d<650 && r.ThreatWind<4)
                return Emit(Key.Guard);
            if(a.Riposte>0 && d<870 && h<160)
            {
                if(a.Ammo>0 && a.Stamina>=10 && d>420) return Fire(a,Key.K,true);
                if(d<690) return Fire(a,Key.J,a.Ammo>2 && a.Stamina<15);
                if(a.Stamina>=15) return Fire(a,Key.L,false);
            }
            // Early interception against moving targets; choose short blade inside jab range.
            if(h<160 && d<360+bonus && (r.Safe || !b.Attacking || r.ThreatWind>6))
                return Fire(a,Key.J,a.Ammo>0 && (b.IsRien || b.Attacking || a.Stamina>=40));
                        // Start long swing before an approaching enemy enters its shorter opener range.
            if(h<200 && a.Stamina>=15 && !r.Safe && !r.Threat && d>=450 && b.Mode!=Motion.Guard &&
                (d<750+bonus || towardVel>6 && expected<740 && d<1040) && !b.IsRien)
                return Fire(a,Key.L,a.Ammo>0 && a.Stamina>=23);
            // Rien can close with a hidden, very fast sliding stab. Make the approach
            // expensive by parrying at the likely contact distance; punish confirmed recovery.
            if (b.IsRien && !r.Safe && h<185 && a.Mode!=Motion.Dash && !b.IsSuper && !b.Stunned &&
                d<785 && d>360 && a.Stamina>=12 && (towardVel>4 || b.Free || b.Attacking))
            {
                if (a.ParryLock==0 && (d<640 || towardVel>12 && d<800) && a.Mode!=Motion.Guard)
                    return Emit(Key.Guard);
                if(a.Mode==Motion.Guard && a.Age<8 && !r.Safe) return Emit(Key.Guard);
                if(evasion && a.Stamina>=45 && d<515 && a.ParryLock>0 && !r.Safe) return Press(a,front|Key.Dodge);
            }
            if(h<155 && a.Stamina>=10 && (d<630+bonus || (towardVel>5 && expected<620 && d<935)))
            {
                if(verg && failCount>=2 && !r.Safe && bonus==0 && a.ParryLock==0 && d<480 && b.Stamina>=12)
                    return Emit(Key.Guard);
                return Fire(a,Key.K,a.Ammo>0);
            }
            if(h<205 && a.Stamina>=15 && (d<690+bonus || d<870 && towardVel>15 && expected<645))
                return Fire(a,Key.L,false);
            if(d<380 && h<170) return Fire(a,Key.J,a.Ammo>0 && a.Stamina<12);
            if(d>1050 && d<1600 && towardVel>14 && a.Free && !b.Staggered && a.Stamina>=30 && !preserve) return Emit(a.Ammo<=2 && !a.SpecialUsed ? Key.Special : Key.None);
            if(d>800 || d>680 && rest) return Emit(front);
            if(d>350) return Emit(front);
            return Emit(Key.Guard);
        }
    }
}
