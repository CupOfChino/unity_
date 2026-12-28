# 协作与交接

[试玩入口](README.md) · [战斗设计](Docs/Design.md) · [原始资源清单](Docs/Sources.tsv)

## 讨论玩法时主动指出问题

**发现方案可能损害对战体验时，当场指出来。** 这条约定适用于所有协作者，包括 AI。玩家描述想要的感受，协作者要独立判断具体做法能否达到目标。无论提议来自谁，发现问题都要说清楚，自己的建议有误也要主动纠正。

- 先说清想保留的体验，再用一段具体对局解释风险。分别说明进攻方和防守方会遇到什么、哪一方可能失去选择。用按键、站位和动作举例，术语第一次出现时解释含义。
- 指出问题时，给出能保留原意的替代方案和最小验证办法。区分个人偏好、已验证的规则和待试玩的数值。证据不足就说明不确定之处，避免把讨论中的建议写成已定规则。
- 以[受击解控](Docs/Design.md#受击解困与防无限连)为例。第三击后给防守方一次选择，花 30 点气力脱身或攒气继续防守。若在 5 秒冷却内可能被无限连，先查连段为何能循环。

## 开始工作

1. 使用 Git 查看当前分支和工作区，拉取前先确认他人未提交的改动。多人并行时从最新 main 建功能分支，按问题拆分提交。避免同时修改 Arena 场景或同一个 Unity 设置文件。
2. 统一用 Unity **6000.3.31f1**。工程采用 URP 2D，打开 `Assets/Scenes/Arena.unity`。场景内的 Duel 对象挂载 DuelRunner，Game 视图可直接运行。角色、舞台、特效和界面由运行时代码创建，编辑模式下不显示它们。
3. 先复现要修改的手感或故障，记下角色、模式、距离、按键、预期与实际结果。F1 可看坐标、动作计时和缓冲，F3 可立即回看本局，重开会清空这段回放。
4. 每次只调整一个可解释的问题。改变规则、数值、目录或按键后，随本次提交更新设计说明、测试或 README。

## 代码地图

| 位置 | 责任与常见改法 |
|---|---|
| [Roster.cs](Assets/Duel/Core/Roster.cs) | 注册角色、派生、资源和超级大招。输入、电脑与界面读取同一套路线 |
| [FighterStats.cs](Assets/Duel/Core/FighterStats.cs) | 角色卡的生命上限、攻击力、攻防等级、速度和招式配置 |
| [PlatformEffects.cs](Assets/Duel/Core/PlatformEffects.cs) | 平台状态、定时与叠层、补给、血泪和护盾 |
| [WeaponEffects.cs](Assets/Duel/Core/WeaponEffects.cs) | 武器耗弹、逐段命中和震颤引爆，数值见[招式与装备](Docs/PartnerMechanics.md) |
| [FighterPack.cs](Assets/Duel/Runtime/FighterPack.cs) | 加载和校验 JSON 角色包，绑定独立姿势与步态。接入见[第三角色样例](Docs/AddingFighters.md) |
| [Signature.cs](Assets/Duel/Runtime/Signature.cs) | 双方共用实战特写镜头、通用气力条、逐拍按键和字幕 |
| [VoiceDirector.cs](Assets/Duel/Runtime/VoiceDirector.cs) | 事件选声、优先级、淡出与字幕时序。音频不参与模拟 |
| [Fight.cs](Assets/Duel/Core/Fight.cs) | Match 和 Fighter 保存一帧完整战斗状态。Fight.Step 接受双方输入，更新站位、受击、资源与胜负，返回一次性的 Feedback |
| [CombatRules.cs](Assets/Duel/Core/CombatRules.cs) | 体力、取消资格、混乱阈值与时长、保护、U 解控和评分。结算前的评级影响回气效率，禁止用评分改变伤害或判定 |
| [MoveBook.cs](Assets/Duel/Core/MoveBook.cs) | 起手、后续分支、前摇、生效时长、总帧、攻击距离、前移、伤害倍率、拼刀值、击退距离、抛起高度及持续帧数。Skill 的数值和 Table 下标一一对应 |
| [Sparring.cs](Assets/Duel/Core/Sparring.cs) | 电脑只通过按键参与。使用确定的种子和前一帧状态作决策。若要从中途恢复电脑自主思考，还须保存 Sparring 的内部状态 |
| [Strategies.cs](Assets/Duel/Core/Strategies.cs) 与 [WhiteDragon.cs](Assets/Duel/Core/WhiteDragon.cs) | 策略接口、注册表、角色限制和瓦伦希娜示例。按[策略接入指南](Docs/AddingStrategies.md)新增脚本 |
| [StrategyMenu.cs](Assets/Duel/Runtime/StrategyMenu.cs) 与 [StrategyPanel.cs](Assets/Duel/Runtime/StrategyPanel.cs) | 观战与挑战的阵容草稿、键鼠选择、双方按键显示。策略和键位设置均从暂停菜单进入 |
| [DuelBindings.cs](Assets/Duel/Runtime/DuelBindings.cs) 与 [BindingMenu.cs](Assets/Duel/Runtime/BindingMenu.cs) | 16 个操作的单键映射、键名、冲突交换和暂停菜单。Esc 固定保留，确认保存后写入本机 PlayerPrefs |
| [DuelRunner.cs](Assets/Duel/Runtime/DuelRunner.cs) | 把键盘输入转换成逻辑动作，驱动 60 Hz 固定步进、模式切换、双人输入记录、回放和独立程序自动检查 |
| [Choreography.cs](Assets/Duel/Runtime/Choreography.cs) | 每个 Skill 对应姿势序列和出招音。命中停顿时动作帧冻结 |
| [Stage.cs](Assets/Duel/Runtime/Stage.cs) | 脚点定位、翻转、场景和镜头、特效复用、音效与镜头反馈。演出只消费状态和事件 |
| [StageMotion.cs](Assets/Duel/Runtime/StageMotion.cs) | 调查员走跑采样、保存上一姿势、变招剪影与脚边扬尘 |
| [StageEcho.cs](Assets/Duel/Runtime/StageEcho.cs) 和 [SplitEcho.shader](Assets/Duel/Resources/Duel/SplitEcho.shader) | 采样完美闪避或主动解控时的姿势、朝向和支点，保持原图 UV，按独立三角片计算碎裂位移与旋转。渲染不参与完美闪避判定 |
| [PoseEcho.shader](Assets/Duel/Resources/Duel/PoseEcho.shader) | 从角色贴图的透明度生成单色剪影。颜色和淡出时长由 StageMotion 设置 |
| [StageCuts.cs](Assets/Duel/Runtime/StageCuts.cs) | 瓦伦希娜七套攻击的取段、转身、枪刃和剑风，序号对应 slashes.bytes |
| [StageMarks.cs](Assets/Duel/Runtime/StageMarks.cs) | 预知眼跟随本体，血幕按 Shield 放映，血滴只读当前帧 |
| [StageEffects.cs](Assets/Duel/Runtime/StageEffects.cs) | 将两套演出切成格斗招式，各自调节出手提前量、命中层、落点和余波 |
| [ValencinaLayers.cs](Assets/Duel/Runtime/ValencinaLayers.cs) | 读取 VSL1 实战包的尺寸、支点、时间和图层，只解码用到的四招共享的十层 |
| [DuelHud.cs](Assets/Duel/Runtime/DuelHud.cs) | 生命、体力、气力、解控冷却、评分、混乱徽章、层数、按键提示、暂停及 F1 角色属性与调试信息。屏幕参考尺寸 1600 × 900 |
| [Editor](Assets/Duel/Editor) | DuelImporter 管理贴图导入。DuelEditor 提供校验和构建菜单。CombatChecks 包含纯逻辑检查 |

**保持判定可重演。** Duel.Core 不引用 Unity。规则只接收按键和整数逻辑帧，禁止从实际帧率、动画回调、相机位置、音效播放状态读取战斗结果。录制保存双方每帧的输入，回放直接消费这些输入。同版重演一致是后续联机的基础，当前仍为单机。

**改键只影响输入和提示。** 角色包的 button、chord 和战斗核心沿用 J、K、L 表示轻击、重击、技能。录像保存双方的逻辑输入。更新提示时同步检查 DuelHud 的底栏、双键派生、解控和训练说明，以及 Signature 的大招起手、逐拍提示和对手格挡提示。

## 增加一段动作

1. 明确动作在连段里的用途、可接前驱和终结条件。扩展 Skill 与 Table，检查每个起手沿 J、K、L 是否都有合理终点。补一个能复现它的测试。
2. 在 [rig.json](Assets/Duel/Resources/Duel/rig.json) 注册姿势。坐标以原图左上角为原点，单位为像素，标注落脚位置。A 对应瓦伦希娜，原图朝左，B 对应维吉里乌斯，原图朝右。保留透明边界和原始尺寸。
3. 在 Beat.Of 配置四拍姿势和音效。在 StageEffects 中配置出手、命中和余波图层，并检查击退声的延迟。一次伤害只能由 Fight.Step 结算一次，避免第二次冲击声重复扣血。
4. 调距离时分别检查起手前移 Travel 和命中击退 Knockback。Lift 与 Flight 控制抛起高度和时长。Fight.Step 先推进两人动作和击退，再做追击、绕背换边、分离和带朝向的接触结算。保留每帧整数采样，不能从表现层反写站位。修改追击速度或接招时间时，检查最晚接段、继承的空中高度，以及贴墙后反向滑开的距离。
5. 复测左右朝向、空挥、格挡、拼刀、贴墙、换边、手动接段、长按与回放。如果调整场地宽度，需要同时检查双方在最远两端和同一墙角的可见性。

## 调整防守、混乱和追伤

- 解象从 L、子弹贯穿从 K、完整「闭嘴」从 J 命中派生。禁止再加方向直出。其他路线看 [招式表](Docs/Design.md#手搓与预输入)。方向起手和命中双键分叉最多同时按两个键。解兔只由瓦伦希娜完美闪避后派生，空闪、纯绕背、普通 L 和普通接段都不能触发。由 MoveBook.Manual 决定每一拍，下一拍只读新按键。按住 L 不应自动打完。旧的普通单键长按路线要保持可用。
- K 的后半段前摇不能撤回。普通取消即使穿身也要满 20 帧，完美闪避或主动绕背第 11 帧起可攻击。完美判定在穿身改站位前检查正面武器与本体、起点两处的交集。提前出刀的角色不能保留无敌。
- U 复用防御输入。格挡不能打断其他动作。U 预输入保留 5 个非停顿帧，只能普通防御。完美格挡须在自由状态新按下。主动解控只认窗口内新按下的一次。停顿内短按要记录，持续按住不能在第三击自动触发。用 `EscapeWindow` 检查第三击后的时机，用 `CanEscape` 同时检查气力和冷却。成功扣 30 点气力，冷却 300 个有效战斗帧，停顿和特写期间冻结。训练木桩的长按空格路线和电脑都要走真实按键与输入回放。
- 格挡用体力。先判完美格挡，体力为 0 也能无伤恢复 10 点。普通格挡时体力至少 8 点则扣 8 点，按本段已取整的直接伤害乘 20% 向下取整，正伤害至少为 1，先扣护盾。只结算格挡回气，不给命中或受击回气，不触发武器命中效果。体力不足 8 点则扣至 0，破防承受完整一击、40 帧硬直及命中效果。重点复测 7 点和 8 点体力、零伤害与 1 至 4 点伤害的边界。
- 举防回体应慢于正常走位。验证完美闪避时，先确认攻击生效、方向和距离，连续多帧只返一次体力。
- 生命与混乱上限分别读 `fighter.MaxHp` 和 `fighter.LoadLimit`，禁止按剩余生命重算。混乱值跨交锋累积，脱离受击 60 个非停顿帧后每秒回落 8 点。检查轻击满条、解控、贴墙和终结击，避免一脚直接触发或普通断连清空。混乱追击需要手动重新接近。击飞距离、终结收招、疾冲帧数与 L 的前移量要一起测试。补中一刀或超时立即关闭混乱。两人交换攻守，在中央和两面墙边检查打满、追中、追空、解控冷却中、气力不足和保护期间按 U。不能只看连击数清零，要确认防守方确实能行动。
- 攻击力默认 75，两位内置角色均取 75，与攻防等级分开。`Move.Multiplier` 以万分之一为单位。先乘招式倍率、连击衰减、终结或易伤加成，再乘攻防等级差修正和耗弹段系数，最后向下取整。维吉里乌斯专属的 1.05 倍已经折入角色卡的招式倍率。攻防每差 3 点增减 1%，不足 3 点忽略。速度每点影响走、跑、退和疾冲各 1%。[核对角色数值](Docs/Design.md#两位角色)
- 混乱徽章与笔尖来自巴士战斗框架，见 Sources.tsv。解除混乱时保留角色原色，只让角色贴图在 55% 到 100% 不透明度之间变化。对照独立版的 protected、visible 两张截图，避免纯白剪影遮住人物。攻击立即取消保护。
- 战斗平衡参数都需试玩。尤其关注终结收招后剩余的追击时间、U 提示能否来得及反应，和低体力时双方是否只剩连续格挡。

- 普通对战双方[气力](Docs/Design.md#气力与处置)各自从 0% 开始，上限 100%。命中或破防每段 +2%，逻辑重击 K 改为 +3%。终结动作命中时连击数达到 3 或以上再加 2%。检查第 2 击终结、第 3 击终结和第 3 击未终结。大招全部攻击段排除这两笔收益。
- 普通格挡和拼刀各 +1%，完美格挡和完美闪避各 +3%。拼刀时攻击等级较高者每领先 3 点，这笔收益相对多 1%。双方 D 级且无状态修正时，维吉里乌斯应得 1.05%，瓦伦希娜应得 1%。
- 受击回气按对手直接攻击造成的实际失血连续折算，每损失自身最大生命的 2% 回 1%。核对全挡、穿盾、低血量溢出和自定义生命上限。护盾吸收、普通格挡承受的伤害、高温装置、燃烧和血泪自耗均不计入，注意区别于血泪的回血依据。
- 每笔收益按获得者在本次评分增减前的评级结算。D 级为基础，每升一级回气效率相对提高 3%，SSS 级最高提高 18%。复测同一击升降级、停顿、回放和小数累计，避免重复结算。评级不影响伤害、判定或资源消耗。
- 处置成功起手清空气力条并扣体力，被打断、被挡、打空、漏按都不退还，体力不足无法起手时不扣气力。复测墙角两边的命中前穿身、回刺和引爆。首击前可普通格挡和抢攻。命中后不要额外加一个解控或反制入口。
- 角色包改动要验证 F4 / F5 分别轮换、镜像对战、F2 后 F6 满气重开、F3 回放。自动检查从工程根目录运行时也会试加载工具目录里的第三角色，正常启动不装入测试样例。

## 调整步频和残影

- 走跑共用 Motion.Walk。Fight.RunAt 控制最短按住时间，HasRunway 判断剩余空间，RecordStride 在分离和边界处理后累积实际位移。Fighter.Running 和 Stride 跟随快照存取，变向、停步和出招时重置。StageMotion.Gait 按距离映射到原始走跑帧，WalkCycle 和 RunCycle 分别控制一轮动作所需的世界距离。调步频后复查落脚扬尘、贴墙停步、对冲、转向和回放。
- 残影参考 [瓦伦希娜模组 StrikeEffects.cs](https://github.com/CupOfChino/rengejieti/blob/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b/mods/boss战%20瓦伦希娜/src/StrikeEffects.cs#L136-L190) 的 SampleAttackPose 和 LeavePoseEcho。每个逻辑帧记录姿势、脚点、朝向和倾角，攻击换姿保留刚离开的动作。变招与前闪单独延长显示，位移中间隔取样，每人每帧最多一影。换回普通特效时恢复共用材质，避免刀光也变成剪影。
- 检查两边朝向、贴墙、双方同时前闪、背向攻击与绕背后接招。出招者的朝向保持到收招或被击中。不能根据两人的实时位置把已出手的刀转向身后。独立版截图可核对闪身时双方站位和判定。

## 资源与版本控制

- 当前输入来自 [CupOfChino/rengejieti](https://github.com/CupOfChino/rengejieti/tree/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b) 的 master 固定提交。原始路径、相对 `Assets/Duel/Resources/Duel/` 的目标路径、Git blob 哈希见清单。以清单为准，状态图标和震颤引爆音也按来源逐项校验。别把屏障的 bus97264_barrier 与护盾的 bus97264_bloodshield 混用。更新界面后核对对应截图。
- 瓦伦希娜的旧模组目录混有罗佳人格持双刀张臂的素材（源文件 `skill1_7.png`）。不得将这张图用作瓦伦希娜的动作或剪影。拔刀命中使用 `finish_cut`，上挑预备使用 `finish_guard`。引入其他姿势时逐张核对人物特征和动作。
- 拉取所需文件即可。新来源要补仓库、固定版本和清单。若修改源图或改编音效，记录变化并更新目标哈希，保留可追溯的原始版本指针。
- Unity 资源和 .meta 一起新增、移动或删除，优先使用编辑器操作。Resources 下的内容随构建打包，字符串路径引用需同时查代码和配置，不能仅凭场景引用数为零就删除。工程依赖由 Packages 的 manifest 和 lock 文件共同记录。
- 保留工程源文件、必要资源、文档和校验工具。不要提交凭据、个人路径、Unity 授权文件、本地缓存或可再生成的构建。

## 复现第二版素材

- 模组提交与上方固定版本一致。清单里的 `frames.cjs#frames/...` 表示由该作者脚本生成的 PNG，哈希对应导出文件。进入 `mods/瓦伦希娜调查员sd小人`，在可用 pngjs 和 @napi-rs/canvas 的 Node 环境执行 `node frames.cjs <已有的空输出目录>`。取 animation.bytes 中 walk 与 run 引用的图，不需要把原始工程、完整导出包或依赖目录放入本仓库。
- 维吉里乌斯的 walk 与 run 来自 `mods/维吉尔/resource/vfx/vergilius/investigator/animation.bytes`。两份 animation.bytes 的每行从动作名、循环标记开始，随后为逐帧的图名、脚点 X、脚点 Y、时长。保留两条循环的顺序写入 motion.json，时长单位为 1/120 秒。走跑帧默认向右，原地攻击姿势仍按 rig.json 对应的朝向处理。
- `slashes.bytes` 来自瓦伦希娜接待战的 resource/vfx/valenna。文件保持原字节，读表时按招式编号取轨道。维吉里乌斯的 885401 至 885405 五套常态分镜从源库读取，用 `node Tools/BuildVergiliusTimeline.cjs <源仓库根目录>` 生成 vergilius.json。十九段共 268 个特效事件。调段边界后重新运行生成器并复核格挡、空挥、穿身和踢飞。
- 本工程包含运行所需资源。以上步骤用于更新素材，普通拉取和试玩无需另装 Node。

## 验证与交付

- 在工程根目录执行 `./Tools/Verify-Resources.ps1`，使用 Git 核对清单内每个文件的字节内容。
- Unity 菜单 **Duel → Run combat checks** 由 DuelEditor.Check 调用 [BindingChecks.cs](Assets/Duel/Editor/BindingChecks.cs) 检查键位。人工复测时先打一段连招，交换两个攻击键并取消。再交换并保存，先回看本局，再试双键连招。重启后确认键位仍生效，最后恢复默认并保存。
- [StrategyChecks.cs](Assets/Duel/Editor/StrategyChecks.cs) 检查选择、取消、左右视角、镜像和重演。改动输入流程时从满气训练切到策略观战，检查气力归零、R 自动重开和 F3 回放。再试「亲自挑战」下玩家控制左方，回普通对战后确认键位和阵容不变。
- [CardChecks.cs](Assets/Duel/Editor/CardChecks.cs) 用旧版角色包和 [JSON 样例](Tools/FighterExample.json) 检查属性继承、倍率、派生、非法配置和角色之间的隔离。测试只编译角色定义，避免占用实际角色 ID。
- 同一入口校验资源导入与战斗逻辑。对 100 条按键路径分别检查中央、左墙和右墙。另测同键长按、松手不追、最后一帧接招、空中续击、墙角反冲、优势层数、格挡与闪避、穿身限制、击飞落地再结算、时间结束和状态重演。同时检查方向手动路线、双键与体力不足的情况、解兔、连续格挡补给、禁盾、鲜血护盾吸收和溢出、血泪、耗弹、燃烧、同段多次引爆、两段回体速度、格挡预输入和过期、普通取消与完美取消的反击帧、预知眼、混乱回落、体力收支、完美防守、取消边界、混乱追击上限、保护退出和解控输入。多条按键路径可以共用动作。
- 菜单 **Duel → Build Windows** 覆盖当前的 `Builds/Windows`。命令行可在关闭同工程的编辑器后，用本机 Unity 可执行文件搭配 `-batchmode -nographics -quit -projectPath <工程绝对路径> -executeMethod DuelEditor.Build -logFile <日志绝对路径>`。
- 可选自动检查使用独立程序参数 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -duelSmoke <已有的临时目录>`。指定空目录，程序会写入开局、后退、远距、轻点行走、奔跑、贴身停步、拼刀、弹开、接近、绕背、反击、上挑、击飞、追击、贯穿、训练、踢击、踢飞、混乱、恢复闪烁、取消、解控窗口、震退、追伤、碎影、解兔、解象四拍与竖剑、红风、处置、血幕和墙角截图，检查后退出。独立版测试会静音，混乱与追击用例会预置已累积的混乱值以覆盖临界点。人工试玩还要听音效、检查真实按键与连招手感。
- 提交前检查变更列表和文档链接，核对 .meta 完整性。交接给下一人时说明完成内容、验证过的情境、已知局限和下一步需试玩确认的问题。

- 调整体力后在新进程运行 `pwsh -NoProfile -File Tools/MeasurePace.ps1`。脚本复用游戏的 Sparring 与 Fight.Step，200 局轮换角色，定量比较前后半场同时不足闪避体力的帧占比、每秒接触和拼刀次数。另看真人的连续闪避消耗，别只用选入视频的对局评估平衡。
- 维导只做常态。受击和混乱都使用常态模型 guard，recoil 仅供拼刀和出招。血幕图集取 field.png 前 24 格和血滴格。当前开盾条件与护盾值由对战版决定，破盾仍需受击反馈。瓦伦希娜眼标必须跟随本体和面向，禁止绑在残影头顶。解控只让发动者原地碎影、真身改变透明度。

## 定期清理与删除约定

**Git 是版本记录。** 每次交接前清理本次临时文件，持续开发时每周及每个里程碑复查一次无用内容。回退通过 Git 历史、分支或标签完成。不要在本地大量保留工程副本、日期备份、旧构建、压缩包或重复的模组资源。

1. 检查工作区和文件来源，区分仍有引用的工程文件、他人工作与已确认能丢弃的临时内容。只清理最后一类。对真实资产变动先检查引用并保留 Git 历史。不要清理未提交的创作、存档或授权信息。
2. 清理过期导出、测试日志、临时拉取目录、无用截图和重复资源。通常只保留一套可用的本地 Windows 版本。正在使用的 Library 是可重建缓存，日常无需反复清空。
3. **已确认无用但删不掉的内容，统一移到项目根目录的 `可删除/`。** 这个目录仅按需创建，在 .gitignore 中排除，不能被工程引用或用来备份。交接时告诉用户只需手动删除整个文件夹，无需逐个甄别。
4. 如占用同时阻止移动，记录具体路径和原因，待占用解除再移入同一目录。不要强关用户程序、绕过权限或把仍有疑问的文件混入其中。
5. 清理后再次运行必要检查，确认项目不依赖临时路径，使用 `git status --short` 确认预期以外的变更为零。
