using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelRunner : MonoBehaviour
    {
        readonly List<DuelInput> tape = new List<DuelInput>(7200);
        byte arenaId=1;
        Stage stage;
        DuelHud hud;
        readonly StrategyMenu strategies=new StrategyMenu();
        readonly StrategyViews views=new StrategyViews();
        IDuelStrategy leftBot, rightBot;
        Match match;
        Role first=Role.Val, second=Role.Verg;
        bool stock, training, pause, replay, debug, started, smoke, dummyAttack;
        int cursor;
        uint openingSeed;
        bool guideHeld, fixture;
        bool exportingShowcase=false;
        Key pending, held;
        double accumulator;
        float clock;
        RenderTexture target;
        const double Tick = 1.0/Fight.Rate;
        BindingMenu bindings;
        static readonly Func<KeyCode,bool> IsHeld=Input.GetKey, WasPressed=Input.GetKeyDown;
        Key waitForRelease;
        bool waitForDummy;

        void OnDestroy()
        {
            hud?.DisposeSelector();
            stage?.DisposeHeart();
            cup?.Dispose();
        }

        void Start()
        {
            FighterPack.LoadAll();
#if !UNITY_EDITOR
            string[] args=Environment.GetCommandLineArgs();
            if(CheckCup(args)) return;
            // An optional fixture exercises third-party content in a smoke run only.
            if(Array.IndexOf(args,"-duelSmoke")>=0 && File.Exists("Tools/FighterExample.json") &&
                Roster.Next(Role.Ninja)==Role.Val)
            {
                FighterPack.Install(File.ReadAllText("Tools/FighterExample.json"));
                fixture=true;
            }
#endif
            Application.targetFrameRate=120;
            stage=new Stage(Camera.main,transform);
            bindings=new BindingMenu(DuelBindings.Load());
            hud=new DuelHud(bindings,strategies);
#if !UNITY_EDITOR
            if(BeginCup(args)) return;
#endif
            Begin(false);
#if !UNITY_EDITOR
            if(BeginShowcase(args))
            {
                exportingShowcase=true;
                stage.PlayerFocus=Array.IndexOf(args,"-duelFocus")>=0;
                return;
            }
            int i=Array.IndexOf(args,"-duelSmoke");
            if(i>=0 && args.Length>i+1)
            {
                smoke=true; Application.runInBackground=true; AudioListener.volume=0;
                target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                Camera.main.targetTexture=target;
                StartCoroutine(Smoke(args[i+1]));
                return;
            }
#endif
            OpenPicker(true);
        }

        void OpenPicker(bool home=false,int seat=0)
        {
            ClearInput();
            pause=true;
            strategies.Open(home,first,second,training,arenaId,seat);
        }

        void CommitPicker()
        {
            first=strategies.Roles[0];
            second=strategies.Roles[1];
            arenaId=strategies.ArenaId;
            training=strategies.Current==StrategyMenu.Mode.Training;
            stock=false;
            Begin(false);
        }

        void Begin(bool fromTape,Match? opening=null)
        {
            if(!fromTape) tape.Clear();
            var plan=strategies.Active;
            match=opening ?? Match.New(plan?.First ?? first,plan?.Second ?? second,training);
            if(!opening.HasValue)
            {
                match.Arena=arenaId;
                if(match.P1.IsRien || match.P2.IsRien || match.P1.IsNinja || match.P2.IsNinja)
                {
                    // F3 must use the same draws as the original match.
                    if(!fromTape) openingSeed=unchecked((uint)Guid.NewGuid().GetHashCode());
                    match.SeedRien(openingSeed);
                }
            }
            if(training && stock)
            {
                match.P1.EnergyUnits=Fight.EnergyCapacity;
                if(match.P1.IsRien) match.P1.R.Mask=511;
            }
            leftBot=rightBot=null;
            if(!fromTape && (!training || plan!=null))
            {
                if(plan?.Left!=null) leftBot=plan.Left.Create();
                rightBot=(plan?.Right ?? Strategies.Computer).Create();
            }
            stage.Reset(fromTape && !opening.HasValue); hud.Reset(match);
            pause=false; replay=fromTape; started=replay || leftBot!=null; cursor=0;
            accumulator=0; ClearInput();
        }

        void Update()
        {
            // The showcase coroutine draws each recorded tick itself.
            if(exportingShowcase) return;
            if (!smoke)
            {
                if(cup!=null) CupControls();
                else Controls();
                if(!enabled) return;
                stage.Voice.Pause(pause);
                if(!pause && match.Over)
                {
                    accumulator+=Time.unscaledDeltaTime;
                    while(accumulator>=Tick)
                    {
                        accumulator-=Tick;
                        stage.Voice.Tail();
                        if(cup!=null && hud.CupRound<cup.Count && ++cursor>=tape.Count)
                        {
                            PlayCupRound(hud.CupRound+1);
                            if(!enabled) return;
                            break;
                        }
                    }
                }
                else if(!pause && !match.Over)
                {
                    clock+=Time.unscaledDeltaTime;
                    if(started)
                    {
                        accumulator+=Math.Min(.12,Time.unscaledDeltaTime);
                        while(accumulator>=Tick && !match.Over && !pause)
                        {
                            accumulator-=Tick;
                            Key input=held | pending;
                            if(!replay && leftBot==null && input!=Key.None) input|=Key.ManualMove;
                            Advance(input);
                            pending=0;
                        }
                    }
                }
            }
            stage.PlayerFocus=!smoke && cup==null && !replay && leftBot==null && !strategies.Visible;
            stage.Draw(match,clock);
        }

        void ClearInput()
        {
            pending=held=0;
            dummyAttack=guideHeld=false;
        }

        void BeginSelected()
        {
            training=stock=false;
            Begin(false);
        }

        void SuppressMenuKeys()
        {
            waitForRelease=bindings.Active.Combat(IsHeld);
            waitForDummy=IsHeld(bindings.Active[DuelAction.Dummy]);
        }

        bool pausedBeforeGuide;
        void CloseBladeGuide()
        {
            hud.GuidePage=-1;
            pause=pausedBeforeGuide;
            ClearInput();
            SuppressMenuKeys();
        }

        bool BladeGuideInput()
        {
            if(hud.GuidePage>=0)
            {
                if(WasPressed(KeyCode.Escape) || WasPressed(hud.GuideKey))CloseBladeGuide();
                else if(WasPressed(KeyCode.LeftArrow))
                    hud.GuidePage=(hud.GuidePage+DuelHud.BladeGuidePages-1)%DuelHud.BladeGuidePages;
                else if(WasPressed(KeyCode.RightArrow))
                    hud.GuidePage=(hud.GuidePage+1)%DuelHud.BladeGuidePages;
                else if(Input.GetMouseButtonDown(0))
                {
                    var p=hud.Pointer;
                    if(p.y>=51 && p.y<=122 && p.x>=598 && p.x<1507)
                        hud.GuidePage=(int)((p.x-598)/303);
                    if(p.y>=796 && p.y<=866 && p.x>=1030)CloseBladeGuide();
                }
                return true;
            }
            if(!match.P1.IsNinja && !match.P2.IsNinja)return false;
            if(!WasPressed(hud.GuideKey) && !((pause || match.Over) && Input.GetMouseButtonDown(0)
                && DuelHud.GuideEntry.Contains(hud.Pointer)))return false;
            pausedBeforeGuide=pause;
            pause=true;
            hud.GuidePage=0;
            ClearInput();
            return true;
        }

        void Controls()
        {
            if(bindings.Visible)
            {
                bindings.Poll(hud.Pointer);
                if(!bindings.Visible) SuppressMenuKeys();
                return;
            }
            if(strategies.Visible)
            {
                if(!strategies.AskExit && (WasPressed(KeyCode.F1) ||
                   Input.GetMouseButtonDown(0) && StrategyMenu.Settings.Contains(hud.Pointer)))
                    bindings.Open(hud.Pointer);
                else if(strategies.Poll(hud.Pointer)) CommitPicker();
                if(strategies.ExitRequested)
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
                if(!strategies.Visible)SuppressMenuKeys();
                return;
            }
            if(BladeGuideInput())return;
            if(WasPressed(KeyCode.Escape))
            {
                pause=!pause;
                ClearInput();
                return;
            }
            if((pause || match.Over) && ((pause && WasPressed(KeyCode.RightArrow)) ||
                (Input.GetMouseButtonDown(0) && StrategyMenu.Entry.Contains(hud.Pointer))))
            {
                OpenPicker();
                return;
            }
            if((pause || match.Over) && ((pause && (WasPressed(KeyCode.Return) || WasPressed(KeyCode.KeypadEnter))) ||
                (Input.GetMouseButtonDown(0) && BindingMenu.Entry.Contains(hud.Pointer))))
            {
                ClearInput();
                pause=true;
                bindings.Open(hud.Pointer);
                return;
            }

            var layout=bindings.Active;
            if(WasPressed(layout[DuelAction.Debug])) debug=!debug;
            if(WasPressed(layout[DuelAction.Arena])) { arenaId=StrategyMenu.NextArena(arenaId); Begin(false); return; }
            // A role-specific strategy must never inherit the ordinary role rotation.
            if(strategies.Active==null)
            {
                if(WasPressed(layout[DuelAction.Swap])) { (first,second)=(second,first); Begin(false); }
                if(WasPressed(layout[DuelAction.Player]) || WasPressed(layout[DuelAction.Opponent]))
                {
                    OpenPicker(false,WasPressed(layout[DuelAction.Player])?0:1);
                    strategies.StepRole(1);
                    return;
                }
            }
            if(training && WasPressed(layout[DuelAction.Charge])) { stock=true; Begin(false); }
            if(WasPressed(layout[DuelAction.Training]))
            {
                strategies.Leave();
                training=!training; stock=false; Begin(false);
            }
            if(WasPressed(layout[DuelAction.Restart])) Begin(false);
            if(WasPressed(layout[DuelAction.Replay]) && tape.Count>0) Begin(!replay);
            if(pause || replay || match.Over || leftBot!=null) return;

            var down=layout.Combat(WasPressed);
            held=layout.Combat(IsHeld);
            waitForRelease&=held & ~down;
            held&=~waitForRelease;
            pending|=down;
            var dummy=layout[DuelAction.Dummy];
            waitForDummy=waitForDummy && IsHeld(dummy) && !WasPressed(dummy);
            guideHeld=training && rightBot==null && !waitForDummy && IsHeld(dummy);
            if(training && rightBot==null && WasPressed(dummy)) dummyAttack=true;
            if((held|pending)!=0 || dummyAttack) started=true;
        }

        // Tapping the dummy key sends one light. Holding it follows a six-hit route;
        // record every actual dummy input so that replay needs no special cases.
        static readonly Key[] Drill={Key.J,Key.K,Key.J,Key.L,Key.J,Key.K};
        Key DummyKey()
        {
            if(dummyAttack) return Key.J;
            var f=match.P2;
            if(!guideHeld || !f.Attacking || f.Move.Ender || f.Combo>=Drill.Length) return 0;
            return Drill[f.Combo];
        }

        void Advance(Key key)
        {
            Key cpu;
            if(replay)
            {
                if(cursor>=tape.Count) { pause=true; return; }
                var both=tape[cursor++];
                key=both.One;
                cpu=both.Two;
            }
            else
            {
                if(training && rightBot==null) cpu=DummyKey();
                else
                {
                    views.Read(match,out var left,out var right);
                    if(leftBot!=null) key=leftBot.Next(left);
                    cpu=rightBot.Next(right);
                }
                dummyAttack=false;
                tape.Add(new DuelInput(key,cpu));
            }
            Step(key,cpu);
        }

        void Step(Key one, Key two)
        {
            var e=Fight.Step(ref match,one,two);
            stage.Tick(match,e);
            hud.Tick(match,one,two,e);
        }

        void OnApplicationFocus(bool active)
        {
            if(active || smoke || bindings==null) return;
            bindings.StopRecording();
            if(started || bindings.Visible) { pause=true; ClearInput(); }
        }

        void LateUpdate()
        {
            hud.Paint(match,stage,started,pause,replay,debug,held,!smoke);
        }

        // A non-interactive player run exercises the actual render path and input tape.
        IEnumerator Smoke(string directory)
        {
            for(int i=0;i<5;i++) yield return null;
            OpenPicker(true);
            yield return Capture(directory,"select");
            // Use the selector itself to check both orientations and the wide idle sprite.
            void OtherSeat()=>strategies.Handle(KeyCode.Tab,Vector2.zero,false);
            strategies.StepRole(1);
            OtherSeat();
            strategies.StepRole(-1);
            yield return Capture(directory,"selectReverse");
            strategies.StepRole(1);
            OtherSeat();
            strategies.StepRole(2);
            yield return Capture(directory,"selectNinja");
            OtherSeat();
            strategies.StepRole(2);
            yield return Capture(directory,"selectNinjaMirror");
            strategies.StepRole(-2);
            OtherSeat();
            strategies.StepRole(-3);
            strategies.Handle(KeyCode.Return,Vector2.zero,false);
            strategies.Handle(KeyCode.RightArrow,Vector2.zero,false);
            yield return Capture(directory,"selectRien");
            strategies.Handle(KeyCode.Return,Vector2.zero,false);
            yield return Capture(directory,"selectReady");
            if(!strategies.Handle(KeyCode.Return,Vector2.zero,false))
                { Debug.LogError("Missing final confirmation"); Application.Quit(68); yield break; }
            CommitPicker();
            if(match.P2.Role!=Role.Rien || match.Frame!=0 || started)
                { Debug.LogError("Wrong selected lineup"); Application.Quit(69); yield break; }
            // A new selection must start the requested mode, without stale charge or bots.
            bool Confirm()=>strategies.Handle(KeyCode.Return,Vector2.zero,false);
            bool StartDraft()=>!Confirm() && !Confirm() && Confirm();
            OpenPicker();
            strategies.Handle(KeyCode.E,Vector2.zero,false);
            strategies.Handle(KeyCode.RightArrow,Vector2.zero,false);
            strategies.Handle(KeyCode.RightArrow,Vector2.zero,false);
            strategies.Handle(KeyCode.PageDown,Vector2.zero,false);
            yield return Capture(directory,"selectMirror");
            if(!StartDraft()) { Debug.LogError("Training confirmation"); Application.Quit(70); yield break; }
            CommitPicker();
            if(!match.Training || !match.P1.IsRien || !match.P2.IsRien || started || rightBot!=null || leftBot!=null)
                { Debug.LogError("Training selection"); Application.Quit(71); yield break; }

            stock=true; Begin(false);
            OpenPicker();
            strategies.Handle(KeyCode.E,Vector2.zero,false);
            strategies.Handle(KeyCode.LeftArrow,Vector2.zero,false);
            strategies.Handle(KeyCode.PageUp,Vector2.zero,false);
            yield return Capture(directory,"selectWatch");
            if(!StartDraft()) { Debug.LogError("Watch confirmation"); Application.Quit(72); yield break; }
            CommitPicker();
            if(match.Training || match.P1.Power!=0 || match.P1.Role!=Role.Verg || !started || leftBot==null || rightBot==null)
                { Debug.LogError("Spectator selection"); Application.Quit(73); yield break; }
            if(fixture)
            {
                OpenPicker(false,1);
                strategies.Handle(KeyCode.RightArrow,Vector2.zero,false);
                if(strategies.Roles[1]==Role.Ninja)
                    strategies.Handle(KeyCode.RightArrow,Vector2.zero,false);
                yield return Capture(directory,"selectCard");
                strategies.Handle(KeyCode.Escape,Vector2.zero,false);
            }
            if(StrategyMenu.Operators.Count>Strategies.All.Count)
            {
                // Exercise the actual compiled local pilots, with no dependency on specific authors.
                var pilots=StrategyMenu.Operators;
                void SelectPilot(int index)
                {
                    for(int n=0;n<pilots.Count && strategies.Bots[strategies.Seat]!=pilots[index];n++)
                        strategies.Handle(KeyCode.DownArrow,Vector2.zero,false);
                }
                OpenPicker();
                SelectPilot(Strategies.All.Count);
                strategies.Handle(KeyCode.Tab,Vector2.zero,false);
                SelectPilot(pilots.Count-1);
                yield return Capture(directory,"selectLocal");
                if(!StartDraft()) { Debug.LogError("Local spectator lock"); Application.Quit(75); yield break; }
                CommitPicker();
                if(leftBot==null || rightBot==null || strategies.Active.Left!=pilots[Strategies.All.Count] ||
                    strategies.Active.Right!=pilots[pilots.Count-1])
                    { Debug.LogError("Local pilots lost"); Application.Quit(76); yield break; }
                for(int n=0;n<180;n++) Advance(0);
                OpenPicker();
                strategies.Handle(KeyCode.E,Vector2.zero,false);
                strategies.Handle(KeyCode.Tab,Vector2.zero,false);
                SelectPilot(Mathf.Min(Strategies.All.Count+1,pilots.Count-1));
                yield return Capture(directory,"challengeLocal");
                if(!StartDraft()) { Debug.LogError("Local challenge lock"); Application.Quit(77); yield break; }
                CommitPicker();
                if(started || leftBot!=null || rightBot==null || strategies.Active==null)
                    { Debug.LogError("Local challenge lost"); Application.Quit(78); yield break; }
                for(int n=0;n<180;n++)Advance(Key.Right);
                OpenPicker();
                strategies.Handle(KeyCode.E,Vector2.zero,false);
                strategies.Handle(KeyCode.Tab,Vector2.zero,false);
                strategies.Handle(KeyCode.DownArrow,Vector2.zero,false);
                yield return Capture(directory,"advancedTraining");
                if(!StartDraft()) { Debug.LogError("Trainer confirmation"); Application.Quit(79); yield break; }
                CommitPicker();
                stock=true; Begin(false);
                if(!training || leftBot!=null || rightBot==null || strategies.Active?.Right!=Strategies.Advanced[0] ||
                    match.P1.EnergyUnits!=Fight.EnergyCapacity)
                    { Debug.LogError("Trainer lost"); Application.Quit(79); yield break; }
                for(int n=0;n<180;n++)Advance(Key.Right);
                var trained=match;
                Begin(true);
                for(int n=0;n<180;n++)Advance(0);
                if(!match.Equals(trained)) { Debug.LogError("Trainer tape"); Application.Quit(79); yield break; }
                stock=training=false;
                Debug.Log("[Duel] Local operators passed: watch and challenge");
            }
            strategies.Leave();
            first=second=Role.Ninja;
            Begin(false);
            yield return Capture(directory,"arenaNinjaMirror");
            first=Role.Val; second=Role.Verg;
            Begin(false);
            yield return Capture(directory,"arena");
            // Exercise portraits using only the public examples. Tapes never need entrant code.
            Strategy Example(string id, Role role) =>
                new Strategy(id,role,role==Role.Val?Strategies.Dragon.Create:Strategies.Computer.Create,
                    DuelTape.Seat(id,role).Portrait);
            strategies.SetLineup(new StrategyPlan(Example("DotVal",Role.Val),Role.Val,Example("CatVerg",Role.Verg),Role.Verg));
            BeginSelected();
            yield return Capture(directory,"operators");
            strategies.Open(false,first,second,training,arenaId);
            yield return Capture(directory,"operatorMenu");
            strategies.Handle(KeyCode.Escape,hud.Pointer,false);
            for(int n=0;n<180;n++) Advance(0);
            var duel=match;
            int recorded=tape.Count;
            var livePlan=strategies.Active;
            OpenPicker();
            strategies.Handle(KeyCode.Q,Vector2.zero,false);
            strategies.Handle(KeyCode.F7,Vector2.zero,false);
            Confirm();
            strategies.Handle(KeyCode.Escape,Vector2.zero,false);
            strategies.Handle(KeyCode.Escape,Vector2.zero,false);
            if(strategies.Visible || strategies.Active!=livePlan || !duel.Equals(match) ||
                tape.Count!=recorded || !pause || training || arenaId!=1)
                { Debug.LogError("Cancel lost the paused match"); Application.Quit(74); yield break; }
            Debug.Log("[Duel] Selector OK: confirm, training mirror, watch, cancel and retain tape");
            Begin(true);
            while(cursor<tape.Count) Advance(0);
            if(!duel.Equals(match) || leftBot!=null || rightBot!=null)
                { Debug.LogError("Strategy tape mismatch"); Application.Quit(63); yield break; }
            yield return Capture(directory,"operatorReplay");
            strategies.SetLineup(new StrategyPlan(Example("CatVal",Role.Val),Role.Val,Example("DotVal",Role.Val),Role.Val));
            BeginSelected();
            match.P1.X=2070; match.P2.X=1730;
            Step(Key.Jump,0);
            for(int n=0;n<21;n++) Step(0,0);
            yield return Capture(directory,"operatorSwap");
            strategies.SetLineup(new StrategyPlan(Example("CatVerg",Role.Verg),Role.Verg,Example("FishVerg",Role.Verg),Role.Verg));
            BeginSelected();
            yield return Capture(directory,"operatorFish");
            strategies.SetLineup(new StrategyPlan(Example("FishVal",Role.Val),Role.Val,Example("DotVal",Role.Val),Role.Val));
            BeginSelected();
            yield return Capture(directory,"operatorFishLeft");
            strategies.Leave();
            Begin(false);
            started=true;
            Step(Key.Jump,Key.Jump);
            for(int i=0;i<22;i++) Step(0,0);
            if(!match.P1.Airborne || match.P1.Y<=Fight.PlatformHeight)
                { Debug.LogError("Jump apex missing"); Application.Quit(57); yield break; }
            yield return Capture(directory,"jump");
            for(int i=0;i<33;i++) Step(0,0);
            if(!match.P1.OnPlatform || !match.P2.OnPlatform)
                { Debug.LogError("Missing platform landing"); Application.Quit(58); yield break; }
            yield return Capture(directory,"platform");
            Step(Key.Down,Key.Jump);
            for(int i=0;i<12;i++) Step(0,0);
            if(match.P1.Y>=Fight.PlatformHeight || match.P2.Y<=Fight.PlatformHeight)
                { Debug.LogError("Platform exit missing"); Application.Quit(59); yield break; }
            yield return Capture(directory,"platformExit");
            Begin(false); started=true;
            match.P1.X=1710; match.P2.X=2090;
            Step(Key.Jump,Key.Jump);
            for(int i=0;i<12;i++) Step(0,0);
            Step(Key.J,Key.J);
            for(int i=0;i<5;i++) Step(0,0);
            debug=true;
            yield return Capture(directory,"airBoxes");
            debug=false;
            Step(0,0);
            yield return Capture(directory,"airClash");
            arenaId=0;
            Begin(false);
            // Full, partially spent and low-health shields on the two mirrored bars.
            started=true;
            match.P2.Hp=1500;
            hud.Reset(match);
            yield return Capture(directory,"shieldHalfHp");
            match=Match.New(Role.Verg,Role.Verg);
            match.P1.Hp=1500; match.P1.Shield=300;
            match.P2.Hp=240; match.P2.Shield=0;
            hud.Reset(match);
            for(int n=0;n<PlatformEffects.ResupplyTime;n++) Step(0,Key.Special);
            if(match.P1.Shield!=300 || match.P2.Shield!=600)
                { Debug.LogError("Shield must use maximum HP"); Application.Quit(53); yield break; }
            yield return Capture(directory,"shieldLowHp");
            Begin(false); started=true;
            match.P1.Power=match.P2.Power=Fight.MaxPower;
            for(int n=0;n<51;n++) Step(0,0);
            yield return Capture(directory,"ready");
            Begin(false); started=true;
            match.P1.EnergyUnits=Fight.EnergyUnit*5/2; match.P2.EnergyUnits=Fight.EnergyUnit*7/4;
            match.P1.Hp=2279; match.P2.Hp=1590; match.P2.Shield=320;
            match.P1.Stamina=86; match.P2.Stamina=53;
            match.P1.Load=360; match.P2.Load=198;
            match.P1.Future=3; match.P1.AdvantageTime=200; match.P1.Eye=18; match.P1.Ammo=3;
            match.P2.Tremor=4; match.P2.TremorTime=180;
            match.P1.X=1510; match.P2.X=2150;
            match.Frame=365;
            hud.Reset(match);
            yield return Capture(directory,"energy");
            pause=true;
            yield return Capture(directory,"inspect");
            pause=false;
            // Both resources must fit above the longest grade and a live move label.
            match.P1.EnergyUnits=match.P2.EnergyUnits=Fight.EnergyCapacity;
            match.P1.Style.Earn(Style.MaxRank*Style.Step);
            match.P2.Style.Earn(Style.MaxRank*Style.Step);
            Step(Key.K,Key.J);
            yield return Capture(directory,"energyRank");
            Begin(false); started=true;
            match.P1.X=1620; match.P2.X=1840;
            Step(Key.K,Key.J);
            for(int n=0;n<6;n++) Step(0,0);
            if(!match.P1.ArmorSpent || !match.P1.Attacking || match.P1.Hp>=match.P1.MaxHp)
                { Debug.LogError("Light armor did not absorb the hit reaction"); Application.Quit(54); yield break; }
            yield return Capture(directory,"armor");
            Begin(false); started=true;
            match.P1.X=1620; match.P2.X=1840;
            match.P1.Power=Fight.MaxPower;
            Step(Key.Left|Key.J,0);
            for(int n=0;n<42;n++) Step(0,0);
            Step(0,Key.J);
            for(int n=0;n<6;n++) Step(0,0);
            if(match.P1.OpeningArmor!=11 || !match.P1.IsSuper || match.P1.Hp>=match.P1.MaxHp)
                { Debug.LogError("Execution opener did not brace"); Application.Quit(67); yield break; }
            yield return Capture(directory,"executionArmor");
            Begin(false);
            bindings.Open(hud.Pointer);
            yield return Capture(directory,"keyboard");
            bindings.Handle(KeyCode.Escape,hud.Pointer,false,null);
            if(fixture)
            {
                started=true;
                match=Match.New(Roster.Next(Role.Ninja),Role.Val,true);
                hud.Reset(match);
                match.P1.Power=Fight.MaxPower-Fight.PowerPerHit-2*Fight.HeavyPower-Fight.FinisherPower;
                match.P1.X=1620; match.P2.X=1840;
                match.P1.Face=1; match.P2.Face=-1;
                Step(Key.J,0);
                for(int n=0;n<115 && !match.P1.Free;n++)
                    Step(match.P1.Confirm && match.Stop==3?(match.P1.ManualStep==0?Key.J|Key.K:Key.K):0,0);
                if(!match.P1.Charged) { Debug.LogError("Pack gain"); Application.Quit(39); yield break; }
                for(int n=0;n<54;n++)Step(0,0);
                match.P1.X=1620; match.P2.X=1840; match.P1.Face=1;
                Step(Key.Left|Key.L,0);
                for(int n=0;n<18;n++)Step(0,0);
                if(match.Intro!=18 || match.P1.Power!=0) { Debug.LogError("Pack intro"); Application.Quit(40); yield break; }
                yield return Capture(directory,"extension");
                for(int n=0;n<160 && !match.P1.FullRoute;n++)
                    Step(match.P1.Confirm && match.Stop==3?Key.L:0,0);
                if(!match.P1.FullRoute) { Debug.LogError("Pack finisher"); Application.Quit(41); yield break; }
                Debug.Log("[Duel] Third fighter fixture passed");
                Begin(false);
            }
            arenaId=1;
            Begin(false); started=true;
            for(int n=0;n<235;n++) Advance(n==0?Key.Jump:n==48?Key.Down:n<54?0:n%54<30?Key.Right:Key.J|Key.Special);
            Match original=match;
            Begin(true);
            while(cursor<tape.Count && !match.Over) Advance(0);
            if(!original.Equals(match)) { Debug.LogError("Replay mismatch"); Application.Quit(5); yield break; }
            arenaId=0;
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
            for(int n=0;n<22 && match.P1.X<=match.P2.X;n++) Step(Key.Right,Key.Left);
            if(match.P1.Stride==0 || match.P2.Stride==0 || match.P1.X<=match.P2.X ||
                match.P1.Face!=-1 || match.P2.Face!=1)
                { Debug.LogError("Crossing interrupted the run"); Application.Quit(21); yield break; }
            yield return Capture(directory,"cross");
            // The clash starts at sword distance, independent of the stride
            // length or the side each fighter ended up on after crossing.
            Begin(false); started=true;
            match.P1.X=Fight.Width/2-Fight.Gap/2;
            match.P2.X=match.P1.X+Fight.Gap;
            Step(0,0);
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
            if(!match.P1.Crossed || match.P1.X<=match.P2.X || match.P1.Hp!=match.P1.MaxHp || match.P2.Spent)
                { Debug.LogError("No evade through attack"); Application.Quit(16); yield break; }
            yield return Capture(directory,"evade");
            while(match.Stop>0) Step(0,0);
            for(int n=0;n<7;n++) Step(Key.J,0);
            if(!match.P1.Confirm) { Debug.LogError("No back counter"); Application.Quit(17); yield break; }
            yield return Capture(directory,"counter");
            Begin(false); started=true;
            for(int n=0;n<14;n++) Step(Key.Right,0);
            for(int n=0;n<3;n++) Step(Key.K,Key.J);
            yield return Capture(directory,"feint");
            for(int n=0;n<4;n++) Step(Key.Right|Key.Dodge,0);
            if(!match.P1.Perfect || !match.P1.CancelledAttack || !match.P1.Crossed)
                { Debug.LogError("No shatter"); Application.Quit(30); yield break; }
            yield return Capture(directory,"echo");
            for(int n=0;n<7;n++) Step(0,0);
            yield return Capture(directory,"shatter");
            for(int n=0;n<8;n++) Step(n==1?Key.J:0,0);
            yield return Capture(directory,"shards");
            for(int n=0;n<35 && match.P1.Combo<2;n++) Step(match.P1.Combo==1?Key.J:0,0);
            if(match.P1.Skill!=Skill.Rabbit || !match.P1.FullRoute)
                { Debug.LogError("Missing rabbit"); Application.Quit(32); yield break; }
            yield return Capture(directory,"rabbit");
            Begin(false); started=true;
            while(match.P2.X-match.P1.X>375) Advance(Key.Right);
            Advance(Key.L);
            for(int n=1;n<=4;n++)
            {
                for(int j=0;j<48 && match.P1.Combo<n;j++)
                {
                    Advance(0);
                    if(match.P1.Skill==Skill.Elephant && match.P1.Age==10)yield return Capture(directory,"spin");
                }
                if(match.P1.Combo!=n || match.P1.ManualStep!=(n==1?0:n))
                    { Debug.LogError("Manual route lost"); Application.Quit(31); yield break; }
                for(int j=0;j<3;j++) Advance(0);
                yield return Capture(directory,"manual"+n);
                if(n<4) Advance(n==1 ? Key.L|Key.K : Key.L);
            }
            for(int j=0;j<12;j++) Advance(0);
            yield return Capture(directory,"wind");
            // Exercise the damage overlay on top of the stagger badge at the wall.
            Begin(false); started=true;
            match.P1.X=Fight.Right-235; match.P2.X=Fight.Right;
            match.P2.Load=match.P2.LoadLimit-10; match.P2.LoadQuiet=Fight.LoadDelay;
            for(int n=0;n<130 && !match.P2.Staggered;n++) Step(Key.L,0);
            if(!match.P2.Staggered || !match.P2.HotTremor || match.P2.Tremor!=2)
                { Debug.LogError("Missing hot burst on stagger"); Application.Quit(56); yield break; }
            for(int n=0;n<10;n++) Step(0,0);
            yield return Capture(directory,"hotStagger");
            Begin(false); started=true;
            Advance(Key.J|Key.Special);
            if(!match.P1.Boosted || match.P1.Ammo!=PlatformEffects.Magazine-1)
                { Debug.LogError("W attack missing"); Application.Quit(42); yield break; }
            yield return Capture(directory,"boost");
            for(int j=0;j<64 && !match.P1.Free;j++) Advance(0);
            for(int j=0;j<PlatformEffects.ReloadTime;j++)
            {
                Advance(Key.Left|Key.Special);
                if(j==PlatformEffects.ReloadTime/2) yield return Capture(directory,"supply");
            }
            if(match.P1.Ammo!=PlatformEffects.Magazine)
                { Debug.LogError("Moving reload missing"); Application.Quit(43); yield break; }
            yield return Capture(directory,"supplyFull");
            // The mirrored grip must stay readable even with the full-energy aura.
            Begin(false); started=true;
            match.P1.X=Fight.Right-300; match.P2.X=Fight.Left+300;
            match.P1.Ammo=1; match.P1.EnergyUnits=Fight.EnergyCapacity;
            hud.Reset(match);
            for(int j=0;j<PlatformEffects.ReloadTime/2;j++) Step(Key.Special,0);
            yield return Capture(directory,"supplyReady");
            for(int j=0;j<4;j++) Step(Key.Guard,0);
            if(match.P1.Ammo!=1 || match.P1.ResupplyTicks!=0)
                { Debug.LogError("Interrupted reload granted rounds"); Application.Quit(62); yield break; }
            yield return Capture(directory,"supplyCancel");
            foreach(var id in new[]{Role.Val,Role.Verg})
            for(var form=Roster.Get(id);form!=null;form=form.NextForm)
            foreach(var route in form.Routes)
            {
                if(route.Dodge) continue;
                Begin(false); started=true;
                match=Match.New(id==Role.Verg,true);
                match.P1.Transformed=form!=Roster.Get(id);
                hud.Reset(match);
                match.P1.X=1620; match.P2.X=1840;
                match.P1.Power=route.Super?Fight.MaxPower:0;
                if(route.Super) { match.P2.X=Fight.Right; match.P1.X=Fight.Right-230; }
                Key open=route.Direction==0 ? (route.Beats[0]==match.P1.Kit.Light?Key.J:route.Beats[0]==match.P1.Kit.Heavy?Key.K:Key.L)
                    : (route.Direction<0?Key.Left:Key.Right)|route.Button;
                Step(open,0);
                if(route.Shift)
                {
                    if(!match.P1.Transforming || match.Intro!=route.Intro)
                        { Debug.LogError("Transformation missing"); Application.Quit(44); yield break; }
                    for(int j=0;j<route.Intro;j++)
                    {
                        Step(0,0);
                        if(j==route.Intro/2) yield return Capture(directory,"baptism");
                    }
                    if(!match.P1.Transformed || match.P1.Kit!=form.NextForm || match.P1.EnergyUnits!=Fight.EnergyCapacity/2)
                        { Debug.LogError("Transformation incomplete"); Application.Quit(45); yield break; }
                    yield return Capture(directory,"transformed");
                    continue;
                }
                for(int j=0;j<310 && !(match.P1.FullRoute && match.P1.Confirm);j++)
                {
                    var key=match.P1.ManualStep<2 && route.Chord!=0?route.Chord:route.Button;
                    bool charging=match.P1.Skill==Skill.BloodBurst && match.P1.Age<match.P1.Move.Wind;
                    Step(charging || match.P1.Confirm && match.Stop==3?key:0,0);
                    if(charging && match.P1.ChargeTicks==15) yield return Capture(directory,"bloodcharge");
                    if(match.P1.Skill==Skill.Impale && match.P1.Age==11)yield return Capture(directory,"crossing");
                    if(match.P1.Skill==Skill.Impale && match.Stop==16)yield return Capture(directory,"stab");
                    if(match.P1.Skill==Skill.Execute && match.P1.Age==17)yield return Capture(directory,"fuse");
                    if(match.Intro==21)yield return Capture(directory,match.P1.Transformed?"funeralintro":"intro");
                    if(match.P1.IsSuper && match.P1.ManualStep==2 && match.Stop==8)
                        yield return Capture(directory,match.P1.Transformed?"funeralprompt":"prompt");
                }
                if(!match.P1.FullRoute || !match.P1.Confirm || match.P1.Manual!=route.Id)
                    { Debug.LogError("Missing route "+route.Id); Application.Quit(33); yield break; }
                for(int j=0;j<4;j++) Step(0,0);
                yield return Capture(directory,match.P1.Manual.ToString().ToLowerInvariant());
                if(route.Id==Route.Drown)
                {
                    match.Training=false;
                    for(int n=0;n<80 && !match.P2.Free;n++) Step(0,0);
                    int hp=match.P2.Hp;
                    Step(0,Key.J);
                    for(int n=0;n<24;n++) Step(0,0);
                    if(match.P2.Blind!=5 || match.P2.Hp!=hp-15)
                        { Debug.LogError("Blind blood on return swing"); Application.Quit(55); yield break; }
                    yield return Capture(directory,"blind");
                }
            }
            Begin(false); started=true;
            match=Match.New(true,true); hud.Reset(match); match.P1.X=1620; match.P2.X=1840;
            for(int j=0;j<14;j++) Step(j>=4?Key.Guard:0,Key.J);
            if(match.P1.Shield!=PlatformEffects.ShieldMax){ Debug.LogError("Parry must retain starting shield"); Application.Quit(34); yield break; }
            yield return Capture(directory,"shield");
            Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            for(int n=0;n<25;n++) Advance(Key.J);
            if(match.P1.Skill!=Skill.Rise || match.P1.Combo!=2) { Debug.LogError("No rise"); Application.Quit(8); yield break; }
            yield return Capture(directory,"rise");
            Begin(false); started=true;
            match.P1.X=1560; match.P2.X=1810;
            Step(Key.L,0);
            for(int n=0;n<24 && !match.P1.Confirm;n++) Step(0,0);
            Step(0,0);
            Step(Key.K|Key.L,0);
            if(Fight.QueuedLink(match.P1,match.P2)!=Skill.Thrust)
                { Debug.LogError("No manual link during freeze"); Application.Quit(55); yield break; }
            yield return Capture(directory,"link");
            for(int form=0;form<3;form++)
            {
                Begin(false); started=true;
                match=Match.New(form>0,true);
                match.P1.X=1570; match.P2.X=1810;
                match.P1.Transformed=form==2;
                hud.Reset(match);
                string tag=form==0?"cut":form==1?"scorch":"blood";
                Step(Key.J,0);
                Step(0,0); Step(0,0);
                yield return Capture(directory,tag+"Draw");
                for(int n=0;n<20 && !match.P1.Confirm;n++) Step(0,0);
                Step(0,0); Step(Key.J,0);
                if(Fight.QueuedLink(match.P1,match.P2)==Skill.None)
                    { Debug.LogError("No link for "+tag); Application.Quit(56); yield break; }
                yield return Capture(directory,tag+"Link");
            }
            Begin(false); started=true;
            for(int n=0;n<13;n++) Advance(Key.Right);
            for(int n=0;n<30 && !match.P1.Confirm;n++) Advance(Key.K);
            int launchFrames=match.Stop+9;
            for(int n=0;n<launchFrames;n++) Advance(Key.K);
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
            first=Role.Verg; second=Role.Val; training=true; Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            // Seed late-match pressure for the timeout and pursuit smoke cases only.
            match.P2.Load=match.P2.LoadLimit-65; match.P2.LoadQuiet=Fight.LoadDelay;
            for(int n=0;n<80 && match.Stop!=14;n++) Advance(Key.K);
            if(match.Stop!=14) { Debug.LogError("No kick"); Application.Quit(6); yield break; }
            for(int n=0;n<5;n++) Advance(0);
            yield return Capture(directory,"kick");
            for(int n=0;n<18;n++) Advance(0);
            yield return Capture(directory,"kickflight");
            for(int n=0;n<17;n++) Advance(0);
            if(!match.P2.Staggered) { Debug.LogError("No stagger"); Application.Quit(22); yield break; }
            yield return Capture(directory,"stagger");
            for(int n=0;n<60 && match.P2.Staggered;n++) Advance(0);
            if(match.P2.Protection!=Fight.SafeTime) { Debug.LogError("No timeout"); Application.Quit(28); yield break; }
            yield return Capture(directory,"protected");
            for(int n=0;n<4;n++) Advance(0);
            yield return Capture(directory,"visible");
            first=Role.Val; second=Role.Verg; Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            for(int n=0;n<12;n++) Advance(Key.K);
            for(int n=0;n<12;n++) Advance(Key.Dodge);
            if(match.P1.Mode!=Motion.Evade || match.P1.Stamina!=65)
                { Debug.LogError("No hit cancel"); Application.Quit(23); yield break; }
            yield return Capture(directory,"cancel");
            stock=true;
            Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            dummyAttack=guideHeld=true;
            for(int n=0;n<90 && !match.P1.CanEscape(match.P2);n++) Advance(0);
            if(!match.P1.CanEscape(match.P2)) { Debug.LogError("No window"); Application.Quit(24); yield break; }
            yield return Capture(directory,"window");
            for(int n=0;n<14;n++) Advance(n==0?Key.Guard:0);
            if(match.P1.EscapeReady || match.P1.EnergyUnits!=(Fight.MaxEnergy-Fight.EscapeCost)*Fight.EnergyUnit || match.P2.Mode!=Motion.Escape) { Debug.LogError("No escape"); Application.Quit(25); yield break; }
            yield return Capture(directory,"escape");
            for(int n=0;n<5;n++) Advance(0);
            yield return Capture(directory,"escapeFade");
            original=match;
            Begin(true);
            while(cursor<tape.Count) Advance(0);
            if(!original.Equals(match)) { Debug.LogError("Escape replay mismatch"); Application.Quit(26); yield break; }
            stock=false;
            Begin(false); started=true;
            while(match.P2.X-match.P1.X>235) Advance(Key.Right);
            match.P2.Load=match.P2.LoadLimit-100; match.P2.LoadQuiet=Fight.LoadDelay;
            for(int n=0;n<160 && !match.P2.Staggered;n++)
                Advance(Drill[Math.Min(5,match.P1.Combo)]);
            if(!match.P2.Staggered || match.P1.Style.Rank<4) { Debug.LogError("No graded finish"); Application.Quit(27); yield break; }
            for(int n=0;n<19;n++) Advance(0);
            yield return Capture(directory,"finish");
            for(int n=0;n<24 && !match.P1.Free;n++) Advance(0);
            Key direction=match.P1.X<match.P2.X?Key.Right:Key.Left;
            Advance(direction); Advance(0);
            for(int n=0;n<9;n++) Advance(direction);
            for(int n=0;n<16 && match.P2.Staggered;n++) Advance(Key.L);
            if(!match.P2.Invincible || match.P1.Combo!=7) { Debug.LogError("No follow-up"); Application.Quit(29); yield break; }
            for(int n=0;n<4;n++) Advance(0);
            yield return Capture(directory,"bonus");
            Begin(false); started=true;
            for(int n=0;n<100;n++) Step(Key.Right,Key.Right);
            if(match.P2.X!=Fight.Right || match.P2.Stride!=0 || match.P1.Running)
                { Debug.LogError("Moving at wall"); Application.Quit(18); yield break; }
            yield return Capture(directory,"wall");
            for(int n=0;n<50;n++) Advance(0);
            first=Role.Ninja; second=Role.Val; training=true; stock=false;
            Begin(false);
            match.P1.X=1600; match.P2.X=1930;
            yield return Capture(directory,"bladeGuideEntry");
            for(int page=0;page<DuelHud.BladeGuidePages;page++)
            {
                hud.GuidePage=page; pause=true;
                yield return Capture(directory,"bladeGuide"+page);
            }
            CloseBladeGuide();
            started=true;
            for(int t=0;t<42;t++)
            {
                Step(t==0 || t>=13 ? Key.J|Key.ManualMove : 0,0);
                if(match.P1.Skill==Skill.NPerfect && match.P1.Confirm)break;
            }
            if(match.P1.Skill!=Skill.NPerfect || !match.P1.Confirm || match.P1.Combo!=3)
                { Debug.LogError("Held J did not trigger dimension slash"); Application.Quit(91); yield break; }
            yield return Capture(directory,"bladeDraw");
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
