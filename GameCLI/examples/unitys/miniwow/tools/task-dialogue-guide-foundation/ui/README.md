# 章节任务页制作

从产品目录执行 python tools/task-dialogue-guide-foundation/ui/decode.py。读取原 Task、Common 的 FGUI 组件、关系、控制器和图集坐标。layout.json 保留原始字段、素材路径和哈希，JumpBtn 使用 CommonButton 的覆盖图标。配置表静态文字由正式 CommonTextConfig 和 LanguageConfig 导出结果解析。

唯一 Editor 操作者在停止状态依次写入 client/Library/MW076-Chapter.request，内容分别为 dry-run、apply。每次检查 client/Library/MW076-Chapter.json 内容和更新时间。MiniwowChapterTaskSetup.Install 复用 MiniwowMarketSetup 的预览场景、依赖先行、WidgetMetadataPrefabGenerator.Generate 预检后保存流程。原 Task atlas 仅按条目恢复 Pres_bg_5、renwu_bg_1。Common 同名不同内容的 common_title_8 留在 Task/Images，保留既有文件。已有 UIHome 的 taskClick 子节点 TaskChapterPlate 直接绑定 Button 与 chapterClick，保留按 VM 顺序排列的其余元数据。

UIChapterTaskView.OnShow 两列表归顶。Refresh 任务状态排序和任务操作由运行脚本承担。SyncScrollRect.FindDefaultItemGo 要求模板是 viewport 的直接子项且含 IWidget。Label 模板实例的 Title 改名 FutureChapterTitle 避免与页面 Title 同名，模板 Metadata 保留直接对象引用。原章列表 SetVirtual。首轮后 UIChapterTask 在现有 SyncScrollRect 上按原行高和间距维护最多5个可见及缓冲行，GridLayoutGroup 的上、下 padding 代表未渲染行。高 2400 时窗口 760.5，原行距 267，最多可见4行。OnChapterScroll 按实际滚动偏移更新标签和占位，Unref 解除监听。UICommonItem.Init 星数以真实 Star 为准，原 HeroStar.tier=1 对应控制器默认图标，按原间距和缩放绘制。

720×1560 设计值按1.5换算至1080宽。固定头尾，中段两滚动窗口共同吸收高度变化。下表为锚点推算的画布纵向区间，未施加额外安全区，不能替代真实运行点击及动态验收。

|高度|任务|后续章节|返回|
|---|---|---|---|
|1920|430.5–1045.5|1063.5–1584|1719–1863|
|2160|430.5–1165.5|1183.5–1824|1959–2103|
|2340|430.5–1255.5|1273.5–2004|2139–2283|
|2400|430.5–1285.5|1303.5–2064|2199–2343|

## 第一轮后集中修复

- 真实输入按 UIChapterTaskRow.Bind 分配。原 368 宽的奖励条可完整容纳两个 154 宽、相距30的图标，短列表关闭横滚以让事件抵达 Tasks。更长列表由 UIChapterTaskScroll 按按下后首个拖动方向分派，纵向转交外层原 ScrollRect，横向保留给原奖励条。
- 原 UICommonItem.Show(id,num) 经 OnClick 走 ShowCommonBubble 或 ShowHeroBubble，章节页未设 jump、operate。普通奖励以只读模式使用 CommonItemBubble.bg0 496×280，数量读 HomeVillageEntity.Count，提示箭头参考 UIExploreRewardPreview.ShowItem。英雄激活物使用 CommonShowHeroBubble 501×544，读取 TaskRewardDisplay 的三项原最大属性、BlacksmithHero 与 HeroEntity.ReadSkills 的最高星级技能。展示不授予或修改所有权。三类圣印依赖独立玩法，未开放伪预览。已领取反馈弹窗与预览独立，重建 UIChapterTaskReward 后需再运行 MiniwowChapterRewardSetup 同步其嵌套 Metadata。
- 本目录记录实现与几何依据。实际点击、复开、滚动与显示效果以对应轮次的测试证据为准。
