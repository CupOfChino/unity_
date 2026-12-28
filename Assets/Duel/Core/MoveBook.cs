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
    public enum Motion { Idle, Walk, Dash, Evade, Guard, Attack, Recoil, Stun, Block, Broken, Stagger, Escape }
    public enum Contact { None, Clash, Parry, Block, Break, Hit, Escape }
    public enum Skill
    {
        None, Cut, Rise, Point, Pierce, Sweep, Return, Sever,
        Scorch, Reverse, Burn, Flow, Silence, Dive, Gouge,
        Tusk, Volley, Orbit, Elephant
    }

    // All times are simulation ticks. Active starts at Wind and ends before Wind + Active.
    public sealed class Move
    {
        public readonly string Name;
        public readonly int Wind, Active, Total, Reach, Travel, Damage, Pressure, Force, Knockback, Lift, Flight;
        public readonly Skill Light, Heavy, Special;
        public bool Ender => Light == 0 && Heavy == 0 && Special == 0;
        public Move(string name, int wind, int active, int total, int reach, int travel,
            int damage, int pressure, int force, int knockback, int lift, int flight,
            Skill j = 0, Skill k = 0, Skill l = 0)
        {
            Name = name; Wind = wind; Active = active; Total = total; Reach = reach;
            Travel = travel; Damage = damage; Pressure = pressure; Force = force; Knockback = knockback; Lift = lift; Flight = flight;
            Light = j; Heavy = k; Special = l;
        }
        public Skill Chain(Key key) => (key & Key.L) != 0 ? Special :
            (key & Key.K) != 0 ? Heavy : (key & Key.J) != 0 ? Light : Skill.None;
    }

    public static class MoveBook
    {
        static readonly Move[] Table = {
            null,
            //                       startup active total range step damage guard clash knock lift time   J            K             L
            new Move("拔刀",              6,  4, 21, 256, 126,  56, 15, 1, 318,  40, 12, Skill.Rise, Skill.Point, Skill.Sweep),
            new Move("上挑",              7,  4, 24, 264, 150,  61, 17, 1, 510, 146, 16, Skill.Sever,Skill.Pierce,Skill.Sweep),
            new Move("尖端打击",         11,  4, 30, 324, 282,  82, 28, 2, 560, 124, 16, Skill.Rise, Skill.Pierce,Skill.Sweep),
            new Move("贯穿",             10,  4, 32, 342, 330, 125, 36, 3, 870, 123, 19),
            new Move("解兔",             13,  5, 34, 277, 475,  78, 24, 2, 456,  72, 12, Skill.Return,Skill.Sever,Skill.Return),
            new Move("回锋",              7,  4, 25, 266, 206,  55, 16, 1, 382,  83, 12, Skill.Sever,Skill.Sever,Skill.Sever),
            new Move("落刃",             10,  4, 32, 298, 254, 111, 32, 3, 750,  92, 19),
            new Move("灼热切割",          6,  4, 21, 248, 138,  57, 15, 1, 335,  46, 12, Skill.Reverse,Skill.Burn,Skill.Flow),
            new Move("逆切",              7,  4, 24, 246, 148,  61, 16, 1, 476, 130, 16, Skill.Gouge,Skill.Silence,Skill.Flow),
            new Move("烧灼穿刺",         11,  4, 31, 286, 306,  87, 26, 2, 540, 126, 16, Skill.Reverse,Skill.Silence,Skill.Flow),
            new Move("追随流向",          9,  4, 26, 235, 426,  76, 24, 2, 442, 122, 16, Skill.Dive, Skill.Silence,Skill.Silence),
            new Move("闭嘴",             11,  4, 36, 238, 300, 136, 42, 3, 990, 171, 19),
            new Move("下劈",              8,  4, 27, 258, 235,  62, 18, 2, 360,  58, 12, Skill.Gouge,Skill.Silence,Skill.Silence),
            new Move("刺入",              8,  4, 29, 270, 248, 118, 36, 3, 814, 106, 19),
            new Move("解象 · 蓄刺",      11,  4, 29, 332, 322,  70, 22, 2, 476,  85, 15, l:Skill.Volley),
            new Move("解象 · 连闪",       8,  4, 25, 352, 258,  66, 20, 2, 526,  96, 16, l:Skill.Orbit),
            new Move("解象 · 回旋",      10,  4, 29, 295, 291,  63, 20, 2, 445, 151, 16, l:Skill.Elephant),
            new Move("解象 · 终斩",      12,  4, 34, 344, 331, 142, 42, 3, 916, 147, 19)
        };
        static readonly Skill[] ValRoute = { Skill.Tusk, Skill.Volley, Skill.Orbit, Skill.Elephant };
        static readonly Skill[] VergRoute = { Skill.Scorch, Skill.Burn, Skill.Flow, Skill.Silence };
        public static Skill Manual(Role role, int index) => (role == Role.Val ? ValRoute : VergRoute)[index];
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
