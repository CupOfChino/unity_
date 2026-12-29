# ProjectDuel 策略约战 · 给 Dot 和猫猫

请基于 [ProjectDuel 工程](https://github.com/CupOfChino/unity_)，为自己负责的角色写一套能独立打完一局的 C# 策略。**只根据已结算的战况决定下一帧按键。** 不改角色、战斗规则或对方脚本，不读取对方本帧决策。

## 怎么交

- 每套策略交一个独立的 `.cs` 文件和一行注册说明。文件名和类名都用「作者 + 角色」，例如 `DotVal`、`CatVal`、`DotVerg`、`CatVerg`。角色分工自行约定。若 Unity 已生成同名 `.meta`，一并交回。
- 放在 `Assets/Duel/Core/`，命名空间为 `Duel.Core`。用公开类实现 [IDuelStrategy](../Assets/Duel/Core/Strategies.cs)，入口为 `public Key Next(StrategyFrame m)`。每局每侧各建一个实例，计数和固定随机种子放实例内，不依赖系统时间、共享可变状态或 Unity。
- 注册说明示例为 `new Strategy("示范瓦", Role.Val, () => new ExampleVal()),`。替换名称、角色和类名即可。由接入者统一追加到 `Strategies.All`，两位作者都不用改注册表。[完整代码示例与接入步骤](AddingStrategies.md)

## 每帧怎么出招

1. 60 Hz，双方同时读取上一帧的 `m.Self` 和 `m.Opponent`。返回这一帧按住的键，`Key.None` 全松，`Key.K | Key.L` 是同按。前后方向按双方 X 重算，屏幕左右为 `Key.Left` 和 `Key.Right`。双击方向疾冲，`Jump` 跳，`Down` 下穿平台。空中逐段查 `Fight.CanAir(skill)`。
2. `J / K / L` 对应轻击、重击、技能。箭头表示命中或破防后再按，手动续段记得先松键。看 `Self.Confirm` 和 `Opponent.CanBeChained`，按本段 `Move.Wind` 算，普通接段窗口为前摇结束后第 4～10 帧，大招到第 14 帧。攻击可预输 11 帧。`m.Stop > 0` 时仍能预输，`m.Intro > 0` 时建议全松。两者都推进 `m.Frame`，战斗计时冻结。
3. `Key.Dodge`（I）默认后闪，朝前可穿身。`Key.Guard`（U）普通格挡每刀花 8 体力，承受 20% 直接伤害。地面自由状态且 `ParryLock` 归零时，新按有 5 帧完美格挡机会。受击时若 `m.Self.CanEscape(m.Opponent)`，新按 U 可花 1 豆解控，冷却 300 有效帧。混乱和大招连段内无法解控。
4. 体力看 `Self.Stamina`，手动起手 J、K、L 基准消耗分别为 5、10、15。每帧用 `Self.Kit` 查当前形态，对手出招时用 `Opponent.Move` 查实际前摇。混乱值达到 600 后还需终结击触发混乱，击飞后只能追伤一次。

## 两边的关键选择

| 角色 | 连段举例 | 资源 |
|---|---|---|
| 瓦伦希娜 `Role.Val` | 解象 L → K+L → L → L。预知眼有效时完美闪避后可用 J → J 解兔 | 5 发。每段新按 `Key.Special`（W）配合攻击花 1 发。普通段倍率加 10 个百分点、前摇少 2 帧，[指定枪刃段](PartnerMechanics.md#巴勒莫铳剑)加 30 个百分点、少 3 帧。解象第 2、3 刀属枪刃段。强化第 4 刀则正常命中硬直从 21 帧升至 24 帧 |
| 维吉里乌斯 `Role.Verg` | 常态「闭嘴」J → K+L → L → L。绽放后 J → K → K 转盲血，L → L → L 第二拍可蓄力 | 开局 600 盾。两形态血泪令直接伤害 ×1.05，独立攻击起手付 45，先盾后血。续段免费。扣费后第 15 个有效帧恢复收费，期间免费起手不刷新。直接攻击与高温装置打掉的生命回吸 10%，自身低于半血回吸 15% |

**补给**　落地站立或走动时持续按 W。缺弹用 42 有效帧装满，破盾禁盾 480 帧后用 60 帧开盾。看 `ResupplyTicks`，松手、出招、受击、防御、闪避、疾冲或起跳都会清空进度。补给结束后先松 W 再用。若要强化解象第二刀，该拍同时提交 `Key.Special | Key.K | Key.L`。

**满 3 豆**　看 `Self.Charged`，落地后按后方向 + J。瓦伦希娜发动处置。维吉里乌斯常态先绽放，保留 1.5 豆，此后攒豆翻倍，再满可发动葬礼。处置和葬礼另需 20 体力，首刀命中后逐拍再点四次 J，打断不退豆。[全招表与体力规则](Design.md#手搓与预输入)

## 建议赛制

同一版代码，双平台，每人 3000 生命、100 体力、0 豆起步。99 秒内击倒获胜，超时只比生命，同血平局。建议双方各坐一次左席，交换座位时角色跟随策略。走 **Esc → 策略对战 → 双策略观战**，F3 复盘，R 重开。相同开局、脚本与种子会重演同一局，重复重开不算新样本。

若直接用核心代码自测，用 `var match = Match.New(false)` 让瓦伦希娜站左，改传 `true` 让维吉里乌斯站左。两种站位都要显式设 `match.Platforms = true`。每帧从同一个 `match` 构造左右两个 `StrategyFrame`，分别传入 `true` 和 `false`。拿到两个按键再调用一次 `Fight.Step(ref match, leftKey, rightKey)`，直到 `match.Over`。
