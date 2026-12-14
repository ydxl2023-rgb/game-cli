# MW-017 主线功能解锁通知原生制作

此页记录 UI 制作依据与检查边界。玩家第一次领取指定任务时才通知，因此历史已领任务不重新播放。是否成功推送、遮挡顺序、点击关闭、重启和真实画面，以主交付中相同候选的实跑结果为准。

## 来源与职责

- 反编译目录为 research/code-study/managed/decompiled/HotUpdate/Zombie。PlayerProxy.OnFeatureUnlockNotice 按原 ShowPopup 筛选通知数组后一次 ShowViewAwait；关闭后只取首个正 UnlockGuideID。本次 6 项全部为 0。UIFeatureUnlockView.OnInitialize 把 BlurBG 点击绑定到 CloseView，OnShow 在 iconList 依次添加原图和语言名称。UIView.Initialize 取 in 轨道，OnShow 起播。已批准的本地通知源是实际新领取结果，生产代码归 Home 所有者，不模拟网络通知。
- [配置输入](features.json) 来自 tbfeatureunlock。60217 → 1030 招募，60329 → 1005 铁匠铺，60432 → 1014 材料副本，60756 → 1028 探索等级，60972 将 1006 炼金商店和 1008 裁缝店合在一个窗口。原任务文案称首饰店，弹窗沿用功能表原名。
- [制作输入](ui.json) 保存 Main/FeatureUnlockPage、Main/FunctionLabel_2、Common/BlurBlackBG 的原始组件和轨道，以及 13 张图的原路径、裁剪、边距与 SHA256。使用已有 decode_ui、opening.audit_original_ui.package 和提取目录的图集元数据。重新解码与 client/Library/GameCLI/MW054 下 FeatureUnlockPage.json、item.json、BlurBlackBG.json 逐值一致。
- [Editor 工具](../../../client/Assets/Editor/MiniwowFeatureUnlockSetup.cs) 沿用 MiniwowChapterRewardSetup 的原生 PrefabUtility 隔离内容、完整背景和 ViewportSafeArea。清空原奖励内容，在新路径保存功能页，旧预制不修改。背景由 GrowthPopupBackdrop.Capture 获得真实上一渲染帧和 80% 黑色遮罩，沿用现有静态背景机制，不自行添加模糊滤镜。FeatureCloseClick 复用全屏遮罩按钮。WidgetMetadataPrefabGenerator.Generate 依次预演和保存 VMFeatureUnlock.featureCloseClick。UIFeatureUnlock 负责实际功能名称、图标赋值及播放时机，关闭和停用释放截图。
- 原稿 720×1560，按宽 1.5 倍居中，列表 702×363，标签 172×185，栏间隔 38。当前批次每次仅一组 1～2 项，因此限定两个原生槽，一项居中，两项在中心两侧各 157.5 个画布单位。六个原图标均按顶部原偏移在 Unity 内恢复透明边，原画框均为 86×92。三张九宫图按原边距设置，左侧横线水平镜像。成功解锁和点击任意位置关闭取解码原文，保存在 Text。原标题及功能名用 HanYiJingKai，未指定字体处沿用工程默认方正兰亭。
- 动画以 MiniwowBattleMapSetup.Ease 已有 5、25、26 曲线采样到每秒 120 帧的原生 AnimationClip。转场包括 8 条透明度与 8 条缩放曲线，底板在 1/12 秒开始显现，标题图 1/6 秒由零切到 1.5 倍后收回，横线和文字 1/4 秒开始，图标列表 1/3 秒开始，底部文字 1/2 秒开始，约 2/3 秒结束。首帧相同的重复隐藏记录合并，标题起始缩放保持阶跃。未把曲线采样等同于设备实际帧率。

## 重建和检查

在产品根目录使用 PowerShell 7。先执行 python -X utf8 tools/mainline-chapters-01-10/unlock/prepare_ui.py 重新解码；确认正式 HomeFeatureConfig 导出、UIFeatureUnlock 和 VMFeatureUnlock 编译成功。唯一 Editor 操作者在停止状态执行同命令加 --apply。该模式先核对制作输入与当前原件，再执行 dry-run 和原生写入。输出位于 client/Library/GameCLI/MW054/feature-ui-年月日-时分秒 下的 dry.json 和 apply.json。预期 13 张图、20 条 Unity 曲线、一个点击绑定。GUI、遮罩、原生射线、动画和恢复需独立验收，工具返回成功仅说明制作完成。

## 本次原生结果

client/Library/GameCLI/MW054/feature-ui-20261214-180615 下 dry.json、apply.json 均成功，GUID 为 b9c60ccb2b0470240b0345b9eb67fb6a。Metadata 预演及正式结果各一个字段、一个目标、零问题。Unity 将四个二维缩放轨道各补一个常量 Z 轴，回读 FeatureUnlockIn.anim 确认 4 组 XYZ 缩放加 8 条透明度共 20 条曲线，长度 0.6666667 秒。开发侧只读比对 13 个原图与正式文件，按原偏移核对尺寸、透明边和非透明像素 RGBA 通过。首次编译路径反斜杠错误见 console7.json，修正后 console8.json 零错误，代码和架构见 code8.json、architecture8.json。此处未签收运行与动态。
