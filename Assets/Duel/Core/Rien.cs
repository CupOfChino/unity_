using System;
using System.Collections.Generic;

namespace Duel.Core
{
    // 抽签、抗打断与本局计时都随快照复制。策略只接收已完成抽签的结果。
    public struct RienState
    {
        public int Mask, Index, Pos, Last, Order, Done, Karma, Window, Breath, Decay;
        public int Up, Down, Weak, WeakTime, Fragile, FragileTime;
        public int Lead, Row, Stun, Impact, Tier, Dir, W, Swings;
        public bool Open, Crit, Flip, Warped, Started;
        internal int Alt, Prev, Reclash;
        internal bool Switch, Braced, HoldScythe, LegacyWeapons, LegacyFurioso, LegacyWound;
        public bool LegacyScythePose { get; internal set; }
        uint random, resistance;

        public int Level => Math.Min(3,Done/3);
        public bool Ready => Mask==511;
        public bool Grin => Open && Ready;
        // DUL7 and older tapes use the original post-unmask reduction.
        public int DirectReductionPercent => !Open ? 15 : LegacyWound ? 10 : 5;
        public Key OrderKey => Order==0 ? Key.J : Order==1 ? Key.K : Key.L;
        public string Hand => Rien.Name(Index);
        public int Count
        {
            get
            {
                int n=0;
                for(int x=Mask; x!=0; x&=x-1) n++;
                return n;
            }
        }

        internal void Seed(uint seed)
        {
            random=seed;
            resistance=unchecked(234731u+seed*2246822519u);
            Window=Rien.OrderFrames;
            Index=-1;
            Order=Draw(3);
        }
        internal int Draw(int count)
        {
            random=unchecked(random*1664525u+1013904223u);
            return (int)((random>>8)%(uint)count);
        }
        internal bool Resist()
        {
            resistance=unchecked(resistance*1664525u+1013904223u);
            return resistance<0x80000000u;
        }
        internal void Redact(bool windup)
        {
            random=resistance=0;
            if(!windup) return;
            Index=-1;
            Crit=Flip=false;
            Stun=Impact=Row=Lead=0;
            Alt=Prev=0;
        }
    }

    public partial struct Fighter
    {
        public bool IsRien => Role==Role.Rien;
        public bool ScytheEnd => IsRien && Attacking && R.Index==8 && R.Pos==2;
        public bool ScytheGuard => ScytheEnd && Age>=R.Lead+4 && Age<Length-6;
        public int IntroFrames => IsRien && R.Tier>0 ? 48 : Kit.Ultimate?.Intro ?? 0;
    }

    public static partial class Rien
    {
        public const int UnmaskFrames=84, SupplyFrames=30, OrderFrames=180, SwitchFrames=11;
        internal const int PulseStun=14;

        internal static FighterKit Card()
        {
            // Cut / Point / Tusk 指明输入类型。共用原有轻重衔接和空战判定，
            // 具体武器的动作、判定帧和倍率在接受输入时锁定。
            var finale=new Technique(Route.Furioso,"狂乱",Key.Finale,new[] {
                Skill.Cut, Skill.Cut, Skill.Cut, Skill.Cut, Skill.Cut, Skill.Cut,
                Skill.Cut, Skill.Cut, Skill.Sever
            },cost:0,super:true,intro:14,portrait:"Rien",levelFourFinishers:1);
            return new FighterKit(Role.Rien,"里恩",0,"rien",
                "J 打击    K 突刺    L 斩击    ·    方向滑步    ·    W 长按半秒补缺    ·    F 狂乱",
                Skill.Cut,Skill.Point,Skill.Tusk,new[]{finale},stats:new FighterStats(3000,84,93));
        }

        internal static void Tick(ref Fighter f)
        {
            ref var r=ref f.R;
            if(r.Reclash>0) r.Reclash--;
            if(r.FragileTime>0 && --r.FragileTime==0) r.Fragile=0;
            if(r.WeakTime>0 && --r.WeakTime==0) r.Weak=0;
            if(r.Down>0) r.Down--;
            if(!f.IsRien) return;
            r.Warped=false;
            if(r.Up>0) r.Up--;
            if(r.Decay>0 && --r.Decay==0)
            {
                r.Breath/=2;
                if(r.Breath>0) r.Decay=PlatformEffects.Duration;
            }
            if(r.Started && !f.IsSuper && --r.Window<=0)
            {
                r.Karma=Math.Min(100,r.Karma+5);
                r.Window=OrderFrames;
            }
        }

