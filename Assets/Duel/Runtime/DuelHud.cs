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
        readonly Color ivory = Hex(0xfff0d3), gold = Hex(0xf2c582), brass = Hex(0xa87c50),
            coal = Hex(0x100f13), pale = Hex(0xc9bcb0), mint = Hex(0x89dcd6), red = Hex(0xef705b);
        readonly BindingMenu bindings;
        readonly StrategyMenu strategies;
        DuelBindings Layout => bindings.Active;
        public Vector2 Pointer => BindingMenu.Pointer(canvas.worldCamera.pixelRect,Input.mousePosition);
        DuelBindings shown;
        readonly string[] labels=new string[11];
        readonly string[] tips = { "移动","轻击","重击","技能","格挡","闪避","换人","训练","回放","重开","暂停" };
        readonly Key[] keys = {Key.Left|Key.Right,Key.J,Key.K,Key.L,Key.Guard,Key.Dodge,0,0,0,0,0};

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
        public void Reset(Match match)
        {
            flash1=flash2=default;
            trail1=match.P1.MaxHp;
            trail2=match.P2.MaxHp;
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
                    target.Bursts=fx.Bursts;
                    target.BurstFrame=m.Frame;
                    target.BurstNumber=(fx.BurstLoad/fx.Bursts).ToString();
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
        const int KindCount=(int)StatusKind.ShieldLock+1;
        readonly struct StatusArt
        {
            public readonly Texture2D Icon;
            public readonly string Name,Short,Unit;
            public readonly Color Tint;
            public StatusArt(string id,string name,string unit,int color,string brief=null)
            {
                Icon=Resources.Load<Texture2D>("Duel/buff_"+id);
                Name=name; Short=brief??name; Unit=unit; Tint=Hex(color);
            }
        }
        readonly StatusArt[] art=new StatusArt[KindCount] {
            new StatusArt("future","加速的未来","层",0xf2c582,"加速未来"),
            new StatusArt("barrier","鲜血屏障","点",0xef705b),
            new StatusArt("ammo","加速弹","发",0xffce70),
            new StatusArt("tremor","震颤","层",0xf8b563),
            new StatusArt("burn","燃烧","层",0xff8851),
            new StatusArt("attacklevel","攻击等级提升","级",0xf2c582,"攻等提升"),
            new StatusArt("defensedown","防御等级降低","级",0xef8b8a,"防等降低"),
            new StatusArt("bloodshield","鲜血护盾","点",0xf28286),
            new StatusArt("heat","高温装置","点",0xff8851),
            new StatusArt("burst","震颤引爆","点",0xf8b563),
            new StatusArt("bloodshield","禁盾","秒",0xef705b)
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
            public int Count,Visible,Bursts,BurstFrame;
            public string BurstNumber;

            // One moving line per effect. Another hit refreshes it with that hit's actual delta.
            public void Show(StatusKind kind,int delta,int frame)
            {
                for(int i=0;i<Visible;i++)
                    if(Changes[i].Kind==kind) { Remove(i); break; }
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
            if(reset) side.Visible=side.Bursts=0;
            while(side.Visible>0 && frame-side.Changes[0].Frame>=FloatTime) side.Remove(0);

            // Read can drop an expired status or change the order. A missing kind goes back to zero.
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
                bool absorbed=delta<0 && (kind==StatusKind.BloodShield || kind==StatusKind.BloodBarrier);
                if(!reset && !absorbed && delta!=0) side.Show(kind,delta,frame);
                entry.Amount=amount;
                entry.Seconds=seconds;
                entry.Value=seconds>0?seconds+"s":amount.ToString();
                entry.Detail=seconds>0?seconds+" 秒":entry.Value+" "+art[k].Unit;
            }
        }

        void StatusIcon(StatusKind kind,float x,float y,float size,Color tint)
        {
            bool locked=kind==StatusKind.ShieldLock;
            if(locked) tint=Hex(0xf97972,tint.a);
            Box(x,y,size,size,tint,0,art[(int)kind].Icon);
            if(locked) Box(x+size*.5f-1.5f,y-size*.05f,3,size*1.1f,tint,45);
        }

        // Leave the inner 260 px clear for the stagger meter. Mirror positions, never glyphs.
        void StatusRow(StatusPanel side,bool left)
        {
            int n=side.Count;
            if(n==0) return;
            float gap=n<=3?6:3;
            float width=Mathf.Min(186,(378-(n-1)*gap)/n);
            float size=Mathf.Clamp(width-24,20,30);
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            for(int i=0;i<n;i++)
            {
                var status=side.Row[i];
                int k=(int)status.Kind;
                var skin=art[k];
                ref var entry=ref side.Entries[k];
                bool active=status.Amount>0;
                float x=left?66+i*(width+gap):1534-width-i*(width+gap);
                Box(x,144,width,34,Hex(0x181319,.82f));
                StatusIcon(status.Kind,left?x+1:x+width-size-1,161-size/2,size,
                    active?Color.white:Hex(0xaba9b5,.73f));
                float valueWidth=width-size-3;
                if(n<=3)
                {
                    bool full=n<3;
                    valueWidth=full?54:30;
                    string name=full?skin.Name:skin.Short;
                    float nameWidth=width-size-valueWidth-7;
                    Label(left?x+size+5:x+valueWidth+2,160,nameWidth,name,Fit(name,full?17:15,nameWidth),
                        active?ivory:pale,align);
                }
                string value=n<3?entry.Detail:entry.Value;
                Label(left?x+width-valueWidth-1:x+1,160,valueWidth,value,Fit(value,17,valueWidth),
                    active?skin.Tint:pale,bold:true);
                if(status.Remaining>0 && status.Duration>0)
                {
                    float length=width*Mathf.Clamp01((float)status.Remaining/status.Duration);
                    Box(x+(left?0:width-length),176,length,2,skin.Tint);
                }
            }
        }

        void FloatingStatus(in Match m,Stage stage,in Fighter f,StatusPanel side,bool left,float split)
        {
            int n=side.Visible;
            if(n==0) return;

            // Follow the live fighter even through cross-ups and launches. Keep each stack
            // on its own side of their midpoint, with room for both stacks against a wall.
            const float halfWidth=103;
            float min=left?12:split+5, max=left?split-5:1588;
            float actor=stage.ScreenX(f.X);
            bool burst=side.Bursts>0 && m.Frame-side.BurstFrame<62;
            float offset=burst?173:64;
            float x=Mathf.Clamp(actor+(left?-offset:offset),min+halfWidth,max-halfWidth);
            if(burst && Mathf.Abs(x-actor)<158)
                x=Mathf.Clamp(actor+(left?173:-173),115,1485);
            float y=stage.GroundY-(324+f.Drift.Height)*stage.Projection-12;
            bool underPrompt=(x<390+halfWidth && m.P1.Charged) || (x>1210-halfWidth && m.P2.Charged);
            float top=underPrompt?371:321;
            float step=n>1?Mathf.Min(32,(638-top)/(n-1)):32;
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
                StatusIcon(change.Kind,start+22,cy-13,26,new Color(1,1,1,alpha));
                Label(start+52,cy,skin.Name.Length*18,skin.Name,17,Hex(0xfff0d3,alpha),bold:true);
                Label(start+width-number-3,cy,number,change.Number,Fit(change.Number,18,number),tint,bold:true);
            }
        }

        string supplyGuard,ammoHint,shieldHint;
        void SupplyHint(bool shield,float x)
        {
            string guard=Button(DuelAction.Guard);
            if(supplyGuard!=guard)
            {
                supplyGuard=guard;
                string prefix=$"长按 {guard}  {PlatformEffects.ResupplyTime/(float)Fight.Rate:0.##} 秒";
                ammoHint=prefix+"装弹";
                shieldHint=prefix+"开盾";
            }
            string hint=shield?shieldHint:ammoHint;
            Label(x,246,248,hint,Fit(hint,18,248),gold,TextAnchor.MiddleLeft);
        }

        void Panel(Fighter f,bool left,int trail,string controller,bool showHelp=false)
        {
            float x=left?64:891;
            var align=left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            bool isVal=f.Kit.Future;
            var accent=isVal?gold:red;
            float badge=left?64:1440;
            Box(badge,29,96,29,coal);
            Border(badge,29,96,29,accent);
            Label(badge,43,96,controller,Fit(controller,17,90),accent,bold:true);
            string hp=f.Hp+"  /  "+f.MaxHp;
            Label(left?176:1190,42,234,f.Kit.Name,Fit(f.Kit.Name,30,234),ivory,align,true);
            Label(left?418:891,46,291,hp,Fit(hp,18,291),pale,left?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,serif:true);
            Box(x-3,68,651,34,coal);
            Border(x-3,68,651,34,brass,2);
            float value=637f*f.Hp/f.MaxHp;
            float ghost=637f*trail/f.MaxHp;
            Box(x+4+(left?637-ghost:0),74,ghost,22,Hex(0x92422d));
            Box(x+4+(left?637-value:0),74,value,22,f.Hp<=f.MaxHp/4?red:accent);
            Box(x+4+(left?637-value:0),74,value,4,Hex(0xfff6d8,.56f));
            for(int i=1;i<10;i++)Box(x+4+63.7f*i,74,2,22,Hex(0x221a1a,.42f));
            Gem(left?50:1550,85,11,brass);
            const float length=418;
            float bar=left?66:1534-length;
            var energy=f.Stamina<Fight.GuardCost?red:f.Stamina<20?gold:Hex(0xabce82);
            Box(bar,117,length,14,Hex(0x252420));
            float amount=length*f.Stamina/100f;
            Box(bar+(left?length-amount:0),117,amount,14,energy);
            for(int i=1;i<5;i++) Box(bar+i*length/5,117,2,14,coal);
            Label(left?498:1019,124,83,"体力 "+f.Stamina,16,energy,align,true);
            Gem(left?594:1006,124,13,f.EscapeReady?mint:brass);
            Gem(left?594:1006,124,8,f.EscapeReady?ivory:coal);
            string escape=f.EscapeCooldown>0?"解控 "+Cooldown(f):f.EscapeReady?"解控就绪":"解控需 "+Fight.EscapeCost+"%";
            Label(left?610:891,124,99,escape,Fit(escape,17,99),f.EscapeReady?mint:pale,align,true);
            StatusRow(left?first:second,left);
            PowerBar(f,left);

            float mx=left?519:921;
            float charge=160f*f.Load/f.LoadLimit;
            var tone=f.Load==f.LoadLimit?red:gold;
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
                f.Mode==Motion.Escape?"震退":f.Mode==Motion.Broken?"破防":
                f.Mode==Motion.Guard?(f.Stamina<Fight.GuardCost?"体力不足  ·  易破防":"防御"):
                f.Mode==Motion.Evade?(f.Perfect?"完美闪避":"闪避"):
                f.ManualStep>0?MoveBook.Title(f.Manual)+"   "+f.ManualStep+" / "+f.RouteLength+"     "+f.Move.Name.Replace("解象 · ",""):
                f.Attacking?(f.Chasing?"追击  ·  ":f.Lunging?"反冲  ·  ":"")+f.Move.Name:"";
            if(f.ResupplyTicks>0)
            {
                Label(tx,246,400,f.NeedsAmmo?"装弹":"开盾",24,mint,align,true);
                float start=left?tx+66:tx+170;
                float filled=164*Mathf.Clamp01(f.ResupplyTicks/(float)PlatformEffects.ResupplyTime);
                Box(start,242,164,8,coal);
                Box(left?start:start+164-filled,242,filled,8,mint);
            }
            else if(status!="") Label(tx,246,400,status,24,f.Protected?mint:accent,align,true);
            else if(showHelp && f.Free && f.CanResupply) SupplyHint(!f.NeedsAmmo,tx);
            if(linger[side]>0)
                Label(tx,286,400,count[side]+"  连击",29,ivory,align,true);
            else if(f.Style.Best>0)
                Label(tx,284,400,"最高  "+ranks[f.Style.Best],16,pale,align);
        }

        // Match TremorBurstDisplay in the partner mod. Each burst owns one row.
        // The first frame starts at the target's body, and the group follows the launch.
        void BurstRows(Stage stage,in Fighter f,StatusPanel side,int frame)
        {
            if(side.Bursts==0) return;
            float age=(frame-side.BurstFrame)/(float)Fight.Rate;
            if(age>=1.03f) return;
            float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1.03f,age));
            float wobble=Mathf.Sin(age*63f)*6.67f*(1-Mathf.Clamp01(age/.44f));
            float rise=24f*Mathf.Clamp01(age/1.03f);
            float x=Mathf.Clamp(stage.ScreenX(f.X),92,1508);
            float center=stage.GroundY-(156+f.Drift.Height)*stage.Projection;
            float y=Mathf.Clamp(center-58-rise,321+78*(side.Bursts-1),640);
            var amber=Hex(0xffd645,alpha);
            var ink=Hex(0x130d09,alpha);
            Color white=new Color(1,1,1,alpha);
            float numberWidth=side.BurstNumber.Length*29;
            for(int j=0;j<side.Bursts;j++,y-=78)
            {
                Box(x-numberWidth*.5f-24,y-22,44,44,white,0,nib);
                Label(x-53,y,152,side.BurstNumber,49,ink,bold:true);
                StrokeLast(amber,2.8f);
                StatusIcon(StatusKind.Burst,x-65+wobble,y+25,22,white);
                Label(x-44+wobble,y+36,111,"震颤引爆！",21,amber,bold:true);
                StrokeLast(ink,1.5f);
            }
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

        // Cap text to the space inside each keycap, including modifiers and keypad keys.
        static int Fit(string text,int size,float width)
        {
            float units=0;
            foreach(char c in text)
                units+=c==' '?.32f:c>127 || c=='W' || c=='M'?1.04f:.68f;
            return units*size<=width?size:Mathf.Max(10,(int)(width/units));
        }
        string Button(DuelAction action) => Layout.Name(action);
        void Legend(Key held,bool training,bool escape)
        {
            Box(0,818,1600,82,Hex(0x0d0c10,.95f));
            Box(0,818,1600,2,Hex(0x876043));
            if(shown!=Layout)
            {
                shown=Layout;
                labels[0]=Button(DuelAction.Left)+" "+Button(DuelAction.Right);
                for(int i=1;i<=5;i++) labels[i]=Layout.Buttons(keys[i]);
                labels[6]=Button(DuelAction.Swap);
                labels[7]=Button(DuelAction.Training);
                labels[8]=Button(DuelAction.Replay);
                labels[9]=Button(DuelAction.Restart);
                labels[10]="Esc";
            }
            float x=40;
            for(int i=0;i<labels.Length;i++)
            {
                if(i==6 && strategies.Active!=null) continue;
                bool down=(held&keys[i])!=0;
                float width=i==0?Mathf.Clamp(labels[i].Length*13+16,55,120):
                    Mathf.Clamp(labels[i].Length*13+16,35,69);
                Box(x,842,width,34,down?gold:Hex(0x231e1f));
                Border(x,842,width,34,down?gold:brass);
                Label(x,858,width,labels[i],Fit(labels[i],18,width-5),down?coal:gold,bold:true);
                Label(x+width+10,858,64,i==4&&escape?"解控":i==7&&training?"对战":tips[i],19,i==4&&escape?mint:ivory,TextAnchor.MiddleLeft);
                x+=i==0?190:132;
                if(i==5) { Box(x-19,840,1.5f,38,brass); x+=strategies.Active==null?12:75; }
            }
        }

        // Round up so the countdown never reads zero while escape is still locked.
        static string Cooldown(Fighter f)
        {
            int tenths=(f.EscapeCooldown*10+Fight.Rate-1)/Fight.Rate;
            return tenths/10+"."+tenths%10+" 秒";
        }

        static bool Queued(Fighter f) => f.Buffer==f.RouteKey && f.BufferTime>0;

        string RouteHint(Technique route)
        {
            bool branch=route.Chord!=0;
            int taps=route.Beats.Count-(branch?2:1);
            string button=Layout.Buttons(route.Button);
            string start=branch?Layout.Buttons(route.Chord)+"  转"+route.Name:button+"  "+route.Name;
            return taps==0?start:start+"    ·    再点 "+taps+" 次 "+button;
        }

        static string PowerLabel(Fighter f) => f.PowerFraction==0 ? f.Power+"%" : $"{f.Power}.{f.PowerFraction:00}%";

        void EscapePrompt(Fighter f)
        {
            string guard=Button(DuelAction.Guard);
            string action=(f.Previous&Key.Guard)!=0?"松开再按 ":"按 ";
            string message=f.EscapeQueued?"解控已响应":
                f.EscapeCooldown>0?"解控冷却中    ·    剩余 "+Cooldown(f):
                !f.EscapeReady?("解控需 "+Fight.EscapeCost+"% 气力    ·    当前 "+PowerLabel(f)):
                action+guard+" 解控    ·    消耗 "+Fight.EscapeCost+"% 气力";
            Color tint=f.EscapeReady?mint:gold;
            Box(514,731,572,58,Hex(0x0e1016,.92f));
            Border(514,731,572,58,tint);
            Label(514,760,572,message,Fit(message,23,548),tint,bold:true);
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
            Box(px,703,530,104,Hex(0x000000,.86f));
            if(f.Mode==Motion.Walk)
            {
                string gait=f.Stride==0?"停步":f.Running?"奔跑":f.Direction==f.Face?"行走":"后退";
                Label(px,722,530,$"{gait}    持续 {f.Age+1} 帧    本段距离 {f.Stride}    X {f.X}",18,ivory);
            }
            else
            {
                string multiplier=f.Attacking?$"  ×{f.Move.Multiplier/(float)Move.MultiplierScale:0.####}":"";
                string state=$"{f.Mode}  {f.Skill}{multiplier}   {f.Age} / {f.Length}    X {f.X}   Y {f.Drift.Height}";
                Label(px,722,530,state,Fit(state,18,514),ivory);
            }
            string resources=$"回气 {f.Style.PowerEfficiency}%    混乱 {f.Load}/{f.LoadLimit}    缓冲 {Layout.Buttons(f.Buffer)}/{f.GuardBuffer}    闪避 {f.DodgeLock}    评分 {f.Style.Points}";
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
            string speed=$"速度 {stats.Speed:+0;-0;0}%";
            Label(px+356,787,64,speed,Fit(speed,16,64),ivory,TextAnchor.MiddleLeft);
            string power=$"气力 {f.Power}.{f.PowerFraction:00}%";
            Label(px+425,787,98,power,Fit(power,16,98),ivory,TextAnchor.MiddleRight);
        }

        public void Paint(Match m,Stage stage,bool started,bool paused,bool replay,bool debug,Key held)
        {
            var plan=strategies.Active;
            bool spectating=plan!=null && plan.Spectating;
            scale=Mathf.Min(canvas.worldCamera.pixelWidth/1600f,canvas.worldCamera.pixelHeight/900f);
            cursor=0;
            Box(0,0,1600,375,Color.white,0,fade);
            Box(0,650,1600,210,Color.white,180,fade);
            if(m.Intro==0)
            {
                float edgeL=stage.ScreenX(Fight.Left),edgeR=stage.ScreenX(Fight.Right);
                if(edgeL>12) Gem(edgeL,stage.GroundY+18,9,brass);
                if(edgeR<1588) Gem(edgeR,stage.GroundY+18,9,brass);
                bool showHelp=started && !spectating && !replay && !paused && !m.Over && !m.P2.IsSuper;
                Panel(m.P1,true,trail1,plan?.Left?.Name ?? "P 1",showHelp);
                Panel(m.P2,false,trail2,m.Training?"木 桩":plan?.Right.Name ?? "C P U");
                Gem(800,84,112,brass); Gem(800,84,108,coal); Gem(800,84,97,brass); Gem(800,84,94,Hex(0x21191b));
                Label(732,80,136,m.Training?"∞":((m.Remaining+59)/60).ToString("D2"),52,ivory,bold:true,serif:true);
                Gem(800,126,7,gold);
                Label(654,185,292,replay?"对 局 回 放":m.Training?"自 由 练 习":spectating?"策 略 观 战":plan!=null?"策 略 挑 战":"单 人 对 战",17,gold);
                if(stage.NoticeTime>0) Label(500,255,600,stage.Notice,30,ivory,bold:true);
                if(!m.Over && (first.Visible>0 || second.Visible>0))
                {
                    bool firstLeft=m.P1.X<=m.P2.X;
                    float split=Mathf.Clamp(stage.ScreenX((m.P1.X+m.P2.X)*.5f),224,1376);
                    FloatingStatus(m,stage,m.P1,first,firstLeft,split);
                    FloatingStatus(m,stage,m.P2,second,!firstLeft,split);
                }
                if(!m.Over)
                {
                    BurstRows(stage,m.P1,first,m.Frame);
                    BurstRows(stage,m.P2,second,m.Frame);
                }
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
                string hint=m.Training?Button(DuelAction.Dummy)+" 让木桩出刀    ·    "+Button(DuelAction.Charge)+" 满气力重开":
                    "长按前进跑    ·    前方向 + "+Button(DuelAction.Dodge)+" 绕背";
                hint+=plan!=null?"    ·    Esc 更换策略":
                    "    ·    "+Button(DuelAction.Player)+" / "+Button(DuelAction.Opponent)+" 切换角色    ·    Esc 键位设置 / 策略对战";
                Label(230,765,1140,hint,Fit(hint,19,1140),pale);
            }
            else if(spectating)
            {
                if(!paused && !m.Over)
                {
                    if(m.P1.Attacking) Label(66,763,570,"P1   "+m.P1.Move.Name,22,gold,TextAnchor.MiddleLeft,true);
                    if(m.P2.Attacking) Label(964,763,570,m.P2.Move.Name+"   P2",22,red,TextAnchor.MiddleRight,true);
                }
            }
            else if(m.P1.ManualStep>0 && !m.P1.FullRoute && (!m.P1.Confirm || m.P2.CanBeChained))
            {
                string route=MoveBook.Title(m.P1.Manual);
                string key=Layout.Buttons(m.P1.RouteKey);
                int length=m.P1.RouteLength;
                bool ready=m.P1.Confirm && m.P1.Age<=m.P1.LinkEnd;
                bool queued=Queued(m.P1);
                string prompt=ready?(queued?key+" 已预输入":"再点 "+key+" 续招"):m.P1.Spent?"收招":"命中后点 "+key;
                Label(460,736,680,route+"    "+m.P1.ManualStep+" / "+length+"     ·     "+prompt,23,
                    queued?mint:ready?gold:ivory,bold:true);
                for(int i=0;i<length;i++) Box(804-length*39.5f+i*79,771,72,5,i<m.P1.ManualStep?gold:brass);
            }
            else if(m.P1.EscapeWindow(m.P2)) EscapePrompt(m.P1);
            else
            {
                var branch=m.P1.Kit.Branch(m.P1.Skill);
                var dodge=m.P1.Kit.Evasion;
                string hint=m.P2.Protected && m.P2.Hp>0?"对手保护中    ·    拉开距离，准备下一轮交锋":
                    m.P1.RabbitTime>0 && dodge!=null?"碎影追击    ·    "+RouteHint(dodge):
                    branch!=null && m.P1.Confirm && m.P2.CanBeChained && m.P1.ManualStep==0 &&
                        m.P1.Age<=m.P1.LinkEnd && m.P1.Stamina>=branch.Cost?
                        RouteHint(branch):
                    m.P2.Staggered?"对手混乱    ·    双击方向疾冲，接 "+Button(DuelAction.Skill)+" 追击一刀":
                    m.P1.Staggered?"混乱中无法行动    ·    角色闪烁时可移动或防御":
                    m.P1.Stamina<20?"体力不足    ·    松开防御，走位回体    ·    仍可用 "+Button(DuelAction.Light)+" 起手":
                    Layout.Hint(m.P1.Kit.Hint);
                Label(120,763,1360,hint,Fit(hint,18,1360),m.P1.Stamina<20?gold:pale);
            }
            if((paused || m.Over) && !bindings.Visible && !strategies.Visible)
            {
                Box(0,0,1600,818,Hex(0x080608,.52f));
                Box(0,334,1600,201,Hex(0x120f13,.87f));
                Box(0,334,1600,2,brass); Box(0,533,1600,2,brass);
                string title=m.Over?(m.P1.Hp==m.P2.Hp?"平   局":m.P1.Hp>m.P2.Hp?"胜   利":"落   败"):replay?"回 放 暂 停":"暂   停";
                if(spectating && m.Over && m.P1.Hp!=m.P2.Hp)
                    title=(m.P1.Hp>m.P2.Hp?"P1   "+plan.Left.Name:"P2   "+plan.Right.Name)+"   获胜";
                Label(410,401,780,title,Fit(title,55,770),gold,bold:true);
                string restart=Button(DuelAction.Restart), watch=Button(DuelAction.Replay);
                string hint=replay?watch+" 返回对战    ·    "+restart+" 重新开始":
                    m.Over?restart+" 再来一局    ·    "+watch+" 回看本局":
                    "Esc 继续    ·    "+restart+" 重开    ·    "+Button(DuelAction.Debug)+" 显示判定";
                Label(200,486,1200,hint,22,ivory);
                PaintPauseEntry(BindingMenu.Entry,paused?"Enter":"点击","键位设置");
                PaintPauseEntry(StrategyMenu.Entry,paused?"→":"点击","策略对战");
            }
            Subtitle(stage.Voice);
            if(m.Intro==0)
            {
                if(spectating) WatchLegend(plan,replay);
                else Legend(replay?m.P1.Previous:held,m.Training,escape);
            }
            if(strategies.Visible) PaintStrategies(strategies);
            if(bindings.Visible) PaintBindings(bindings);
            for(int i=cursor;i<items.Count;i++)
                if(items[i].root.gameObject.activeSelf) items[i].root.gameObject.SetActive(false);
        }
    }
}
