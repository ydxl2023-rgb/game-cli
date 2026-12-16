# 主线第 15～26 章集成依据

## 装配和章界

- 根目录执行 python skills/oathx/references/development/index_sources.py 返回 stale，559 文件。变化涉及 development 编辑器、包、业务文件、TMP 示例及生成数据。未刷新共享基线。实核 development/client/Assets/Scripts/GamePlugin.cs 的 ReadConfigFiles 从资源名解析类型，反序列化 IConfigData，通过 GetName、GetData 和 TryGetExcelFields 将结果装入 Excel 的 public static readonly 字段。Miniwow 同名实现检查缺失、重复及类型，继续使用既有卸载清理。tools/e2cs/ExcelInfo.cs 的 TryParseRowDataInfos 从第 4 行读取，按 alias 取第 2 列或第 1 列。未新增配置装配器。
- 原 HotUpdate/Zombie 下 TaskProxy 在协议成功后更新 ChapterTasks 和 FinishedChapterTasks，JumpType 交 GuideManager.StartGuide。UIChapterTaskView 以 OrderTasks 排列当前页，UIMainView 沿 TaskId 数组优先待领。ConversationManager、UIConversationView 与 UIGuideFingerView 的完成、点击和取消路径见 [原件与经济](ECONOMY.md)。本地 TaskCollectionEntity.RestoreSnapshot 保留状态、已保存进度与基线，只补缺失实例。AdvanceCompletedChapter 要求全部 Claimed 和非零 NextChapterID，TaskSystem 在登录及领奖后调用。GetTrackedTask 优先待领，因此 61702 可先于 61701 出现在 HUD。章节内配置顺序不变。
- [源表操作](chapters.py) 按整本快照核对 UnityCLI Excel 的 dry-run 与写回。新接 15→16 至 25→26 共 11 条边，26→0，27 及后继未连接。原任务定义已存在。唯一批准的导航调整为 62202 复用 1031001，原 1026001 链仍保留。首轮导表发现历史检查器固定第 15 章为止点，已更新目标章和原字段校验。并行源表读写冲突后的处理见 [副本记录](DUNGEON.md)。最终 tools/town/export-scene-config.ps1 全量 e2cs、表达式及模块验证见本机 client/Library/GameCLI/MW055/export5.log。
- [逐位矩阵](matrix/tasks.csv) 对照 88 行，含 83 项新接。另见 [引导](matrix/guides.csv)、[奖励](matrix/rewards.csv)、[场景及战斗](dungeon-assets.json)。每个实跑 CSV 只统计自己源档后的净新增，不能将专项分支相加。原件与参考视频使用用户给出的本地快照。原片 quick 扫描末尾 542.934 秒取帧失败，定向复核 240～246 秒地图和 304～310 秒战后回城。没有后期各章同状态视频的完整覆盖。
- Unity 使用产品 client，原生 Editor 制作入口对功能解锁页使用 LoadPrefabContents、SerializedObject、SaveAsPrefabAsset，在 finally 卸载。两处运行时改动分别是 HomeVillageEntity.SearchDeadline 的入口显示和 ExploreEntity.SearchEvents 的支付前复核。手动搜索读取 1029 对应 62101 收据，自然发现的 60432 和自动刷新时钟未修改。未修改战斗概率、经济或存档结构。

## 复核入口

从产品目录运行。源表与导表命令仅用于重建，正式运行前须核对没有其他写入者。重建素材和搜索表见副本记录。

```pwsh
python -X utf8 tools/mainline-chapters-15-26/chapters.py
$env:DOTNET_ROLL_FORWARD='Major'
pwsh.exe -File tools/town/export-scene-config.ps1
python -X utf8 tools/mainline-chapters-15-26/build_matrix.py
python -X utf8 tools/mainline-chapters-15-26/mine_config.py --verify
python -X utf8 tools/mainline-chapters-15-26/verify_dungeons.py
node tools/mainline-chapters-15-26/verify.mjs architecture Task Home Explore Battle
```
