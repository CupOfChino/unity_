using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Duel.Core;
using Move = Duel.Core.BladeNinjaTrial.Move;

public sealed class BladeNinjaPractice : EditorWindow
{
    [MenuItem("Duel/刀忍按键练习")]
    public static void Open() => GetWindow<BladeNinjaPractice>("刀忍 · 练习");

    readonly Dictionary<Move, (Texture2D image, int x, int y)> poses = new Dictionary<Move, (Texture2D, int, int)>();
    BladeNinjaTrial s;
    double lastTime, ticks;
    bool paused, demo;
    int speed = 1;
    Key held, taps, shown;
    bool targetBlock, escape;
    int strike, targetMove;
    static readonly float[] Speeds = { .25f, .5f, 1f };
    static readonly string[] Labels = { "¼ 速", "½ 速", "原速" };
    static readonly string[] Next = { "长 K", "空 J", "空 J", "空 L", "地 L", "← 和 J + L", "K + L",
        "岚刀 · J 连点五次", "按住 J 到回斩后第 6 帧亮鞘", "长 K", "空 K", "J + K", "F 终结 · 30 帧" };
    static readonly string[] Names = { "待机", "鞘击", "拔刀", "燃烧刀", "升龙", "旋风一", "旋风二", "回字斩",
        "穿身", "神秘之矢", "十字斩", "岚刀", "次元斩", "暗影魔刀", "悠悠球", "十亿响刀落" };

    void Load(Move m, string file, int x, int y)
    {
        string path = Path.Combine("Docs/BladeNinja/VFX", file);
        if (!File.Exists(path)) return;
        var texture = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
        if (texture.LoadImage(File.ReadAllBytes(path), true)) poses[m] = (texture, x, y);
        else DestroyImmediate(texture);
    }

    void OnEnable()
    {
        minSize = new Vector2(760, 425);
        Load(Move.Idle, "Encore/Clips/Dojo000.png", 735, 471);
        Load(Move.Jab, "Encore/Clips/Dojo175.png", 243, 518);
        Load(Move.Slash, "Encore/Clips/Dojo192.png", 729, 492);
        Load(Move.Burn, "Encore/Clips/Dojo211.png", 701, 502);
        Load(Move.Rise, "Finale/Clips/Link318.png", 611, 558);
        Load(Move.AirJ, "Encore/Clips/Dojo288.png", 733, 501);
        Load(Move.AirJ2, "Encore/Clips/Dojo303.png", 675, 501);
        Load(Move.Wheel, "Chain/Clips/Link129.png", 702, 547);
        Load(Move.Pass, "Chain/Clips/Link159.png", 708, 450);
        Load(Move.Rain, "Chain/Clips/Link232.png", 744, 552);
        Load(Move.Cross, "Chain/Clips/Link293.png", 579, 545);
        Load(Move.Storm, "Finale/Clips/Link245.png", 630, 538);
        Load(Move.Nano, "Nano/Clips/Nano035.png", 735, 528);
        Load(Move.Slam, "Finale/Clips/Link366.png", 633, 557);
        Load(Move.Yo, "Encore/Clips/Dojo351.png", 681, 531);
        Load(Move.Finale, "Sever/Clips/Rift029.png", 695, 477);
        ResetTrial(1);
        EditorApplication.update += UpdateTrial;
    }

    void OnDisable()
    {
        EditorApplication.update -= UpdateTrial;
        foreach (var pose in poses.Values) DestroyImmediate(pose.image);
        poses.Clear();
    }

    void OnLostFocus() { held = taps = Key.None; paused = true; }

    void ResetTrial(int beans, bool replay = false)
    {
        s = new BladeNinjaTrial(beans);
        demo = replay;
        lastTime = EditorApplication.timeSinceStartup;
        paused = targetBlock = escape = false;
        ticks = targetMove = strike = 0;
        held = taps = shown = Key.None;
    }

    void Tick()
    {
        shown = demo ? BladeNinjaChecks.DemoKeys(s.Frame + 1 - 7) : held | taps;
        s.Step(shown, targetMove, targetBlock, escape, strike);
        targetMove = strike = 0;
        escape = false;
        taps = Key.None;
        if (s.Hp == 0 || (demo && s.Frame >= Fight.StunLimit + 7 + Fight.FinaleWind - 10)) paused = true;
    }

