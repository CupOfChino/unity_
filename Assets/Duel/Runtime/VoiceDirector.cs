using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // Voice triggers are presentation events. Neither clip length nor loading enters Fight.Step.
    public sealed class VoiceDirector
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
        public void Reset()
        {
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
                if(m.Intro==actor.Kit.Ultimate.Intro) Cue(actor,"intro/"+actor.Manual);
                return;
            }
            if(e.PerfectDodges!=0) Cue((e.PerfectDodges&1)!=0?m.P1:m.P2,"perfect");
            if(e.Kind!=Contact.Hit && e.Kind!=Contact.Break) return;
            var f=e.Source>0?m.P1:m.P2;
            if(!Cue(f,f.Prior+"/"+f.Skill)) Cue(f,f.Skill.ToString());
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
