using System;

namespace Duel.Core
{
    // All clocks advance on combat ticks. Only button edges are collected during hit stop.
    public struct BladeState
    {
        internal Key Press, Release;
        internal int RemEnergy, RemCost, Back, Lifts, PerfectCount, StormReturns, PincerReturns;
        internal int GripTicks;
        public bool StormReturned { get; internal set; }
        public bool CleaveLift { get; internal set; }
        internal bool CleaveUsed;
        public bool EchoOnly { get; internal set; }
        internal bool Hold, Regrip, Spin, Slam, LongPin, Double, Charging, Pursue;
        internal bool Slowing;
        public bool Sheathing => Hold || Regrip;
        public bool IsCharging => Charging;
        public int EchoTicks, EchoX, EchoY, MarkLife, OtherX, PinX, PinY, Rain, Course, Beats;
        public bool ManualFace, Armed;
        internal int Hang, Goal, RiseTime, BounceFace;
    }

    public partial struct Fighter
    {
        public bool IsNinja => Role==Role.Ninja;
        internal const int EchoLifetime=180;
        internal bool BladeWarped => IsNinja && N.EchoTicks==EchoLifetime;
        public bool BladeFinale => IsNinja && Attacking && (Skill==Skill.NFinish || Skill==Skill.NExecute);
        internal bool BladeUntouchable => BladeFinale && Age>=Move.Wind && Age<Move.Wind+4;
        internal bool BladeRemote => IsNinja && (Skill==Skill.NRain || Skill>=Skill.NDim && Skill<=Skill.NPerfect3 || N.EchoOnly);
        internal bool HoldingExecution => !LegacyDimension && Chasing && Skill==Skill.NExecute &&
            Prior==Skill.NBall && Age<Fight.ExecutePose;
        public bool BladeEscape => Chasing && !Spent || Confirm && !Move.Ender && Age<Length;
        public bool DimensionCut => IsNinja && Skill>=Skill.NDim && Skill<=Skill.NPerfect3;
        public bool DimensionPair => DimensionCut && N.Double && (N.PinX-X)*(N.PinX-N.EchoX)<0;
        public bool BladeStorm => Skill==Skill.NPair || Skill==Skill.NStorm;
        public int BladeBeat => Age-Move.Wind-(BladeStorm?Fight.StormDelay:0);

        // Relative to the last real contact (including the delayed W stroke).
        // Art and input share this clock. Each swing must finish before the
        // blade returns. A quick link replaces the return pose immediately.
        public int SheathBeat
        {
            get
            {
                if(LegacySheath || !IsNinja || !Attacking || DimensionCut || BladeFinale || N.Charging)
                    return -1;
                int delay=Skill switch {
                    Skill.NDraw or Skill.NAirTwo or Skill.NStorm or Skill.NPair => 0,
                    Skill.NWheel or Skill.NVoid or Skill.NPass or Skill.NRain or Skill.NCross => 2,
                    Skill.NThird or Skill.NChase or Skill.NSlam or Skill.NMark => 3,
                    Skill.NRise or Skill.NBall => 4,
                    Skill.NSpin => 5,
                    Skill.NEnd or Skill.NCleave or Skill.NFall or Skill.NPress => 6,
                    _ => 1
                };
                return Math.Max(-1,BladeBeat-delay);
            }
        }
        public int RegripStart => Skill==Skill.NPerfect ? 1 : Skill==Skill.NPerfect2 ? 4 : -1;
    }

    // Stored in Match so a copied round, a training reset and a replay
    // cannot share a pending execution. Side also identifies the camera subject.
    internal struct SeverLock
    {
        internal int Side, X, Y;
        internal Contact Kind;
        internal bool Stagger, Brace, Armored;
    }

    public static partial class Fight
    {
        // Lock the opponent's feet at the glint. The clone has the old
        // assistance radius even when the real blade crosses the whole stage.
        public const int CutHalfWidth=155, CutHalfHeight=190;
        public const int SheathFlash=6, RepeatFlash=8, GripMinimum=3;
        public const int LastRegrip=RepeatFlash-GripMinimum+1;
        internal const int EchoCutRange=700;
        public const int FinaleWind=30;
        internal const int ExecuteLiveWind=10, ExecutePose=FinaleWind-ExecuteLiveWind;
        public const int SeverLatch=98, SeverShatter=106, SeverDuration=126;
        static void LockSeverInput(ref Fighter f)
        {
            f.Buffer=0; f.BufferTime=f.GuardBuffer=f.TapTime=0;
            f.GuardPressed=f.JumpRequest=f.DropRequest=f.BufferedBoost=f.EscapeQueued=false;
            f.N.Press=f.N.Release=0;
        }

