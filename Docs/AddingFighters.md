# 新增角色与技能

## 先用第三个角色跑一局

开发时每名角色用一份 JSON。先从下表复制一份到 `Assets/Duel/Resources/Duel/Fighters/`，首次使用可新建目录。只复制想试玩的角色文件，格式文件留在 Tools。三张示例可以同时安装。

| 选哪份 | 编号 | 可以直接试什么 |
|---|---:|---|
| [试作新兵 · 最小卡](../Tools/FighterStarter.json) | 903 | A 模板，只填七项必需字段。贴近后按住 J 打出拔刀、上挑、落刃 |
| [试作剑士 · 完整 A 卡](../Tools/FighterExample.json) | 901 | 自定义数值、普通续招、双键分叉和大招。按 J → J+K → K 打出追刺，满气时后 + L → L → L 发动破阵 |
| [试作近卫 · 完整 B 卡](../Tools/FighterExampleB.json) | 902 | 短剑、护盾、血泪和独立特写。L → K 接刺入，后 + J → J → J 打出折返，满气时前 + L → L → L 发动破晓 |

1. **改名和编号。** 复制现有角色时，换掉根级 `id` 和所有 `routes[].id`。角色之间不能重号，各角色的路线之间也不能重号。示例中 902 使用 9021、9022，方便查找。
2. **先检查，再开局。** 用下面的格式文件检查候选卡。退出 Play 后让 Unity 导入，再次按 Play。角色按文件名注册，默认 F4 切换玩家，F5 切换对手，Tab 交换。策略对战用玩家席、「简单陪练」或「原版电脑」选人，「白龙娘」固定使用瓦伦希娜。
3. **练习和复盘。** F2 进训练，F6 满气重开，F3 回放。箭头表示命中后再按，连按同一键也要先松手。试作剑士从 D 级打完整套追刺，三段依次回 2%、3%、5.15%，合计 10.15%。试作近卫完整折返只在起手付 30 点盾。
4. **卸下测试卡。** 退出 Play，通过 Unity 的 Project 窗口将测试角色移出 Resources，再开局确认轮换恢复。日常游戏不读取 Tools。无额外角色时，从仓库根目录运行独立程序的 `-duelSmoke` 会临时安装试作剑士验证流程。

### 写卡前的格式检查

[角色卡格式](../Tools/FighterCard.schema.json)列出了可写字段、A/B 动作名、数值范围和指令组合。支持 JSON Schema 的编辑器可将角色 JSON 关联到该文件。也可以从工程根目录用 PowerShell 7 检查（本机 7.7 已验证），把命令中的样例路径改为自己的卡。

```powershell
Test-Json -LiteralPath './Tools/FighterExampleB.json' -SchemaFile './Tools/FighterCard.schema.json'
```

检查通过说明字段和结构符合新卡约定。还要在 Unity 中验证编号是否冲突、续招能否抵达、终结段是否正确、图片与语音是否存在。现有加载器遇到坏卡可能中断启动，此时先移出该卡，按 Console 的第一条错误修正。格式文件面向新卡，旧包不经该文件也能按原有规则读取。

## 一份 JSON 定义一个角色

| 字段 | 约定 |
|---|---|
| id、name、hint | id、name 必填。使用稳定且唯一的整数 ID，从 100 开始。hint 可选，用于底部操作提示 |
| rig | A 和 B 是当前两套动作与特效模板。A 原图朝左，B 原图朝右。换皮和重新组合路线时沿用其中一套 |
| stats | 角色的最大生命、攻击力、攻击等级、防御等级与移动速度。见下表 |
| skills | 本角色的技能倍率与普通连招覆盖。省略时沿用模板 |
| light、heavy、special | 分别为 J、K、L 的起手，用所属模板的 Skill 名称。普通长按路径仍走 Move.Chain |
| invulnerableFrames、future | 闪避无敌帧数为 1 至 19。future 启用加速的未来 |
| weapon | 默认 None。A 模板可选 Palermo 铳剑，B 模板可选 Gladius 短剑 |
| bloodShield、bloodTears | 独立开关，分别启用鲜血护盾、血泪。旧包可继续用 barrier 启用旧屏障，与 bloodShield 互斥 |
| routes | 手动招式数组。每一条是该角色独立的指令和逐拍流程 |
| voices | 独立的语音库名。只匹配本库的事件，没有录音可留空 |
| poses、walk、run | 可选的静态姿势覆盖和步态帧。未提供时回落到模板 |