        internal static bool Unmask(ref Fighter f)
        {
            if(!f.IsRien || f.R.Open || f.Hp<=0 || f.Hp*100>f.MaxHp*55) return false;
            f.R.Open=true;
            return true;
        }

        internal static void Supply(ref Fighter f,Key key)
        {
            if((key&Key.Special)==0 || !f.Supplying)
            {
                f.ResupplyTicks=0;
                return;
            }
            if(++f.ResupplyTicks<SupplyFrames) return;
            int pick=f.R.Draw(9-f.R.Count);
            for(int i=0;i<9;i++)
            {
                if((f.R.Mask&(1<<i))!=0 || pick--!=0) continue;
                f.R.Mask|=1<<i;
                break;
            }
            f.SpendEnergy(1);
            f.R.W++;
            f.ResupplyTicks=0;
            f.SpecialUsed=true;
        }

        static int DrawHand(ref RienState r, Key key,int pos)
        {
            int roll=r.Draw(100);
            int rank=roll<Odds[pos,0]?0:roll<Odds[pos,0]+Odds[pos,1]?1:2;
            return (key==Key.J?0:key==Key.K?3:6)+rank;
        }

        // 普通三段和整套狂乱均只在独立起手时支付一次伤口。扣完再锁定望的档位。
        internal static void Prepare(ref Fighter f,bool follow)
        {
            ref var r=ref f.R;
            bool super=f.IsSuper;
            if(!follow && r.Open && f.Hp>1) f.Hp--;
            int index, position, wind, total;
            r.Lead=0;
            r.Flip=r.Braced=false;
            r.Dir=super ? 0 : f.CommandDirection;
            if(super)
            {
                int step=f.ManualStep-1;
                if(step==0)
                {
                    r.Alt=r.Prev=0;
                    r.Switch=false;
                    r.Tier=!r.Open?0:f.Hp*5<=f.MaxHp?2:1;
                    r.Mask=0;
                }
                index=step==8?8:r.Draw(9);
                position=step==8?2:step==0?0:1;
                int branch=0;
                if(step==8) branch=3+r.Prev;
                else if(step>0)
                {
                    branch=(r.Alt&(1<<index))!=0?2:1;
                    r.Alt^=1<<index;
                }
                r.Row=(r.Tier>0?54:0)+index*6+branch;
                var beat=Timing(r.Row);
                if(step>0 && (index!=r.Index || r.Switch))
                {
                    r.Lead=SwitchFrames;
                    r.Flip=r.Switch || step!=8;
                }
                r.Switch=false;
                wind=beat.Wind+r.Lead;
                total=beat.Length+r.Lead;
                // Compress only the last pose. Keep the authored lead, pulses and impact.
                // Strike uses the time left on this same clock for the victim's recovery.
                if(step==8 && !r.LegacyScythePose)
                    total=wind+((beat.Length-beat.Wind)*2+1)/3;
                r.Prev=beat.ScytheLink;
            }
            else
            {
                r.Started=true;
                position=follow?Math.Min(2,r.Pos+1):0;
                index=DrawHand(ref r,f.RouteKey,position);
                var spec=Attacks[index*3+position];
                wind=r.LegacyWeapons?spec.LegacyWind:spec.Wind;
                total=wind+spec.Recovery;
            }
            r.Index=index;
            r.Pos=position;
            var attack=Attacks[index*3+position];
            bool end=position==2;
            r.HoldScythe=end && index==8 && f.Airborne;
            r.Stun=super && !end ? 44+Control[index] : attack.Stun;
            r.Impact=attack.Impact;
            r.Crit=index==8 || r.Draw(100)<r.Breath*5;
            int mult=attack.Percent*100 + (super ? 500*(r.Tier+1) : index/3==r.Order ? 250 : 0);
            int travel=super || follow ? 0 : Math.Min(85,attack.Range-Fight.Gap-20);
            int reach=f.LegacyFacing ? attack.Range-travel : Edge(f).Reach;
            f.AdjustedMove=Segment(index,position,wind,total,mult,travel,super,attack,reach);
        }

