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

        // DUL2 is a single file prefix. Legacy showcases used headerless pairs of bytes.
        public static bool ReadWideHeader(BinaryReader reader)
        {
            if(reader.ReadUInt32()==0x324C5544) return true;
            reader.BaseStream.Position-=4;
            return false;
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
            smoke=true;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Time.captureFramerate=Fight.Rate;
            target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            Camera.main.targetTexture=target;
            int pipe=Array.IndexOf(args,"-duelVideoPipe");
            StartCoroutine(Showcase(args[i+1],pipe>=0 && pipe+1<args.Length?args[pipe+1]:null));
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

        static Strategy Seat(string name,Role role)
        {
            foreach(var strategy in Strategies.All)
                if(strategy.Name==name && (!strategy.FixedRole.HasValue || strategy.FixedRole==role))
                    return strategy;
            throw new InvalidDataException("Unknown strategy or wrong fighter: "+name);
        }

        IEnumerator Showcase(string dir,string pipe)
        {
            started=true;
            var screen=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            var pixels=new byte[target.width*target.height*3];
            var end=new WaitForEndOfFrame();
            yield return null;
            AudioListener.volume=0;
            Debug.Log($"[Showcase] {target.width}x{target.height} audio 48000 Hz x 2");
            int frame=0;
            using var reader=new BinaryReader(File.OpenRead(Path.Combine(dir,"inputs.bin")));
            using var video=VideoSink(dir,pipe);
            using var audio=new FileStream(Path.Combine(dir,"audio.f32"),FileMode.CreateNew,FileAccess.Write);
            var mixer=new FrameAudio();
            stage.Voice.ExportSound=mixer.Add;
            try
            {
                bool wide=DuelInput.ReadWideHeader(reader);
                string seats=Path.Combine(dir,"lineups.tsv");
                var lineups=File.Exists(seats)?File.ReadAllLines(seats):null;
                int scene=0;
                while(reader.BaseStream.Position<reader.BaseStream.Length)
                {
                    // At scene boundaries only set seats, positions, gauges and arena.
                    // All movement, form changes and damage must originate from live keys.
                    first=(Role)reader.ReadByte();
                    second=(Role)reader.ReadByte();
                    int x=reader.ReadUInt16(),y=reader.ReadUInt16();
                    int p=reader.ReadByte(),q=reader.ReadByte(),ticks=reader.ReadUInt16();
                    platforms=wide && reader.ReadBoolean();
                    // Old tapes need no sidecar. Named exhibition rounds display
                    // their authors and key flashes without calling the bots again.
                    if(lineups!=null)
                    {
                        if(scene>=lineups.Length) throw new InvalidDataException("Missing lineup");
                        var pair=lineups[scene++].Split('\t');
                        if(pair.Length!=2) throw new InvalidDataException("Expected two strategy names");
                        strategies.SetLineup(new StrategyPlan(Seat(pair[0],first),first,Seat(pair[1],second),second));
                    }
                    Begin(lineups!=null);
                    mixer.Reset();
                    started=true;
                    match.P1.X=x; match.P2.X=y;
                    match.P1.Power=p; match.P2.Power=q;
                    hud.Reset(match);
                    for(int i=0;i<ticks;i++)
                    {
                        var keys=DuelInput.Read(reader,wide);
                        held=keys.One;
                        Step(keys.One,keys.Two);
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
                if(lineups!=null && scene!=lineups.Length) throw new InvalidDataException("Unused lineup");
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
