# 终章主城任务栏

## 依据和实施

[原客户端](../../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIMainView.cs#L590)在本章没有待领或活动任务时切到状态 3，清空任务数据和章节标题。OnClickTaskBtn 只消费 TaskMeta，非循环状态的 OnClickChapterBtn 仍可打开章节页。沿用已批准的末章不循环规则。制作依据见 [原始 n4](caption.json) 和[章节组件](../../home-ui/COMPONENTS.md#mainchapterbutton)。

- development 的 UIHome.Bind 用 VM 接受操作，固定局部显示引用由私有序列化字段持有。目标 Oathx UIWidget.Ref 按 Metadata 顺序建立绑定，SyncText.Sync 写 Text，SyncClick.Sync 和 UnSync 配对。已有 vm.TaskClick 和 vm.ChapterClick 独立绑定，保留其顺序与释放路径。HomeSystem.RefreshOpening 和 RefreshVillage 都会调用 UIHome.InvalidateOpening。复用原有 finished 判定和 GameObject.SetActive，不增加事件、任务状态、额外 VM 或运行时查找。全领后正文按键不派发业务事件。
- 参考产品 MiniwowChapterTaskSetup.Home 和 Caption，通过 PrefabUtility 编辑 UIHome.prefab，复用 TaskProgress 字体。原控件偏移 (58,12)，n4 左上 (104,11)，乘 1.5 后相对 TaskClick 为 (243,-34.5)，174×58.5，字号 42。白色普通字，左上对齐，无射线。制作时核语言表 1039028680 与 Main 包原文一致，静态 Text 与现有固定标签一致，未增加运行时切换语言功能。
- 原章节图标从 (14,0) 开始，86×86。以 TaskClick 左下为原点，现有章节牌从 (16.5,-1.5) 到 (154.5,39)。UGUI GraphicRaycaster.Raycast 将 raycastPadding 传给 RectangleContainsScreenPoint，GraphicEditor.DrawRect 对左下加 xy、右上减 zw。设置 (4.5,1.5,4.5,-90) 后章节命中从 (21,0) 到 (150,129)。正文中心 x=298.5 保持原操作，章牌中心和图标中心均进入独立章节按钮。
- 原生控件验证由 ChapterTerminalAuthor.Install 保存后回读，检查字体、坐标、绑定、射线和预制依赖集合。源码漂移沿用本批检查结果，没有刷新基线。未增加字体、素材、资源路径或跨包引用。

## 单一操作者复现

在 miniwow 根目录执行。产品已合入 UIHome 时无需再次应用补丁。仅在 Stop 且确认项目、编译完成后制作预制体，不在运行中加载制作脚本。

本次已将补丁合入产品并保存原生预制。UnityCLI 的 call 仅支持 Play，制作时使用一次性编辑器脚本 ChapterTerminalRun.cs。在产品目录执行 build.ps1 复查原件并编译外部 DLL。确认 Library/GameCLI/Joint5357 下无同名请求和输出，创建空白 author.request，临时复制 ChapterTerminalRun.cs 到 client/Assets/Editor，执行 UnityCLI asset refresh。编辑器完成编译后脚本在空闲帧执行 Install 和 Verify。核对 author.txt 后移除本次临时脚本及 Unity 创建的 meta，再刷新并检查编译。本次依赖集合前后相同，共 111 项。历史记录不得覆盖。
