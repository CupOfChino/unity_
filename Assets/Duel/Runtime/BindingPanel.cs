using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        void PaintPauseEntry(Rect r,string key,string title)
        {
            bool hover=r.Contains(Pointer);
            Box(r.x,r.y,r.width,r.height,hover?Hex(0x493021):Hex(0x191419));
            Border(r.x,r.y,r.width,r.height,hover?gold:brass,2);
            Box(r.x+43,r.y+12,78,32,hover?gold:Hex(0x36291f));
            Label(r.x+43,r.center.y,78,key,19,hover?coal:gold,bold:true);
            Label(r.x+145,r.center.y,140,title,23,ivory,TextAnchor.MiddleLeft,true);
        }

        void PaintBindings(BindingMenu menu)
        {
            Box(0,0,1600,900,Hex(0x050408,.78f));
            Box(280,60,1040,780,Hex(0x131116));
            Border(280,60,1040,780,brass,2);
            Box(330,100,5,40,gold);
            Label(354,119,300,"键位设置",37,ivory,TextAnchor.MiddleLeft,true);
            Label(648,119,622,"方向键选择    ·    Enter 确认    ·    Esc 取消或返回",19,pale,TextAnchor.MiddleRight);

            for(int col=0;col<2;col++)
            {
                float x=BindingMenu.Area(BindingMenu.Rows*col).x;
                Gem(x+7,179,10,gold);
                Label(x+26,179,200,col==0?"战斗与训练":"对局与辅助",21,gold,TextAnchor.MiddleLeft,true);
                Box(x+152,178,308,2,Hex(0x594432));
            }

            bool dirty=false;
            for(int i=0;i<DuelBindings.Count;i++)
            {
                Rect r=BindingMenu.Area(i);
                bool selected=menu.Focus==i;
                bool listen=selected && menu.Listening;
                bool changed=menu.Changed(i);
                dirty|=changed;
                Color tone=listen || changed?mint:gold;
                Box(r.x,r.y,r.width,r.height,listen?Hex(0x183330):selected?Hex(0x413021):Hex(0x211e23));
                if(selected) Box(r.x,r.y,5,r.height,listen?mint:gold);
                Label(r.x+24,r.center.y,251,menu.Name(i),21,selected?gold:ivory,TextAnchor.MiddleLeft,selected);
                if(changed) Gem(r.xMax-174,r.center.y,9,mint);
                Box(r.xMax-152,r.center.y-17,136,34,selected?tone:coal);
                string name=listen?"按下新键":menu.KeyName(i);
                Label(r.xMax-152,r.center.y,136,name,name.Length>10?16:19,selected?coal:tone,bold:true);
            }

            Box(330,663,940,1.5f,Hex(0x594432));
            string hint=menu.Listening?"请按下一个键，按 Esc 取消录入":
                !string.IsNullOrEmpty(menu.Message)?menu.Message:"点选操作，再按下新键。Esc 固定用于暂停和返回。";
            Label(330,701,940,hint,21,menu.Listening?mint:ivory);
            if(dirty)
            {
                Gem(566,770,9,mint);
                Label(584,770,237,"有未保存的更改",18,mint,TextAnchor.MiddleLeft);
            }
            for(int i=BindingMenu.Reset;i<=BindingMenu.Save;i++)
            {
                Rect r=BindingMenu.Area(i);
                bool selected=menu.Focus==i;
                bool save=i==BindingMenu.Save;
                Box(r.x,r.y,r.width,r.height,selected?gold:save?Hex(0x423021):Hex(0x211e23));
                Border(r.x,r.y,r.width,r.height,selected || save?gold:brass,2);
                Label(r.x,r.center.y,r.width,i==BindingMenu.Reset?"恢复默认":save?"保存":"取消",22,selected?coal:save?gold:ivory,bold:true);
            }

            if(menu.Conflict<0) return;
            Box(0,0,1600,900,Hex(0x060509,.82f));
            Box(448,302,704,298,Hex(0x19151a));
            Border(448,302,704,298,brass,2);
            Label(468,352,664,"按键已占用，是否交换？",28,gold,bold:true);
            Label(472,408,656,menu.Name(menu.Editing),22,ivory,TextAnchor.MiddleLeft,true);
            Label(472,449,656,menu.Name(menu.Conflict),22,ivory,TextAnchor.MiddleLeft,true);
            for(int i=0;i<2;i++)
            {
                int from=i==0?menu.Editing:menu.Conflict;
                int to=i==0?menu.Conflict:menu.Editing;
                float y=408+i*41;
                Label(764,y,152,menu.KeyName(from),19,pale);
                Label(916,y,48,"→",22,brass);
                Label(964,y,152,menu.KeyName(to),19,mint,bold:true);
                Rect r=BindingMenu.Area(BindingMenu.Reject+i);
                bool selected=menu.Focus==BindingMenu.Reject+i;
                Box(r.x,r.y,r.width,r.height,selected?gold:coal);
                Border(r.x,r.y,r.width,r.height,selected?gold:brass,2);
                Label(r.x,r.center.y,r.width,i==0?"取消":"确认交换",21,selected?coal:ivory,bold:true);
            }
        }
    }
}
