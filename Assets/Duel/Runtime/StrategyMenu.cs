using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // The picker owns a draft. It never advances the arena, instantiates a bot
    // or touches the current tape until a third, separate start action.
    public sealed partial class StrategyMenu
    {
        // A private, explicitly compiled roster may extend the selector. Never
        // discover scripts from a submission directory or a replay at runtime.
        static partial void AddLocal(List<Strategy> list);
        public static readonly IReadOnlyList<Strategy> Operators=Catalogue();
        static readonly List<Strategy> TrainingPilots=Trainers();
        static List<Strategy> Trainers()
        {
            // Computer is the existing freely selectable dummy slot in training.
            var list=new List<Strategy>{Strategies.Computer};
            list.AddRange(Strategies.Advanced);
            return list;
        }
        static IReadOnlyList<Strategy> Catalogue()
        {
            var list=new List<Strategy>(Strategies.All);
            list.AddRange(Strategies.Bosses);
            list.AddRange(Strategies.Advanced);
            AddLocal(list);
            return list.AsReadOnly();
        }

        public enum Mode { Duel, Training, Watch }
        public static readonly Rect Entry=new Rect(814,552,320,56);
        public static readonly Rect Start=new Rect(612,809,376,70);
        public static readonly Rect Arena=new Rect(48,817,258,54);
        public static readonly Rect Settings=new Rect(1376,11,178,54);
        public static readonly Rect Back=new Rect(1364,817,192,54);
        public static readonly Rect Quit=new Rect(810,482,180,54);
        public static readonly Rect Stay=new Rect(610,482,180,54);
        public static Rect Tab(int i)=>new Rect(531+i*180,0,178,74);
        public static Rect Body(int i)=>new Rect(i==0?24:1040,80,536,462);
        public static Rect Controller(int i)=>new Rect(i==0?15:1411,269,174,44);
        public static Rect Stamp(int i)=>new Rect(i==0?394:1036,478,170,48);
        public static Rect More(int i)=>new Rect(596+784*i,606,150,40);
        public static Rect Arrow(int dir)=>new Rect(dir<0?558:992,351,50,96);
        public static Rect Portrait(int i,int count)=>new Rect(800-count*62+8+i*124,350,108,108);

        public StrategyPlan Active { get; private set; }
        public bool Visible { get; private set; }
        public bool Home { get; private set; }
        public Mode Current { get; private set; }
        public byte ArenaId { get; private set; }
        public bool Platforms => ArenaId!=0;
        public static byte NextArena(byte id) => (byte)((id+1)%4);
        public static string ArenaName(byte id) => id switch {
            0=>"大厅平地", 1=>"大厅双台", 2=>"月下屋脊", 3=>"余烬铸场",
            _=>throw new System.ArgumentOutOfRangeException(nameof(id))
        };
        public static string Background(byte id) => id==2?"Roof":id==3?"Foundry":"Hall";
        public int Seat { get; private set; }
        public bool AskExit { get; private set; }
        public bool ExitFocused { get; private set; }
        public bool ExitRequested { get; private set; }
        public readonly Role[] Roles=new Role[2];
        public readonly Strategy[] Bots=new Strategy[2];
        public readonly bool[] Locked=new bool[2];
        public readonly int[] Page=new int[2];
        readonly List<Role> roster=new List<Role>();
        int lastLocked;
        Vector2 exitPointer;
        public bool Ready=>Locked[0] && Locked[1];
        public bool CanSwitch(int i)=>!Locked[i] && (Current==Mode.Watch || i==1);
        public bool Fixed(int i)=>Bots[i]?.FixedRole!=null;
        public bool Dummy(int i)=>Current==Mode.Training && i==1 && Bots[i]==Strategies.Computer;
        public bool Advanced(int i)=>Fixed(i) && TrainingPilots.Contains(Bots[i]);
        public int StartIndex=>Mathf.Clamp(roster.IndexOf(Roles[Seat])-1,0,Mathf.Max(0,roster.Count-3));
        public int Count=>Mathf.Min(3,roster.Count);
        public Role Tile(int n)=>roster[StartIndex+n];

        public void Open(bool home,Role one,Role two,bool training,bool platforms,int seat=0)
            => Open(home,one,two,training,(byte)(platforms?1:0),seat);
        public void Open(bool home,Role one,Role two,bool training,byte arenaId,int seat=0)
        {
            roster.Clear();
            var id=Role.Val;
            do {roster.Add(id); id=Roster.Next(id);} while(id!=Role.Val);
            Roles[0]=Active?.First??one;
            Roles[1]=Active?.Second??two;
            Bots[0]=Active?.Left;
            Bots[1]=Active?.Right??Strategies.Computer;
            Current=training?Mode.Training:Active?.Spectating==true?Mode.Watch:Mode.Duel;
            ArenaId=arenaId;
            Home=home;
            Seat=seat;
            Locked[0]=Locked[1]=AskExit=ExitRequested=false;
            Page[0]=Page[1]=0;
            Visible=true;
        }

        public string Operator(int i)
        {
            if(Dummy(i))return "训练木桩";
            return Bots[i]?.Name??"玩家";
        }

        void SwitchMode(Mode next)
        {
            if(next==Current)return;
            Current=next;
            Locked[0]=Locked[1]=false;
            Seat=0;
            Bots[0]=next==Mode.Watch?Strategies.Computer:null;
            if(next==Mode.Training)Bots[1]=Strategies.Computer;
        }

        void ControllerStep(int seat,int step)
        {
            if(!CanSwitch(seat))return;
            Seat=seat;
            IReadOnlyList<Strategy> list=Current==Mode.Training?TrainingPilots:Operators;
            int i=0;
            while(i<list.Count && list[i]!=Bots[seat])i++;
            var bot=Bots[seat]=list[(i+list.Count+step)%list.Count];
            if(bot.FixedRole.HasValue)Pick(bot.FixedRole.Value,true);
        }

        void Pick(Role role,bool forced=false)
        {
            if(Locked[Seat] || !forced && Fixed(Seat))return;
            if(Roles[Seat]!=role)Page[Seat]=0;
            Roles[Seat]=role;
        }

        public void StepRole(int delta)
        {
            int n=roster.Count;
            Pick(roster[(roster.IndexOf(Roles[Seat])+n+delta)%n]);
        }

        void Toggle(int seat)
        {
            if(Locked[seat])
            {
                Locked[seat]=false;
                Seat=seat;
                return;
            }
            Locked[seat]=true;
            lastLocked=seat;
            Seat=Locked[1-seat]?seat:1-seat;
        }

        void Cancel()
        {
            if(Locked[0] || Locked[1])
                Toggle(Ready?lastLocked:Locked[0]?0:1);
            else if(Home){AskExit=true; ExitFocused=false;}
            else Visible=false;
        }

        static readonly KeyCode[] Controls={KeyCode.Escape,KeyCode.Return,KeyCode.KeypadEnter,KeyCode.Space,
            KeyCode.Tab,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.A,KeyCode.D,KeyCode.UpArrow,KeyCode.DownArrow,
            KeyCode.Q,KeyCode.E,KeyCode.PageUp,KeyCode.PageDown,KeyCode.F7,KeyCode.Backspace};
        public bool Poll(Vector2 pointer)
        {
            foreach(var k in Controls)
                if(Input.GetKeyDown(k))return Handle(k,pointer,false);
            return Handle(KeyCode.None,pointer,Input.GetMouseButtonDown(0));
        }

        public bool Handle(KeyCode key,Vector2 pointer,bool click)
        {
            if(!Visible)return false;
            bool confirm=key==KeyCode.Return || key==KeyCode.KeypadEnter || key==KeyCode.Space;
            if(AskExit)
            {
                if(pointer!=exitPointer)
                {
                    exitPointer=pointer;
                    if(Stay.Contains(pointer) || Quit.Contains(pointer))ExitFocused=Quit.Contains(pointer);
                }
                if(key==KeyCode.LeftArrow || key==KeyCode.A)ExitFocused=false;
                if(key==KeyCode.RightArrow || key==KeyCode.D)ExitFocused=true;
                if(click && Quit.Contains(pointer) || confirm && ExitFocused)ExitRequested=true;
                else if(key==KeyCode.Escape || key==KeyCode.Backspace || confirm || click && Stay.Contains(pointer))AskExit=false;
                return false;
            }
            if(key==KeyCode.Escape || key==KeyCode.Backspace || click && Back.Contains(pointer))
            {
                Cancel();
                exitPointer=pointer;
                return false;
            }
            if(confirm || click && Start.Contains(pointer))
            {
                if(!Ready){ Toggle(Seat); return false; }
                var bot=Current==Mode.Watch || Bots[1]!=Strategies.Computer;
                Active=bot?new StrategyPlan(Bots[0],Roles[0],Bots[1],Roles[1]):null;
                Visible=false;
                return true;
            }
            if(key==KeyCode.Tab) { Seat=1-Seat; Locked[Seat]=false; }
            if(key==KeyCode.Q || key==KeyCode.E)SwitchMode((Mode)(((int)Current+(key==KeyCode.Q?2:1))%3));
            if(key==KeyCode.F7 || click && Arena.Contains(pointer))ArenaId=NextArena(ArenaId);
            if(key==KeyCode.UpArrow || key==KeyCode.DownArrow)ControllerStep(Seat,key==KeyCode.UpArrow?-1:1);
            if(key==KeyCode.LeftArrow || key==KeyCode.A || click && Arrow(-1).Contains(pointer))StepRole(-1);
            if(key==KeyCode.RightArrow || key==KeyCode.D || click && Arrow(1).Contains(pointer))StepRole(1);
            if(key==KeyCode.PageUp || key==KeyCode.PageDown)
                TurnPage(Seat,key==KeyCode.PageUp?-1:1);
            if(!click)return false;
            for(int i=0;i<3;i++)if(Tab(i).Contains(pointer)){SwitchMode((Mode)i);return false;}
            for(int i=0;i<2;i++)
            {
                if(More(i).Contains(pointer)){TurnPage(i,pointer.x<More(i).center.x?-1:1);return false;}
                if(Stamp(i).Contains(pointer)){Toggle(i);return false;}
                if(Controller(i).Contains(pointer) && CanSwitch(i))
                {
                    ControllerStep(i,pointer.x<Controller(i).center.x?-1:1);
                    return false;
                }
                if(Body(i).Contains(pointer))
                {
                    Seat=i;
                    Locked[i]=false;
                    return false;
                }
            }
            for(int i=0;i<Count;i++)
                if(Portrait(i,Count).Contains(pointer)){Pick(Tile(i));break;}
            return false;
        }

        void TurnPage(int i,int delta)
        {
            int count=SelectionGuide.For(Roles[i]).Pages;
            Page[i]=(Page[i]+delta+count)%count;
        }

        internal void SetLineup(StrategyPlan plan)
        {
            Active=plan;
            Visible=AskExit=ExitRequested=false;
        }
        public void Leave()=>SetLineup(null);
    }
}
