using System;
using Duel.Core;
using Duel.View;
using UnityEngine;
using Motion = Duel.Core.Motion;

public static class StrategyChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("Strategy check failed: "+reason);
    }

    static void Round(StrategyPlan plan,bool platforms=false)
    {
        var m=Match.New(plan.First,plan.Second);
        m.Platforms=platforms;
        var replay=m;
        var left=plan.Left.Create();
        var right=plan.Right.Create();
        var restart=plan.Left.Create();
        var again=plan.Right.Create();
        Check(!ReferenceEquals(left,right) && !ReferenceEquals(left,restart) && !ReferenceEquals(right,again),
            "independent strategy instances");
        for(int tick=0;!m.Over && tick<15000;tick++)
        {
            var a=new StrategyFrame(m,true);
            var b=new StrategyFrame(m,false);
            var one=left.Next(a);
            var two=right.Next(b);
            Check(one==restart.Next(a) && two==again.Next(b),"deterministic input");
            Fight.Step(ref m,one,two);
            var tape=new DuelInput(one,two);
            Fight.Step(ref replay,tape.One,tape.Two);
        }
        Check(m.Over && m.Equals(replay),"round and tape");
    }

    static void PracticeRound(Role role)
    {
        var m=Match.New(role,role);
        var partner=Strategies.Practice.Create();
        int longest=0, firstAttack=-1;
        bool guarded=false;
        for(int tick=0;tick<720 && !m.Over;tick++)
        {
            var key=partner.Next(new StrategyFrame(m,false));
            if(firstAttack<0 && (key&Key.Attacks)!=0)
            {
                firstAttack=tick;
                Check(key==Key.K && m.P2.Mode==Motion.Idle && m.P2.Age>=16,"pause before practice opener");
            }
            Fight.Step(ref m,Key.None,key);
            longest=Math.Max(longest,m.P2.Combo);
            guarded|=m.P2.Mode==Motion.Guard;
            Check(!m.P2.IsSuper && m.P2.Mode!=Motion.Dash && m.P2.Mode!=Motion.Evade,"basic practice inputs");
        }
        Check(firstAttack>=0 && longest==2 && guarded,"practice two-hit limit and guard");
    }

    public static string Run()
    {
        var menu=new StrategyMenu();
        var pointer=Vector2.zero;
        bool Press(KeyCode key) => menu.Handle(key,pointer,false);
        bool Click(int i,bool left=false)
        {
            var rect=StrategyMenu.Area(i);
            pointer=rect.center+new Vector2((left?-.25f:.25f)*rect.width,0);
            return menu.Handle(KeyCode.None,pointer,true);
        }

        Check(!StrategyMenu.Entry.Overlaps(BindingMenu.Entry),"pause entries");
        menu.Open(pointer);
        Check(!menu.Enabled(StrategyMenu.FirstRole) && menu.Enabled(StrategyMenu.SecondRole),"locked role");
        Press(KeyCode.DownArrow);
        Check(menu.Focus==StrategyMenu.Mode,"keyboard navigation");
        Press(KeyCode.RightArrow);
        Check(!menu.Draft.Spectating && menu.Draft.Right==Strategies.Dragon && !menu.Enabled(StrategyMenu.FirstBot),"challenge");
        Press(KeyCode.DownArrow);
        Check(menu.Focus==StrategyMenu.FirstRole,"skip disabled actions");
        Click(StrategyMenu.FirstRole);
        Check(menu.Draft.First==Roster.Next(Role.Verg),"select human fighter");
        Click(StrategyMenu.SecondRole);
        Check(menu.Draft.Second==Role.Val,"cannot change dedicated role");
        for(int i=0;i<Strategies.All.Count && menu.Draft.Right!=Strategies.Practice;i++)
            Click(StrategyMenu.SecondBot,true);
        Check(menu.Draft.Right==Strategies.Practice && menu.Enabled(StrategyMenu.SecondRole),"practice choice");
        var chosen=Roster.Next(menu.Draft.Second);
        Click(StrategyMenu.SecondRole);
        Check(menu.Draft.Second==chosen,"select practice fighter");
        Check(Click(StrategyMenu.Start) && !menu.Visible && menu.Active.Left==null &&
            menu.Active.Right==Strategies.Practice,"start practice challenge");
        var active=menu.Active;
        menu.Open(pointer);
        Click(StrategyMenu.Mode,true);
        Click(StrategyMenu.FirstBot);
        Check(menu.Draft.Left!=Strategies.Dragon,"select left bot");
        Click(StrategyMenu.SecondBot,true);
        Check(menu.Draft.Right==Strategies.Dragon && menu.Draft.Second==Role.Val,"select right bot");
        Check(!Press(KeyCode.Escape) && menu.Active==active && !menu.Visible,"discard draft");
        menu.Open(pointer);
        Click(StrategyMenu.Mode,true);
        Check(Click(StrategyMenu.Start) && menu.Active.Spectating,"start spectator");
        menu.Open(pointer);
        Check(Click(StrategyMenu.Ordinary) && menu.Active==null,"return to single player");

        // Cycle through the actual menu. Portraits follow the operator even
        // in a same-character match, with independent instances on restart.
        void Select(int seat,Strategy target)
        {
            for(int i=0;i<Strategies.All.Count;i++)
            {
                if((seat==StrategyMenu.FirstBot?menu.Draft.Left:menu.Draft.Right)==target) return;
                Click(seat);
            }
            throw new InvalidOperationException("Unreachable strategy: "+target.Name);
        }
        menu.Open(pointer);
        Check(menu.Draft.Left.Portrait==null && menu.Draft.Right.Portrait==null,"default portraits");
        Select(StrategyMenu.FirstBot,Strategies.DotVal);
        Select(StrategyMenu.SecondBot,Strategies.CatVal);
        Check(!menu.Enabled(StrategyMenu.FirstRole) && !menu.Enabled(StrategyMenu.SecondRole) &&
            menu.Draft.First==Role.Val && menu.Draft.Second==Role.Val &&
            menu.Draft.Left.Portrait=="Dot" && menu.Draft.Right.Portrait=="Cat" &&
            menu.Draft.Left.Create() is DotVal && menu.Draft.Right.Create() is CatVal,"Val mirror operators");
        Select(StrategyMenu.SecondBot,Strategies.CatVerg);
        Check(Click(StrategyMenu.Start) && menu.Active.Second==Role.Verg &&
            menu.Active.Right.Create() is CatVerg && menu.Active.Right.Portrait=="Cat","Cat changes fighter");
        Round(menu.Active,true);
        menu.Open(pointer);
        Select(StrategyMenu.FirstBot,Strategies.CatVal);
        Select(StrategyMenu.SecondBot,Strategies.DotVerg);
        Check(Click(StrategyMenu.Start) && menu.Active.First==Role.Val && menu.Active.Second==Role.Verg &&
            menu.Active.Right.Create() is DotVerg && menu.Active.Left.Portrait=="Cat" &&
            menu.Active.Right.Portrait=="Dot","swap operators");
        Round(menu.Active,true);

        var m=Match.New();
        m.Intro=12; m.IntroSide=1;
        var first=new StrategyFrame(m,true);
        var second=new StrategyFrame(m,false);
        Check(first.Self.Role==Role.Val && second.Self.Role==Role.Verg && second.Opponent.X==first.Self.X &&
            first.IntroSide==1 && second.IntroSide==-1,"world coordinates and relative intro");
        var mirror=new StrategyPlan(Strategies.Dragon,Role.Verg,Strategies.Dragon,Role.Verg);
        Check(mirror.First==Role.Val && mirror.Second==Role.Val,"dedicated fighters");
        Round(StrategyPlan.Watch());
        Round(StrategyPlan.Watch(),true);
        Round(new StrategyPlan(Strategies.Computer,Role.Verg,Strategies.Dragon,Role.Val));
        Round(mirror);
        PracticeRound(Role.Val);
        PracticeRound(Role.Verg);
        Round(new StrategyPlan(Strategies.Practice,Role.Val,Strategies.Practice,Role.Verg));
        Round(new StrategyPlan(Strategies.Practice,Role.Verg,Strategies.Practice,Role.Val));
        return "selector, challenge, two-hit practice, cancel, relative views, Dot and Cat portraits, both seats, mirrors, restart and replay";
    }
}