### 角色数值与技能倍率

[角色卡](../Assets/Duel/Core/FighterStats.cs)中攻击力与等级分开设置。两个内置角色均有 3000 最大生命，攻击力 75，速度 0。A 模板瓦伦希娜为 77 攻、79 防，B 模板维吉里乌斯为 93 攻、89 防。旧包省略整个 `stats` 时继承对应模板。旧包只缺 `attackPower` 时默认为 75。武器和被动需要单独配置。

| stats 字段 | 整数范围 | 效果 |
|---|---|---|
| maxHp | 1–1,000,000 | 本角色生命上限及混乱阈值的基数 |
| attackPower | 1–10,000 | 每段伤害的基数，默认 75 |
| attackLevel | 1–10,000 | 参与伤害修正与拼刀回能比较 |
| defenseLevel | 0–10,000 | 与对方攻击等级比较计算减伤。格挡消耗体力 |
| speed | −90 至 300 | 每点增加 1% 移动速度。0 表示原速 |

```json
{
  "stats": { "maxHp": 3200, "attackPower": 100, "attackLevel": 85, "defenseLevel": 82, "speed": 1 },
  "skills": [
    { "skill": "Point", "multiplier": 0.8, "light": "Sever" },
    { "skill": "Cut", "multiplier": 1.1, "heavy": "Pierce" }
  ]
}
```

- 这是[试作剑士](../Tools/FighterExample.json)的局部配置。示例显式把攻击力从默认的 75 改为 100。J 起手 `Point` 的基础伤害为 100 × 0.8 = 80，再按 J 直接接 `Sever`。K 起手 `Cut` 以 1.1 倍攻击结算，再按 K 接 `Pierce`。实际伤害还受攻防等级差、连击和终结奖励影响。
- 每个 `skills` 项填写唯一的 `skill` 和正数 `multiplier`（0.0001 至 100）。载入时四舍五入到小数点后四位，核心用整数表示，8000 即 0.8 倍。同一角色复用该动作时共用该倍率，其他角色不受影响。
- 项内 `light`、`heavy`、`special` 分别覆盖本段命中后点 J、K、L 的去向。省略某项保留模板分支，写 `"None"` 关闭对应分支。三个分支全部关闭即终结技。连招不能成环，禁止混用另一套动作模板。手动分叉的首段必须可从普通起手到达。
- 编辑内置角色时，在 [Roster.cs](../Assets/Duel/Core/Roster.cs) 的 `FighterKit` 传入 `stats` 和可选的 `skills`。例如 `new SkillOverride(Skill.Point, 8000, light: Skill.Sever)`。运行时读取 `kit.GetMove(skill)` 获取角色实际配置，`MoveBook.Get(skill)` 仅返回共享模板。调整路线后同步更新 `hint`，使用逻辑键 J、K、L 让改键提示自动替换。

### 平台状态

状态保存在每名战斗者的快照中，重开按配置初始化。拼刀与完美格挡可叠加「加速的未来」，每层提高 1 点拼刀值，最多 3 层，300 个有效帧未刷新则清空。旧包启用 `barrier` 时仍按完美格挡 40 点、解控 60 点取高值。内置维吉里乌斯使用 `bloodShield`，开局 300，破盾后禁盾 10 秒。

[武器效果](../Assets/Duel/Core/WeaponEffects.cs)按动作标识和前一段动作判断触发条件，重组连招时请检查共用的起手与末段。维吉里乌斯专属的 1.05 倍只写入内置角色卡，B 模板与短剑本身不附加这项加成。若同时装备铳剑和鲜血护盾，缺弹时先用 1 秒装弹，再单独计时 1 秒开盾。查看[逐段结算](PartnerMechanics.md)。

