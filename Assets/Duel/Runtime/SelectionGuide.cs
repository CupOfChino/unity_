using System.Collections.Generic;
using Duel.Core;

namespace Duel.View
{
    // The built-ins have short teaching notes. New fighter cards can enter the
    // roster without UI code. Their moves and conditions come from the kit.
    public sealed class SelectionGuide
    {
        public readonly struct Row
        {
            public readonly string Name,Note;
            public readonly string[] Steps;
            public Row(string name,string sequence,string note)
            {
                Name=name; Note=note;
                Steps=sequence.Split(' ');
            }
        }
        static readonly Dictionary<Role,SelectionGuide> guides=new Dictionary<Role,SelectionGuide>();
        public readonly string[] Icons,Traits;
        public readonly List<Row> Rows=new List<Row>();
        public int Pages=>(Rows.Count+3)/4;
        public static SelectionGuide For(Role role)
        {
            if(!guides.TryGetValue(role,out var guide))guides[role]=guide=new SelectionGuide(Roster.Get(role));
            return guide;
        }

        SelectionGuide(FighterKit kit)
        {
            void Add(string name,string keys,string note="")=>Rows.Add(new Row(name,keys,note));
            switch(kit.Id)
            {
                case Role.Val:
                    Icons=new[]{"eye","ammo"};
                    Traits=new[]{"预知眼","未过热时闪避成功可接解兔","加速弹","W + 攻击可加速增伤"};
                    Add("解鹿","L L L","基础三连");
                    Add("解象","L K+L L L","双键变招");
                    Add("子弹贯穿","K J+K K","双键变招");
                    Add("处置","后+J J J J J","3 豆 · 20 体力");
                    Add("拔刀","J J J","落刃收尾");
                    Add("尖端打击","K K","突刺起手");
                    Add("解兔","J J","完美闪避或迎招前闪绕背");
                    Add("装填加速弹","W","长按 0.7 秒补满 5 发");
                    break;
                case Role.Verg:
                    Icons=new[]{"bloodshield","heat"};
                    Traits=new[]{"鲜血护盾","开局获得 600 点护盾","血泪","起手耗血，命中吸血"};
                    Add("灼热切割","J J J","基础三连");
                    Add("闭嘴","J K+L L L","踢击收尾");
                    Add("烧灼穿刺","后+K K K","突刺起手");
                    Add("血之洗礼","后+J","3 豆 · 绽放");
                    Add("我将开拓道路","后+J J J","不足 3 豆时");
                    Add("追随流向","前+L L L","突进追击");
                    Add("重开护盾","W","禁盾结束后长按 1 秒");
                    Add("快速踢击","K K","穿刺接闭嘴");
                    Add("内出血","J J J","绽放后");
                    Add("溺死于血中","J K K","绽放后");
                    Add("望血斩","L L L","绽放后 · 第二击可蓄力");
                    Add("葬礼","后+J J J J J","绽放后 · 3 豆 · 20 体力");
                    break;
                case Role.Ninja:
                    Icons=new[]{"attacklevel","defensedown"};
                    Traits=new[]{"刀势","每级攻 +1，S 回气，SSS 加速省体","破防","命中防等 −2，最多 −6"};
                    Add("燃烧刀","J J J J","第三刀翻身扫两侧，第四刀重劈");
                    Add("鞘突 / 奥义升龙","K / 长按 K","蓄 0.2～0.5 秒，同升后空 J");
                    Add("旋风 / 回字斩","空J 按住J L","自动出斩，松方向急降");
                    Add("闪现袭击你","L","点按穿身，地面按住追挑");
                    Add("神秘之矢","J+L","穿身后先按方向回头");
                    Add("影分身十字斩","K+L","夹击旧影，空中需 S");
                    Add("岚刀一直切","第三刀 停 J×5","也可十字后 W 回头连点 J");
                    Add("岚刀 · 重劈","第 5 刀后 K","双侧命中挑空，再长 K 升龙");
                    Add("完美次元斩","收刀 按住J","亮鞘即斩，松开再按住，三斩需 S");
                    Add("暗影魔刀","空 K","再挑后可前 J、前 L、回头 K");
                    Add("纳米悠悠球","落地 J+K","完整科目一命中补满 3 豆");
                    Add("幻影","W","1 豆前闪，原地复制 3 秒");
                    Add("十亿响刀落","F","3 豆全屏，科目一接球斩杀");
                    Add("评分","被动","积攒 +50%，自然下降减半");
                    Add("保分","被动","受击 25% 概率保留评分");
                    Add("S / SSS","被动","S 回气 +25%，SSS 速度 +3、耗体 −10%");
                    break;
                case Role.Rien:
                    Icons=new[]{"rienorder","rienmask"};
                    Traits=new[]{"指令","按蓝花提示出招增伤","假面","生命降至 55% 时摘面"};
                    Add("打击三连","J J J","手斧 / 锤子 / 鞭子");
                    Add("突刺三连","K K K","锥 / 刺剑 / 长枪");
                    Add("斩击三连","L L L","手半剑 / 大剑 / 镰刀");
                    Add("狂乱","F","集齐九把武器后");
                    Add("换手连击","J K L","每段可换键，组内随机抽取");
                    Add("滑步穿身","前+K","贴身前滑，斩击也可用");
                    Add("补足武器","W","1 豆 · 长按 0.5 秒");
                    Add("渐强 · 安魂弥撒","F","九把集齐 · 生命不高于 20%");
                    break;
                default:
                    Icons=new[]{kit.Future?"future":"attacklevel",kit.BloodShield?"bloodshield":"defensedown"};
                    Traits=new[]{kit.Future?"加速的未来":"攻势",kit.Future?"拼刀后提升速度":"攻击等级 "+kit.Stats.AttackLevel,
                        kit.BloodShield?"鲜血护盾":"防守",kit.BloodShield?"开局获得护盾":"防御等级 "+kit.Stats.DefenseLevel};
                    foreach(var key in new[]{Key.J,Key.K,Key.L})
                    {
                        var move=kit.GetMove(kit.First(key));
                        string title=move.Name,sequence=key.ToString();
                        for(int n=0;n<5 && move.Chain(key)!=0;n++)
                        {
                            sequence+=" "+key;
                            move=kit.GetMove(move.Chain(key));
                        }
                        Add(title,sequence);
                    }
                    foreach(var route in kit.Routes)
                    {
                        var first=route.Button;
                        if(route.Chord!=0)
                            foreach(var button in new[]{Key.J,Key.K,Key.L})
                                if(kit.First(button)==route.Beats[0])first=button;
                        string seq=(route.Direction==0?"":route.Direction>0?"前+":"后+")+first;
                        for(int i=1;i<route.Beats.Count;i++)
                            seq+=" "+(i==1 && route.Chord!=0?route.Chord.ToString().Replace(", ","+"):route.Button.ToString());
                        Add(route.Name,seq,route.Super?"3 豆 · "+route.Cost+" 体力":route.Dodge?"完美闪避后":"");
                    }
                    break;
            }
        }
    }
}
