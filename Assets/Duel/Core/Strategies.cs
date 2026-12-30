using System;
using System.Collections.Generic;

namespace Duel.Core
{
    // One decision per logical tick. Own state and the public clock are live.
    public interface IDuelStrategy
    {
        Key Next(StrategyFrame frame);
    }

    public readonly struct StrategyFrame
    {
        public readonly Fighter Self, Opponent;
        public readonly int Frame, OpponentFrame, Remaining, Stop, Intro, IntroSide, Unmask, UnmaskSide;
        public readonly bool Over, Knockout, Training, Platforms;

        // Raw snapshots are useful in isolated probes. Actual play uses StrategyViews.
        public StrategyFrame(Match match, bool first) : this(match,match,first) {}

        // Strategy inputs are copies. Never give either seat a weapon RNG, or let
        // the delayed opponent inspect a wind-up through its Move, Length or art index.
        static Fighter View(Fighter actor,bool other)
        {
            if(!actor.IsRien) return actor;
            bool hidden=other && actor.Attacking && actor.Age<actor.Move.Wind;
            actor.R.Redact(hidden);
            if(hidden)
            {
                actor.AdjustedMove=null;
                actor.Length=actor.Move.Total;
            }
            return actor;
        }

        internal StrategyFrame(in Match match,in Match seen,bool first)
        {
            Self=View(first?match.P1:match.P2,false);
            Opponent=View(first?seen.P2:seen.P1,true);
            Frame=match.Frame;
            OpponentFrame=seen.Frame;
            Remaining=match.Remaining;
            Stop=match.Stop;
            Unmask=match.Unmask;
            UnmaskSide=first?match.UnmaskSide:-match.UnmaskSide;
            Intro=match.Intro;
            IntroSide=Intro==0?0:first?match.IntroSide:-match.IntroSide;
            Over=match.Over;
            Knockout=match.Knockout;
            Training=match.Training;
            Platforms=match.Platforms;
        }
    }

    // One history per match. Include hit-stop and cut-ins, but never menu time.
    // The latest opponent input, action, position and resources all age together.
    public sealed class StrategyViews
    {
        public const int DelayFrames=Fight.Rate/5;
        readonly Match[] history=new Match[DelayFrames+1];
        int next;

        public void Read(in Match current,out StrategyFrame left,out StrategyFrame right)
        {
            if(current.Frame!=0 && current.Frame!=next)
                throw new InvalidOperationException("Read strategy views once per tick, starting at frame zero.");
            history[current.Frame%history.Length]=current;
            int frame=Math.Max(0,current.Frame-DelayFrames);
            ref readonly var seen=ref history[frame%history.Length];
            left=new StrategyFrame(current,seen,true);
            right=new StrategyFrame(current,seen,false);
            next=current.Frame+1;
        }
    }

    // Shared footwork for the two duelling strategies. Each seat keeps its own
    // approach rhythm. These are input decisions, never a change to the match.
    internal struct AirTactics
    {
        int nextJump, perchUntil;
        readonly int variation;

        public AirTactics(uint seed)
        {
            variation = (int)(seed % 157);
            nextJump = (int)(seed % 163);
            perchUntil = 0;
        }

        // Lead a moving target by the wind-up, keeping the final height test in Fight.
        // A platform catches descending feet only if the jump cleared its surface.
        static int Project(in Fighter f, int wind, bool platforms)
        {
            if (!f.Airborne) return f.Y;
            const int halfJump=Fight.JumpFrames/2;
            int y=f.Y+f.SpeedY*wind-Fight.JumpHeight*wind*(wind+1)/(halfJump*halfJump);
            if (platforms && f.Y>Fight.PlatformHeight && Fight.AbovePlatform(f.X))
                return Math.Max(Fight.PlatformHeight, y);
            return Math.Max(0,y);
        }

        static bool InReach(in StrategyFrame m, int distance, Key button)
        {
            var a=m.Self;
            Skill skill=a.Kit.First(button);
            if (!Fight.CanAir(skill)) return false;
            var attack=a.Kit.GetMove(skill);
            if (distance > attack.Reach+attack.Travel) return false;
            int diff=Project(a,attack.Wind,m.Platforms)-Project(m.Opponent,attack.Wind,m.Platforms);
            return Math.Abs(diff) < 165;
        }

        // A grounded finish can still be buffered on the last few ticks of a fall.
        public static bool CanLink(in StrategyFrame m, Skill skill)
        {
            if (skill==Skill.None) return false;
            var a=m.Self;
            if (!a.Airborne || Fight.CanAir(skill)) return true;
            int wait=Math.Min(Fight.ActionBuffer,a.LinkEnd-a.Age)-1;
            if (a.Rising || wait<=0) return false;
            int feet=Project(a,wait,m.Platforms);
            return feet==0 || (m.Platforms && feet==Fight.PlatformHeight && a.Y>Fight.PlatformHeight &&
                Fight.AbovePlatform(a.X));
        }

