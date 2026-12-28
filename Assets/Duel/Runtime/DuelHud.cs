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
        }
        readonly Font numerals;
        readonly Font ui;
        readonly Texture2D fade;
        readonly Texture2D stagger=Resources.Load<Texture2D>("Duel/stagger_badge");
        readonly Texture2D nib=Resources.Load<Texture2D>("Duel/stagger_nib");
        readonly Color ivory = Hex(0xfff0d3), gold = Hex(0xf2c582), brass = Hex(0xa87c50),
            coal = Hex(0x100f13), pale = Hex(0xc9bcb0), mint = Hex(0x89dcd6), red = Hex(0xef705b);
        readonly string[] labels = { "A D","J","K","L","U","I","Tab","F2","F3","R","Esc" };
        readonly string[] tips = { "移动","轻击","重击","技能","格挡","闪避","换人","训练","回放","重开","暂停" };
        readonly Key[] keys = {Key.Left|Key.Right,Key.J,Key.K,Key.L,Key.Guard,Key.Dodge,0,0,0,0,0};
        readonly float[] widths = {148,126,126,126,126,126,148,134,134,126,144};
        static readonly string[] ranks = { "D","C","B","A","S","SS","SSS" };
        readonly Color[] colors = { Hex(0xb8a794), Hex(0xc0e5d6), Hex(0x8eddf6), Hex(0xffcd73),
            Hex(0xff9951), Hex(0xff7353), Hex(0xffef9a) };
        readonly int[] count = new int[2], linger = new int[2];
        int trail1,trail2;
        float scale;

        public DuelHud()
        {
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
        public void Reset()
        {
            trail1=trail2=Fight.MaxHp;
            linger[0]=linger[1]=count[0]=count[1]=0;
        }
        void Track(int i,int combo)
        {
            if(combo>1) { count[i]=combo; linger[i]=28; }
            else if(combo==1) linger[i]=0;
            else if(linger[i]>0) linger[i]--;
        }
        public void Tick(Match m)
        {
            Track(0,m.P1.Combo); Track(1,m.P2.Combo);
            if(m.Stop>0)return;
            trail1=Mathf.Max(trail1-5,m.P1.Hp);
            trail2=Mathf.Max(trail2-5,m.P2.Hp);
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
        void Panel(Fighter f,bool left,int trail,string controller)
        {
            float x=left?64:891;
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            bool isVal=f.Kit.Future;
            var accent=isVal?gold:red;
            float badge=left?64:1440;
            Box(badge,29,96,29,coal);
            Border(badge,29,96,29,accent);
            Label(badge,43,96,controller,17,accent,bold:true);
            Label(left?176:920,42,504,f.Kit.Name,30,ivory,align,true);
            Label(x,46,645,(f.Shield>0?"鲜血屏障 "+f.Shield+"     ":"")+f.Hp+"  /  "+Fight.MaxHp,18,pale,left?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,serif:true);
            Box(x-3,68,651,34,coal);
            Border(x-3,68,651,34,brass,2);
            float value=637f*f.Hp/Fight.MaxHp;
            float ghost=637f*trail/Fight.MaxHp;
            Box(x+4+(left?637-ghost:0),74,ghost,22,Hex(0x92422d));
            Box(x+4+(left?637-value:0),74,value,22,f.Hp<=Fight.MaxHp/4?red:accent);
            Box(x+4+(left?637-value:0),74,value,4,Hex(0xfff6d8,.56f));
            for(int i=1;i<10;i++)Box(x+4+63.7f*i,74,2,22,Hex(0x221a1a,.42f));
            float guard=637*f.Posture/100f;
            Box(x+4,109,637,6,Hex(0x312824));
            Box(x+4+(left?637-guard:0),109,guard,6,f.Posture>28?mint:red);
            Gem(left?50:1550,85,11,brass);
            float bar=left?66:1086;
            var energy=f.Stamina<20?red:Hex(0xabce82);
            Box(bar,124,448,12,Hex(0x252420));
            float amount=448*f.Stamina/100f;
            Box(bar+(left?448-amount:0),124,amount,12,energy);
            for(int i=1;i<5;i++) Box(bar+i*89.6f,124,2,12,coal);
            Label(left?528:989,130,83,"体力 "+f.Stamina,16,energy,align,true);
            Gem(left?624:976,130,13,f.EscapeReady?mint:brass);
            Gem(left?624:976,130,8,f.EscapeReady?ivory:coal);
            Label(left?642:885,130,73,f.EscapeReady?"解困 1":"已用尽",17,f.EscapeReady?mint:pale,align,true);
            if(isVal)
            {
                Label(x,161,645,"加速的未来",16,pale,align);
                Label(left?244:1256,161,62,"预知眼",16,f.Dodging?red:pale,align);
                for(int i=0;i<3;i++)
                {
                    float px=left?173+i*22:1427-i*22;
                    Gem(px,161,11,brass); Gem(px,161,8,f.Future>i?gold:coal);
                }
                if(f.Future>0) Box(left?168:1378,174,54*f.AdvantageTime/150f,2,gold);
            }
            else if(f.Kit.Barrier) Label(x,161,645,"常 态    /    红色视线",16,pale,align);
            SuperBar(f,left);

            float mx=left?519:921;
            float charge=160f*f.Load/Fight.LoadLimit;
            var tone=f.Load==Fight.LoadLimit?red:gold;
            Label(left?455:1089,161,56,"混乱",15,tone,align);
            Box(mx,157,160,8,Hex(0x41302a));
            if(charge>0) Box(mx+(left?160-charge:0),157,charge,8,tone);
            Gem(left?693:907,161,9,tone);
            int side=left?0:1, rank=f.Style.Rank;
            Color ink=colors[rank];
            float rx=left?64:1410;
            float progress=rank==Style.MaxRank?1:(f.Style.Points%Style.Step)/(float)Style.Step;
            int size=(rank==6?49:58)+f.Style.Pulse/2;
            Label(rx+2,258,126,ranks[rank],size,Hex(0x421c19),align,true,true,true);
            Label(rx,255,126,ranks[rank],size,Color.Lerp(ink,ivory,f.Style.Pulse/20f),align,true,true,true);
            Box(rx,294,126,4,Hex(0x564338));
            Box(rx+(left?0:126*(1-progress)),294,126*progress,4,ink);
            float line=left?214:1385;
            Box(line,236,1.5f,56,Hex(0xbe9161,.65f));
            float tx=left?235:965;
            string status=f.Staggered?"易伤  +25%":f.Protection>0?"无敌保护":
                f.Mode==Motion.Escape?"震退":f.Mode==Motion.Guard?"防御":
                f.Mode==Motion.Evade?(f.Perfect?"完美闪避":"闪避"):
                f.ManualStep>0?MoveBook.Title(f.Manual)+"   "+f.ManualStep+" / "+f.RouteLength+"     "+f.Move.Name.Replace("解象 · ",""):
                f.Attacking?(f.Chasing?"追击  ·  ":f.Lunging?"反冲  ·  ":"")+f.Move.Name:"";
            if(status!="") Label(tx,246,400,status,24,f.Protected?mint:accent,align,true);
            if(linger[side]>0)
                Label(tx,286,400,count[side]+"  连击",29,ivory,align,true);
            else if(f.Style.Best>0)
                Label(tx,284,400,"最高  "+ranks[f.Style.Best],16,pale,align);
        }

        void StaggerBadge(Stage stage,Fighter f)
        {
            if(!f.Staggered) return;
            float x=Mathf.Clamp(stage.ScreenX(f.X+f.Face*172),86,1514);
            float y=stage.GroundY-(168+f.Drift.Height)*stage.Projection;
            float size=116+Mathf.Max(0,7-f.Age)*2;
            Box(x-size/2,y-size/2,size,size,Color.white,0,stagger);
            Label(x-81,y,162,"陷入混乱",22,Color.white,bold:true);
            items[cursor-1].root.localRotation=Quaternion.Euler(0,0,12);
            float remaining=1-f.Age/(float)Fight.StaggerTime;
            Box(x-53,y+65,106,6,coal);
            Box(x-52,y+66,104*remaining,4,gold);
            Box(x-62+104*remaining,y+51,21,21,Color.white,0,nib);
        }

        void Legend(Key held,bool training,bool escape)
        {
            Box(0,818,1600,82,Hex(0x0d0c10,.95f));
            Box(0,818,1600,2,Hex(0x876043));
            float x=70;
            for(int i=0;i<labels.Length;i++)
            {
                bool down=(held&keys[i])!=0;
                float width=labels[i].Length>2?55:labels[i].Length==2?46:35;
                Box(x,842,width,34,down?gold:Hex(0x231e1f));
                Border(x,842,width,34,down?gold:brass);
                Label(x,858,width,labels[i],18,down?coal:gold,bold:true);
                Label(x+width+10,858,64,i==4&&escape?"解困":i==7&&training?"对战":tips[i],19,i==4&&escape?mint:ivory,TextAnchor.MiddleLeft);
                x+=widths[i];
                if(i==5) { Box(x-19,840,1.5f,38,brass); x+=12; }
            }
        }

        void DebugPanel(Stage stage,Fighter f,bool left)
        {
            float s=stage.Projection, y=stage.GroundY;
            Border(stage.ScreenX(f.X-Fight.Gap/2),y-(285+f.Drift.Height)*s,Fight.Gap*s,285*s,f.Invincible?gold:mint,2);
            if(f.Attacking)
            {
                int x=f.X-(f.Face==-1?f.Move.Reach:0);
                Box(stage.ScreenX(x),y-238*s,f.Move.Reach*s,167*s,f.Active?Hex(0xff4025,.32f):Hex(0xffce80,.12f));
                Border(stage.ScreenX(x),y-238*s,f.Move.Reach*s,167*s,f.Active?red:brass,2);
            }
            int px=left?58:1012;
            Box(px,703,530,68,Hex(0x000000,.86f));
            if(f.Mode==Motion.Walk)
            {
                string gait=f.Stride==0?"停步":f.Running?"奔跑":f.Direction==f.Face?"行走":"后退";
                Label(px,722,530,$"{gait}    持续 {f.Age+1} 帧    本段距离 {f.Stride}    X {f.X}",18,ivory);
            }
            else Label(px,722,530,$"{f.Mode}  {f.Skill}   {f.Age} / {f.Length}    X {f.X}   Y {f.Drift.Height}",18,ivory);
            Label(px,752,530,$"防御 {f.Posture}    混乱值 {f.Load}    缓冲 {f.Buffer}/{f.GuardBuffer}    闪避 {f.DodgeLock}    评分 {f.Style.Points}",17,mint);
        }

        public void Paint(Match m,Stage stage,bool started,bool paused,bool replay,bool debug,Key held)
        {
            scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            cursor=0;
            Box(0,0,1600,375,Color.white,0,fade);
            Box(0,650,1600,210,Color.white,180,fade);
            if(m.Intro==0)
            {
                float edgeL=stage.ScreenX(Fight.Left),edgeR=stage.ScreenX(Fight.Right);
                if(edgeL>12) Gem(edgeL,stage.GroundY+18,9,brass);
                if(edgeR<1588) Gem(edgeR,stage.GroundY+18,9,brass);
                Panel(m.P1,true,trail1,"P 1");
                Panel(m.P2,false,trail2,m.Training?"木 桩":"C P U");
                Gem(800,84,112,brass); Gem(800,84,108,coal); Gem(800,84,97,brass); Gem(800,84,94,Hex(0x21191b));
                Label(732,80,136,m.Training?"∞":((m.Remaining+59)/60).ToString("D2"),52,ivory,bold:true,serif:true);
                Gem(800,126,7,gold);
                Label(654,185,292,replay?"对 局 回 放":m.Training?"自 由 练 习":"单 人 对 战",17,gold);
                if(stage.NoticeTime>0) Label(500,255,600,stage.Notice,30,ivory,bold:true);
                StaggerBadge(stage,m.P1);
                StaggerBadge(stage,m.P2);
            }
            bool escape=m.P1.CanEscape(m.P2);
            if(m.Intro>0) Title(m,m.IntroSide>0?m.P1:m.P2);
            if(m.P1.IsSuper || m.P2.IsSuper)
                Sequence(m,m.P1.IsSuper?m.P1:m.P2,m.P1.IsSuper);
            else if(debug)
            {
                DebugPanel(stage,m.P1,true); DebugPanel(stage,m.P2,false);
                Label(611,721,378,$"FRAME  {m.Frame}   /   STOP  {m.Stop}",19,gold);
                Label(611,752,378,$"间距  {Mathf.Abs(m.P1.X-m.P2.X)}",18,mint);
            }
            else if(!started)
            {
                Box(546,715,150,1.5f,brass); Box(904,715,150,1.5f,brass);
                Gem(534,715,7,gold); Gem(1066,715,7,gold);
                Label(540,714,520,m.Training?"自由练习":"移动或出招开始",21,ivory,bold:true);
                Label(320,765,960,m.Training?"空格让木桩出刀    ·    F6 满大招重开    ·    F4 / F5 切换角色":"长按前进跑    ·    前方向 + I 绕背    ·    F4 / F5 切换双方角色",19,pale);
            }
            else if(m.P1.ManualStep>0 && !m.P1.FullRoute && (!m.P1.Confirm || m.P2.CanBeChained))
            {
                string route=MoveBook.Title(m.P1.Manual);
                string key=m.P1.RouteKey.ToString();
                int length=m.P1.RouteLength;
                bool ready=m.P1.Confirm && m.P1.Age<=m.P1.Move.Wind+10;
                bool queued=(m.P1.Buffer&m.P1.RouteKey)!=0;
                string prompt=ready?(queued?key+" 已预输入":"再点 "+key+" 续招"):m.P1.Spent?"收招":"命中后点 "+key;
                Label(460,736,680,route+"    "+m.P1.ManualStep+" / "+length+"     ·     "+prompt,23,
                    queued?mint:ready?gold:ivory,bold:true);
                for(int i=0;i<length;i++) Box(804-length*39.5f+i*79,771,72,5,i<m.P1.ManualStep?gold:brass);
            }
            else if(escape)
            {
                Box(547,731,506,58,Hex(0x0e1a21,.88f));
                Border(547,731,506,58,mint);
                Label(548,760,504,m.P1.EscapeQueued?"解 困  ·  已 响 应":(m.P1.Previous&Key.Guard)!=0?
                    "松开再按 U 解困    /    本场 1 次":"按 U 解困    /    本场 1 次",24,mint,bold:true);
            }
            else
            {
                var branch=m.P1.Kit.Branch(m.P1.Skill);
                var dodge=m.P1.Kit.Evasion;
                string hint=m.P2.Protected && m.P2.Hp>0?"对手保护中    ·    拉开距离，准备下一轮交锋":
                    m.P1.RabbitTime>0 && dodge!=null?"碎影追击    ·    "+dodge.Button+"  "+dodge.Name+"    →    "+dodge.Button:
                    branch!=null && m.P1.Confirm && m.P2.CanBeChained && m.P1.ManualStep==0 &&
                        m.P1.Age<=m.P1.LinkEnd && m.P1.Stamina>=branch.Cost?
                        Chord(branch.Chord)+"  转"+branch.Name+"    ·    再点 "+(branch.Beats.Length-2)+" 次 "+branch.Button:
                    m.P2.Staggered?"对手混乱    ·    双击方向疾冲，接 L 追击一刀":
                    m.P1.Staggered?"混乱中无法行动    ·    角色闪烁时可移动或防御":
                    m.P1.Stamina<20?"体力不足    ·    松开防御，走位回体    ·    仍可用 J 起手":
                    m.P1.Kit.Hint;
                Label(245,763,1110,hint,18,m.P1.Stamina<20?gold:pale);
            }
            if(paused || m.Over)
            {
                Box(0,0,1600,818,Hex(0x080608,.52f));
                Box(0,334,1600,201,Hex(0x120f13,.87f));
                Box(0,334,1600,2,brass); Box(0,533,1600,2,brass);
                string title=m.Over?(m.P1.Hp==m.P2.Hp?"平   局":m.P1.Hp>m.P2.Hp?"胜   利":"落   败"):replay?"回 放 暂 停":"暂   停";
                Label(410,401,780,title,55,gold,bold:true);
                string hint=replay?"F3 返回对战    ·    R 重新开始":m.Over?"R 再来一局    ·    F3 回看本局":"Esc 继续    ·    R 重开    ·    F1 显示判定";
                Label(200,486,1200,hint,22,ivory);
            }
            Subtitle(stage.Voice);
            if(m.Intro==0) Legend(replay?m.P1.Previous:held,m.Training,escape);
            for(int i=cursor;i<items.Count;i++)
                if(items[i].root.gameObject.activeSelf) items[i].root.gameObject.SetActive(false);
        }
    }
}