新效果放在 [PlatformEffects.cs](../Assets/Duel/Core/PlatformEffects.cs) 中，触发后由 `Read` 提供数值和时限。脚本策略也可用它读取自己或对手的状态。用长度为 `PlatformEffects.Capacity` 的 `StatusView[]` 接收，仅读取返回数量内的项。画面层的 `DuelHud.StatusRow` 只负责图标和显示，新增种类时同步扩展容量与布局。

### 定义路线

- 每条路线提供全局唯一的整数 id、名称 name、后续按键 button 和动作列表 beats。cost 表示体力消耗，省略时为 0。button 是后续单次按键，beats 按顺序列出 2 至 8 个模板动作。最后一个必须是终结动作，前面的动作必须可续。普通路线的最晚接段为 W+10，大招为 W+14。
- 后方向起手用 direction 为 -1，前方向用 1。命中后分叉用 chord，如 `J+K`，并把共用起手写在 beats[0]。同一个起手目前允许一条双键分叉，分叉额外消耗 cost。两项都省略时表示完美闪避后的派生，每角色最多一条。当前配置闪避派生时会自动显示预知眼。
- 所有角色统一按实际命中和防守事件蓄力，沿用旧配置时忽略路线奖励。大招需要方向、`"super": true`、intro 和 portrait，每个角色最多一招。旧角色包的正数 marks 仅兼容为大招标记，不再决定消耗。intro 是特写逻辑帧数，portrait 填姿势键名。大招蓄力和消耗绑定在路线。把大招末段直接作为普通动作时也会继承它的倍率，需要单独检查。较慢的普通派生只在实际接上时补足对手的受击时间。长连招仍要检查 120 帧保护上限、墙边追击和末拍前摇。
- 一次性动作、数值与碰撞定义见 [MoveBook.cs](../Assets/Duel/Core/MoveBook.cs)。[Roster.cs](../Assets/Duel/Core/Roster.cs) 负责按 ID 绑定角色与招式。[FighterPack.cs](../Assets/Duel/Runtime/FighterPack.cs) 将内容文件编译成同一种定义。模板的动作名称和时序可查 [Choreography.cs](../Assets/Duel/Runtime/Choreography.cs)。开发时遇到重复 ID、无效按键或混用不兼容模板会报错。

### 替换美术和语音

姿势字段看样例。image 相对 `Resources/Duel/`，不带扩展名。x、y 为从原图左上角量出的落脚点。静态 poses 的 key 与 [rig.json](../Assets/Duel/Resources/Duel/rig.json) 去掉 A/ 或 B/ 后一致。自定义 walk 和 run 各自填有序帧数组，按真实移动距离采样，步态资源朝右。做全新造型时同时覆盖待机、受击、防御、闪避、走跑、全部用到的攻击姿势和大招特写，避免漏帧露出原模板。

语音放在 `Resources/Duel/Voice/`，对应事件表放在 `Resources/Duel/VoiceBanks/`，结构参考 [voices.json](../Assets/Duel/Resources/Duel/voices.json)。bank 对应角色 voices，clip 不带扩展名。event 可写动作名、前一动作/当前动作、perfect、intro/路线ID。内置路线使用枚举名，外部路线使用十进制 ID。priority 从 0 到 3，3 保留给大招。gain 为播放音量，subtitle 为空时不显示。长台词可用 split 指定切换帧、index 指定字符切分位置。避免重复注册同库同事件。

## 边界与验证

角色包随 Unity 工程导入和构建。独立版更新角色需要重新构建。当前可以添加角色、替换贴图与语音、重排指令并复用两套演出。全新动作判定、特殊资源规则和新特效模板仍需 C#，见[增加一段动作](../CONTRIBUTING.md#增加一段动作)。对战仍为本机 1 对 1，尚无联机同步、运行时热加载或图形化编辑器。

训练木桩长按空格发送固定的 J → K → J → L → J → K，重排续招后可能提前结束。练习解控时可用内置角色作木桩。新增动作或装备时同步核对格式文件和两套模板的可用动作。

交付时把自有或获准使用的素材和对应 meta 一起提交，记录来源。执行 [协作指南](../CONTRIBUTING.md) 的战斗检查、资源验证、独立程序冒烟测试。输入回放只保存当前局，修改角色配置后重新录制。
