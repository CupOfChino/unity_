# 给角色接入对战策略

每名作者可以单独维护一个 C# 文件。先看[策略接口与注册表](../Assets/Duel/Core/Strategies.cs)，通用策略可参考[简单陪练](../Assets/Duel/Core/PracticePartner.cs)的停步、出招和两次轻击。专属策略见[白龙娘的瓦伦希娜](../Assets/Duel/Core/WhiteDragon.cs)。战斗规则和角色数值仍由游戏统一处理。

## 写一份维吉里乌斯策略

在 `Assets/Duel/Core/ExampleStrategy.cs` 新建以下示例。它会走近对手，在距离不超过 320 时点一次轻击。320 是这份策略的出手选择，实际命中由游戏判定。

```csharp
namespace Duel.Core
{
    public sealed class ExampleStrategy : IDuelStrategy
    {
        public Key Next(StrategyFrame m)
        {
            if (m.Over || m.Knockout || m.Intro > 0 || m.Stop > 0 || !m.Self.Free)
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

## 逐帧决策

- 游戏每秒推进 60 个逻辑帧。两边都读取上一帧的状态副本，`Self` 永远是自己，`Opponent` 是对方。`Left` 和 `Right` 始终指向屏幕左、右，换边后要重新判断前进方向。
- 返回本帧按住的[逻辑动作](../Assets/Duel/Core/MoveBook.cs)。`Key.None` 表示松开所有键，`Key.K | Key.L` 表示同时按重击和技能。手动接段需要重新按键，详见[手搓与预输入](Design.md#手搓与预输入)。
- `Stop` 是命中停顿剩余帧，停顿中仍可预输入。`Intro` 是大招特写剩余帧，特写中 `IntroSide` 为 1 表示己方发动，−1 表示对方发动。
- `m.Self.Kit.Stats` 是角色卡的基础属性。用 `m.Self.Kit.GetMove(skill)` 查该角色实际的倍率和后续分支。用 `m.Self.AttackLevel` 和 `m.Self.DefenseLevel` 读取叠加状态后的等级。读取[已装备状态](AddingFighters.md#平台状态)时可以在策略实例内复用数组。
- 防守直接看 `m.Self.Stamina`。接刀时满 `Fight.GuardCost`（8 点）才能普通格挡，承受 20% 直接伤害。体力不足时仍可尝试完美格挡。当前评级给出的回气效率读 `m.Self.Style.PowerEfficiency`，范围 100 到 118。受击回气只认对手实际打掉的直接生命。
- `m.Self.CanResupply` 表示有补给需求且当前允许补给。安全时持续返回 `Key.Guard`，进度看 `ResupplyTicks`。连续守满 1 秒（60 个有效帧）完成补给，松手、挨打、普通或完美格挡均会打断。破盾禁盾时间看 `ShieldLock`。
- `m.Self.CanEscape(m.Opponent)` 同时检查受击窗口、30 点气力和 5 秒冷却。需要新按一次 `Key.Guard`。有大招的角色可比较当前血量和对方剩余段数，再决定是否留气。`Power` 为整数百分比，`PowerFraction` 为百分比小数部分的百分之一，例如 1 和 5 表示 1.05%。
- 把连招进度、冷却计数和随机种子存在实例字段里。用 `m.Frame` 计时，避免依赖系统时间、Unity 渲染帧或共享可变状态。策略只交按键，不修改 `Fight` 或角色配置。

## 验证接入

1. 等 Unity 编译完成，运行 **Duel → Run combat checks**，查看 Console 的检查结果。
2. 打开 [Arena](../Assets/Scenes/Arena.unity) 并按 Play。按 **Esc → 策略对战**，观战时选「白龙娘」对「示范」，再反过来选一次，确认维吉里乌斯从两侧都会走近出刀。
3. 按 **F3** 核对刚才的回放，再按 **R** 重开检查策略状态已重置。回放使用当局记录的双方按键，改过脚本后要开新局看效果。
4. 切到「亲自挑战」，选择「示范」作对手，尝试绕到它背后，检查换边后是否仍能追击。快捷键以[当前键位设置](../README.md#开始试玩)为准。
