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
        Tusk, Thrust, Volley, Elephant,
        Hare, Rabbit, Round, Twin, Bullet,
        Sentence, Turn, Pursuit, Impale, Execute,
        Road, Backcut, Barrage, Sear, Slice, Brand, Rush, Heel, Plunge,
        Rebuke, Reprise, Crush
    }

    public enum Route { None, Elephant, Rabbit, Bullet, Execution, Silence, Road, Burn, Flow }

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
            new Move("解鹿 · 横斩",             13,  5, 34, 277, 475,  78, 24, 2, 456,  72, 12, Skill.Return,Skill.Sever,Skill.Return),
            new Move("解鹿 · 竖刀",              7,  4, 25, 266, 206,  55, 16, 1, 382,  83, 12, Skill.Sever,Skill.Sever,Skill.Sever),
            new Move("落刃",             10,  4, 32, 298, 254, 111, 32, 3, 750,  92, 19),
            new Move("灼热切割",          6,  4, 21, 248, 138,  57, 15, 1, 335,  46, 12, Skill.Reverse,Skill.Burn,Skill.Flow),
            new Move("逆切",              7,  4, 24, 246, 148,  61, 16, 1, 476, 130, 16, Skill.Gouge,Skill.Silence,Skill.Flow),
            new Move("烧灼穿刺",         11,  4, 31, 286, 306,  87, 26, 2, 540, 126, 16, Skill.Reverse,Skill.Silence,Skill.Flow),
            new Move("追随流向",          9,  4, 26, 235, 426,  76, 24, 2, 442, 122, 16, Skill.Dive, Skill.Silence,Skill.Silence),
            new Move("闭嘴",             11,  4, 36, 238, 300, 136, 42, 3, 990, 171, 19),
            new Move("下劈",              8,  4, 27, 258, 235,  62, 18, 2, 360,  58, 12, Skill.Gouge,Skill.Silence,Skill.Silence),
            new Move("刺入",              8,  4, 29, 270, 248, 118, 36, 3, 814, 106, 19),
            new Move("解象 · 扫斩",      11,  4, 29, 332, 322,  70, 22, 2, 476,  85, 15, l:Skill.Thrust),
            new Move("解象 · 突刺",       8,  4, 25, 352, 258,  66, 20, 2, 526,  96, 16, l:Skill.Volley),
            new Move("解象 · 枪刃连闪",      10,  4, 29, 295, 291,  63, 20, 2, 445, 151, 16, l:Skill.Elephant),
            new Move("解象 · 终斩",      22,  4, 44, 344, 331, 142, 42, 3, 916, 147, 19),
            // Directional starters. Only the matching follow-up button advances each route.
            new Move("环斩",      6,4,22,285,304, 77,19,2,410, 87,13,j:Skill.Rabbit),
            new Move("穿身刺",   10,4,31,335,307,130,32,3,838, 89,19),
            new Move("首刺",     11,4,28,328,268, 71,20,2,420, 57,14,k:Skill.Twin),
            new Move("双闪",      9,4,26,360,228, 66,19,2,432, 67,16,k:Skill.Bullet),
            new Move("贯穿",     12,4,36,394,275,118,35,3,848, 95,19),
            new Move("背身拔刃", 18,4,36,282,422, 56,21,2,370, 71,14,l:Skill.Turn),
            new Move("回斩",      8,4,26,278,188, 50,17,2,351, 85,14,l:Skill.Pursuit),
            new Move("旋斩",      9,4,26,291,224, 51,17,2,410,122,15,l:Skill.Impale),
            new Move("穿身三刺", 11,4,31,315,298, 75,23,2,505, 85,16,l:Skill.Execute),
            new Move("回身开火", 17,4,42,610, 48,147,42,3,955,137,19),
            new Move("越身",      8,4,23,263,195, 56,16,1,356, 62,15,j:Skill.Backcut),
            new Move("反切",      9,4,24,270,255, 62,16,2,405, 85,15,j:Skill.Barrage),
            new Move("连刺",     11,4,34,340,310,118,33,3,834, 83,19),
            new Move("挑刃",     10,4,25,275,270, 68,20,2,364,109,14,k:Skill.Slice),
            new Move("横切",      8,4,24,276,260, 65,20,2,398, 73,14,k:Skill.Brand),
            new Move("刺入",     11,4,31,320,295,122,35,3,859, 91,19),
            new Move("突进",     12,4,27,282,379, 72,20,2,397, 83,14,l:Skill.Heel),
            new Move("蹬踢",      9,4,26,246,298, 71,20,2,470,136,16,l:Skill.Plunge),
            new Move("下劈",     13,4,35,300,310,126,39,3,896, 72,19),
            new Move("切入",      6,4,21,248,138, 57,15,1,335, 46,12,l:Skill.Reprise),
            new Move("回锋",     11,4,31,286,306, 87,26,2,540,126,16,l:Skill.Crush),
            new Move("压斩",      9,4,26,235,426, 76,24,2,442,122,16,l:Skill.Silence)
        };
        static readonly Skill[][] Routes = {
            Array.Empty<Skill>(),
            new[]{Skill.Tusk, Skill.Thrust, Skill.Volley, Skill.Elephant},
            new[]{Skill.Hare, Skill.Rabbit},
            new[]{Skill.Round, Skill.Twin, Skill.Bullet},
            new[]{Skill.Sentence, Skill.Turn, Skill.Pursuit, Skill.Impale, Skill.Execute},
            new[]{Skill.Rebuke, Skill.Reprise, Skill.Crush, Skill.Silence},
            new[]{Skill.Road, Skill.Backcut, Skill.Barrage},
            new[]{Skill.Sear, Skill.Slice, Skill.Brand},
            new[]{Skill.Rush, Skill.Heel, Skill.Plunge}
        };
        static readonly string[] Names = { "", "解象", "解兔", "子弹贯穿", "处置", "闭嘴", "我将开拓道路", "烧灼穿刺", "追随流向" };
        public static string Title(Route route) => Names[(int)route];
        public static int Length(Route route) => Routes[(int)route].Length;
        public static Skill Manual(Route route, int index) => Routes[(int)route][index];
        public static Route Select(Role role, int direction, Key key)
        {
            bool val = role == Role.Val;
            if (direction > 0 && key == Key.L) return val ? Route.None : Route.Flow;
            if (direction >= 0) return Route.None;
            if (key == Key.J) return val ? Route.Execution : Route.Road;
            if (key == Key.K) return val ? Route.Bullet : Route.Burn;
            if (key == Key.L) return val ? Route.Elephant : Route.Silence;
            return Route.None;
        }
        public static Route Branch(Skill starter, Key keys)
        {
            if (keys == (Key.J | Key.K) && starter == Skill.Point) return Route.Bullet;
            if (keys != (Key.K | Key.L)) return Route.None;
            if (starter == Skill.Sweep) return Route.Elephant;
            if (starter == Skill.Scorch) return Route.Silence;
            return Route.None;
        }
        public static bool Passes(Skill skill) => skill == Skill.Sweep || skill == Skill.Impale ||
            skill == Skill.Rabbit || skill == Skill.Road || skill == Skill.Backcut || skill == Skill.Bullet;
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
