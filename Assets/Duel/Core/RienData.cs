using System;

namespace Duel.Core
{
    // 试招定稿。每把武器各三行，按起手、衔接、收尾索引，硬直已计入武器控制差。
    public static partial class Rien
    {
        static readonly string[] Names = {"手斧", "锤子", "鞭子", "锥", "刺剑", "长枪", "手半剑", "大剑", "镰刀"};
        public static string Name(int index) => index>=0 && index<Names.Length ? Names[index] : "";
        static readonly int[] Forward = { 155, 445, 265 };
        static readonly int[] Back = { 120, 160, 140 };
        static readonly int[] Control = { 1, 4, 7, 1, 4, 6, 2, 7, 5 };

        // 每组的三把武器按段数抽取，第三把占剩余权重。顺序与抗打断无关。
        static readonly int[,] Odds = { { 55, 30, 15 }, { 30, 40, 30 }, { 15, 30, 55 } };

        readonly struct StrikeSpec
        {
            public readonly int Percent, Wind, LegacyWind, Recovery, Range, Push, Stun, Impact, Lift, Force;
            public StrikeSpec(int percent,int wind,int recovery,int range,int push,int stun,int impact,int lift,int force,int legacyWind=0)
            {
                LegacyWind=legacyWind>0?legacyWind:wind;
                Percent=percent; Wind=wind; Recovery=recovery; Range=range; Push=push;
                Stun=stun; Impact=impact; Lift=lift; Force=force;
            }
        }

        static readonly StrikeSpec[] Attacks = {
            //            倍率%  前摇  出刀至结束  距离  击退  硬直  混乱  挑空  拼刀  旧前摇(可选)
            new StrikeSpec( 41,   7,  17, 270, 270,  25,  12,  12,   2), // 手斧
            new StrikeSpec( 47,   8,  18, 281, 315,  26,  16,  24,   2),
            new StrikeSpec( 60,  10,  24, 299, 735,  22,  56,  54,   4),
            new StrikeSpec( 46,  13,  19, 253, 330,  28,  28,  98,   3, 10), // 锤子
            new StrikeSpec( 51,  12,  20, 268, 388,  30,  35, 126,   3, 10),
            new StrikeSpec( 64,  15,  27, 288, 790,  25,  69, 146,   4, 13),
            new StrikeSpec( 49,  11,  19, 381, 307,  31,  23,  17,   3), // 鞭子
            new StrikeSpec( 55,  11,  20, 405, 355,  32,  30,  24,   3),
            new StrikeSpec( 65,  14,  30, 429, 838,  28,  66,  63,   4),
            new StrikeSpec( 42,   8,  17, 284, 294,  25,  21,  12,   2), // 锥
            new StrikeSpec( 48,   8,  17, 298, 306,  26,  22,  15,   2),
            new StrikeSpec( 61,  11,  24, 318, 765,  22,  56,  38,   4),
            new StrikeSpec( 47,  10,  18, 312, 335,  28,  23,  43,   2), // 刺剑
            new StrikeSpec( 53,   9,  19, 340, 402,  29,  27,  73,   2),
            new StrikeSpec( 64,  13,  27, 370, 835,  25,  59,  99,   4),
            new StrikeSpec( 52,  13,  21, 422, 351,  33,  25,  18,   3), // 长枪
            new StrikeSpec( 57,  12,  21, 450, 427,  35,  30,  40,   3),
            new StrikeSpec( 66,  16,  32, 478, 948,  30,  63,  55,   4),
            new StrikeSpec( 44,   9,  18, 287, 308,  26,  16,  24,   2), // 手半剑
            new StrikeSpec( 49,   9,  19, 300, 366,  27,  18,  32,   2),
            new StrikeSpec( 62,  13,  25, 321, 790,  23,  57,  69,   4),
            new StrikeSpec( 49,  16,  20, 335, 345,  31,  27,  99,   3, 13), // 大剑
            new StrikeSpec( 55,  13,  22, 356, 426,  33,  34, 131,   3, 11),
            new StrikeSpec( 66,  18,  30, 385, 903,  28,  68, 156,   4, 16),
            new StrikeSpec( 51,  13,  22, 342, 332,  29,  23, 115,   3), // 镰刀
            new StrikeSpec( 56,  12,  23, 363, 384,  31,  29, 145,   3),
            new StrikeSpec( 67,  16,  50, 404, 937,  26,  62, 188,   4),
        };

