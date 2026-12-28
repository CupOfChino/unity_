# 新增角色与技能

## 先用第三个角色跑一局

1. 将 [FighterExample.json](../Tools/FighterExample.json) 放进 `Assets/Duel/Resources/Duel/Fighters/`。首次添加时创建目录，退出 Play 再导入。启动时按文件名顺序注册，F4 轮换玩家，F5 轮换对手，Tab 交换双方。
2. 样例沿用 A 的贴图。选「试作剑士」，按 F2，靠近按 J，命中后松开并同时按 J 和 K，再按 K。打完追刺会获得一枚猎印。
3. 再次靠近，用后方向 + L 起手，按提示再点两次 L。确认出现「破阵」、三格按键、独立特写姿势，发动即扣一枚。
4. 用 F3 检查回放，再试镜像对战。样例保留在 Tools 即可。没有额外角色包时，从仓库根目录运行独立程序的 `-duelSmoke` 会临时安装样例并验证完整流程。日常游戏不读取 Tools。

## 一份 JSON 定义一个角色

| 字段 | 约定 |
|---|---|
| id、name、hint | 使用稳定且唯一的整数 ID，从 100 开始。后两个字段用于血条和底部操作提示 |
| rig | A 和 B 是当前两套动作与特效模板。A 原图朝左，B 原图朝右。换皮和重新组合路线时沿用其中一套 |
| light、heavy、special | 分别为 J、K、L 的起手，用所属模板的 Skill 名称。普通长按路径仍走 Move.Chain |
| invulnerableFrames、future、barrier | 闪避无敌帧数为 1 至 19。后两项控制拼刀累积和鲜血屏障 |
| markFrom、markEnd | 可选。普通攻击以前一个动作接指定终结并命中时攒一枚。手动路线用各自的 gain |
| routes | 手动招式数组。每一条是该角色独立的指令和逐拍流程 |
| voices | 独立的语音库名。只匹配本库的事件，没有录音可留空 |
| poses、walk、run | 可选的静态姿势覆盖和步态帧。未提供时回落到模板 |

### 定义路线

- 每条路线提供全局唯一的整数 id、name、button、cost 和 beats。button 是后续单次按键，beats 按顺序列出 2 至 8 个模板动作。最后一个必须是终结动作，前面的动作必须可续。普通路线的最晚接段为 W+10，大招为 W+14。
- 后方向起手用 direction 为 -1，前方向用 1。命中后分叉用 chord，如 `J+K`，并把共用起手写在 beats[0]。同一个起手目前允许一条双键分叉，分叉额外消耗 cost。两项都省略时表示完美闪避后的派生，每角色最多一条。
- gain 是终结命中时增加的猎印。超级大招需要方向、marks、intro 和 portrait，每个角色最多一招。marks 为 1 至 6，intro 是特写逻辑帧数，portrait 填姿势键名。给出可实际获得猎印的普通路线。为长连招验证 120 帧受击保护上限、墙边追击和末拍前摇。
- 一次性动作、数值与碰撞定义见 [MoveBook.cs](../Assets/Duel/Core/MoveBook.cs)。[Roster.cs](../Assets/Duel/Core/Roster.cs) 负责按 ID 绑定角色与招式。[FighterPack.cs](../Assets/Duel/Runtime/FighterPack.cs) 将内容文件编译成同一种定义。开发时遇到重复 ID、无效按键或混用不兼容模板会报错。

### 替换美术和语音

姿势字段看样例。image 相对 `Resources/Duel/`，不带扩展名。x、y 为从原图左上角量出的落脚点。静态 poses 的 key 与 [rig.json](../Assets/Duel/Resources/Duel/rig.json) 去掉 A/ 或 B/ 后一致。自定义 walk 和 run 各自填有序帧数组，按真实移动距离采样，步态资源朝右。做全新造型时同时覆盖待机、受击、防御、闪避、走跑、全部用到的攻击姿势和大招特写，避免漏帧露出原模板。

语音放在 `Resources/Duel/Voice/`，对应事件表放在 `Resources/Duel/VoiceBanks/`，结构参考 [voices.json](../Assets/Duel/Resources/Duel/voices.json)。bank 对应角色 voices，clip 不带扩展名。event 可写动作名、前一动作/当前动作、perfect、intro/路线ID。内置路线使用枚举名，外部路线使用十进制 ID。priority 从 0 到 3，3 保留给大招。gain 为播放音量，subtitle 为空时不显示。长台词可用 split 指定切换帧、index 指定字符切分位置。避免重复注册同库同事件。

## 边界与验证

角色包随 Unity 工程导入和构建。当前可以添加角色、替换贴图与语音、重排指令并复用两套演出。全新动作判定、特殊资源规则和新特效模板仍需 C#，见[增加一段动作](../CONTRIBUTING.md#增加一段动作)。对战仍为本机 1 对 1，尚无联机同步、运行时热加载或图形化编辑器。

交付时把自有或获准使用的素材和对应 meta 一起提交，记录来源。执行 [协作指南](../CONTRIBUTING.md) 的战斗检查、资源验证、独立程序冒烟测试。输入回放只保存当前局，修改角色配置后重新录制。