    void UpdateTrial()
    {
        double t = EditorApplication.timeSinceStartup;
        if (!paused && focusedWindow == this)
        {
            ticks += System.Math.Min(.1, t - lastTime) * Fight.Rate * Speeds[speed];
            if (ticks >= 1)
            {
                while (ticks >= 1 && !paused) { ticks--; Tick(); }
                Repaint();
            }
        }
        lastTime = t;
    }

    void InputEvent(Event e)
    {
        if (!e.isKey || e.alt || e.control || e.command) return;
        bool down = e.type == EventType.KeyDown;
        Key key = e.keyCode switch {
            KeyCode.LeftArrow or KeyCode.A => Key.Left, KeyCode.RightArrow or KeyCode.D => Key.Right,
            KeyCode.W => Key.Special, KeyCode.U => Key.Guard, KeyCode.F => Key.Finale,
            KeyCode.J => Key.J, KeyCode.K => Key.K, KeyCode.L => Key.L, _ => Key.None
        };
        if (key != Key.None && !demo)
        {
            if (down)
            {
                // A repeated keydown must not keep J held for a tick after keyup.
                if ((held & key) == 0) taps |= key;
                held |= key;
            }
            else held &= ~key;
        }
        else if (down && e.keyCode == KeyCode.Space) paused = !paused;
        else if (down && e.keyCode == KeyCode.Period) { paused = true; Tick(); }
        else if (down && e.keyCode == KeyCode.R) ResetTrial(1);
        else return;
        e.Use();
        Repaint();
    }

    void Actor(float x, float floor, int face, Move move, bool ghost, bool partner = false)
    {
        Color old = GUI.color;
        GUI.color = ghost ? new Color(.25f, .83f, 1, .74f) : Color.white;
        bool raised = move == Move.Storm && s.StormX >= 0 && (partner == s.ReturnCut);
        if (poses.TryGetValue(raised ? Move.AirJ : move, out var p))
        {
            const float k = .164f;
            float start = face > 0 ? p.x : p.image.width - p.x;
            GUI.DrawTextureWithTexCoords(new Rect(x - start*k, floor - p.y*k, p.image.width*k, p.image.height*k),
                p.image, new Rect(face > 0 ? 0 : 1, 0, face, 1));
        }
        GUI.color = old;
        string title = (partner ? "对侧 " : ghost ? "幻影 " : "真身 ") + Names[(int)move];
        GUI.Label(new Rect(x - 51, floor + 4, 130, 22), face > 0 ? title + " →" : "← " + title, EditorStyles.whiteLabel);
    }

