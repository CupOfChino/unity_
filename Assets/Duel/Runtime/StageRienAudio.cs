using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class VoiceDirector
    {
        // 报数、解放与就绪共用游戏的台词通道，暂停、字幕和录像沿用同一个时钟。
        internal void RienSpeak(string speaker,AudioClip clip,string subtitle)
        {
            if(line!=null) return;
            age=0;
            line=new Line { bank="rien",sound=clip,subtitle=subtitle,priority=1,gain=.55f };
            Speaker=speaker;
            duration=Mathf.CeilToInt(clip.length*Fight.Rate);
            speech.Stop(); speech.clip=clip;
            speech.volume=line.gain;
            if(ExportSound==null) speech.Play();
        }

        internal void QuietRien()
        {
            if(line?.bank!="rien") return;
            speech.Stop(); line=null; age=duration=gap=0;
            effects.volume=1;
        }
    }

    public sealed partial class Stage
    {
        #pragma warning disable CS0649 // JSON 音轨字段由 JsonUtility 填充。
        [Serializable] sealed class RienCue
        {
            public float at,gain;
            public bool voice;
            public string clip;
            [NonSerialized] public AudioClip sound;
        }
        [Serializable] sealed class RienTrack
        {
            public string key;
            public RienCue[] cues;
        }
        [Serializable] sealed class RienLine
        {
            public int id;
            public string clip,subtitle;
            [NonSerialized] public AudioClip sound;
        }
        [Serializable] sealed class RienSheet
        {
            public string handoff,order;
            public RienTrack[] tracks;
            public RienCue[] mask;
            public RienLine[] lines;
        }

        #pragma warning restore CS0649

        sealed class RienBank
        {
            const string Path="Duel/RienAudio/";
            public readonly Dictionary<string,RienCue[]> Moves=new Dictionary<string,RienCue[]>();
            public readonly Dictionary<int,RienLine> Lines=new Dictionary<int,RienLine>();
            public readonly RienCue[] Mask;
            public readonly AudioClip Handoff,Order;

            public RienBank()
            {
                var sheet=JsonUtility.FromJson<RienSheet>(Resources.Load<TextAsset>(Path+"tracks").text);
                var clips=new Dictionary<string,AudioClip>();
                foreach(var clip in Resources.LoadAll<AudioClip>(Path.TrimEnd('/'))) clips.Add(clip.name,clip);
                Handoff=clips[sheet.handoff]; Order=clips[sheet.order];
                Mask=sheet.mask;
                foreach(var cue in Mask) cue.sound=clips[cue.clip];
                foreach(var track in sheet.tracks)
                {
                    Moves.Add(track.key,track.cues);
                    foreach(var cue in track.cues) cue.sound=clips[cue.clip];
                }
                foreach(var note in sheet.lines)
                {
                    var clip=clips[note.clip];
                    note.sound=note.id>=10 && note.id<=18 ? CountVoice(clip) : clip;
                    Lines.Add(note.id,note);
                }
            }

            // 伙伴版 CountSample 只给报数加 1.5 倍增益，辅音超过 0.9 时平滑限峰。
            static AudioClip CountVoice(AudioClip clip)
            {
                var pcm=new float[clip.samples*clip.channels];
                if(!clip.GetData(pcm,0)) return clip;
                for(int i=0;i<pcm.Length;i++)
                {
                    float v=pcm[i]*1.5f, peak=Mathf.Abs(v);
                    pcm[i]=peak<=.9f?v:Mathf.Sign(v)*(1-.01f/(peak-.8f));
                }
                var result=AudioClip.Create(clip.name,clip.samples,clip.channels,clip.frequency,false);
                result.SetData(pcm,0);
                return result;
            }
        }

        // 伙伴版 RienMoves.InkMix。引擎按战斗帧计时，回放和离线录制不依赖墙钟。
        // 新动作的零秒墨声和换手墨声同速时去重，非零秒的第二次出刃照常播放。
        struct RienInk
        {
            int count,last;
            bool handoff;
            public float BeginHand(int frame)
            {
                handoff=true;
                return Gain(frame,true);
            }
            public float Blade(int frame)
            {
                if(handoff) { handoff=false; return 0; }
                return Gain(frame,false);
            }
            public void EndHand() => handoff=false;

            float Gain(int frame,bool changing)
            {
                float gap=(frame-last)/(float)Fight.Rate;
                last=frame;
                count=count==0 || gap>=1.92f ? 1 : count+1;
                float full=changing?.70f:1;
                if(count==1) return full;
                float soft=changing?(count==2?.225f:.15f):(count==2?.62f:.46f);
                return Mathf.SmoothStep(soft,full,(gap-1)/.92f);
            }
        }

        sealed class RienChannel
        {
            public RienInk Ink;
            public bool Playing;
            public int Age,Step,Index,Pos,Cursor,Drawn,Level=-1,Ready=-1,Seen;
            public int ClearAge=-1;
            public bool Released(int next)
            {
                bool earned=Level>=0 && next>Level;
                Level=next;
                if(earned)ClearAge=0;
                else if(ClearAge>=0 && ++ClearAge>=149)ClearAge=-1;
                return earned;
            }
            public readonly Queue<int> Pending=new Queue<int>();
            public string Key;
        }
        static RienBank rienAudio;
        readonly RienChannel[] rienChannels=new RienChannel[2];
        int maskAudioCursor,maskAudioSide,rienBreathEnd;
        internal int ClearAge(int seat)=>rienChannels[seat]?.ClearAge ?? -1;

        void ResetRienAudio()
        {
            rienChannels[0]=rienChannels[1]=null;
            maskAudioCursor=maskAudioSide=rienBreathEnd=0;
        }

        void TickRienAudio(Match m,Feedback e)
        {
            if(!m.P1.IsRien && !m.P2.IsRien) return;
            if(rienAudio==null || !rienAudio.Order) rienAudio=new RienBank();
            if(m.Unmask>0)
            {
                if(maskAudioSide!=m.UnmaskSide)
                {
                    // 同一击触发对方摘面时，最后的挥刀仍要落在接触帧。
                    if(e.Source>0 && m.P1.IsRien) RienActor(0,m.P1,m.Frame);
                    if(e.Source<0 && m.P2.IsRien) RienActor(1,m.P2,m.Frame);
                    maskAudioCursor=0;
                    maskAudioSide=m.UnmaskSide;
                    foreach(var channel in rienChannels) channel?.Pending.Clear();
                    Voice.QuietRien();
                    rienBreathEnd=0;
                }
                float time=RienUnmaskTime(m.Unmask);
                var mask=rienAudio.Mask;
                while(maskAudioCursor<mask.Length && mask[maskAudioCursor].at<=time+.00001f)
                {
                    var cue=mask[maskAudioCursor++];
                    Voice.Sound(cue.sound,cue.gain);
                }
                return;
            }
            maskAudioSide=0;
            if(m.Intro>0 || m.Knockout && e.Kind==Contact.None) return;
            if(m.P1.IsRien) RienActor(0,m.P1,m.Frame);
            if(m.P2.IsRien) RienActor(1,m.P2,m.Frame);
        }

        void RienActor(int side,in Fighter f,int frame)
        {
            var channel=rienChannels[side] ?? (rienChannels[side]=new RienChannel());
            AnnounceRien(channel,f,frame);
            if(!f.Attacking || f.R.Index<0) { channel.Playing=false; return; }
            var r=f.R;
            if(!channel.Playing || f.Age<channel.Age || r.Index!=channel.Index ||
                f.ManualStep!=channel.Step || r.Pos!=channel.Pos)
            {
                // 同武器续招跳过换手。狂乱在拼刀后被迫脱离时照常重进。
                bool handoff=f.IsSuper ? r.Lead>0 : r.Pos>0 && channel.Playing && r.Index!=channel.Index;
                channel.Ink.EndHand();
                if(handoff) Voice.Sound(rienAudio.Handoff,channel.Ink.BeginHand(frame));
                channel.Key=null;
                channel.Playing=true;
                channel.Step=f.ManualStep; channel.Index=r.Index; channel.Pos=r.Pos;
            }
            channel.Age=f.Age;
            if(!RienPoseTime(f,out string key,out float time)) return;
            var cues=rienAudio.Moves[key];
            if(channel.Key!=key)
            {
                // 战斗中途摘面，切到另一套动作时跳过已经走过的时间。
                bool changed=channel.Key!=null;
                channel.Key=key;
                channel.Cursor=0;
                // 连镰沿用原轴，切入点之前的声音已经在上段响过。
                float from=changed?time+.00002f:RienStartTime(f);
                while(channel.Cursor<cues.Length && cues[channel.Cursor].at<from-.00001f) channel.Cursor++;
            }
            while(channel.Cursor<cues.Length && cues[channel.Cursor].at<=time+.00001f)
            {
                var cue=cues[channel.Cursor++];
                if(cue.voice)
                {
                    if(Voice.Spoken || frame<rienBreathEnd || channel.Pending.Count!=0) continue;
                    rienBreathEnd=frame+Mathf.CeilToInt(cue.sound.length*Fight.Rate);
                }
                float gain=cue.gain;
                if(cue.at==0 && cue.clip=="indexfather_2_2-1") gain*=channel.Ink.Blade(frame);
                if(gain>0) Voice.Sound(cue.sound,gain);
            }
        }

        void AnnounceRien(RienChannel channel,in Fighter f,int frame)
        {
            int n=f.R.Count;
            if(n<channel.Drawn) channel.Pending.Clear();
            if(n==channel.Drawn+1) channel.Pending.Enqueue(9+n);
            channel.Drawn=n;
            int level=f.R.Level;
            if(channel.Released(level))
            {
                // Only the 3rd, 6th and 9th completed orders earn a release.
                Voice.Sound(rienAudio.Order,.60f);
                channel.Pending.Enqueue(2+level);
            }
            int tier=n<9?-1:!f.R.Open?0:f.Hp*5<=f.MaxHp?2:1;
            if(tier!=channel.Ready)
            {
                channel.Ready=tier;
                if(tier>=0)
                {
                    bool seen=(channel.Seen&(1<<tier))!=0;
                    channel.Seen|=1<<tier;
                    channel.Pending.Enqueue(tier==2?35:(tier==0?22:31)+(seen?1:0));
                }
            }
            if(Voice.Spoken || frame<rienBreathEnd) return;
            while(channel.Pending.Count>0)
            {
                int id=channel.Pending.Dequeue();
                // 九把已消耗或生命档位已变更，取消尚未起音的旧就绪提示。
                if(id>=22 && (id==35?2:id>=31?1:0)!=tier) continue;
                var note=rienAudio.Lines[id];
                Voice.RienSpeak(f.Kit.Name,note.sound,note.subtitle);
                break;
            }
        }

        public static void VerifyRienAudio()
        {
            if(rienAudio==null || !rienAudio.Order) rienAudio=new RienBank();
            if(rienAudio.Moves.Count!=56 || rienAudio.Mask.Length!=4 || rienAudio.Lines.Count!=17)
                throw new InvalidOperationException("里恩音轨数量与伙伴版不符");
            var channel=new RienChannel();
            for(int i=0;i<=12;i++)
            {
                int level=new RienState{Done=i}.Level;
                if(channel.Released(level)!=(i==3 || i==6 || i==9) || channel.Released(level))
                    throw new InvalidOperationException("里恩解放提示触发时机不符 "+i);
            }
            for(int i=0;i<149;i++) channel.Released(3);
            if(channel.ClearAge!=-1 || new RienChannel().Released(3))
                throw new InvalidOperationException("里恩解放提示未复位");
            var ink=new RienInk();
            void Check(float a,float b)
            {
                if(Mathf.Abs(a-b)>.0001f) throw new InvalidOperationException("里恩换手衰减不符");
            }
            Check(ink.BeginHand(2),.70f);
            Check(ink.Blade(13),0);
            Check(ink.BeginHand(25),.225f);
            Check(ink.BeginHand(59),.15f);
            ink.EndHand();
            Check(ink.Blade(89),.46f);
            Check(ink.Blade(205),1f);
            Check(ink.Blade(223),.62f);
            Check(ink.Blade(247),.46f);
            float recovering=ink.Blade(335);
            if(recovering<=.46f || recovering>=1f)
                throw new InvalidOperationException("里恩连续墨声没有平滑恢复");
            Check(ink.Blade(451),1f);
        }
    }
}
