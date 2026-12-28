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
        // 10,000 means 1x attack power. Only the content loader accepts fractional numbers.
        public const int MultiplierScale=10000;
        public readonly string Name;
        public readonly int Wind, Active, Total, Reach, Travel, Multiplier, Force, Knockback, Lift, Flight;
        public readonly Skill Light, Heavy, Special;
        public readonly int CrossAt;
        public bool Ender => Light == 0 && Heavy == 0 && Special == 0;
        public Move(string name, int wind, int active, int total, int reach, int travel,
            int multiplier, int force, int knockback, int lift, int flight,
            Skill j = 0, Skill k = 0, Skill l = 0, int crossAt = 0)
        {
            if(multiplier<1 || multiplier>100*MultiplierScale) throw new ArgumentOutOfRangeException(nameof(multiplier));
            Name = name; Wind = wind; Active = active; Total = total; Reach = reach;
            Travel = travel; Multiplier = multiplier; Force = force; Knockback = knockback; Lift = lift; Flight = flight;
            Light = j; Heavy = k; Special = l;
            if (crossAt < 0 || crossAt >= wind) throw new ArgumentOutOfRangeException(nameof(crossAt));
            CrossAt = crossAt;
        }
        public Skill Chain(Key key) => (key & Key.L) != 0 ? Special :
            (key & Key.K) != 0 ? Heavy : (key & Key.J) != 0 ? Light : Skill.None;
    }

    public static class MoveBook
    {
        static readonly Move[] Table = {
            null,
            //                       startup active total range step multiplier clash knock lift time   J            K             L
            new Move("拔刀",              6,  4, 21, 256, 126,  3294, 1, 318,  40, 12, Skill.Rise, Skill.Point, Skill.Sweep),
            new Move("上挑",              7,  4, 24, 264, 150,  3588, 1, 510, 146, 16, Skill.Sever,Skill.Pierce,Skill.Sweep),
            new Move("尖端打击",         11,  4, 30, 324, 282,  4824, 2, 560, 124, 16, Skill.Rise, Skill.Pierce,Skill.Sweep),
            new Move("贯穿",             10,  4, 32, 342, 330,  7353, 3, 870, 123, 19),
            new Move("解鹿 · 横斩",             13,  5, 34, 277, 475,  4588, 2, 456,  72, 12, Skill.Return,Skill.Sever,Skill.Return),
            new Move("解鹿 · 竖刀",              7,  4, 25, 266, 206,  3235, 1, 382,  83, 12, Skill.Sever,Skill.Sever,Skill.Sever),
            new Move("落刃",             10,  4, 32, 298, 254,  6529, 3, 750,  92, 19),
            new Move("灼热切割",          6,  4, 21, 248, 138,  3353, 1, 335,  46, 12, Skill.Reverse,Skill.Burn,Skill.Flow),
            new Move("逆切",              7,  4, 24, 246, 148,  3588, 1, 476, 130, 16, Skill.Gouge,Skill.Silence,Skill.Flow),
            new Move("烧灼穿刺",         11,  4, 31, 286, 306,  5118, 2, 540, 126, 16, Skill.Reverse,Skill.Silence,Skill.Flow),
            new Move("追随流向",          9,  4, 26, 235, 426,  4471, 2, 442, 122, 16, Skill.Dive, Skill.Silence,Skill.Silence),
            new Move("闭嘴",             11,  4, 36, 238, 300,  8000, 3, 990, 171, 19),
            new Move("下劈",              8,  4, 27, 258, 235,  3647, 2, 360,  58, 12, Skill.Gouge,Skill.Silence,Skill.Silence),
            new Move("刺入",              8,  4, 29, 270, 248,  6941, 3, 814, 106, 19),
            new Move("解象 · 扫斩",      11,  4, 29, 332, 322,  4118, 2, 476,  85, 15, l:Skill.Thrust),
            new Move("解象 · 突刺",       8,  4, 25, 352, 258,  3882, 2, 526,  96, 16, l:Skill.Volley),
            new Move("解象 · 枪刃连闪",      10,  4, 29, 295, 291,  3706, 2, 445, 151, 16, l:Skill.Elephant),
            new Move("解象 · 终斩",      22,  4, 44, 344, 331,  8353, 3, 916, 147, 19),
            // Directional starters. Only the matching follow-up button advances each route.
            new Move("环斩",      6,4,22,285,304,  4529,2,410, 87,13,j:Skill.Rabbit),
            new Move("穿身刺",   10,4,31,335,307,  7647,3,838, 89,19),
            new Move("首刺",     11,4,28,328,268,  4176,2,420, 57,14,k:Skill.Twin),
            new Move("双闪",      9,4,26,360,228,  3882,2,432, 67,16,k:Skill.Bullet),
            new Move("贯穿",     12,4,36,394,275,  6941,3,848, 95,19),
            new Move("背身拔刃", 18,4,36,282,422,  6471,2,370, 71,14,l:Skill.Turn),
            new Move("回斩",      8,4,26,278,188,  5882,2,351, 85,14,l:Skill.Pursuit),
            new Move("旋斩",      9,4,26,291,224,  5882,2,410,122,15,l:Skill.Impale),
            new Move("穿身回刺", 18,4,38,315,298,  8471,2,302, 48,14,l:Skill.Execute,crossAt:9),
            new Move("引爆", 24,4,49,610, 48, 90941,3,955,137,19),
            new Move("越身",      8,4,23,263,195,  3294,1,356, 62,15,j:Skill.Backcut),
            new Move("反切",      9,4,24,270,255,  3647,2,405, 85,15,j:Skill.Barrage),
            new Move("连刺",     11,4,34,340,310,  6941,3,834, 83,19),
            new Move("挑刃",     10,4,25,275,270,  4000,2,364,109,14,k:Skill.Slice),
            new Move("横切",      8,4,24,276,260,  3824,2,398, 73,14,k:Skill.Brand),
            new Move("刺入",     11,4,31,320,295,  7176,3,859, 91,19),
            new Move("突进",     12,4,27,282,379,  4235,2,397, 83,14,l:Skill.Heel),
            new Move("蹬踢",      9,4,26,246,298,  4176,2,470,136,16,l:Skill.Plunge),
            new Move("下劈",     13,4,35,300,310,  7412,3,896, 72,19),
            new Move("切入",      6,4,21,248,138,  3353,1,335, 46,12,l:Skill.Reprise),
            new Move("回锋",     11,4,31,286,306,  5118,2,540,126,16,l:Skill.Crush),
            new Move("压斩",      9,4,26,235,426,  4471,2,442,122,16,l:Skill.Silence)
        };
        internal static int Count => Table.Length;
        public static string Title(Route route) => Roster.RouteOf(route)?.Name ?? "";
        public static int Length(Route route) => Roster.RouteOf(route)?.Beats.Count ?? 0;
        public static Skill Manual(Route route, int index) => Roster.RouteOf(route).Beats[index];
        public static Route Select(Role role, int direction, Key key) => Roster.Get(role).Select(direction,key);
        public static Skill First(Role role, Key key) => Roster.Get(role).First(key);
        public static bool Passes(Skill skill) => skill == Skill.Sweep ||
            skill == Skill.Rabbit || skill == Skill.Road || skill == Skill.Backcut || skill == Skill.Bullet;
        public static Move Get(Skill skill) => Table[(int)skill];
    }
}