    void Stage(Rect r)
    {
        EditorGUI.DrawRect(r, new Color(.04f, .09f, .17f));
        // 近身时固定镜头，砸地的弹飞方向和接球的前冲都能直接看出来。
        float center = Mathf.Abs(s.X - 1900) <= 480 && Mathf.Abs(s.Target - 1900) <= 480
            ? 1900 : (s.X + s.Target) / 2f;
        if (s.EchoFrames > 0) center = (Mathf.Min(s.EchoX, s.X, s.Target) + Mathf.Max(s.EchoX, s.X, s.Target)) / 2f;
        float scale = Mathf.Min(.62f, (r.width - 170) / Mathf.Max(540, Mathf.Abs(s.X - center)*2, Mathf.Abs(s.Target - center)*2));
        float P(int x) => r.center.x + (x - center) * scale;
        float floor = r.yMax - 36;
        EditorGUI.DrawRect(new Rect(r.x, floor, r.width, 2), new Color(.21f, .62f, .86f));
        float y = floor - (s.Airborne ? 80 : 0);
        if (s.EchoFrames > 0 && (s.StormX < 0 || Mathf.Abs(s.EchoX - s.StormX) > 90))
            Actor(P(s.EchoX), y, s.EchoFace, s.EchoAction, true);
        if (s.EchoFrames > 0 && s.StormX >= 0)
            Actor(P(s.StormX), floor, s.Target < s.StormX ? -1 : 1, s.Action, true, true);
        Actor(P(s.X), y, s.Face, s.Action, false);
        float targetY = floor - Mathf.Min(r.height - 130, s.TargetHeight * .34f);
        float targetX = P(s.Target);
        EditorGUI.DrawRect(new Rect(targetX - 24, floor - 3, 48, 3), new Color(.36f,.47f,.58f));
        EditorGUI.DrawRect(new Rect(targetX - 19, targetY - 95, 38, 94), new Color(.87f,.44f,.16f));
        GUI.Label(new Rect(targetX - 14, targetY - 75, 60, 25), s.Hp == 0 ? "× ×" : "木人", EditorStyles.whiteBoldLabel);
        if (s.RainContact) EditorGUI.DrawRect(new Rect(targetX - 2, r.y + 25, 4, floor - r.y - 25), Color.cyan);
        if (s.StormX >= 0 && s.StormCuts > 0)
        {
            GUI.Label(new Rect(targetX-45, r.y+30, 110, 24), $"岚刀  {s.StormCuts} / 10", EditorStyles.whiteBoldLabel);
            if (s.SinceHit < 3)
            {
                var saved = GUI.matrix;
                var centerHit = new Vector2(targetX, targetY-47);
                GUIUtility.RotateAroundPivot(s.ReturnCut ? -29 : 29, centerHit);
                EditorGUI.DrawRect(new Rect(targetX-91, centerHit.y-2, 182, 4),
                    s.ReturnCut ? Color.white : Color.cyan);
                GUI.matrix = saved;
            }
        }
        if (s.Action == Move.Yo && s.Wait <= 2)
            EditorGUI.DrawRect(new Rect(targetX - 8, targetY + 2, 16, 16), new Color(.12f,.59f,1));
        GUI.Label(new Rect(r.xMax - 172, r.y + 6, 170, 24),
            (s.Controlled ? "受控" : "可行动") + $"    离地 {s.TargetHeight}", EditorStyles.whiteLabel);
        GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 20, 24),
            $"木人 {s.Hp}    真身 {s.Hits} 击    幻影 {s.EchoHits} 击    留影 {s.EchoFrames / 60f:F2} 秒    输入  {shown}", EditorStyles.whiteLabel);
    }

    void OnGUI()
    {
        InputEvent(Event.current);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("R  重置 · 1 豆")) ResetTrial(1);
        if (GUILayout.Button("普通 F · 3 豆")) ResetTrial(3);
        if (GUILayout.Button("早期科目一演示")) ResetTrial(1, true);
        speed = GUILayout.Toolbar(speed, Labels);
        if (GUILayout.Button(paused ? "继续" : "暂停")) paused = !paused;
        if (GUILayout.Button("单帧  .")) { paused = true; Tick(); }
        EditorGUILayout.EndHorizontal();
        Stage(GUILayoutUtility.GetRect(100, Mathf.Max(240, position.height - 175), GUILayout.ExpandWidth(true)));
        GUILayout.Label($"豆  {s.Energy} / 3       体力  {s.Stamina}       科目一  {s.Progress} / {s.Count}       " +
            (s.SinceFirst < 0 ? "" : $"T{s.SinceFirst}    上次命中 +{s.SinceHit}       ") + s.Message, EditorStyles.boldLabel);
        string next = s.Action == Move.Nano && s.Busy ? "亮鞘后可以松开 J" :
            s.PairReady && s.EchoFrames==0 ? "W 留影，回头接 J" :
            s.PairReady ? (s.StormCuts >= 8 ? "第 5 下按住 J 到亮鞘" : $"点 J  {1+s.StormCuts/2} / 5") : Next[s.Progress];
        GUILayout.Label((demo ? "演示中    " : "手动练习    ") + "下一拍  " + next + (s.Busy ? $"    判定还需 {s.Wait} 帧" : ""));
        GUILayout.Label("W 闪现 → 保持朝向按 J 试幻影单击，或点 ← 回头再按 J 夹击。A / D 移动，空格暂停，句点逐帧。");
        GUILayout.Label("旧版  长 K → 空 J J → 空 L → 地 L → ← 与 J+L → K+L → W 回头 → J × 5（第 5 下按住至亮鞘）→ 长 K → 空 K → J+K → F。追击版请进「自由训练」。");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("木人向左")) targetMove = -540;
        if (GUILayout.Button("木人向右")) targetMove = 540;
        targetBlock = GUILayout.Toggle(targetBlock, "木人格挡", "Button");
        if (GUILayout.Button("木人解控")) escape = true;
        if (GUILayout.Button("木人反击 · 2 级")) strike = 2;
        EditorGUILayout.EndHorizontal();
    }
}
