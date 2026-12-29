using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // Index ranges in slashes.bytes. Each interval belongs to a real input beat;
        // a dropped link never schedules the rest of the source animation.
        void Tracks(int id,int begin,int end,float origin,float target,int dir,bool connected,float scale)
        {
            var sheet=val.Tracks(id);
            for(int i=begin;i<end;i++)
            {
                var tr=sheet[i];
                // The opening eye glint now tracks the face. Keep the remaining
                // rabbit tracks timed relative to the original first frame.
                if(id==885125 && i==0)continue;
                bool hit=tr.Group==2;
                if(hit && !connected)continue;
                int delay=Mathf.Clamp(Mathf.RoundToInt((tr.Start-sheet[begin].Start)*32),0,8);
                Native(tr,hit?target:origin,hit?149:0,dir,hit?.84f:scale,delay,.96f);
            }
        }

        void CutPreparation(Fighter f)
        {
            int age=f.Age,x=f.X,dir=f.Face;
            switch(f.Skill)
            {
                case Skill.Hare:
                    if(age==0)Tracks(885125,0,3,x,0,dir,false,.79f);
                    break;
                case Skill.Sever:
                    if(age==0)Native(val.Tracks(885126)[11],x,0,dir,.79f,0,.84f);
                    break;
                case Skill.Tusk:
                    if(age!=0)break;
                    for(int i=0;i<7;i++)
                    {
                        float a=(-119+i*43)*Mathf.Deg2Rad,r=Height*(.64f+.14f*(i%3));
                        float dx=dir*r*Mathf.Cos(a),dy=r*Mathf.Sin(a);
                        var p=New(x+dx+dir*44,150+dy,dir,6,10-i,i);
                        p.frames=clips["streak"]; p.width=205; p.stretch=.44f;
                        p.angle=dir*a*Mathf.Rad2Deg; p.dx=-dx; p.dy=-dy;
                        p.tint=new Color(1,.62f,.29f,.87f);
                        Show(p);
                    }
                    break;
                case Skill.Elephant:
                    if(age==0)Tracks(885128,13,17,x,0,dir,false,.83f);
                    if(age==9) Native(val.Tracks(885121)[8],x,0,dir,.87f,0,.97f);
                    if(age==16)Native(val.Tracks(885128)[16],x,0,dir,.96f,0,.95f);
                    break;
                case Skill.Sentence:
                    if(age==2)Tracks(885129,1,5,x,0,dir,false,.86f);
                    break;
                case Skill.Execute:
                    if(age==7)Tracks(885129,21,23,x,0,dir,false,.74f);
                    if(age==12)Spawn("flare",x+dir*108,202,dir,308,9,0,.95f,9);
                    break;
            }
        }

        // Focus on the wound during the fifth input. No autonomous explosion
        // if the player releases the chain after the thrust.
        void Fuse(Fighter f,Fighter target,Fighter previous)
        {
            if(f.Skill!=Skill.Execute || f.Spent || !f.Chasing ||
                (previous.Skill==f.Skill && previous.Age==f.Age))return;
            if(f.Age==6 || f.Age==14 || f.Age==20)
            {
                float h=148+target.Y;
                Spawn("flare",target.X,h,f.Face,145+f.Age*8,8,0,.96f,8);
                Spawn("streak",target.X,h,f.Face,320,9,36,.73f,8);
                Spawn("streak",target.X,h,f.Face,290,9,-36,.77f,8);
            }
        }

        void Detonation(int x,int dir)
        {
            Spawn("ink",x,168,dir,830,-2,0,.95f,26);
            Spawn("heat",x,83,dir,628,-1,0,.93f,32);
            Spawn("flare",x,154,dir,644,9,0,.98f,13);
            Spawn("spark",x,162,-dir,1060,10,34,.9f,21);
            for(int i=0;i<12;i++)
            {
                float angle=i*30+11,rad=angle*Mathf.Deg2Rad;
                float dx=Mathf.Cos(rad),dy=Mathf.Sin(rad);
                var p=New(x+dx*62,154+dy*62,1,8,13+i%5,i%3);
                p.frames=clips["streak"];
                p.width=215+49*(i%4); p.angle=angle; p.stretch=.23f;
                p.dx=dx*(315+36*(i%5)); p.dy=dy*303;
                p.tint=i%2==0 ? new Color(1,.31f,.08f,.94f) : new Color(1,.8f,.37f,.81f);
                Show(p);
            }
            Voice.Sound(sounds["launch"],.60f);
        }

        void Rays(float x,int target,int dir,float width)
        {
            float center=Mathf.Lerp(x,target,.57f)+dir*Height*.11f;
            for(int i=0;i<3;i++)
            {
                int lane=i==0?0:i==1?1:-1;
                for(int j=0;j<2;j++)
                {
                    var p=New(center,158+lane*41+j*9,dir,7+j,j==0?14:11,i*3+j);
                    p.frames=clips["streak"];
                    p.angle=dir*lane*9;
                    p.width=width*(j==0?1:.88f)*(i==0?1:.8f);
                    p.stretch=j==0?.47f:.21f;
                    p.dx=dir*(j==0?83:60);
                    p.tint=j==0?new Color(1,.50f,.1f):new Color(1,.87f,.57f);
                    Show(p);
                }
            }
        }

        bool SpecialCut(Skill id,Fighter f,int target,int dir,bool connected)
        {
            int x=dir==f.Face?f.X:target-dir*146;
            switch(id)
            {
                case Skill.Sweep: Tracks(885126,2,7,x,target,dir,connected,.85f); break;
                case Skill.Return:Tracks(885126,7,12,x,target,dir,connected,.87f); break;
                case Skill.Sever:Tracks(885126,12,17,x,target,dir,connected,1.07f); break;
                case Skill.Round:Tracks(885127,2,9,x,target,dir,connected,.88f); break;
                case Skill.Twin: Tracks(885127,9,15,x,target,dir,connected,.93f); break;
                case Skill.Bullet:
                    Tracks(885127,15,20,x,target,dir,connected,1.08f);
                    Rays(x,target,dir,860);
                    break;
                case Skill.Tusk: Tracks(885128,2,4,x,target,dir,connected,.87f); break;
                case Skill.Thrust:Tracks(885128,4,9,x,target,dir,connected,.93f); break;
                case Skill.Volley:
                    Tracks(885128,9,13,x,target,dir,connected,.93f);
                    Rays(x,target,dir,1090);
                    break;
                case Skill.Elephant:
                    Tracks(885128,17,19,x,target,dir,connected,1);
                    Native(val.Tracks(885126)[14],x,0,dir,1.21f,0,1);
                    float pivot=Mathf.Lerp(x,target,.45f);
                    var wind=New(pivot,120,dir,2,43,4);
                    wind.frames=clips["wind"]; wind.width=Height*4.35f*1.28f*1.13f;
                    wind.stretch=.88f/1.13f; wind.angle=11*dir;
                    wind.growth=.4f*wind.width;
                    Spawn("streak",pivot,122,dir,1160,8,dir*3,.87f,14);
                    if(connected)Spawn("heat",target,40,dir,414,-2,0,.84f,35,5);
                    break;
                case Skill.Sentence:Tracks(885129,5,11,x,target,dir,connected,.89f); break;
                case Skill.Turn:Tracks(885129,11,16,x,target,dir,connected,.84f); break;
                case Skill.Pursuit:Tracks(885129,16,21,x,target,dir,connected,.91f); break;
                case Skill.Impale:
                    Tracks(885129,23,26,x,target,dir,connected,.95f);
                    Rays(x,target,dir,930);
                    break;
                case Skill.Execute:
                    Tracks(885129,26,40,x,target,dir,connected,.96f);
                    Rays(x+dir*98,target,dir,1220);
                    if(connected)
                    {
                        // The delayed explosion is attached to the wound, not the sword.
                        bladeY+=hitOffset;
                        bladeOwner=0;
                        Detonation(target,dir);
                    }
                    break;
                default:return false;
            }
            return true;
        }
    }
}