        // Physical reach is measured from the feet AFTER the slide, in world units.
        // The old range in Attacks includes travel. Keep it for movement and DULJ.
        // The outer quarter tapers to the tip, so a high arc cannot touch a target
        // standing above the end of a level thrust merely because its base is tall.
        public readonly struct BladeProfile
        {
            public readonly int Reach, Low, High, TipLow, TipHigh;
            public BladeProfile(int reach,int low,int high,int tipLow,int tipHigh)
            {
                Reach=reach; Low=low; High=high; TipLow=tipLow; TipHigh=tipHigh;
            }

            public void Band(int distance,out int low,out int high)
            {
                int span=Reach/4;
                int rim=Math.Max(0,Math.Min(span,distance-Reach+span));
                low=Low+(TipLow-Low)*rim/span;
                high=High-(High-TipHigh)*rim/span;
            }
        }

        // Stage.bytes, both forms. Ignore the rear afterimage and the detached
        // glow. A physical pose (notably whip, awl, spear) sets the minimum reach.
        static readonly BladeProfile[] Edges = {
            //                    X    Y inner  Y outer
            new BladeProfile( 290,  22, 249,  99, 132), // 手斧
            new BladeProfile( 315, -24, 302, 104, 151),
            new BladeProfile( 330,  16, 245,  96, 156),
            new BladeProfile( 315,  10, 246, 105, 163), // 锤
            new BladeProfile( 345, -65, 358, 127, 231),
            new BladeProfile( 370,  10, 305, 180, 257),
            new BladeProfile( 755, -48, 438, 110, 250), // 鞭
            new BladeProfile( 700, -44, 306, 133, 205),
            new BladeProfile( 755, -45, 380, 110, 202),
            new BladeProfile( 390, 141, 240, 180, 206), // 锥
            new BladeProfile( 400, 141, 240, 180, 206),
            new BladeProfile( 415, 141, 240, 180, 206),
            new BladeProfile( 430,  89, 255, 120, 241), // 刺剑
            new BladeProfile( 285, 135, 540, 165, 530),
            new BladeProfile( 440,  42, 275, 125, 187),
            new BladeProfile( 575,  88, 236, 150, 181), // 长枪
            new BladeProfile( 580,  88, 236, 150, 181),
            new BladeProfile( 585,  88, 236, 150, 181),
            new BladeProfile( 340,-104, 340,  38, 103), // 手半剑
            new BladeProfile( 355, -10, 385, 146, 202),
            new BladeProfile( 370,  75, 430, 160, 263),
            new BladeProfile( 445, -36, 465, -26, 214), // 大剑
            new BladeProfile( 460, -20, 358, 144, 239),
            new BladeProfile( 480, -80, 463,  12, 186),
            new BladeProfile( 450, -48, 341,  98, 193), // 镰刀
            new BladeProfile( 545,-127, 262,-110, 164),
            new BladeProfile( 550,-127, 422,-110, 110),
            new BladeProfile( 755,-100, 380,  65, 185), // 狂乱鞭回抽
            new BladeProfile( 545,-127, 435,-110, 164), // 狂乱镰刀
            new BladeProfile( 485, -40, 300,  30,  90), // 狂乱终结
        };

        public static BladeProfile Edge(in Fighter f)
        {
            int index=f.R.Index, pos=f.R.Pos;
            if(f.IsSuper)
            {
                int variant=f.R.Row%6;
                if(index==8) return Edges[pos==2?29:variant==2?26:28];
                if(index==2 && variant==1) return Edges[27];
                pos=variant==1?1:0;
            }
            return Edges[index*3+pos];
        }

