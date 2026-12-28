using System;
using System.Collections.Generic;

namespace Duel.Core
{
    // One decision per logical tick. Both sides see the same completed tick.
    public interface IDuelStrategy
    {
        Key Next(StrategyFrame frame);
    }

    public readonly struct StrategyFrame
    {
        public readonly Fighter Self, Opponent;
        public readonly int Frame, Remaining, Stop, Intro, IntroSide;
        public readonly bool Over, Knockout, Training;

        public StrategyFrame(Match match, bool first)
        {
            Self=first?match.P1:match.P2;
            Opponent=first?match.P2:match.P1;
            Frame=match.Frame;
            Remaining=match.Remaining;
            Stop=match.Stop;
            Intro=match.Intro;
            IntroSide=Intro==0?0:first?match.IntroSide:-match.IntroSide;
            Over=match.Over;
            Knockout=match.Knockout;
            Training=match.Training;
        }
    }

    // The catalogue stores factories only. Never share counters between seats or rounds.
    public sealed class Strategy
    {
        public readonly string Name;
        public readonly Role? FixedRole;
        public readonly Func<IDuelStrategy> Create;

        public Strategy(string name, Role? fixedRole, Func<IDuelStrategy> create)
        {
            Name=name;
            FixedRole=fixedRole;
            Create=create;
        }
    }

    public static class Strategies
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
