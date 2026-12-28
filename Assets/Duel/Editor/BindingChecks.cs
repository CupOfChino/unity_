using System;
using Duel.Core;
using Duel.View;
using UnityEngine;

public static class BindingChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("Keyboard check failed: "+reason);
    }

    public static string Run()
    {
        var original=new DuelBindings();
        var defaults=new[]{KeyCode.A,KeyCode.D,KeyCode.J,KeyCode.K,KeyCode.L,KeyCode.U,KeyCode.I,
            KeyCode.Space,KeyCode.Tab,KeyCode.R,KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6};
        Check(DuelBindings.Count==defaults.Length,"operation count");
        for(int i=0;i<defaults.Length;i++)
        {
            var action=(DuelAction)i;
            Check(original[action]==defaults[i],"default "+action);
            var edited=original.With(action,KeyCode.X);
            Check(edited.Owner(KeyCode.X)==i && edited.Owner(defaults[i])<0,"replace "+action);
            Check(edited.Combat(k=>k==KeyCode.X)==(i<7?(Key)(1<<i):Key.None),"combat bit "+action);
            Check(DuelBindings.Parse(edited.Serialize())[action]==KeyCode.X,"reload "+action);
        }
        Check(!DuelBindings.Allowed(KeyCode.Escape) && !DuelBindings.Allowed(KeyCode.None)
            && !DuelBindings.Allowed(KeyCode.Mouse0) && !DuelBindings.Allowed(KeyCode.JoystickButton0),"reserved keys");
        string standard=original.Serialize();
        foreach(var bad in new[]{null,"","A,D,J",standard+",1","27"+standard.Substring(standard.IndexOf(',')),
            ((int)KeyCode.D)+standard.Substring(standard.IndexOf(','))})
            Check(DuelBindings.Parse(bad).Serialize()==standard,"invalid layout");

        var menu=new BindingMenu(original);
        Vector2 pointer=Vector2.zero;
        string saved=null;
        void Handle(KeyCode k,bool click=false) => menu.Handle(k,pointer,click,b=>saved=b.Serialize());
        void Click(int i)
        {
            pointer=BindingMenu.Area(i).center;
            Handle(KeyCode.None,true);
        }

        menu.Open(pointer);
        Handle(KeyCode.DownArrow); Handle(KeyCode.DownArrow); Handle(KeyCode.Return);
        Check(menu.Listening && menu.Editing==2,"arrow navigation");
        Handle(KeyCode.K);
        Check(menu.Conflict==3 && menu.KeyName(2)=="J","no implicit swap");
        Handle(KeyCode.Escape);
        Check(!menu.Listening && menu.Visible && !menu.Changed(2),"cancel conflict");
        Click(2); Handle(KeyCode.K); Click(20);
        Check(menu.KeyName(2)=="K" && menu.KeyName(3)=="J" && !menu.Changed(4),"swap");
        Check(menu.Active==original && saved==null,"no live preview in combat");
        Click(17);
        Check(!menu.Visible && menu.Active==original && saved==null,"discard");
        menu.Open(pointer);
        Click(7); Handle(KeyCode.Escape);
        Check(menu.Visible && !menu.Listening && !menu.Changed(7),"cancel recording");
        Click(2); Handle(KeyCode.K); Handle(KeyCode.RightArrow); Handle(KeyCode.Return);
        Click(5); Handle(KeyCode.Space); Click(20);
        Click(10); Handle(KeyCode.F2); Click(20);
        Click(6); Handle(KeyCode.LeftShift);
        Click(18);
        Check(!menu.Visible && saved!=null,"save");
        var loaded=DuelBindings.Parse(saved);
        Check(loaded.Serialize()==menu.Active.Serialize(),"persist all");
        Check(loaded[DuelAction.Training]==KeyCode.F1 && loaded[DuelAction.Debug]==KeyCode.F2,"utility swap");
        Check(loaded[DuelAction.Guard]==KeyCode.Space && loaded[DuelAction.Dummy]==KeyCode.U,"training swap");
        Check(loaded.Hint("J → J+K → K   SKILL   U")=="K → K+J → J   SKILL   空格","single pass hint");
        Check(loaded.Buttons(Key.J|Key.K)=="K + J" && loaded.Buttons(Key.Guard)=="空格","key labels");

        // Same logical taps, same recorded fight, regardless of the physical layout.
        var match=Match.New();
        match.P1.X=680; match.P2.X=900;
        var replay=match;
        for(int frame=0;frame<70;frame++)
        {
            var actual=loaded.Combat(k=>frame<10 && k==KeyCode.K);
            var logical=frame<10?Key.J:Key.None;
            Fight.Step(ref match,actual,Key.None);
            Fight.Step(ref replay,logical,Key.None);
        }
        Check(match.Equals(replay) && match.P2.Shield<PlatformEffects.ShieldMax && match.P2.Hp==match.P2.MaxHp,"remapped attack and replay");

        menu.Open(pointer);
        Click(16); Handle(KeyCode.Escape);
        Check(menu.Active.Serialize()==saved,"cancel restore");
        menu.Open(pointer);
        Click(16); Click(18);
        Check(menu.Active.Serialize()==standard && saved==standard,"restore and persist");
        var rect=BindingMenu.Area(15);
        var point=BindingMenu.Pointer(new Rect(100,50,1280,720),
            new Vector2(100+rect.center.x*.8f,770-rect.center.y*.8f));
        Check(rect.Contains(point),"letterboxed hit test");
        return "16 bindings, menu, swap, rollback, reload, prompts, hit and replay";
    }
}