        static Feedback AdvanceSever(ref Match m,Key one,Key two)
        {
            // Ignore presses during the shot. Sample held keys so they cannot
            // become fresh commands on the first live tick after the cut.
            m.P1.Previous=one; m.P2.Previous=two;
            if(--m.Stop==0)
            {
                m.Sever=default;
                // An armored super started on the same tick may have survived.
                if(!m.Over) BeginOpener(ref m);
                return default;
            }
            if(m.SeverAge!=SeverShatter)return default;
            var s=m.Sever;
            ref Fighter src=ref (s.Side>0 ? ref m.P1 : ref m.P2);
            ref Fighter dst=ref (s.Side>0 ? ref m.P2 : ref m.P1);
            var hit=new Feedback {Kind=s.Kind,Source=s.Side,Direction=src.Face,
                Move1=m.P1.Skill,Move2=m.P2.Skill,X=s.X,Y=s.Y,StaggerHit=s.Stagger};
            // Keep the final twenty ticks for the shards. Do not start the
            // legacy 94-tick hit-stop a second time.
            ResolveStrike(ref src,ref dst,ref hit,m.LegacyScythe,m.Arena,s.Brace,s.Armored,false);
            Support(ref src,m.Arena); Support(ref dst,m.Arena);
            // Finish the contact frame only now, after any last-tick bloom bonus.
            TickBloom(ref src); TickBloom(ref dst);
            return hit;
        }

        public const int StormDelay=3, StormStun=5, StormReturnStun=15;

        static void GrantEnergy(ref Fighter f,int units)
        {
            if(f.IsNinja && f.Style.Rank>=4)
            {
                int quarters=units*5+f.N.RemEnergy;
                f.N.RemEnergy=quarters%4;
                units=quarters/4;
            }
            f.CreditEnergy(units);
            if(f.IsNinja && f.EnergyUnits==EnergyCapacity)f.N.RemEnergy=0;
        }

        static int StaminaCost(in Fighter f,int cost) =>
            f.IsNinja && f.Style.Rank>=6 ? cost-(cost+f.N.RemCost)/10 : cost;

        static void SpendStamina(ref Fighter f,int cost,int debit)
        {
            if(f.IsNinja && f.Style.Rank>=6)f.N.RemCost=(f.N.RemCost+cost)%10;
            f.Stamina-=debit;
        }

        static void BladeReset(ref BladeState n,bool keepRhythm=false)
        {
            // The player can finish tapping after the target recovers, but a new hit
            // starts a new combo and can never inherit the interrupted execution.
            if(!keepRhythm)n.Beats=0;
            n.StormReturned=false;
            n.StormReturns=n.PincerReturns=n.Course=n.PerfectCount=n.Lifts=n.MarkLife=n.Rain=0;
            n.CleaveLift=n.CleaveUsed=false;
            n.Slam=n.Spin=n.LongPin=n.Armed=n.Pursue=false;
        }

        static void BladeEnd(ref Fighter f,Motion mode)
        {
            BladeReset(ref f.N);
            f.N.GripTicks=0;
            f.N.Charging=f.N.Regrip=f.N.Hold=f.N.Double=f.N.EchoOnly=false;
            if(mode!=Motion.Idle && mode!=Motion.Walk)
            {
                f.N.ManualFace=false;
                f.N.Press=f.N.Release=0;
            }
        }

        // Fixed templates avoid both per-frame allocations and mutating shared moves.
        static class DrawTiming
        {
            static readonly Move[] current=Build(false), legacy=Build(true);
            public static Move Wind(int h,bool old) => (old?legacy:current)[h];
            static Move[] Build(bool old)
            {
                var moves=new Move[31];
                for(int h=0;h<moves.Length;h++)
                {
                    var skill=h<12 ? Skill.NPoke : Skill.NRise;
                    Move m=old ? MoveBook.LegacyAirBlade(skill) : MoveBook.Get(skill);
                    int w=Math.Max(7,h+2);
                    moves[h]=new Move(m.Name,w,1,w+17,m.Reach,0,m.Multiplier,m.Force,0,0,14,
                        interruptLevel:m.InterruptLevel,manualLinks:true);
                }
                return moves;
            }
        }

        static void BladeTick(ref Fighter f,Key held,bool canFollow)
        {
            ref BladeState n=ref f.N;
            if(n.EchoTicks>0)n.EchoTicks--;
            if(n.MarkLife>0)n.MarkLife--;
            if(n.Back>0)n.Back--;
            if(!canFollow && f.Attacking && f.Chasing)BladeReset(ref n,f.BladeStorm && f.Confirm);
            if(!n.Charging)return;
            int h=f.Age+1;
            bool release=(held&Key.K)==0 || (n.Release&Key.K)!=0;
            if(h==12)
            {
                if(n.Lifts<2 && Pay(ref f,5))
                {
                    f.Skill=Skill.NRise;
                    f.AdjustedMove=null;
                    f.Length=f.Move.Total;
                }
                else { h=11; release=true; }
            }
            f.ChargeTicks=h;
            if(release || h>=30)
            {
                n.Charging=false;
                f.AdjustedMove=DrawTiming.Wind(h,f.LegacyFacing);
                f.Length=f.Move.Total;
            }
        }

