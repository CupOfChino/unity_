# 刀忍 · 美术分镜与生成记录

[回设计稿](README.md) · [看玩家原片截图](index.html#start)

这两张是为 ProjectDuel 画的原创静态构图稿。生成方式为内置 image_gen 的 imagegen 工具。A 由文字生成，B 用 A 作造型参考。两张图均为 1536 × 1024，保留工具的原始输出。读图顺序为从左向右，先上后下。

## A　表情不变，手要有戏

![六个动作姿势](Poses.png)

| 位置 | 观众要看懂的动作 | 制作检查 |
|---|---|---|
| 上左 | 待机，鞘横在胸前 | 墨池中心是脚点，金手套不要和眼睛粘成一团 |
| 上中 | 预备拔刀，双手接近 | 刀从鞘里露一线，普通起手的反光要弱于精准提示 |
| 上右 | 横向拔刀，手臂打开 | 验证刀尖可及距离，尾光越过刀尖的部分没有伤害 |
| 下左 | 上挑，墨点留在起点 | 刀尖带出重心，敌人从弧内侧起飞 |
| 下中 | 合鞘，鞘口亮星 | 看星光位置。正式稿统一握柄、鞘口和刀镡的朝向 |
| 下右 | 玩球，眼神毫无变化 | 早期草图用橙球，演出版统一为蓝色，球线接在指尖 |

## B　一个起手，两种去向

![从追空到双侧夹击](Air.png)

| 上左 | 上中 | 上右 |
|---|---|---|
| 长 K。上挑命中，出发点还在左下 | 空 J。两人一起升，空隙中能看见地面 | 空 L。刀忍先落，影子留在原高度 |
| **下左** | **下中** | **下右** |
| J + L。旧分镜画金线，现用七道直落的蓝矢 | 地 L。过身刚结束，还要回头才接下一刀 | K + L。实操先穿身再落矢，夹击后延迟按 J |

**正式绘制前**　固定左右手的任务、刀身长度和收刀轴线。B 的第五格只看穿身前后的相对位置，补一张回头帧再接第六格。整幅的留白和形变服务于读图，出招距离与受击高度另看 [设计稿](README.md) 的判定假设。不要把格子直接切成运行时贴图。

## 原始提示词

### A · Poses.png

```text
Use case: stylized-concept. A static, highly readable 2D side-view fighting game production storyboard. Wide 3:2 canvas with SIX equal rectangular panels, THREE columns by TWO rows, read left to right. Thin muted copper rules on a deep indigo charcoal field. No lettering, no labels, no symbols like numbers, no HUD, no arrow diagrams, no logo, no watermark. Graphic flat hand inked cel shading like beautifully crafted 2D fighting sprites, confident variable black line weight and sharp angular shapes, clear silhouettes. Each panel shows a complete scene with room around the weapon. Level side camera. A small amount of warm burnt umber light, subtle warm floor baseline.
Original comedic sword ninja: a round oversized charcoal wrapped hood, a tiny gold lozenge pin on one side of a plain narrow teal headband with two short teal ties streaming left, narrow golden-yellow skin opening with two deadpan black oval eyes and a black mask. Only the bust emerges directly from a FLAT oval pool of black ink, even when airborne. Design is a living ink puppet with NO lower half, NO legs, no feet, no human lower body. Two oversized warm yellow mitten fists, one fist grips a straight dark scabbard with a gold mouth, the other a SINGLE slim gently curved silver katana with a cyan cutting edge and tiny gold guard. No extra blades. Make the stoic silly face and hand choreography easy to read. Bright ice-blue sword trails are accents, never hide the body. No recognizable existing characters.
Sheet A, solo pose board. Exactly one ninja in each panel, large, no other characters, no scenery. Each is a distinctly different action silhouette.
Top left: relaxed neutral stance facing right, one fist holding the long fully sheathed sword horizontally across chest. Top middle: winding up low, leaning hard forward, both fists near the hilt as the blade is drawn two inches with a pinpoint star in the gap. Top right: an explosive long horizontal quickdraw rightwards with stretched sword arm and a crisp thin white-blue crescent sweep following the blade, the other hand pulls the black scabbard back.
Bottom left: upward launcher, at the top of the stroke the sword points diagonally up-right tracing a single dramatic rising arc, the ink base splashing. Bottom middle: very close, controlled resheathing, fists meeting, tiny isolated four-point glint at the brass mouth of the scabbard, a thin sliver of silver steel still visible. Bottom right: dry comic relief pose, sword sheathed in one hand, other yellow fist nonchalantly spinning an unmistakable small bright orange YO-YO on a long visible string, with a circular motion loop. Keep the same serious eyes.
```

### B · Air.png　输入图为 Poses.png

```text
Use case: illustration-story. Make a second static production sheet, an ORIGINAL SIX KEYFRAME COMBAT STORYBOARD, horizontal canvas 3:2. Input image 1 only defines the original hero appearance, ink rendering and framing rules. Keep identical thin copper gutters and 3 columns by 2 rows of equal panels, but zoom the camera far out so that EACH panel now contains a COMPLETE TWO-FIGHTER ARCADE SIDE VIEW including clear negative space. Actual drawn figures about a quarter of panel height, consistent scale. Side camera, fixed flat floor near bottom in all panels. Dark muted layered bronze-panelled training hall, warm floor and a few dim columns for height; clear bold cel shaded silhouettes. No text, no numerals, no letters, no arrows, no extra windows.
Each panel contains the small black ink bust ninja from the input, with the gold mitten fists, teal headband, two black oval eyes, katana and scabbard. Absolutely NO legs on the ninja. The second actor is a simple humanoid red wooden sparring mannequin, round red head, unmarked beige circular target on chest, articulated red block limbs. No blood or injury. The choreography runs left to right.
1 top left: black ninja left low at ground level swings a bright rising cyan blade, red training dummy right lifted clear of the floor, limbs flung upward.
2 top middle: both actors are airborne together VERY HIGH in the top half, strong gap below them and floor. Ninja on left hitting with circular overhead crescent, dummy on right.
3 top right: ninja has teleported DOWN to the FLOOR on left. A single faint turquoise ghost outline above the ninja, vertical streaks trailing to ground, red dummy still HIGH IN AIR to the right.
4 bottom left: grounded ninja on left flicks a tiny gold dart towards the red dummy, a thin GOLD diagonal ray ends in a four-pointed sparkling pin exactly on the chest of the floating red target high at right.
5 bottom middle: horizontal dash through. Opaque ninja has now passed to the RIGHT of the dummy, thin bright straight cyan light cuts through its torso. Only a translucent cyan shadow copy remains left.
6 bottom right: red dummy floats in center. A solid dark ninja on the RIGHT and a translucent blue ninja silhouette on the LEFT perform a single brilliant X-shaped pincer cut meeting on the dummy. Keep all the silhouettes readable. Each panel must be a distinct wide side-view action composition like a miniature stage with the exact same floor height.
```
