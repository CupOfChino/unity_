# 刀忍 · 透明分件

[打开姿势对照页](index.html)　·　[查看技能表](../README.md)　·　[小银贴版九式](Silver/Poses.png)　·　[角色锚点](Silver/PNG/Pivots.json)

![刀忍持刀，另一手持鞘](Silver/PNG/Guard.png)

## 取用

本版使用[上传图改制的小银贴半身](Silver/README.md)，沿用黄色表情手、刀和鞘。按原片重新摆位，没有取得作者的模组源文件。银色护额用两颗铆钉和空白金属面，刀镡、鞘口和手指来自这次制作。成品的反光和轮廓比视频清晰，指节、额牌纹样与刀的比例有差别。

| 目标 | 文件 | 使用方式 |
|---|---|---|
| 半身 | [Free.png](Silver/Free.png) | 银额贴，背刀已去掉。底边中心对齐，透明留白不算身高 |
| 拳背握物 | [Grip.png](Grip.png) | 盖在刀柄或刀鞘前方，另一侧可镜像 |
| 掌心握物 | [PalmGrip.png](PalmGrip.png) | 带竖向短柄，组合时取掌心区域压在同轴刀柄上 |
| 空拳与伸指 | [拳面](Emoji/oncoming-fist_1f44a.png) · [掌心](Emoji/raised-fist_270a.png) · [伸指](Emoji/backhand-index-pointing-right_1f449.png) | 保留原始表情文件 |
| 单独刀具 | [刀](PNG/Sword.png) · [鞘](PNG/Scabbard.png) · [原始双件图](KatanaPair.png) | 刀尖朝右，鞘口朝左 |
| 已握好的刀 | [拳背握刀](PNG/GripSword.png) · [掌心握刀](PNG/PalmSword.png) | 以掌心为旋转点，握柄和手一起转 |
| 握鞘 | [单手握鞘](PNG/GripScabbard.png) · [带鞘握刀柄](PNG/Sheathed.png) · [压住鞘口](PNG/Carry.png) | 根据握刀位置选用，避免贴两只手 |

| 压鞘待机 | 反手拔刀 | 斜举刀 |
|---|---|---|
| ![压鞘](Silver/PNG/Idle.png) | ![拔刀](Silver/PNG/Draw.png) | ![斜举](Silver/PNG/Lift.png) |
| **回字斩** | **神秘之矢** | **竖刀入鞘** |
| ![回字斩](Silver/PNG/Drop.png) | ![神秘之矢](Silver/PNG/Point.png) | ![竖刀入鞘](Silver/PNG/Close.png) |
| **举拳收势** | **升龙预备** | **补画持刀架势** |
| ![举拳](Silver/PNG/Win.png) | ![升龙预备](Silver/PNG/Fists.png) | ![持刀](Silver/PNG/Guard.png) |

## 尺寸和锚点

- [对照页](index.html) 可切换 9 个静态姿势、显示各层、镜像、更换背景。勾选「76 像素」可以接近原片里通常的半身尺寸。画面小于所需空间时会缩小以保证刀尖仍然可见。下载链接指向完整默认姿势。
- [小银贴姿势锚点](Silver/PNG/Pivots.json) 记录九式的尺寸、锚点和参考帧编号。独立武器的锚点在[原分件表](PNG/Pivots.json)里查看 equipment 项。角色图锚点在站直时的半身底边中心，武器图在握点。图像四周按各自内容留边，不能统一套用图片正中心。
- `anchorTopLeftPx` 从图片左上角向右、向下计像素。`unityPivot` 从图片左下角按宽高归一化，可直接作为 Sprite Editor 的 Custom Pivot。角色图每个预览像素对应 6 个纹理像素，武器图对应 9 个。若给角色图设置 PPU 为 600，武器图设为 900 即同尺度，绝对值按项目定。
- [rig.js](rig.js) 的 `regions` 依次记录图名、左上角、裁取尺寸、矩形内握点及目标宽高。手相对身体基点以右、下为正，角度顺时针为正。场景中的层次顺序为后方刀鞘、半身、前方武器和握手。收刀时只显示尚未入鞘的刀段。
- 如需修改摆位，调整 `poses` 以后，在能解析 `@napi-rs/canvas` 的 Node 环境中运行 `node render.cjs`，会更新 Silver 目录中的九式总览、9 张角色 PNG 和对应锚点表。已提供成品，查看和试摆无需安装依赖。静态拼装与游戏运行时相互独立。

