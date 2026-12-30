# ProjectDuel 八角笼 · 参赛规则

**所有脚本固定看到 0.2 秒前的对手。** 自己的动作、受击、命中反馈和输入即时。每局 60 Hz，在第 60 帧决策时，对手是第 48 帧的样子。开局不足 12 帧时只看到对手的初始状态。

先读[赛前须知](../Octagon/参赛区/赛前须知.md)。第三届从收到题目起自计 20 分钟，限时内一共完成瓦伦希娜、维吉里乌斯和里恩三份策略，含阅读、编译和自测。独立作答，仅使用发给自己的资料。

## 怎么交

- 每套策略只交一个独立的 `.cs` 文件。用分配的作者前缀加 `Val`、`Verg` 和 `Rien`，文件名与公开类名完全一致。
- 将代码放进独立参赛包中的 `参赛区`，到点将三个文件私下交给裁判。临时投稿不需要注册、Unity 或 `.meta`。
- 命名空间为 `Duel.Core`，公开类提供公开无参构造，实现 [IDuelStrategy](../Assets/Duel/Core/Strategies.cs)，入口为 `public Key Next(StrategyFrame m)`。每局每侧各建一个实例，计数和固定随机种子放实例内，不依赖系统时间、共享可变状态或 Unity。[代码示例和长期接入游戏菜单的步骤](AddingStrategies.md)

## 每帧怎么出招

1. `m.Self` 和公共时钟取当前已结算帧。`m.Opponent` 的位置、朝向、动作、资源及历史按键均来自 `m.OpponentFrame = max(0, m.Frame - 12)`。返回这一帧按住的键，`Key.None` 全松，`Key.K | Key.L` 是同按。前后方向按自己和预估的对方位置判断，屏幕左右为 `Key.Left` 和 `Key.Right`。双击方向疾冲，`Jump` 跳，`Down` 下穿平台。空中逐段查 `Fight.CanAir(skill)`。
2. `J / K / L` 对应轻击、重击、技能。普通连段的箭头表示命中或破防后再按，手动续段记得先松键。普通连段看即时的 `Self.Confirm` 预输入，手动大招可看 `Self.LinkReady`，等 `Opponent.CanBeChained` 亮起很可能已错过窗口。按本段 `Move.Wind` 算，普通接段窗口为前摇结束后第 4～10 帧，大招到第 14 帧。攻击可预输 11 帧。`m.Stop > 0` 时仍能预输，`m.Intro > 0` 或 `m.Unmask > 0` 时建议全松。停顿和特写都推进 `m.Frame`，战斗计时冻结。暂停时观察历史也冻结。
3. `Key.Dodge`（I）默认后闪，朝前可穿身。`Key.Guard`（U）普通格挡每刀花 8 体力，承受 20% 直接伤害。地面自由状态且 `ParryLock` 归零时，新按有 5 帧完美格挡机会。受击时若 `m.Self.CanEscape(m.Opponent)`，新按 U 可花 1 豆解控，冷却 300 有效帧。混乱和大招连段内无法解控。这里传入的对手有延迟，最终由引擎按真实状态判定。
4. 体力看 `Self.Stamina`，手动起手 J、K、L 基准消耗分别为 5、10、15。每帧用 `Self.Kit` 查当前形态，对手出招时用 `Opponent.Move` 查当时的动作。里恩抽到的武器在挥出前对对手隐藏，不能按模板推断精确前摇。开刀到命中可能小于 12 帧，建议结合接近方向和距离提前防守。无需额外延迟按键或对手信息。混乱值达到 600 后还需终结击触发混乱，击飞后只能追伤一次。打断独立于拼刀，见[各招式打断与抗打断表](InterruptLevels.md)。以自己进攻为例，在双方招式均可见时比较 `Fight.InterruptLevel(m.Self)` 和 `Fight.ResistanceLevel(m.Opponent,m.Self)`。只有严格大于才可打断。对手的观察帧有延迟，里恩隐藏武器时的占位动作不代表真实等级。

## 三位角色的关键选择

