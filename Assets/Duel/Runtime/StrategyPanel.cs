using Duel.Core;
using UnityEngine;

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

        void PaintStrategies(StrategyMenu menu)
        {
            var plan=menu.Draft;
            Box(0,0,1600,900,Hex(0x050408,.78f));
            Box(280,116,1040,670,Hex(0x131116));
            Border(280,116,1040,670,brass,2);
            Box(340,156,5,40,gold);
            Label(363,175,280,"策略对战",37,ivory,TextAnchor.MiddleLeft,true);
            Label(606,175,654,"↑ ↓ 选择    ·    ← → 切换    ·    Enter 确认    ·    Esc 返回",19,pale,TextAnchor.MiddleRight);
            Rect tab=StrategyMenu.Area(StrategyMenu.Mode);
            for(int i=0;i<2;i++)
            {
                bool on=plan.Spectating==(i==0);
                float x=tab.x+i*tab.width/2;
                Box(x,tab.y,tab.width/2,tab.height,on?Hex(0x493323):Hex(0x211e23));
                if(on) Box(x,tab.yMax-3,tab.width/2,3,gold);
                Label(x,tab.center.y,tab.width/2,i==0?"双策略观战":"亲自挑战",24,on?gold:pale,bold:on);
            }
            Border(tab.x,tab.y,tab.width,tab.height,menu.Focus==StrategyMenu.Mode?gold:brass,2);
            Gem(800,469,34,brass); Gem(800,469,31,coal);
            Label(775,469,50,"VS",20,gold,bold:true,serif:true);
            for(int side=0;side<2;side++)
            {
                int control=side==0?StrategyMenu.FirstBot:StrategyMenu.SecondBot;
                float x=StrategyMenu.Area(control).x;
                var strategy=side==0?plan.Left:plan.Right;
                Gem(x+7,340,10,side==0?gold:red);
                Label(x+26,340,370,side==0?"P1   /   左方":"P2   /   右方",20,side==0?gold:red,TextAnchor.MiddleLeft,true);
                var face=Portrait(strategy,side==0);
                if(face!=null) Box(x+354,313,54,54,Color.white,0,face);
                Choice(menu,control,strategy?.Name ?? "玩家","操控");
                Choice(menu,control+1,Roster.Get(side==0?plan.First:plan.Second).Name,
                    strategy?.FixedRole!=null?"专属":"角色");
            }

            Box(340,592,920,1.5f,Hex(0x594432));
            string hint=plan.Spectating?"双方自动出招，底栏显示各自按键。":"你操控左方，移动或出招后开战。";
            if(!plan.Spectating && plan.Right==Strategies.Practice)
                hint="你在左方，移动或出招开战。陪练先出重击，最多连打两下。";
            Label(340,615,920,hint+"开始新局将清空本局回放。",18,pale);
            Label(340,643,920,$"脚本看到 {StrategyViews.DelayFrames} 帧前的对手（0.2 秒）    ·    自身状态和按键即时生效",18,gold);
            for(int i=StrategyMenu.Ordinary;i<=StrategyMenu.Start;i++)
            {
                if(!menu.Enabled(i)) continue;
                Rect r=StrategyMenu.Area(i);
                bool focused=i==menu.Focus, primary=i==StrategyMenu.Start;
                Box(r.x,r.y,r.width,r.height,focused?gold:primary?Hex(0x423021):Hex(0x211e23));
                Border(r.x,r.y,r.width,r.height,focused || primary?gold:brass,2);
                string title=i==StrategyMenu.Ordinary?"回到普通对战":i==StrategyMenu.Cancel?"取消":plan.Spectating?"开始观战":"开始挑战";
                Label(r.x,r.center.y,r.width,title,22,focused?coal:primary?gold:ivory,bold:true);
            }
        }

        void Choice(StrategyMenu menu,int i,string text,string label)
        {
            Rect r=StrategyMenu.Area(i);
            bool focused=i==menu.Focus, enabled=menu.Enabled(i);
            Box(r.x,r.y,r.width,r.height,focused?Hex(0x423021):enabled?Hex(0x252024):Hex(0x1d191d));
            if(focused) Border(r.x,r.y,r.width,r.height,gold,2);
            Label(r.x,r.y+21,r.width,label,16,enabled?gold:pale);
            Label(r.x+42,r.y+49,r.width-84,text,Fit(text,25,r.width-88),focused?gold:ivory,bold:true);
            if(!enabled) return;
            Label(r.x,r.center.y,56,"‹",36,gold,bold:true,serif:true);
            Label(r.xMax-56,r.center.y,56,"›",36,gold,bold:true,serif:true);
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