        static int BladeCost(Skill s) => s switch {
            Skill.NAir or Skill.NPoke or Skill.NChase or Skill.NRain or Skill.NBall => 5,
            Skill.NPass or Skill.NWheel => 10,
            Skill.NVoid or Skill.NCross => 15,
            Skill.NFinish or Skill.NExecute => 20,
            _ => 0
        };

        static bool BladeStart(ref Fighter f,in Fighter target,Skill s,Key button,int face,bool link)
        {
            if(s==Skill.None || !Pay(ref f,BladeCost(s)))return false;
            ref BladeState n=ref f.N;
            bool storm=s==Skill.NStorm || s==Skill.NPair;
            if(!link)BladeReset(ref n,storm && f.BladeStorm && (f.Confirm || f.OpenLink));
            if(storm)s=n.EchoTicks>0?Skill.NPair:Skill.NStorm;
            n.StormReturned=false;
            var old=f.Skill;
            // Advance accepts L before BladeMotion closes the sheath on +4.
            // Retain that confirmed closure if the next move starts this tick.
            if(!f.LegacyBladeFlow && link && old==Skill.NWheel && f.BladeBeat==4 &&
                f.Confirm && n.Course==2 && s==Skill.NPass)n.Course=3;
            bool held=(f.Previous&Key.J)!=0;
            f.Prior=link?old:Skill.None;
            f.RouteKey=button;
            f.Face=face;
            f.Protection=0;
            f.Buffer=0;
            Enter(ref f,Motion.Attack);
            f.Skill=s;
            f.Chasing=link;
            f.Lunging=!link && f.Riposte>0;
            f.Riposte=0;
            n.Charging=s==Skill.NPoke;
            // Do not allow the poke's normal active frame to fire during the hold.
            if(n.Charging)f.AdjustedMove=DrawTiming.Wind(11,f.LegacyFacing);
            f.Length=f.Move.Total;
            if(storm)f.Length+=StormDelay;
            n.CleaveLift=false;
            n.LongPin=old==Skill.NPair && !f.Airborne && n.StormReturns==5 &&
                (s==Skill.NPerfect || s==Skill.NCleave && n.PincerReturns==5);
            n.Beats=storm?n.Beats+1:0;
            if(!storm)n.StormReturns=n.PincerReturns=0;
            n.Double=n.EchoOnly=n.Regrip=n.Pursue=false;
            n.Hold=held && (s==Skill.NDraw || s==Skill.NAirTwo || s==Skill.NMark ||
                            s==Skill.NSpin || n.Beats==5);
            if(!f.LegacySheath)
            {
                n.Hold=held && (f.Previous&Key.Attacks)==Key.J && !f.DimensionCut && !f.BladeFinale;
                n.GripTicks=n.Hold?1:0;
            }
            if(s==Skill.NRain) { n.PinX=f.X+face*270; n.PinY=f.Y; }
            if(s==Skill.NCross)n.MarkLife=0;
            if(s>=Skill.NDim && s<=Skill.NPerfect3)
            {
                n.PinX=target.X; n.PinY=target.Y;
                if(s==Skill.NDim) { n.Hang=0; f.Drift=new Impulse(-face*160,8); }
                else if(f.Airborne) BladeHold(ref f,f.Y,3);
            }
            if(s==Skill.NWheel || s==Skill.NSlam || s==Skill.NFall || s==Skill.NPress)n.Hang=0;
            if(f.BladeFinale)
            {
                f.SpendEnergy(3);
                n.Armed=s==Skill.NExecute && n.Course==11;
            }
            return true;
        }

