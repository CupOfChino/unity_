using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // Editing a lineup does not reset the live bots or the current tape.
    public sealed class StrategyMenu
    {
        public static readonly Rect Entry=new Rect(814,552,320,56);
        public const int Mode=0, FirstBot=1, FirstRole=2, SecondBot=3, SecondRole=4,
            Ordinary=5, Cancel=6, Start=7;
        public StrategyPlan Active { get; private set; }
        public StrategyPlan Draft { get; private set; }
        public bool Visible { get; private set; }
        public int Focus { get; private set; }
        StrategyPlan alternate;
        Vector2 previous;

        public static Rect Area(int i)
        {
            if(i==Mode) return new Rect(340,224,920,64);
            if(i<=SecondRole) return new Rect(i<=FirstRole?340:842,i%2==1?382:482,418,76);
            return new Rect(i==Ordinary?340:i==Cancel?818:1008,670,i==Ordinary?264:i==Cancel?166:252,60);
        }

        public void Open(Vector2 pointer)
        {
            Draft=Active ?? StrategyPlan.Watch();
            alternate=Draft.Spectating?StrategyPlan.Challenge():StrategyPlan.Watch();
            Focus=Start;
            Visible=true;
            previous=pointer;
        }

        public bool Enabled(int i)
        {
            switch(i)
            {
                case FirstBot: return Draft.Spectating;
                case FirstRole: return Draft.Left?.FixedRole==null;
                case SecondRole: return Draft.Right.FixedRole==null;
                case Ordinary: return Active!=null;
                default: return true;
            }
        }

        static Strategy Cycle(Strategy current,int step)
        {
            var list=Strategies.All;
            for(int i=0;i<list.Count;i++)
                if(list[i]==current) return list[(i+list.Count+step)%list.Count];
            return list[0];
        }

        static Role Cycle(Role current,int step)
        {
            if(step>0) return Roster.Next(current);
            var r=current;
            while(Roster.Next(r)!=current) r=Roster.Next(r);
            return r;
        }

        void Change(int i,int step)
        {
            var d=Draft;
            if(i==Mode) { (Draft,alternate)=(alternate,Draft); return; }
            Draft=new StrategyPlan(i==FirstBot?Cycle(d.Left,step):d.Left,
                i==FirstRole?Cycle(d.First,step):d.First,
                i==SecondBot?Cycle(d.Right,step):d.Right,
                i==SecondRole?Cycle(d.Second,step):d.Second);
        }

        public bool Poll(Vector2 pointer)
        {
            KeyCode k=KeyCode.None;
            if(Input.GetKeyDown(KeyCode.Escape)) k=KeyCode.Escape;
            else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) k=KeyCode.Return;
            else if(Input.GetKeyDown(KeyCode.UpArrow)) k=KeyCode.UpArrow;
            else if(Input.GetKeyDown(KeyCode.DownArrow)) k=KeyCode.DownArrow;
            else if(Input.GetKeyDown(KeyCode.LeftArrow)) k=KeyCode.LeftArrow;
            else if(Input.GetKeyDown(KeyCode.RightArrow)) k=KeyCode.RightArrow;
            return Handle(k,pointer,Input.GetMouseButtonDown(0));
        }

        // True only when the runner should start a fresh match.
        public bool Handle(KeyCode k,Vector2 pointer,bool click)
        {
            if(!Visible) return false;
            if(k==KeyCode.Escape) { Visible=false; return false; }
            if(click || pointer!=previous)
            {
                previous=pointer;
                int hit=-1;
                for(int i=0;i<=Start;i++)
                    if(Enabled(i) && Area(i).Contains(pointer)){hit=i;break;}
                if(hit>=0) Focus=hit;
                else if(click) return false;
            }
            if(!click && (k==KeyCode.UpArrow || k==KeyCode.DownArrow))
            {
                int step=k==KeyCode.UpArrow?-1:1;
                do Focus=(Focus+step+Start+1)%(Start+1); while(!Enabled(Focus));
                return false;
            }
            bool left=k==KeyCode.LeftArrow, right=k==KeyCode.RightArrow;
            if(!click && !left && !right && k!=KeyCode.Return && k!=KeyCode.KeypadEnter) return false;
            if(Focus<=SecondRole)
            {
                bool previousChoice=click?pointer.x<Area(Focus).center.x:left;
                if(Focus!=Mode || (!click && !left && !right) || Draft.Spectating!=previousChoice)
                    Change(Focus,previousChoice?-1:1);
                return false;
            }
            if(!click && (left || right))
            {
                int step=left?-1:1;
                do Focus=Ordinary+(Focus-Ordinary+step+3)%3; while(!Enabled(Focus));
                return false;
            }
            Visible=false;
            if(Focus==Cancel) return false;
            Active=Focus==Ordinary?null:Draft;
            return true;
        }

        // Used by exports and smoke tests. Replay seats carry the same identity
        // as a confirmed menu selection, independently of the current screen side.
        internal void SetLineup(StrategyPlan plan)
        {
            Active=plan;
            Visible=false;
        }

        public void Leave() => SetLineup(null);
    }
}