        public bool Decide(in StrategyFrame m, out Key key)
        {
            key=Key.None;
            var a=m.Self;
            var b=m.Opponent;
            int d=Math.Abs(a.X-b.X);
            Key front=a.X<b.X?Key.Right:Key.Left;
            Key close=d>340?front:Key.None;
            if (!a.OnPlatform) perchUntil=0;
            if (a.JumpStart>0) { key=close; return true; }
            if (a.LandLag>0 && a.Free) return true;
            if (a.Airborne && (a.Free || a.EarlyCounter))
            {
                if (a.Free && !a.AirDodgeUsed && a.DodgeLock==0 && a.Stamina>=Fight.EvadeCost &&
                    b.Attacking && !b.Spent && b.Move.Wind-b.Age<=3 && b.Age<b.Move.Wind+b.Move.Active &&
                    Math.Abs(a.Y-b.Y)<165 && d<b.Move.Reach+115)
                    key=front|Key.Dodge;
                else if (InReach(m,d,Key.J)) key=Key.J;
                else if (a.Stamina>=10 && InReach(m,d,Key.K)) key=Key.K;
                else if (a.Stamina>=15 && InReach(m,d,Key.L)) key=Key.L;
                else key=close;
                return true;
            }
            if (!a.Free) return false;
            if (a.OnPlatform && !b.Airborne && !b.OnPlatform)
            {
                // Allow a nearby opponent a moment to jump up. Dropping and
                // jumping simultaneously over and over would just swap floors.
                if (perchUntil==0) perchUntil=m.Frame+12;
                if (d>800 || m.Frame>=perchUntil) key=Key.Down;
                else key=close;
                return true;
            }
            if (b.OnPlatform && !a.OnPlatform)
            {
                key=d>840?front:Key.Jump;
                return true;
            }
            // Two copies with identical seeds otherwise mirror each other's clashes forever.
            bool mirror=m.Frame==0 && a.Role==b.Role && a.X>b.X && d>740;
            bool incoming=b.Attacking && !b.Spent && b.Move.Wind-b.Age>=8 && d<=b.Move.Travel+b.Move.Reach;
            bool approach=d>740 && d<1250 && !b.Stunned && !b.Attacking;
            bool intercept=b.Airborne && b.Rising && !b.Stunned && b.Y>a.Y+80 && d<840;
            if (!a.OnPlatform && !a.Charged && a.Riposte==0 && a.Stamina>=15 &&
                a.ResupplyTicks==0 && !b.Staggered && (mirror || m.Frame>=nextJump && (incoming || approach || intercept)))
            {
                nextJump=m.Frame+260+variation;
                key=Key.Jump;
                return true;
            }
            if (b.Airborne && !b.Stunned && Math.Abs(a.Y-b.Y)>225 &&
                Math.Abs(a.Y-Project(b,9,m.Platforms))>200)
            {
                key=close;
                return true;
            }
            return false;
        }
    }

    // The catalogue stores factories only. Never share counters between seats or rounds.
    public sealed class Strategy
    {
        public readonly string Name;
        public readonly Role? FixedRole;
        public readonly Func<IDuelStrategy> Create;
        public readonly string Portrait;

        public Strategy(string name, Role? fixedRole, Func<IDuelStrategy> create, string portrait=null)
        {
            Name=name;
            FixedRole=fixedRole;
            Create=create;
            Portrait=portrait;
        }
    }

    public static partial class Strategies
    {
        public static readonly Strategy Dragon=new Strategy("白龙娘",Role.Val,()=>new WhiteDragon());
        public static readonly Strategy Computer=new Strategy("原版电脑",null,()=>new Sparring(731));
        public static readonly Strategy Practice=new Strategy("简单陪练",null,()=>new PracticePartner());

        // Register additional strategies here. Both selectors use this list.
        public static readonly IReadOnlyList<Strategy> All=Array.AsReadOnly(new[] {
            Dragon,
            Computer,
            Practice,
        });
    }

    // A null left strategy gives the keyboard to P1. P2 is always a strategy.
    public sealed class StrategyPlan
    {
        public readonly Strategy Left, Right;
        public readonly Role First, Second;
        public bool Spectating => Left!=null;

        public StrategyPlan(Strategy left,Role first,Strategy right,Role second)
        {
            Left=left;
            Right=right ?? throw new ArgumentNullException(nameof(right));
            First=left?.FixedRole ?? first;
            Second=right.FixedRole ?? second;
        }

        public static StrategyPlan Watch() => new StrategyPlan(Strategies.Dragon,Role.Val,Strategies.Computer,Role.Verg);
        public static StrategyPlan Challenge() => new StrategyPlan(null,Role.Verg,Strategies.Dragon,Role.Val);
    }
}