        // A down edge arms one stroke. Releasing never attacks. Physical
        // holding is sampled only on live ticks, not from the tap buffer.
        static bool SheathInput(ref Fighter f,in Fighter target,Key held,ref Key press,Key release,
            bool linked,int face,out Skill direct)
        {
            direct=Skill.None;
            ref BladeState n=ref f.N;
            bool down=(held&Key.Attacks)==Key.J;
            bool start=(press&Key.Attacks)==Key.J;
            if(!down || (release&Key.J)!=0)
            {
                n.GripTicks=0;
                n.Regrip=n.Hold=false;
            }
            if(!f.Attacking || f.BladeFinale || n.Charging)return false;
            int t=f.BladeBeat;
            if(f.DimensionCut)
            {
                // Never turn an early tap, a held previous cut, or a failed
                // third cut into an ordinary jab. K/L routes stay available.
                if(start)press&=~Key.J;
                int first=f.RegripStart;
                bool allowed=first>0 && linked && (f.Skill==Skill.NPerfect || f.Style.Rank>=4);
                if(start && down)n.Regrip=allowed && t>=first && t<=LastRegrip;
                if(!allowed || t>RepeatFlash)n.Regrip=false;
                if(!n.Regrip || !down)return false;
                n.GripTicks++;
                if(t!=RepeatFlash || n.GripTicks<GripMinimum)return false;
                direct=f.Skill+1;
                return BladeStart(ref f,target,direct,Key.J,face,true);
            }
            if(down)
            {
                n.Hold=true;
                n.GripTicks++;
            }
            // A new J at +4..10 keeps its normal link. If the player lets
            // the string stop, the sheathed recovery still accepts a hold.
            if(!n.Hold || n.GripTicks<GripMinimum || f.SheathBeat<SheathFlash ||
                n.EchoOnly || n.PerfectCount>=3 || (press&(Key.Attacks|Key.Finale|Key.Dodge))!=0)
                return false;
            direct=Skill.NPerfect;
            return BladeStart(ref f,target,direct,Key.J,face,linked);
        }

