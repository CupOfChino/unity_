using Duel.Core;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Duel.View
{
    public sealed class DuelHud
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
        readonly Color ivory = Hex(0xfff0d3), gold = Hex(0xf2c582), brass = Hex(0xa87c50),
            coal = Hex(0x100f13), pale = Hex(0xc9bcb0), mint = Hex(0x89dcd6), red = Hex(0xef705b);
        readonly string[] labels = { "A D","J","K","L","U","I","Tab","F2","F3","R","Esc" };
        readonly string[] tips = { "移动","轻击","重击","技能","格挡","闪避","换人","训练","回放","重开","暂停" };
        readonly Key[] keys = {Key.Left|Key.Right,Key.J,Key.K,Key.L,Key.Guard,Key.Dodge,0,0,0,0,0};
        readonly float[] widths = {148,126,126,126,126,126,148,134,134,126,144};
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
        public void Reset() { trail1=trail2=1000; }
        public void Tick(Match m)
        {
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
            TextAnchor align=TextAnchor.MiddleCenter,bool bold=false,bool serif=false)
        {
            var text=Widget<Text>(x,y-size,width,size*2,c);
            text.font=serif?numerals:ui;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.fontSize=Mathf.RoundToInt(size*scale);
            text.alignment=align;
            text.text=s;
        }
        void Panel(Fighter f,bool left,int trail,string controller)
        {
            float x=left?64:891;
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            bool isVal=f.Role==Role.Val;
            var accent=isVal?gold:red;
            float badge=left?64:1440;
            Box(badge,29,96,29,coal);
            Border(badge,29,96,29,accent);
            Label(badge,43,96,controller,17,accent,bold:true);
            Label(left?176:920,42,504,isVal?"瓦伦希娜":"维吉里乌斯",30,ivory,align,true);
            Label(x,46,645,f.Hp+"  /  1000",18,pale,left?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,serif:true);
            Box(x-3,68,651,34,coal);
            Border(x-3,68,651,34,brass,2);
            float value=637*f.Hp/1000f;
            float ghost=637*trail/1000f;
            Box(x+4+(left?637-ghost:0),74,ghost,22,Hex(0x92422d));
            Box(x+4+(left?637-value:0),74,value,22,f.Hp<=250?red:accent);
            Box(x+4+(left?637-value:0),74,value,4,Hex(0xfff6d8,.56f));
            for(int i=1;i<10;i++)Box(x+4+63.7f*i,74,2,22,Hex(0x221a1a,.42f));
            float guard=637*f.Posture/100f;
            Box(x+4,109,637,6,Hex(0x312824));
            Box(x+4+(left?637-guard:0),109,guard,6,f.Posture>28?mint:red);
            Gem(left?50:1550,85,11,brass);
            if(isVal)
            {
                Label(x,141,645,"加速的未来",17,pale,align);
                for(int i=0;i<3;i++)
                {
                    float px=left?181+i*24:1419-i*24;
                    Gem(px,141,12,brass); Gem(px,141,9,f.Future>i?gold:coal);
                }
                if(f.Future>0) Box(left?174:1364,156,62*f.AdvantageTime/150f,2,gold);
            }
            else
                Label(x,141,645,"常 态    /    红色视线",17,pale,align);
            if(f.Attacking)
                Label(x,202,645,(f.Chasing?"追击  ·  ":f.Lunging?"反冲  ·  ":"")+f.Move.Name,30,accent,align,true);
            if(f.Combo>1)
                Label(x,254,645,f.Combo+"  连击",34,ivory,align,true);
        }

        void Legend(Key held,bool training)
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
                Label(x+width+10,858,64,i==7&&training?"对战":tips[i],19,ivory,TextAnchor.MiddleLeft);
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
            Label(px,752,530,$"Guard {f.Posture}    Buffer {f.Buffer}    Dodge {f.DodgeLock}    Combo {f.Combo}",17,mint);
        }

        public void Paint(Match m,Stage stage,bool started,bool paused,bool replay,bool debug,Key held)
        {
            scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            cursor=0;
            Box(0,0,1600,250,Color.white,0,fade);
            Box(0,650,1600,210,Color.white,180,fade);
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
            if(debug)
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
                Label(320,765,960,m.Training?"空格让木桩出刀     ·     近身同时按 J 和空格试拼刀":"轻点走，长按前进跑     ·     双击疾冲     ·     朝对手方向 + I 绕背",19,pale);
            }
            else
            {
                Label(300,763,1000,m.Training?"空格让木桩出刀      ·      朝对手方向 + I 绕背      ·      F1 查看判定":"朝对手方向 + I 绕背      ·      命中后换键变招      ·      F1 查看判定",17,pale);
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
            Legend(replay?m.P1.Previous:held,m.Training);
            for(int i=cursor;i<items.Count;i++)
                if(items[i].root.gameObject.activeSelf) items[i].root.gameObject.SetActive(false);
        }
    }
}
