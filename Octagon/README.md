# 八角笼 · 裁判手册

当前比赛每人 **10 分钟**，收到题目即自行计时。所有策略都只能看到 **0.2 秒前（12 帧）的对手**，自己的动作、命中反馈和按键即时。

## 发题与收稿

1. 在工程根目录执行 `pwsh -NoProfile -File Tools/New-EntrantKit.ps1`。默认生成三份独立的发题包，放在 `Octagon/发题`。已有同名包时可用 `-Output` 指定新的空目录。新增选手可在 PowerShell 调用脚本时传 `-Authors @('Fox','Star')`。
2. 每人只发对应的压缩包，附上“收到题目即自计 10 分钟，请先读包内赛前须知”。每包只含[规则](参赛区/赛前须知.md)、战斗核心、普通电脑、白龙娘和自测工具。不要给选手发仓库、历史战报、裁判目录或其他人的包。分包不能限制同一系统账户读取本机其他文件。需要严格隔离时，把压缩包交给各自独立的运行环境。
3. 每人私下交两份源文件。等交稿结束，再把本轮可信的脚本放进[参赛区](参赛区)。本机 C# 程序以当前账户权限运行，不要运行来源不明的稿件。临时参赛无需启动 Unity 或编辑注册表。
4. 双击 [开赛.cmd](开赛.cmd)，完成后自动观战，终端不提前显示比分。按空格暂停，← → 换场，R 重放，Esc 回普通对战。[战报.cmd](战报.cmd) 可查总成绩、分场景战绩、逐场明细和回放编号。[Watch.cmd](Watch.cmd) 重看本轮，不执行选手程序。

| 操作者 | 瓦伦希娜 | 维吉里乌斯 |
|---|---|---|
| 小 Dot | DotVal.cs | DotVerg.cs |
| 猫猫 | CatVal.cs | CatVerg.cs |
| 大肥鱼 | FishVal.cs | FishVerg.cs |

文件名与公开类名相同，命名空间 `Duel.Core`。作者名前缀一至二十四个字符，首位是字母或汉字，后续可含数字和下划线。大小写保持一致。每个文件只放一套策略。Dot、Cat、Fish 的观战头像会随角色和席位变化，读取旧录像时也生效。其他作者无需在裁判代码中登记。[详细接口和连招](../Docs/StrategyDuel.md)

## 比赛与回放

每两位作者的所有角色两两交手，同作者之间跳过。每组测试双高台和无高台，各从左右边界（225、3575）以及全场的 1/4、3/4（950、2850）起步。四个场景各换边一次。三人各交两稿共 12 组、96 局，48 场首席录像。每一局都按原始输入核对终局，录制局还会检查重开后输入是否一致。

- 正式阵容仅来自参赛区顶层的 .cs 文件。缺稿不自动补位。请核对名单后开赛。投稿、发题包、归档和本地成绩由 Git 忽略。
- [样例区](样例区)独立编译与保存结果。试跑样例请用其中的 **试跑样例.cmd**。[快速开赛.cmd](快速开赛.cmd) 仅打双高台四分位，仍会覆盖正式区上次成绩。
- 正式战报与按键文件在 `Octagon/Results`，包括 index.html、rounds.csv、inputs.bin、lineups.tsv。各席生命、命中等按 P1、P2 记录。帧数含停顿、特写和落地，不含结算停留。绽放和首次命中帧为 0 表示未发生。
- 下一届前将本届参赛稿与成绩一并移至本机 `Octagon/归档/届次`。首届已归档，旧稿不再参与编译。[首届复盘](../Docs/Octagon-01.md)仅供裁判查看。保留一份档案即可。

## 命令行

Windows 需要 .NET SDK 6 或更新版本。双击入口先强制重编，避免误用旧时间戳的同名脚本。没有播放器时依然生成战报，重建独立版见[协作指南](../CONTRIBUTING.md#验证与交付)。

```powershell
dotnet build Tools/Cup -c Release --no-incremental
dotnet run --project Tools/Cup -c Release --no-build -- --blind
# 指定两个已交稿的选手，默认打齐四个场景
dotnet run --project Tools/Cup -c Release --no-build -- --pair DotVal FishVerg
# 只试样例，结果留在样例区
dotnet run --project Tools/Cup -c Sample
# 从第二场开始观看
.\Builds\Windows\ProjectDuel.exe -duelWatch "$PWD\Octagon\Results" -duelRound 2
```

指定 `--quick`、`--flat` 或 `--gap` 改成单场景，默认高台和间距 1900，间距需为 202 至 3350 的偶数。自动测试可设置环境变量 `PROJECTDUEL_NO_WATCH=1` 跳过最后的自动播放。裁判的命令和快速开赛都会更新所在赛区的结果。