        static bool BladeInput(ref Fighter f,in Fighter target,Key held,int dir,int facing,bool canFollow,out Skill direct)
        {
            direct=Skill.None;
            ref BladeState n=ref f.N;
            Key press=n.Press, release=n.Release;
            n.Press=n.Release=0;
            f.Buffer&=Key.Dodge;
            bool back=dir==-(f.ManualFacing?facing:f.Face) && !n.ManualFace;
            if(back)n.Back=10;
            if(n.ManualFace && dir!=0 && (f.Free || f.Confirm))
            {
                if(!f.GroundSpin && (!f.ManualFacing || f.Free))f.Face=dir;
                n.ManualFace=false; n.Back=0;
            }
            // A W turn can change Face on this very input. Evaluate the air L
            // / forward J branch after the turn, including in pre-DULK tapes.
            int forward=f.ManualFacing?facing:f.Face;
            int face=n.ManualFace?f.Face:f.Aim(dir,facing);
            bool free=f.Free || f.EarlyCounter || f.Mode==Motion.Dash && f.Age>=3;
            bool linked=f.Attacking && f.Confirm && !f.Move.Ender && canFollow && !n.EchoOnly;
            int t=f.Attacking?f.BladeBeat:0;
            int last=f.Skill==Skill.NRise?10+(f.ChargeTicks-12)*2/3:10;
            if(f.Skill==Skill.NMark && t>=11 && !n.Hold)t-=11;
            bool open=f.OpenLink && !n.EchoOnly;
            bool window=(linked || open) && t>=4 && t<=last;
            bool gap=f.Attacking && f.BladeStorm && f.Confirm && !canFollow && !n.EchoOnly;
            if(!f.LegacySheath && SheathInput(ref f,target,held,ref press,release,linked,face,out direct))return true;
            if(f.Skill==Skill.NCleave)
            {
                // No automatic rise from holding the first K. A second press
                // enters the same charge, cost and lift limit as a ground K.
                if(!window || !n.CleaveLift || f.Airborne || (press&Key.Attacks)!=Key.K)return false;
                if(!BladeStart(ref f,target,Skill.NPoke,Key.K,face,true))return false;
                direct=Skill.NPoke;
                return true;
            }
            if((press&Key.Special)!=0 && (free || window) && f.EnergyCount>=1)
            {
                f.SpendEnergy(1);
                n.EchoX=f.X; n.EchoY=f.Y; n.EchoTicks=Fighter.EchoLifetime;
                f.X=Math.Clamp(f.X+face*540,Left,Right);
                if(!f.GroundSpin)f.Face=face;
                n.ManualFace=(target.X-f.X)*f.Face<0;
                return true;
            }
            if(f.LegacySheath && f.Skill==Skill.NPass && !f.Spent && (press&Key.J)!=0)n.Hold=true;
            if(f.Skill==Skill.NMark && !n.Hold && linked && f.BladeBeat<11)return false;
            if(f.Skill==Skill.NPass && linked && t==1 && n.Pursue)
            {
                direct=Skill.NChase;
                return BladeStart(ref f,target,direct,Key.L,f.Face,true);
            }
            // A human can press the second J during the first contact freeze.
            // Keep just that press up to the first link, never auto-repeat J1.
            bool first=f.Skill==Skill.NJab || f.Skill==Skill.NAir;
            if(!f.LegacyFacing && (linked || open) && t<4 && (press&Key.Attacks)==Key.J &&
                (first && (held&Key.J)!=0 || !f.LegacyDimension && !f.DimensionCut && t>=0))
            {
                n.Press|=Key.J;
                return false;
            }
            // The late part of a missed opener is shared with the new hold.
            // A short tap still links J2 on release. Older tapes link on press.
            if(open && first && t>last && (f.LegacySheath ? (press&Key.Attacks)==Key.J :
                (release&Key.J)!=0 && (held&Key.Attacks)==0 && t>last+1 && t<=16))
            {
                direct=f.Skill==Skill.NAir?Skill.NAirTwo:Skill.NDraw;
                return BladeStart(ref f,target,direct,Key.J,face,false);
            }
            if(f.LegacySheath)
            {
                bool repeat=f.Skill==Skill.NPerfect || f.Skill==Skill.NPerfect2;
                if(linked && repeat && (press&Key.Attacks)==Key.J &&
                   (f.LegacyFacing ? t>=2 && t<=5 : t>=0 && t<=10))
                {
                    n.Regrip=f.Skill==Skill.NPerfect || f.Style.Rank>=4;
                    if(f.LegacyFacing || !n.Regrip || t<8)return true;
                }
                // DULK. The light itself commits the cut. Each follow-up still
                // requires its own fresh tap. Let K after storm beat five win.
                bool draw=f.Skill==Skill.NDraw || f.Skill==Skill.NAirTwo || f.Skill==Skill.NMark || f.Skill==Skill.NPass
                    || f.Skill==Skill.NSpin || f.BladeStorm && n.Beats==5;
                if(!f.LegacyFacing && (linked || gap || open) && n.PerfectCount<3 && t<=10 &&
                    (press&(Key.K|Key.L|Key.Finale|Key.Dodge))==0 &&
                    (draw && n.Hold && (held&Key.J)!=0 && t>=6 || repeat && n.Regrip && t>=8))
                {
                    direct=repeat ? f.Skill+1 : Skill.NPerfect;
                    return BladeStart(ref f,target,direct,Key.J,face,linked);
                }
                if((release&Key.J)!=0 && (n.Hold || f.LegacyFacing && n.Regrip))
                {
                    int i=n.Regrip?(f.Skill==Skill.NPerfect?1:2):0;
                    n.Hold=n.Regrip=false;
                    if((linked || gap) && t>=6+i && t<=14 && n.PerfectCount<3 && (press&Key.Attacks)==0)
                    {
                        direct=t>10-i ? Skill.NDim : Skill.NPerfect+i;
                        return BladeStart(ref f,target,direct,Key.J,face,linked);
                    }
                }
            }
            if(gap && n.Beats<5 && t>=4 && t<=last && (press&Key.Attacks)==Key.J)
                return BladeStart(ref f,target,Skill.NStorm,Key.J,face,false);
            // A lone fifth cut leaves a defendable gap. The player may still
            // finish the rhythm, without inheriting a broken chain's course.
            if(!f.LegacyMobility && f.BladeStorm && n.Beats==5 && !f.Airborne &&
                (window || gap && t>=4 && t<=last) && (press&Key.Attacks)==Key.K)
            {
                if(!BladeStart(ref f,target,Skill.NCleave,Key.K,face,window && linked))return false;
                direct=Skill.NCleave;
                return true;
            }
            if(!free && !window)return false;
            Key key=press&Key.Attacks;
            Skill s=Skill.None;
            if((press&Key.Finale)!=0 && f.Charged && !f.Airborne)
            {
                if(linked && window && f.Skill==Skill.NBall && target.StunTicks+ExecuteLiveWind+1<StunLimit &&
                    target.Length-target.Age>ExecuteLiveWind+1)s=Skill.NExecute;
                else if(free)s=Skill.NFinish;
                key=Key.Finale;
            }
            else if(key==(Key.J|Key.L))s=Skill.NRain;
            else if(key==(Key.K|Key.L) && n.MarkLife>0 && (!f.Airborne || f.Style.Rank>=4) &&
                (target.X-n.OtherX)*face<0 && (target.X-f.X)*face>0)s=Skill.NCross;
            else if(key==(Key.J|Key.K) && f.Skill==Skill.NSlam && linked && window && !f.Airborne)s=Skill.NBall;
            else if(key==Key.K)
            {
                if(!f.Airborne)s=Skill.NPoke;
                else if(!n.Slam)s=Skill.NSlam;
            }
            else if(key==Key.L)
            {
                s=f.Airborne ? (dir==forward?Skill.NPass:Skill.NWheel) :
                    dir==forward && n.Back>0 ? Skill.NVoid : Skill.NPass;
                n.Back=0;
            }
            else if(key==Key.J)
            {
                if(window && f.Skill==Skill.NCross)s=Skill.NStorm;
                else if(window && f.BladeStorm)
                    s=n.Beats<5?f.Skill:Skill.None;
                else if(f.Airborne)
                {
                    // A second confirmed launch can go straight to a rising
                    // turn. Neutral J still gives the ordinary air string.
                    if(!f.LegacyBladeFlow && window && f.Skill==Skill.NRise &&
                        n.Course==9 && !n.Spin && dir==forward)s=Skill.NSpin;
                    else if(f.Skill==Skill.NAir)s=Skill.NAirTwo;
                    else if(f.Skill==Skill.NAirTwo)s=t<8?Skill.NFall:!n.Spin?Skill.NSpin:Skill.None;
                    else s=f.Skill==Skill.NSpin?Skill.NPress:Skill.NAir;
                }
                else s=f.Skill switch {
                    Skill.NJab => Skill.NDraw, Skill.NDraw => t<8?Skill.NThird:Skill.NMark,
                    Skill.NThird => t<8?Skill.NEnd:Skill.NStorm, _ => Skill.NJab
                };
            }
            if(f.ManualFacing && (s==Skill.NFinish || s==Skill.NExecute))face=facing;
            if(!BladeStart(ref f,target,s,key,face,window && linked))return false;
            if(window)direct=s;
            return true;
        }

