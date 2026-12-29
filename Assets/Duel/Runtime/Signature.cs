using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        public static float CloseUp(Match m,Fighter f)
        {
            float t=m.Intro/(float)f.Kit.Ultimate.Intro;
            return Mathf.SmoothStep(0,1,Mathf.Min((1-t)*4.6f,t*5.4f));
        }

        // Animate the live world camera. Don't feed cinematic coordinates back to
        // ordinary camera smoothing, collision, opponent orientation or rollback.
        void Focus(Match m)
        {
            int i=m.IntroSide>0?0:1;
            Fighter actor=i==0?m.P1:m.P2;
            float focus=CloseUp(m,actor);
            float time=1-m.Intro/(float)actor.Kit.Ultimate.Intro;
            bool ritual=actor.Transforming || actor.Transformed;
            float width=actor.Transforming ? Mathf.Lerp(1150,878,Mathf.SmoothStep(0,1,time*1.56f)) :
                ritual ? Mathf.Lerp(1060,916,time) : Mathf.Lerp(952,815,time);
            cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,width*9/32,focus);
            // Keep the caster clear of the title even with an opponent at the wall.
            // Only the letterboxed camera may pan past the gameplay bounds.
            float x=actor.X+actor.Face*(ritual?.152f:.263f)*width;
            var goal=new Vector3(x,900-Floor+185+actor.Drift.Height,-10);
            cam.transform.position=Vector3.Lerp(cam.transform.position,goal,focus);
            bg.color=Color.Lerp(bg.color,new Color(.41f,.19f,.25f),focus);
            body[1-i].color=Color.Lerp(body[1-i].color,new Color(.26f,.09f,.12f,.28f),focus);
            body[i].sortingOrder=12;
            if(!ritual && time>.2f) body[i].sprite=ResolvePose(actor,actor.Kit.Ultimate.Portrait);
        }
    }

    public sealed partial class DuelHud
    {
        string Command(Technique t) => (t.Direction<0?"后": "前")+" + "+Layout.Buttons(t.Button);
        static string ShortName(Technique t) => t.Id==Route.Funeral?"葬礼":t.Name;
        void PowerBar(Fighter f,bool left,float inset)
        {
            var ult=f.Kit.Ultimate;
            bool full=f.Power>=Fight.MaxPower;
            var tone=full?Hex(0xffce70):Hex(0xc09afb);
            float x=left?127+inset:965, width=508-inset;
            float filled=width*(f.Power+f.PowerFraction/(float)Fight.PowerScale)/Fight.MaxPower;
            Label(left?62+inset:1483-inset,193,55,"气力",17,full?gold:pale,bold:true);
            Label(left?642:882,193,76,PowerLabel(f),17,tone,left?TextAnchor.MiddleLeft:TextAnchor.MiddleRight,true);
            Box(x-2,185,width+4,16,Hex(0x0d0915,.96f));
            Box(x,188,width,10,full?brass:Hex(0x392f48));
            if(filled>0)
            {
                float start=x+(left?0:width-filled);
                Box(start,188,filled,10,tone);
                Box(start,188,filled,3,Hex(0xfff5e7,.65f));
                Gem(start+(left?filled:0),193,9,ivory);
            }
            float mark=width*Fight.EscapeCost/Fight.MaxPower;
            float gate=x+(left?mark:width-mark);
            Color gateColor=f.EscapeReady?mint:gold;
            Box(gate-1,184,2,6,gateColor);
            Box(gate-1,196,2,6,gateColor);
            if(!f.Charged)return;
            bool ready=f.Stamina>=ult.Cost;
            var tint=ready?gold:pale;
            float box=left?65:1210;
            Box(box,315,325,38,Hex(0x240e16,.9f));
            Box(box,315,4,38,red);
            string hint=ShortName(ult)+"    "+Command(ult)+(ult.Shift?"    /    绽放":"    /    "+ult.Cost+" 体力");
            Label(box+4,334,317,hint,Fit(hint,19,312),tint,bold:true);
        }
        void Title(Match m,Fighter f)
        {
            float a=Stage.CloseUp(m,f);
            float sign=f.Face;
            bool blood=f.Transforming || f.Transformed;
            float x=800+sign*((blood?426:358)+110*(1-a));
            float half=blood?320:423;
            var technique=f.Kit.Ultimate;
            Box(0,0,1600,130*a,Hex(0x080507));
            Box(0,801-60*a,1600,119+60*a,Hex(0x080507));
            Box(0,128*a,1600,2,Hex(0xc38a52,a));
            Box(0,801-60*a,1600,2,Hex(0xc38a52,a));
            Box(x-half+37,334,2*half-74,146,Hex(0x230a11,.88f*a),sign*6);
            Box(x-half+15,370,2*half-30,108,Hex(0x821f2c,.66f*a),sign*6);
            Box(x-half,446,2*half,3,Hex(0xff6a43,.92f*a),sign*6);
            for(int i=0;i<3;i++)
                Box(x-293+i*22,486+i*5,586-i*50,i==0?3:1,Hex(0xefad70,.78f*a),sign*6);
            Gem(x,403,266,Hex(0x9d5039,.72f*a));
            Gem(x,403,262,Hex(0x15090b,.92f*a));
            Gem(x,403,247,Hex(0xc48953,.8f*a));
            Gem(x,403,244,Hex(0x3a0e14,.95f*a));
            Label(x-300,284,600,f.Kit.Name,22,Hex(0xffce8f,a),bold:true);
            string name=technique.Name.Length==2?technique.Name.Insert(1," "):technique.Name;
            Label(x-300,395,600,name,Fit(name,name.Length>4?54:105,590),Hex(0xffeac8,a),bold:true);
            Box(x-42,502,84,2,Hex(0xffba63,a)); Gem(x,503,12,Hex(0xffba63,a));
        }

        void Sequence(Match m,Fighter f,bool owner)
        {
            var super=f.Kit.Ultimate;
            if(super.Shift)
            {
                // A transformation consumes the input immediately and has no hit-confirm prompt.
                float progress=Mathf.Clamp01(1-m.Intro/(float)super.Intro);
                Box(578,826,444,4,Hex(0x542432));
                if(progress>0) Box(578,826,444*progress,4,red);
                Gem(578+444*progress,828,8,ivory);
                Label(500,793,600,owner?"绽 放":"对手绽放",23,gold,bold:true);
                return;
            }
            int n=f.RouteLength;
            bool queued=Queued(f);
            bool linked=f.Confirm && !f.FullRoute && f.Age<=f.LinkEnd && (owner?m.P2:m.P1).CanBeChained;
            string input=Layout.Buttons(f.RouteKey);
            string message=strategies.Active?.Spectating==true ?
                (owner?"P1":"P2")+"   "+f.ManualStep+" / "+n+(f.FullRoute?"   终结":"") :
                !owner ? (f.ManualStep==1 && !f.Spent?"按住 "+Button(DuelAction.Guard)+" 格挡首击":"对手  ·  "+ShortName(super)) :
                f.FullRoute ? (f.Confirm?"完整终结":"终结") :
                linked ? (queued?"已预输入":"再按 "+input) :
                f.Spent ? "收招" : m.Intro>0 ? "命中后逐次按 "+input : "等待命中";
            float y=m.Intro>0?812:763;
            float keyWidth=input.Length<=1?43:Mathf.Min(91,24+input.Length*14);
            float w=336+(keyWidth+12)*n,left=800-w/2;
            Box(left,y-32,w,64,Hex(0x10090d,.94f));
            Border(left,y-32,w,64,brass);
            string title=ShortName(super);
            Label(left+8,y,90,title,Fit(title,22,86),gold,bold:true);
            for(int j=0;j<n;j++)
            {
                float x=left+100+(keyWidth+12)*j;
                bool played=j<f.ManualStep, next=linked && j==f.ManualStep;
                Color key=next?(queued?mint:gold):played?red:pale;
                Box(x,y-21,keyWidth,43,played||next?key:coal);
                Border(x,y-21,keyWidth,43,key,next?3:1);
                Label(x,y,keyWidth,input,Fit(input,next?30:23,keyWidth-5),next?coal:ivory,bold:true);
                if(next) Gem(x+keyWidth*.5f,y-27,8,key);
            }
            Label(left+w-236,y,222,message,Fit(message,21,222),linked?queued?mint:gold:ivory,bold:true);
        }

        void Subtitle(VoiceDirector speech)
        {
            string text=speech.Caption;
            if(string.IsNullOrEmpty(text)) return;
            float speaker=Mathf.Clamp(speech.Speaker.Length*19+12,131,278);
            float w=Mathf.Min(1500,speaker+41+text.Length*24);
            Box(800-w/2,654,w,46,Hex(0x0b080b,.89f));
            Box(800-w/2,654,3,46,brass);
            Label(806-w/2,677,speaker,speech.Speaker,Fit(speech.Speaker,18,speaker-5),gold,bold:true);
            Box(804+speaker-w/2,665,1,24,brass);
            Label(809+speaker-w/2,676,w-speaker-15,text,Fit(text,23,w-speaker-29),ivory,bold:true);
        }
    }
}
