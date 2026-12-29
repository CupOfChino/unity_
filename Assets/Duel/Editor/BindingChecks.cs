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
        var defaults=new[]{KeyCode.A,KeyCode.D,KeyCode.J,KeyCode.K,KeyCode.L,KeyCode.U,KeyCode.I,KeyCode.W,
            KeyCode.Space,KeyCode.Tab,KeyCode.R,KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6};
        Check(DuelBindings.Count==defaults.Length,"operation count");
        for(int i=0;i<defaults.Length;i++)
        {
            var action=(DuelAction)i;
            Check(original[action]==defaults[i],"default "+action);
            var edited=original.With(action,KeyCode.X);
            Check(edited.Owner(KeyCode.X)==i && edited.Owner(defaults[i])<0,"replace "+action);
            Check(edited.Combat(k=>k==KeyCode.X)==(i<8?(Key)(1<<i):Key.None),"combat bit "+action);
            Check(DuelBindings.Parse(edited.Serialize())[action]==KeyCode.X,"reload "+action);
        }
        Check(!DuelBindings.Allowed(KeyCode.Escape) && !DuelBindings.Allowed(KeyCode.None)
            && !DuelBindings.Allowed(KeyCode.Mouse0) && !DuelBindings.Allowed(KeyCode.JoystickButton0),"reserved keys");
        string standard=original.Serialize();
        string Legacy(DuelBindings b)
        {
            var old=b.Serialize().Split(',');
            return string.Join(",",old,0,7)+","+string.Join(",",old,8,old.Length-8);
        }
        Check(DuelBindings.Parse(Legacy(original)).Serialize()==standard,"v1 defaults");
        var oldKeys=original.With(DuelAction.Guard,KeyCode.W).With(DuelAction.Swap,KeyCode.E);
        var migrated=DuelBindings.Parse(Legacy(oldKeys));
        Check(Legacy(migrated)==Legacy(oldKeys) && migrated[DuelAction.Special]==KeyCode.Q,"v1 preserves W and E");
        Check(original.Combat(k=>k==KeyCode.W || k==KeyCode.J)==(Key.Special|Key.J),"simultaneous W + J");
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
        Handle(KeyCode.UpArrow); Handle(KeyCode.UpArrow);
        Check(menu.Focus==(int)DuelAction.Dummy,"last row of combat column");
        Handle(KeyCode.RightArrow); Handle(KeyCode.DownArrow);
        Check(menu.Focus==BindingMenu.Save,"shorter auxiliary column");
        menu.Open(pointer);
        Handle(KeyCode.DownArrow); Handle(KeyCode.DownArrow); Handle(KeyCode.Return);
        Check(menu.Listening && menu.Editing==2,"arrow navigation");
        Handle(KeyCode.K);
        Check(menu.Conflict==3 && menu.KeyName(2)=="J","no implicit swap");
        Handle(KeyCode.Escape);
        Check(!menu.Listening && menu.Visible && !menu.Changed(2),"cancel conflict");
        Click(2); Handle(KeyCode.K); Click(BindingMenu.Swap);
        Check(menu.KeyName(2)=="K" && menu.KeyName(3)=="J" && !menu.Changed(4),"swap");
        Check(menu.Active==original && saved==null,"no live preview in combat");
        Click(BindingMenu.Cancel);
        Check(!menu.Visible && menu.Active==original && saved==null,"discard");
        menu.Open(pointer);
        Click(7); Handle(KeyCode.Escape);
        Check(menu.Visible && !menu.Listening && !menu.Changed(7),"cancel recording");
        Click(2); Handle(KeyCode.K); Handle(KeyCode.RightArrow); Handle(KeyCode.Return);
        Click(5); Handle(KeyCode.Space); Click(BindingMenu.Swap);
        Click((int)DuelAction.Debug); Handle(KeyCode.F2); Click(BindingMenu.Swap);
        Click(6); Handle(KeyCode.LeftShift);
        Click((int)DuelAction.Special); Handle(KeyCode.E);
        Click(BindingMenu.Save);
        Check(!menu.Visible && saved!=null,"save");
        var loaded=DuelBindings.Parse(saved);
        Check(loaded.Serialize()==menu.Active.Serialize(),"persist all");
        Check(loaded[DuelAction.Training]==KeyCode.F1 && loaded[DuelAction.Debug]==KeyCode.F2,"utility swap");
        Check(loaded[DuelAction.Guard]==KeyCode.Space && loaded[DuelAction.Dummy]==KeyCode.U,"training swap");
        Check(loaded.Hint("J → J+K → K   SKILL   U")=="K → K+J → J   SKILL   空格","single pass hint");
        Check(loaded.Buttons(Key.J|Key.K)=="K + J" && loaded.Buttons(Key.Guard)=="空格","key labels");
        Check(loaded.Hint("W + J   WINDOW")=="E + K   WINDOW" && loaded.Buttons(Key.Special)=="E","W prompts");

        // Same logical taps, same recorded fight, regardless of the physical layout.
        var match=Match.New();
        match.P1.X=680; match.P2.X=900;
        var replay=match;
        for(int frame=0;frame<70;frame++)
        {
            var actual=loaded.Combat(k=>frame<10 && (k==KeyCode.K || k==KeyCode.E));
            var logical=frame<10?Key.J|Key.Special:Key.None;
            Fight.Step(ref match,actual,Key.None);
            Fight.Step(ref replay,logical,Key.None);
        }
        Check(match.Equals(replay) && match.P2.Shield<PlatformEffects.ShieldMax && match.P2.Hp==match.P2.MaxHp,"remapped attack and replay");

        menu.Open(pointer);
        Click(BindingMenu.Reset); Handle(KeyCode.Escape);
        Check(menu.Active.Serialize()==saved,"cancel restore");
        menu.Open(pointer);
        Click(BindingMenu.Reset); Click(BindingMenu.Save);
        Check(menu.Active.Serialize()==standard && saved==standard,"restore and persist");
        var rect=BindingMenu.Area((int)DuelAction.Charge);
        var point=BindingMenu.Pointer(new Rect(100,50,1280,720),
            new Vector2(100+rect.center.x*.8f,770-rect.center.y*.8f));
        Check(rect.Contains(point),"letterboxed hit test");
        return "17 bindings, v1 compatibility, menu, swap, rollback, reload, prompts, W hit and replay";
    }
}