        // 和平台的加速变体一样，同一招式复用不可变实例，保证回放与快照相等。
        static readonly Dictionary<(int,int,int,int,int,int,bool,int),Move> Segments =
            new Dictionary<(int,int,int,int,int,int,bool,int),Move>();

        static Move Segment(int index,int pos,int wind,int total,int mult,int travel,bool super,StrikeSpec spec,int reach)
        {
            var key=(index,pos,wind,total,mult,travel,super,reach);
            lock(Segments)
            {
                if(Segments.TryGetValue(key,out var cached)) return cached;
                bool end=pos==2;
                var move=new Move(Names[index],wind,Math.Min(4,total-wind),total,reach,travel,
                    mult,spec.Force,super&&!end?100:spec.Push,spec.Lift,end?17:12,
                    end?0:Skill.Cut,end?0:Skill.Point,end?0:Skill.Tusk,interruptLevel:spec.Wind<=9?1:2,
                    resistanceCap:index==8 && end?3:spec.Wind>=9?2:1);
                Segments.Add(key,move);
                return move;
            }
        }

        internal static void Swing(ref Fighter f)
        {
            if(!f.IsRien || f.IsSuper) return;
            f.R.Mask|=1<<f.R.Index;
            f.R.Swings++;
        }

        internal static void Hit(ref Fighter f,ref Fighter enemy)
        {
            ref var r=ref f.R;
            ref var e=ref enemy.R;
            int i=r.Index;
            bool swap=r.Last!=0 && r.Last!=i+1 && r.Breath>0;
            if(r.Crit && r.Breath>0) r.Breath--;
            int add=(i==0?2:i==3?1:0)+(swap?1:0);
            if(add>0)
            {
                r.Breath=Math.Min(10,r.Breath+add);
                r.Decay=PlatformEffects.Duration;
            }
            if(r.Breath==0) r.Decay=0;
            r.Last=i+1;
            if(i==2) { e.Weak=Math.Min(10,e.Weak+1); e.WeakTime=PlatformEffects.Duration; }
            if(i==7) { e.Fragile=Math.Min(10,e.Fragile+1); e.FragileTime=PlatformEffects.Duration; }
            if(i==4) e.Down=PlatformEffects.Duration;
            if(i==6) r.Up=PlatformEffects.Duration;
            if(!f.IsSuper && i/3==r.Order)
            {
                r.Done++;
                r.Order=(r.Order+1+r.Draw(2))%3;
                r.Window=OrderFrames;
            }
        }

        // Old tapes consumed a separate random stream on certain weapon draws.
        internal static bool LegacyResists(ref Fighter target,in Fighter attacker)
        {
            if(!target.IsRien || !target.Attacking) return false;
            if(target.IsSuper || target.ScytheGuard && !attacker.IsSuper) return true;
            if(target.Age<2 || target.Age>=target.Move.Wind) return false;
            bool light=!attacker.IsSuper && attacker.RouteKey==Key.J;
            if(target.R.Index%3!=0) return light || target.R.Resist();
            if(target.R.Braced || !light) return false;
            target.R.Braced=true;
            return true;
        }

        internal static int FuriosoResistance(in Fighter f)
        {
            if(f.R.LegacyFurioso)return Fight.SuperArmorLevel;
            // Tier is locked on the first beat. A stronger weapon window still wins.
            int floor=f.R.Tier==2?3:2;
            return Math.Max(floor,f.ScytheGuard?3:WindupResistance(f));
        }

        internal static int WindupResistance(in Fighter f)
        {
            // Wind includes a clash shortcut. Even the slowest attack has an opening.
            if(f.Age<2 || f.Age>=f.Move.Wind)return 0;
            int level=f.Age>=Math.Max(4,12-f.Move.Wind/2)?2:1;
            return Math.Min(level,f.Move.ResistanceCap);
        }

        internal static void Slide(ref Fighter f)
        {
            int dir=f.R.Dir,age=f.Age,wind=f.Move.Wind;
            if(dir==0 || age==0 || f.Crossed) return;
            int type=f.R.Index/3, from=wind/2, until=wind;
            int travel=dir>0?Forward[type]:-Back[type]/3;
            if(age>wind && dir<0)
            {
                from=wind; until=wind+8;
                travel=-Back[type]+Back[type]/3;
            }
            if(age<=from || age>until) return;
            int t=age-from;
            f.X+=f.Face*(travel*t/(until-from)-travel*(t-1)/(until-from));
        }

