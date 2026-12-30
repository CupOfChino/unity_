# 刀忍 · 人解特效编辑器

本目录只用于个人跨设备迭代，制作完成后删除。默认使用[小银贴、无背刀的九个姿势](../Parts/Silver/Poses.png)。手、刀和鞘已随姿势合成。青光和金光用来检查挂点，正式刀光尚未制作。

## 本地打开

1. 将 ProjectDuel 和 [rengejieti 的 master 分支](https://github.com/CupOfChino/rengejieti/tree/master/tools/vfx-editor) 放在同一父目录。入口读取后者的 `tools/vfx-editor/server.mjs`，不修改人解源码。另有现成人解仓库时，可将环境变量 `RENGEJIETI_ROOT` 指到其根目录。
2. 使用 Node.js 20 或更新版本，在本地双击 [Open.cmd](Open.cmd)，或在本目录运行 `node start.cjs`。保留命令窗口，浏览器会打开只监听本机的编辑器。如果没有自动打开，请复制窗口内带 `?skill=97100` 的地址。
3. **如果弹出「工程设置」，点击「取消」。** 视觉分镜已经载入，无需指定人解游戏目录。点「播放」查看九式，或点动作轨的时间按钮查看某个姿势。保持「预览运镜」开启，以免长刀超出画布。
4. 制作单招时，在「技能分镜」里选一个姿势，点「查看整招」。这 9 个入口均为无特效的独立底稿。需要刀光时，点「导入图片或帧」增加图层，定位到左侧角色，再选择挂点。
5. **点「保存工程」会下载 .vfx.json。** 将下载的文件保存在此目录下，取独立文件名，例如 `Draw.vfx.json`。跨电脑请同步该文件，另一台电脑也用同一个入口启动，再点「打开工程」。请勿把编辑成果留在临时角色目录。完成后按 Ctrl+C 退出。

如果家里尚无人解源码，可在两个项目共同的父目录用以下命令只取编辑器。已有人解工程时无需重复克隆。仓库的默认 main 分支没有此套工具。

```powershell
git clone --branch master --single-branch --depth 1 --filter=blob:none --sparse https://github.com/CupOfChino/rengejieti.git rengejieti
git -C rengejieti sparse-checkout set tools/vfx-editor
```

## 给下一次制作

- [设计稿](../README.md) 的逐拍表是 60 Hz 的战斗提案。[九式定位工程](Ninja.vfx.json) 每 0.75 秒换一张图，仅用于校准位置。不要把展示次序、占位编号或时长当作战斗参数。
- 编辑器的「左眼」可用于目光提示，「剑鞘口」对应金色光点，「铳剑口」借给出鞘刀尖或伸出的指尖，对应青色光点。当前没有露刃或伸指时隐藏青光。选择单个姿势后，两层定位光都会去掉。
- 起手可先试[反手拔刀](../Parts/Silver/PNG/Draw.png)和[竖刀入鞘](../Parts/Silver/PNG/Close.png)。按[原片图册](../index.html)核对刀线、鞘口和收势，先测两侧镜像，再检查保存重开。
- [启动脚本](start.cjs) 读取[九式锚点表](../Parts/Silver/PNG/Pivots.json)及[姿势定义](../Parts/rig.js)，以固定角色 ID 注册到独立的临时作者工程。新导入的图片随编辑器的工程文件保存，角色本身由本仓库提供。改摆位后先重新导出 PNG 和锚点，再重启编辑器。
- 已验证的人解版本为 [3e33083](https://github.com/CupOfChino/rengejieti/tree/3e33083e4b1cc5e463c88737b280f809404d65a9/tools/vfx-editor)。当前入口只供视觉预览和分镜保存。未配置游戏音轨写回、宿主联动或 ProjectDuel 战斗运行时。
