using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // Voice triggers are presentation events. Neither clip length nor loading enters Fight.Step.
    public sealed partial class VoiceDirector
    {
        [Serializable] sealed class Bank { public Line[] lines; }
        [Serializable] sealed class Line
        {
            public string bank, @event, clip, subtitle;
            public int priority, split, index;
            public float gain;
            [NonSerialized] public AudioClip sound;
        }

        readonly AudioSource speech, effects;
        readonly AudioClip[] blade=new AudioClip[21];
        readonly int[] lastBeat={-1,-1};
        readonly Dictionary<string,Line> lines=new Dictionary<string,Line>();
        Line line;
        int age, duration, gap;
        bool paused;
        public string Speaker { get; private set; }
        public string Caption => line==null || string.IsNullOrEmpty(line.subtitle) ? null : line.split<=0 ?
            line.subtitle : age<line.split ? line.subtitle.Substring(0,line.index) : line.subtitle.Substring(line.index);

        public VoiceDirector(Transform root, AudioSource sfx)
        {
            effects=sfx;
            speech=root.gameObject.AddComponent<AudioSource>();
            speech.playOnAwake=false;
            speech.spatialBlend=0;
            for(int i=0;i<blade.Length;i++)
                blade[i]=Resources.Load<AudioClip>("Duel/Sound/blood"+i.ToString("D2"));
            Load(Resources.Load<TextAsset>("Duel/voices"));
            foreach(var bank in Resources.LoadAll<TextAsset>("Duel/VoiceBanks")) Load(bank);
        }
        void Load(TextAsset asset)
        {
            foreach(var cue in JsonUtility.FromJson<Bank>(asset.text).lines)
            {
                cue.sound=Resources.Load<AudioClip>("Duel/Voice/"+cue.clip);
                if(!cue.sound || cue.split>0 && (cue.index<=0 || cue.index>=cue.subtitle.Length))
                    throw new InvalidOperationException("Invalid voice "+cue.clip);
                lines.Add(cue.bank+"/"+cue.@event,cue);
            }
        }
        internal Action<AudioClip,float> ExportSound;
        internal float EffectsGain => effects.volume;
        internal AudioClip Spoken => line?.sound;
        internal float SpeechGain => speech.volume;
        internal int SpeechFrame => age;
        internal void Sound(AudioClip clip,float gain)
        {
            if(ExportSound!=null) ExportSound(clip,gain);
            else effects.PlayOneShot(clip,gain);
        }
        public void Reset()
        {
            lastBeat[0]=lastBeat[1]=-1;
            speech.Stop(); effects.volume=1; line=null; age=duration=gap=0;
            Pause(false);
        }
        public void Pause(bool value)
        {
            if(value==paused)return;
            paused=value;
            if(value){speech.Pause();effects.Pause();}
            else {speech.UnPause();effects.UnPause();}
        }
        public void Interrupt()
        {
            if(line==null || line.priority<3)return;
            duration=Math.Min(duration,age+6);
        }
        public void Tail()
        {
            if(gap>0) gap--;
            if(line!=null && ++age>=duration) { speech.Stop(); line=null; gap=24; }
            if(line!=null && duration-age<6) speech.volume=line.gain*(duration-age)/6;
            effects.volume=Mathf.MoveTowards(effects.volume,line==null?1f:.46f,.09f);
        }
        public void Tick(Match m,Feedback e)
        {
            Tail();
            if(m.Intro>0)
            {
                Fighter actor=m.IntroSide>0?m.P1:m.P2;
                if(m.Intro==actor.Kit.Ultimate.Intro)
                {
                    if(actor.Baptizing) Sound(blade[0],.72f);
                    Cue(actor,"intro/"+actor.Manual);
                }
                return;
            }
            Blade(m.P1,0); Blade(m.P2,1);
            if(e.PerfectDodges!=0) Cue((e.PerfectDodges&1)!=0?m.P1:m.P2,"perfect");
            if(e.Kind!=Contact.Hit && e.Kind!=Contact.Break) return;
            var f=e.Source>0?m.P1:m.P2;
            if(!Cue(f,f.Prior+"/"+f.Skill)) Cue(f,f.Skill.ToString());
        }
        // Anchor authored sound layers to logical beats. A hit stop or a held
        // charge repeats snapshots, never the audio cue for the same frame.
        void Blade(Fighter f,int side)
        {
            if(!f.BloodBloom || !f.Attacking){lastBeat[side]=-1;return;}
            int beat=(int)f.Skill*256+f.Age;
            if(beat==lastBeat[side])return;
            lastBeat[side]=beat;
            int id=-1;
            if(f.Age==0)
            {
                switch(f.Skill)
                {
                    case Skill.BloodThrust: id=10;break;
                    case Skill.BloodReturn: id=1;break;
                    case Skill.BloodHeavy:
                    case Skill.BloodMoon: id=3;break;
                    case Skill.BloodNeedles: id=11;break;
                    case Skill.BloodLift: id=12;break;
                    case Skill.BloodDash: id=4;break;
                    case Skill.BloodBurst: id=6;break;
                    case Skill.BloodCleave: id=9;break;
                    case Skill.FuneralOne: id=13;break;
                    case Skill.FuneralTwo: id=14;break;
                    case Skill.FuneralThree: id=15;break;
                    case Skill.FuneralRain: id=16;break;
                    case Skill.FuneralEnd: id=19;break;
                }
            }
            else if(f.Skill==Skill.BloodReturn && f.Age==7)id=2;
            else if(f.Skill==Skill.BloodDash && f.Age==12)id=5;
            else if(f.Skill==Skill.BloodBurst && f.Age==13)id=7;
            else if(f.Skill==Skill.BloodBurst && f.Age==21)id=8;
            else if(f.Skill==Skill.FuneralRain && f.Age==21)id=17;
            else if(f.Skill==Skill.FuneralRain && f.Age==48)id=18;
            else if(f.Skill==Skill.FuneralEnd && f.Age==22)id=20;
            if(id>=0)Sound(blade[id],.59f);
        }

        bool Cue(Fighter f,string trigger)
        {
            if(!lines.TryGetValue(f.Kit.VoiceBank+"/"+trigger,out var next)) return false;
            if(line!=null && next.priority<3 && (line.priority>=next.priority ||
                (line.priority>0 && !string.IsNullOrEmpty(line.subtitle) && age<duration-12))) return true;
            if(next.priority<2 && gap>0) return true;
            age=0; line=next; Speaker=f.Kit.Name;
            duration=Mathf.CeilToInt(next.sound.length*Fight.Rate);
            speech.Stop(); speech.clip=next.sound;
            speech.volume=next.gain; speech.Play();
            return true;
        }
    }
}
