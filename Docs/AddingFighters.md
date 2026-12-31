# 新增角色与技能

<a id="先用第三个角色跑一局"></a>

## 先用一张示例卡跑一局

开发时每名角色用一份 JSON。先从下表复制一份到 `Assets/Duel/Resources/Duel/Fighters/`，首次使用可新建目录。只复制想试玩的角色文件，格式文件留在 Tools。三张示例可以同时安装。

| 选哪份 | 编号 | 可以直接试什么 |
|---|---:|---|
| [试作新兵 · 最小卡](../Tools/FighterStarter.json) | 903 | A 模板，只填七项必需字段。贴近后按住 J 打出拔刀、上挑、落刃 |
| [试作剑士 · 完整 A 卡](../Tools/FighterExample.json) | 901 | 自定义数值、普通续招、双键分叉和大招。按 J → J+K → K 打出追刺，攒满 3 颗能量豆后按「后 + L → L → L」 发动破阵 |
| [试作近卫 · 完整 B 卡](../Tools/FighterExampleB.json) | 902 | 短剑、护盾、血泪和独立特写。L → K 接刺入，后 + J → J → J 打出折返，攒满 3 颗能量豆后按「前 + L → L → L」 发动破晓 |

1. **改名和编号。** 复制现有角色时，换掉根级 `id` 和所有 `routes[].id`。角色之间不能重号，各角色的路线之间也不能重号。示例中 902 使用 9021、9022，方便查找。
2. **先检查，再开局。** 用下面的格式文件检查候选卡。退出 Play 后让 Unity 导入，再次按 Play。角色按文件名注册，在选角页用左右方向键切到新角色，核对待机姿势、特性和连招。中央每次显示三个头像，可翻至新增角色。两席分别锁定后确认开局。普通战斗中 F4 / F5 打开对应席的下一位预览，Tab 交换。选人用玩家席、「简单陪练」或「原版电脑」选人，「白龙娘」固定使用瓦伦希娜。
3. **练习和复盘。** F2 进训练，F6 带 3 颗能量豆重开，F3 回放。箭头表示命中后再按，手动路线连按同一键也要先松手。用试作剑士从 0 颗、D 级开始打完整套追刺，三段依次获得 600、900、1545 单位能量，合计 3045 单位（0.3045 颗）。攒满时不会继续累积。试作近卫完整折返只在起手付 45 点盾。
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
| light、heavy、special | 分别为 J、K、L 的起手，用所属模板的 Skill 名称。普通长按路径仍走 Move.Chain。卡里的 special 是 L，逻辑键 Key.Special 才对应 W |
| invulnerableFrames、future | 闪避无敌帧数为 1 至 19。future 启用加速的未来 |
| weapon | 默认 None。A 模板可选 Palermo 铳剑，B 模板可选 Gladius 短剑 |
| bloodShield、bloodTears | 独立开关，分别启用鲜血护盾、血泪。旧包可继续用 barrier 启用旧屏障，与 bloodShield 互斥 |
| routes | 手动招式数组。每一条是该角色独立的指令和逐拍流程 |
| voices | 独立的语音库名。只匹配本库的事件，没有录音可留空 |
| poses、walk、run | 可选的静态姿势覆盖和步态帧。未提供时回落到模板 |

### 角色数值与技能倍率

[角色卡](../Assets/Duel/Core/FighterStats.cs)中攻击力与等级分开设置。两套模板均有 3000 最大生命，攻击力 100，基础速度 0。A 模板为 77 攻、79 防，B 模板为 93 攻、89 防。旧包省略整个 `stats` 时继承对应模板。只缺 `attackPower` 时默认为 100，显式写入的 75 仍按 75 计算。

按 F1 看的是当前战斗属性。内置瓦伦希娜的「心」额外提供 6 防御等级与 3% 速度，维吉里乌斯的「心」提供 2% 速度与 10% 直接伤害。角色包复用 A、B 动作模板时不会自动获得这两项被动、预知眼资源或血之洗礼形态。武器和其他可选被动按字段配置。

