# 协作与交接

[试玩入口](README.md) · [战斗设计](Docs/Design.md) · [原始资源清单](Docs/Sources.tsv)

## 讨论玩法时主动指出问题

**发现方案可能损害对战体验时，当场指出来。** 这条约定适用于所有协作者，包括 AI。玩家描述想要的感受，协作者要独立判断具体做法能否达到目标。无论提议来自谁，发现问题都要说清楚，自己的建议有误也要主动纠正。

- 先说清想保留的体验，再用一段具体对局解释风险。分别说明进攻方和防守方会遇到什么、哪一方可能失去选择。用按键、站位和动作举例，术语第一次出现时解释含义。
- 指出问题时，给出能保留原意的替代方案和最小验证办法。区分个人偏好、已验证的规则和待试玩的数值。证据不足就说明不确定之处，避免把讨论中的建议写成已定规则。
- 以[受击解控](Docs/Design.md#受击解控与防无限连)为例。第三击后给防守方一次选择，花 1 颗能量豆脱身，或留着攒满 3 颗发动大招。若在 5 秒冷却内可能被无限连，先查连段为何能循环。

## 开始工作

1. 使用 Git 查看当前分支和工作区，拉取前先确认他人未提交的改动。多人并行时从最新 main 建功能分支，按问题拆分提交。避免同时修改 Arena 场景或同一个 Unity 设置文件。
2. 统一用 Unity **6000.3.31f1**。工程采用 URP 2D，打开 `Assets/Scenes/Arena.unity`。场景内的 Duel 对象挂载 DuelRunner，Game 视图可直接运行。角色、舞台、特效和界面由运行时代码创建，编辑模式下不显示它们。
3. 先复现要修改的手感或故障，记下角色、模式、距离、按键、预期与实际结果。F1 可看坐标、动作计时和缓冲，F3 可立即回看本局，重开会清空这段回放。
4. 每次只调整一个可解释的问题。改变规则、数值、目录或按键后，随本次提交更新设计说明、测试或 README。

## 代码地图

| 位置 | 责任与常见改法 |
|---|---|
| [Rien.cs](Assets/Duel/Core/Rien.cs)、[RienData.cs](Assets/Duel/Core/RienData.cs) | 九武器抽取、状态、三段出招与狂乱。见[里恩指南](Docs/RienDraft.md)和 [RienChecks](Assets/Duel/Editor/RienChecks.cs) |
| [StageRien.cs](Assets/Duel/Runtime/StageRien.cs)、[StageRienAudio.cs](Assets/Duel/Runtime/StageRienAudio.cs) | 人物与摘面演出、音效和换手衰减。资源打包见 [Pack-RienStage](Tools/Pack-RienStage.cjs)、[ImportAudio](Tools/Rien/ImportAudio.cjs)。人物图压缩比例须同步换算脚点和每单位像素数 |
| [DuelHudRien.cs](Assets/Duel/Runtime/DuelHudRien.cs) | 评级旁的小花与当前武器，代行槽与狂乱段数。状态栏共用 PlatformEffects.Read 和 DuelHud |
| [Roster.cs](Assets/Duel/Core/Roster.cs) | 按稳定编号注册角色、形态与路线。策略和界面使用 `fighter.Kit` 取得当前形态，不要把基础卡缓存一整局 |
| [FighterStats.cs](Assets/Duel/Core/FighterStats.cs) | 角色卡的生命上限、攻击力、攻防等级、速度和招式配置 |
| [PlatformEffects.cs](Assets/Duel/Core/PlatformEffects.cs) | 平台状态、定时与叠层、补给、血泪和护盾 |
| [Passives.cs](Assets/Duel/Core/Passives.cs) 与 [WeaponEffects.cs](Assets/Duel/Core/WeaponEffects.cs) | 加速、耗弹强化、流血与盲血、逐段命中和震颤引爆，数值见[招式与装备](Docs/PartnerMechanics.md) |
| [FighterPack.cs](Assets/Duel/Runtime/FighterPack.cs) | 加载和校验 JSON 角色包，绑定独立姿势与步态。接入见[角色卡样例](Docs/AddingFighters.md) |
| [Signature.cs](Assets/Duel/Runtime/Signature.cs) | 双方共用实战特写镜头、大招提示、逐拍按键和字幕 |
| [VoiceDirector.cs](Assets/Duel/Runtime/VoiceDirector.cs) | 事件选声、优先级、淡出与字幕时序。音频不参与模拟 |
| [Fight.cs](Assets/Duel/Core/Fight.cs) | Match 和 Fighter 保存一帧完整战斗状态。Fight.Step 接受双方输入，更新站位、受击、资源与胜负，返回一次性的 Feedback |
| [AirCombat.cs](Assets/Duel/Core/AirCombat.cs) | 平台区间、跳跃轨迹、离地、落地、受击、逐段空中许可和下劈加速。所有 Y 都从大厅主地板量起 |
| [BladeGeometry.cs](Assets/Duel/Core/BladeGeometry.cs) | 按有效帧计算刀锋高度、扫过的相对距离、完美闪避和拼刀的交点 |
| [StagePlatforms.cs](Assets/Duel/Runtime/StagePlatforms.cs) | 只读取战场尺寸、平台开关和脚底高度绘制平台与投影 |
| [CombatRules.cs](Assets/Duel/Core/CombatRules.cs) | 体力、取消资格、混乱阈值与时长、保护、U 解控和评分。结算前的评级影响能量获取效率，禁止用评分改变伤害或判定 |
| [MoveBook.cs](Assets/Duel/Core/MoveBook.cs) | 起手、后续分支、前摇、生效时长、总帧、攻击距离、前移、伤害倍率、拼刀值、击退距离、抛起高度及持续帧数。Skill 的数值和 Table 下标一一对应 |
| [Sparring.cs](Assets/Duel/Core/Sparring.cs) | 电脑只通过按键参与。使用确定的种子和前一帧状态作决策。若要从中途恢复电脑自主思考，还须保存 Sparring 的内部状态 |
| [Strategies.cs](Assets/Duel/Core/Strategies.cs) 与 [WhiteDragon.cs](Assets/Duel/Core/WhiteDragon.cs) | 策略接口、注册表、角色限制和瓦伦希娜示例。按[策略接入指南](Docs/AddingStrategies.md)新增脚本 |
| [StrategyMenu.cs](Assets/Duel/Runtime/StrategyMenu.cs) 与 [StrategyPanel.cs](Assets/Duel/Runtime/StrategyPanel.cs) | 启动、暂停和结算共用选角页。控制两席预览、锁定和最终确认，提交前不得影响当前录像或推进战斗 |
| [SelectionGuide.cs](Assets/Duel/Runtime/SelectionGuide.cs) | 两项特性和每页四招。内置角色随招式改动同步核对，新增角色卡从角色配置读取。展示按键经过 DuelBindings.Hint |
| [DuelHudOperators.cs](Assets/Duel/Runtime/DuelHudOperators.cs) | 从策略的 Portrait 查找操作者头像，分别为两席缓存金边和红边图。按世界坐标跟踪，渲染不参与判定 |
| [DuelBindings.cs](Assets/Duel/Runtime/DuelBindings.cs) 与 [BindingMenu.cs](Assets/Duel/Runtime/BindingMenu.cs) | 21 个操作的单键映射、旧布局迁移、冲突交换和暂停菜单。Esc 固定保留，确认保存后写入本机 PlayerPrefs |
| [DuelRunner.cs](Assets/Duel/Runtime/DuelRunner.cs) | 把键盘输入转换成逻辑动作，驱动 60 Hz 固定步进、模式切换、双人输入记录、回放和独立程序自动检查 |
| [DuelShowcase.cs](Assets/Duel/Runtime/DuelShowcase.cs) | 独立程序按预设的双人输入逐帧导出画面、语音与音效。与玩家在局内用 F3 回看的内存记录分开 |
| [Choreography.cs](Assets/Duel/Runtime/Choreography.cs) | 常态动作的姿势序列和出招音。命中停顿时动作帧冻结 |
| [EgoTimeline.cs](Assets/Duel/Runtime/EgoTimeline.cs) 与 [EgoStage.cs](Assets/Duel/Runtime/EgoStage.cs) | 血之洗礼、绽放后步态、血刃动作与特效。把原分镜的 30 Hz 时间映射到实战节拍 |
| [Stage.cs](Assets/Duel/Runtime/Stage.cs) | 脚点定位、翻转、场景和镜头、特效复用、音效与镜头反馈。演出只消费状态和事件 |
| [StageImpact.cs](Assets/Duel/Runtime/StageImpact.cs) | 命中镜头方向、回弹、下劈扬尘和「闭嘴」踢飞。新招默认沿最终面向水平推镜。停顿长度由 Core 的 HitStop 决定 |
| [StageLinks.cs](Assets/Duel/Runtime/StageLinks.cs) | 根据当前动作骨架和形态复用起手光，手动续招读取 Feedback.Link1 和 Link2。rig.json 可填握点 gripX、gripY 和眼位 eyeX、eyeY，和脚点一样以原图左上角为原点，镜像时自动翻转。未标注握点时回退到腰侧，未标注眼位时隐藏眼光。绽放姿势用图集自身的支点 |
| [StageMotion.cs](Assets/Duel/Runtime/StageMotion.cs) | 调查员走跑采样、保存上一姿势、变招剪影与脚边扬尘 |
| [StageEcho.cs](Assets/Duel/Runtime/StageEcho.cs) 和 [SplitEcho.shader](Assets/Duel/Resources/Duel/SplitEcho.shader) | 采样完美闪避或主动解控时的姿势、朝向和支点，保持原图 UV，按独立三角片计算碎裂位移与旋转。渲染不参与完美闪避判定 |
| [PoseEcho.shader](Assets/Duel/Resources/Duel/PoseEcho.shader) | 从角色贴图的透明度生成单色剪影。颜色由 StageClash 选择，淡出时长由 StageMotion 设置 |
| [StageClash.cs](Assets/Duel/Runtime/StageClash.cs) | 拼刀姿势、刀光、双方虚影配色和镜像副色。绑定新角色时核对出刀姿势及颜色，复查连续拼刀、空中交锋、绽放、里恩武器分层、完美闪避与 F3 重播。刀光只采样攻击素材，不重复触发命中效果 |
| [StageCuts.cs](Assets/Duel/Runtime/StageCuts.cs) | 瓦伦希娜七套攻击的取段、转身、枪刃和剑风，序号对应 slashes.bytes |
| [StageMarks.cs](Assets/Duel/Runtime/StageMarks.cs) | 预知眼跟随本体，血幕按 Shield 放映，血滴只读当前帧 |
| [StageEffects.cs](Assets/Duel/Runtime/StageEffects.cs) | 将两套演出切成格斗招式，各自调节出手提前量、命中层、落点和余波 |
| [ValencinaLayers.cs](Assets/Duel/Runtime/ValencinaLayers.cs) | 读取 VSL1 实战包的尺寸、支点、时间和图层，只解码用到的四招共享的十层 |
| [DuelHudBursts.cs](Assets/Duel/Runtime/DuelHudBursts.cs) | 每次引爆排一组，独立计时。先画震颤提示和混乱数字，最后画双方的灼热图标和单次伤害。战斗层上方仍可打开暂停菜单 |
| [DuelHudEnergy.cs](Assets/Duel/Runtime/DuelHudEnergy.cs) | 3 颗菱形能量豆、下一颗进度与悬停说明。读取 `EnergyCount` 和 `EnergyRemainder`，不从显示百分比反推可用颗数 |
| [DuelHud.cs](Assets/Duel/Runtime/DuelHud.cs) | 顶部的生命与蓝盾、下方并排的体力与混乱条，状态图标、评分、受击提示、暂停及 F1 属性和调试信息。屏幕参考尺寸 1600 × 900 |
| [DuelHudMagazine.cs](Assets/Duel/Runtime/DuelHudMagazine.cs) | 铳剑的五孔左轮弹槽。弹药数读 `Ammo`，转膛和补弹预览不参与战斗判定 |
| [Editor](Assets/Duel/Editor) | DuelImporter 管理贴图导入。DuelEditor 提供校验和构建菜单。CombatChecks 包含纯逻辑检查 |

**保持判定可重演。** Duel.Core 不引用 Unity。规则只接收按键和整数逻辑帧，禁止从实际帧率、动画回调、相机位置、音效播放状态读取战斗结果。局内回放每帧用 `DuelInput` 保存双方逻辑输入，每人一个 `ushort`。跳跃为 256，下穿为 512，里恩与刀忍的 Key.Finale 为 1024。真人非空输入另带 Key.ManualMove（2048），由 Fight.Step 在处理方向前读取并剥离。保留录像里的该位，播放时不要按当前席位补写。F3 以原场地、开局种子和阵容重演，不会再次调用策略。F7 切换场地并清空本局记录。核心层的 `Match.New` 保持默认平地，游戏由 DuelRunner 设置 Match.Arena，默认 1。旧脚本写 Platforms = false / true 分别选 0 / 1，读值仅表示场地是否有平台。新逻辑应直接读取 Match.Arena 或 StrategyFrame.Arena，保留 2、3 的区别。

**改键只影响输入和提示。** 角色包的 button、chord 沿用 J、K、L 表示轻击、重击、技能。卡里的 special 是 L，`Key.Special` 是强化和补给用的 W。启动先读本机 `ProjectDuel.Keyboard.v4`，再依次尝试 v3、v2、v1。迁移时把原默认空格木桩移到 T，新按键避开自定义绑定。保存后写 v4。更新时检查 21 个操作、观战双侧提示、训练木桩、空格跳跃、S 下穿、F7 切场及旧键位冲突。

## 修改空战

1. 给新招式核对 `CanAir`、`AirPath` 和 `StrikeBand`。需要踩地的段在启动前拦截，禁止吃掉体力、能量或弹药。未来确需滞空时在 AirPath 配置有限的 HangFrames，静态配置均为 0。里恩的镰刀收尾用 RienState.HoldScythe 延迟下降，不主动起跳。动画播放和镜头只能读取结果。
2. 高度统一读 `Fighter.Y`。不要再叠加 `Drift.Height`。起手跟脚点，命中火花跟 `Feedback.Y`，残影留在采样时的世界坐标。利用 F1、训练和录像校对真实刀光与判定外框。
3. 在 [AirCombat.cs](Assets/Duel/Core/AirCombat.cs) 的 `Fight.PlatformsFor(arena)` 维护单向台，按水平位置查高度用 Fight.PlatformAt(arena, x)。每个 X 最多一处高台。大厅平地、大厅双台、月下屋脊、余烬铸场依次为 0～3，精确坐标见[场地表](Docs/Design.md#跳跃和空战)。改台宽、高度时同查绘制、AI 预判、大招追层、击飞与刀忍下砸。刀忍科目一要在新图每座平台中央及其下方各试一次。
4. 当前前摇 2 帧、跳高 540、同高腾空 40 帧，离地首帧可以转向。检查双侧贴墙、低台跳中台再返回和跨边缘下穿。真人近身视角略偏向 1P，观战、F3 回放取双方中点。分别检查交叉换位、边角和高台顶点，确保双人可见，镜头切换不影响判定。
5. 每次改动运行 [AirChecks.cs](Assets/Duel/Editor/AirChecks.cs) 所在的 CombatChecks、键位和策略回放检查。看独立版 smoke 的 jump、platform、platformExit、airBoxes、airClash。F7 循环四张图，检查各场地重开和回放。固定输入比较高处和地面的效果，确认命中停顿不中途落地，空挥不触发完美闪。

## 增加一段动作

改停顿时以命中结算帧为起点，检查停顿期间能否预输入、恢复后第几帧接招。测试应按 `m.Stop + 有效帧数` 推进。对照训练模式下点按、长按 K 的区别。检查独立版冒烟截图 `link`，瓦伦希娜横斩换边后接入解象时，眼光和刀光应分别跟着脸和武器。双键分次按下可以更新分支，松开按键和消耗预输入时都不应重复闪。

对比独立版 `cutDraw / cutLink`、`scorchDraw / scorchLink`、`bloodDraw / bloodLink`，检查瓦伦希娜、维吉里乌斯常态及绽放形态的起手与续招。瓦伦希娜眼光沿用模组 eye 的源帧 00 至 05、07 至 09，06 与 05 重复。剑鞘金光取 sheath 的 00 至 08，省略末尾空帧。维吉里乌斯分别复用 heat、spark 和 ego-pinhole。

1. 明确动作在连段里的用途、可接前驱和终结条件。扩展 Skill 与 Table，检查每个起手沿 J、K、L 是否都有合理终点。补一个能复现它的测试。
2. 在 [rig.json](Assets/Duel/Resources/Duel/rig.json) 注册姿势。坐标以原图左上角为原点，单位为像素，标注落脚位置。A 对应瓦伦希娜，原图朝左，B 对应维吉里乌斯，原图朝右。保留透明边界和原始尺寸。
3. 常态动作在 Beat.Of 配置四拍姿势和音效，在 StageEffects 配置出手、命中和余波图层。绽放动作查 EgoTimeline 与 EgoStage，确认常态音效与姿势分支不会重复执行。伤害只由 Fight.Step 结算，密集的血针、雨枪和冲击声不应额外扣血。
4. 调距离时分别检查起手前移 Travel 和命中击退 Knockback。Lift 与 Flight 控制抛起高度和时长。Fight.Step 先推进两人动作和击退，再做追击、绕背换边和带朝向的接触结算。仅旧录像按 `LegacyPushbox` 处理贴身分离。保留每帧整数采样，不能从表现层反写站位。修改追击速度或接招时间时，检查最晚接段、继承的空中高度，以及贴墙后反向滑开的距离。
5. 复测左右朝向、空挥、格挡、拼刀、贴墙、换边、手动接段、长按与回放。如果调整场地宽度，需要同时检查双方在最远两端和同一墙角的可见性。

## 调整防守、混乱和追伤

- 解象从 L、子弹贯穿从 K、完整「闭嘴」从 J 命中派生。禁止再加方向直出。其他路线看 [招式表](Docs/Design.md#手搓与预输入)。方向起手和命中双键分叉最多同时按两个键。瓦伦希娜发动闪避时预知眼有效，完美闪避或主动前闪绕过尚未结算的攻击后可以接解兔。空闪、绕过待机对手、攻击取消绕背、普通 L 和普通接段本身都不能触发。由 MoveBook.Manual 决定每一拍，下一拍只读新按键。按住 L 不应自动打完。旧的普通单键长按路线要保持可用。
- K 的后半段前摇不能撤回。普通取消即使穿身也要满 20 帧，完美闪避或主动绕背第 11 帧起可攻击。完美判定在穿身改站位前检查正面武器与本体、起点两处的交集。提前出刀的角色不能保留无敌。
- 通用攻击与闪避缓冲 11 个有效帧。只有 Motion.Stun 中新按 I 使用 RecoveryDodgeBuffer 的 15 帧。验证再次受击不刷新，命中停顿不递减，恢复后仍检查体力、冷却和空闪次数。单按 I 后闪 288，左右 + I 长闪 744，方向与步幅以起闪时为准。另测墙边截断、绕背和中途改变方向。
- U 复用防御输入。格挡不能打断其他动作。U 预输入保留 5 个非停顿帧，只能普通防御。完美格挡须在自由状态新按下。主动解控只认窗口内新按下的一次。停顿内短按要记录，持续按住不能在第三击自动触发。用 `EscapeWindow` 检查第三击后的时机，用 `CanEscape` 同时检查能量豆和冷却。解控优先于已缓冲的闪避，成功清空该输入并扣 1 颗，保留下一颗的进度和受击结算余数，冷却 300 个有效战斗帧，停顿和特写期间冻结。训练木桩的长按 T 路线和电脑都要走真实按键与输入回放。
- 格挡用体力。先判完美格挡，体力为 0 也能无伤恢复 10 点。普通格挡时体力至少 8 点则扣 8 点，按本段已取整的直接伤害乘 20% 向下取整，正伤害至少为 1，先扣护盾。只给防守方格挡收益，不重复结算命中或受击的能量，不触发武器命中效果。体力不足 8 点则扣至 0，破防承受完整一击、40 帧硬直及命中效果。重点复测 7 点和 8 点体力、零伤害与 1 至 4 点伤害的边界。
- DULJ 起，进入举防当帧、持续举防和格挡硬直期间都不自然回体。先从 40 点连续举防 60 帧，核对体力仍为 40。另测普通格挡每次基础扣 8，刀忍 SSS 的体力九折仍生效。完美格挡独立返还 10 点，最多 100。验证完美闪避时，先确认攻击生效、方向和距离，连续多帧只返一次体力。
- **分清 W 和 U。** U 只负责格挡与解控。W 配合攻击可强化一段，长按不重复扣弹。松开后在站立、走动时重新长按，缺弹时用 42 个有效帧装满五发，破盾禁盾结束后用 60 帧开 600 点盾。持有两种能力的角色先装弹，再从零计开盾进度。复测边后退边装弹、最后一帧受击或改按防御、禁盾 480 帧和提前松键。确认腰间多层旋转气浪在完成时收束、中断时散开，满豆装弹时不叠脚下橙光，左轮预亮时不能提前发放弹药。
- **加速弹。** 普通段和[指定枪刃段](Docs/PartnerMechanics.md#巴勒莫铳剑)的 `Move.Multiplier` 分别加 1000 和 3000。仅强化的非大招收尾正常命中时，受击硬直从 21 帧延至 24 帧。复测 W + J 命中后等过接段窗口，再重新用 W + L 起手，对手持续举防应能挡下第二刀。格挡、破防、混乱和命中停顿均遵循原规则。
- **血泪。** 两形态都要测独立起手扣费（生命高于 75% 扣最大生命的 2%，否则扣 1.5%，向上取整、先盾后血、保留 1 血）、续段免费、扣费后第 14 帧免扣且不刷新、第 15 帧恢复扣费。以结算时自身生命判断吸血，恰好半血回 10%，低于半血回 15%，跨档保留余数。直接伤害与高温装置造成的实际失血都算入回血，血泪的 1.05 倍只作用于直接伤害。
- **按发动时的预知眼状态结算本次闪避。** 起手时剩余 6 层，完美闪避扣完后，这次闪避和解兔窗口应保留。过热后新闪避才失去加成。核对受击扣层冷却、回满解除、图标切换以及 F1 显示的实时速度和防御等级。
- 生命与混乱上限分别读 `fighter.MaxHp` 和 `fighter.LoadLimit`，禁止按剩余生命重算。混乱值跨交锋累积，脱离受击 60 个非停顿帧后每秒回落 8 点。检查轻击满条、解控、贴墙和终结击，避免一脚直接触发或普通断连清空。混乱追击需要手动重新接近。击飞距离、终结收招、疾冲帧数与 L 的前移量要一起测试。补中一刀或超时立即关闭混乱。两人交换攻守，在中央和两面墙边检查打满、追中、追空、解控冷却中、能量豆不足 1 颗和保护期间按 U。不能只看连击数清零，要确认防守方确实能行动。
- 攻击力默认 100。旧卡显式写入的数值仍有效。`Move.Multiplier` 以万分之一为单位。W 强化与起手加速已写入当前段 `fighter.Move`。维吉里乌斯常态角色卡的 1.05 倍已折入招式倍率，「心」「血泪」与望血斩蓄力由 CombatRules 分别相乘后统一取整。攻防每差 3 点增减 1%，不足 3 点忽略。速度每点影响走、跑、退和疾冲各 1%。[核对角色数值](Docs/Design.md#两位角色)
- 混乱徽章与笔尖来自巴士战斗框架，见 Sources.tsv。解除混乱时保留角色原色，只让角色贴图在 55% 到 100% 不透明度之间变化。对照独立版的 protected、visible 两张截图，避免纯白剪影遮住人物。攻击立即取消保护。
- 战斗平衡参数都需试玩。尤其关注终结收招后剩余的追击时间、U 提示能否来得及反应，和低体力时双方是否只剩连续格挡。

- 普通对战双方的[能量豆](Docs/Design.md#能量豆与处置)各从 0 颗开始，上限 3 颗。实战按颗显示，解控提示只在受击窗口出现。以下技术示例以 3 颗为 100% 计算，积攒速度不变。命中或破防每段 +2%，逻辑重击 K 改为 +3%。终结动作命中时连击数达到 3 或以上再加 2%。检查第 2 击终结、第 3 击终结和第 3 击未终结。大招全部攻击段排除这两笔收益。
- 普通格挡和拼刀各 +1%，完美格挡和完美闪避各 +3%。拼刀时攻击等级较高者每领先 3 点，这笔收益相对多 1%。双方 D 级且无状态修正时，维吉里乌斯应得 1.05%，瓦伦希娜应得 1%。
- 受击获得的能量按对手直接攻击造成的实际失血连续折算，每损失自身最大生命的 2% 回 1%。核对全挡、穿盾、低血量溢出和自定义生命上限。护盾吸收、普通格挡承受的伤害、高温装置、燃烧和血泪自耗均不计入，注意区别于血泪的回血依据。
- 每笔收益按获得者在本次评分增减前的评级结算。D 级为基础，每升一级能量获取效率相对提高 3%，SSS 级最高提高 18%。复测同一击升降级、停顿、回放和小数累计，避免重复结算。通用评级不改变伤害、判定或资源消耗。[刀忍](Docs/BladeNinja/Combos.md)的角色被动单独按等级加攻等、回气和速度，降低体力消耗，S 还会解锁两条派生。
- 用 `Fighter.EnergyUnits` 保存进度，`Fight.EnergyUnit` 为 10000，`Fight.EnergyCapacity` 为 30000。解控复测 9999、10000、15000、30000 单位，分别应当无法发动、剩 0 颗、剩半颗、剩 2 颗。核对 `EnergyCount`、`EnergyRemainder`、受击提示、F1 和 F3 回放。判断能量是否足够时须读取精确值，兼容旧输入的百分比读数会截去尾数。
- 对照[实战界面](Docs/Energy.png)检查弹巢和状态图标下方的 3 颗菱形能量豆。双方高度一致，悬停区域与菱形位置同步。每颗从下往上点亮，攒满变金并显示对应大招。用 [energyRank](Docs/EnergyRank.png) 检查双方满豆时，大招按键、SSS 评分和出招名称能同时读清。暂停或按 F1 后显示包括「心」在内的完整状态列表和解控冷却，悬停可看说明。返回实战后只显示弹巢、预知眼等有效状态，常驻栏不保留解控字样和能量百分比。
- 处置与葬礼成功起手扣 3 颗能量豆和 20 体力，被打断、被挡、打空、漏按都不退还，体力不足无法起手时不扣能量豆。复测处置在墙角两边的命中前穿身、回刺和引爆。处置从发动到首刀出手前为 100 级抗打断，使用实际 Wind 与 Age 计算。检查同帧承击、同按和中途补 W、停顿、致命伤和出刀帧。固定 12 帧的 `Technique.OpeningArmorFrames` 只供 DUL3 至 DUL8 录像使用。
- 复测三套大招从场地两端向上或向下接近，留出前闪绕背机会。处置与葬礼每拍拼一次，格挡或拼刀后 `SuperLink` 记录防守方式，不能伪造 `Confirm`。按 J 用下一拍自己的位移，漏按不自动续。核对完美格挡无伤、普通格挡每刀削血扣体力、热键提示和语音。狂乱保持自动续段，末刀打出硬直后按剩余收招时间同步，格挡、拼刀和挥空均不得延长。检查戴面和摘面的望沿武器方向排列，未显形时隐藏。
- 维吉里乌斯常态「后 + J」在不足 3 颗时仍走我将开拓道路，攒满后优先发动血之洗礼并扣掉 3 颗。变身特写中不跨帧缓存招式。结束时保留生命、护盾和禁盾状态，返还 1.5 颗，前 600 个有效帧回气翻倍。核对命中停顿与特写不计时，旧录像回气倍率不衰减。再次攒满 3 颗、体力足够时同指令走葬礼，首击命中、被挡或拼刀后逐拍再按四次 J。复测特写时双方同时放招、普通 J 与 J → K 的共用起手、望血斩第二拍点按与长按、流血转盲血和镜像对战。
- 角色包改动要验证选角页滚动至新角色、F4 / F5 分别打开预览、镜像对战、F2 后 F6 带 3 颗能量豆重开、F3 回放。自动检查从工程根目录运行时也会试加载工具目录里的扩展角色，正常启动不装入测试样例。

## 调整刀忍连段和演出

- [连招表](Docs/BladeNinja/Combos.md)和 [BladeNinjaChecks.cs](Assets/Duel/Editor/BladeNinjaChecks.cs) 一起核对。地面 J 下劈、回劈、翻身劈、燃烧刀的刀尖距离分别为 535、585、645、715。藏刃为 585，单侧和双侧岚刀、第五拍重劈均为 645。两种朝向都测，翻身劈还要测身后命中、全程在地和单次扣血。
- DULI 起，常规近战的水平边界是 `Move.Reach + target.HurtHalfWidth`。按目标依次取瓦伦希娜 50、维吉里乌斯 50、里恩 55、刀忍 85。边界应命中，再远 1 单位应落空。例如下劈对瓦伦希娜测 585 和 586。另测极限距离原地续段、真身和幻影分别够到或差 1 单位的回斩与重劈挑空。
- 第五拍后新按 K 重劈，在命中帧复核真身与幻影两侧距离。单侧应打飞，双侧夹击可原地挑起，松开后重新按 K 才能蓄升龙。复查同侧、超距、幻影过期、受击者解控、缺科目一前置、T150 松刀与 T155 重劈两条路线。
- 按[刀忍分镜说明](Docs/BladeNinja/VFX/README.md#地面四连与重劈)启动 [OpenJab.cmd](Docs/BladeNinja/VFX/OpenJab.cmd)，编辑器重新烘焙临时分镜。改姿势或刀弧后还要在仓库根目录运行 `node Tools/Pack-BladeNinja.cjs`，检查游戏内脚点、方向、刀尖、顿帧和收刀。不要提交临时作者工程。

## 调整步频和残影

- 走跑共用 Motion.Walk。真人单按持续走，13 帧内（含首帧）同向双击疾冲，基础消耗 8 体力，第二下持续按住才能接跑，测试松手、反向、体力不足和方向组合键。策略保留长按前进转跑，Fight.RunAt 控制最短按住时间。DULG 及更早录像还要用 HasRunway 检查双方间距。RecordStride 按限制场地边界后的实际位移推进。Fighter.Running 和 Stride 跟随快照存取，变向、停步和出招时重置。StageMotion.Gait 按距离映射到原始走跑帧，WalkCycle 和 RunCycle 分别控制一轮动作所需的世界距离。调步频后复查落脚扬尘、贴墙停步、对冲、转向和回放。
- 走、跑和双击疾冲都要测单方穿过木桩和双方迎面交叉。核对木桩不移位、双方换边后坐标连续，普通走跑不触发闪避奖励。同一横坐标时沿用上一侧朝向，走过对手的当帧转身。普通突进按停步距离限制出招者的前移量，已经贴身时不得把对手挤开。
- 残影参考 [瓦伦希娜模组 StrikeEffects.cs](https://github.com/CupOfChino/rengejieti/blob/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b/mods/boss战%20瓦伦希娜/src/StrikeEffects.cs#L136-L190) 的 SampleAttackPose 和 LeavePoseEcho。每个逻辑帧记录姿势、脚点、朝向和倾角，攻击换姿保留刚离开的动作。变招与前闪单独延长显示，位移中间隔取样，每人每帧最多一影。换回普通特效时恢复共用材质，避免刀光也变成剪影。
- 使用两份猫猫里恩对战复查交错拼刀。分别看踏地尘、疾冲尾迹、拼刀中心、双方刀光。共用贴图烘有橙色，走 StageEffects.Shade 的明度映射，角色自带的火焰与血刃保留原色。粒子复用时由 New 还原材质。
- 检查两边朝向、贴墙、双方同时前闪、背向攻击与绕背后接招。出招者的朝向保持到收招或被击中。不能根据两人的实时位置把已出手的刀转向身后。独立版截图可核对闪身时双方站位和判定。

## 资源与版本控制

- 基础资源取自 [CupOfChino/rengejieti 的 c34794e9](https://github.com/CupOfChino/rengejieti/tree/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b)，绽放资源与新增状态图标取自 [ed5bd2d9](https://github.com/CupOfChino/rengejieti/tree/ed5bd2d902896892e401b52415ad4453e4457468)。原始路径、相对 `Assets/Duel/Resources/Duel/` 的目标路径、Git blob 哈希见清单。状态图标和震颤引爆音也按来源逐项校验。别把屏障的 bus97264_barrier 与护盾的 bus97264_bloodshield 混用。更新界面后核对对应截图。
- 瓦伦希娜的旧模组目录混有罗佳人格持双刀张臂的素材（源文件 `skill1_7.png`）。不得将这张图用作瓦伦希娜的动作或剪影。拔刀命中使用 `finish_cut`，上挑预备使用 `finish_guard`。引入其他姿势时逐张核对人物特征和动作。
- 拉取所需文件即可。新来源要补仓库、固定版本和清单。若修改源图或改编音效，记录变化并更新目标哈希，保留可追溯的原始版本指针。
- 清单中的 `provided/` 表示项目委托人直接提供的原始文件。操作者图像 Cat 为「啥猫.png」，Dot 为四格待机图，Fish 为「啥鱼.png」。三张图均保留原始字节。Dot 只采样第一格待机表情，Cat 和 Fish 取居中正方形，显示时统一加席位边框。头像随操作者换边，回放时按已知作者前缀加载，不依赖桌面和临时文件目录。
- Unity 资源和 .meta 一起新增、移动或删除，优先使用编辑器操作。Resources 下的内容随构建打包，字符串路径引用需同时查代码和配置，不能仅凭场景引用数为零就删除。工程依赖由 Packages 的 manifest 和 lock 文件共同记录。
- 保留工程源文件、必要资源、文档和校验工具。不要提交凭据、个人路径、Unity 授权文件、本地缓存或可再生成的构建。

## 复现动作与特效素材

- 常态素材沿用 c34794e9。清单里的 `frames.cjs#frames/...` 表示由该作者脚本生成的 PNG，哈希对应导出文件。进入 `mods/瓦伦希娜调查员sd小人`，在可用 pngjs 和 @napi-rs/canvas 的 Node 环境执行 `node frames.cjs <已有的空输出目录>`。取 animation.bytes 中 walk 与 run 引用的图，不需要把原始工程、完整导出包或依赖目录放入本仓库。
- 维吉里乌斯的 walk 与 run 来自 `mods/维吉尔/resource/vfx/vergilius/investigator/animation.bytes`。两份 animation.bytes 的每行从动作名、循环标记开始，随后为逐帧的图名、脚点 X、脚点 Y、时长。保留两条循环的顺序写入 motion.json，时长单位为 1/120 秒。走跑帧默认向右，原地攻击姿势仍按 rig.json 对应的朝向处理。
- `slashes.bytes` 来自瓦伦希娜接待战的 resource/vfx/valenna。文件保持原字节，读表时按招式编号取轨道。维吉里乌斯的 885401 至 885405 五套常态分镜从源库读取，用 `node Tools/BuildVergiliusTimeline.cjs <源仓库根目录>` 生成 vergilius.json。十九段共 268 个特效事件。调段边界后重新运行生成器并复核格挡、空挥、穿身和踢飞。
- 更新绽放图集时，在可加载 sharp 的 Node 环境从本工程根目录执行 `node Tools/ImportEgo.cjs <ed5bd2d9 对应的源仓库根目录>`。脚本从 `mods/维吉尔/resource` 读取原分镜和动作，生成 `Resources/Duel/Ego/` 下的图集和索引。同步核对图集页数、落脚点、清单哈希和 .meta 文件。语音、音效及状态图标另按清单核对。
- 本工程包含运行所需资源。以上步骤用于更新素材，普通拉取和试玩无需另装 Node。

### 打断、里恩换手与收尾

- 新招式用 `Move` 构造参数 `interruptLevel` 和 `resistanceCap` 指定打断与抗打断上限，默认 2 和 0。轻击打断填 1，收尾自动为 3。仅旧录像读 `lightArmor`。改完同步[逐段表](Docs/InterruptLevels.md)。大招最后几段达到 4 级由 `Technique` 的 `levelFourFinishers` 指定，默认 0。拼刀仍读 `Force`。复制招式、制作加速变体时保留原基础打断等级和保护上限。
- 当前规则由 `Fight.InterruptLevel` 与 `Fight.ResistanceLevel` 计算，普通保护只能消耗一次。修改后跑 `RienChecks` 和 `MechanicChecks`，确认同级、背击、致命伤、4 对 3 和 4 对 100。旧版判定只供对应版本的录像使用。
- 对照戴面和摘面版的 36 条起手与衔接轨道。人物、武器和声音共用采样起点。命中后的刀光按逻辑帧在接触位置播放，只能延续特效。跳过重复动作时同步跳过旧音效。

- 对照模组 [RienRift](https://github.com/CupOfChino/rengejieti/blob/3e33083e4b1cc5e463c88737b280f809404d65a9/mods/里恩/src/RienRift.cs) 和同目录的 RienTiming、RienStrikeLight。检查戴面、摘面的 S3-3 和狂乱 S10-1。普通镰刀第 37 帧与分镜 rift 对齐，改动压缩比例后核对穿身时间。狂乱中间段截取同一素材时不能提前切开画面。检查贴墙、反向、空中与 F3，确保收镰时背朝对手。
- [StageRienRift](Assets/Duel/Runtime/StageRienRift.cs) 与 [RienRift 着色器](Assets/Duel/Resources/Duel/RienRift.shader) 使用实时场景分层绘制刀口。核对暂停、重开和切人后原场景能恢复，分层不影响命中、血条或伤害文字。
- [RienClear](Assets/Duel/Runtime/RienClear.cs) 的点阵字形和辉光取自同目录的 RienDisplay.cs。时钟随战斗帧，提示和声音只由解放档位上升触发。连续完成 12 条指令时，第 3、6、9 条各响一次。检查开场、停顿和满级后无额外提示。

## 验证与交付

- [八角笼](Octagon/README.md)从 Octagon/参赛区读取可信的本机 C#。每人三角色共用 20 分钟，从收到题目起自计，只向选手提供 `Tools/New-EntrantKit.ps1` 白名单导出的个人包。除明确公开的三份[高级陪练](Octagon/样例区/README.md)，其余旧稿、战报、编译输出、Git 和其他作者资料不得混入。统一延迟 12 帧查看对手。仅同步[三份小 Dot 守擂稿与注册表](Docs/AddingStrategies.md#本机挑战席)及所需 Unity 元数据。参赛和公开练习包都不得附带守擂代码。仅保留[历届题包](Octagon/README.md#历届题包)列出的六份原始空题包供参考，新导出物和交卷仍由 Git 忽略。验收时核对三稿自测 168 局、每份新稿挑战 24 局、同作者不跳过挑战、正赛和挑战的排名及回放号独立。
- [联赛大厅](Docs/League.md)使用独立目录及现有 Cup 裁判。运行 `node Tools/League/check.cjs`，可加 `--player --ui` 做无界面录像核验和浏览器回归。用本地模拟回复测试协议，勿把赛事记录、客户端配置、私聊或对战脚本提交到仓库。
- 更改赛制或回放时，构建独立版后运行 `pwsh -NoProfile -File Tools/Test-Cup.ps1 -Player`。测试使用临时样本，覆盖两区编译隔离、八种场景与席位组合、双角色 96 局、三角色 216 局及角色配对分布、拒绝无效文件名、超时平局、跨对手共用抽签、换边种子一致、指定签表复跑的录像逐字节比较和独立版终局核对。验收后清理 Logs/CupChecks。
- 独立版 `-duelWatch <目录>` 按 DUL2 至 DULM 录像和 lineups.tsv 逐局播放，可用 `-duelRound 2` 从第二场开始。完整比赛后追加 90 帧双方松键。用 `-batchmode -nographics -duelWatchCheck <目录>` 检查所有场次，日志按序输出血量和帧数，错误退出码为 64。录屏也可直接读取这两份文件。未知操作者按合法文件名显示，不在播放器中执行脚本或查找外部资源。 对照每份战报的首席局生命与帧数，验证两届归档的 4 和 48 段 DUL2 录像，不要改旧文件头。

- 在工程根目录执行 `./Tools/Verify-Resources.ps1`，使用 Git 核对清单内每个文件的字节内容。
- Unity 菜单 **Duel → Run combat checks** 由 DuelEditor.Check 调用 [BindingChecks.cs](Assets/Duel/Editor/BindingChecks.cs) 检查键位。人工复测时先打一段连招，交换两个攻击键并取消。再交换并保存，先回看本局，再试双键连招。重启后确认键位仍生效，最后恢复默认并保存。
- [StrategyChecks.cs](Assets/Duel/Editor/StrategyChecks.cs) 检查双方固定 12 帧的对手信息延迟、重开历史、选择、取消、左右视角、镜像和重演。改动输入流程时从带 3 颗能量豆的训练切到策略观战，检查能量豆归零、R 自动重开和 F3 回放。再试「人机对战」下玩家控制左方，切换 2P 的通用和专属策略。选角大图由 Stage.SelectionPose 复用实战 Appearance，禁止单独指定攻击帧或按角色重写翻转。对照 select、selectReverse、selectMirror、selectNinjaMirror 和 arenaNinjaMirror，检查两席相向、刀忍直立、武器不出界。程序自检会依次截取选角、锁定、镜像训练、观战和测试卡，另检查中途取消仍可重演原局。
- 脚本对局统一通过 `StrategyViews.Read` 获取双方视角，首帧为 0，停顿和特写继续逐帧写入，菜单暂停不写入。严禁给回放按键再加延迟。复盘要区分原稿、临时策略对照和角色数值实验，单一作者组合的胜率不足以判断角色平衡。
- 独立版 smoke 的 `operators`、`operatorMenu`、`operatorReplay`、`operatorSwap`、`operatorFish` 和 `operatorFishLeft` 用于核对头像、换边、空中位置与同角色识别。回放从按键恢复，不能重新调用策略。
- [CardChecks.cs](Assets/Duel/Editor/CardChecks.cs) 用旧版角色包和 [JSON 样例](Tools/FighterExample.json) 检查属性继承、倍率、派生、非法配置和角色之间的隔离。测试只编译角色定义，避免占用实际角色 ID。
- 同一入口校验资源导入与战斗逻辑。对 100 条按键路径分别检查中央、左墙和右墙。另测同键长按、松手不追、最后一帧接招、空中续击、墙角反冲、格挡与闪避、穿身限制、击飞落地再结算、时间结束和状态重演。多条按键路径可以共用动作。
- [MechanicChecks.cs](Assets/Duel/Editor/MechanicChecks.cs) 与 [FormChecks.cs](Assets/Duel/Editor/FormChecks.cs) 覆盖整颗解控、余量保留、满 3 颗发动变身、强化与补给、预知眼与过热、血之洗礼、蓄力、盲血转换和两侧墙角路线。同步检查格挡不能补给、解控和完美防守、禁盾与血泪、燃烧和多次引爆、体力收支、取消边界、混乱回落与一次追伤。
- 按[招式与震颤](Docs/PartnerMechanics.md#招式与震颤)核对每一段的转化和引爆资格。先用子弹贯穿引爆普通震颤，再试解鹿双爆后用子弹贯穿引爆剩余灼热。两次的额外伤害分别为 0 和当次引爆所加混乱值的 3 倍，先扣盾。检查本段只叠层时没有引爆，灼热保留原衰减计时，引爆耗尽或自然衰减到 0 层时清除。归零后重新叠加应从普通震颤开始。
- 对照[引爆飘字实机图](Docs/PartnerMechanics.md#读懂震颤引爆飘字)和框架 [Tremor.cs 第 861–895 行](https://github.com/CupOfChino/rengejieti/blob/ed5bd2d902896892e401b52415ad4453e4457468/mods/巴士战斗框架/src/Tremor.cs#L861-L895)。每爆一组，金色「震颤引爆！」标签固定不变，混乱数字黑字金边，灼热才加右侧图标和白边深红伤害数字。单次混乱取 `BurstLoad / Bursts`，单次追加伤害取战斗结算的 `HotDamagePerBurst`，当前为单次引爆混乱值的 3 倍。核对普通单爆、灼热双爆和三爆的组数，数字应在最上层，贴墙、换边和多组重叠时仍能辨认。
- 框架 [BurstArt.cs](https://github.com/CupOfChino/rengejieti/blob/ed5bd2d902896892e401b52415ad4453e4457468/mods/巴士战斗框架/src/BurstArt.cs) 引用的 `tremor_burst_icon.png`、`scorch_burst_icon.png` 与[资源清单](Docs/Sources.tsv)中的 `buff_burst.png`、`buff_hottremor.png` 分别具有相同的 Git blob 哈希。直接复用工程内两张图标，避免重复导入。
- 菜单 **Duel → Build Windows** 覆盖当前的 `Builds/Windows`。命令行可在关闭同工程的编辑器后，用本机 Unity 可执行文件搭配 `-batchmode -nographics -quit -projectPath <工程绝对路径> -executeMethod DuelEditor.Build -logFile <日志绝对路径>`。
- 检查护盾时对照 `shieldHalfHp` 和 `shieldLowHp`。蓝条与血条内框等高，以靠近时钟的零刻度为固定起点，左右镜像向外延伸。宽度按剩余盾值占最大生命的比例换算。盾量不变时，检查失血、回血是否仍保持蓝条位置和长度。蓝条可覆盖剩余生命，盾量更高时可以延伸到空血区。确认生命数字始终清晰。检查 `armor` 中的正面轻击和出手存续，`blind` 中的受术者跟随特效。韧性按招式模板的 LightArmor 配置，技能倍率覆写和加速弹生成的变体必须继承该标记。盲血演出以 Feedback.BlindHits 为准，避免凭层数变化推断伤害。
- 独立程序冒烟检查使用参数 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -duelSmoke <已有的空目录>`。程序逐段验证后退出。检查开局与键位、走跑与停步、拼刀与闪身、追击与墙角、混乱和解控。新截图重点看 `energy` 的能量豆、`boost` 与 `supply` 的弹槽、`baptism` 与 `transformed` 的形态切换、`bloodcharge` 的蓄力进度和 `funeralprompt` 的逐拍提示。此检查会静音，部分用例预置压力或形态以覆盖指定情况。人工试玩还要听音效、检查真实按键与连招手感。
- 固定输入录屏使用下文的 `-duelShowcase` 参数，先确认磁盘空间和 `inputs.bin` 版本。验收后清掉原始流和临时输入。
- 提交前检查变更列表和文档链接，核对 .meta 完整性。交接给下一人时说明完成内容、验证过的情境、已知局限和下一步需试玩确认的问题。

- 调整体力后在新进程运行 `pwsh -NoProfile -File Tools/MeasurePace.ps1`。脚本复用游戏的 Sparring 与 Fight.Step，200 局轮换角色，定量比较前后半场同时不足闪避体力的帧占比、每秒接触和拼刀次数。另看真人的连续闪避消耗，别只用选入视频的对局评估平衡。
- 维吉里乌斯常态受击和混乱使用常态模型 guard，recoil 仅供拼刀和出招。绽放后检查专用受击、走跑和闪避姿势，不能混入常态踢击。血幕图集取 field.png 前 24 格和血滴格。破盾仍需受击反馈。瓦伦希娜眼标必须跟随本体和面向，禁止绑在残影头顶。解控只让发动者原地碎影、真身改变透明度。

## 实机录制与表现检查

- 在 Windows 构建中传入 `-duelShowcase <空输出目录>`。事先在该目录放入 `inputs.bin`，输出文件 `video.rgb` 和 `audio.f32` 不能已经存在。手工制作的零种子旧片仍可用 ASCII `DUL9`。新裁判写 ASCII `DULM`，文件布局沿用 DULL。DULL 及更早录像通过 `LegacySheath` 保留旧收刀输入，旧连斩可以点按。DULK 及更早录像通过 `LegacyDimension` 保留刀忍原本的次元斩触发条件。DULK 依据 `Key.ManualMove` 和左右方向重演真人转向，松手帧仍记 `Key.None`。DULJ 及更早录像通过 `LegacyFacing` 保留原来的自动面向。未带手动标记的策略输入继续自动面向。DULJ 停止举防自然回体，DULI 及以前通过 `LegacyGuardRegen` 保留举防每秒回 6 点的旧规则。DULI 的常规近战按目标躯干边缘判定，同时延长刀忍地面四连、藏刃、岚刀和重劈。DULH 及更早录像按 `LegacyBladeReach` 保留旧距离和中心判定，DULC 及以前仍优先用 `LegacyMobility` 对应的短刀。DULH 允许走跑和疾冲互穿。DULG 及更早录像按 `LegacyPushbox` 恢复贴身分离和转跑距离检查。DULG 的地面第三刀翻身劈可命中身后，DULF 及以前按 `LegacyGroundSpin` 保留正面判定。DULF 起，刀忍 F 在锁定后第 106 帧随空间碎裂结算，DULE 及以前按 `LegacySever` 保留即时结算。竖收动作由 `Tools/BladeSever.cjs` 从手部原件烘焙，随 `Tools/Pack-BladeNinja.cjs` 打包。DULE 沿用 DULD 的文件布局，启用刀忍新版空中追击与科目一衔接。DULD 及更早录像按 `LegacyBladeFlow` 重演旧连段。DULD 起使用四种场地、新跳跃、长短闪避、受击闪避预输入、刀忍地面 J 距离与岚刀重劈。DULC 及以前按 legacyMobility 重演，保留旧步法、跳跃、后闪、11 帧缓冲及旧 J 距离，不可接重劈。DULC 起仅狂乱最后一段压缩收势与同步硬直，戴面 67 帧，摘面两档 57 帧，DULB 及以前保留 101 和 86 帧。DULB 起允许迎招前闪绕背后接解兔。DULA 及更早录像要求完美闪避。DUL9 增加大招突击、处置全前摇霸体、成功防守后接段和狂乱收镰同步，DUL8 及以前录像保留旧时序。自 DUL8 起里恩摘面后减免 5% 直伤，DUL7 及更早录像沿用 10%。DUL7 起启用狂乱 2／2／3 分档抗打断。DUL6 及更早版本保留狂乱全程霸体。DUL6 起启用分段前摇和打断等级。DUL5 起里恩镰刀收尾命中后可穿身。DUL4 和更早版本保持原站位。自 DUL4 起，维吉里乌斯按血线支付血泪，绽放后只加速回气 10 秒。DUL2 和 DUL3 的布局相同，沿用固定 1.5% 血泪与绽放永久双倍回气。DUL2 没有处置霸体。未知 DUL 版本拒绝读取。每场依次写双方角色编号各 1 字节、双方初始横坐标各 2 字节、初始能量百分比各 1 字节（0 至 100）、帧数 2 字节、场地编号 1 字节（DULD 至 DULL 为 0～3，DUL2 至 DULC 为 0 或 1）。DULA 至 DULL 在场地后追加当局 `RienSeed` 4 字节无符号整数，播放器用它初始化对局，之前版本用 0。之后每帧按 P1、P2 顺序各写 2 字节，均为小端，位定义见 [Key](Assets/Duel/Core/MoveBook.cs)。没有文件头的旧录像仍按旧规则、平地、无开关、每人每帧 1 字节读取。编号 0 为瓦伦希娜，1 为维吉里乌斯，91 为里恩，92 为刀忍。战斗由 Fight.Step 驱动。
- 画面是所选分辨率的 RGB24，第一行在下，每秒 60 帧。音频按游戏里的台词、音效触发帧和音量混合，48 kHz 双声道浮点小端。转码时垂直翻转画面，核对声画时长、双方攒满 3 颗时的同框效果、刀柄换弹、心焰和绽放特写。仅将 MP4 留在 Recordings，清理本次的原始帧和音轨。展示预置能量豆的段落与从 0 颗开始的对局须区分说明。
- 导出策略对战时，可以在 `inputs.bin` 旁提供 UTF-8 的 `lineups.tsv`。每场一行，无表头，按 P1、P2 顺序写两个注册名，用制表符分隔。逐场核验角色和阵容，使用观战头像与双方按键栏。缺省时兼容旧录像。Windows 版可追加 `-duelVideoPipe 管道名`，由预先启动的本机命名管道服务接收同格式的 RGB 帧，边录边编码，不会写入巨大的 video.rgb。音轨仍输出到 audio.f32。
- [绽放导入脚本](Tools/ImportEgo.cjs) 从用户模组提取图集和分镜，需要 Node.js 和 sharp。普通拉取工程无需重新生成。交接时运行 `Tools/Verify-Resources.ps1` 核对资源清单，注意角色身份与动作所属形态。

### 新版心光的资源位置

- [正式数据](Assets/StreamingAssets/ShinNative.bytes)取自[自定义心](https://github.com/CupOfChino/rengejieti/tree/873b7e820b7ff57c8056118c118577bcef72ff2c/mods/自定义心/实验/原版心光)。与工坊 3801085814 的 `Bus/ShinNative.bytes` 同源。`Docs/Sources.tsv` 中以 `Assets/StreamingAssets/` 开头的目标按工程相对路径读取，其余仍相对 `Assets/Duel/Resources/Duel/`。发布 Windows 版时保留 StreamingAssets。
- [StageHeart](Assets/Duel/Runtime/StageHeart.cs)每次只读一帧，两边共用两张半浮点贴图。底光 148 × 218，微粒 62 × 144，偏移分别为 (0,107) 和 (2,81)。瓦伦希娜与维吉里乌斯取预设伙伴宽高 0.35，脚点零偏移。源角色每单位 550 像素，心光每单位 48 像素，乘以舞台人物比例。按角色层级 −1 和 +2 绘制，绽放后微粒在披风之前。线性工程只转换 RGB，保留高光和原始透明度。[预乘材质](Assets/Duel/Resources/Duel/Ego/Heart/Shin.shader)使用 `One / OneMinusSrcAlpha`，透明度只缩放一次。
- 心光按 30 fps 持续播放。帧号从零起，0–169 接 180–189 的过渡帧，再从 67 续播。开战前采用待机时钟，开战后按战斗帧推进。`DuelEditor.Check` 核验帧头、长度、循环边界和着色器。画面复测双角色待机、跳跃、换边、护盾、盲血、满豆、绽放特写、战败与重开。

## 定期清理与删除约定

**Git 是版本记录。** 每次交接前清理本次临时文件，持续开发时每周及每个里程碑复查一次无用内容。回退通过 Git 历史、分支或标签完成。不要在本地大量保留工程副本、日期备份、旧构建、压缩包或重复的模组资源。

1. 检查工作区和文件来源，区分仍有引用的工程文件、他人工作与已确认能丢弃的临时内容。只清理最后一类。对真实资产变动先检查引用并保留 Git 历史。不要清理未提交的创作、存档或授权信息。
2. 清理过期导出、测试日志、临时拉取目录、无用截图和重复资源。通常只保留一套可用的本地 Windows 版本。正在使用的 Library 是可重建缓存，日常无需反复清空。
3. **已确认无用但删不掉的内容，统一移到项目根目录的 `可删除/`。** 这个目录仅按需创建，在 .gitignore 中排除，不能被工程引用或用来备份。交接时告诉用户只需手动删除整个文件夹，无需逐个甄别。
4. 如占用同时阻止移动，记录具体路径和原因，待占用解除再移入同一目录。不要强关用户程序、绕过权限或把仍有疑问的文件混入其中。
5. 清理后再次运行必要检查，确认项目不依赖临时路径，使用 `git status --short` 确认预期以外的变更为零。
