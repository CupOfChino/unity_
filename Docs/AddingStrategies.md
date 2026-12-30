# 给角色接入对战策略

**只参加八角笼时**，请按[临时投稿说明](../Octagon/README.md)交文件。下方示例可直接将类和文件都改名为 ExampleVerg，放到 `Octagon/参赛区` 即可。练习用 [Octagon/样例区](../Octagon/样例区)。只有需要长期加入游戏菜单时才用以下注册流程。

每名作者可以单独维护一个 C# 文件。先看[策略接口与注册表](../Assets/Duel/Core/Strategies.cs)，通用策略可参考[简单陪练](../Assets/Duel/Core/PracticePartner.cs)的停步、出招和两次轻击。专属策略见[白龙娘的瓦伦希娜](../Assets/Duel/Core/WhiteDragon.cs)。战斗规则和角色数值仍由游戏统一处理。

## 写一份维吉里乌斯策略

下面的入门示例只做地面接近和出刀。完整对战可参考 `AirTactics`，读取 `StrategyFrame.Platforms`、双方的 `Y`、`SpeedY`、`Airborne` 和 `OnPlatform` 估计出手后的高度差。跳跃和下穿分别使用 `Key.Jump`、`Key.Down`，松开后才能再次触发。起手或派生前用 `Fight.CanAir(skill)` 检查空中许可。

在 `Assets/Duel/Core/ExampleStrategy.cs` 新建以下示例。它会走近对手，在距离不超过 320 时点一次轻击。320 是这份策略的出手选择，实际命中由游戏判定。

```csharp
namespace Duel.Core
{
    public sealed class ExampleStrategy : IDuelStrategy
    {
        public Key Next(StrategyFrame m)
        {
            if (m.Over || m.Knockout || m.Intro > 0 || m.Unmask > 0 || m.Stop > 0 || !m.Self.Free)
                return Key.None;

            int dx = m.Opponent.X - m.Self.X;
            if (System.Math.Abs(dx) > 320)
                return dx > 0 ? Key.Right : Key.Left;
            return (m.Self.Previous & Key.J) == 0 ? Key.J : Key.None;
        }
    }
}
```

在 `Strategies.cs` 的 `Strategies.All` 数组中追加一项，保留其他作者的注册项。

```csharp
new Strategy("示范", Role.Verg, () => new ExampleStrategy()),
```

第二个参数指定角色。专用策略填 `Role.Verg` 或 `Role.Val`，通用策略填 `null`，允许在菜单选角色。每局每侧都要创建新实例。提交时带上 Unity 为脚本生成的 `.meta` 文件。

## 给操作者挂头像

可选的第四个参数为头像资源名，例如 `new Strategy("猫猫瓦", Role.Val, () => new CatVal(), "Cat")`。同一作者的不同策略可共用一张图。没有此参数时在选角页使用默认电脑图案，战场上保留文字显示。真人当前使用默认人像。选角页和战场共用裁切、席位金红边与缓存，头像随操作者切换。

### 本机挑战席

联赛的三位守擂者和公开高级陪练在 [Benchmarks.cs](../Assets/Duel/Core/Training/Benchmarks.cs) 分开注册。公开训练稿保存在同目录，发题工具逐个列出文件。公开稿来自第三届 Boss 挑战赛的猫猫瓦、猫猫里恩和大肥鱼维导，沿用 DUL9 条件和决策。维导陪练版去掉了自由训练中直接松键的限制。原始封稿不动。

拉取工程后，Unity 和正式裁判直接编译[三份小 Dot 守擂稿与注册表](../Assets/Duel/Core/LocalOperators/Boss/)，无需另行安装或取得旧赛档案。在「人机对战」切换 2P 操作者即可挑战，旧版独立客户端需重新构建。参赛包、公开练习包和样例赛均不加载守擂稿。

维护者有原始封稿时，可运行 `pwsh -File Tools/Install-BossRoster.ps1` 复核。默认从本机 `Octagon/归档/第三届Boss挑战赛/封稿` 取稿，也可以用 `-Archive` 指定含封稿目录的赛事根目录。工具先校验原稿指纹，再调整命名空间、DUL9 编译开关和空白格式。遇到本地逻辑不同的版本会停止。更新阵容时同步裁判编译清单、回放头像、联赛校验和说明。

