# 长屏安全区独立复核

**背景与遮罩的安全区修复通过。由短屏切换至长屏时排行榜仍留空，整体长屏布局未通过。** 只读冻结交付和已有运行证据，没有启动游戏、编辑产品或补跑。

候选 candidates/Insets.json 的 SHA256 为 B40784D057601B7B0BC3F2DEF6E5941BBA55E2DB0820E205DF14225435715322。交接时复算七项文件全部一致。运行目录 client/Library/GameCLI/Continuous/arena-insets-account/20261216-090309-55544c2d，耗时49.60秒，使用已结算账户副本，source.json 输入原件哈希一致。

## 几何与实点

MiniwowArenaSetup 把页面背景、页头、页脚分别绑定，UIArena.LayoutBackgrounds 将全屏边缘换算至安全区局部锚点并重算弹窗缩放。打开后应用模拟边距，切换时读取实例真实世界四角。13份 bounds-*.json、原图、actions.jsonl 均已核对相应证据。24次实际派发，无不稳定命中。geometry-errors.json 为空，仅覆盖 insets_review.py 所断言的尺寸、背景和遮罩。

|场景|观察与判定|
|---|---|
|plain、reopened|1080×1920，上下均0，重开无遗留模拟边距。|
|initial、rank-2160/2340/2400、returned|宽1080，上96、下64，排名顶部覆盖屏幕顶边，底图下沿0。切回1920后几何与首次模拟一致。|
|stats-1920/2400、buy-long、rewards|战报统计和购买框各两层全屏遮罩，奖励一层，均覆盖顶底。败局统计看到左败右胜。|
|shop、defense|2400高度，头尾背景延伸至屏边，返回按钮可操作。|

## 未通过项

**同一排名页从1920增高后，列表底部未补足可见行。** 对照 rank-2340.png、rank-2400.png 和同名 bounds JSON，Standings 裁剪区扩高，但仍只有排名4～6的三个活动行。列表非末尾。以屏幕左下为原点，每行高183像素。

|高度|裁剪区下沿|第6行下沿|未填充高度|
|---|---:|---:|---:|
|2160|628|595.5|0|
|2340|628|775.5|147.5|
|2400|628|835.5|207.5|

2400 时空带超过一整行，位于第6行与“我的排名”之间。MiniwowArenaSetup.cs:1030 起的 Standings 使用 FancyView，UIArena.LayoutBackgrounds 在高度变化时只重新投影背景并调整弹窗。当前脚本虽采集 rows、masks，却没有比较可见行覆盖。该现象只在本次已打开后变高的路径有证据，不能推断长屏直接首次打开也相同。应在视口变化时复核已有列表的刷新和活动行数，保留滚动位置，检查末尾例外。

## 规范与恢复

- client/Library/GameCLI/ArenaSystem/safe-final-compile.json 已等待，safe-final-errors.json 和运行 final-console.json 的错误数为0，native.json 无错误。safe-final-code.json 仍 failed，保留 ViewportSafeArea OX007、FirstRechargeSystem OX007/OX013、HomeRewardView OX034。UIArena 的 OX010 已消除。safe-final-architecture.json 仍 incomplete，九项 OXA_CONDITIONAL 与 R3 一致。无新增规则错误。
- snapshot-before 与 snapshot-after 的竞技场和物品逐值相同。原档、类型化档、完整原生命名空间及其镜像共六份文件的 SHA256 逐项匹配。restoration.json 的 exactNamespace 和 exactTyped 均 true，规范化哈希与保护时一致，错误为空，无活动备份或录制进程。final-editor.json 停止且未暂停。
- 三段原片及 video-timestamps.tsv 与各自 video-index.json 哈希匹配，索引无错误。分别275、536、239帧，末 PTS 11.44、22.29、9.92秒。模拟纵向边距不能证明其他方向异形屏或真机覆盖。
