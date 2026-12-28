using System;
using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed partial class Stage
    {
        [Serializable] class StrideFrame { public string key; public int x,y,ticks; }
        [Serializable] class Stride { public string name; public StrideFrame[] frames; }
        [Serializable] class Gaits { public Stride[] clips; }
        readonly Sprite[,][] motion=new Sprite[2,2][];
        Fighter last1,last2;

        void SetupMotion()
        {
            var sets=JsonUtility.FromJson<Gaits>(Resources.Load<TextAsset>("Duel/motion").text);
            foreach(var sequence in sets.clips)
            {
                int role=sequence.name.StartsWith("A/")?0:1;
                int type=sequence.name.EndsWith("/walk")?0:1;
                int size=0;
                foreach(var frame in sequence.frames)size+=frame.ticks;
                var sprites=motion[role,type]=new Sprite[size];
                int t=0;
                foreach(var frame in sequence.frames)
                {
                    Sprite pose=Load("Motion/"+sequence.name[0]+"/"+frame.key,frame.x,frame.y);
                    for(int j=0;j<frame.ticks;j++) sprites[t++]=pose;
                }
            }
        }

        static bool Mirrored(Fighter f) => f.Role==Role.Val?f.Face>0:f.Face<0;
        Sprite Gait(Fighter f)
        {
            if(f.Mode!=Motion.Walk && f.Mode!=Motion.Dash)return null;
            bool dash=f.Mode==Motion.Dash, back=f.Direction!=f.Face;
            bool sprint=dash || (!back && f.Age>=9);
            var cycle=motion[(int)f.Role,sprint?1:0];
            // The original clips count time in 1/120 s. Resample at the new combat pace.
            int index=dash ? f.Age*cycle.Length/10 : sprint?(f.Age-9)*5:f.Age*5;
            index%=cycle.Length;
            return cycle[back?cycle.Length-1-index:index];
        }

        void Movement(Fighter now,ref Fighter previous,int tick)
        {
            int travel=now.X-previous.X;
            if(previous.Face!=0 && travel!=0)
            {
                bool quick=Math.Abs(travel)>=24 || now.Mode==Motion.Dash || now.Mode==Motion.Evade;
                bool sprint=now.Mode==Motion.Walk && now.Age>=9 && now.Direction==now.Face;
                if(quick || (sprint && tick%5==0))
                {
                    var old=Gait(previous);
                    int dir=(old!=null?previous.Face<0:Mirrored(previous))?-1:1;
                    var p=New(previous.X,0,dir,-1,quick?11:7);
                    p.ghost=old ?? poses[(int)previous.Role][Beat.PoseOf(previous)];
                    float opacity=quick?.53f:.25f;
                    p.tint=now.Role==Role.Val?new Color(1,.48f,.48f,opacity):new Color(1,.64f,.32f,opacity);
                    Show(p);
                    if(quick && (tick%3==0 || Math.Abs(travel)>105))
                    {
                        int sign=Math.Sign(travel);
                        float span=Mathf.Max(320,Mathf.Abs(travel)+125);
                        Spawn("trail",now.X-sign*span*.43f,123,sign,span,-2,0,.44f,8);
                    }
                }
                if(sprint && now.Age%12==0)
                    Spawn("dust",previous.X-60*now.Face,23,now.Face,215,-2,0,.70f,18);
            }
            previous=now;
        }
    }
}
