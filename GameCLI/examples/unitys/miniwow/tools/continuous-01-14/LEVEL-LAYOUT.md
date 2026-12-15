# 关卡列表与探索等级界面复核

2026-12-15。原包 `extracted-resources/assets/data/ui/atlas/level/level_fui.bytes` 的 SHA256 为 `5b2bc1aee0248fcc90a3576d53896b22a63029246c4fe02193b79e1674456e03`。复核使用原 Level 包的显示、位置和图标控制器数据，另查 HotUpdate/Zombie 下的两个界面实现。

## 关卡列表

旧录像 `assisted/20261215-070714-02693c75` 第 1 片 93.079 秒，霍尔山关卡名与右侧通关标记、锁重叠。`UIBossListView.OnRenderBoss` 将原名赋给按钮标题，以 State 控制三种状态，以 IsSpecial 单独控制掉落预览。原 BossListCom 标题中心横坐标 285，字号 36，宽度随内容变化。原 n30、n26、n28 起点分别为 381、395、384。

本地保留字号、完整标题、状态图及掉落按钮。用现有汉仪字体按 54 号估算 ExploreArea.BossIDs 对应的已配置名称，最长的 101012 宽约 345 画布单位。对应原坐标右边界约为 400，超出原标记起点。为消除实录遮挡，三张状态图各向右平移 32 个原坐标单位，最靠左的状态从 413 开始，最靠右的边缘在 475，仍在底图右缘 511 以内。此处是本地长标题适配。只更新 Battle/UIBattleStage 的三个子节点，UIBattleEntry 继续引用同一个行预制。

## 探索满级

旧录像 `assisted/20261215-064517-5b5643a2` 第 2 片 163.300 秒和 166.200 秒，升满后仍为双栏底图，徽章和当前概率都停在左侧。`UIExploreUpgradeLevelView.Refresh` 和 `SetUpgradeProbs` 按下一等级是否存在选择 IsMax 和各行 max。CurrentLevel 中心横坐标由 229 变为 360，prob1 左缘由 63 变为 163，宽 160。UpgradeProbItem 的 n5 双栏底图变为 n8 的五种单栏九宫图，分别对应现有 zhaomu_bg_17_0 至 zhaomu_bg_21_0。原 n11 说明无 IsMax 显隐控制，保留原文。下一等级、消耗与按钮继续由已有 VM 显隐。

## 制作与复验

development 源码漂移检查为 stale，未刷新基线。沿用 development 的 ShopVisualRepair 原位加载、保存、卸载预制流程。核对现有包 MetadataSyncFactory 中 SyncText.Sync 写入文字、SyncVisible.Sync 控制节点显隐，保留这些绑定。位置和底图由 UIExploreLevel.Invalidate 同步投影。

使用 MiniwowGrowthBattleSetup 现有 Library/GameCLI/GrowthCapability/battle-ui.request.json 轮询入口。重编成功后分别对 stage-markers 和 explore-max 执行 dryRun、应用、再 dryRun，以同目录 battle-ui.result.json 中的 ok 和末次 alreadyMatched 检查落盘。独立验收应复看已通关、当前和锁定行，以及探索升级前、满级和重进。本文仅记实现依据，运行验收以新录制为准。