[选角菜单](../Assets/Duel/Runtime/StrategyMenu.cs)先复制公共策略列表，再通过可选的 `AddLocal` 注册本机挑战席。此处只编译已审核的可信脚本。把本机确定启用的策略放在 `Assets/Duel/Core/LocalOperators/`，将注册代码放在 `Assets/Duel/Runtime/LocalOperators/`。除固定守擂阵容和所需 Unity 元数据，个人扩展继续由 Git 忽略。

```csharp
namespace Duel.View
{
    public sealed partial class StrategyMenu
    {
        static partial void AddLocal(System.Collections.Generic.List<Duel.Core.Strategy> list)
        {
            list.Add(new Duel.Core.Strategy("示范", Duel.Core.Role.Verg,
                () => new Duel.Core.ExampleStrategy(), "Cat"));
        }
    }
}
```

同一脚本只注册一次。选定角色、创建实例、观察延迟均沿用普通策略流程。`AddLocal` 只影响选角，裁判只额外编译 Boss 子目录里列明的四个文件，发题工具不读取任何私稿。回放仍按输入重演。若投稿使用条件编译，确认编译标记与实战版本一致，并校验本机策略与赛区副本的哈希。

把透明正方形 PNG 放入 `Assets/Duel/Resources/Duel/Operators/`，文件名与参数一致。导入器只对这个目录开启像素读取，便于菜单和战斗共用缓存的圆形头像。普通图片居中取正方形。小 Dot 的四格图按[操作者头像](../Assets/Duel/Runtime/DuelHudOperators.cs)指定第一格的脸部范围。若换成不同排布的图集，同步更新取样范围和资源清单。

## 逐帧决策

