# 06 切割与筛选零件

从项目根目录执行。读取第 04 步设计与第 05 步已登记的透明图。打开原画、生成图和结果图，逐件决定能否交给第 07 步。无需新增骨段或调整位置。

```powershell
$cli = '.codex/skills/spine-anim-kit/scripts/cli.cjs'
$id = 'astral-mage'
node $cli cut --project $id
node $cli compare 06 --project $id
```

## 看图与交接

- `cut/overview.png` 每格左边是原画对应区域，右边是独立切件的深浅底预览。各自缩放，只看归属和质量。橙字优先复核。检查左右、眉眼和替换件、掌底与前指、连续长杆、袖口、发尖、描边和被遮住的关节余量。多块可能同属一件，双眉应保留相对间距。粘连且无法按色块分开时回 05 换件或返修。
- `cut/images/` 为原始像素尺寸的透明 PNG。`cut/parts.json` 是交接清单。按 id 读取 file、来源页、色块编号、像素文件摘要和 box（生成图坐标，含留边）。restore 是横纵方向回到原画的建议倍率，已考虑生成图实际尺寸及小件放大。两轴不一致时先复查形变，定位时按稳定点确认等比尺度。
- `cut/compare.png` 按 checks 的顺序从上到下逐页显示生成图与附件原位叠图。红色为漏切，黄色为改色或额外像素，紫色为重复归属。混选按各自来源页校验。excluded 为未选中的色块像素，faint 为未归属的低透明像素，maxFaintAlpha 是其中的最高透明通道值。放大检查淡色特效、细线、阴影，不能一律当作噪点。
- 交接前应无缺件、未处置色块或意外截断。核对 intact、problems、warnings、modified，逐页要求选中像素 restoredRatio 为 1，missing、changed、extra、duplicate 均为 0。像素还原无法发现语义错配。检查握点、袖口和相邻面，实际运动贴合留给 07–08。

## 仅在异常时修正

工具把排版框映射到实际宽高，以 Alpha > 42 的四邻域识别色块，按框内像素匹配，默认向外保留三像素内相连的半透明边缘。可用 `--threshold 42 --border 3` 调整。换阈值后先用空配置重新扫描，再按新编号修正。异常页返回的 numbers 是自动归属编号图，所有色块及实际框都在 pages[].components 中。

默认使用 current。仅在同一设计下可指定历史目录编号混选。以下展示手动归属、历史选件两种可选写法。按实际清单替换编号。显式归属优先，同一页一个色块只归一件。空数组表示该件缺失。不能把其他页或其他阈值的编号直接沿用。

```powershell
$m = Get-Content "output/spine-anim-kit/$id/cut/parts.json" -Raw | ConvertFrom-Json -AsHashtable
$p = $m.pages[0]
$m.config.select['brows'] = @{ components=@(20,21); sha256=$p.sha256; threshold=$m.config.threshold }
$m.config.select['face'] = @{ source='001' }
$m.config | ConvertTo-Json -Depth 12 | node $cli cut --project $id --input -
node $cli compare 06 --project $id
```

只对确认无用的未分配色块填写 config.discard 数组，条目包含 page、sha256、threshold、components 与 reason。省略 --input 沿用同设计的配置，传入空对象可重置。只按本次清单选件，重切后重新对照。不要手改已登记 PNG。

放大每只独立手和复杂件，再对照原画与持物组合。逐个可见指端追到掌部，确认拇指侧、指根、握拳、腕口和左右手关系，尤其检查卸下装备后露出的部位。分清透视遮挡与结构错误。结构错误回 05 重做相关件，不能靠遮挡或切割分数放行。
