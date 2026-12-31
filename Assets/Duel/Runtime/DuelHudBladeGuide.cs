using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        public const int BladeGuidePages=3;

        // The separator marks successive presses. Keep simultaneous keys in a
        // single cap. Layout.Hint resolves each token against the current bindings.
        readonly struct BladeLesson
        {
            public readonly string Move, Tip;
            public readonly string[] Steps;
            public BladeLesson(string move,string path,string tip)
            {
                Move=move;
                Steps=path.Split('|');
                Tip=tip;
            }
        }

        static readonly string[] bladeTopics={"地面与次元斩","换边与岚刀","空连与科目一"};
        static readonly BladeLesson[][] bladeLessons={
            new BladeLesson[]{
                new BladeLesson("完美次元斩","收刀|按住 J","每段均可。试试第二刀按住，亮鞘自动出斩。"),
                new BladeLesson("第二斩","松开 J|再按住 J","首斩命中后第 1～6 帧按住，直到第 8 帧。"),
                new BladeLesson("第三斩 · S 起","松开 J|再按住 J","二斩命中后第 4～6 帧按住，直到第 8 帧。"),
                new BladeLesson("燃烧刀","J|J|J|J","连续轻点。第三刀扫两侧，第四刀重劈。"),
                new BladeLesson("藏刃","J|J|稍停|J","回劈后停一拍，短刺命中后自动上挑。"),
                new BladeLesson("鞘突与升龙","点 K  或  按住 K","点按短刺，蓄 0.2～0.5 秒松开挑空。"),
                new BladeLesson("穿身追挑","地面按住 L|空 J","途中命中追挑并同升。想换边就轻点。"),
                new BladeLesson("十亿响刀落","地面 F","3 豆，压鞘 0.5 秒。全屏斩，合鞘后碎空。")
            },
            new BladeLesson[]{
                new BladeLesson("双侧岚刀","十字斩|W|转身|J ×5","留 1 豆。穿到对面，回头与幻影夹击。"),
                new BladeLesson("闪现袭击你","点 L|转身","身后要有空位。穿过后按 A 或 D 回头。"),
                new BladeLesson("神秘之矢","J + L","地面、空中均可用。剑雨锁定出手位置。"),
                new BladeLesson("影分身十字斩","K + L","穿身后 0.3 秒内和旧影夹击。空中需 S。"),
                new BladeLesson("幻影","W","花 1 豆前闪，留影 3 秒，复制斩击。"),
                new BladeLesson("岚刀一直切","J|J|J|稍停|J ×5","翻身劈后稍等，或十字斩后直接连点。"),
                new BladeLesson("岚刀重劈","第五刀后点 K|再按住 K","单侧击飞，双侧命中挑空，接短蓄升龙。"),
                new BladeLesson("合斩再挑","第五刀按住 J|蓄 K","五次回斩全中，首道次元斩后蓄 0.2 秒。")
            },
            new BladeLesson[]{
                new BladeLesson("空中双刀","蓄 K|空 J|J","升龙后轻点两次。科目一从空中双刀算起。"),
                new BladeLesson("急降穿身","空 L|地 L","松方向急降。合鞘落地后再点一次穿身。"),
                new BladeLesson("落矢夹击","转身|J + L|K + L","回头落矢，松开双键再按十字斩。"),
                new BladeLesson("双侧重劈","W|转身|J ×5|点 K","真身和幻影要夹住敌人，五拍都要命中。"),
                new BladeLesson("再挑砸地","按住 K|松开|空 K","重新蓄力，亮第一圈就松。空中再按砸地。"),
                new BladeLesson("追球斩杀","落地 J + K|F","全程命中，追球补满 3 豆。F 同样压鞘 0.5 秒。"),
                new BladeLesson("元身旋风术","空 J|J|稍停|J|J","第三刀快点则速落，稍停则旋斩再压落。"),
                new BladeLesson("空中穿身","前 + 空 L|转身|空 K","有空间就能穿身。回头用暗影魔刀砸地。")
            }
        };
        static readonly string[] bladeNotes={
            "松开只为准备下一斩。轻点、提前松开、一直按着都不能续斩。",
            "回字斩可在地面先按后，随即按前 + L。空中不按方向直接点 L。",
            "前六行按顺序练科目一。先留 1 豆给幻影，敌人解控后需重新起手。"
        };

        void BladeKeys(in BladeLesson row,float y,bool main)
        {
            const float span=456,gap=24;
            float total=0;
            float CapWidth(string key)=>Mathf.Max(55,TextUnits(Layout.Hint(key))*27+28);
            foreach(var key in row.Steps)total+=CapWidth(key);
            float ratio=Mathf.Min(1,(span-gap*(row.Steps.Length-1))/total);
            float x=399;
            foreach(var step in row.Steps)
            {
                string key=Layout.Hint(step);
                float w=CapWidth(step)*ratio;
                if(x>400)MenuArrow(x-gap*.5f,y,1,main?gold:brass);
                Box(x,y-22,w,44,main?Hex(0xffd08a):Hex(0x312721));
                if(!main)Border(x,y-22,w,44,Hex(0x906b49),2);
                Label(x,y-1,w,key,Fit(key,27,w-13),main?Hex(0x25180e):gold,bold:true);
                x+=w+gap;
            }
        }

        public void PaintBladeGuide(int page,string hotkey)
        {
            page=Mathf.Clamp(page,0,BladeGuidePages-1);
            Box(0,0,1600,900,Hex(0x040408,.78f));
            Box(54,32,1492,836,Hex(0x100f13,.97f));
            Border(54,32,1492,836,Hex(0x956940),2);
            Emblem(129,86,43,gold);
            Label(181,85,374,"刀忍  /  招式派生",39,ivory,TextAnchor.MiddleLeft,true);
            for(int i=0;i<BladeGuidePages;i++)
            {
                bool chosen=page==i;
                float x=598+303*i;
                if(chosen)
                {
                    Box(x,51,298,71,Hex(0x382919));
                    Box(x,119,298,3,gold);
                    Gem(x+149,121,9,gold);
                }
                Label(x+9,86,62,"0"+(i+1),25,chosen?gold:brass,bold:true,serif:true);
                Label(x+79,86,214,bladeTopics[i],29,chosen?gold:pale,TextAnchor.MiddleLeft,chosen);
            }
            Box(85,131,1430,2,Hex(0x5c4836));
            Label(152,157,226,"招式",23,pale,TextAnchor.MiddleLeft);
            Label(399,157,459,"出招顺序    /    + 表示同时按",23,pale,TextAnchor.MiddleLeft);
            Label(891,157,598,"前置与时机",23,pale,TextAnchor.MiddleLeft);

            var rows=bladeLessons[page];
            for(int i=0;i<rows.Length;i++)
            {
                var row=rows[i];
                bool main=i==0;
                bool course=page==2 && i<6;
                float y=217+69*i;
                if(main || i%2==0)Box(86,y-33,1428,66,main?Hex(0x36291d):Hex(0xffdcac,.047f));
                if(main)Box(86,y-33,5,66,gold);
                if(course)
                {
                    if(i<5)Box(117,y+17,2,35,brass);
                    Label(90,y,56,(i+1).ToString(),27,gold,bold:true,serif:true);
                }
                else Gem(118,y,main?13:8,main?gold:brass);
                Label(152,y,228,row.Move,Fit(row.Move,29,226),main?gold:ivory,TextAnchor.MiddleLeft,true);
                BladeKeys(row,y,main);
                string tip=Layout.Hint(row.Tip);
                Label(891,y,604,tip,Fit(tip,26,599),main?ivory:Hex(0xe0d7cc),TextAnchor.MiddleLeft);
            }

            Box(85,740,1430,2,Hex(0x604935));
            string note=Layout.Hint(bladeNotes[page]);
            Label(99,768,1402,note,Fit(note,25,1390),gold);
            Box(56,796,1488,70,Hex(0x09090d));
            Label(107,829,433,"←   →    翻页",27,ivory,TextAnchor.MiddleLeft,true);
            Gem(697,830,8,brass);
            Label(716,829,168,$"{page+1}   /   {BladeGuidePages}",29,gold,bold:true,serif:true);
            Gem(903,830,8,brass);
            Label(1030,829,457,"Esc  或  "+hotkey+"    关闭",27,ivory,TextAnchor.MiddleRight,true);
        }
    }
}
