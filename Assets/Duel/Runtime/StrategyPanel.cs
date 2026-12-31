using Duel.Core;
using UnityEngine;
using System.Collections.Generic;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        // Keep short taps visible between draws without extending the actual input.
        struct InputFlash
        {
            Key direction,action;
            int moveTime,actionTime;
            public Key Keys => direction|action;
            public void Tick(Key value)
            {
                var move=value&(Key.Left|Key.Right);
                var press=value&(Key.Attacks|Key.Guard|Key.Dodge|Key.Special|Key.Jump|Key.Down|Key.Finale);
                if(move!=0) { direction=move; moveTime=6; }
                else if(moveTime>0 && --moveTime==0) direction=0;
                if(press!=0) { action=press; actionTime=10; }
                else if(actionTime>0 && --actionTime==0) action=0;
            }
        }
        InputFlash flash1,flash2;

        // All coordinates are in the same 1600 x 900 space as the combat HUD.
        readonly Dictionary<string,Texture2D> menuIcons=new Dictionary<string,Texture2D>();
        Texture2D MenuIcon(string name)
        {
            if(!menuIcons.TryGetValue(name,out var tex))
                menuIcons[name]=tex=Resources.Load<Texture2D>("Duel/"+name);
            return tex;
        }
        static readonly Color p1Ink=Hex(0xffc466),p2Ink=Hex(0xff7266),paper=Hex(0xffefcf);
        static Color SeatInk(int i)=>i==0?p1Ink:p2Ink;
        static readonly string[] modeTitle={"人机对战","自由训练","双电脑观战"};
        Texture2D selectionSeal,halo;
        static Texture2D Glow(bool dial)
        {
            int n=dial?512:128;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pix=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(x+.5f)*2/n-1,v=(y+.5f)*2/n-1;
                float r=Mathf.Sqrt(u*u+v*v);
                float alpha=Mathf.Clamp01(1-r);
                if(!dial)alpha=alpha*alpha;
                else
                {
                    float a=Mathf.Atan2(v,u);
                    float segment=Mathf.Abs(Mathf.Sin(a*12));
                    float rule=Mathf.Abs(Mathf.Sin(a*72));
                    float arc=Mathf.Abs(Mathf.Sin(a*4));
                    float ink=0;
                    if(Mathf.Abs(r-.74f)<.002f || Mathf.Abs(r-.853f)<.003f ||
                       Mathf.Abs(r-.875f)<.002f && arc>.24f)ink=.72f;
                    if(r>.766f && r<.834f && (rule<.19f || segment<.045f))ink=.9f;
                    if(r>.667f && r<.94f && segment<.026f)ink=.78f;
                    if(r>.48f && r<.66f && Mathf.Abs(r-.55f-.07f*Mathf.Cos(a*8))<.0025f)ink=.44f;
                    alpha=ink;
                }
                pix[y*n+x]=new Color(1,1,1,alpha);
            }
            t.SetPixels32(pix);t.Apply(false,true);
            return t;
        }
        public void DisposeSelector()
        {
            if(selectionSeal)Object.Destroy(selectionSeal);
            if(halo)Object.Destroy(halo);
            foreach(var face in portraits.Values)if(face)Object.Destroy(face);
            portraits.Clear();
        }

        void MenuLine(float x,float y,float dx,float dy,float w,Color c)
        {
            float length=Mathf.Sqrt(dx*dx+dy*dy);
            Box(x+(dx-length)/2,y+(dy-w)/2,length,w,c,-Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
        }

        void Emblem(float x,float y,float size,Color c)
        {
            Gem(x,y,size*.77f,c);
            Gem(x,y,size*.64f,coal);
            for(int dir=-1;dir<=1;dir+=2)
            {
                MenuLine(x-dir*.32f*size,y-.34f*size,dir*size*.65f,size*.7f,size*.08f,c);
                MenuLine(x+dir*.1f*size,y+size*.28f,dir*size*.18f,-size*.18f,size*.056f,c);
            }
            Gem(x,y-size*.52f,size*.14f,c);
        }

        void MenuArrow(float x,float y,int dir,Color c)
        {
            MenuLine(x-dir*4,y-8,dir*8,8,2.4f,c);
            MenuLine(x-dir*4,y+8,dir*8,-8,2.4f,c);
        }

        void TopNav(StrategyMenu m)
        {
            Box(0,0,1600,76,Hex(0x0e0d10));
            Box(0,74,1600,2,Hex(0x664629));
            Emblem(68,37,40,gold);
            Label(108,37,308,"PROJECT  DUEL",26,paper,TextAnchor.MiddleLeft,true,true,true);
            for(int i=0;i<3;i++)
            {
                var r=StrategyMenu.Tab(i);
                bool active=i==(int)m.Current;
                if(active || r.Contains(pointer))Box(r.x,r.y,r.width,r.height,active?Hex(0x35271e):Hex(0x211b19));
                if(active)
                {
                    Box(r.x,73,r.width,3,gold);
                    Gem(r.center.x,74,10,gold);
                }
                Label(r.x,r.center.y,r.width,modeTitle[i],23,active?gold:pale,bold:active);
                if(i<2)Box(r.xMax,25,1,23,brass);
            }
            Label(469,38,54,"Q",17,brass,bold:true,serif:true);
            Label(1077,38,54,"E",17,brass,bold:true,serif:true);
            var s=StrategyMenu.Settings;
            var color=s.Contains(pointer)?gold:pale;
            Border(s.x+18,24,44,27,color,1.5f);
            Label(s.x+18,37,44,"F1",16,color,bold:true);
            Label(s.x+74,37,106,"键位设置",20,color);
        }

        void CharacterArt(StrategyMenu m,Stage stage,int i,float time)
        {
            int side=i==0?1:-1;
            float x=i==0?325:1275;
            var tone=SeatInk(i);
            var idle=stage.SelectionPose(m.Roles[i],i,out bool flip);
            var tex=idle.texture;
            bool active=m.Seat==i && !m.Ready;
            bool locked=m.Locked[i];
            Box(x-480,-115,960,910,new Color(tone.r,tone.g,tone.b,active?.48f:.31f),0,halo);
            Box(x-255,38,510,510,new Color(tone.r,tone.g,tone.b,active?.58f:.38f),side*time*1.8f,selectionSeal);
            Box(x-240,415,480,101,Hex(0x07030a,.94f),0,halo);
            Box(x-230,432,460,63,new Color(tone.r,tone.g,tone.b,.5f),0,halo);
            for(int n=0;n<24;n++)
            {
                float rise=Mathf.Repeat(time*(.08f+.01f*(n%5))+n*.618f,1);
                float px=x+side*(Mathf.Repeat(n*139.3f,498)-249+13*Mathf.Sin(rise*4+n));
                float py=469-rise*360;
                float size=1.7f+(n%4)*.62f;
                Gem(px,py,size,new Color(tone.r,tone.g,tone.b,Mathf.Sin(rise*Mathf.PI)*.85f));
            }
            float h=Mathf.Min(375,490f*tex.height/tex.width);
            float w=h*tex.width/tex.height;
            float cy=467-h+Mathf.Sin(time*2+i)*1.4f;
            // Centre the body on its combat pivot, leaving room for a long blade and its shadow.
            float pivot=idle.pivot.x/tex.width;
            float margin=305-w*.5f;
            float cx=x+Mathf.Clamp((flip?pivot-.5f:.5f-pivot)*w,-margin,margin);
            for(int j=0;j<3;j++)
            {
                var image=Widget<UnityEngine.UI.RawImage>(cx-w*.5f+(j==0?-side*11:j==1?side*2:0),cy+(j==0?5:0),w,h,
                    j==2?Color.white:j==0?Hex(0x0b0207,.64f):new Color(tone.r,tone.g,tone.b,.85f),0);
                image.texture=tex;
                image.uvRect=flip?new Rect(1,0,-1,1):new Rect(0,0,1,1);
            }

            float edge=i==0?49:1446;
            Label(edge,129,105,(i+1)+"P",56,tone,bold:true,serif:true,italic:true);
            Box(edge,165,105,2,tone);
            var bot=StrategyMenu.Controller(i);
            float center=bot.center.x;
            var face=SelectionPortrait(m,i);
            Box(center-48,173,96,96,Color.white,0,face);
            if(m.Bots[i]==Strategies.Dragon)Label(center-33,218,66,"龙",42,paper,bold:true);
            Gem(center,265,10,tone);
            bool cycle=m.CanSwitch(i);
            var color=cycle && bot.Contains(pointer)?paper:tone;
            if(cycle)
            {
                MenuArrow(bot.x+8,bot.center.y,-1,color);
                MenuArrow(bot.xMax-8,bot.center.y,1,color);
            }
            string who=m.Operator(i);
            Box(bot.x+16,bot.y+2,bot.width-32,bot.height-4,Hex(0x0f0a12,.89f),0,halo);
            Label(bot.x+18,bot.center.y,bot.width-36,who,Fit(who,21,bot.width-38),paper,bold:true);
            if(m.Fixed(i))
            {
                bool advanced=m.Advanced(i);
                bool boss=!advanced && m.Bots[i].Portrait!=null && m.Bots[i]!=Strategies.Dragon;
                Label(bot.x,bot.yMax+10,bot.width,boss?"B O S S":advanced?"高级陪练":"专属角色",16,tone,bold:true,serif:boss);
            }

            float left=i==0?48:1036;
            var stamp=StrategyMenu.Stamp(i);
            Box(left,539,516,2,tone);
            Gem(left+(i==0?0:516),540,7,tone);
            var name=Roster.Get(m.Roles[i]).Name;
            Label(i==0?left+2:1216,501,334,name,Fit(name,40,330),paper,
                i==0?TextAnchor.MiddleLeft:TextAnchor.MiddleRight,true);
            bool hover=stamp.Contains(pointer);
            Box(stamp.x,stamp.y,stamp.width,stamp.height,locked?tone:active || hover?new Color(tone.r,tone.g,tone.b,.21f):Hex(0x151217,.9f));
            Border(stamp.x,stamp.y,stamp.width,stamp.height,locked || active || hover?tone:Hex(0x695649),1.5f);
            if(active || locked)Gem(stamp.x+25,stamp.center.y,10,locked?coal:tone);
            string state=locked?(hover?"取消锁定":"已锁定"):hover?"锁定角色":active?"选择中":"待选择";
            Label(stamp.x+10,stamp.center.y,stamp.width-12,state,20,locked?coal:active || hover?tone:pale,bold:true);
        }

        void CenterRoster(StrategyMenu m)
        {
            // A brass medallion between the two full-body fighter renders.
            Box(532,74,536,454,Hex(0x09060b,.89f),0,halo);
            for(int d=-1;d<=1;d+=2)
            {
                float x=800+d*126;
                MenuLine(x,192,d*93,0,1.5f,brass);
                Gem(x,192,8,gold);
                Gem(x+d*94,192,4,brass);
                MenuLine(800+d*94,306,d*79,0,1,brass);
                Gem(800+d*90,306,6,gold);
            }
            Gem(800,192,122,brass);Gem(800,192,119,Hex(0x160f10));
            Gem(800,192,108,Hex(0x79512c));Gem(800,192,106,Hex(0x211519));
            Box(667,100,266,185,Hex(0xcf6320,.38f),0,halo);
            Label(699,184,196,"VS",87,paper,bold:true,serif:true,italic:true);
            Label(655,306,290,"选 择 角 色",26,gold,bold:true);
            for(int j=0;j<m.Count;j++)
            {
                var r=StrategyMenu.Portrait(j,m.Count);
                var role=m.Tile(j);
                bool a=m.Roles[0]==role,b=m.Roles[1]==role;
                var glow=a?p1Ink:b?p2Ink:brass;
                if(!m.Ready && r.Contains(pointer))glow=paper;
                Box(r.x,r.y,r.width,r.height,Hex(0x140e11));
                if(!fighterPortraits.TryGetValue(role,out var portrait))
                    fighterPortraits[role]=portrait=MenuIcon("Portraits/"+role);
                if(portrait)Box(r.x+6,r.y+6,96,96,a||b||r.Contains(pointer)?Color.white:Hex(0xa89a94),0,portrait);
                else Label(r.x+4,r.center.y,100,System.Globalization.StringInfo.GetNextTextElement(Roster.Get(role).Name),38,paper,bold:true);
                Border(r.x,r.y,r.width,r.height,glow,a||b?3:1.5f);
                if(a&&b)
                {
                    Box(r.center.x,r.y,54,3,p2Ink);
                    Box(r.center.x,r.yMax-3,54,3,p2Ink);
                    Box(r.xMax-3,r.y,3,108,p2Ink);
                }
                for(int n=0;n<2;n++)
                {
                    if(m.Roles[n]!=role)continue;
                    float bx=n==0?r.x:r.xMax-43;
                    Box(bx,r.y-12,43,24,SeatInk(n));
                    Label(bx,r.y,43,(n+1)+"P",18,coal,bold:true);
                }
            }
            bool change=!m.Ready && !m.Fixed(m.Seat);
            for(int dir=-1;dir<=1;dir+=2)
            {
                var arrow=StrategyMenu.Arrow(dir);
                MenuArrow(arrow.center.x,404,dir,!change?brass:arrow.Contains(pointer)?paper:gold);
            }
            string message=m.Ready?"双方已就绪":m.Fixed(m.Seat)?"专属角色已指定，切换操控可换人":m.CanSwitch(m.Seat)?"← → 选人    ↑ ↓ 换电脑    Tab 换席":"← → 选人      Tab 切换席位";
            Label(590,503,420,message,Fit(message,19,416),m.Ready?gold:pale,bold:m.Ready);
        }
        float KeyWidth(string token)=>Mathf.Max(34,TextUnits(Layout.Hint(token))*17+16);

        void Dossier(StrategyMenu m,int seat)
        {
            var guide=SelectionGuide.For(m.Roles[seat]);
            float x=48+seat*784;
            var tone=SeatInk(seat);
            for(int n=0;n<2;n++)
            {
                float a=x+n*352;
                var icon=MenuIcon("buff_"+guide.Icons[n]);
                if(icon)Box(a,561,40,40,Color.white,0,icon);
                string label=guide.Traits[n*2],desc=Layout.Hint(guide.Traits[n*2+1]);
                float title=label.Length*20+13;
                Label(a+51,581,title,label,20,tone,TextAnchor.MiddleLeft,true);
                Label(a+51+title,581,295-title,desc,Fit(desc,18,294-title),paper,TextAnchor.MiddleLeft);
            }

            var more=StrategyMenu.More(seat);
            string titleText=m.Roles[seat]==Role.Verg && m.Page[seat]==2?"绽放招式":m.Page[seat]==0?"常用连招":"更多招式";
            Label(x,626,140,titleText,21,gold,TextAnchor.MiddleLeft,true);
            Box(x+105,626,441,1.6f,Hex(0x564032));
            if(guide.Pages>1)
            {
                var tint=more.Contains(pointer)?paper:gold;
                MenuArrow(more.x+31,626,-1,tint);MenuArrow(more.xMax-9,626,1,tint);
                Label(more.x+11,626,150,(m.Page[seat]+1)+"  /  "+guide.Pages,19,tint,bold:true,serif:true);
            }
            for(int j=0;j<4;j++)
            {
                int index=m.Page[seat]*4+j;
                if(index>=guide.Rows.Count)break;
                var row=guide.Rows[index];
                float y=660+j*36;
                if(j%2==0)Box(x-6,y-16,710,33,Hex(0xe6c6a2,.045f));
                Label(x+7,y,176,row.Name,Fit(row.Name,20,168),paper,TextAnchor.MiddleLeft,true);
                float note=Mathf.Clamp(19*TextUnits(row.Note)+10,138,290);
                // Keep direction+button chords wider than single-key follow-ups.
                float wanted=0;
                foreach(var t in row.Steps)wanted+=KeyWidth(t);
                int arrows=row.Steps.Length-1;
                float gap=Mathf.Clamp((496-note-wanted)/Mathf.Max(1,arrows),15,23);
                float ratio=Mathf.Min(1,(496-note-arrows*gap)/wanted);
                float xx=x+193;
                foreach(string token in row.Steps)
                {
                    string keys=Layout.Hint(token);
                    float w=KeyWidth(token)*ratio;
                    if(xx>x+194)MenuArrow(xx-gap*.5f,y,1,brass);
                    Box(xx,y-13,w,27,Hex(0x302624));
                    Border(xx,y-13,w,27,Hex(0x846344),1.6f);
                    Label(xx,y,w,keys,Fit(keys,17,w-5),gold,bold:true);
                    xx+=w+gap;
                }
                Label(x+696-note,y,note,row.Note,Fit(row.Note,18,note-1),pale,TextAnchor.MiddleRight);
            }
        }

        void PaintStrategies(StrategyMenu m,Stage stage)
        {
            if(!halo){halo=Glow(false);selectionSeal=Glow(true);}
            float time=Time.unscaledTime;
            Box(0,0,1600,900,Hex(0x0e0c10));
            var hall=Widget<UnityEngine.UI.RawImage>(0,74,1600,470,Hex(0xaaa3ad),0);
            hall.texture=MenuIcon(StrategyMenu.Background(m.ArenaId));
            hall.uvRect=new Rect(0,.236f,1,.49f);
            Box(0,75,1600,470,Hex(0x0b090f,.49f));
            Box(0,74,1600,204,Hex(0x09060c,.89f),0,fade);
            Box(0,358,1600,188,Hex(0x08060b,.98f),180,fade);
            for(int i=0;i<2;i++)CharacterArt(m,stage,i,time);
            CenterRoster(m);
            TopNav(m);

            Box(0,541,1600,251,Hex(0x141216));
            Box(0,541,1600,1.6f,Hex(0x714e34));
            Box(800,562,1.6f,210,Hex(0x624836));
            Gem(800,626,7,brass);
            Dossier(m,0); Dossier(m,1);
            Box(0,793,1600,2,Hex(0x5c412c));
            var arena=StrategyMenu.Arena;
            var face=arena.Contains(pointer)?paper:gold;
            Border(arena.x,arena.y+12,46,29,face);
            Label(arena.x,arena.center.y,46,"F7",17,face,bold:true);
            Label(arena.x+63,arena.center.y,168,"场地  /  "+StrategyMenu.ArenaName(m.ArenaId),20,paper,TextAnchor.MiddleLeft);
            MenuArrow(arena.xMax-12,arena.center.y,1,face);
            var start=StrategyMenu.Start;
            var tone=m.Ready?gold:SeatInk(m.Seat);
            var ink=start.Contains(pointer)?paper:tone;
            Box(start.x,start.y,start.width,start.height,ink);
            Border(start.x+4,start.y+4,start.width-8,start.height-8,Hex(0x583421),1.6f);
            for(int d=-1;d<=1;d+=2)
            {
                Gem(start.center.x+d*178,start.center.y,14,coal);
                Gem(start.center.x+d*178,start.center.y,7,ink);
                MenuLine(start.center.x+d*207,start.center.y,d*119,0,1.5f,brass);
                Gem(start.center.x+d*205,start.center.y,5,gold);
            }
            string action=!m.Ready?"锁定 "+(m.Seat+1)+"P 角色":
                m.Current==StrategyMenu.Mode.Training?"开始训练":m.Current==StrategyMenu.Mode.Watch?"开始观战":"开始对战";
            Label(start.x+42,844,212,action,28,Hex(0x250f0b),bold:true);
            Border(873,830,74,29,Hex(0x452719),1.6f);
            Label(873,844,74,"Enter",17,coal,bold:true);
            var back=StrategyMenu.Back;
            var tint=back.Contains(pointer)?paper:pale;
            Border(back.x+23,830,49,29,tint,1.5f);
            Label(back.x+23,844,49,"Esc",17,tint,bold:true);
            Label(back.x+86,844,106,m.Locked[0] || m.Locked[1]?"取消锁定":m.Home?"退出游戏":"返回对局",20,tint);
            if(m.AskExit)
            {
                Box(0,0,1600,900,Hex(0x050407,.84f));
                Box(505,315,590,268,coal);
                Border(505,315,590,268,brass,2);
                Label(520,396,560,"退出游戏？",34,paper,bold:true);
                for(int j=0;j<2;j++)
                {
                    var rect=j==0?StrategyMenu.Stay:StrategyMenu.Quit;
                    bool lit=m.ExitFocused==(j==1);
                    Box(rect.x,rect.y,rect.width,rect.height,lit?gold:Hex(0x282126));
                    Border(rect.x,rect.y,rect.width,rect.height,gold,1);
                    Label(rect.x,rect.center.y,rect.width,j==0?"返回选角":"退出游戏",22,lit?coal:gold,bold:true);
                }
            }
        }

        internal int CupRound,CupCount;

        void WatchLegend(StrategyPlan plan,bool replay)
        {
            Box(0,818,1600,82,Hex(0x0d0c10,.95f));
            Box(0,818,1600,2,brass);
            for(int side=0;side<2;side++)
            {
                float x=side==0?24:966;
                var accent=side==0?gold:red;
                var buttons=side==0?flash1.Keys:flash2.Keys;
                string label=side==0?"P1   "+plan.Left.Name:"P2   "+plan.Right.Name;
                label=CompactName(label,149);
                Label(x,859,154,label,Fit(label,21,149),accent,TextAnchor.MiddleLeft,true);
                for(int i=0;i<(int)DuelAction.Dummy;i++)
                {
                    var key=(Key)(1<<i);
                    bool down=(buttons&key)!=0;
                    var name=Button((DuelAction)i);
                    float pos=x+155+41*i;
                    Box(pos,841,38,36,down?accent:Hex(0x211e23));
                    Border(pos,841,38,36,down?accent:brass);
                    Label(pos,859,38,name,Fit(name,18,36),down?coal:ivory,bold:true);
                }
            }
            if(CupCount>0)
            {
                Label(644,843,312,"← 上一场      R 重播      下一场 →",18,gold);
                Label(644,874,312,"空格 暂停 / 继续       Esc 返回游戏",17,pale);
                return;
            }
            string hint=Button(DuelAction.Restart)+" 重开    "+Button(DuelAction.Replay)+(replay?" 返回":" 回看")+"    Esc 暂停";
            Label(644,859,312,hint,Fit(hint,19,306),pale);
        }
    }
}
