using Duel.Core;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        readonly Canvas canvas;
        readonly List<Slot> items=new List<Slot>(210);
        int cursor;
        sealed class Slot
        {
            public Transform root;
            public RawImage image;
            public Text label;
            public Outline stroke;
        }
        readonly Font numerals;
        readonly Font ui;
        readonly Texture2D fade;
        readonly StatusPanel first=new StatusPanel(), second=new StatusPanel();
        readonly Texture2D stagger=Resources.Load<Texture2D>("Duel/stagger_badge");
        readonly Texture2D nib=Resources.Load<Texture2D>("Duel/stagger_nib");
        readonly Texture2D baptism=Resources.Load<Texture2D>("Duel/buff_baptism");
        readonly Color ivory = Hex(0xfff0d3), gold = Hex(0xf2c582), brass = Hex(0xa87c50),
            coal = Hex(0x100f13), pale = Hex(0xc9bcb0), mint = Hex(0x89dcd6), red = Hex(0xef705b);
        readonly BindingMenu bindings;
        readonly StrategyMenu strategies;
        DuelBindings Layout => bindings.Active;
        public Vector2 Pointer => BindingMenu.Pointer(canvas.worldCamera.pixelRect,Input.mousePosition);
        DuelBindings shown;
        readonly string[] labels=new string[15];
        readonly string[] tips = { "移动","轻击","重击","技能","格挡","闪避","强化","跳跃","下穿","狂乱","换人","训练","回放","重开","暂停" };
        readonly Key[] keys = {Key.Left|Key.Right,Key.J,Key.K,Key.L,Key.Guard,Key.Dodge,Key.Special,Key.Jump,Key.Down,Key.Finale,0,0,0,0,0};

        static readonly string[] ranks = { "D","C","B","A","S","SS","SSS" };
        readonly Color[] colors = { Hex(0xb8a794), Hex(0xc0e5d6), Hex(0x8eddf6), Hex(0xffcd73),
            Hex(0xff9951), Hex(0xff7353), Hex(0xffef9a) };
        readonly int[] count = new int[2], linger = new int[2];
        int trail1,trail2;
        float scale;

        public DuelHud(BindingMenu bindings,StrategyMenu strategies)
        {
            this.bindings=bindings;
            this.strategies=strategies;
            ui=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},32);
            numerals=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Arial"},48);
            canvas=new GameObject("Duel HUD",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=Camera.main;
            canvas.planeDistance=1;
            canvas.sortingOrder=100;
            fade=new Texture2D(1,64,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++) fade.SetPixel(0,y,new Color(0,0,0,Mathf.Pow(y/63f,1.3f)));
            fade.Apply();
        }
        public int GuidePage=-1;
        public static readonly Rect GuideEntry=new Rect(1156,552,320,56);
        public KeyCode GuideKey
        {
            get
            {
                for(var key=KeyCode.F8;key<=KeyCode.F12;key++)
                    if(Layout.Owner(key)<0)return key;
                return KeyCode.Insert;
            }
        }
        string GuideName => DuelBindings.Display(GuideKey);
        int bladeCueTicks;
        string bladeCue="";
        void PracticeDraw(in Fighter f)
        {
            if(bladeCueTicks>0)bladeCueTicks--;
            if(!f.Attacking)return;
            string key=Button(DuelAction.Light);
            if(f.DimensionCut)
            {
                int n=(int)f.Skill-(int)Skill.NPerfect+1;
                bool down=(f.Previous&Key.J)!=0;
                string tip=n==3 ? (f.Confirm?"三斩完成":"第三斩") :
                    !f.Confirm ? (f.BladeBeat>0?"上一斩未命中":"松开 "+key+"，准备续斩") :
                    n==2 && f.Style.Rank<4 ? "第三斩需要 S 级" :
                    f.N.Sheathing ? "保持按住 "+key+" 到亮鞘" :
                    f.BladeBeat>Fight.LastRegrip ? "错过续斩，下次按住到鞘口闪光" :
                    down ? "先松开 "+key+"，再按住" :
                    f.BladeBeat+1<f.RegripStart ? "稍等一拍再按住 "+key :
                    "现在按住 "+key+"，等鞘口闪光";
                bladeCue="完美次元斩   "+n+"    ·    "+tip;
                bladeCueTicks=42;
            }
            else if(f.SheathBeat>=0 && !f.N.EchoOnly)
            {
                bladeCue=f.N.Sheathing ? "保持按住 "+key+"    ·    鞘口闪光时出斩" :
                    f.BladeBeat>=10 ? "收刀    ·    按住 "+key+" 出次元斩" :
                    "连招可轻点    ·    收刀时按住 "+key+" 出次元斩";
                bladeCueTicks=8;
            }
            else if(!f.BladeFinale)bladeCueTicks=0;
        }

        public void Reset(Match match)
        {
            GuidePage=-1; bladeCueTicks=0;
            flash1=flash2=default;
            trail1=match.P1.Hp;
            trail2=match.P2.Hp;
            linger[0]=linger[1]=count[0]=count[1]=0;
            ReadStatus(first,match.P1,match.Frame,true);
            ReadStatus(second,match.P2,match.Frame,true);
        }
        void Track(int i,int combo)
        {
            if(combo>1) { count[i]=combo; linger[i]=28; }
            else if(combo==1) linger[i]=0;
            else if(linger[i]>0) linger[i]--;
        }
        public void Tick(Match m,Key one,Key two,Feedback fx)
        {
            flash1.Tick(one); flash2.Tick(two);
            if(m.Training && m.P1.IsNinja && !m.LegacySheath)PracticeDraw(m.P1);
            Track(0,m.P1.Combo); Track(1,m.P2.Combo);
            // The hit that applies an effect can also start hit stop.
            ReadStatus(first,m.P1,m.Frame);
            ReadStatus(second,m.P2,m.Frame);
            if(fx.Source!=0)
            {
                var target=fx.Source>0?second:first;
                if(fx.HeatDamage>0) target.Show(StatusKind.Heat,-fx.HeatDamage,m.Frame);
                if(fx.Bursts>0)
                {
                    var row=new BurstPopup(fx,m.Frame);
                    for(int i=0;i<fx.Bursts;i++) target.Rows.Add(row);
                }
            }
            if(m.Stop>0)return;
            trail1=Mathf.Max(trail1-Mathf.CeilToInt(m.P1.MaxHp/600f),m.P1.Hp);
            trail2=Mathf.Max(trail2-Mathf.CeilToInt(m.P2.MaxHp/600f),m.P2.Hp);
        }

        static Color Hex(int rgb,float a=1) => new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);

        // Keep draw order while reusing the same UI elements across frames.
        T Widget<T>(float x,float y,float w,float h,Color color,float rotation=0) where T: Graphic
        {
            if(cursor==items.Count)
            {
                var node=new GameObject("Layer "+cursor,typeof(RectTransform)).GetComponent<RectTransform>();
                node.SetParent(canvas.transform,false);
                node.anchorMin=node.anchorMax=new Vector2(0,1);
                node.pivot=new Vector2(.5f,.5f);
                items.Add(new Slot { root=node });
            }
            var item=items[cursor++];
            if(item.stroke!=null) item.stroke.enabled=false;
            bool isText=typeof(T)==typeof(Text);
            if(isText && item.label==null)
            {
                var t=Create<Text>(item.root);
                t.supportRichText=false;
                t.horizontalOverflow=HorizontalWrapMode.Overflow;
                t.verticalOverflow=VerticalWrapMode.Overflow;
                var shadow=t.gameObject.AddComponent<Shadow>();
                shadow.effectDistance=new Vector2(1,-1);
                shadow.effectColor=Hex(0x000000,.8f);
                item.label=t;
            }
            if(!isText && item.image==null) item.image=Create<RawImage>(item.root);
            if(item.label!=null) item.label.enabled=isText;
            if(item.image!=null) item.image.enabled=!isText;
            var result=isText?(Graphic)item.label:item.image;
            var tr=(RectTransform)item.root;
            if(!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            tr.anchoredPosition=new Vector2(Mathf.Round((x+w*.5f)*scale),Mathf.Round(-(y+h*.5f)*scale));
            tr.sizeDelta=new Vector2(w*scale,h*scale);
            tr.localRotation=Quaternion.Euler(0,0,rotation);
            result.color=color;
            return (T)result;
        }
        static T Create<T>(Transform parent) where T:Graphic
        {
            var result=new GameObject(typeof(T).Name,typeof(RectTransform)).AddComponent<T>();
            var r=result.rectTransform;
            r.SetParent(parent,false);
            r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            result.raycastTarget=false;
            return result;
        }
        void Box(float x,float y,float w,float h,Color c,float rotation=0,Texture texture=null)
        {
            var image=Widget<RawImage>(x,y,w,h,c,rotation);
            image.texture=texture;
            image.uvRect=new Rect(0,0,1,1);
        }
        void Border(float x,float y,float w,float h, Color c,float stroke=1.6f)
        {
            Box(x,y,w,stroke,c); Box(x,y+h-stroke,w,stroke,c);
            Box(x,y,stroke,h,c); Box(x+w-stroke,y,stroke,h,c);
        }
        void Gem(float x,float y,float size,Color c) => Box(x-size/2,y-size/2,size,size,c,45);
        void Label(float x,float y,float width,string s,int size,Color c,
            TextAnchor align=TextAnchor.MiddleCenter,bool bold=false,bool serif=false,bool italic=false)
        {
            var text=Widget<Text>(x,y-size,width,size*2,c);
            text.font=serif?numerals:ui;
            text.fontStyle=italic?FontStyle.BoldAndItalic:bold?FontStyle.Bold:FontStyle.Normal;
            text.fontSize=Mathf.RoundToInt(size*scale);
            text.alignment=align;
            text.text=s;
        }
        // Art and text share the StatusKind index. Load icons once, including the two hit-only effects.
        const int KindCount=PlatformEffects.Capacity;
        readonly struct StatusArt
        {
            public readonly Texture2D Icon;
            public readonly string Name,Short,Unit;
            public readonly Color Tint;
            public StatusArt(string id,string name,string unit,int color,string brief=null)
            {
                Icon=Resources.Load<Texture2D>(id=="RienStar1"?"Duel/"+id:"Duel/buff_"+id);
                Name=name; Short=brief??name; Unit=unit; Tint=Hex(color);
            }
        }
        readonly StatusArt[] art=new StatusArt[KindCount] {
            new StatusArt("future","加速的未来","层",0xf2c582,"未来"),
            new StatusArt("barrier","鲜血屏障","点",0xef705b),
            new StatusArt("ammo","加速弹","发",0xffce70,"弹药"),
            new StatusArt("tremor","震颤","层",0xf8b563),
            new StatusArt("burn","燃烧","层",0xff8851),
            new StatusArt("attacklevel","攻击等级提升","级",0xf2c582,"攻升"),
            new StatusArt("defensedown","防御等级降低","级",0xef8b8a,"防降"),
            new StatusArt("bloodshield","鲜血护盾","点",0xf28286,"护盾"),
            new StatusArt("heat","高温装置","点",0xff8851),
            new StatusArt("burst","震颤引爆","点",0xf8b563),
            new StatusArt("bloodshield","禁盾","秒",0xef705b),
            new StatusArt("heart","心","层",0xffce70),
            new StatusArt("eye","预知眼","层",0xffb094,"预知"),
            new StatusArt("eyehot","预知眼过热","层",0xff7353,"过热"),
            new StatusArt("bleed","流血","层",0xff8580),
            new StatusArt("blind","盲血","层",0xff6c77),
            new StatusArt("hottremor","震颤·灼热","层",0xff9d56,"灼热"),
            new StatusArt("rienmask","假面","层",0xbce4ff),
            new StatusArt("rienwound","伤口","层",0xff9982),
            new StatusArt("rienheart","心——里恩","层",0xfcd38b,"心"),
            new StatusArt("rienhermes","代行·赫尔墨斯","把",0x98d8ff,"代行"),
            new StatusArt("breath","呼吸法","层",0x96eddc,"呼吸"),
            new StatusArt("rienorder","执行指令","次",0x9edaff,"指令"),
            new StatusArt("rienbless","指令加护","级",0xa5d6ff,"加护"),
            new StatusArt("RienStar1","解放","级",0xffcf82),
            new StatusArt("karma","业","层",0xf59f91),
            new StatusArt("riengrin","指令成瘾","层",0xa2dffe,"成瘾"),
            new StatusArt("attackdown","伤害削弱","层",0xff9a93,"削弱"),
            new StatusArt("vulnerable","易损","层",0xff9a93)
        };

        struct StatusEntry
        {
            public StatusView Current;
            public int Amount,Seconds;
            public string Value,Detail;
        }
        struct StatusChange
        {
            public StatusKind Kind;
            public int Frame,Delta;
            public string Number;
        }
        const int FloatTime=48;
        sealed class StatusPanel
        {
            public readonly StatusView[] Row=new StatusView[PlatformEffects.Capacity];
            public readonly StatusEntry[] Entries=new StatusEntry[KindCount];
            public readonly StatusChange[] Changes=new StatusChange[KindCount];
            public int Count,Visible,ShotFrames,Stocks,Glow;
            public readonly List<BurstPopup> Rows=new List<BurstPopup>(4);

            // One moving line per effect. Another hit refreshes it with that hit's actual delta.
            public void Show(StatusKind kind,int delta,int frame)
            {
                for(int i=0;i<Visible;i++)
                    if(Changes[i].Kind==kind) { Remove(i); break; }
                if(Visible==5) Remove(0);
                Changes[Visible++]=new StatusChange {
                    Kind=kind,Delta=delta,Number=Mathf.Abs(delta).ToString(),Frame=frame
                };
            }

            public void Remove(int index)
            {
                Visible--;
                System.Array.Copy(Changes,index+1,Changes,index,Visible-index);
            }
        }

        void ReadStatus(StatusPanel side,in Fighter f,int frame,bool reset=false)
        {
            if(reset)
            {
                side.Visible=side.ShotFrames=0;
                side.Rows.Clear();
            }
            else if(side.ShotFrames>0) side.ShotFrames--;
            if(reset || f.EnergyCount<side.Stocks) side.Glow=0;
            else if(f.EnergyCount>side.Stocks) side.Glow=15;
            else if(side.Glow>0) side.Glow--;
            side.Stocks=f.EnergyCount;
            while(side.Rows.Count>0 && frame-side.Rows[0].Frame>=BurstLifetime*Fight.Rate)
                side.Rows.RemoveAt(0);
            while(side.Visible>0 && frame-side.Changes[0].Frame>=FloatTime) side.Remove(0);

            // Converting a stack changes its icon. Carry the amount across so the popup
            // reports only the actual gain or spend, never two fake removal/application hits.
            if(!reset)
            {
                ConvertStack(side,StatusKind.Eye,StatusKind.EyeHot,f.EyeHot);
                if(f.Blind>0) ConvertStack(side,StatusKind.Bleed,StatusKind.Blind,true);
                if(f.Tremor>0) ConvertStack(side,StatusKind.Tremor,StatusKind.HotTremor,f.HotTremor);
            }
            side.Count=PlatformEffects.Read(f,side.Row);
            for(int k=0;k<KindCount;k++) side.Entries[k].Current=default;
            for(int i=0;i<side.Count;i++)
                side.Entries[(int)side.Row[i].Kind].Current=side.Row[i];
            for(int k=0;k<KindCount;k++)
            {
                var kind=(StatusKind)k;
                ref var entry=ref side.Entries[k];
                int amount=entry.Current.Amount;
                int seconds=kind==StatusKind.ShieldLock?(entry.Current.Remaining+Fight.Rate-1)/Fight.Rate:0;
                int delta=amount-entry.Amount;
                if(delta==0 && seconds==entry.Seconds && entry.Value!=null) continue;
                if(kind==StatusKind.Ammo && delta<0 && !reset) side.ShotFrames=8;
                bool absorbed=delta<0 && (kind==StatusKind.BloodShield || kind==StatusKind.BloodBarrier);
                if(!reset && !absorbed && delta!=0 && kind!=StatusKind.Heart) side.Show(kind,delta,frame);
                entry.Amount=amount;
                entry.Seconds=seconds;
                entry.Value=seconds>0?seconds+"s":amount.ToString();
                entry.Detail=seconds>0?seconds+" 秒":entry.Value+" "+art[k].Unit;
            }
        }

        static void ConvertStack(StatusPanel side,StatusKind normal,StatusKind changed,bool upgraded)
        {
            ref var prior=ref side.Entries[(int)(upgraded?normal:changed)];
            if(prior.Amount==0) return;
            ref var current=ref side.Entries[(int)(upgraded?changed:normal)];
            current.Amount=prior.Amount;
            current.Value=null;
            prior=default;
        }

        void StatusIcon(StatusKind kind,float x,float y,float size,Color tint,int amount=1)
        {
            bool locked=kind==StatusKind.ShieldLock;
            if(locked) tint=Hex(0xf97972,tint.a);
            var icon=kind==StatusKind.Release?stars[Mathf.Clamp(amount,1,3)]:art[(int)kind].Icon;
            Box(x,y,size,size,tint,0,icon);
            if(locked) Box(x+size*.5f-1.5f,y-size*.05f,3,size*1.1f,tint,45);
        }

        // Mirror positions, never glyphs.
        StatusKind? hovered;
        bool hoverFirst, hoverBaptism, hoverEnergy;
        Vector2 pointer;
        static bool ShowStatus(StatusView status,bool details)
        {
            if(status.Kind==StatusKind.Ammo) return false;
            if(details) return true;
            switch(status.Kind)
            {
                case StatusKind.Heart:
                case StatusKind.BloodShield:
                case StatusKind.BloodBarrier: return false;
                case StatusKind.EyeHot: return true;
                default: return status.Amount>0;
            }
        }

        void StatusRow(StatusPanel side,bool left,float inset,bool details)
        {
            int n=0;
            for(int i=0;i<side.Count;i++) if(ShowStatus(side.Row[i],details)) n++;
            if(n==0) return;
            float gap=n>10?2:5, width=Mathf.Min(details?150:68,(639-inset-(n-1)*gap)/n);
            float size=Mathf.Clamp(width-22,16,32);
            int index=0;
            for(int i=0;i<side.Count;i++)
            {
                var status=side.Row[i];
                if(!ShowStatus(status,details)) continue;
                int k=(int)status.Kind;
                var skin=art[k];
                ref var entry=ref side.Entries[k];
                float offset=inset+index++*(width+gap);
                float x=left?66+offset:1534-width-offset;
                bool urgent=status.Kind==StatusKind.EyeHot || status.Kind==StatusKind.ShieldLock;
                Box(x,123,width,35,urgent?Hex(0x62191f,.92f):Hex(0x100e13,.74f));
                if(new Rect(x,123,width,35).Contains(pointer))
                {
                    hovered=status.Kind;
                    hoverFirst=left;
                    Border(x,123,width,35,skin.Tint);
                }
                StatusIcon(status.Kind,left?x+1:x+width-size-1,140-size/2,size,
                    status.Amount>0 || urgent?Color.white:Hex(0xaba9b5,.73f),status.Amount);
                float valueWidth=width-size-3;
                if(details && width>=96)
                {
                    valueWidth=entry.Value.Length>2?36:26;
                    string label=width>=132?skin.Name:skin.Short;
                    float nameWidth=width-size-valueWidth-7;
                    Label(left?x+size+5:x+valueWidth+2,140,nameWidth,label,Fit(label,16,nameWidth),ivory);
                }
                Label(left?x+width-valueWidth-1:x+1,140,valueWidth,entry.Value,Fit(entry.Value,18,valueWidth-1),
                    status.Amount>0 || urgent?skin.Tint:pale,bold:true);
                if(status.Remaining>0 && status.Duration>0)
                {
                    float elapsed=Mathf.Clamp01((float)status.Remaining/status.Duration);
                    float length=width*(status.Kind==StatusKind.Eye || status.Kind==StatusKind.EyeHot?1-elapsed:elapsed);
                    Box(x+(left?0:width-length),156,length,2,skin.Tint);
                }
            }
        }

        string Description(StatusKind kind,in Fighter f)
        {
            switch(kind)
            {
                case StatusKind.Mask: return $"受到的直接伤害 −{f.R.DirectReductionPercent}%。生命降至 55% 时摘下假面，转为伤口。";
                case StatusKind.Wound: return $"直接伤害 +10%，受到的直接伤害 −{f.R.DirectReductionPercent}%。每套攻击起手扣 1 点生命，最低保留 1 点。";
                case StatusKind.RienHeart: return "速度 +2%，每失去 20% 生命，直接伤害 +5%。当前额外 +"+((f.MaxHp-f.Hp)*5/f.MaxHp*5)+"%。";
                case StatusKind.Hermes: return "每种武器首次出手登记一把。集齐九把可发动狂乱，发动后重新收集。";
                case StatusKind.Breath: return "每层增加 5% 暴击率，最多 10 层。暴击造成 1.2 倍最终伤害并消耗 1 层，每 5 秒减半。";
                case StatusKind.Orders: return "普通攻击命中小花指定的键位完成一次指令。每完成 3 次，指令加护与解放升 1 级。";
                case StatusKind.Blessing: return "每级防御等级 +1，最多 3 级，本局持续生效。";
                case StatusKind.Release: return "与指令加护同级。每级攻击等级 +1，最多 3 级，本局持续生效。";
                case StatusKind.Karma: return "指令超过 3 秒未完成，获得 5 层业。每 10 层防御等级 −1，最多 100 层。";
                case StatusKind.Addiction: return "摘面后狂乱就绪时，速度 +2%，攻击等级 +3。发动狂乱时移除。";
                case StatusKind.Weak: return "鞭子命中时施加。每层使造成的直接伤害 −5%，最多 10 层，持续 5 秒。";
                case StatusKind.Fragile: return "大剑命中时施加。每层使受到的直接伤害 +5%，最多 10 层，持续 5 秒。";
                case StatusKind.Heart: return f.Role==Role.Val?"速度 +3%，防御等级 +6。":"速度 +2%，直接伤害 +10%。";
                case StatusKind.Eye: return "完美闪避消耗 6 层，受击消耗 2 层（冷却 1 秒）。每 5 秒恢复 6 层。";
                case StatusKind.EyeHot: return "暂时失去预知眼的闪避加成。每 5 秒恢复 10 层，回满 30 层解除过热。";
                case StatusKind.Future: return "拼刀 +1 层，每层速度 +1%。3 / 5 层减少普通起手 1 / 2 帧，每 5 秒减 1 层。";
                case StatusKind.Ammo: return Layout.Hint($"W + 攻击耗 1 发，倍率加 10 或 30 个百分点。长按 W {ReloadSeconds} 秒装满 5 发。");
                case StatusKind.BloodShield: return Layout.Hint("蓝条为剩余护盾，最多 600 点，不超过生命上限。破盾 8 秒后长按 W 1 秒开盾。");
                case StatusKind.ShieldLock: return Layout.Hint("禁盾结束前无法恢复鲜血护盾。倒计时结束后长按 W 1 秒开盾。");
                case StatusKind.BloodBarrier: return "完美格挡或主动解控时获得屏障，优先抵扣受到的伤害。";
                case StatusKind.AttackLevelUp: return "提高攻击等级，等级差每 3 级影响 1% 伤害。";
                case StatusKind.DefenseLevelDown: return "降低防御等级，等级差每 3 级影响 1% 伤害。";
                case StatusKind.Burn: return "每 0.5 秒受到等于层数的伤害，最多 5 层。";
                case StatusKind.Tremor: return "每次引爆增加等同于当前层数的混乱值，最多 10 层，每 5 秒减 1 层。";
                case StatusKind.HotTremor: return "每次引爆额外受到引爆混乱值 3 倍的伤害。染色保留至震颤归零。";
                case StatusKind.Bleed: return "每次出刀失去层数 ×2 的生命，移动不触发。最多 5 层，持续 5 秒。";
                case StatusKind.Blind: return "每次出刀失去层数 ×3 的生命。流血转为盲血，最多 5 层，持续 5 秒。";
                default: return "";
            }
        }

        void ExplainStatus(in Fighter f)
        {
            float x=hoverFirst?64:891;
            string title="血之洗礼", detail="速度 +3%，攻击与防御等级 +5。免疫流血与盲血的伤害。";
            if(hoverBaptism)
            {
                if(f.BloomBoostRemaining>0)
                    title+="    ·    双倍回气 "+(Mathf.Ceil(f.BloomBoostRemaining*10f/Fight.Rate)/10f).ToString("0.0")+" 秒";
                else title+=f.EnergyGainMultiplier>1?"    ·    双倍回气":"    ·    正常回气";
            }
            Color tone=red;
            if(!hoverBaptism)
            {
                var kind=hovered.Value;
                int k=(int)kind;
                var entry=(hoverFirst?first:second).Entries[k];
                title=art[k].Name+"    "+entry.Detail;
                if(entry.Current.Remaining>0 && kind!=StatusKind.ShieldLock)
                    title+="    ·    "+(entry.Current.Remaining/(float)Fight.Rate).ToString("0.0")+" 秒";
                tone=art[k].Tint;
                detail=Description(kind,f);
            }
            Box(x,232,645,94,Hex(0x120e14,.98f));
            Border(x,232,645,94,brass);
            if(hoverBaptism) Box(x+15,241,33,33,Color.white,0,baptism);
            else StatusIcon(hovered.Value,x+15,241,33,Color.white,(hoverFirst?first:second).Entries[(int)hovered.Value].Amount);
            Label(x+59,258,568,title,21,tone,TextAnchor.MiddleLeft,true);
            Label(x+19,297,607,detail,Fit(detail,18,607),ivory,TextAnchor.MiddleLeft);
        }

        void FloatingStatus(in Match m,Stage stage,in Fighter f,StatusPanel side,bool left,float split,bool portrait)
        {
            int n=side.Visible;
            if(n==0) return;

            // Follow the live fighter even through cross-ups and launches. Keep each stack
            // on its own side of their midpoint, with room for both stacks against a wall.
            const float halfWidth=103;
            float min=left?12:split+5, max=left?split-5:1588;
            float actor=stage.ScreenX(f.X);
            bool burst=side.Rows.Count>0;
            float offset=burst?173:portrait?126:64;
            float x=Mathf.Clamp(actor+(left?-offset:offset),min+halfWidth,max-halfWidth);
            if((burst || portrait) && Mathf.Abs(x-actor)<offset-15)
                x=Mathf.Clamp(actor+(left?offset:-offset),115,1485);
            float y=stage.GroundY-(324+f.Y)*stage.Projection-12;
            float top=303;
            float step=n>1?Mathf.Min(32,(638-top)/(n-1)):32;
            // Near a wall the whole stack may be clamped over either fighter's CLEAR sign.
            foreach(var sign in clearRects)
            {
                if(sign.width==0 || x+halfWidth<sign.xMin || x-halfWidth>sign.xMax) continue;
                float ceiling=sign.yMin-21;
                if(ceiling-(n-1)*step>=top)
                    y=Mathf.Min(y,ceiling);
                else if(y-(n-1)*step-FloatTime*.72f<sign.yMax+21)
                {
                    float before=sign.xMin-halfWidth-6,after=sign.xMax+halfWidth+6;
                    x=before>=115 && (left || after>1485)?before:after;
                }
            }
            for(int i=0;i<n;i++)
            {
                ref var change=ref side.Changes[i];
                var skin=art[(int)change.Kind];
                float age=m.Frame-change.Frame;
                float alpha=Mathf.Clamp01((FloatTime-age)/14f);
                float cy=Mathf.Max(top+i*step,y-(n-i-1)*step-age*.72f);
                float number=Mathf.Clamp(12*change.Number.Length,22,38);
                float width=58+skin.Name.Length*18+number;
                float start=x-width/2;
                var tint=change.Delta>0?mint:red;
                tint.a=alpha;
                Box(start,cy-14,width,28,Hex(0x100d12,.82f*alpha));
                Label(start+1,cy,20,change.Delta>0?"+":"-",21,tint,bold:true);
                StatusIcon(change.Kind,start+22,cy-13,26,new Color(1,1,1,alpha),side.Entries[(int)change.Kind].Amount);
                Label(start+52,cy,skin.Name.Length*18,skin.Name,17,Hex(0xfff0d3,alpha),bold:true);
                Label(start+width-number-3,cy,number,change.Number,Fit(change.Number,18,number),tint,bold:true);
            }
        }

        static readonly string ReloadSeconds=(PlatformEffects.ReloadTime/(float)Fight.Rate).ToString("0.##");
        string supplyKey,ammoHint,shieldHint;
        void SupplyHint(bool shield,float x)
        {
            string key=Button(DuelAction.Special);
            if(supplyKey!=key)
            {
                supplyKey=key;
                ammoHint=$"长按 {key}  {ReloadSeconds} 秒装弹";
                shieldHint=$"长按 {key}  {PlatformEffects.ResupplyTime/(float)Fight.Rate:0.##} 秒开盾";
            }
            string hint=shield?shieldHint:ammoHint;
            Label(x,249,248,hint,Fit(hint,18,248),gold,TextAnchor.MiddleLeft);
        }

        const float PortraitInset=33;
        readonly Dictionary<Role,Texture2D> fighterPortraits=new Dictionary<Role,Texture2D>();

        void FighterPortrait(Role role,bool left,Color accent)
        {
            // A card can borrow another rig. Its face stays with the card, even after a form change.
            if(!fighterPortraits.TryGetValue(role,out var face))
                fighterPortraits[role]=face=Resources.Load<Texture2D>("Duel/Portraits/"+role);
            float x=left?22:1506;
            Box(x,17,72,72,coal);
            if(face!=null) Box(x+4,21,64,64,Color.white,0,face);
            else
            {
                string initial=System.Globalization.StringInfo.GetNextTextElement(Roster.Get(role).Name);
                Label(x+4,53,64,initial,30,ivory,bold:true);
            }
            Border(x,17,72,72,brass,2);
            float edge=left?x:x+69;
            Box(edge,17,3,72,accent);
            Box(left?x:x+56,17,16,3,accent);
            Box(left?x:x+56,86,16,3,accent);
        }

        void HealthBar(Fighter f,bool left,float x,int trail,Color accent)
        {
            const float span=637-PortraitInset, top=61, height=22;
            float perPoint=span/f.MaxHp;
            float value=perPoint*f.Hp, ghost=perPoint*trail;
            float start=x+(left?span-value:0);
            Box(x+(left?span-ghost:0),top,ghost,height,Hex(0x92422d));
            Box(start,top,value,height,f.Hp<=f.MaxHp/4?red:accent);
            Box(start,top,value,4,Hex(0xfff6d8,.56f));
            if(f.Shield>0 && f.Hp>0)
            {
                // A shield covers the full height, measured from the same zero as HP.
                float width=perPoint*f.Shield;
                float edge=left?x+span-width:x;
                Box(edge,top,width,height,Hex(0x278bee));
                Box(edge,top,width,10,Hex(0x50baff));
                Box(edge,top,width,4,Hex(0xb4efff));
                float line=Mathf.Min(2,width*.2f);
                Box(edge+(left?0:width-line),top,line,height,Hex(0xd6f8ff));
            }
            for(int i=1;i<10;i++)Box(x+span*i/10,top,2,height,Hex(0x221a1a,.42f));
        }

        void Panel(Fighter f,bool left,int trail,string controller,bool details,bool showHelp=false,bool training=false)
        {
            float x=left?64+PortraitInset:891;
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            var accent=f.Kit.Future?gold:red;
            float badge=left?64+PortraitInset:1456-PortraitInset;
            var seat=strategies.Active==null?accent:left?gold:red;
            FighterPortrait(f.Role,left,f.BloodBloom?gold:accent);
            controller=CompactName(controller,74);
            Box(badge,20,80,27,Hex(0x120e12,.92f));
            Border(badge,20,80,27,seat);
            Label(badge,33,80,controller,Fit(controller,16,74),seat,bold:true);
            if(f.BloodBloom)
            {
                float icon=left?155+PortraitInset:1413-PortraitInset;
                Box(icon,17,32,32,Color.white,0,baptism);
                if(f.BloomBoostRemaining>0)
                    Box(icon,50,32f*f.BloomBoostRemaining/Fight.BloomBoostDuration,3,gold);
                if(new Rect(icon,17,32,32).Contains(pointer)) { hoverBaptism=true; hoverFirst=left; }
            }
            string name=f.BloodBloom && !details?Roster.Get(f.Role).Name:f.Kit.Name;
            float nameWidth=f.BloodBloom?167:204;
            Label(left?360+PortraitInset-nameWidth:1240-PortraitInset,32,nameWidth,name,Fit(name,27,nameWidth),ivory,align,true);
            string hp=f.Hp+"  /  "+f.MaxHp;
            Label(left?542:895,33,163,hp,Fit(hp,20,163),ivory,left?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,serif:true);
            if(f.Shield>0)
            {
                string extra="+"+f.Shield;
                Label(left?477:1048,33,75,extra,Fit(extra,19,74),Hex(0x71caff),bold:true,serif:true);
            }
            var panel=left?first:second;
            Box(x-3,55,651-PortraitInset,34,coal);
            Border(x-3,55,651-PortraitInset,34,brass,2);
            HealthBar(f,left,x+4,trail,accent);
            bool magazine=f.Kit.Weapon==Weapon.Palermo;
            if(magazine) Cylinder(f,left,panel);
            if(f.Shield>0 && new Rect(x,55,645-PortraitInset,34).Contains(pointer))
            {
                hovered=f.Kit.Barrier?StatusKind.BloodBarrier:StatusKind.BloodShield;
                hoverFirst=left;
            }
            float inset=magazine?CylinderSpace:0;
            // Stamina and stagger share one line. Always reserve the same space
            // for the latter so changing conditions never move either endpoint.
            float length=339-inset, bar=left?68+inset:1532-length-inset;
            var energy=f.Stamina<Fight.GuardCost?red:f.Stamina<20?gold:Hex(0xaddc9c);
            Meter(bar,99,length,f.Stamina/100f,energy,left,5);
            Label(left?415:1099,104,86,"体力 "+f.Stamina,16,energy,align,true);
            var tone=f.Load>=f.LoadLimit*.8f?red:gold;
            Label(left?499:1055,104,46,"混乱",16,tone,align);
            Meter(left?539:895,99,166,f.Load/(float)f.LoadLimit,tone,left,1);
            StatusRow(panel,left,inset,details);
            EnergyRow(f,left,panel);
            if(!f.IsRien && f.Charged && !details && !f.Stunned && f.Mode!=Motion.Escape) UltimateHint(f,left);
            if(details)
            {
                string state=f.EscapeCooldown>0?"冷却 "+Cooldown(f):f.EscapeReady?"就绪":"需 "+Fight.EscapeCost+" 颗";
                string info="解控 "+state+"     ·     最高 "+ranks[f.Style.Best];
                Label(left?220:1020,EnergyY,360,info,18,ivory,align);
            }

            int side=left?0:1, rank=f.Style.Rank;
            bool score=rank>0 || linger[side]>0 || details;
            if(score)
            {
                var ink=colors[rank];
                float rx=left?66:1404;
                float progress=rank==Style.MaxRank?1:(f.Style.Points%Style.Step)/(float)Style.Step;
                int size=(rank==6?42:52)+f.Style.Pulse/2;
                Label(rx+2,261,130,ranks[rank],size,Hex(0x421c19),align,true,true,true);
                Label(rx,258,130,ranks[rank],size,Color.Lerp(ink,ivory,f.Style.Pulse/20f),align,true,true,true);
                Box(rx,292,130,3,Hex(0x564338));
                Box(rx+(left?0:130*(1-progress)),292,130*progress,3,ink);
            }
            if(f.IsRien)
            {
                RienPanel(f,left,details);
                return;
            }
            float tx=left?(score?219:66):(score?981:1134);
            string status=f.Staggered?"易伤  +25%":f.Protection>0?"无敌保护":
                f.Mode==Motion.Escape?"震退":f.Mode==Motion.Broken?"破防":
                f.Mode==Motion.Guard?(f.Stamina<Fight.GuardCost?"体力不足  ·  易破防":"防御"):
                f.Mode==Motion.Evade?(f.Perfect?"完美闪避":"闪避"):
                f.ManualStep>0?ShortName(Roster.RouteOf(f.Manual))+"   "+f.ManualStep+" / "+f.RouteLength+"     "+f.Move.Name.Replace("解象 · ","").Replace("葬礼 · ",""):
                f.Attacking?(f.Chasing?"追击  ·  ":f.Lunging?"反冲  ·  ":"")+f.Move.Name:"";
            if(f.ResupplyTicks>0)
            {
                Label(tx,249,400,f.NeedsAmmo?"装弹":"开盾",24,mint,align,true);
                float start=left?tx+66:tx+170;
                int ticks=f.NeedsAmmo?PlatformEffects.ReloadTime:PlatformEffects.ResupplyTime;
                float filled=164*Mathf.Clamp01(f.ResupplyTicks/(float)ticks);
                Box(start,245,164,8,coal);
                Box(left?start:start+164-filled,245,filled,8,mint);
            }
            else if(status!="")
            {
                if(f.Attacking && !f.IsNinja && f.Boosted) status="强化  ·  "+status;
                Label(left?tx:tx+70,249,330,status,Fit(status,24,324),f.Protected?mint:accent,align,true);
            }
            else if(showHelp && f.Free && !f.Airborne && f.CanResupply && (!f.NeedsAmmo || f.Ammo==0 || details || training)) SupplyHint(!f.NeedsAmmo,tx);
            if(f.IsNinja && f.N.IsCharging)
            {
                float bx=left?tx+152:tx+46;
                Label(bx,288,102,f.ChargeTicks<12?"鞘突":"升龙",18,mint,align,true);
                Box(bx+110,284,108,8,coal);
                Box(bx+110,284,108*f.ChargeTicks/30f,8,mint);
                Box(bx+153,282,2,12,ivory);
            }
            if(f.Attacking && f.Skill==Skill.BloodBurst && (f.Age<=f.Move.Wind-6 || f.ChargeTicks>=16))
            {
                float bx=left?tx+170:tx+98;
                string chargeHint=f.ChargeTicks>=16?"蓄满":"按住 "+Button(DuelAction.Skill)+" 蓄力";
                Label(bx,288,126,chargeHint,Fit(chargeHint,18,126),gold,align,true);
                float progressX=left?bx+128:bx-98;
                Box(progressX,284,92,8,coal);
                float fill=92*Mathf.Clamp01(f.ChargeTicks/16f);
                if(fill>0) Box(progressX+(left?0:92-fill),284,fill,8,red);
            }
            if(linger[side]>0)
                Label(tx,288,400,count[side]+"  连击",29,ivory,align,true);
        }

        void StrokeLast(Color tint,float width)
        {
            var item=items[cursor-1];
            if(item.stroke==null) item.stroke=item.label.gameObject.AddComponent<Outline>();
            item.stroke.effectColor=tint;
            item.stroke.useGraphicAlpha=false;
            item.stroke.effectDistance=new Vector2(width*scale,-width*scale);
            item.stroke.enabled=true;
        }

        void StaggerBadge(Stage stage,Fighter f)
        {
            if(!f.Staggered) return;
            float x=Mathf.Clamp(stage.ScreenX(f.X+f.Face*172),86,1514);
            float y=stage.GroundY-(168+f.Y)*stage.Projection;
            float size=116+Mathf.Max(0,7-f.Age)*2;
            Box(x-size/2,y-size/2,size,size,Color.white,0,stagger);
            Label(x-81,y,162,"陷入混乱",22,Color.white,bold:true);
            items[cursor-1].root.localRotation=Quaternion.Euler(0,0,12);
            float remaining=1-f.Age/(float)Fight.StaggerTime;
            Box(x-53,y+65,106,6,coal);
            Box(x-52,y+66,104*remaining,4,gold);
            Box(x-62+104*remaining,y+51,21,21,Color.white,0,nib);
        }

        // Cap text to the space inside each keycap, including modifiers and keypad keys.
        static float GlyphUnits(char c) => c==' '?.32f:c>127 || c=='W' || c=='M'?1.04f:.68f;
        static float TextUnits(string text)
        {
            float units=0;
            foreach(char c in text) units+=GlyphUnits(c);
            return units;
        }
        static int Fit(string text,int size,float width)
        {
            float units=TextUnits(text);
            return units*size<=width?size:Mathf.Max(10,(int)(width/units));
        }
        static string CompactName(string text,float width)
        {
            if(TextUnits(text)*10<=width) return text;
            float used=11;
            for(int i=0;i<text.Length;i++)
            {
                used+=GlyphUnits(text[i])*10;
                if(used>width) return text.Substring(0,i)+"…";
            }
            return text;
        }
        string Button(DuelAction action) => Layout.Name(action);
        void Legend(Key held,bool training,bool escape,in Fighter player,bool expanded,bool platforms)
        {
            Box(0,818,1600,82,Hex(0x0d0c10,.95f));
            Box(0,818,1600,2,Hex(0x876043));
            if(shown!=Layout)
            {
                shown=Layout;
                labels[0]=Button(DuelAction.Left)+" "+Button(DuelAction.Right);
                for(int i=1;i<=9;i++) labels[i]=Layout.Buttons(keys[i]);
                labels[10]=Button(DuelAction.Swap);
                labels[11]=Button(DuelAction.Training);
                labels[12]=Button(DuelAction.Replay);
                labels[13]=Button(DuelAction.Restart);
                labels[14]="Esc";
            }
            bool ammo=player.Kit.Weapon==Weapon.Palermo;
            bool finale=player.IsRien || player.IsNinja;
            bool special=ammo || player.Kit.BloodShield || finale;
            int count=(expanded?labels.Length:11)-(finale?0:1)-(special?0:1)-(platforms?0:1)-(expanded && strategies.Active!=null?1:0);
            float step=expanded?(1520-184-14)/(float)(count-1):finale?132:142;
            float x=expanded?40:800-(170+step*(count-2)+96)*.5f;
            for(int i=0;i<labels.Length;i++)
            {
                if(i==6 && !special || i==8 && !platforms || i==9 && !finale || i==10 && strategies.Active!=null ||
                    !expanded && i>=10 && i!=labels.Length-1) continue;
                bool down=(held&keys[i])!=0;
                float width=i==0?Mathf.Clamp(labels[i].Length*13+16,55,118):
                    Mathf.Clamp(labels[i].Length*13+16,35,step-58);
                Box(x,842,width,34,down?gold:Hex(0x231e1f));
                Border(x,842,width,34,down?gold:brass);
                Label(x,858,width,labels[i],Fit(labels[i],18,width-5),down?coal:gold,bold:true);
                string tip=i==4&&escape?"解控":i==11&&training?"对战":
                    player.IsRien && i>=1 && i<=3 ? (i==1?"打击":i==2?"突刺":"斩击") :
                    i==6 && player.IsNinja?"留影":
                    i==9 && player.IsNinja?"刀落":
                    i==6 && player.IsRien?"补缺":
                    i==6 && !ammo?"开盾":i==6 && (player.ResupplyTicks>0 || player.Ammo==0)?"装弹":tips[i];
                Label(x+width+8,858,44,tip,19,i==4&&escape?mint:ivory,TextAnchor.MiddleLeft);
                x+=i==0?(expanded?184:170):step;
                if(i==(finale?9:platforms?8:7)) { Box(x-(expanded?3:25),842,1.5f,34,brass); if(expanded) x+=14; }
            }
        }

        // Round up so the countdown never reads zero while escape is still locked.
        static string Cooldown(Fighter f)
        {
            int tenths=(f.EscapeCooldown*10+Fight.Rate-1)/Fight.Rate;
            return tenths/10+"."+tenths%10+" 秒";
        }

        string RouteHint(Technique route)
        {
            bool branch=route.Chord!=0;
            int taps=route.Beats.Count-(branch?2:1);
            string button=Layout.Buttons(route.Button);
            string start=branch?Layout.Buttons(route.Chord)+"  转"+route.Name:button+"  "+route.Name;
            return taps==0?start:start+"    ·    再点 "+taps+" 次 "+button;
        }

        void EscapePrompt(Fighter f)
        {
            string guard=Button(DuelAction.Guard);
            string action=(f.Previous&Key.Guard)!=0?"松开再按 ":"按 ";
            string message=f.EscapeQueued?"解控已响应":
                f.EscapeCooldown>0?"解控冷却中    ·    剩余 "+Cooldown(f):
                !f.EscapeReady?"解控需要 "+Fight.EscapeCost+" 颗能量":
                action+guard+" 解控    ·    消耗 "+Fight.EscapeCost+" 颗能量";
            Color tint=f.EscapeReady?mint:gold;
            Box(514,731,572,58,Hex(0x0e1016,.92f));
            Border(514,731,572,58,tint);
            Label(514,760,572,message,Fit(message,23,548),tint,bold:true);
        }

        void DebugPanel(Stage stage,Fighter f,bool left)
        {
            float s=stage.Projection, y=stage.GroundY;
            // A thin line is the pre-DULI center check. Modern melee uses
            // the actual torso, independent of the old pushbox or held weapon.
            int half=f.HurtHalfWidth;
            Border(stage.ScreenX(f.X-half),y-(Fight.BodyHeight+f.Y)*s,
                Mathf.Max(2,2*half*s),Fight.BodyHeight*s,f.Invincible?gold:mint,2);
            if(f.Attacking)
            {
                int x=f.X-(f.GroundSpin || f.Face==-1?f.Move.Reach:0);
                float width=f.Move.Reach*s*(f.GroundSpin?2:1);
                Fight.StrikeBand(f,out int low,out int high);
                var fill=f.Active?Hex(0xff4025,.32f):Hex(0xffce80,.12f);
                var line=f.Active?red:brass;
                if(f.DimensionCut)
                {
                    // Remote cuts test the feet against one stationary patch.
                    float cutX=stage.ScreenX(f.N.PinX-Fight.CutHalfWidth);
                    float py=y-(f.N.PinY+Fight.CutHalfHeight)*s;
                    float w=2*Fight.CutHalfWidth*s,h=2*Fight.CutHalfHeight*s;
                    Box(cutX,py,w,h,fill);
                    Border(cutX,py,w,h,line,2);
                }
                else if(f.IsRien && !f.LegacyFacing && f.R.Index>=0)
                {
                    // Sample the same taper used by a point-sized victim, not
                    // the full inner height all the way out to the tip.
                    var profile=Rien.Edge(f);
                    for(int j=0;j<12;j++)
                    {
                        int start=profile.Reach*j/12, end=profile.Reach*(j+1)/12;
                        profile.Band((start+end)/2,out int lo,out int hi);
                        float px0=stage.ScreenX(f.X+(f.Face>0?start:-end));
                        float ty=y-(f.Y+hi)*s, tw=(end-start)*s, th=(hi-lo)*s;
                        Box(px0,ty,tw,th,fill);
                        Box(px0,ty,tw,2,line); Box(px0,ty+th-2,tw,2,line);
                    }
                }
                else
                {
                    Box(stage.ScreenX(x),y-high*s,width,(high-low)*s,fill);
                    Border(stage.ScreenX(x),y-high*s,width,(high-low)*s,line,2);
                    for(int i=0;i<2;i++)
                    {
                        if(!Fight.SteelEdge(f,i,out int x0,out int y0,out int x1,out int y1,out int radius))break;
                        float dx=(x1-x0)*f.Face,dy=y1-y0;
                        float len=Mathf.Sqrt(dx*dx+dy*dy)*s;
                        float cx=stage.ScreenX(f.X+(x0+x1)*.5f*f.Face),cy=y-(f.Y+(y0+y1)*.5f)*s;
                        Box(cx-len*.5f,cy-radius*s,len,2*radius*s,fill,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
                        Gem(stage.ScreenX(f.X+x1*f.Face),y-(f.Y+y1)*s,6,line);
                    }
                }
            }
            int px=left?58:1012;
            Box(px,703,530,104,Hex(0x000000,.86f));
            if(f.Mode==Motion.Walk && !f.Airborne)
            {
                string gait=f.Stride==0?"停步":f.Running?"奔跑":f.Direction==f.Face?"行走":"后退";
                Label(px,722,530,$"{gait}   持续 {f.Age+1} 帧   本段距离 {f.Stride}   X {f.X}   Y {f.Y}",18,ivory);
            }
            else
            {
                string multiplier=f.Attacking?$"  ×{f.Move.Multiplier/(float)Move.MultiplierScale:0.####}":"";
                string axis=f.JumpStart>0?"起跳":f.Airborne?(f.Rising?"上升":"下落"):f.OnPlatform?"平台":"地面";
                string state=$"{axis}   {f.Mode}  {f.Skill}{multiplier}   {f.Age} / {f.Length}    X {f.X}   Y {f.Y}";
                Label(px,722,530,state,Fit(state,18,514),ivory);
            }
            float efficiency=f.Style.PowerEfficiency*f.EnergyGainMultiplier*(f.IsNinja && f.Style.Rank>=4?1.25f:1f);
            string resources=$"蓄能效率 {efficiency:0.##}%    混乱 {f.Load}/{f.LoadLimit}    缓冲 {Layout.Buttons(f.Buffer)}/{f.GuardBuffer}    闪避 {f.DodgeLock}    评分 {f.Style.Points}";
            Label(px,752,530,resources,Fit(resources,17,514),mint);
            Box(px+12,768,506,1,Hex(0x4e3930));
            var stats=f.Kit.Stats;
            string damage="攻击力 "+stats.AttackPower;
            Label(px+8,787,86,damage,Fit(damage,16,86),gold,TextAnchor.MiddleLeft);
            // Sword, shield and boot identify the live card stats.
            Box(px+107,777,5,14,gold,-45);
            Box(px+99,786,13,3,gold,45);
            Box(px+101,787,3,8,gold,-45);
            Gem(px+98,794,4,gold);
            string attack="攻击等级 "+f.AttackLevel;
            Label(px+120,787,90,attack,Fit(attack,16,90),ivory,TextAnchor.MiddleLeft);
            Gem(px+224,789,11,gold);
            Box(px+216,778,16,11,gold);
            Box(px+223,778,2,15,coal);
            Box(px+216,782,16,2,coal);
            string defense="防御等级 "+f.DefenseLevel;
            Label(px+237,787,90,defense,Fit(defense,16,90),ivory,TextAnchor.MiddleLeft);
            Box(px+341,778,9,14,gold,13);
            Box(px+335,790,17,5,gold);
            Box(px+334,788,7,4,gold,24);
            string speed=$"速度 {f.Speed:+0;-0;0}%";
            Label(px+356,787,64,speed,Fit(speed,16,64),ivory,TextAnchor.MiddleLeft);
            string power=f.EnergyCount==Fight.MaxEnergy?"能量已满":$"下颗 {f.EnergyRemainder*100/Fight.EnergyUnit}%";
            Label(px+425,787,98,power,Fit(power,16,98),ivory,TextAnchor.MiddleRight);
        }

        // When the two foot points coincide, separate only the labels.
        void CrossingSeats(in Match m,Stage stage)
        {
            float firstX=stage.ScreenX(m.P1.X),secondX=stage.ScreenX(m.P2.X);
            float midpoint=(firstX+secondX)*.5f;
            float half=Mathf.Max(31,Mathf.Abs(firstX-secondX)*.5f)*(firstX<=secondX?1:-1);
            void Seat(float x,float y,string text,Color color)
            {
                x=Mathf.Clamp(x,30,1570);
                y=Mathf.Min(y+42,778);
                Box(x-23,y-13,46,26,Hex(0x0b0a10,.81f));
                Box(x-23,y-13,46,2,color);
                Label(x-23,y+1,46,text,18,color,bold:true);
            }
            Seat(midpoint-half,stage.GroundY-m.P1.Y*stage.Projection,"1P",gold);
            Seat(midpoint+half,stage.GroundY-m.P2.Y*stage.Projection,"2P",red);
        }

        public void Paint(Match m,Stage stage,bool started,bool paused,bool replay,bool debug,Key held,bool interactive=true)
        {
            var plan=strategies.Active;
            bool spectating=plan!=null && plan.Spectating;
            localRien=!spectating && !replay;
            rienFrame=m.Frame;
            hovered=null;
            hoverBaptism=hoverEnergy=false;
            pointer=interactive?Pointer:new Vector2(-1,-1);
            scale=Mathf.Min(canvas.worldCamera.pixelWidth/1600f,canvas.worldCamera.pixelHeight/900f);
            cursor=0;
            if(strategies.Visible)
            {
                PaintStrategies(strategies,stage);
                if(bindings.Visible)PaintBindings(bindings);
                HideUnused();
                return;
            }
            if(GuidePage>=0)
            {
                PaintBladeGuide(GuidePage,GuideName);
                HideUnused();
                return;
            }
            if(!paused && m.SeverSide!=0 && m.SeverAge<Fight.SeverShatter)
            {
                if(m.SeverAge<Stage.BladeTitleFrames)
                    BladeTitle(m.SeverAge,m.SeverSide>0?m.P1:m.P2);
                HideUnused();
                return;
            }
            Box(0,0,1600,282,Color.white,0,fade);
            Box(0,650,1600,250,Color.white,180,fade);
            if(m.Intro==0 && m.Unmask==0)
            {
                float edgeL=stage.ScreenX(Fight.Left),edgeR=stage.ScreenX(Fight.Right);
                if(edgeL>12) Gem(edgeL,stage.GroundY+18,9,brass);
                if(edgeR<1588) Gem(edgeR,stage.GroundY+18,9,brass);
                bool showHelp=started && !spectating && !replay && !paused && !m.Over && !m.P2.IsSuper;
                bool details=paused || debug;
                bool clear1=!m.Over && RienClear(stage,m.P1,0);
                bool clear2=!m.Over && RienClear(stage,m.P2,1);
                bool badge1=!m.Over && OperatorBadge(stage,m.P1,m.P2,plan?.Left,true,first.Rows.Count>0 || clear1);
                bool badge2=!m.Over && OperatorBadge(stage,m.P2,m.P1,plan?.Right,false,second.Rows.Count>0 || clear2);
                Panel(m.P1,true,trail1,Controller(plan?.Left,"P 1"),details,showHelp,m.Training);
                Panel(m.P2,false,trail2,Controller(plan?.Right,m.Training?"木 桩":"C P U"),details);
                Gem(800,68,87,brass); Gem(800,68,84,coal); Gem(800,68,76,brass); Gem(800,68,73,Hex(0x21191b));
                Label(736,65,128,m.Training?"∞":((m.Remaining+59)/60).ToString("D2"),44,ivory,bold:true,serif:true);
                Gem(800,104,6,gold);
                if(replay || m.Training || plan!=null)
                    Label(654,149,292,CupCount>0?$"八角笼   {CupRound} / {CupCount}":replay?"对 局 回 放":m.Training?"自 由 练 习":spectating?"策 略 观 战":"策 略 挑 战",16,gold);
                if(stage.NoticeTime>0) Label(595,212,410,stage.Notice,Fit(stage.Notice,28,404),ivory,bold:true);
                if(!m.Over && (first.Visible>0 || second.Visible>0))
                {
                    bool firstLeft=m.P1.X<=m.P2.X;
                    float split=Mathf.Clamp(stage.ScreenX((m.P1.X+m.P2.X)*.5f),224,1376);
                    FloatingStatus(m,stage,m.P1,first,firstLeft,split,badge1 || clear1);
                    FloatingStatus(m,stage,m.P2,second,!firstLeft,split,badge2 || clear2);
                }
                StaggerBadge(stage,m.P1);
                StaggerBadge(stage,m.P2);
                if(Stage.Crossing(m) && Mathf.Abs(m.P1.X-m.P2.X)<142)
                    CrossingSeats(m,stage);
            }
            bool escape=m.P1.CanEscape(m.P2);
            if(m.Intro>0) Title(m,m.IntroSide>0?m.P1:m.P2);
            if(m.Unmask>0) UnmaskTitle(m);
            else if(m.P1.IsSuper || m.P2.IsSuper || m.Intro>0)
            {
                bool owner=m.Intro>0?m.IntroSide>0:m.P1.IsSuper;
                Sequence(m,owner?m.P1:m.P2,owner);
            }
            else if(debug)
            {
                DebugPanel(stage,m.P1,true); DebugPanel(stage,m.P2,false);
                Label(611,721,378,$"FRAME  {m.Frame}   /   STOP  {m.Stop}",19,gold);
                Label(611,752,378,$"间距  {Mathf.Abs(m.P1.X-m.P2.X)}    高差  {Mathf.Abs(m.P1.Y-m.P2.Y)}",18,mint);
            }
            else if(!started)
            {
                Box(546,715,150,1.5f,brass); Box(904,715,150,1.5f,brass);
                Gem(534,715,7,gold); Gem(1066,715,7,gold);
                Label(540,714,520,m.Training?"自由练习":"移动或出招开始",21,ivory,bold:true);
                string hint=m.Training?(plan==null?Button(DuelAction.Dummy)+" 让木桩出刀":"移动或出招开始陪练")+"    ·    "+Button(DuelAction.Charge)+" 满豆重开":
                    "双击方向疾冲，按住接跑    ·    前方向 + "+Button(DuelAction.Dodge)+" 绕背";
                hint+="    ·    "+Button(DuelAction.Arena)+" 切到"+StrategyMenu.ArenaName(StrategyMenu.NextArena(m.Arena));
                hint+=plan!=null?"    ·    Esc 更换阵容":
                    "    ·    "+Button(DuelAction.Player)+" / "+Button(DuelAction.Opponent)+" 选人    ·    Esc 键位设置 / 角色选择";
                Label(230,765,1140,hint,Fit(hint,19,1140),pale);
                string usage=m.P1.Kit.Weapon==Weapon.Palermo?$"W + 任一攻击强化    ·    站立或移动时长按 W {ReloadSeconds} 秒装弹":
                    m.P1.Kit.BloodShield?"禁盾结束后长按 W 1 秒开盾    ·    站立或移动时可用":
                    m.P1.IsNinja?m.P1.Kit.Hint:
                    m.P1.IsRien?"按蓝花键命中执行指令    ·    长按 W 半秒消耗一颗豆补缺    ·    集齐九把按 F 狂乱":"";
                if(m.P1.IsNinja || m.P2.IsNinja)
                    Label(280,796,1040,GuideName+"  刀忍派生表     ·     "+Layout.Hint(usage),20,gold,bold:true);
                else if(usage.Length>0) Label(300,796,1000,Layout.Hint(usage),17,gold);
            }
            else if(spectating)
            {
                if(!paused && !m.Over)
                {
                    if(m.P1.Attacking && !m.P1.IsRien) Label(66,763,570,"P1   "+m.P1.Move.Name,22,gold,TextAnchor.MiddleLeft,true);
                    if(m.P2.Attacking && !m.P2.IsRien) Label(964,763,570,m.P2.Move.Name+"   P2",22,red,TextAnchor.MiddleRight,true);
                }
            }
            else if(!m.P1.IsRien && m.P1.ManualStep>0 && !m.P1.FullRoute && (!m.P1.Confirm || m.P2.CanBeChained))
            {
                string route=MoveBook.Title(m.P1.Manual);
                string key=Layout.Buttons(m.P1.RouteKey);
                int length=m.P1.RouteLength;
                bool ready=(m.P1.LinkReady || m.P1.OpenLink && m.P1.Age>=m.P1.Move.Wind) &&
                           m.P1.Age<=m.P1.LinkEnd;
                string onBeat=m.P1.OpenLink?"出刀后点 ":"命中后点 ";
                bool hasLink=Fight.QueuedLink(m.P1,m.P2)!=Skill.None;
                bool queued=hasLink && m.P1.Buffer==m.P1.RouteKey;
                string prompt=ready?(queued?key+" 已预输入":"再点 "+key+" 续招"):m.P1.Spent?"收招":onBeat+key;
                if(m.P1.ManualStep==1 && !queued && (!m.P1.Spent || ready))
                {
                    if(m.P1.Manual==Route.BloodSlash) prompt=(ready?"点 ":onBeat)+key+" 或按住蓄力";
                    var alternate=m.P1.Kit.Branch(m.P1.Skill);
                    if(alternate!=null && m.P1.Stamina>=alternate.Cost)
                    {
                        queued=hasLink && m.P1.Buffer==alternate.Chord;
                        prompt=queued?alternate.Name+" 已预输入":
                            key+" 续招    /    "+Layout.Buttons(alternate.Chord)+" 转"+alternate.Name;
                    }
                }
                string command=route+"    "+m.P1.ManualStep+" / "+length+"     ·     "+prompt;
                Label(460,736,680,command,Fit(command,23,670),
                    queued?mint:ready?gold:ivory,bold:true);
                for(int i=0;i<length;i++) Box(804-length*39.5f+i*79,771,72,5,i<m.P1.ManualStep?gold:brass);
            }
            else if(m.P1.EscapeWindow(m.P2)) EscapePrompt(m.P1);
            else
            {
                var branch=m.P1.Kit.Branch(m.P1.Skill);
                var dodge=m.P1.Kit.Evasion;
                string hint=m.P2.Protected && m.P2.Hp>0?"对手保护中    ·    拉开距离，准备下一轮交锋":
                    m.P1.RabbitTime>0 && dodge!=null?"闪避追击    ·    "+RouteHint(dodge):
                    m.P1.ReboundReady?"拼刀平手    ·    按下一段可续招":
                    branch!=null && (m.P1.Confirm && m.P2.CanBeChained || m.P1.OpenLink && m.P1.Age>=m.P1.Move.Wind) &&
                        m.P1.ManualStep==0 &&
                        m.P1.Age<=m.P1.LinkEnd && m.P1.Stamina>=branch.Cost?
                        RouteHint(branch):
                    m.P2.Staggered?"对手混乱    ·    双击方向疾冲，接 "+Button(DuelAction.Skill)+" 追击一刀":
                    m.P1.Staggered?"混乱中无法行动    ·    角色闪烁时可移动或防御":
                    m.P1.Stamina<20?"体力不足    ·    松开防御，走位回体    ·    仍可用 "+Button(DuelAction.Light)+" 起手":
                    m.Training || paused?Layout.Hint(m.P1.Kit.Hint):"";
                if(m.Training && m.P1.IsNinja && !paused && !m.Over)
                {
                    if(bladeCueTicks>0)hint=bladeCue;
                    else if(hint==Layout.Hint(m.P1.Kit.Hint))hint=Layout.Hint("点 J → 再按住 J，挥空也能全屏锁定出斩");
                    hint=GuideName+"  派生表    ·    "+hint;
                    Label(120,763,1360,hint,Fit(hint,24,1340),bladeCueTicks>0?gold:ivory,bold:true);
                }
                else if(hint.Length>0) Label(120,763,1360,hint,Fit(hint,18,1360),m.P1.Stamina<20?gold:pale);
            }
            if(paused && m.Intro==0 && !m.Over) BurstOverlay(m,stage);
            if((paused || m.Over) && !bindings.Visible && !strategies.Visible)
            {
                Box(0,0,1600,818,Hex(0x080608,.52f));
                Box(0,334,1600,201,Hex(0x120f13,.87f));
                Box(0,334,1600,2,brass); Box(0,533,1600,2,brass);
                string title=m.Over?(m.P1.Hp==m.P2.Hp?"平   局":m.P1.Hp>m.P2.Hp?"胜   利":"落   败"):replay?"回 放 暂 停":"暂   停";
                if(spectating && m.Over && m.P1.Hp!=m.P2.Hp)
                    title=(m.P1.Hp>m.P2.Hp?"P1   "+plan.Left.Name:"P2   "+plan.Right.Name)+"   获胜";
                Label(410,401,780,title,Fit(title,55,770),gold,bold:true);
                if(CupCount>0)
                {
                    string status=paused?"空格继续":CupRound==CupCount?"全部播完":"即将进入下一场";
                    Label(200,486,1200,$"第 {CupRound} / {CupCount} 场    ·    {status}    ·    ← → 切换    ·    R 重播    ·    Esc 返回游戏",22,ivory);
                }
                else
                {
                    string restart=Button(DuelAction.Restart), watch=Button(DuelAction.Replay);
                    string hint=replay?watch+" 返回对战    ·    "+restart+" 重新开始":
                        m.Over?restart+" 再来一局    ·    "+watch+" 回看本局":
                        "Esc 继续    ·    "+restart+" 重开    ·    "+Button(DuelAction.Debug)+" 显示判定";
                    hint+="    ·    "+Button(DuelAction.Arena)+" 切到"+StrategyMenu.ArenaName(StrategyMenu.NextArena(m.Arena))+"并重开";
                    Label(200,486,1200,hint,Fit(hint,22,1180),ivory);
                    PaintPauseEntry(BindingMenu.Entry,paused?"Enter":"点击","键位设置");
                    PaintPauseEntry(StrategyMenu.Entry,paused?"→":"点击","角色选择");
                    if(m.P1.IsNinja || m.P2.IsNinja)PaintPauseEntry(GuideEntry,GuideName,"刀忍派生表");
                    Label(300,650,1000,"悬停图标查看状态     ·     解控消耗 1 颗能量     ·     "+(m.P1.IsRien?"集齐九把武器可放狂乱":"攒满 3 颗可放大招"),18,pale);
                }
            }
            Subtitle(stage.Voice,stage.GroundY,m.Intro>0);
            if(m.Intro==0 && m.Unmask==0)
            {
                if(spectating) WatchLegend(plan,replay);
                else Legend(replay || !interactive?flash1.Keys:held,m.Training,escape,m.P1,!started || m.Training || paused || debug || m.Over,m.Platforms);
                if(!bindings.Visible && !strategies.Visible)
                {
                    if(hoverEnergy) ExplainEnergy(hoverFirst?m.P1:m.P2);
                    else if(hovered.HasValue || hoverBaptism) ExplainStatus(hoverFirst?m.P1:m.P2);
                }
            }
            if(!paused && m.Intro==0 && m.Unmask==0 && !m.Over) BurstOverlay(m,stage);
            if(bindings.Visible) PaintBindings(bindings);
            HideUnused();
        }

        void HideUnused()
        {
            for(int i=cursor;i<items.Count;i++)
                if(items[i].root.gameObject.activeSelf) items[i].root.gameObject.SetActive(false);
        }
    }
}