        // The flip keeps its opening pose. Reaction and recoil use the side
        // actually struck, including a projection that lands without the body.
        static int AttackOrigin(in Fighter f) => f.GroundSpin && f.N.EchoOnly ? f.N.EchoX : f.X;

        static int AttackDirection(in Fighter f,int targetX)
        {
            if(!f.LegacyDimension && f.DimensionCut)return f.SideTo(targetX);
            if(!f.GroundSpin)return f.Face;
            int dx=targetX-AttackOrigin(f);
            return dx==0 ? f.Face : Math.Sign(dx);
        }

        static bool BladeReach(in Fighter f,in Fighter target,bool echo) =>
            BladeReach(f,target.X,target.Y,f.TargetWidth(target),echo);

        static bool BladeReach(in Fighter f,int targetX,int targetY,int width,bool echo)
        {
            if(echo && (f.N.EchoTicks==0 || f.BladeFinale))return false;
            int x=echo?f.N.EchoX:f.X, y=echo?f.N.EchoY:f.Y;
            int dir=echo || f.GroundSpin ? Math.Sign(targetX-x) : f.Face;
            int dx=(targetX-x)*dir, dy=Math.Abs(targetY-y);
            if(f.Skill==Skill.NFinish)return true;
            if(f.Skill==Skill.NExecute)return dx>=0 && dx<=f.Move.Reach && targetY>=y && targetY-y<=320;
            if(f.Skill==Skill.NRain)return Math.Abs(targetX-(echo?x+dir*270:f.N.PinX))<=170;
            if(f.Skill>=Skill.NDim && f.Skill<=Skill.NPerfect3)
                return Math.Abs(f.N.PinX-x)<=(echo?EchoCutRange:f.Move.Reach) &&
                       Math.Abs(targetX-f.N.PinX)<=CutHalfWidth && Math.Abs(targetY-f.N.PinY)<=CutHalfHeight;
            int vertical=f.Skill switch {
                Skill.NWheel or Skill.NSlam or Skill.NFall or Skill.NPress => 600,
                Skill.NRise or Skill.NChase or Skill.NBall or Skill.NCross => 420, _ => BodyHeight
            };
            return dx>=-width && dx<=f.Move.Reach+width && dy<=vertical;
        }

        static bool BladeTouches(in Fighter f,in Fighter target,out int contact)
        {
            contact=target.Y+BodyHeight/2;
            // Storm's W swing is checked separately on the return frame, never at T0.
            return BladeReach(f,target,false) || !f.BladeStorm && BladeReach(f,target,true);
        }

        static void BladeSide(ref Fighter f,in Fighter target)
        {
            f.N.EchoOnly=!BladeReach(f,target,false);
            if(f.GroundSpin && !f.N.EchoOnly)f.N.ManualFace=false;
            f.N.Double=!f.BladeStorm && !f.N.EchoOnly && BladeReach(f,target,true);
        }

        static bool OppositeBlades(in Fighter f,in Fighter target) =>
            (f.X-target.X)*(f.N.EchoX-target.X)<0;

        static bool CleavePincer(in Fighter f,in Fighter target) =>
            f.N.Double && OppositeBlades(f,target) && !f.N.CleaveUsed && f.N.Lifts<2;

        static void BladeHold(ref Fighter f,int height,int ticks,int rise=1)
        {
            f.Airborne=true;
            f.OnPlatform=f.LaunchArc=false;
            f.N.Slowing=false;
            f.N.BounceFace=0;
            f.N.Hang=ticks; f.N.Goal=height; f.N.RiseTime=rise;
            f.VerticalQ=f.Y*Quantum;
            f.SpeedY=f.VelocityQ=0;
        }

