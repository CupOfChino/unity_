# ProjectDuel 八角笼 · 参赛规则

**所有脚本固定看到 0.2 秒前的对手。** 自己的动作、受击、命中反馈和输入即时。每局 60 Hz，在第 60 帧决策时，对手是第 48 帧的样子。开局不足 12 帧时只看到对手的初始状态。

先读[赛前须知](../Octagon/参赛区/赛前须知.md)。收到题目后自计 10 分钟，完成两个角色。独立作答，仅使用发给自己的资料。

## 怎么交

- 每套策略只交一个独立的 `.cs` 文件。用分配的作者前缀加 `Val` 和 `Verg`，文件名与公开类名完全一致。
- 将代码放进独立参赛包中的 `参赛区`，到点将两个文件私下交给裁判。临时投稿不需要注册、Unity 或 `.meta`。
- 命名空间为 `Duel.Core`，公开类提供公开无参构造，实现 [IDuelStrategy](../Assets/Duel/Core/Strategies.cs)，入口为 `public Key Next(StrategyFrame m)`。每局每侧各建一个实例，计数和固定随机种子放实例内，不依赖系统时间、共享可变状态或 Unity。[代码示例和长期接入游戏菜单的步骤](AddingStrategies.md)

## 每帧怎么出招

1. `m.Self` 和公共时钟取当前已结算帧。`m.Opponent` 的位置、朝向、动作、资源及历史按键均来自 `m.OpponentFrame = max(0, m.Frame - 12)`。返回这一帧按住的键，`Key.None` 全松，`Key.K | Key.L` 是同按。前后方向按自己和预估的对方位置判断，屏幕左右为 `Key.Left` 和 `Key.Right`。双击方向疾冲，`Jump` 跳，`Down` 下穿平台。空中逐段查 `Fight.CanAir(skill)`。
2. `J / K / L` 对应轻击、重击、技能。箭头表示命中或破防后再按，手动续段记得先松键。看即时的 `Self.Confirm` 预输入，等 `Opponent.CanBeChained` 亮起很可能已错过窗口。按本段 `Move.Wind` 算，普通接段窗口为前摇结束后第 4～10 帧，大招到第 14 帧。攻击可预输 11 帧。`m.Stop > 0` 时仍能预输，`m.Intro > 0` 时建议全松。两者都推进 `m.Frame`，战斗计时冻结。暂停时观察历史也冻结。
3. `Key.Dodge`（I）默认后闪，朝前可穿身。`Key.Guard`（U）普通格挡每刀花 8 体力，承受 20% 直接伤害。地面自由状态且 `ParryLock` 归零时，新按有 5 帧完美格挡机会。受击时若 `m.Self.CanEscape(m.Opponent)`，新按 U 可花 1 豆解控，冷却 300 有效帧。混乱和大招连段内无法解控。这里传入的对手有延迟，最终由引擎按真实状态判定。
4. 体力看 `Self.Stamina`，手动起手 J、K、L 基准消耗分别为 5、10、15。每帧用 `Self.Kit` 查当前形态，对手出招时用 `Opponent.Move` 查当时的前摇。开刀到命中可能小于 12 帧，建议结合接近方向和距离提前防守。无需额外延迟按键或对手信息。混乱值达到 600 后还需终结击触发混乱，击飞后只能追伤一次。

## 两边的关键选择

| 角色 | 连段举例 | 资源 |
|---|---|---|
| 瓦伦希娜 `Role.Val` | 解象 L → K+L → L → L。预知眼有效时完美闪避后可用 J → J 解兔 | 5 发。每段新按 `Key.Special`（W）配合攻击花 1 发。普通段倍率加 10 个百分点、前摇少 2 帧，[指定枪刃段](PartnerMechanics.md#巴勒莫铳剑)加 30 个百分点、少 3 帧。解象第 2、3 刀属枪刃段。强化第 4 刀则正常命中硬直从 21 帧升至 24 帧 |
| 维吉里乌斯 `Role.Verg` | 常态「闭嘴」J → K+L → L → L。绽放后 J → K → K 转盲血，L → L → L 第二拍可蓄力 | 开局 600 盾。两形态血泪令直接伤害 ×1.05，独立攻击起手付 45，先盾后血。续段免费。扣费后第 15 个有效帧恢复收费，期间免费起手不刷新。直接攻击与高温装置打掉的生命回吸 10%，自身低于半血回吸 15% |

**补给**　落地站立或走动时持续按 W。缺弹用 42 有效帧装满，破盾禁盾 480 帧后用 60 帧开盾。看 `ResupplyTicks`，松手、出招、受击、防御、闪避、疾冲或起跳都会清空进度。补给结束后先松 W 再用。若要强化解象第二刀，该拍同时提交 `Key.Special | Key.K | Key.L`。

**满 3 豆**　看 `Self.Charged`，落地后按后方向 + J。瓦伦希娜发动处置。维吉里乌斯常态先绽放，保留 1.5 豆，此后攒豆翻倍，再满可发动葬礼。处置和葬礼另需 20 体力，首刀命中后逐拍再点四次 J，打断不退豆。完整指令和数值可查 `Roster.cs` 和 `MoveBook.cs`。

**处置首刀**　特写结束后的前 12 个动作帧可承受攻击，仍会扣血，致命伤照常结算。`Self.OpeningArmor` 是含当前帧的剩余霸体时间，命中停顿和特写不消耗。第 13 帧起恢复正常判定。首刀通常在第 18 帧生效，同时按 W 提前到第 16 帧，中途补 W 只影响动作进度。对手可在特写中按住 U 防守，看到的 `Opponent.OpeningArmor` 同样晚 12 帧。

## 在同一规则下自测

每组对阵打双高台和无高台两种场地。各测两端（225、3575）和四分位（950、2850），再换边，共 8 局。包根目录运行 `dotnet run -c Release` 即可。以下只演示一组双高台四分位开局。左右策略均为新实例。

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
