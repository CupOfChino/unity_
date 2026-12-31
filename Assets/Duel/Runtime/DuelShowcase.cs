using System.IO;
using Duel.Core;
#if !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#endif

namespace Duel.View
{
    // Keep each player's complete logical mask on replay, including Jump and Down.
    public readonly struct DuelInput
    {
        public readonly Key One, Two;
        public DuelInput(Key one,Key two) { One=one; Two=two; }

        // DUL2 introduced wide input. DUL3 added opening armor, DUL4 updated
        // blood and energy, and DUL5 lets Rien cross through on a scythe finish.
        // DUL6 adds interrupt levels and revised weapon windups. DUL7 grades Furioso resistance.
        // DUL8 reduces Wound's incoming damage reduction from 10% to 5%.
        // DUL9 adds super rushes, defended links, full opening armor and paired scythe recovery.
        public static bool ReadWideHeader(BinaryReader reader) => ReadWideHeader(reader,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules)
            => ReadWideHeader(reader,out legacyRules,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons,out bool legacyFurioso)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,out legacyWound,out _);
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,out legacyWound,out legacyFinales,out _);
        // DULA uses the DUL9 rules and stores a UInt32 draw seed after each arena flag.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,out legacyWound,out legacyFinales,out seeded,out _);
        // DULB keeps the seed layout and permits a proactive pass to unlock Rabbit.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,out bool legacyRabbit)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out _);
        // DULC shortens only Furioso's last recovery. DUL9 through DULB keep the original paired recovery.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out _);
        // DULD expands arena IDs and records the new movement, dodge and ground J rules.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,out _);
        // DULE changes the ninja's air links. Arena IDs and the binary layout stay as in DULD.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,out legacyBladeFlow,out _);
        // DULF delays a successful ninja finale's damage until the cut shatters.
        // The scene header and the input pairs keep the same binary layout.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out _);
        // DULG changes the ninja's third grounded J to a spinning slash, with no layout change.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out _);
        // DULH lets players walk and run through one another without changing the tape layout.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out legacyPushbox,out _);
        // DULI adds torso width to melee contacts and extends the ninja's ground attacks.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out legacyPushbox,out legacyBladeReach,out _);
        // DULJ stops passive stamina regeneration while guarding. The input layout is unchanged.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach,out bool legacyGuardRegen)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out legacyPushbox,out legacyBladeReach,
                out legacyGuardRegen,out _);
        // DULK gives manual movement persistent facing. Earlier tapes keep automatic facing.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach,out bool legacyGuardRegen,
            out bool legacyFacing)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out legacyPushbox,out legacyBladeReach,
                out legacyGuardRegen,out legacyFacing,out _);
        // DULL retains the same bytes. DULK and earlier use the original close-combo entry.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach,out bool legacyGuardRegen,
            out bool legacyFacing,out bool legacyDimension)
            => ReadWideHeader(reader,out legacyRules,out legacyBlood,out legacyScythe,out legacyWeapons,out legacyFurioso,
                out legacyWound,out legacyFinales,out seeded,out legacyRabbit,out legacyScythePose,out legacyMobility,
                out legacyBladeFlow,out legacySever,out legacyGroundSpin,out legacyPushbox,out legacyBladeReach,
                out legacyGuardRegen,out legacyFacing,out legacyDimension,out _);
        // DULM changes J timing at the sheath glint. Input masks and seed layout are unchanged.
        public static bool ReadWideHeader(BinaryReader reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
            out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
            out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,out bool legacySever,
            out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach,out bool legacyGuardRegen,
            out bool legacyFacing,out bool legacyDimension,out bool legacySheath)
        {
            uint header=reader.ReadUInt32();
            bool wide=(header&0x00FFFFFF)==0x004C5544;
            uint version=wide ? header>>24 : 0u;
            seeded=version>='A' && version<='M';
            legacySheath=version<'M';
            legacyDimension=version<'L';
            legacyFacing=version<'K';
            legacyGuardRegen=version<'J';
            legacyBladeReach=version<'I';
            legacyPushbox=version<'H';
            legacyGroundSpin=version<'G';
            legacySever=version<'F';
            legacyBladeFlow=version<'E';
            legacyMobility=version<'D';
            legacyScythePose=version<'C';
            legacyRabbit=version<'B';
            if(wide && !seeded && (version<'2' || version>'9'))
                throw new InvalidDataException("Unsupported DUL tape version byte "+version);
            if(!wide) reader.BaseStream.Position-=4;
            legacyRules=version<'3';
            legacyBlood=version<'4';
            legacyScythe=version<'5';
            legacyWeapons=version<'6';
            legacyFurioso=version<'7';
            legacyWound=version<'8';
            legacyFinales=version<'9';
            return wide;
        }
        public static DuelInput Read(BinaryReader reader,bool wide) => wide
            ? new DuelInput((Key)reader.ReadUInt16(),(Key)reader.ReadUInt16())
            : new DuelInput((Key)reader.ReadByte(),(Key)reader.ReadByte());
    }

