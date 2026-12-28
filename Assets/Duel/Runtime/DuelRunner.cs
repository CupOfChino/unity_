using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed class DuelRunner : MonoBehaviour
    {
        readonly List<ushort> tape = new List<ushort>(7200);
        Stage stage;
        DuelHud hud;
        Sparring bot;
        Match match;
        bool swap, training, pause, replay, debug, started, smoke, dummyAttack;
        int cursor;
        Key pending, held;
        double accumulator;
        float clock;
        RenderTexture target;
        const double Tick = 1.0/Fight.Rate;
        static readonly KeyCode[] Keyboard = { KeyCode.A, KeyCode.D, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.U, KeyCode.I };

        void Start()
        {
            Application.targetFrameRate=120;
            stage=new Stage(Camera.main,transform);
            hud=new DuelHud();
            Begin(false);
#if !UNITY_EDITOR
            string[] args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-duelSmoke");
            if(i>=0 && args.Length>i+1)
            {
                smoke=true; Application.runInBackground=true; AudioListener.volume=0;
                target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                Camera.main.targetTexture=target;
                StartCoroutine(Smoke(args[i+1]));
            }
#endif
        }

        void Begin(bool fromTape)
        {
            if(!fromTape) tape.Clear();
            match=Match.New(swap,training);
            bot=new Sparring(731);
            stage.Reset(); hud.Reset();
            pause=false; started=replay=fromTape; cursor=0;
            accumulator=0; pending=held=0; dummyAttack=false;
        }

        void Update()
        {
            if (!smoke)
            {
                Controls();
                if(!pause && !match.Over)
                {
                    clock+=Time.unscaledDeltaTime;
                    if(started)
                    {
                        accumulator+=Math.Min(.12,Time.unscaledDeltaTime);
                        while(accumulator>=Tick && !match.Over && !pause)
                        {
                            accumulator-=Tick;
                            Advance(held | pending);
                            pending=0;
                        }
                    }
                }
            }
            stage.Draw(match,clock);
        }

        void Controls()
        {
            if(Input.GetKeyDown(KeyCode.F1)) debug=!debug;
            if(Input.GetKeyDown(KeyCode.Tab)) { swap=!swap; Begin(false); }
            if(Input.GetKeyDown(KeyCode.F2)) { training=!training; Begin(false); }
            if(Input.GetKeyDown(KeyCode.R)) Begin(false);
            if(Input.GetKeyDown(KeyCode.F3) && tape.Count>0) Begin(!replay);
            if(Input.GetKeyDown(KeyCode.Escape)) { pause=!pause; pending=0; }
            if(pause || replay || match.Over) return;
            held=0;
            for(int i=0;i<Keyboard.Length;i++)
            {
                if(Input.GetKey(Keyboard[i])) held|=(Key)(1<<i);
                if(Input.GetKeyDown(Keyboard[i])) pending|=(Key)(1<<i);
            }
            if(training && Input.GetKeyDown(KeyCode.Space)) dummyAttack=true;
            if((held|pending)!=0 || dummyAttack) started=true;
        }

        void Advance(Key key)
        {
            Key cpu;
            if(replay)
            {
                if(cursor>=tape.Count) { pause=true; return; }
                ushort both=tape[cursor++];
                key=(Key)(both&255);
                cpu=(Key)(both>>8);
            }
            else
            {
                cpu=dummyAttack?Key.J:bot.Next(match);
                dummyAttack=false;
                tape.Add((ushort)((int)key|((int)cpu<<8)));
            }
            Step(key,cpu);
        }

        void Step(Key one, Key two)
        {
            var e=Fight.Step(ref match,one,two);
            stage.Tick(match,e);
            hud.Tick(match);
        }

        void OnApplicationFocus(bool active)
        {
            if(!active && started && !smoke) { pause=true; pending=0; }
        }

        void LateUpdate()
        {
            hud.Paint(match,stage,started,pause,replay,debug,held);
        }

        // A non-interactive player run exercises the actual render path and input tape.
        IEnumerator Smoke(string directory)
        {
            for(int i=0;i<5;i++) yield return null;
            yield return Capture(directory,"arena");
            started=true;
            for(int n=0;n<235;n++) Advance(n%54<30?Key.Right:Key.J);
            Match original=match;
            Begin(true);
            while(cursor<tape.Count && !match.Over) Advance(0);
            if(!original.Equals(match)) { Debug.LogError("Replay mismatch"); Application.Quit(5); yield break; }
            Begin(false);
            started=true;
            for(int n=0;n<12;n++) Step(Key.Left,Key.Right);
            yield return Capture(directory,"walk");
            for(int n=0;n<108;n++) Step(Key.Left,Key.Right);
            if(match.P1.X!=Fight.Left || match.P2.X!=Fight.Right) { Debug.LogError("Expected full arena span"); Application.Quit(11); yield break; }
            yield return Capture(directory,"distance");
            Begin(false); started=true;
            for(int n=0;n<7;n++) Step(Key.Right,Key.Left);
            if(match.P1.Running || match.P2.Running)
                { Debug.LogError("Tap launched a run"); Application.Quit(19); yield break; }
            yield return Capture(directory,"step");
            for(int n=0;n<13;n++) Step(Key.Right,Key.Left);
            if(!match.P1.Running || !match.P2.Running)
                { Debug.LogError("No sustained run"); Application.Quit(20); yield break; }
            yield return Capture(directory,"run");
            for(int n=0;n<10;n++) Step(Key.Right,Key.Left);
            if(match.P1.Stride!=0 || match.P2.Stride!=0 || match.P2.X-match.P1.X!=Fight.Gap)
                { Debug.LogError("Running on contact"); Application.Quit(21); yield break; }
            yield return Capture(directory,"stop");
            for(int n=0;n<10;n++) Step(Key.J,Key.J);
            if(match.P1.Future!=1) { Debug.LogError("No clash"); Application.Quit(7); yield break; }
            yield return Capture(directory,"clash");
            for(int n=0;n<12;n++) Step(0,0);
            if(match.P2.X-match.P1.X<625) { Debug.LogError("No rebound"); Application.Quit(12); yield break; }
            yield return Capture(directory,"rebound");
            for(int n=0;n<9;n++) Step(Key.J,Key.J);
            if(match.P1.Future!=2) { Debug.LogError("No return clash"); Application.Quit(13); yield break; }
            training=true; Begin(false); started=true;
            for(int n=0;n<5;n++) Step(Key.Right,0);
            yield return Capture(directory,"approach");
            for(int n=0;n<12;n++) Step(Key.Right|Key.Dodge,Key.K);
            if(!match.P1.Crossed || match.P1.X<=match.P2.X || match.P1.Hp!=1000 || match.P2.Spent)
                { Debug.LogError("No evade through attack"); Application.Quit(16); yield break; }
            yield return Capture(directory,"evade");
            for(int n=0;n<7;n++) Step(Key.J,0);
            if(!match.P1.Confirm) { Debug.LogError("No back counter"); Application.Quit(17); yield break; }
            yield return Capture(directory,"counter");
            Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            for(int n=0;n<25;n++) Advance(Key.J);
            if(match.P1.Skill!=Skill.Rise || match.P1.Combo!=2) { Debug.LogError("No rise"); Application.Quit(8); yield break; }
            yield return Capture(directory,"rise");
            Begin(false); started=true;
            for(int n=0;n<13;n++) Advance(Key.Right);
            for(int n=0;n<26;n++) Advance(Key.K);
            if(match.P2.Drift.Height<104 || match.P2.X-match.P1.X<645)
                { Debug.LogError("No launch"); Application.Quit(14); yield break; }
            yield return Capture(directory,"launch");
            for(int n=0;n<4;n++) Advance(Key.K);
            if(!match.P1.Chasing || match.P1.X<2210 || match.P2.X-match.P1.X>540)
                { Debug.LogError("No pursuit"); Application.Quit(15); yield break; }
            yield return Capture(directory,"chase");
            for(int n=0;n<8;n++) Advance(Key.K);
            yield return Capture(directory,"pierce");
            Begin(false); started=true;
            for(int n=0;n<48 && match.P2.X-match.P1.X>Fight.Gap;n++) Advance(Key.Right);
            dummyAttack=true;
            for(int n=0;n<10;n++) Advance(Key.J);
            if(match.P1.Future!=1) { Debug.LogError("Training clash missing"); Application.Quit(9); yield break; }
            debug=true;
            yield return Capture(directory,"practice");
            debug=false;
            swap=true; training=true; Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            for(int n=0;n<80 && match.Stop!=14;n++) Advance(Key.K);
            if(match.Stop!=14) { Debug.LogError("No kick"); Application.Quit(6); yield break; }
            for(int n=0;n<5;n++) Advance(0);
            yield return Capture(directory,"kick");
            for(int n=0;n<18;n++) Advance(0);
            yield return Capture(directory,"kickflight");
            Begin(false); started=true;
            for(int n=0;n<100;n++) Step(Key.Right,Key.Right);
            if(match.P2.X!=Fight.Right || match.P2.Stride!=0 || match.P1.Running)
                { Debug.LogError("Moving at wall"); Application.Quit(18); yield break; }
            yield return Capture(directory,"wall");
            for(int n=0;n<50;n++) Advance(0);
            Debug.Log("[Duel] Render, replay, clash, rebound, pass, counter, launch, chase and kick smoke complete");
            Application.Quit(0);
        }
        IEnumerator Capture(string directory,string label)
        {
            stage.Draw(match,clock);
            yield return null;
            yield return new WaitForEndOfFrame();
            Debug.Log("[Duel] Capturing "+label+" "+Screen.width+"x"+Screen.height);
            Canvas.ForceUpdateCanvases();
            Camera.main.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=target;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            frame.Apply();
            RenderTexture.active=previous;
            byte[] png=frame.EncodeToPNG();
            if(png.Length<35000) { Debug.LogError("Empty render"); Application.Quit(10); yield break; }
            File.WriteAllBytes(Path.Combine(directory,label+".png"),png);
            Destroy(frame);
        }
    }
}
