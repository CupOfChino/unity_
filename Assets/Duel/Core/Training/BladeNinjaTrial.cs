using System;

namespace Duel.Core
{
    // 单木人输入练习。有效帧与 Fight 同频，不注册角色，也不改比赛或回放格式。
    public sealed class BladeNinjaTrial
    {
        public enum Move
        {
            Idle, Jab, Slash, Burn, Rise, AirJ, AirJ2, Wheel, Pass, Rain, Cross,
            Storm, Nano, Slam, Yo, Finale
        }

        public const int Lifetime = 3 * Fight.Rate, Distance = 540;
        public const Key Arrows = Key.J | Key.L, Twins = Key.K | Key.L, Ball = Key.J | Key.K;
        static readonly Move[] Course = {
            Move.Rise, Move.AirJ, Move.AirJ2, Move.Wheel, Move.Pass, Move.Rain, Move.Cross,
            Move.Storm, Move.Nano, Move.Rise, Move.Slam, Move.Yo
        };
        public int Frame { get; private set; } = -1;
        public int X { get; private set; } = 1630;
        public int Target { get; private set; } = 1900;
        public int Face { get; private set; } = 1;
        public int EchoX { get; private set; }
        public int EchoFace => Target < EchoX ? -1 : 1;
        public int EchoFrames => Math.Max(0, expires - Frame);
        public int EchoHits { get; private set; }
        public int Hits { get; private set; }
        public int Energy { get; private set; }
        public int Stamina { get; private set; } = 100;
        public int Hp { get; private set; } = 5000;
        public int Progress { get; private set; }
        public int Count => Course.Length;
        public int SinceHit => Frame - hit;
        int PoseTicks => pending == Move.Finale && ballFinish ? Math.Clamp(Fight.FinaleWind - Wait, 0, Fight.ExecutePose) : 0;
        public int SinceFirst => first < 0 ? -1 : Frame - first - PoseTicks;
        public bool Reward => Progress == Count;
        public bool Lethal { get; private set; }
        public bool Airborne { get; private set; }
        public string Message { get; private set; } = "W 留影，方向键转身，J 出刀";
        public Move Action { get; private set; }
        public Move EchoAction => EchoFrames > 0 && Action != Move.Finale && copied ? Action : Move.Idle;
        public bool Frozen => Frame < finaleHold;
        public bool Controlled => Frozen || (Frame < stunEnd && SinceFirst < Fight.StunLimit);
        public int TargetHeight { get; private set; }
        public int TargetSpeed { get; private set; }
        public int RainHits { get; private set; }
        public const int StormPairs = 5;
        public int StormX { get; private set; } = -1;
        public int StormCuts { get; private set; }
        public bool PairReady => (previous==Move.Cross || previous==Move.Storm) && stormBeats<StormPairs;
        int stormBeats;
        public bool ReturnCut => Action == Move.Storm && StormX >= 0 && (StormCuts & 1) != 0;
        public bool RainContact => lastRain == Frame;
        public bool Invulnerable => Frame < safeUntil;
        public int Resistance => pending == Move.Finale && !armorSpent ? 1 : 0;
        public bool Stunned => Frame < recover;
        public bool Busy => pending != Move.Idle;
        public int Wait => Busy ? impact - Frame : 0;
        public int Mark => Frame < markUntil ? mark : -1;

        int expires = -1, hit = -100, first = -1, finaleHold = -1, safeUntil = -1, recover = -1;
        int stunEnd = -1, rainAt = -100, rainCenter, lastRain = -100;
        int slamFrom, slamTo, runFrom, runTo, slamHeight;
        int mark, markUntil = -1, impact, force, reach, arrowX, echoArrowX;
        bool copied, armed, armorSpent, ballFinish, heldRise, heldFinish;
        Key last;
        Move pending, previous;

        public BladeNinjaTrial(int beans = 1, int origin = 1630, int target = 1900)
        {
            Energy = Math.Clamp(beans, 0, Fight.MaxEnergy);
            X = Math.Clamp(origin, Fight.Left, Fight.Right);
            Target = Math.Clamp(target, Fight.Left, Fight.Right);
            Face = Target < X ? -1 : 1;
        }

        void ClearChain()
        {
            previous = Move.Idle;
            Progress = 0;
            armed = Airborne = false;
            first = markUntil = -1;
            StormX = -1;
            stormBeats = StormCuts = 0;
            stunEnd = -1;
            rainAt = -100;
        }

        void Cancel(string reason)
        {
            ClearChain();
            Action = pending = Move.Idle;
            Message = reason;
        }

