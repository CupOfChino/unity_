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

    static void Sight()
    {
        Check(StrategyViews.DelayFrames==12 && Fight.Rate==60,"200 ms opponent delay");
        var views=new StrategyViews();
        // Force distinct snapshots on both seats through multiple ring wraps.
        // Simulate a restart with swapped roles and no stale data from round one.
        for(int game=0;game<2;game++)
        {
            var states=new Match[55];
            for(int t=0;t<states.Length;t++)
            {
                var m=Match.New(game!=0);
                m.Frame=t;
                m.Remaining-=t/2;
                m.Stop=t%4;
                m.Intro=t>=6&&t<19 ? 19-t : 0;
                m.IntroSide=1;
                m.Platforms=game==0;
                m.P1.X+=t*9; m.P2.X-=t*6;
                m.P1.Hp-=2*t; m.P2.Hp-=3*t;
                m.P1.Previous=(Key)(t%16); m.P2.Previous=(Key)(t%32);
                m.P1.Confirm=t==17; m.P2.Confirm=t==18;
                m.P1.EnergyUnits=t*157; m.P2.EnergyUnits=t*201;
                states[t]=m;
                views.Read(m,out var a,out var b);
                var past=states[Math.Max(0,t-12)];
                Check(a.OpponentFrame==past.Frame && b.OpponentFrame==past.Frame &&
                    a.Opponent.Equals(past.P2) && b.Opponent.Equals(past.P1),"both opponents exactly 12 frames old");
                Check(a.Self.Equals(m.P1) && b.Self.Equals(m.P2) &&
                    a.Frame==t && b.Frame==t && a.Remaining==m.Remaining && b.Stop==m.Stop &&
                    a.Intro==m.Intro && a.IntroSide==-b.IntroSide && a.Platforms==m.Platforms,"instant self and clock");
            }
        }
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
        var views=new StrategyViews();
        Check(!ReferenceEquals(left,right) && !ReferenceEquals(left,restart) && !ReferenceEquals(right,again),
            "independent strategy instances");
        for(int tick=0;!m.Over && tick<15000;tick++)
        {
            views.Read(m,out var a,out var b);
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
        var views=new StrategyViews();
        int longest=0, firstAttack=-1;
        bool guarded=false;
        for(int tick=0;tick<720 && !m.Over;tick++)
        {
            views.Read(m,out _,out var right);
            var key=partner.Next(right);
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
        Sight();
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

        // Retired entries are presentation-only. The game menu keeps its local sparring options.
        menu.Open(pointer);
        Check(menu.Draft.Left.Portrait==null && menu.Draft.Right.Portrait==null,"default portraits");
        Click(StrategyMenu.SecondBot,true);
        Check(!menu.Enabled(StrategyMenu.FirstRole) && !menu.Enabled(StrategyMenu.SecondRole) &&
            menu.Draft.First==Role.Val && menu.Draft.Second==Role.Val,"mirror in selector");
        Check(Click(StrategyMenu.Start) && menu.Active.Spectating,"start mirror");
        Round(menu.Active,true);
        menu.Open(pointer);
        Click(StrategyMenu.FirstBot);
        Check(menu.Enabled(StrategyMenu.FirstRole) && menu.Draft.Left==Strategies.Computer,"swap operators");
        Check(Click(StrategyMenu.Start),"start swapped seats");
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
        return "12-frame opponent delay, current self, selector, challenge, two-hit practice, cancel, relative views, both seats, mirrors, restart and replay";
    }
}
