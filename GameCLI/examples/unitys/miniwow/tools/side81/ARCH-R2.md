# MW-081 本批 R2 独立代码、架构与资源验收

**本项通过。** 未发现新增阻断缺陷。本项签署通用支线及藏品、金币商店、装备三条接入的代码、架构和资源管理。视觉闪烁与首帧、操作效果以独立审片为准，不签整单和未接生产者。审查人 arch81 未参与实现，只读源码和本地证据，未操作 Unity、数据库或存档。

## 候选与复核

2026-12-30 北京时间 21:59:34 开始。沿用同一会话已读两级约定、开发技能、运行规范与源码研究，漂移 stale 未刷新。freeze.py R2 核过 81 项和候选 bcb0fa7a103d898ab8158026afc85832b6fc1eabd3d0be9b1f220e5725a077f2。逐键对比 R1.json，仅 UIHero.cs、UIHomeSideTask.cs 不同。R1 证据索引见 rounds/R1。下列证据目录相对 client/Library/GameCLI/Side81，脚本行相对 client/Assets/Scripts/Systems。

- 新 code.json 的 555 份手写源码检查通过，候选 22 份运行脚本哈希逐项相符。三个 review 与 R1 一致，UIHero:944 可选技能空值不展示，HomeSystem 与 UIHome 两项 OX017 是既有编辑及开发版分支。architecture.json 原始 10 项条件编译，symbols.json 的默认、Editor、Development、Offline、Editor+Offline 五组均 709 文件、22 系统、零问题。工具未验证运行行为和动态依赖。
- [R1 逐项定位](ARCH-R1.md)继续适用。TaskSystem 的注册与停用、延迟投递、日界检查，TaskCollectionEntity 的配置和活动隔离、任务顺序、主线排除，应用真实观察和领取的 HomeVillageEntity、MiniwowStore.Ledger、TaskEntity，以及引导缺行退出、播放器取消均未变。三个离散成交来源在提交前匹配，事务提交后才更新镜像和通知，支线点击不推进章节。故障四日志 44 个 PASS 沿用 R1。R2 变化只涉及投影和缓存，无新业务订阅、扫描整表、库存快照或存储路径。未另测 GC 分配、跨日和热重载。

## 两处变化

1. Hero/UI/UIHero.cs:1213–1259、1363–1380 用当前装备和等级的同一行 NeedItems，在非强化页且有下一级时逐项预热配置 FullIconPath，显示时同址绑定。未新增持有表、业务常驻标志或异步回调。目标 com.oathx.widget/Runtime/ResourceManager/UIResourceManager.cs:162–259、299–332 的无回调 PreloadAsync 归缓存，规范化地址后合并并发，已预热命中不加引用，失败清 pending 可重试，清缓存时失效旧回调。展示由 ImageBinding 独立取得和释放。与 development 维护源均 1.12.0，现有差异为本产品 ToLowerInvariant 对维护源 ToLower、维护源有额外 Editor 引用日志。预热计数规则相同，本批没有包改动。
2. Home/UI/UIHomeSideTask.cs:46–74 按身份、进度、状态更新数量文本，进行中覆盖 #FFF5E4，完成时恢复预制颜色。UIHome.prefab:19591、19637、19653 确认为 SideTaskCount，底色 #4FEC18，RichText 开启。沿用 SyncText 和原生四字段 Metadata，不改 VM 字段、数量来源或目标。原预制和绑定生成证据可复用。

## 构建和现场

- 本批资源、预制和配置哈希未变，重算 bundle-check-a8051a30fcd64255bed2f5f0f574e6ad 的 109 包 direct、indirect、文件长度、闭包与 cycle，326009771 字节，无环，五个公共根无业务依赖。两张实际材料图 material_76101_iuvt1geiv2x、material_76110_iuvt1geiv2o 均属原 miniwow_ui_common。未重建 Player。
- 重跑 live.inspect，全部 87 份 owners 快照通过，独立缓存预热 16956 次。215543 起新增 28 份，程序集 24059001-4ed8-46cb-854d-e512f0ab9990，独立预热 5328 次。215631-cb536b34 的 owners-before 未见这两份材料，owners-hero 各 count=2、preload=true，owners-end 各 1，后续 215655、215704、215732 均保持 1。八份新增 owners-end 均过 closed 校验，未残留受检业务模板、请求、播放器和效果。215543 至 215844 十段 unity.jsonl 未见 Exception 或 Unable to load UI resource。异步预热只提前发起请求，不保证任意载入速度下首帧已完成。本项不据采样推断逐帧视觉或原生显存。

结束 22:01:07，用时约 93 秒。D 盘剩余 96.96 GiB，回收 0，正在验收的原始证据保留。