        internal static bool CanPass(in Fighter f,int facing) =>
            f.IsRien && f.Attacking && !f.IsSuper && !f.Chasing && f.R.Dir>0 && f.Face==facing &&
            !f.Crossed && f.R.Index>=3 && f.Age>=f.Move.Wind/2 && f.Age<=f.Move.Wind;

        internal static int Pull(in Fighter f,in Fighter other,int knock) =>
            f.R.Index==2 ? -Math.Min(220,Math.Max(0,Math.Abs(f.X-other.X)-Fight.Gap)) : knock;

        // S3-3 hits at tick 16. Its second, non-damaging blade crosses the
        // landing point at tick 37. Never chase a defender who has regained control.
        public const int ScytheCutFrame=37;
        internal static void FollowScythe(ref Fighter f,ref Fighter target)
        {
            if(!f.ScytheEnd || f.IsSuper || f.Age!=ScytheCutFrame || !f.Confirm ||
                !target.Stunned || target.Protected || f.Crossed) return;
            CrossScythe(ref f,ref target);
        }

        internal static void CrossScythe(ref Fighter f,ref Fighter target)
        {
            int dir=f.Face;
            int exit=Fight.Gap+66;
            // Reserve room behind the target, even against either wall. Keep both
            // vertical arcs intact. This is a single relocation, not a swept hit.
            f.X=Math.Max(Fight.Left,Math.Min(Fight.Right,target.X+dir*exit));
            target.X=f.X-dir*exit;
            // Stay back-to-target until normal free-state turning resumes.
            f.Direction=dir;
            target.Face=dir;
            f.Crossed=f.R.Warped=true;
            f.Drift=default;
        }

        internal static void Warp(ref Fighter f,in Fighter target)
        {
            if(!f.IsRien || !f.IsSuper) return;
            if(f.Age==f.Move.Wind-3 && f.R.Index==8)
            {
                int gap=(target.X-f.X)*f.Face;
                if(gap>Fight.Gap) f.X+=Math.Min(380,gap-Fight.Gap)*f.Face;
            }
            if(f.Age!=(f.R.Lead==SwitchFrames ? 6 : 0)) return;
            int side=-f.SideTo(target.X)*(f.R.Flip?-1:1);
            if(target.X+side*Fight.Gap<Fight.Left || target.X+side*Fight.Gap>Fight.Right) side=-side;
            f.X=target.X+side*Fight.Gap;
            f.Face=-side;
            f.Drift=default;
            f.R.Warped=true;
        }

        internal static bool Pulse(in Fighter f,in Fighter target)
        {
            if(!f.IsRien || !f.IsSuper || f.Spent || f.Age>=f.Move.Wind || f.Age<f.R.Lead ||
                target.Invincible || target.OpeningArmor>0 || target.Mode==Motion.Block || target.Mode==Motion.Guard ||
                target.Staggered || target.Stunned || target.Active || target.IsSuper && target.IsRien ||
                target.ScytheGuard || Math.Abs(target.Y-f.Y)>=Fight.BodyHeight) return false;
            int dx=(target.X-f.X)*f.Face;
            // The preparatory pulse has its own area. Only the actual strike gets the blade profile.
            if(dx<0 || dx>ChaseReach(f)) return false;
            foreach(int t in Timing(f.R.Row).Pulses)
                if(f.Age-f.R.Lead==t) return true;
            return false;
        }

        internal static void DropLink(ref Fighter f)
        {
            f.Buffer=0;
            f.BufferTime=f.ChordTime=f.Riposte=f.R.Reclash=f.GuardBuffer=0;
            f.BufferedBoost=false;
        }

        internal static void Carry(ref Fighter f)
        {
            DropLink(ref f);
            f.Spent=true;
            f.Confirm=false;
            f.R.Switch=true;
            f.Drift=default;
        }

        internal static void AdvanceBeat(ref Fighter f)
        {
            DropLink(ref f);
            if(f.Age<f.Length || f.ManualStep>=9) return;
            f.ManualStep++;
            f.Age=f.AirAge=0;
            f.Chasing=true;
            f.Spent=f.Confirm=false;
            f.Skill=MoveBook.Manual(f.Manual,f.ManualStep-1);
            Prepare(ref f,true);
            f.Length=f.Move.Total;
        }
    }
}