        // 受击和玩家的出招窗口分开计时。新招起手不延长硬直，只有接触才续。
        void HitReaction(Move move)
        {
            int frames = move switch {
                Move.Rise or Move.Cross => 16, Move.Wheel => 12, Move.Pass => 9,
                // 末击后 +10 仍能按 F，再覆盖 10 帧压鞘及首刀。全局受控上限优先。
                Move.Storm => ReturnCut ? Fight.StormReturnStun : Fight.StormStun,
                Move.Rain => 5, Move.Slam => 11, Move.Yo => 21, _ => 15
            };
            stunEnd = Frame + frames;
            TargetSpeed = move switch {
                Move.Rise => 35, Move.AirJ => 13, Move.AirJ2 => 2, Move.Wheel => -20,
                Move.Pass => 7, Move.Cross => 16, Move.Storm => 11, Move.Nano => 12,
                Move.Slam => 31, Move.Yo => 22, _ => 0
            };
            if (move == Move.Rain)
            {
                rainAt = Frame;
                rainCenter = arrowX;
                RainHits = 0;
                RainPulse(0);
            }
            if (move == Move.Slam)
            {
                TargetHeight = 0;
                slamFrom = Target;
                slamTo = Math.Clamp(Target + Face * 180, Fight.Left, Fight.Right);
            }
        }

        void RainPulse(int offset)
        {
            // 中间三列各自穿过一次受击范围。落点在发招时确定，不随敌人移动。
            if (Math.Abs(Target - (rainCenter + offset)) > 65) return;
            RainHits++;
            lastRain = Frame;
            TargetSpeed = 5;
            stunEnd = Math.Max(stunEnd, Frame + 5);
        }

        void AdvanceTarget()
        {
            if (Frozen) return;
            if (pending == Move.Slam && previous != Move.Idle)
            {
                int elapsed = 6 - Wait;
                TargetHeight = slamHeight * (36 - elapsed * elapsed) / 36;
                TargetSpeed = -slamHeight * (2 * elapsed + 1) / 36;
                return;
            }
            if (previous == Move.Slam && SinceHit <= 6)
                Target = slamFrom + (slamTo - slamFrom) * SinceHit / 6;
            if (pending == Move.Yo)
            {
                // 接球键自带贴地前冲。落点在按键时锁定，方向错了不会自动转身。
                int run = Math.Min(3, 5 - Wait);
                X = runFrom + (runTo - runFrom) * run / 3;
            }
            TargetHeight = Math.Max(0, TargetHeight + TargetSpeed);
            if (previous == Move.Wheel && SinceHit <= 4)
                TargetSpeed = SinceHit switch { 1 => -12, 2 => -6, _ => 0 };
            else if (previous == Move.Wheel && SinceHit == 5) TargetSpeed = 6;
            else if (previous == Move.Yo && Controlled) TargetSpeed = Math.Max(0, TargetSpeed - 3);
            else TargetSpeed = TargetHeight == 0 ? 0 : TargetSpeed - 3;
            if (Frame == rainAt + 3) RainPulse(-34);
            if (Frame == rainAt + 6) RainPulse(34);
        }

        int Landing(int distance, int direction)
        {
            int x = Math.Clamp(X + distance * direction, Fight.Left, Fight.Right);
            if (Math.Abs(x - Target) < Fight.Gap)
            {
                int side = Math.Sign(X - Target);
                x = Target + side * Fight.Gap;
                if ((x - X) * direction <= 0) return X;
            }
            return x;
        }

        void Blink()
        {
            if (EchoFrames > 0 || Energy < 1) { Message = "幻影仍在或豆不足"; return; }
            int dest = Landing(Distance, Face);
            if (dest == X) { Message = "没有落脚点"; return; }
            EchoX = X;
            X = dest;
            expires = Frame + Lifetime;
            Energy--;
            copied = false;
            Action = Move.Idle;
            Message = "W 留影成功，真身保持朝向，等待按键";
        }

        // 新攻击由玩家触发。两者独立算距离，七矢在抬手时各自锁定落点。
        void Start(Move move, int wait, int cost, int damage, int range = 420)
        {
            if (Stamina < cost) { Message = "体力不足"; return; }
            Stamina -= cost;
            if (move != Move.Storm) { StormX = -1; stormBeats=0; }
            else StormX = EchoFrames>0 ? EchoX : -1;
            pending = Action = move;
            impact = Frame + wait;
            reach = range;
            force = damage;
            copied = EchoFrames > 0 && move != Move.Finale;
            heldRise = move == Move.Rise;
            heldFinish = move == Move.Storm;
            if (move == Move.Slam) slamHeight = TargetHeight;
            if (move == Move.Yo)
            {
                runFrom = X;
                int distance = Math.Clamp((slamTo - X) * Face - Fight.Gap, 0, 260);
                runTo = Math.Clamp(X + Face * distance, Fight.Left, Fight.Right);
            }
            if (move == Move.Rain)
            {
                arrowX = X + Face * 270;
                echoArrowX = EchoX + EchoFace * 270;
            }
            if (move == Move.Finale)
            {
                ballFinish = previous == Move.Yo;
                if (ballFinish) stunEnd += Fight.ExecutePose;
                armorSpent = false;
                armed = Reward;
                Energy -= 3;
                Progress = 0;
            }
            Message = move == Move.Finale ? (armed ? "科目一 · 压鞘" : "普通大招 · 压鞘") : "出招中";
        }

