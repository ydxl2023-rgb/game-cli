# MW-052 · 第 41～113 章

[离线筛选](index.html) · [核验数据](validation.json) · [轮次](ROUNDS.md) · [独立复核](REVIEW.md) · [待办](BLOCKERS.md) · [末章交接](HANDOFF.md)

**最终状态为 done。** 用户批准人工前置后，第 3 轮完成尾段独立实测及签收。[最终回读](raw/R3-after-52.json) · [阶段末章提示风险](BLOCKERS.md)

## 正式配置

基于 6ddb9005e。读取 research/config-study/tables/tbchaptertask.json 的 TaskId 数组。第 41 章首项 63826 要求通过 106012，第 113 章顺序为 64216、64217、64261、64262、64220。最后一项要求激活后实际采集结算 5 次。用数据库原序、能力表、源簿、正式产物四方复核。329 个旧位置加 418 个新位置，主线共 747 个可达位置。第 114 章 7 项只保留定义，原始归属共 754 项。

[connect.py](connect.py) 复用 prepare_regions.apply_plan，UnityCLI 按数字 ID 对 config/propTask.xlsx 的 TaskChapter.NextChapterID 依次预览、写入。原有章节数组和 Task 单项已齐。全簿逐单元格对照仅 40～112 共 73 个后继变化。tools/task-config/chapter-release.json 记录阶段末章 113、5 项。两个导表校验入口各增加这一组允许值。未新增运行时代码、任务分支、资源或存档字段。

官方 tools/town/export-scene-config.ps1 通过 e2cs 导出并安装，见 [第三次日志](raw/export3.log)。语言簿自动重存，九列值均未变化。原有 63501 环形山脉文案及 62202 引导覆盖保留。Task、TaskGuide、TaskUnlock、TaskChapter、Language 五份安装产物与导表输出逐字节相同。唯一内容变化的运行配置为 TaskChapterConfig.bytes，SHA256 dea4f153a20595f0a2d15b2a251226181ef2ff3a735e9cb66dc1b454695e64b9。导表全库历史悬空 10003、10008、10014、10020 和 1028007 均不在本批可达链。

## 依据和差异

- development 源码索引仍为 [stale](raw/drift.txt)。未刷新基线。商店、通用组件、Editor、包及 JS 生成物变化未改变本批装配契约。复核 development 与目标 GamePlugin.ReadConfigFiles、TryGetExcelFields。Editor 从 cfgBundle 取 TextAsset，包路径用 XRes.LoadBundleAsync(string, Action<AssetBundle>)，按 IConfigData.GetName/GetData 绑定 Excel 静态字段。目标拒绝缺表或重复数据。未更换加载、卸载或装配方式。
- 原 HotUpdate/Zombie/TaskProxy.UpdateTask、OnChapterInfoUpdateNotice 处理任务与章节通知。UIMainView.OnClickTaskBtn、UIChapterTaskView.OnClickReceiveBtn 经 TaskReceiveRequest 领取。项目离线使用 TaskSystem.InstallTasks 恢复、TaskCollectionEntity.AdvanceCompletedChapter 全领过章、TaskEntity.Claim 与村庄收据核奖。后继为零即停。领取失败不消耗待领状态，重登先检查旧收据。
- GuideManager.StartGuide 与 FinishCurrentGuideGroup 对应 TaskGuideRunner 和 TaskGuideTarget。UIBattleStage.Bind 按区域 BossIDs 找动态索引，Unref 解除旧绑定。63826 引导 1004209 经探索、等待、106001 入口至 List/11，对应 106012。沿用 MW-076 已记的 14 处选区成功直接转场。无本批新增对话。导航操作与战斗提交分开。
- [八类消费者](consumers.csv) 逐类列原始客户端方法、当前观察和持久化。历史累计读取实际胜场、等级及选择记录。打造用激活时基线，领地在交付到账按任务记点。原始资料不含服务端实现。历史辅助范围详见 [MW-056](../mainline-chapters-27-40/DELIVERY.md)，包括旧授权的 37 个非目标固定关前置标记及塔层待战游标。沿用这些历史档只证明标明的交易。前两轮没有添加资源、英雄、战果、任务或收据。

## 可复核结果

