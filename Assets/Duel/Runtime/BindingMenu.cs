using System;
using UnityEngine;

namespace Duel.View
{
    public sealed class BindingMenu
    {
        public const int Rows=(int)DuelAction.Dummy, Reset=(int)DuelAction.Arena+1,
            Cancel=Reset+1, Save=Reset+2, Reject=Reset+3, Swap=Reset+4;
        static readonly string[] Actions={
            "向左移动","向右移动","轻击","重击","技能","格挡 / 解控","闪避","强化 / 长按补给","跳跃","下穿平台","里恩 · 狂乱",
            "训练木桩出刀","交换双方","重新开始","显示判定","训练 / 对战","回看本局","选择玩家角色","选择对手角色","训练满能量重开","切换场地并重开"
        };
        static readonly KeyCode[] Keyboard=Array.FindAll((KeyCode[])Enum.GetValues(typeof(KeyCode)),DuelBindings.Allowed);
        public static readonly Rect Entry=new Rect(466,552,320,56);
        public static Rect Area(int index)
        {
            if(index<Reset) return new Rect(330+(index/Rows)*480,202+(index%Rows)*41,460,38);
            if(index<=Save) return new Rect(index==Reset?330:index==Cancel?844:1070,742,200,56);
            return new Rect(index==Reject?580:820,496,200,56);
        }
        public static Vector2 Pointer(Rect viewport,Vector2 mouse)
        {
            return new Vector2((mouse.x-viewport.xMin)*1600/viewport.width,(viewport.yMax-mouse.y)*900/viewport.height);
        }

        public bool Visible {get;private set;}
        public bool Listening => Editing>=0 && Conflict<0;
        public int Focus {get;private set;}
        public int Editing {get;private set;}=-1;
        public int Conflict {get;private set;}=-1;
        public string Message {get;private set;}="";
        public DuelBindings Active {get;private set;}
        DuelBindings draft;
        Vector2 previous;

        public BindingMenu(DuelBindings initial) { Active=initial; }
        public string Name(int i) => Actions[i];
        public string KeyName(int i) => draft.Name((DuelAction)i);
        public bool Changed(int i) => draft[(DuelAction)i]!=Active[(DuelAction)i];

        public void Open(Vector2 pointer)
        {
            draft=Active;
            Visible=true;
            previous=pointer;
            Focus=0;
            Editing=Conflict=-1;
            Message="";
        }
        public void StopRecording()
        {
            if(Editing>=0) Focus=Editing;
            Editing=Conflict=-1;
            Message="";
        }
        public void Poll(Vector2 pointer)
        {
            KeyCode pressed=KeyCode.None;
            if(Input.GetKeyDown(KeyCode.Escape)) pressed=KeyCode.Escape;
            else if(Input.anyKeyDown)
                foreach(var k in Keyboard)
                    if(Input.GetKeyDown(k)){pressed=k;break;}
            Handle(pressed,pointer,Input.GetMouseButtonDown(0),b=>b.Save());
        }

        void Move(KeyCode key)
        {
            bool left=key==KeyCode.LeftArrow, right=key==KeyCode.RightArrow;
            bool up=key==KeyCode.UpArrow, down=key==KeyCode.DownArrow;
            if(!left && !right && !up && !down) return;
            if(Conflict>=0) { Focus=Focus==Swap?Reject:Swap; return; }
            if(Focus>=Reset)
            {
                if(left || right) Focus=Reset+(Focus-Reset+(left?2:1))%3;
                else Focus=Focus==Reset?(up?Rows-1:0):(up?Reset-1:Rows);
                return;
            }
            if(left || right) Focus=Focus<Rows?Math.Min(Reset-1,Focus+Rows):Focus-Rows;
            else if(up && Focus%Rows==0 || down && (Focus==Rows-1 || Focus==Reset-1)) Focus=Focus<Rows?Reset:Save;
            else Focus+=down?1:-1;
        }

        // The open panel consumes the entire frame, including the key that closes it.
        public void Handle(KeyCode key,Vector2 pointer,bool click,Action<DuelBindings> save)
        {
            if(!Visible) return;
            bool moved=pointer!=previous;
            previous=pointer;
            if(key==KeyCode.Escape)
            {
                if(Editing>=0) StopRecording();
                else Visible=false;
                return;
            }
            if(Listening)
            {
                if(!DuelBindings.Allowed(key)) return;
                int owner=draft.Owner(key);
                if(owner>=0 && owner!=Editing){Conflict=owner;Focus=Reject;return;}
                draft=draft.With((DuelAction)Editing,key);
                StopRecording();
                return;
            }
            if(moved || click)
            {
                int hit=-1;
                for(int i=Conflict>=0?Reject:0;i<=(Conflict>=0?Swap:Save);i++)
                    if(Area(i).Contains(pointer)){hit=i;break;}
                if(hit>=0) Focus=hit;
                else if(click) return;
            }
            if(!click && key!=KeyCode.Return && key!=KeyCode.KeypadEnter)
            {
                Move(key);
                return;
            }
            Message="";
            switch(Focus)
            {
                case Reject: StopRecording(); break;
                case Swap:
                    draft=draft.With((DuelAction)Editing,draft[(DuelAction)Conflict]);
                    StopRecording();
                    Message="已交换按键，保存后生效";
                    break;
                case Reset:
                    draft=new DuelBindings();
                    Message="已恢复默认布局，保存后生效";
                    break;
                case Cancel: Visible=false; break;
                case Save:
                    try { save(draft); }
                    catch(PlayerPrefsException) { Message="未能保存，请重试"; return; }
                    Active=draft;
                    Visible=false;
                    break;
                default: Editing=Focus; break;
            }
        }
    }
}