        bool Touches(int x, int face, int rain)
        {
            if (pending == Move.Rain) return Math.Abs(Target - rain) <= 65;
            if (pending == Move.Yo && TargetHeight <= 0) return false;
            if (pending == Move.Finale && !ballFinish) return true;
            int dx = (Target - x) * face;
            return dx >= 0 && dx <= reach;
        }

        bool Sandwich => Mark >= 0 && (Mark - Target) * (X - Target) < 0 && Math.Abs(Mark - Target) <= 460;

        void Contact(bool guard)
        {
            Move move = pending;
            bool paired = move == Move.Storm && StormX >= 0;
            bool returning = ReturnCut;
            bool real = Touches(X, Face, arrowX) && (move != Move.Cross || Sandwich);
            if (returning) real = EchoFrames>0 && Touches(EchoX,EchoFace,echoArrowX);
            bool echo = move!=Move.Storm && EchoAction != Move.Idle && Touches(EchoX, EchoFace, echoArrowX);
            pending = Move.Idle;
            if (move == Move.Finale) safeUntil = Frame + 45;
            if (guard || (!echo && !real))
            {
                Cancel(guard ? "被格挡，路线中止" : "挥空，检查朝向和距离");
                return;
            }
            if (echo) { EchoHits++; Hp = Math.Max(0, Hp - force * 2 / 5); }
            if (!real)
            {
                ClearChain();
                Message = "仅幻影命中，真身没有续段";
                return;
            }
            if (first < 0) first = Frame;
            if (!returning) Hits++;
            else EchoHits++;
            hit = Frame;
            Lethal = move == Move.Finale && armed;
            Hp = Lethal ? 0 : Math.Max(0, Hp - force);
            if (move == Move.Finale)
            {
                finaleHold = Frame + 144;
                TargetSpeed = 0;
                ClearChain();
                Message = Lethal ? "科目一 · 斩断空间，秒杀" : "普通大招 · 命中";
                return;
            }
            HitReaction(move);
            if (move == Move.Rise) Airborne = heldRise;
            if (move == Move.Wheel) Airborne = false;
            if (move == Move.Slam) Airborne = false;
            if (move == Move.Pass)
            {
                int dest = Target + Face * 270;
                if (dest >= Fight.Left && dest <= Fight.Right)
                {
                    mark = X;
                    markUntil = Frame + 18;
                    X = dest;
                }
                else markUntil = -1;
            }
            if (move == Move.Cross)
            {
                StormX = EchoFrames>0 ? EchoX : -1;
                StormCuts = 0;
                markUntil = -1;
            }
            previous = move;
            if (move==Move.Storm && !returning)
            {
                stormBeats++;
                if(!paired)
                {
                    Progress=0;
                    Message="单侧岚刀 · 两拍之间木人可行动";
                    return;
                }
            }
            if (paired)
            {
                // W 幻影在实际回斩帧检查距离和剩余时间。
                StormCuts++;
                TargetHeight = Math.Min(TargetHeight, 170);
                if (!returning)
                {
                    TargetSpeed = 5;
                    pending = Move.Storm;
                    impact = Frame + Fight.StormDelay;
                    Message = "岚刀 · 真身先斩";
                    return;
                }
                if (PairReady)
                {
                    Message = "岚刀 · 幻影回斩，松开再按 J";
                    return;
                }
                if (!heldFinish)
                {
                    Progress = 0;
                    Message = "岚刀十连斩 · 第五拍按住 J 到亮鞘可接次元斩";
                    return;
                }
            }
            bool correct = Progress < Count && Course[Progress] == move && (move != Move.Rise || heldRise);
            Progress = correct ? Progress + 1 : 0;
            if (Reward)
            {
                Energy = Fight.MaxEnergy;
                Message = "空中确认 · 接 F";
            }
            else Message = echo ? "真身与幻影同时命中" : "真身命中";
        }