#if !UNITY_EDITOR
    public sealed partial class DuelRunner
    {
        // Optional deterministic footage export. No external executable is launched by the game.
        bool BeginShowcase(string[] args)
        {
            int i=Array.IndexOf(args,"-duelShowcase");
            if(i<0 || i+1>=args.Length) return false;
            DuelTape source;
            try { source=new DuelTape(args[i+1],false); }
            catch(Exception e) { CupError(e); return true; }
            smoke=true;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Time.captureFramerate=Fight.Rate;
            target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            Camera.main.targetTexture=target;
            int pipe=Array.IndexOf(args,"-duelVideoPipe");
            StartCoroutine(Showcase(args[i+1],pipe>=0 && pipe+1<args.Length?args[pipe+1]:null,source));
            return true;
        }

        // A player can render faster than the audio device, and headless playback may
        // provide zero DSP samples. Mix the actual clip cues on the same 60 Hz clock.
        sealed class FrameAudio
        {
            const int Hz=48000, Samples=Hz/Fight.Rate;
            readonly List<(AudioClip clip,float gain,int age)> active=new List<(AudioClip,float,int)>();
            readonly Dictionary<AudioClip,float[]> cache=new Dictionary<AudioClip,float[]>();
            readonly float[] mix=new float[Samples*2];
            readonly byte[] bytes=new byte[Samples*2*sizeof(float)];
            public void Reset() => active.Clear();
            public void Add(AudioClip clip,float gain) => active.Add((clip,gain,0));
            bool Mix(AudioClip clip,float gain,int age)
            {
                if(!cache.TryGetValue(clip,out var raw))
                {
                    raw=new float[clip.samples*clip.channels];
                    if(!clip.GetData(raw,0)) throw new IOException("Unreadable sound "+clip.name);
                    cache.Add(clip,raw);
                }
                int channels=clip.channels;
                for(int i=0;i<Samples;i++)
                {
                    double source=((long)age*Samples+i)*clip.frequency/(double)Hz;
                    int sample=(int)source;
                    if(sample>=clip.samples) return false;
                    for(int c=0;c<2;c++)
                    {
                        int k=sample*channels+c%channels;
                        int next=sample+1<clip.samples?k+channels:k;
                        mix[2*i+c]+=gain*Mathf.Lerp(raw[k],raw[next],(float)(source-sample));
                    }
                }
                return true;
            }
            public void Write(Stream stream,VoiceDirector voice)
            {
                Array.Clear(mix,0,mix.Length);
                for(int i=active.Count-1;i>=0;i--)
                {
                    var s=active[i];
                    if(Mix(s.clip,s.gain*voice.EffectsGain,s.age)) active[i]=(s.clip,s.gain,s.age+1);
                    else active.RemoveAt(i);
                }
                if(voice.Spoken) Mix(voice.Spoken,voice.SpeechGain,voice.SpeechFrame);
                Buffer.BlockCopy(mix,0,bytes,0,bytes.Length);
                stream.Write(bytes,0,bytes.Length);
            }
        }

        // Optional local encoder hand-off. Keep the original RGB file output for
        // ordinary captures. No executable or shell command is run by the player.
        static Stream VideoSink(string dir,string pipe)
        {
#if UNITY_STANDALONE_WIN
            if(!string.IsNullOrEmpty(pipe))
            {
                var stream=new System.IO.Pipes.NamedPipeClientStream(".",pipe,System.IO.Pipes.PipeDirection.Out);
                try { stream.Connect(15000); return stream; }
                catch { stream.Dispose(); throw; }
            }
#endif
            return new FileStream(Path.Combine(dir,"video.rgb"),FileMode.CreateNew,FileAccess.Write);
        }

        IEnumerator Showcase(string dir,string pipe,DuelTape source)
        {
            using var scenes=source;
            started=true;
            var screen=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            var pixels=new byte[target.width*target.height*3];
            var end=new WaitForEndOfFrame();
            yield return null;
            AudioListener.volume=0;
            Debug.Log($"[Showcase] {target.width}x{target.height} audio 48000 Hz x 2");
            int frame=0;
            var keys=new List<DuelInput>();
            using var video=VideoSink(dir,pipe);
            using var audio=new FileStream(Path.Combine(dir,"audio.f32"),FileMode.CreateNew,FileAccess.Write);
            var mixer=new FrameAudio();
            stage.Voice.ExportSound=mixer.Add;
            try
            {
                for(int scene=1;scene<=scenes.Count;scene++)
                {
                    var start=scenes.Read(scene,keys,out var plan);
                    strategies.SetLineup(plan);
                    Begin(true,start);
                    replay=plan!=null;
                    mixer.Reset();
                    foreach(var input in keys)
                    {
                        held=input.One;
                        Step(input.One,input.Two);
                        clock=frame/(float)Fight.Rate;
                        stage.Draw(match,clock);
                        yield return end;
                        Canvas.ForceUpdateCanvases();
                        Camera.main.Render();
                        var before=RenderTexture.active;
                        RenderTexture.active=target;
                        screen.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                        RenderTexture.active=before;
                        screen.GetRawTextureData<byte>().CopyTo(pixels);
                        video.Write(pixels,0,pixels.Length);
                        mixer.Write(audio,stage.Voice);
                        if(++frame%300==0) Debug.Log("[Showcase] frames "+frame);
                    }
                }
                Debug.Log("[Showcase] complete "+frame);
            }
            finally
            {
                stage.Voice.ExportSound=null;
                Time.captureFramerate=0;
                Destroy(screen);
            }
            Application.Quit();
        }
    }
#endif
}