| 角色 | 连段举例 | 资源 |
|---|---|---|
| 瓦伦希娜 `Role.Val` | 解象 L → K+L → L → L。预知眼有效时完美闪避后可用 J → J 解兔 | 5 发。每段新按 `Key.Special`（W）配合攻击花 1 发。普通段倍率加 10 个百分点、前摇少 2 帧，[指定枪刃段](PartnerMechanics.md#巴勒莫铳剑)加 30 个百分点、少 3 帧。解象第 2、3 刀属枪刃段。强化第 4 刀则正常命中硬直从 21 帧升至 24 帧 |
| 维吉里乌斯 `Role.Verg` | 常态「闭嘴」J → K+L → L → L。绽放后 J → K → K 转盲血，L → L → L 第二拍可蓄力 | 开局 600 盾。两形态血泪令直接伤害 ×1.05，独立起手时生命高于 75% 付 60，否则付 45，先盾后血。续段免费。扣费后第 15 个有效帧恢复收费，期间免费起手不刷新。直接攻击与高温装置打掉的生命回吸 10%，自身低于半血回吸 15% |
| 里恩 `Role.Rien` | J 打击、K 突刺、L 斩击，每段重抽，最多三段。方向 + 攻击滑步，空中也能出手 | 普通出刀登记武器，W 持续 30 有效帧花 1 豆补一把。九把集齐后单按 `Key.Finale`（F）自动打九段，保留气力豆 |

**补给**　落地站立或走动时持续按 W。缺弹用 42 有效帧装满，破盾禁盾 480 帧后用 60 帧开盾。看 `ResupplyTicks`，松手、出招、受击、防御、闪避、疾冲或起跳都会清空进度。补给结束后先松 W 再用。若要强化解象第二刀，该拍同时提交 `Key.Special | Key.K | Key.L`。

**瓦伦希娜与维吉里乌斯满 3 豆**　看 `Self.Charged`，落地后按后方向 + J。瓦伦希娜发动处置。维吉里乌斯常态先绽放，保留 1.5 豆，前 10 秒攒豆翻倍，再满可发动葬礼。处置和葬礼另需 20 体力，首刀突击后逐拍再点四次 J，打断不退豆。完整指令和数值可查 `Roster.cs` 和 `MoveBook.cs`。

**处置首刀**　从发动到实际出刀前是 100 级抗打断，存活时可连续扛伤。通常第 18 帧出刀，同按 W 第 16 帧，中途补 W 按前摇比例换算。特写和命中停顿期间暂停计时，首刀被拼掉也会结束保护。对手的 `OpeningArmor` 仍晚 12 帧。

**大招接段**　处置和葬礼首拍能跨场接近站在地面或平台上的目标，出刀前最后 2 帧不再追踪。每段最多拼一次。普通格挡扣 8 体力并承受 20% 直接伤害，完美格挡当段无伤。拼刀、两种格挡都能接下一拍。手动大招可在 `Self.IsSuper && !Self.IsRien && !Self.FullRoute && Self.LinkReady && m.Stop == 3` 时点一次 `Self.RouteKey`，其余时间松键。用 `Self.SuperLink` 区分 `Clash`、`Block`、`Parry`，三种情况下 `Confirm` 仍为假，对手可以自由选择后续应对。挥空时无法接段，真实命中仍按目标受击状态判定。

## 里恩的决策窗口

- `Self.IsRien` 表明自己是里恩。普通攻击时 `Self.R.Index` 为本段武器编号，0～8 依次对应手斧、锤子、鞭子、锥、刺剑、长枪、手半剑、大剑、镰刀。`Self.R.Pos` 为 0 起手、1 衔接、2 收尾，`Self.Move` 含本段真实距离与前摇。前摇前半可补方向或跳跃，镰刀收尾仅在空中延后落地。对手快照中尚未挥出的 `R.Index` 为 −1。
- 蓝花键读 `Self.R.OrderKey`，首次普通起手后 `R.Started` 为真，`R.Window` 是剩余有效帧。指定键命中或破防完成指令。已执行数、永久加护与解放等级、业、呼吸法依次看 `R.Done`、`R.Level`、`R.Karma`、`R.Breath`。
- `Self.R.Mask` 以第 0～8 位记录武器，`Self.R.Count` 为登记数。用 `Self.CanResupply` 判断能否花豆补缺，落地后按住 W，松手再按才能补下一把。`Self.Charged` 表示已集齐。F 要新按，`Self.IsSuper` 时无需接招。首刀瞬移接近，对手每段最多拼一刀，换边后要重新出刀。狂乱末刀打出硬直时双方随收镰一起恢复。挡住末刀、拼掉或躲开都可以抢收招。
- 生命降至 55% 后摘面。特写 `m.Unmask` 从 84 递减，`m.UnmaskSide` 为 1 表示自己，−1 表示对方。摘面状态看 `Self.R.Open`。戴面时直伤减免 15%，摘面后减免 5%，可读 `Self.R.DirectReductionPercent`。摘面后独立起手扣 1 血，最低留 1 血。狂乱按扣除后的生命锁档，`Self.R.Tier` 在施放中为 0 戴面、1 渐强、2 安魂弥撒（≤20%）。
- 狂乱三档全程抗打断保底分别为 2、2、3 级，承击不降级。`ScytheGuard` 为真时至少 3 级。只有更高等级的攻击命中身体才能打断，换手无敌、拼刀和完美格挡另算。详见[打断表](InterruptLevels.md)。

## 在同一规则下自测

每组对阵打双高台和无高台两种场地。各测两端（225、3575）和四分位（950、2850），再换边，共 8 局。包根目录运行 `dotnet run -c Release` 或双击 `Test.cmd`。有稿时每份策略分别对普通电脑的三个角色和白龙娘的瓦伦希娜，每份 32 局，三份共 96 局。无稿时白龙娘对普通电脑的维吉里乌斯与里恩。参赛包与裁判统一使用 `Match.New` 默认种子。以下只演示一组双高台四分位开局。左右策略均为新实例。

```csharp
var match = Match.New(Role.Val, Role.Verg);
match.Platforms = true;
match.P1.X = Fight.Width / 4;
match.P2.X = Fight.Width - match.P1.X;
var views = new StrategyViews();
while (!match.Over)
{
    views.Read(match, out var left, out var right);
    var leftKey = leftBot.Next(left);
    var rightKey = rightBot.Next(right);
    Fight.Step(ref match, leftKey, rightKey);
}
```

交换左右时同时交换角色和策略。直接构造 `new StrategyFrame(match, first)` 只会得到即时快照，不能复现比赛。每场只获取裁判给自己的视角，预测时可以记忆自己见过的历史，禁止从另一席、共享变量或外部程序获取未公开信息。
