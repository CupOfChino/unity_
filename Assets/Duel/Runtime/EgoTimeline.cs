using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // 30 Hz authoring time. The combat clock decides whether another slice starts.
        // Only Fight.Step deals damage. Blood needles and the rain of lances are layers.
        [Serializable] sealed class EgoSheet
        {
            public string[] pages;
            public EgoTile[] frames;
            public EgoClip[] clips;
            public EgoBoard[] boards;
        }
        [Serializable] sealed class EgoTile
        {
            public int page,x,y,width,height;
            public float px,py,ppu;
        }
        [Serializable] sealed class EgoClip
        {
            public string name;
            public int first,count,fps;
        }
        [Serializable] sealed class EgoKey
        {
            public string name;
            public int at;
            [NonSerialized] public Sprite sprite;
        }
        [Serializable] sealed class EgoLayer
        {
            public string name,side;
            public int start,duration,motionTime;
            public float x,y,size,angle,opacity,scaleX,scaleY,travelX,travelY,turn,playbackRate;
            public bool behind,flipX,flipY;
            [NonSerialized] public EgoClip clip;
        }
        [Serializable] sealed class EgoBoard
        {
            public int id,duration;
            public int[] hits;
            public EgoKey[] cues;
            public EgoLayer[] layers;

            public Sprite Body(float frame)
            {
                for(int i=cues.Length-1;i>0;i--)
                    if(cues[i].at<=frame) return cues[i].sprite;
                return cues[0].sprite;
            }
        }

        readonly struct EgoPart
        {
            public readonly EgoBoard board;
            public readonly int begin,hit,end,face;
            public EgoPart(EgoBoard board,int begin,int number,int end,int face)
            {
                this.board=board;
                this.begin=begin;
                hit=board.hits[number-1];
                this.end=end>0?end:board.duration;
                this.face=face;
                if(begin>=hit || hit>=this.end || this.end>board.duration)
                    throw new InvalidOperationException("Invalid cut in "+board.id);
            }

            public float Sample(Fighter f)
            {
                int age=f.Age, wind=f.Move.Wind;
                if(age>=wind)
                {
                    int outTicks=end==board.duration ? f.Move.Total-wind-1 : 6;
                    return Mathf.Lerp(hit,end-.01f,(age-wind)/(float)Math.Max(1,outTicks));
                }
                switch(f.Skill)
                {
                    case Skill.BloodBurst:
                        // Hold the hand at the sword point. Tighten the net as charge accrues.
                        int pause=wind-6;
                        if(age<pause)return Mathf.Lerp(begin,110,age/(float)pause);
                        return Mathf.Lerp(110+15*Mathf.Clamp01(f.ChargeTicks/16f),hit,(age-pause)/6f);
                    case Skill.BloodReturn:
                    case Skill.BloodLift:
                    case Skill.BloodCleave:
                        int cross=f.Move.CrossAt;
                        int turn=f.Skill==Skill.BloodReturn?21:f.Skill==Skill.BloodLift?63:152;
                        return age<cross ? Mathf.Lerp(begin,turn,age/(float)cross)
                                         : Mathf.Lerp(turn,hit,(age-cross)/(float)(wind-cross));
                    case Skill.FuneralOne:
                        // The intro already showed the first thirteen frames.
                        return Mathf.Lerp(13,hit,age/(float)wind);
                    case Skill.FuneralEnd:
                        if(age<8)return Mathf.Lerp(begin,161,age/8f);
                        if(age<16)return Mathf.Lerp(161,169,(age-8)/8f);
                        if(age<24)return Mathf.Lerp(169,178,(age-16)/8f);
                        return Mathf.Lerp(178,hit,(age-24)/(float)(wind-24));
                    default:return Mathf.Lerp(begin,hit,age/(float)wind);
                }
            }
        }

        readonly Dictionary<string,EgoClip> egoClips=new Dictionary<string,EgoClip>();
        readonly Dictionary<Skill,EgoPart> egoParts=new Dictionary<Skill,EgoPart>();
        Sprite[] egoFrames;
        EgoBoard baptism;

        void SetupEgo()
        {
            const string root="Duel/Ego/";
            var book=JsonUtility.FromJson<EgoSheet>(Resources.Load<TextAsset>(root+"index").text);
            var pages=Array.ConvertAll(book.pages,key=>Resources.Load<Texture2D>(root+key));
            egoFrames=Array.ConvertAll(book.frames,t=>{
                var page=pages[t.page];
                var area=new Rect(t.x,page.height-t.y-t.height,t.width,t.height);
                return Sprite.Create(page,area,new Vector2(t.px,t.py),t.ppu,0,SpriteMeshType.FullRect);
            });
            foreach(var c in book.clips)egoClips.Add(c.name,c);
            foreach(var b in book.boards)
            {
                foreach(var key in b.cues)key.sprite=egoClips.TryGetValue(key.name,out var c)?
                    egoFrames[c.first]:poses[1][key.name];
                foreach(var l in b.layers)l.clip=egoClips[l.name];
            }
            EgoBoard Sheet(int id)=>Array.Find(book.boards,b=>b.id==id);
            void Cut(Skill skill,int id,int begin,int number,int end=0,int face=1)
                =>egoParts.Add(skill,new EgoPart(Sheet(id),begin,number,end,face));

            baptism=Sheet(887419);
            Cut(Skill.BloodThrust,887406,0,1,19);
            Cut(Skill.BloodReturn,887406,19,2,45);
            Cut(Skill.BloodMoon,887406,45,3,face:-1);
            Cut(Skill.BloodHeavy,887406,57,3,face:-1);
            // The first thrust is shared. Follow it directly with the retained blade.
            Cut(Skill.BloodNeedles,887408,19,2,52);
            Cut(Skill.BloodLift,887408,52,3);
            Cut(Skill.BloodDash,887407,0,1,42,-1);
            Cut(Skill.BloodBurst,887407,42,2,139,-1);
            Cut(Skill.BloodCleave,887407,139,3,face:-1);
            Cut(Skill.FuneralOne,887409,0,1,34);
            Cut(Skill.FuneralTwo,887409,34,2,48);
            Cut(Skill.FuneralThree,887409,48,3,64);
            Cut(Skill.FuneralRain,887409,64,4,159);
            Cut(Skill.FuneralEnd,887409,159,5);
            var thorn=Sheet(-2).layers[0].clip;
            var spikes=clips["blind"]=new Sprite[thorn.count];
            Array.Copy(egoFrames,thorn.first,spikes,0,spikes.Length);
        }

        Sprite EgoSprite(string key,int n=0)
        {
            var clip=egoClips[key];
            return egoFrames[clip.first+Mathf.Clamp(n,0,clip.count-1)];
        }

        PoseSample EgoAppearance(Fighter f,bool bind,bool touching)
        {
            var p=new PoseSample{flip=f.Face<0};
            if(f.Transforming)p.sprite=baptism.Body(0);
            else if(f.Attacking && egoParts.TryGetValue(f.Skill,out var part))
                p.sprite=part.board.Body(part.Sample(f));
            else if(f.Mode==Motion.Dash)p.sprite=EgoSprite("run",9);
            else if(f.Mode==Motion.Walk && f.Stride>0 && !(touching && f.Direction==f.Face))
            {
                bool run=f.Running;
                int step=f.Stride;
                string start=run?"run_start":"walk_start", loop=run?"run":"walk";
                int length=run?RunCycle:WalkCycle, ramp=run?190:122;
                if(step<ramp)p.sprite=EgoSprite(start,step*egoClips[start].count/ramp);
                else
                {
                    int count=egoClips[loop].count;
                    int index=((step-ramp)%length)*count/length;
                    p.sprite=EgoSprite(loop,f.Direction==f.Face?index:count-1-index);
                }
            }
            else if(!bind && (f.Mode==Motion.Walk || f.Mode==Motion.Idle))p.sprite=EgoSprite("torso");
            else p.sprite=EgoSprite(f.Mode==Motion.Evade?"ego-sink":"ego-brace");
            return p;
        }
    }
}
