using System;

namespace Duel.Core
{
    [Flags]
    public enum Key : byte
    {
        None = 0, Left = 1, Right = 2, J = 4, K = 8, L = 16, Guard = 32, Dodge = 64,
        Attacks = J | K | L
    }

    public enum Role { Val, Verg }
    public enum Motion { Idle, Walk, Dash, Evade, Guard, Attack, Recoil, Stun, Block, Broken }
    public enum Contact { None, Clash, Parry, Block, Break, Hit }
    public enum Skill
    {
        None, Cut, Rise, Point, Pierce, Sweep, Return, Sever,
        Scorch, Reverse, Burn, Flow, Silence, Dive, Gouge
    }

    // All times are simulation ticks. Active starts at Wind and ends before Wind + Active.
    public sealed class Move
    {
        public readonly string Name;
        public readonly int Wind, Active, Total, Reach, Travel, Damage, Pressure, Force, Push;
        public readonly Skill Light, Heavy, Special;
        public bool Ender => Light == 0 && Heavy == 0 && Special == 0;
        public Move(string name, int wind, int active, int total, int reach, int travel,
            int damage, int pressure, int force, int push,
            Skill j = 0, Skill k = 0, Skill l = 0)
        {
            Name = name; Wind = wind; Active = active; Total = total; Reach = reach;
            Travel = travel; Damage = damage; Pressure = pressure; Force = force; Push = push;
            Light = j; Heavy = k; Special = l;
        }
        public Skill Chain(Key key) => (key & Key.L) != 0 ? Special :
            (key & Key.K) != 0 ? Heavy : (key & Key.J) != 0 ? Light : Skill.None;
    }

    public static class MoveBook
    {
        static readonly Move[] Table = {
            null,
            //                       startup active total range step damage guard clash push   J            K             L
            new Move("拔刀",              6,  4, 21, 244,  47,  56, 15, 1,  5, Skill.Rise, Skill.Point, Skill.Sweep),
            new Move("上挑",              7,  4, 24, 245,  38,  61, 17, 1,  6, Skill.Sever,Skill.Pierce,Skill.Sweep),
            new Move("尖端打击",         11,  4, 30, 304,  96,  82, 28, 2,  7, Skill.Rise, Skill.Pierce,Skill.Sweep),
            new Move("贯穿",             10,  4, 32, 327, 105, 125, 36, 3, 21),
            new Move("解兔",             13,  5, 34, 260, 214,  78, 24, 2,  5, Skill.Return,Skill.Sever,Skill.Return),
            new Move("回锋",              7,  4, 25, 256,  42,  55, 16, 1,  5, Skill.Sever,Skill.Sever,Skill.Sever),
            new Move("落刃",             10,  4, 32, 277,  54, 111, 32, 3, 19),
            new Move("灼热切割",          6,  4, 21, 232,  52,  57, 15, 1,  5, Skill.Reverse,Skill.Burn,Skill.Flow),
            new Move("逆切",              7,  4, 24, 222,  52,  61, 16, 1,  5, Skill.Gouge,Skill.Silence,Skill.Flow),
            new Move("烧灼穿刺",         11,  4, 31, 268, 125,  87, 26, 2,  6, Skill.Reverse,Skill.Silence,Skill.Flow),
            new Move("追随流向",          9,  4, 26, 216, 150,  76, 24, 2,  5, Skill.Dive, Skill.Silence,Skill.Silence),
            new Move("闭嘴",             11,  4, 36, 228,  97, 136, 42, 3, 27),
            new Move("下劈",              8,  4, 27, 228,  67,  62, 18, 2,  4, Skill.Gouge,Skill.Silence,Skill.Silence),
            new Move("刺入",              8,  4, 29, 252,  55, 118, 36, 3, 21)
        };
        public static Move Get(Skill skill) => Table[(int)skill];
        public static Skill First(Role role, Key key)
        {
            bool val = role == Role.Val;
            if ((key & Key.L) != 0) return val ? Skill.Sweep : Skill.Flow;
            if ((key & Key.K) != 0) return val ? Skill.Point : Skill.Burn;
            if ((key & Key.J) != 0) return val ? Skill.Cut : Skill.Scorch;
            return Skill.None;
        }
    }
}