- python tools/mainline-chapters-41-113/audit.py --check 可只读复验。418/418 一致。空参 53、单参 350、双参 15。每项 70001 × 10000，按本次原序求和 418 万，AutoUse 0。680 个引导节点共 1608 次引用。[后继](boundaries.csv) 包含 73 次接续与 1 个终止。原始 114 个预检输入只有正式任务簿和章节 bytes 改变。
- [生产逻辑](logic.cs) 由 logic.ps1 调用隔离 Mono 运行。原件 client/Library/GameCLI/ChapterLogic/20261218-175025-9768。逐项构造、条件、基线、拒绝、领取、防重，逐章重载及换章，末章无追踪且未发 114。隔离接收器核算的 418 万不计实际到账。
- [复用表](evidence-reuse.csv) 的 10 组样本覆盖 8 类，10 个去重 MP4 和 PTS 原件复核。包含 MW-056 的 8 对领奖，另含 DFIX-R2 106012 和 MW-051 打造。受影响的章节边界与新绑定另看 [本批运行](runs.json)。各输入独立，不拼成连续进度。
- 正式代码及架构检查复用 verify.mjs all architecture 调用项目检查入口，报告除 evidenceDirectory 外与 [历史收尾](../mainline-history-closure/architecture/README.md) 一致。代码通过，保留 26 条历史复核提示。架构仍为 incomplete，9 处 OXA_CONDITIONAL。沿用未变源码的三组条件符号补查。编译完成，Console 错误 0。未改 Shader、材质及预制，沿用对应资源审计和实际呈现证据。

## 前两轮 Unity 实测

[原始证据索引](runs.json) 前两轮含预检共 4 次隔离输入和 8 段封片。历史辅助档按段使用，未再提交已结算战斗。用户存档的每次双镜像及恢复结果各自记录。

|输入|实测|结果|
|---|---|---|
|MW056-R3B 00057|63825 未领，真实领取后重启|40 章 3/4 保持，金币 1108466→1118466，收据 325→326，41 章六项一次派发，追踪 63826|
|DFIX-R2 00010|已领取旧档，106011 已胜|41 章 0/6、63826 未完成。四档高度、模拟安全区、滚动、重开和 Stop/Play。R2 补实点返回，选择 106012 后取消，零扣奖|
|DFIX-R2 00013|106012 已胜|历史观察使 63826 待领，金币 1118466→1128466，收据 326→327，重启追踪 64263，原任务移至末行已领|

两次领奖各发生在独立副本。防重依据为收据、重开后已领状态、重启余额和生产逻辑重复请求拒绝，未对已提交交易再次发出玩家请求。资产及 Shader 复用 [地区 6 记录](../fixed-battle-expansion/area06-106009-106016/EVIDENCE.md)。未发现缺失的基础机制。截至 R2 后段待验，当时为 in_progress。

## R3 尾段补验 · 人工隔离档

本节为 R2 之后用户明确批准的单次例外。两份人工前置均来自 MW056-R3B/00061，未向个人档写入测试进度。人工历史占位不证明之前的战斗、成长或收益。两段分别启动、恢复并核对双镜像，不能视为同档连续通关。详见 [第三轮脚本](tail.py)、[输入清单](R3.json) 和 [原始运行输出](raw/R3-run.txt)。

- 112 档把 64215 设为待领，不改 120050 首通记录。正式登录后实点领取，金币 1118466→1128466，任务收据 738→739，唯一增量 64215。切入 113，五个任务按原序派发，114 显示锁定。Stop/Play 后仍跟踪 64216。原片 16.230 秒领取、16.603 秒奖励遮罩消退、43.3 秒重开章节。两次首载的竞技场日结 70042 × 800 单独核算。
- 113 档将前四项预置已领，末项 64220 的进度与激活计数均从零开始。只预留 2 张 83028 刷新券。采集以正式领地派工、交付收据、库存增量和确认后的任务状态为依据。

### 第 113 章末项实际操作

首载自动补点，两张预留券均未消耗。主城 113-5 进入领地，真实选点、快速派工、交付和确认。派出与关闭奖励框均不增加任务计数。每笔交付的资源 ID、数量与库存差额一致。

|点 ID|物品 ID|入账|进度|
|---|---|---|---|
|87|70008|3|1/5|
|86|83047|10|2/5|
|82|83051|11|3/5|
|84|70064|2|4/5|
|85|83041|13|5/5|

手领 64220 新增唯一收据，743→744，金币 1118466→1128466。全章五行已领，领取及前往按钮均不可用。完整 Stop/Play 后保留第 113 章，无追踪、无重复到账，64221～64227 未派发。防重由真实领取后的按钮状态、单一收据和重启账目，以及生产逻辑重复调用拒绝共同证明。

两档分别耗时 64.35、496.82 秒。全批含预检共 6 次隔离运行、12 段录像，原始证据按 [runs.json](runs.json) 定位。最终完整命名空间摘要 2148bac48b1b949cb9e4a6067215738a025169663ee3777b3a961f5fec3a629e，类型化存档摘要 165f1dec23c18c1e508ee310f5a9acc6eabd1371ca70c1b905a5b8a40229709b，与原件一致。