[初版半身](Ninja.png)和原 PNG 目录下的旧姿势仍可供对照。

## 素材来源

[蕾忍宗背景资料](https://wiki.ottohub.cn/index.php?title=%E8%95%BE%E5%BF%8D%E5%AE%97) 提到忍者形象来自 🥷。对照 [多平台的忍者表情](https://emojigraph.org/ninja/) 和 [刀忍视频](https://www.bilibili.com/video/BV1wV7SzzEEg/) 后，选用 Apple 样式作为参考。未证实原视频采用的表情版本。参考帧只在对照页展示，PNG 输出不含视频像素。

| 查到的表情 | 本地原图 | 在线图源 |
|---|---|---|
| 原始忍者 · 对照底图 | [ninja_1f977.png](Emoji/ninja_1f977.png) | [Apple 样式原图](https://em-content.zobj.net/source/apple/391/ninja_1f977.png) |
| 拳面 · 举拳收势 | [oncoming-fist_1f44a.png](Emoji/oncoming-fist_1f44a.png) | [Apple 样式原图](https://em-content.zobj.net/source/apple/391/oncoming-fist_1f44a.png) |
| 掌心拳 · 升龙预备 | [raised-fist_270a.png](Emoji/raised-fist_270a.png) | [Apple 样式原图](https://em-content.zobj.net/source/apple/391/raised-fist_270a.png) |
| 伸指 · 神秘之矢 | [backhand-index-pointing-right_1f449.png](Emoji/backhand-index-pointing-right_1f449.png) | [Apple 样式原图](https://em-content.zobj.net/source/apple/391/backhand-index-pointing-right_1f449.png) |

这些表情原图和部分姿势里用到的手势仍是第三方图像。当前用于个人本地试摆，未核实对外发布许可。未修改 Unity 资源或项目运行时代码。

## 生成记录

使用内置 image_gen 工具。四张源图均请求真实透明背景。其余 PNG 由 [静态渲染脚本](render.cjs) 依照分件和握点摆放。下列提示词对应四张生成源图。

### [Ninja.png](Ninja.png)

输入图为 [Emoji/ninja_1f977.png](Emoji/ninja_1f977.png)。

```text
Use case: precise-object-edit. Input 1 is a standalone ninja emoji image, the edit target. Generate a clean high resolution transparent PNG of this ONE isolated emoji bust. Preserve the recognizable generic emoji's distinctive soft 3D clay rendering, its straight-on emotionless neutral stare, warm yellow oval eye opening with two simple shiny dark brown round eyes with tiny catchlights, black fabric hood and wrap collar, NO arms and NO hands. Keep proportions close to the input, blacker soft charcoal cloth with an almost-black mask, flat horizontal crop across the bottom of the two shoulders. The outline should be about as wide as it is high. The only changes: remove the sword hilt protruding behind the left shoulder entirely, retain the black diagonal shoulder strap. Add a simple horizontal subtly rounded, bevelled, brushed silver blank steel forehead plate fitted to the front of the black hood just ABOVE the eyes, plate is 58 percent of head width by 14 percent of head height, attached with a tiny recessed dark circular rivet near either end. The plate has an empty softly reflective steel center. No symbols or text. Keep the yellow opening short and wide, original small deadpan eyes, NO eyebrows, no whites of the eyes, NO mouth. Camera level, no perspective tilt. No new details, no bandana tails, no colored headband, no extra accessories, no blade, no hands, no scenery or base, no text or border, no drop shadow. Exactly one complete head-and-shoulders icon centered with small transparent padding around all sides, actual alpha transparency.
```

### [Grip.png](Grip.png)

输入图为 [Emoji/oncoming-fist_1f44a.png](Emoji/oncoming-fist_1f44a.png)。

```text
Use case: precise-object-edit. A single separate transparent PNG of a hand pose for a modular emoji. Reference image 1 is the isolated yellow fist whose soft golden-yellow 3D emoji surface and color to match. Change the angle and pose slightly to be a GRIPPING HAND seen from the outside. Like the four fingers curled around a horizontal handle immediately behind the fingers, but the actual handle is entirely hidden. The leftmost little finger is shorter, followed by ring finger, middle and index finger on the right. Four distinct smooth plump short tightly closed fingers side by side with shallow shaded creases between them. The fingers point downward. The thumb tucked behind the fist, almost completely hidden, with just a small hint on the right. Rounded rectangular outer silhouette, gently arched knuckles along the top, a row of rounded finger tips along bottom, width is about 1.35 times the height. The entire palm and thumb stay behind the four curved fingers. No black outline. Flat straight-on camera. No object in the image except a single yellow emoji fist. No finger nails, wrist, sleeves, arm, weapon, handle, bar, holes, objects, scenery, shadow outside the hand, patterns, labels or words. Fill canvas with this one medium-closeup fist, small amount of transparent padding all round. True alpha.
```

### [PalmGrip.png](PalmGrip.png)

输入图为 [Emoji/raised-fist_270a.png](Emoji/raised-fist_270a.png)。

```text
Use case: precise-object-edit. Edit this golden yellow emoji fist into a fist gripping a slim vertical black cylindrical handle, palm side facing viewer. A single isolated small emoji hand as it would look clasped around a vertical sword handle, with the wrist completely absent. The black handle is perfectly straight vertical, centered at x=50%, 17% of the width of the hand, just slightly longer than the hand at each end, cylindrical matte charcoal, no decorations or guard or blade, top and bottom exposed. The golden hand wraps behind the black handle. On the right side is a single curved thick yellow thumb pinching the handle. On the LEFT side FOUR SHORT tightly curled yellow fingertips stacked one above the other pressing against it. An unbroken portion of the black shaft must remain visible VERTICALLY through the narrow gap BETWEEN the thumb and the curled fingers. Clear gripping silhouette, no extended fingers. The human emoji hand is yellow with soft rounded shapes, smooth shades, no nails, no line art. Proportions: make the palm chunky, very compact like a nearly square vertical fist. Straight front view, no tilt. No arm, no wrist, no sleeve, no character, no other items, no text or borders. True transparent background with a modest margin all around, no ground shadow.
```

### [KatanaPair.png](KatanaPair.png)

从文字生成。

```text
Use case: stylized 3D emoji prop rig. Produce a single coherent PNG equipment atlas on a real transparent alpha background. One paired katana and its empty scabbard, shown as TWO SEPARATED parts, parallel and level, fully visible from end to end, no borders or typography. Widescreen landscape. Orthographic side elevation, clean product-like modeling for use at a small emoji scale. Restrained simplicity: charcoal black, dark satin metal and bright silver white.
TOP ROW centered around y=31 percent: a single unsheathed plain Japanese katana. Fills 92 percent canvas width. The handle is on the LEFT side, the BRIGHT SILVER blade points RIGHT. A stout simple black handle with subtle black diamond wrapping that takes up the first 24 percent of its length, black pommel, a short flat round black guard seen edge-on, a tiny dark steel collar. The hilt itself is dead horizontal. Slender silver-white blade, visible bright white steel side face with a thin subtle grey spine and a strong white edge, almost straight with only a faint elegant upward curve at the tapered sharp rightmost point. The steel is bright enough for great legibility when small against blue or black.
BOTTOM ROW centered around y=70 percent: its single separate plain empty black saya, ONLY the matte black scabbard sans handle or sword, opening on LEFT and closed rounded tip on RIGHT. It should be just long enough for the bare blade, about 71 percent of canvas width. Same slight curve and horizontal orientation as blade. Smooth very dark charcoal surface with soft single edge highlight, slightly thicker at opening, modest end cap. Unadorned. No straps, no cord, no fittings except black rim.
Large clear TRANSPARENT GAP between rows. Both items completely isolated and visible. No hands, ninja, background, text, letters, logos, panels, extra weapons, decorations, glow, reflections outside props, horizon, drop shadows or speed lines. True transparent png.
```