| stats 字段 | 整数范围 | 效果 |
|---|---|---|
| maxHp | 1–1,000,000 | 本角色生命上限及混乱阈值的基数 |
| attackPower | 1–10,000 | 每段伤害的基数，默认 100 |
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

- 这是[试作剑士](../Tools/FighterExample.json)的局部配置。J 起手 `Point` 的基础伤害为 100 × 0.8 = 80，再按 J 直接接 `Sever`。K 起手 `Cut` 以 1.1 倍攻击结算，再按 K 接 `Pierce`。实际伤害还受攻防等级差、连击和终结奖励影响。
- 每个 `skills` 项填写唯一的 `skill` 和正数 `multiplier`（0.0001 至 100）。载入时四舍五入到小数点后四位，核心用整数表示，8000 即 0.8 倍。同一角色复用该动作时共用该倍率，其他角色不受影响。
- 项内 `light`、`heavy`、`special` 分别覆盖本段命中后点 J、K、L 的去向。省略某项保留模板分支，写 `"None"` 关闭对应分支。三个分支全部关闭即终结技。连招不能成环，禁止混用另一套动作模板。手动分叉的首段必须可从普通起手到达。
- 编辑内置角色时，在 [Roster.cs](../Assets/Duel/Core/Roster.cs) 的 `FighterKit` 传入 `stats` 和可选的 `skills`。例如 `new SkillOverride(Skill.Point, 8000, light: Skill.Sever)`。`MoveBook.Get(skill)` 返回共享模板，`f.Kit.GetMove(skill)` 读取当前形态配置，出招时读 `f.Move` 才含加速和强化修正。
- 调整路线后同步更新 `hint`。逻辑键 A、D、J、K、L、U、I、W 会跟随玩家改键，连招写成 `J → K → K`，组合键写成 `J + K`。连写的 `JKK` 不会被替换。角色卡的 `button`、`chord` 仍只用 J、K、L，W 随武器或护盾能力生效。

### 平台状态

状态保存在每名战斗者的快照中，重开按配置初始化。所有补给进度都用有效战斗帧计时，命中停顿与特写冻结进度。可逐项选用以下字段。