        static void LiftPair(ref Fighter f,ref Fighter dst,int height,int ticks)
        {
            BladeHold(ref f,height,ticks,8);
            BladeHold(ref dst,height,ticks,8);
        }

        static void BladeGround(ref Fighter f,byte arena)
        {
            f.N.Hang=0;
            int floor=PlatformAt(arena,f.X);
            TouchFloor(ref f,f.Y>=floor ? floor : 0);
        }

        // A second blade is damage, not another input, grade award or energy proc.
        static readonly Move MarkRelease=new Move("藏刃 · 收",1,1,2,360,0,1600,1,0,0,1);
        static void BladeReturn(in Fighter f,ref Fighter dst,Move move,ref Feedback data,int side)
        {
            data.Kind=Contact.Hit;
            data.Source=side;
            data.X=dst.X; data.Y=dst.Y+BodyHeight/2;
            data.Direction=move==MarkRelease?f.Face:dst.X>=f.N.EchoX?1:-1;
            ApplyContactDamage(ref dst,Damage(f,dst,move,Math.Max(60,110-f.Combo*10)),ref data);
            GainHurtPower(ref dst,data.HpDamage);
            dst.Style.Hurt();
            dst.DefenseDown.Apply(EffectSource.Blade,2);
            dst.Length=dst.Age+(move==MarkRelease?15:StormReturnStun);
        }

        static void BladeMotion(ref Fighter f,ref Fighter dst,byte arena,ref Feedback data,int side)
        {
            ref BladeState n=ref f.N;
            if(!dst.CanBeChained && f.Chasing)
            {
                BladeReset(ref n,f.BladeStorm && f.Confirm);
                f.Chasing=false;
            }
            if(!f.Attacking)return;
            int t=f.Age-f.Move.Wind;
            if(!f.LegacyBladeFlow && f.Skill==Skill.NSlam && t== -3 && f.Airborne)
            {
                int floor=PlatformAt(arena,f.X);
                BladeHold(ref f,f.Y>=floor?floor:0,3,3);
            }
            if(t<0 && f.Skill==Skill.NBall && f.Age<3)
                f.X+=f.Face*Math.Clamp((dst.X-f.X)*f.Face-Gap,0,160);
            if(t==0 && (f.Skill==Skill.NWheel || f.Skill==Skill.NSlam ||
                        f.Skill==Skill.NFall || f.Skill==Skill.NPress))BladeGround(ref f,arena);
            if(!dst.CanBeChained || n.EchoOnly)return;
            // Added wind-up belongs to the committed follow-up only. Do not
            // extend the ball itself, the F input window, or normal F.
            if(f.HoldingExecution && f.Age==0)
            {
                dst.Length+=ExecutePose;
                if(dst.N.Hang>0)dst.N.Hang+=ExecutePose;
            }
            if(n.Rain>0 && (--n.Rain==3 || n.Rain==0) && Math.Abs(dst.X-n.PinX)<=170)
                dst.Length=dst.Age+5;
            if(!f.Confirm)return;
            if(f.Skill==Skill.NPair && t==StormDelay && BladeReach(f,dst,true))
            {
                BladeReturn(f,ref dst,f.Move,ref data,side);
                n.StormReturned=true;
                n.StormReturns++;
                if(OppositeBlades(f,dst))n.PincerReturns++;
                if(n.Course==6 && (f.LegacyBladeFlow?n.StormReturns:n.PincerReturns)==5)n.Course=7;
            }
            if(f.Skill==Skill.NMark && t==11)
            {
                BladeReturn(f,ref dst,MarkRelease,ref data,side);
                BladeHold(ref dst,dst.Y+185,15,6);
                f.Length+=11;
            }
            if((f.Skill==Skill.NWheel || f.Skill==Skill.NVoid) && t<=4 && t>0)
            {
                int distance=(dst.X-f.X)*f.Face;
                dst.X-=Math.Clamp(distance-240,0,(5-t)*10)*f.Face;
                if(t==4 && f.Skill==Skill.NWheel && n.Course==2)n.Course=3;
            }
        }

