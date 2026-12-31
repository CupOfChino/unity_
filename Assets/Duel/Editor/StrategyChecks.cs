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
        bool Press(KeyCode key)=>menu.Handle(key,Vector2.zero,false);
        bool Click(Rect rect)=>menu.Handle(KeyCode.None,rect.center,true);
        void Open(bool home=false)=>menu.Open(home,Role.Val,Role.Verg,false,true);
        bool Go()
        {
            Check(!Press(KeyCode.Return) && menu.Visible && !menu.Ready,"first lock only");
            Check(!Press(KeyCode.Return) && menu.Visible && menu.Ready,"second lock only");
            return Press(KeyCode.Return) && !menu.Visible;
        }
        // A checkout without the judge's archive must still offer one Boss per role.
        var defenders=new System.Collections.Generic.HashSet<Role>();
        foreach(var boss in Strategies.Bosses)
        {
            menu=new StrategyMenu();
            Open(true);
            Press(KeyCode.Tab);
            for(int n=0;n<StrategyMenu.Operators.Count && menu.Bots[1]!=boss;n++)
                Press(KeyCode.DownArrow);
            Check(menu.Bots[1]==boss && menu.Fixed(1) && !menu.Advanced(1) &&
                menu.Roles[1]==boss.FixedRole && defenders.Add(menu.Roles[1]),"select a unique P2 Boss");
            Check(Go() && menu.Active!=null && !menu.Active.Spectating && menu.Active.Right==boss,
                "start a human challenge");
        }
        Check(defenders.SetEquals(new[]{Role.Val,Role.Verg,Role.Rien}),"bundled Boss roster");
        menu=new StrategyMenu();
        Check(!StrategyMenu.Entry.Overlaps(BindingMenu.Entry),"pause entries");
        Open(true);
        Check(menu.Current==StrategyMenu.Mode.Duel && menu.Seat==0 && menu.Count==3,"home seats");
        for(int step=0;step<3;step++)Press(KeyCode.RightArrow);
        Check(menu.Roles[0]==Role.Ninja && menu.Tile(2)==Role.Ninja,"blade ninja selection");
        Press(KeyCode.PageDown);
        Check(menu.Page[0]==1 && SelectionGuide.For(Role.Ninja).Pages==4,"blade ninja moves");
        Check(SelectionGuide.For(Role.Ninja).Rows.Exists(row=>row.Name=="岚刀 · 重劈"),"storm branch in move list");
        Open(true);
        Click(StrategyMenu.Portrait(2,3));
        Check(menu.Roles[0]==Role.Rien && !menu.Locked[0],"portrait is a preview");
        Click(StrategyMenu.Start);
        Check(menu.Locked[0] && menu.Seat==1 && menu.Active==null,"mouse lock advances seat");
        Click(StrategyMenu.Portrait(2,3));
        Click(StrategyMenu.Start);
        Check(menu.Ready && menu.Visible && menu.Roles[1]==Role.Rien,"mirror preview");
        Press(KeyCode.Escape);
        Check(!menu.Ready && menu.Locked[0] && menu.Seat==1,"unlock last");
        Click(StrategyMenu.Stamp(0));
        Press(KeyCode.Escape);
        Check(menu.AskExit && menu.Visible,"home exit needs confirmation");
        Press(KeyCode.Escape);
        Check(!menu.AskExit && Go() && menu.Active==null,"ordinary start");
        Open(true);
        Press(KeyCode.Escape);
        Press(KeyCode.Return);
        Check(!menu.ExitRequested && !menu.AskExit,"exit defaults to staying");
        Press(KeyCode.Escape);
        Press(KeyCode.RightArrow);
        Press(KeyCode.Return);
        Check(menu.ExitRequested,"intentional keyboard exit");
        Open();
        Press(KeyCode.E);
        Press(KeyCode.F7);
        Check(menu.ArenaId==2 && menu.Platforms,"rooftop");
        Press(KeyCode.F7);
        Check(menu.ArenaId==3 && menu.Platforms,"foundry");
        Press(KeyCode.F7);
        Check(menu.Current==StrategyMenu.Mode.Training && menu.CanSwitch(1) && menu.Dummy(1) && !menu.Platforms,"training and arena");
        Press(KeyCode.Tab);
        foreach(var trainer in Strategies.Advanced)
        {
            Press(KeyCode.DownArrow);
            Check(menu.Advanced(1) && menu.Bots[1]==trainer && menu.Roles[1]==trainer.FixedRole,"advanced selection");
            var drill=Match.New(Role.Val,trainer.FixedRole.Value,true);
            var pilot=trainer.Create();
            var history=new StrategyViews();
            bool acted=false;
            for(int tick=0;tick<180 && !acted;tick++)
            {
                history.Read(drill,out _,out var view);
                var key=pilot.Next(view);
                acted=key!=Key.None;
                Fight.Step(ref drill,Key.Right,key);
            }
            Check(acted,"trainer ignored training mode "+trainer.FixedRole);
            Round(new StrategyPlan(Strategies.Computer,Role.Val,trainer,Role.Val));
        }
        Press(KeyCode.DownArrow);
        Check(menu.Dummy(1) && !menu.Fixed(1),"return to training dummy");
        Press(KeyCode.LeftArrow);
        Press(KeyCode.PageDown);
        Check(menu.Page[1]==1 && menu.Page[0]==0,"independent guide pages");
        Click(StrategyMenu.More(1));
        Check(menu.Page[1]==2,"bloom guide");
        Press(KeyCode.PageDown);
        Check(menu.Page[1]==0,"cycle back to basics");
        Press(KeyCode.PageUp);
        Press(KeyCode.RightArrow);
        Check(menu.Roles[1]==Role.Rien && menu.Page[1]==0 && Go(),"training roster");
        foreach(var boss in Strategies.Bosses)
            Round(new StrategyPlan(boss,Role.Val,Strategies.Computer,Role.Verg),true);

        Open();
        Click(StrategyMenu.Tab(2));
        Check(menu.Current==StrategyMenu.Mode.Watch && menu.CanSwitch(0),"watch mode");
        Press(KeyCode.UpArrow);
        Check(menu.Fixed(0) && menu.Bots[0]==Strategies.Dragon,"dedicated pilot");
        Press(KeyCode.RightArrow);
        Check(menu.Roles[0]==Role.Val,"fixed pilot cannot pick another fighter");
        Press(KeyCode.Tab);
        Press(KeyCode.UpArrow);
        Check(Go() && menu.Active.Spectating && menu.Active.First==menu.Active.Second,"dedicated mirror");
        Round(menu.Active,true);
        var active=menu.Active;
        Open();
        Click(StrategyMenu.Tab(0));
        Check(!Press(KeyCode.Escape) && menu.Active==active && !menu.Visible,"discard draft");
        Open();
        Press(KeyCode.DownArrow);
        Check(!menu.Fixed(0) && menu.Bots[0]==Strategies.Computer,"swap pilot");
        Check(Go(),"watch");
        Round(menu.Active,true);
        Open();
        Click(StrategyMenu.Tab(0));
        for(int i=0;i<Strategies.All.Count && menu.Bots[1]!=Strategies.Practice;i++)
            menu.Handle(KeyCode.None,StrategyMenu.Controller(1).center+Vector2.right,true);
        Check(Go() && !menu.Active.Spectating && menu.Active.Right==Strategies.Practice,"practice challenge");
        foreach(var role in new[]{Role.Val,Role.Verg,Role.Rien})
            Check(SelectionGuide.For(role).Rows.Count>=4,"fighter guide "+role);

        Round(new StrategyPlan(Strategies.Computer,Role.Ninja,Strategies.Computer,Role.Ninja),true);
        Round(new StrategyPlan(Strategies.Computer,Role.Val,Strategies.Computer,Role.Ninja));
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
