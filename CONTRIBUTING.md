# 协作与交接

[试玩入口](README.md) · [战斗设计](Docs/Design.md) · [原始资源清单](Docs/Sources.tsv)

## 讨论玩法时主动指出问题

**发现方案可能损害对战体验时，当场指出来。** 这条约定适用于所有协作者，包括 AI。玩家描述想要的感受，协作者要独立判断具体做法能否达到目标。无论提议来自谁，发现问题都要说清楚，自己的建议有误也要主动纠正。

- 先说清想保留的体验，再用一段具体对局解释风险。分别说明进攻方和防守方会遇到什么、哪一方可能失去选择。用按键、站位和动作举例，术语第一次出现时解释含义。
- 指出问题时，给出能保留原意的替代方案和最小验证办法。区分个人偏好、已验证的规则和待试玩的数值。证据不足就说明不确定之处，避免把讨论中的建议写成已定规则。
- 以[受击解困](Docs/Design.md#受击解困与防无限连)为例。双方每场各有一两次脱身机会，既要让挨打的人能做决定，也要让抓住破绽的人有机会打完连段。若次数耗尽后仍可能被无限连，先查连段为何能循环，再讨论解困次数。

## 开始工作

1. 使用 Git 查看当前分支和工作区，拉取前先确认他人未提交的改动。多人并行时从最新 main 建功能分支，按问题拆分提交。避免同时修改 Arena 场景或同一个 Unity 设置文件。
2. 统一用 Unity **6000.3.31f1**。工程采用 URP 2D，打开 `Assets/Scenes/Arena.unity`。场景内的 Duel 对象挂载 DuelRunner，Game 视图可直接运行。角色、舞台、特效和界面由运行时代码创建，编辑模式下不显示它们。
3. 先复现要修改的手感或故障，记下角色、模式、距离、按键、预期与实际结果。F1 可看坐标、动作计时和缓冲，F3 可立即回看本局，重开会清空这段回放。
4. 每次只调整一个可解释的问题。改变规则、数值、目录或按键后，随本次提交更新设计说明、测试或 README。

## 代码地图

| 位置 | 责任与常见改法 |
|---|---|
| [Fight.cs](Assets/Duel/Core/Fight.cs) | Match 和 Fighter 保存一帧完整战斗状态。Fight.Step 接受双方输入，更新站位、受击、资源与胜负，返回一次性的 Feedback |
| [MoveBook.cs](Assets/Duel/Core/MoveBook.cs) | 起手、后续分支、前摇、生效时长、总帧、攻击距离、前移、伤害、防御削减、拼刀值、击退距离、抛起高度及持续帧数。Skill 的数值和 Table 下标一一对应 |
| [Sparring.cs](Assets/Duel/Core/Sparring.cs) | 电脑只通过按键参与。使用确定的种子和前一帧状态作决策。若要从中途恢复电脑自主思考，还须保存 Sparring 的内部状态 |
| [DuelRunner.cs](Assets/Duel/Runtime/DuelRunner.cs) | 采集键盘、驱动 60 Hz 固定步进、模式切换、双人输入记录、回放和独立程序自动检查 |
| [Choreography.cs](Assets/Duel/Runtime/Choreography.cs) | 每个 Skill 对应姿势序列和出招音。命中停顿时动作帧冻结 |
| [Stage.cs](Assets/Duel/Runtime/Stage.cs) | 脚点定位、翻转、场景和镜头、特效复用、音效与镜头反馈。演出只消费状态和事件 |
| [StageMotion.cs](Assets/Duel/Runtime/StageMotion.cs) | 调查员走跑采样、保存上一姿势、变招剪影与脚边扬尘 |
| [PoseEcho.shader](Assets/Duel/Resources/Duel/PoseEcho.shader) | 从角色贴图的透明度生成单色剪影。颜色和淡出时长由 StageMotion 设置 |
| [StageEffects.cs](Assets/Duel/Runtime/StageEffects.cs) | 将两套演出切成格斗招式，各自调节出手提前量、命中层、落点和余波 |
| [ValencinaLayers.cs](Assets/Duel/Runtime/ValencinaLayers.cs) | 读取 VSL1 实战包的尺寸、支点、时间和图层，只解码用到的三招共享的十层 |
| [DuelHud.cs](Assets/Duel/Runtime/DuelHud.cs) | 生命、防御、层数、按键提示、暂停及 F1 叠加层。屏幕参考尺寸 1600 × 900 |
| [Editor](Assets/Duel/Editor) | DuelImporter 管理贴图导入。DuelEditor 提供校验和构建菜单。CombatChecks 包含纯逻辑检查 |

**保持判定可重演。** Duel.Core 不引用 Unity。规则只接收按键和整数逻辑帧，禁止从实际帧率、动画回调、相机位置、音效播放状态读取战斗结果。录制保存双方每帧的输入，回放直接消费这些输入。同版重演一致是后续联机的基础，当前仍为单机。

## 增加一段动作

1. 明确动作在连段里的用途、可接前驱和终结条件。扩展 Skill 与 Table，检查每个起手沿 J、K、L 是否都有合理终点。补一个能复现它的测试。
2. 在 [rig.json](Assets/Duel/Resources/Duel/rig.json) 注册姿势。坐标以原图左上角为原点，单位为像素，标注落脚位置。A 对应瓦伦希娜，原图朝左，B 对应维吉里乌斯，原图朝右。保留透明边界和原始尺寸。
3. 在 Beat.Of 配置四拍姿势和音效。在 StageEffects 中配置出手、命中和余波图层，并检查击退声的延迟。一次伤害只能由 Fight.Step 结算一次，避免第二次冲击声重复扣血。
4. 调距离时分别检查起手前移 Travel 和命中击退 Knockback。Lift 与 Flight 控制抛起高度和时长。Fight.Step 先推进两人动作和击退，再做追击、绕背换边、分离和带朝向的接触结算。保留每帧整数采样，不能从表现层反写站位。修改追击速度或接招时间时，检查最晚接段、继承的空中高度，以及贴墙后反向滑开的距离。
5. 复测左右朝向、空挥、格挡、拼刀、贴墙、换边、手动接段、长按与回放。如果调整场地宽度，需要同时检查双方在最远两端和同一墙角的可见性。

## 调整步频和残影

- 走跑共用 Motion.Walk。Fight.RunAt 控制最短按住时间，HasRunway 判断剩余空间，RecordStride 在分离和边界处理后累积实际位移。Fighter.Running 和 Stride 跟随快照存取，变向、停步和出招时重置。StageMotion.Gait 按距离映射到原始走跑帧，WalkCycle 和 RunCycle 分别控制一轮动作所需的世界距离。调步频后复查落脚扬尘、贴墙停步、对冲、转向和回放。
- 残影参考 [瓦伦希娜模组 StrikeEffects.cs](https://github.com/CupOfChino/rengejieti/blob/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b/mods/boss战%20瓦伦希娜/src/StrikeEffects.cs#L136-L190) 的 SampleAttackPose 和 LeavePoseEcho。每个逻辑帧记录姿势、脚点、朝向和倾角，攻击换姿保留刚离开的动作。变招与前闪单独延长显示，位移中间隔取样，每人每帧最多一影。换回普通特效时恢复共用材质，避免刀光也变成剪影。
- 检查两边朝向、贴墙、双方同时前闪、背向攻击与绕背后接招。出招者的朝向保持到收招或被击中。不能根据两人的实时位置把已出手的刀转向身后。独立版截图可核对闪身时双方站位和判定。

## 资源与版本控制

- 当前输入来自 [CupOfChino/rengejieti](https://github.com/CupOfChino/rengejieti/tree/c34794e98b1150cf875f2b37c1a6feb4b06dfd5b) 的 master 固定提交。原始路径、相对 `Assets/Duel/Resources/Duel/` 的目标路径、Git blob 哈希见清单。共 46 张姿势、118 张走跑帧、155 张独立特效图、1 个 VSL1 实战包、9 段音频和 1 张背景。文档截图来自 Windows 实机检查。按演示的功能更新对应截图。
- 瓦伦希娜的旧模组目录混有罗佳人格持双刀张臂的素材（源文件 `skill1_7.png`）。不得将这张图用作瓦伦希娜的动作或剪影。拔刀命中使用 `finish_cut`，上挑预备使用 `finish_guard`。引入其他姿势时逐张核对人物特征和动作。
- 拉取所需文件即可。新来源要补仓库、固定版本和清单。若修改源图或改编音效，记录变化并更新目标哈希，保留可追溯的原始版本指针。
- Unity 资源和 .meta 一起新增、移动或删除，优先使用编辑器操作。Resources 下的内容随构建打包，字符串路径引用需同时查代码和配置，不能仅凭场景引用数为零就删除。工程依赖由 Packages 的 manifest 和 lock 文件共同记录。
- 保留工程源文件、必要资源、文档和校验工具。不要提交凭据、个人路径、Unity 授权文件、本地缓存或可再生成的构建。

## 复现第二版素材

- 模组提交与上方固定版本一致。清单里的 `frames.cjs#frames/...` 表示由该作者脚本生成的 PNG，哈希对应导出文件。进入 `mods/瓦伦希娜调查员sd小人`，在可用 pngjs 和 @napi-rs/canvas 的 Node 环境执行 `node frames.cjs <已有的空输出目录>`。取 animation.bytes 中 walk 与 run 引用的图，不需要把原始工程、完整导出包或依赖目录放入本仓库。
- 维吉里乌斯的 walk 与 run 来自 `mods/维吉尔/resource/vfx/vergilius/investigator/animation.bytes`。两份 animation.bytes 的每行从动作名、循环标记开始，随后为逐帧的图名、脚点 X、脚点 Y、时长。保留两条循环的顺序写入 motion.json，时长单位为 1/120 秒。走跑帧默认向右，原地攻击姿势仍按 rig.json 对应的朝向处理。
- `slashes.bytes` 来自瓦伦希娜接待战的 resource/vfx/valenna。文件保持原字节，读表时按招式编号取轨道。维吉里乌斯的 885401、885402、885403、885405 四套分镜从源库读取，用 `node Tools/BuildVergiliusTimeline.cjs <源仓库根目录>` 生成 vergilius.json。七段共 97 个特效事件。调段边界后重新运行生成器并复核格挡、空挥、穿身和踢飞。
- 本工程包含运行所需资源。以上步骤用于更新素材，普通拉取和试玩无需另装 Node。

## 验证与交付

- 在工程根目录执行 `./Tools/Verify-Resources.ps1`，使用 Git 核对清单内每个文件的字节内容。
- Unity 菜单 **Duel → Run combat checks** 校验资源导入与战斗逻辑。对 100 条按键路径分别检查中央、左墙和右墙。另测同键长按、松手不追、最后一帧接招、空中续击、墙角反冲、优势层数、格挡与闪避、穿身限制、击飞落地再结算、时间结束和状态重演。多条按键路径可以共用动作。
- 菜单 **Duel → Build Windows** 覆盖当前的 `Builds/Windows`。命令行可在关闭同工程的编辑器后，用本机 Unity 可执行文件搭配 `-batchmode -nographics -quit -projectPath <工程绝对路径> -executeMethod DuelEditor.Build -logFile <日志绝对路径>`。
- 可选自动检查使用独立程序参数 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -duelSmoke <已有的临时目录>`。指定空目录，程序会写入开局、后退、远距、轻点行走、奔跑、贴身停步、拼刀、弹开、接近、绕背、反击、上挑、击飞、追击、贯穿、训练、踢击、踢飞和墙角截图，检查后退出。测试会静音。人工试玩还要听音效、检查真实按键与连招手感。
- 提交前检查变更列表和文档链接，核对 .meta 完整性。交接给下一人时说明完成内容、验证过的情境、已知局限和下一步需试玩确认的问题。

## 定期清理与删除约定

**Git 是版本记录。** 每次交接前清理本次临时文件，持续开发时每周及每个里程碑复查一次无用内容。回退通过 Git 历史、分支或标签完成。不要在本地大量保留工程副本、日期备份、旧构建、压缩包或重复的模组资源。

1. 检查工作区和文件来源，区分仍有引用的工程文件、他人工作与已确认能丢弃的临时内容。只清理最后一类。对真实资产变动先检查引用并保留 Git 历史。不要清理未提交的创作、存档或授权信息。
2. 清理过期导出、测试日志、临时拉取目录、无用截图和重复资源。通常只保留一套可用的本地 Windows 版本。正在使用的 Library 是可重建缓存，日常无需反复清空。
3. **已确认无用但删不掉的内容，统一移到项目根目录的 `可删除/`。** 这个目录仅按需创建，在 .gitignore 中排除，不能被工程引用或用来备份。交接时告诉用户只需手动删除整个文件夹，无需逐个甄别。
4. 如占用同时阻止移动，记录具体路径和原因，待占用解除再移入同一目录。不要强关用户程序、绕过权限或把仍有疑问的文件混入其中。
5. 清理后再次运行必要检查，确认项目不依赖临时路径，使用 `git status --short` 确认预期以外的变更为零。
