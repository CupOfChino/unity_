# 刀忍 · 小银贴版

按上传的白底表情图制作，保留胸前斜带。四张 PNG 均为 1297 × 1212。用于普通站姿或持刀分件时，优先选用不背刀版，避免手中和肩上同时出现同一把刀。

| 款式 | 透明底 | 白底 |
|---|---|---|
| 不背刀 | [Free.png](Free.png) | [Free-White.png](Free-White.png) |
| 背刀 | [Back.png](Back.png) | [Back-White.png](Back-White.png) |

透明版的半身底边中心约在左上起算 (650, 1015) 像素。两张独立生成，轮廓有少量差异。

## 无背刀版 · 九式

[分层试摆与原片对照](../index.html) · [透明 PNG](PNG/) · [Unity 锚点](PNG/Pivots.json)

![九个姿势总览](Poses.png)

全部用 Free.png 搭配已有手和刀鞘。总览为看清细节按格子分别缩放，单张透明图的半身比例统一。时间是参考视频的取帧位置。

| 左列 | 中列 | 右列 |
|---|---|---|
| [01 压鞘待机](PNG/Idle.png) | [02 持刀架势](PNG/Guard.png) | [03 反手拔刀](PNG/Draw.png) |
| [04 斜举刀](PNG/Lift.png) | [05 回字斩](PNG/Drop.png) | [06 竖刀入鞘](PNG/Close.png) |
| [07 升龙预备](PNG/Fists.png) | [08 神秘之矢](PNG/Point.png) | [09 举拳收势](PNG/Win.png) |

## 内置 image_gen 编辑提示词

### Back-White.png

输入为上传的忍者原图。

```text
Use case: precise-object-edit. This is a strictly local one-sticker edit to the attached tiny ninja emoji image, not a redesign. Preserve the original bitmap appearance. Copy the whole input as-is, add JUST ONE small horizontal brushed silver forehead decal to the black fabric centered directly above the eyes. It should look like a very shallow light silver-gray metallic sticker, gently rounded corners, a muted glint and one tiny dark pin near each end, blank otherwise. Its width is about 58 percent of the black head's width, its height is about one third of that sticker width. In the input 183x171 image the exact target is the rectangle from x=74 to 109, y=48 to 60; nothing else may change. Leave a narrow black gap above the yellow eye slit. No wraparound strap, no symbol, no lettering. Keep precisely the original small glossy deadpan black eyes and highlights, warm yellow eye slit with curved lower edge, slightly asymmetric hood silhouette and seams, smooth charcoal mask, sword hilt pointing diagonally up on image LEFT behind the shoulder, angled woven dark strap across the chest, torso, flat straight bottom and original generous white margins. Same centered icon size, same distance, same white opaque background, same low-detail simple emoji rendering, no shadow, no border, no characters outside the target. No zoom or crop.
```

### Free-White.png

输入为Back-White.png。

```text
Use case: precise-object-edit. Input 1 is the actual previously edited white-background ninja emoji image. Do a minimal local object removal on it. Erase ONLY the black sword hilt projecting diagonally up-left behind the ninja's left shoulder on the viewer's left, including the little silver guard and stub underneath the guard. Continue the plain white background there, and repair the very small black hood contour where the hilt meets the neck. Leave the thick dark grey cloth diagonal chest strap passing over the shoulder exactly as-is. Absolutely preserve the small brushed silver forehead sticker with two pins in its exact position and size, the same head outline and seams, same original gentle shiny dark eyes, same yellow slit, plain black hood and mask, shoulders, strap, robe folds, straight horizontal bottom edge, soft slightly blurry original emoji image quality. Preserve EXACT same size and layout on the white canvas with same white margins. No zoom, no crop, no enhancement or sharpening, no text, no other changes. No weapons visible anywhere.
```

### Free.png

输入为Free-White.png。

```text
Precise background removal only. Input 1 is a finished masked ninja emoji with a small silver forehead sticker pinned at its two ends, wearing a dark fabric strap across its chest. Remove ONLY the contiguous white background surrounding the character, including the area beneath its flat horizontal bottom. Export with real alpha transparency on the entire area outside the bust. Do not change a single feature of the ninja. Preserve the exact original size, position and empty margins on the canvas, the soft edges, original understated low-detail finish, asymmetric seams, little dark round eyes with bright glints, warm yellow patch and small brushed silver forehead sticker, thick woven gray chest strap and black robe. Keep its shoulders level with that same straight, flat bottom. No visible sword, no weapon, no retouch, no added details, no shadow, no zoom, no illustrated checkerboard.
```

### Back.png

输入为Back-White.png。

```text
Precise background removal only. Input 1 is the completed masked ninja emoji with a diagonally upward pointing sword hilt on the VIEWER'S LEFT, a small silver forehead sticker pinned at its two ends, and a dark fabric strap across its chest. Remove ONLY the contiguous white background surrounding the character, including the white gap between the sword handle and the head and everything beneath the flat horizontal bottom. Export with true alpha transparency all around the bust and sword hilt. Absolutely keep the full original black sword handle, silver guard, and all the existing features. Preserve exact original framing, size, position and generous empty margins on the canvas, soft edges, low-detail finish, asymmetric seams, small round dark eyes with bright glints, warm yellow patch and small brushed silver forehead sticker, thick woven gray shoulder strap and black robe. Keep the shoulders level with the same straight flat bottom. No retouch, no added details, no shadow, no zoom, no illustrated checkerboard.
```