| 配置 | 生效规则 | 推荐检查 |
|---|---|---|
| `future: true` | 拼刀加 1 层，最多 5 层，每层速度 +1%。3 / 5 层减少普通起手 1 / 2 帧前摇。每 300 个有效帧减 1 层，叠层不刷新计时 | 完美格挡不加层。追击和大招前摇不变 |
| `weapon: "Palermo"` | 五发弹槽。每次 W 强化消耗一发，普通段倍率加 10 个百分点，[指定枪刃段](PartnerMechanics.md#巴勒莫铳剑)加 30 个百分点。长按 W 42 帧补满 | 检查非大招收尾强化后正常命中多 3 帧硬直。按住 W 不重复强化，空弹仍可出招 |
| `bloodShield: true` | 开局护盾取 600 和最大生命中的较小值，剩余生命不影响重新开盾量。破盾禁盾 480 帧，之后站立或走动时长按 W 60 帧开盾 | U 格挡和解控不补盾。与铳剑并用时先装弹，开盾从零重新计时 |
| `bloodTears: true` | 直接伤害 ×1.05。独立起手支付最大生命的 1.5%，向上取整，优先扣盾，至少留 1 血。按直接攻击和高温装置造成的实际失血回 10%，自身低于半血时回 15% | 续段免扣。支付后 15 个有效帧内再次起手免费且不刷新计时。核对恰好半血和低于半血时的回血 |
| `barrier: true` | 旧版屏障，完美格挡时保底 40 点，解控时保底 60 点 | 与 `bloodShield` 互斥 |

[武器效果](../Assets/Duel/Core/WeaponEffects.cs)按动作标识和前一段动作判断触发条件，重组连招时请检查共用的起手与末段。维吉里乌斯常态动作的 1.05 倍只写入内置角色卡，B 模板与短剑本身不附加这项加成。具体强化和流血结算另见 [Passives.cs](../Assets/Duel/Core/Passives.cs) 和[逐段结算](PartnerMechanics.md)。

新效果放在 [PlatformEffects.cs](../Assets/Duel/Core/PlatformEffects.cs) 中，触发后由 `Read` 提供数值和时限。脚本策略也可用它读取自己或对手的状态。用长度为 `PlatformEffects.Capacity` 的 `StatusView[]` 接收，仅读取返回数量内的项。新增种类时核对容量、[图标顺序和悬停说明](../Assets/Duel/Runtime/DuelHud.cs)。弹药已由[独立弹槽](../Assets/Duel/Runtime/DuelHudMagazine.cs)绘制，状态行会跳过它。

### 定义路线

- 每条路线提供全局唯一的整数 id、名称 name、后续按键 button 和动作列表 beats。cost 表示体力消耗，省略时为 0。button 是后续单次按键，beats 按顺序列出 2 至 8 个模板动作。最后一个必须是终结动作，前面的动作必须可续。普通路线最晚在 `Move.Wind + 10` 帧接段，大招为 `Move.Wind + 14`。这里的 Wind 指前摇帧数。
- 后方向起手用 direction 为 -1，前方向用 1。命中后分叉用 chord，如 `J+K`，并把共用起手写在 beats[0]。同一个起手目前允许一条双键分叉，分叉额外消耗 cost。两项都省略时表示完美闪避后的派生，每角色最多一条。当前配置闪避派生时会自动显示预知眼。
- 所有角色统一按实际命中和防守事件蓄力，沿用旧配置时忽略路线奖励。大招需要方向、`"super": true`、intro 和 portrait，每个角色最多一招。旧角色包的正数 marks 仅兼容为大招标记，不再决定消耗。intro 是特写逻辑帧数，portrait 填姿势键名。大招蓄力和消耗绑定在路线。把大招末段直接作为普通动作时也会继承它的倍率，需要单独检查。较慢的普通派生只在实际接上时补足对手的受击时间。长连招仍要检查 180 个有效帧（3 秒）的保护上限、墙边追击和末拍前摇。
- 一次性动作、数值与碰撞定义见 [MoveBook.cs](../Assets/Duel/Core/MoveBook.cs)。[Roster.cs](../Assets/Duel/Core/Roster.cs) 负责按 ID 绑定角色与招式。[FighterPack.cs](../Assets/Duel/Runtime/FighterPack.cs) 将内容文件编译成同一种定义。模板的动作名称和时序可查 [Choreography.cs](../Assets/Duel/Runtime/Choreography.cs)。开发时遇到重复 ID、无效按键或混用不兼容模板会报错。

### 在代码中扩展第二形态

现有 JSON 格式只描述一个形态。要实现形态切换，参考 [Roster.cs](../Assets/Duel/Core/Roster.cs) 中的维吉里乌斯。基础卡把 `nextForm` 指向同一角色编号、同一动作模板的第二张卡，第二张卡不能再串接。每个形态可以有自己的大招、语音库、起手和提示，路线编号仍要全局唯一。

1. 基础卡把单拍变身设为 `super: true, shift: true`。攒满 3 颗时，同方向同键的大招优先，否则保留原方向技。切换后根据 `fighter.Kit` 取当前卡，`Roster.Get(fighter.Role)` 始终返回基础卡。
2. 绽放后的普通手动起手用 `starter: true`。例如 J 首段后按 J 续内出血，改按 K 进入溺死于血中。代码中的单键分叉、单拍变身和专用血刃动作尚未开放给 JSON 卡。
3. `Transforming` 表示正在演出主动切换，`Transformed` 只选择第二张卡。此类大招起手消耗全部能量，默认切换完成时不返还，回气保持常速。第二形态的攻防与速度填在自己的 `stats`。血线触发的被动换相另行处理，勿复用会清空能量、输入和硬直的主动变身流程。
4. 只有维吉里乌斯的绽放卡启用 `bloodBloom: true`。[角色数值](../Assets/Duel/Core/FighterStats.cs)中的 `VergiliusBloom` 给双等各加 5、速度加 3。该卡返还 1.5 颗豆，前 10 秒双倍回气，免疫流血及盲血伤害，并切换短剑命中效果。实时倍率读 `Fighter.EnergyGainMultiplier`。仅维吉里乌斯的血泪在生命高于 75% 时扣 2%，通用血泪仍为 1.5%。演出用 `Baptizing`、`BloodBloom` 区分洗礼中与绽放后，`BloodRitual` 覆盖两者。复用 B 模板或短剑不会继承这些效果。
5. 复测左右墙、镜像、暂停和 F3 回放。[独立形态测试](../Tools/FormIsolation.cs)会临时注册一名使用 B 模板和短剑的角色，请在工程根目录的新 PowerShell 7 进程中运行，退出后测试角色自动消失。

```powershell
Add-Type -Path ((Get-ChildItem Assets/Duel/Core/*.cs).FullName + (Resolve-Path Tools/FormIsolation.cs).Path)
[FormIsolation]::Run()
```

### 替换美术和语音

血条外端的头像按角色 ID 读取。自定义角色可放一张方形透明 PNG 到 `Resources/Duel/Portraits/<id>.png`，例如 `902.png`，建议 64 × 64。没有头像时显示角色名首字。内置角色用枚举名 `Rien.png`、`Val.png`、`Verg.png`，切换形态沿用同一张。小人头顶的策略头像独立配置。

姿势字段看样例。image 相对 `Resources/Duel/`，不带扩展名。x、y 为从原图左上角量出的落脚点。静态 poses 的 key 与 [rig.json](../Assets/Duel/Resources/Duel/rig.json) 去掉 A/ 或 B/ 后一致。自定义 walk 和 run 各自填有序帧数组，按真实移动距离采样，步态资源朝右。做全新造型时同时覆盖待机、受击、防御、闪避、走跑、全部用到的攻击姿势和大招特写，避免漏帧露出原模板。

语音放在 `Resources/Duel/Voice/`，对应事件表放在 `Resources/Duel/VoiceBanks/`，结构参考 [voices.json](../Assets/Duel/Resources/Duel/voices.json)。bank 对应角色 voices，clip 不带扩展名。event 可写动作名、前一动作/当前动作、perfect、intro/路线ID。内置路线使用枚举名，外部路线使用十进制 ID。priority 从 0 到 3，3 保留给大招。gain 为播放音量，subtitle 为空时不显示。长台词可用 split 指定切换帧、index 指定字符切分位置。避免重复注册同库同事件。

## 边界与验证

角色包随 Unity 工程导入和构建。独立版更新角色需要重新构建。当前可以添加角色、替换贴图与语音、重排指令并复用两套演出。全新动作判定、特殊资源规则和新特效模板仍需 C#，见[增加一段动作](../CONTRIBUTING.md#增加一段动作)。对战仍为本机 1 对 1，尚无联机同步、运行时热加载或图形化编辑器。

训练木桩长按 T 发送固定的 J → K → J → L → J → K，重排续招后可能提前结束。练习解控时可用内置角色作木桩。新增动作或装备时同步核对格式文件和两套模板的可用动作。

复用已有招式的角色包会继承对应技能的空中许可、出刀高度和重力规则。新增独立招式时请在 [AirCombat.cs](../Assets/Duel/Core/AirCombat.cs) 和 [BladeGeometry.cs](../Assets/Duel/Core/BladeGeometry.cs) 核对踏地段与刀锋轨迹。当前 JSON 角色包不能单独覆盖这些几何规则。

交付时把自有或获准使用的素材和对应 meta 一起提交，记录来源。执行 [协作指南](../CONTRIBUTING.md) 的战斗检查、资源验证、独立程序冒烟测试。输入回放只保存当前局，修改角色配置后重新录制。
