using System;

namespace Duel.Core
{
    [Flags]
    public enum Key : ushort
    {
        None = 0, Left = 1, Right = 2, J = 4, K = 8, L = 16, Guard = 32, Dodge = 64, Special = 128,
        Jump = 256, Down = 512, Finale = 1024, Attacks = J | K | L,
        // Replay metadata, never a bindable action. Unmarked input keeps the
        // hold-to-run behaviour used by existing strategies and recordings.
        ManualMove = 2048
    }

    public enum Role { Val, Verg, Rien = 91, Ninja = 92 }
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
        Rebuke, Reprise, Crush,
        Baptism, BloodThrust, BloodReturn, BloodMoon, BloodNeedles, BloodLift,
        BloodDash, BloodBurst, BloodCleave, BloodHeavy,
        FuneralOne, FuneralTwo, FuneralThree, FuneralRain, FuneralEnd,
        NJab, NDraw, NThird, NEnd, NMark, NPoke, NRise, NAir, NAirTwo, NFall, NSpin, NPress,
        NPass, NChase, NWheel, NVoid, NRain, NCross, NStorm, NPair, NDim, NPerfect, NPerfect2, NPerfect3,
        NSlam, NBall, NFinish, NExecute, NCleave
    }

    public enum Route { None, Elephant, Rabbit, Bullet, Execution, Silence, Road, Burn, Flow,
        Baptism, InternalBleed, Drown, BloodSlash, Funeral, Furioso = 91 }

    // All times are simulation ticks. Active starts at Wind and ends before Wind + Active.
    public sealed class Move
    {
        // 10,000 means 1x attack power. Only the content loader accepts fractional numbers.
        public const int MultiplierScale=10000;
        public readonly string Name;
        public readonly int Wind, Active, Total, Reach, Travel, Multiplier, Force, Knockback, Lift, Flight;
        public readonly Skill Light, Heavy, Special;
        public readonly int CrossAt, ResistanceCap;
        internal readonly int BaseInterruptLevel;
        public int InterruptLevel => Active==0?0:Ender?3:BaseInterruptLevel;
        public readonly bool LightArmor;
        readonly bool manualLinks;
        public bool Ender => !manualLinks && Light == 0 && Heavy == 0 && Special == 0;
        public Move(string name, int wind, int active, int total, int reach, int travel,
            int multiplier, int force, int knockback, int lift, int flight,
            Skill j = 0, Skill k = 0, Skill l = 0, int crossAt = 0, bool lightArmor = false, int interruptLevel = 2, int resistanceCap = 0, bool manualLinks = false)
        {
            if(multiplier<1 || multiplier>100*MultiplierScale) throw new ArgumentOutOfRangeException(nameof(multiplier));
            Name = name; Wind = wind; Active = active; Total = total; Reach = reach;
            Travel = travel; Multiplier = multiplier; Force = force; Knockback = knockback; Lift = lift; Flight = flight;
            this.manualLinks=manualLinks;
            Light = j; Heavy = k; Special = l;
            if (crossAt < 0 || crossAt >= wind) throw new ArgumentOutOfRangeException(nameof(crossAt));
            CrossAt = crossAt;
            LightArmor = lightArmor;
            if(interruptLevel<1 || interruptLevel>3)throw new ArgumentOutOfRangeException(nameof(interruptLevel));
            BaseInterruptLevel=interruptLevel;
            if(resistanceCap<0 || resistanceCap>3)throw new ArgumentOutOfRangeException(nameof(resistanceCap));
            ResistanceCap=resistanceCap;
        }
        public Skill Chain(Key key) => (key & Key.L) != 0 ? Special :
            (key & Key.K) != 0 ? Heavy : (key & Key.J) != 0 ? Light : Skill.None;
    }

    public static class MoveBook
    {
        // Non-finishers default to interrupt 2. Unprotected moves default to 0.
        // lightArmor is retained for pre-DUL6 tapes. New tuning uses resistanceCap.
        static readonly Move[] Table = {
            null,
            //                       startup active total range step multiplier clash knock lift time   J            K             L
            new Move("拔刀",              6,  4, 21, 256, 126,  3294, 1, 318,  40, 12, Skill.Rise, Skill.Point, Skill.Sweep,interruptLevel:1),
            new Move("上挑",              7,  4, 24, 264, 150,  3588, 1, 510, 146, 16, Skill.Sever,Skill.Pierce,Skill.Sweep,interruptLevel:1),
            new Move("尖端打击",         11,  4, 30, 324, 282,  4824, 2, 560, 124, 16, Skill.Rise, Skill.Pierce,Skill.Sweep,lightArmor:true,resistanceCap:1),
            new Move("贯穿",             10,  4, 32, 342, 330,  7353, 3, 870, 123, 19,resistanceCap:1),
            new Move("解鹿 · 横斩",             13,  5, 34, 277, 475,  4588, 2, 456,  72, 12, Skill.Return,Skill.Sever,Skill.Return,lightArmor:true,resistanceCap:2),
            new Move("解鹿 · 竖刀",              7,  4, 25, 266, 206,  3235, 1, 382,  83, 12, Skill.Sever,Skill.Sever,Skill.Sever,interruptLevel:1),
            new Move("落刃",             10,  4, 32, 298, 254,  6529, 3, 750,  92, 19,resistanceCap:1),
            new Move("灼热切割",          6,  4, 21, 248, 138,  3353, 1, 335,  46, 12, Skill.Reverse,Skill.Burn,Skill.Flow,interruptLevel:1),
            new Move("逆切",              7,  4, 24, 246, 148,  3588, 1, 476, 130, 16, Skill.Gouge,Skill.Silence,Skill.Flow,interruptLevel:1),
            new Move("烧灼穿刺",         11,  4, 31, 286, 306,  5118, 2, 540, 126, 16, Skill.Reverse,Skill.Silence,Skill.Flow,lightArmor:true,resistanceCap:1),
            new Move("追随流向",          9,  4, 26, 235, 426,  4471, 2, 442, 122, 16, Skill.Dive, Skill.Silence,Skill.Silence,resistanceCap:1),
            new Move("闭嘴",             11,  4, 36, 238, 300,  8000, 3, 990, 171, 19,resistanceCap:1),
            new Move("下劈",              8,  4, 27, 258, 235,  3647, 2, 360,  58, 12, Skill.Gouge,Skill.Silence,Skill.Silence),
            new Move("刺入",              8,  4, 29, 270, 248,  6941, 3, 814, 106, 19),
            new Move("解象 · 扫斩",      11,  4, 29, 332, 322,  4118, 2, 476,  85, 15, l:Skill.Thrust,resistanceCap:1),
            new Move("解象 · 突刺",       8,  4, 25, 352, 258,  3882, 2, 526,  96, 16, l:Skill.Volley),
            new Move("解象 · 枪刃连闪",      10,  4, 29, 295, 291,  3706, 2, 445, 151, 16, l:Skill.Elephant,resistanceCap:1),
            new Move("解象 · 终斩",      22,  4, 44, 344, 331,  8353, 3, 916, 147, 19,resistanceCap:3),
            // Directional starters. Only the matching follow-up button advances each route.
            new Move("环斩",      6,4,22,285,304,  4529,2,410, 87,13,j:Skill.Rabbit),
            new Move("穿身刺",   10,4,31,335,307,  7647,3,838, 89,19,resistanceCap:1),
            new Move("首刺",     11,4,28,328,268,  4176,2,420, 57,14,k:Skill.Twin,resistanceCap:1),
            new Move("双闪",      9,4,26,360,228,  3882,2,432, 67,16,k:Skill.Bullet,resistanceCap:1),
            new Move("贯穿",     12,4,36,394,275,  6941,3,848, 95,19,resistanceCap:2),
            new Move("背身拔刃", 18,4,36,282,422,  6471,2,370, 71,14,l:Skill.Turn),
            new Move("回斩",      8,4,26,278,188,  5882,2,351, 85,14,l:Skill.Pursuit),
            new Move("旋斩",      9,4,26,291,224,  5882,2,410,122,15,l:Skill.Impale,resistanceCap:1),
            new Move("穿身回刺", 18,4,38,315,298,  8471,2,302, 48,14,l:Skill.Execute,crossAt:9,resistanceCap:2),
            new Move("引爆", 24,4,49,610, 48, 90941,3,955,137,19,resistanceCap:3),
            new Move("越身",      8,4,23,263,195,  3294,1,356, 62,15,j:Skill.Backcut,interruptLevel:1),
            new Move("反切",      9,4,24,270,255,  3647,2,405, 85,15,j:Skill.Barrage,resistanceCap:1),
            new Move("连刺",     11,4,34,340,310,  6941,3,834, 83,19,resistanceCap:1),
            new Move("挑刃",     10,4,25,275,270,  4000,2,364,109,14,k:Skill.Slice,resistanceCap:1),
            new Move("横切",      8,4,24,276,260,  3824,2,398, 73,14,k:Skill.Brand),
            new Move("刺入",     11,4,31,320,295,  7176,3,859, 91,19,resistanceCap:1),
            new Move("突进",     12,4,27,282,379,  4235,2,397, 83,14,l:Skill.Heel,resistanceCap:2),
            new Move("蹬踢",      9,4,26,246,298,  4176,2,470,136,16,l:Skill.Plunge,resistanceCap:1),
            new Move("下劈",     13,4,35,300,310,  7412,3,896, 72,19,resistanceCap:2),
            new Move("切入",      6,4,21,248,138,  3353,1,335, 46,12,l:Skill.Reprise,interruptLevel:1),
            new Move("回锋",     11,4,31,286,306,  5118,2,540,126,16,l:Skill.Crush,resistanceCap:1),
            new Move("压斩",      9,4,26,235,426,  4471,2,442,122,16,l:Skill.Silence,resistanceCap:1),
            // The form change is a cut-in and never has an active swing.
            new Move("血之洗礼",       1,0, 2,  0,  0,    1,0,  0,  0, 0),
            // Alternate form values already include the extra form damage.
            new Move("贴身直刺",       7,4,24,282,235, 4049,1,315, 40,12,Skill.BloodReturn,Skill.BloodNeedles,interruptLevel:1),
            new Move("换边反刺",      10,4,28,320,280, 4333,2,545,110,16,Skill.BloodMoon,crossAt:6,resistanceCap:1),
            new Move("暗月离刃",      16,5,38,725,258, 8698,3,998,134,21,resistanceCap:2),
            new Move("留刃放针",      12,4,33,390,306, 3874,2,242, 56,11,k:Skill.BloodLift,resistanceCap:1),
            new Move("穿身上挑",      14,4,35,326,354, 7502,3,820,205,23,crossAt:10,resistanceCap:2),
            new Move("折返直刺",      17,4,36,333,693, 5400,2,355, 47,14,l:Skill.BloodBurst,lightArmor:true,resistanceCap:2),
            new Move("牵血引爆",      22,4,43,725,172, 5898,2,520,132,18,l:Skill.BloodCleave,resistanceCap:3),
            new Move("穿棘回斩",      13,5,36,361,353, 9060,3,958,163,20,crossAt:9,resistanceCap:2),
            new Move("血刃重斩",      13,4,34,375,304, 7198,3,765,115,16,lightArmor:true,resistanceCap:2),
            new Move("血洼",          16,4,33,401,522, 7300,2,359, 70,16,j:Skill.FuneralTwo,resistanceCap:2),
            new Move("折返低扫",      10,4,28,356,294, 6637,2,355, 76,16,j:Skill.FuneralThree,resistanceCap:1),
            new Move("血浪反挑",      13,4,34,372,311, 6970,3,498,165,18,j:Skill.FuneralRain,resistanceCap:2),
            new Move("雨枪与血海",    56,6,81,798,  0,12950,3,452,160,20,j:Skill.FuneralEnd,resistanceCap:3),
            new Move("葬礼 · 终斩",   28,5,58,449,361,92500,3,998,132,20,crossAt:8,resistanceCap:3),
            // BladeNinja resolves the timed branches. Unscaled factors are in ten-thousandths.
            NinjaMove("下劈",5,535,3200),
            NinjaMove("回劈",5,585,3400),
            NinjaMove("翻身劈",5,645,3200),
            NinjaMove("燃烧刀",7,715,6000,2,true),
            NinjaMove("藏刃",6,585,3400,2),
            NinjaMove("鞘突",7,576,3300),
            NinjaMove("奥义升龙",32,350,5000,2),
            NinjaMove("旋风一",5,650,3000),
            NinjaMove("旋风二",5,495,3200),
            NinjaMove("速落斩",5,610,4800,2,true),
            NinjaMove("旋身斩",6,515,3800),
            NinjaMove("压落",6,610,4600,2,true),
            NinjaMove("闪现袭击你",5,540,4000),
            NinjaMove("追挑",3,410,2600),
            NinjaMove("回字斩",4,610,4400,2),
            NinjaMove("回字斩",12,610,4400,2),
            NinjaMove("神秘之矢",2,475,3000),
            NinjaMove("影分身十字斩",4,460,5400,2),
            NinjaMove("岚刀一直切",1,645,1200),
            NinjaMove("岚刀 · 双侧",1,645,700),
            NinjaMove("纳米影刀",8,Fight.Width,3000,2,true),
            NinjaMove("完美次元斩",2,Fight.Width,4400,2),
            NinjaMove("完美次元斩 · 二",2,Fight.Width,4000,2),
            NinjaMove("完美次元斩 · 三",2,Fight.Width,3600,2),
            NinjaMove("暗影魔刀",6,610,6000,2),
            NinjaMove("纳米悠悠球",5,360,3400),
            NinjaMove("十亿响刀落",Fight.FinaleWind,Fight.Width,18000,3,true),
            NinjaMove("十亿响刀落 · 追击",Fight.FinaleWind,460,18000,3,true),
            Cleave(false,645)
        };
        // Only a confirmed pincer replaces the finisher with a vertical link.
        static Move Cleave(bool paired,int reach) => new Move("岚刀 · 重劈",9,1,32,reach,0,6500,2,
            paired?0:780,paired?0:148,17,interruptLevel:2,manualLinks:paired);
        static readonly Move pairedCleave=Cleave(true,645), oldPairedCleave=Cleave(true,460);
        internal static Move PairedCleave(bool legacy) => legacy ? oldPairedCleave : pairedCleave;
        static Move NinjaMove(string name,int wind,int reach,int power,int force=1,bool end=false) =>
            new Move(name,wind,1,wind+(end?23:17),reach,0,power,force,end?690:0,end?90:0,14,
                interruptLevel:Math.Min(force,2),manualLinks:!end);
        // Preserve results of recordings made with the first ninja prototype.
        static readonly Move[] shortBlade={
            NinjaMove("鞘击",5,285,3200), NinjaMove("拔刀",5,315,3400),
            NinjaMove("横切",5,360,3200), NinjaMove("燃烧刀",7,395,6000,2,true),
            NinjaMove("藏刃",6,360,3400,2)
        };
        // DULD–DULH use the original walking-range ground string. The first
        // prototype differs only on its J string; both used the short storm.
        static readonly Move[] oldBlade={
            NinjaMove("下劈",5,400,3200), NinjaMove("回劈",5,440,3400),
            NinjaMove("翻身劈",5,485,3200), NinjaMove("燃烧刀",7,535,6000,2,true),
            NinjaMove("藏刃",6,440,3400,2)
        };
        static readonly Move oldStorm=NinjaMove("岚刀一直切",1,460,1200),
            oldPair=NinjaMove("岚刀 · 双侧",1,460,700), oldCleave=Cleave(false,460);
        internal static Move LegacyBlade(Skill skill,bool prototype)
        {
            if(skill>=Skill.NJab && skill<=Skill.NMark)
                return (prototype?shortBlade:oldBlade)[(int)skill-(int)Skill.NJab];
            return skill switch {
                Skill.NStorm=>oldStorm, Skill.NPair=>oldPair, Skill.NCleave=>oldCleave, _=>LegacyAirBlade(skill)
            };
        }
        // DULJ and earlier: preserve the previous ranges, including timed poke
        // variants. The old cards share every other property of the live move.
        static readonly Move[] earlyAir=EarlyAirMoves();
        static Move[] EarlyAirMoves()
        {
            var moves=(Move[])Table.Clone();
            moves[(int)Skill.NExecute]=NinjaMove("十亿响刀落 · 追击",Fight.ExecuteLiveWind,460,18000,3,true);
            for(int i=(int)Skill.NPoke;i<=(int)Skill.NSlam;i++)
            {
                int reach=(Skill)i switch {
                    Skill.NPoke => 345,
                    Skill.NAir => 370,
                    Skill.NAirTwo => 370,
                    Skill.NFall => 380,
                    Skill.NSpin => 375,
                    Skill.NPress => 395,
                    Skill.NWheel => 420,
                    Skill.NVoid => 455,
                    Skill.NSlam => 400,
                    Skill.NDim or Skill.NPerfect or Skill.NPerfect2 or Skill.NPerfect3 => Fight.EchoCutRange,
                    _ => 0
                };
                if(reach==0)continue;
                var m=moves[i];
                moves[i]=NinjaMove(m.Name,m.Wind,reach,m.Multiplier,m.Force,m.Ender);
            }
            return moves;
        }
        internal static Move LegacyAirBlade(Skill skill) => earlyAir[(int)skill];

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