        static bool BladeHit(ref Fighter f,ref Fighter dst,byte arena)
        {
            ref BladeState n=ref f.N;
            if(n.EchoOnly)
            {
                f.Confirm=false;
                return true;
            }
            if(f.Move.Ender)
            {
                if(f.Skill==Skill.NFall || f.Skill==Skill.NPress)
                {
                    BladeGround(ref dst,arena);
                    return true;
                }
                return false;
            }
            dst.Length=15;
            switch(f.Skill)
            {
                case Skill.NCleave:
                    // The echo and the fighter already passed their own reach
                    // checks. Keep the target's X and leave the next input to K.
                    n.CleaveUsed=n.CleaveLift=true;
                    n.Course=n.LongPin && n.Course==7 ? 8 : 0;
                    dst.Length=25;
                    dst.Drift=default;
                    BladeHold(ref dst,f.Y+180,25,6);
                    return true;
                case Skill.NStorm: case Skill.NPair:
                    dst.Length=StormStun;
                    break;
                case Skill.NAir:
                    if(f.LegacyBladeFlow || n.Course!=9)n.Course=1;
                    break;
                case Skill.NAirTwo: if(n.Course==1)n.Course=2; break;
                case Skill.NRise: case Skill.NChase:
                    n.Lifts++;
                    if(f.Skill==Skill.NRise && n.Course==8)n.Course=9;
                    dst.Length=f.Skill==Skill.NRise?16+(f.ChargeTicks-12)*2/3:16;
                    LiftPair(ref f,ref dst,f.Y+285,dst.Length);
                    return true;
                case Skill.NSpin:
                    n.Spin=true;
                    LiftPair(ref f,ref dst,f.Y+105,15);
                    return true;
                case Skill.NWheel: case Skill.NVoid:
                    dst.Length=12;
                    if(dst.Airborne)
                    {
                        BladeHold(ref dst,f.Y+65,12,4);
                        dst.N.Slowing=true;
                    }
                    return true;
                case Skill.NPass:
                    dst.Length=9;
                    if((f.Previous&Key.L)!=0 && !f.Airborne && n.Lifts<2 && Math.Abs(dst.X-f.X)<f.Move.Reach && f.Stamina>=StaminaCost(f,5))
                    {
                        n.Pursue=true;
                        f.X=dst.X-f.Face*Gap;
                        if(!f.LegacyPushbox)f.X=Math.Clamp(f.X,Left,Right);
                    }
                    else
                    {
                        int exit=dst.X+270*f.Face;
                        if(exit>=Left && exit<=Right)
                        {
                            n.OtherX=f.X; n.MarkLife=18; n.ManualFace=true;
                            f.X=exit;
                            if(!f.Airborne && n.Course==3)n.Course=4;
                            // Only the airborne exit from a confirmed pursuit
                            // spin gets the time to turn and strike downward.
                            if(!f.LegacyBladeFlow && f.Airborne && n.Course==9 && f.Prior==Skill.NSpin)
                                dst.Length=12;
                        }
                    }
                    break;
                case Skill.NRain:
                    dst.Length=5;
                    n.Rain=6;
                    if(n.Course==4 && n.MarkLife>0)n.Course=5;
                    break;
                case Skill.NCross:
                    dst.Length=16;
                    if(n.Course==5 && !f.Airborne)n.Course=6;
                    break;
                case Skill.NPerfect: case Skill.NPerfect2: case Skill.NPerfect3:
                    n.PerfectCount++;
                    if(!f.LegacyDimension && !n.LongPin)
                    {
                        // Stop each airborne participant at their own height.
                        // A distant cast must never lift a grounded defender.
                        if(f.Airborne)BladeHold(ref f,f.Y,12);
                        if(dst.Airborne)BladeHold(ref dst,dst.Y,15);
                        return true;
                    }
                    if(n.LongPin)
                    {
                        dst.Length=25;
                        if(n.Course==7)n.Course=8;
                        BladeHold(ref dst,f.Y+80,25,3);
                        return true;
                    }
                    break;
                case Skill.NSlam:
                    n.Slam=true;
                    if(n.Course==9)n.Course=10;
                    dst.Length=11;
                    int landing=PlatformAt(arena,dst.X);
                    if(landing>dst.Y)landing=0;
                    if(!f.LegacyBladeFlow && dst.Y>landing && dst.Hp>0)
                    {
                        // Give the fall three visible ticks. Drive outward on
                        // level ground, never across the edge of a platform.
                        int travel=f.Face*96;
                        if(PlatformAt(arena,dst.X+travel)!=landing)travel=0;
                        dst.Drift=new Impulse(travel,3);
                        BladeHold(ref dst,landing,3,3);
                        dst.N.BounceFace=f.Face;
                    }
                    else
                    {
                        BladeGround(ref dst,arena);
                        Launch(ref dst,f.Face*200,18,180,Skill.NSlam);
                    }
                    return true;
                case Skill.NBall:
                    if(n.Course==10)
                    {
                        n.Course=11;
                        f.EnergyUnits=EnergyCapacity;
                        n.RemEnergy=0;
                    }
                    dst.Length=21;
                    BladeHold(ref dst,f.Y+145,21,4);
                    return true;
            }
            if(f.Airborne)
            {
                BladeHold(ref f,f.Y,12); // Air contacts carry the next short link, never an extra jump.
                BladeHold(ref dst,f.Y,15,3);
            }
            return true;
        }
    }
}