- 游戏每秒推进 60 个逻辑帧。`Self` 即时，`Opponent` 固定延迟 12 帧（0.2 秒）。`OpponentFrame` 是对手快照的帧号。开局前 12 帧只见初始状态。命中确认读 `Self.Confirm`，手动大招续段读 `Self.LinkReady`。拼刀或格挡后仍可续段，详见[大招接段](StrategyDuel.md#三位角色的关键选择)。自测使用[同一份视角历史](StrategyDuel.md#在同一规则下自测)。`Left` 和 `Right` 始终指向屏幕左、右，换边后要重新判断前进方向。
- 返回本帧按住的[逻辑动作](../Assets/Duel/Core/MoveBook.cs)。`Key.None` 表示松开所有键，`Key.K | Key.L` 表示同时按重击和技能，`Key.Special` 对应默认 W。角色卡里的 special 技能仍用 `Key.L`。手动接段需要重新按键，详见[手搓与预输入](Design.md#手搓与预输入)。
- `Stop` 是命中停顿剩余帧，停顿中仍可预输入。`Intro` 是大招特写剩余帧，`Unmask` 是里恩摘面特写剩余帧。对应的 `IntroSide`、`UnmaskSide` 为 1 表示己方发动，−1 表示对方发动。特写会记录哪些键已松开，不会保存下一招的输入。此时可返回 `Key.None`，结束后再按。
- 每帧通过 `m.Self.Kit` 读取当前形态。用 `Kit.Stats` 和 `Kit.GetMove(skill)` 查基础配置。对方已出招时读 `m.Opponent.Move` 可见前摇缩短和 W 强化。里恩的武器在挥出前对另一席隐藏，此时返回基础模板。用 `AttackLevel`、`DefenseLevel`、`Speed` 读取该快照中的等级和速度。读取[已装备状态](AddingFighters.md#平台状态)时可以在策略实例内复用数组。
- 防守直接看 `m.Self.Stamina`。接刀时满 `Fight.GuardCost`（8 点）才能普通格挡，承受 20% 直接伤害。体力不足时仍可尝试完美格挡。当前评级给出的能量获取效率读 `m.Self.Style.PowerEfficiency`，范围 100 到 118。受击获得的能量只按对手直接攻击造成的实际失血计算。
- `m.Self.CanResupply` 表示缺弹、破盾且禁盾时间已过，或里恩有豆且有武器尚未登记。补给时持续返回 `Key.Special`，可附带后退方向。装满五发需要 `PlatformEffects.ReloadTime`（42 个有效帧），开盾需要 `PlatformEffects.ResupplyTime`（60 帧）。进度看 `ResupplyTicks`，禁盾看 `ShieldLock`。格挡、出招、闪避、疾冲、起跳、受击和松键都会清空进度。
- `m.Self.CanEscape(m.Opponent)` 同时检查受击窗口、至少 1 颗能量豆和 5 秒冷却。窗口内要新按一次 `Key.Guard`。解控扣 1 颗，下一颗的积攒进度不变。对手剩余段数有 12 帧延迟，解控能否成功按实际状态结算。可比较当前血量和对方预估剩余段数，再决定是否留到 3 颗开大。
- `EnergyCount` 为整颗数量，`EnergyRemainder` 为下一颗的进度，每颗为 10000 单位。总量 `EnergyUnits = EnergyCount * Fight.EnergyUnit + EnergyRemainder`，上限 30000。`Power` 和 `PowerFraction` 仅提供兼容旧格式的百分比读数，会截去尾数。判断解控请用 `CanEscape`，判断角色大招就绪用 `Charged`。里恩看登记是否已满，另两人看 3 颗豆。
- 把连招进度、冷却计数和随机种子存在实例字段里。用 `m.Frame` 计时，避免依赖系统时间、Unity 渲染帧或共享可变状态。策略只交按键，不修改 `Fight` 或角色配置。

## 让策略用好 W 和形态切换

**先判断当前动作。** 以下片段适合插在策略已处理受击解控、连段和特写后的空闲决策中。距离 1200 只是后退补给的示例门槛。对方高速接近时，可以松开 W 改为防守。

```csharp
var self = m.Self;
int gap = System.Math.Abs(m.Opponent.X - self.X);
Key back = self.X < m.Opponent.X ? Key.Left : Key.Right;
if (self.Free && !self.Airborne && self.JumpStart == 0 && self.LandLag == 0 &&
    self.CanResupply && gap > 1200)
{
    if (self.ResupplyTicks == 0 && (self.Previous & Key.Special) != 0) return Key.None;
    return back | Key.Special;
}
if (self.Free && self.Kit.Weapon == Weapon.Palermo && self.Ammo > 0 &&
    self.Stamina >= 10 && gap < 400 && (self.Previous & (Key.K | Key.Special)) == 0)
    return Key.Special | Key.K;
```

- **判断换弹机会**　对手满足 `m.Opponent.NeedsAmmo && m.Opponent.ResupplyTicks > 0` 时，用 `PlatformEffects.ReloadTime - m.Opponent.ResupplyTicks` 估算剩余有效帧。把接近和出刀时间都算进去，最后一帧命中仍能打断。对方也能松手防御。
- **瓦伦希娜**　每次按 W 最多强化一段。想强化下一拍，先松开 W 和攻击键，再把 W 与这拍输入一起提交。读 `Boosted` 确认结果。解象第二、三刀各加 30 个倍率百分点，终斩加 10 个百分点并在正常命中时延长 3 帧硬直。可用 `self.Ammo` 决定是否留弹给收尾。解兔检查 `RabbitTime > 0`，迎招前闪绕背成功时即使 `Perfect` 为假也可派生。仍在闪避动作中时等 `EarlyCounter` 再按 J。未来层数能缩短普通起手的前摇，拼刀值不变。
- **血泪**　维吉里乌斯两种形态按起手前生命判断，`self.Hp * 4 > self.MaxHp * 3` 时付最大生命 2%，否则 1.5%，优先扣盾。支付后，`self.BloodTearLock` 设为 `PlatformEffects.BloodTearLockDuration`（15 帧）。每个有效帧先减计时再处理出招，读到 1 时下一个有效帧独立起手就要付费。免费起手不会刷新计时。两种形态的吸血比例都在 `self.Hp * 2 < self.MaxHp` 时由 10% 升至 15%，护盾另看 `self.Shield`。
- **维吉里乌斯**　用 `self.Charged` 和 `self.Kit.Ultimate` 判断当前能发动什么。常态不足 3 颗时，后 + J 是我将开拓道路，攒满后同指令优先发动血之洗礼。`Transforming` 表示正在绽放，`Transformed` 表示已切换形态。绽放完成后保留 1.5 颗，前 600 个有效帧积攒速度翻倍。`self.BloomBoostRemaining` 是剩余帧数，`self.EnergyGainMultiplier` 是当前倍率。再次攒满 3 颗且体力至少 20 时，后 + J 发动葬礼，首击突击，命中、被挡或拼刀后逐拍再按四次 J。
- **选择分支**　手动路线中检查 `Confirm`、`FullRoute`、`RouteKey` 和对方的 `CanBeChained`。若首拍属于 `Starter`，可通过 `self.Kit.Branch(self.Skill)` 查询分叉。例如绽放后首拍 J 命中，续 J 可完成内出血，改按 K 再点 K 走溺死于血中。望血斩第二段 `Skill.BloodBurst` 可以按住 L 蓄力，最多 16 帧。松开后要再点一次 L 才能接末段。蓄满给了对方恢复防御的时间，建议结合对方的体力判断是否蓄力。

具体决策可对照[原版电脑](../Assets/Duel/Core/Sparring.cs)和[白龙娘](../Assets/Duel/Core/WhiteDragon.cs)。上面的示范策略仅演示走位与点按轻击，不会主动切换形态。

## 接入里恩策略

参赛包中用 `ExampleRien.cs` 和同名公开类。只在裁判另行约定时提交里恩。长期加入菜单则把源文件放入 `Assets/Duel/Core/`，在 `Strategies.All` 注册 `new Strategy("示范里恩", Role.Rien, () => new ExampleRien())`。同名类仅保留一份参与编译。

以下是 `Next` 内的出招片段。先处理特写、受击和解控。进攻可优先追小花，也可以为了更远距离选择 K。换手判断和编号查[里恩的决策窗口](StrategyDuel.md#里恩的决策窗口)。

```csharp
var self = m.Self;
if (m.Unmask > 0 || m.Intro > 0 || self.IsSuper) return Key.None;
Key front = self.X < m.Opponent.X ? Key.Right : Key.Left;
if (self.Attacking && self.Confirm && !self.Move.Ender)
    return front | (self.Stamina >= 15 ? self.R.OrderKey : self.RouteKey);
if (!self.Free) return Key.None;
if (self.Charged)
    return (self.Previous & Key.Finale) == 0 ? Key.Finale : Key.None;
int distance = System.Math.Abs(m.Opponent.X - self.X);
if (self.CanResupply && self.R.Count >= 7 && !self.Airborne && self.LandLag == 0 &&
    self.JumpStart == 0 && (self.ResupplyTicks > 0 || distance > 1000))
    return self.ResupplyTicks == 0 && (self.Previous & Key.Special) != 0 ? Key.None : Key.Special;
if (distance > 620) return front;
Key attack = self.Stamina < 15 ? Key.J : distance > 380 ? Key.K : self.R.OrderKey;
return (self.Previous & attack) == 0 ? front | attack : Key.None;
```

判断换相读 `Self.R.Open`，首次降至 55% 后自动摘面。补缺使用 `Key.Special` 连续 30 个有效帧，成功只补一把。普通攻击和狂乱都能在空中起手。狂乱按 F 的逻辑动作 `Key.Finale`，后 + J 仍是普通攻击输入。命中确认、空中补跳和解控都以当前正式核心为准。

## 验证接入

1. 等 Unity 编译完成，运行 **Duel → Run combat checks**，查看 Console 的检查结果。
2. 打开 [Arena](../Assets/Scenes/Arena.unity) 并按 Play。选「双电脑观战」，切换两边的电脑为「白龙娘」对「示范」，锁定两席后开始观战。再按 Esc → 角色选择，反过来选一次，确认维吉里乌斯从两侧都会走近出刀。
3. 按 **F3** 核对刚才的回放，再按 **R** 重开检查策略状态已重置。回放使用当局记录的双方逻辑按键，里恩还会复用开局抽取种子，不会重新执行脚本。若策略使用 W 或变身，核对两侧观战栏的 W、弹槽、护盾、形态和能量豆进度是否逐帧一致。改过脚本后要开新局看效果。
4. 切到「人机对战」，选择「示范」作对手，尝试绕到它背后，检查换边后是否仍能追击。快捷键以[当前键位设置](../README.md#开始试玩)为准。