        internal static int ChaseReach(in Fighter f) => f.LegacyFacing || f.R.Index<0 ?
            f.Move.Reach : Attacks[f.R.Index*3+f.R.Pos].Range-f.Move.Travel;

        // 狂乱动作组按原始伙伴素材时间轴转成 60 Hz。第一打点前的蓄力保留两成，
        // 表内不含开场特写和切换武器的 11 帧。早期打点只干扰动作，末打点结算一次。
        readonly struct Beat
        {
            public readonly int Wind, Length, ScytheLink;
            public readonly int[] Pulses;
            public Beat(int wind, int length, int link, params int[] pulses)
            {
                Wind=wind; Length=length; ScytheLink=link; Pulses=pulses;
            }
        }
        static readonly Beat[] Score = {
            // 戴面。每把武器依次是首段、常规衔接、交替衔接，末三行为镰刀终结的三种接法。
            new Beat(5, 22, 0), // 手斧
            new Beat(7, 27, 0),
            new Beat(5, 22, 0),
            new Beat(5, 32, 0), // 锤子
            new Beat(7, 25, 0),
            new Beat(5, 32, 0),
            new Beat(5, 10, 0), // 鞭子
            new Beat(16, 20, 0, 4),
            new Beat(5, 10, 0),
            new Beat(5, 26, 0), // 锥
            new Beat(4, 24, 0),
            new Beat(5, 26, 0),
            new Beat(24, 39, 0, 6, 12, 16), // 刺剑
            new Beat(26, 36, 0, 6, 14, 18),
            new Beat(24, 39, 0, 6, 12, 16),
            new Beat(4, 26, 0), // 长枪
            new Beat(5, 23, 0),
            new Beat(4, 26, 0),
            new Beat(5, 20, 0), // 手半剑
            new Beat(14, 46, 0),
            new Beat(5, 20, 0),
            new Beat(13, 28, 0), // 大剑
            new Beat(7, 13, 0),
            new Beat(13, 28, 0),
            new Beat(16, 26, 1, 4), // 镰刀
            new Beat(16, 26, 1, 4),
            new Beat(23, 36, 2, 5, 11, 17),
            new Beat(175, 276, 0, 4, 16, 48, 97, 103, 109, 115), // 终结
            new Beat(132, 233, 0, 5, 54, 60, 66, 72),
            new Beat(7, 108, 0),
            // 摘面。每把武器依次是首段、常规衔接、交替衔接，末三行为镰刀终结的三种接法。
            new Beat(5, 13, 0), // 手斧
            new Beat(4, 19, 0),
            new Beat(5, 13, 0),
            new Beat(4, 31, 0), // 锤子
            new Beat(4, 18, 0),
            new Beat(4, 31, 0),
            new Beat(5, 13, 0), // 鞭子
            new Beat(16, 24, 0, 4),
            new Beat(5, 13, 0),
            new Beat(5, 16, 0), // 锥
            new Beat(4, 17, 0),
            new Beat(5, 16, 0),
            new Beat(22, 40, 0, 4, 10, 14), // 刺剑
            new Beat(24, 42, 0, 4, 12, 16),
            new Beat(22, 40, 0, 4, 10, 14),
            new Beat(4, 22, 0), // 长枪
            new Beat(5, 12, 0),
            new Beat(4, 22, 0),
            new Beat(5, 11, 0), // 手半剑
            new Beat(8, 16, 0),
            new Beat(5, 11, 0),
            new Beat(4, 21, 0), // 大剑
            new Beat(4, 14, 0),
            new Beat(4, 21, 0),
            new Beat(16, 18, 1, 4), // 镰刀
            new Beat(16, 18, 1, 4),
            new Beat(23, 36, 2, 5, 11, 17),
            new Beat(164, 250, 0, 4, 16, 48, 86, 92, 98, 104), // 终结
            new Beat(121, 207, 0, 5, 43, 49, 55, 61),
            new Beat(7, 93, 0),
        };
        static Beat Timing(int row) => Score[row/54*30 + row%54/6*3 + row%6];
    }
}