        // 木人位移只用于检验索敌、射空和夹击。真实对局的位移仍由 Fight 负责。
        public void Step(Key keys, int targetStep = 0, bool block = false, bool escape = false, int incoming = 0)
        {
            Frame++;
            Key down = keys & ~last;
            last = keys;
            if (Hp <= 0) return;
            if (SinceFirst >= Fight.StunLimit || (escape && first >= 0))
            {
                Cancel(escape ? "木人解控" : $"触发 {Fight.StunLimit} 帧保护");
                return;
            }
            if (first >= 0 && !Controlled)
            {
                if (previous==Move.Storm && !Busy)
                {
                    first=-1;
                    Progress=0;
                    Message="木人已恢复，下一拍可以被躲掉";
                }
                else Cancel("对手已恢复行动，连段中断");
            }
            AdvanceTarget();
            if (!Controlled) Target = Math.Clamp(Target + targetStep, Fight.Left, Fight.Right);
            if (Invulnerable) return;
            if (Stunned)
            {
                if ((down & Key.Guard) != 0) { recover = Frame; Message = "U · 练习解控"; }
                return;
            }
            if (!Controlled && incoming > 0 && !(pending == Move.Finale && Frame == impact))
            {
                if (incoming > Resistance)
                {
                    Cancel("起手被打断");
                    recover = Frame + 20;
                    return;
                }
                armorSpent = true;
            }
            if (Busy)
            {
                if (pending == Move.Rise && (keys & Key.K) == 0) heldRise = false;
                if (pending == Move.Storm && (keys & Key.J) == 0)
                {
                    heldFinish = false;
                }
                if (Frame >= impact) Contact(block && !Controlled);
                return;
            }
            if (Frozen && previous == Move.Idle) return;
            int beat=SinceHit-(previous==Move.Storm && StormX<0?Fight.StormDelay:0);
            if (previous != Move.Idle && beat > 10) Cancel("续段超时");
            if (beat > 10) Action = Move.Idle;
            if (SinceHit > 30 && Stamina < 100) Stamina++;
            int dir = (keys & (Key.Left | Key.Right)) switch { Key.Left => -1, Key.Right => 1, _ => 0 };
            if (dir != 0) Face = dir;
            if (previous == Move.Storm && !PairReady && heldFinish)
            {
                // Sample the held key on the glint itself. Releasing on +6 is too early.
                if ((keys & Key.J) == 0)
                {
                    Cancel("提前松开 J · 亮鞘当帧也要按住");
                    return;
                }
                if (beat == 6)
                {
                    Start(Move.Nano, 2, 0, 120);
                    Message = "亮鞘 · 次元斩已触发";
                    return;
                }
            }
            if (previous != Move.Idle && beat < 4) return;
            if ((down & Key.Special) != 0) { Blink(); return; }
            if ((down & Key.Finale) != 0)
            {
                if (Energy < 3 || Airborne) { Message = "地面 F 需要 3 豆"; return; }
                if (previous == Move.Slam) { Message = "先按 J + K 追球"; return; }
                bool follow = previous == Move.Yo;
                if (follow && SinceFirst + Fight.ExecuteLiveWind >= Fight.StunLimit)
                {
                    Cancel("首刀将撞上保护，保留 3 豆");
                    return;
                }
                if (!follow) ClearChain();
                Start(Move.Finale, Fight.FinaleWind, 20, 320, 460);
                return;
            }
            switch (down & Key.Attacks)
            {
                case Key.None:
                    if (dir != 0 && previous == Move.Idle) X = Landing(Fight.WalkSpeed, dir);
                    return;
                case Key.J:
                    if (Airborne) Start(previous == Move.AirJ ? Move.AirJ2 : Move.AirJ, 5, previous == Move.AirJ ? 0 : 5, 50);
                    else if (previous == Move.Jab) Start(Move.Slash, 5, 0, 60);
                    else if (PairReady) Start(Move.Storm, 1, 0, EchoFrames>0?9:18, 460);
                    else if (previous == Move.Slash)
                    {
                        if (SinceHit >= 8) Start(Move.Storm, 1, 0, EchoFrames > 0 ? 9 : 18, 460);
                        else Start(Move.Burn, 5, 0, 90);
                    }
                    else Start(Move.Jab, 5, 0, 50);
                    return;
                case Key.K:
                    if (Airborne) Start(Move.Slam, 6, 0, 100);
                    else Start(Move.Rise, 7, 10, 80);
                    return;
                case Key.L:
                    if (Airborne) Start(Move.Wheel, 4, 15, 60);
                    else Start(Move.Pass, 5, 15, 80);
                    return;
                case Arrows: Start(Move.Rain, 2, 5, 45); return;
                case Twins:
                    if (Sandwich) Start(Move.Cross, 4, 15, 145, 460);
                    else Message = "十字斩需要 L 穿身留下的残影";
                    return;
                case Ball:
                    if (previous == Move.Slam) Start(Move.Yo, 5, 5, 25);
                    else Message = "先命中空 K";
                    return;
            }
        }
    }
}
