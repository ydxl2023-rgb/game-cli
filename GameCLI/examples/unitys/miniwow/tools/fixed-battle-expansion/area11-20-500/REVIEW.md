# D-FIX 地区 11～20 独立复核

## R1 范围与来源

2026-12-18 15:03:51 +08:00 起，10 区统一验收。冻结 [R1.json](R1.json) 的 SHA256 为 `7b3262c352ca954baf41aed2291ad8826b1f6d7f63d78eb08078fb12f385b02b`。独立回读 939 项，首检无变化。以下路径以 miniwow 为根，F 指 `client/Library/GameCLI/Fixed500`，V 指 `F/review`，C 指 `client/Library/GameCLI/Continuous`。验收方只读产品，未操作 Unity，独立脚本、日志、脱敏统计及媒体图集留在 V。只读检查复用第二批审查脚本并改为读取本批目录及原表范围。

- 原表从 `research/config-study/tables` 的 tbbattlearea.Boss 展开到 tbbattle、tbmonstergroup、tbmonster、tbheroskill、tbheroskilleffect、tbskillplay 和 tbmonstersound。原始界面及响应取 `research/code-study/managed/decompiled/HotUpdate/Zombie`。UIBossListView.SelectLatestBattle 依据首通，UIExploreMapView 使用地区预览。PlayerProxy.IsMeetCondition 逐条核 PassedBoss 和 ServerDay，LevelProxy 恢复 passedFixBoss，DungeonProxy 仅在 fixBoss 且胜利时写入。只按已批准的确定性选波及本地结算核对，不推断原服抽取结果。
- 目标 BattleSystem 的 ReportPassed 在战果处理后观察，FightRuntime.OpenRooms 与 UIFight.GetRoom、FindModel 联动，退出卸载临时场景。Editor 隔离探针只读本地战报，借用同一房间、模型、BattleLaneView.Open 和 Tick，以 2 倍速驱动三路原相机。销毁时 BattleLaneView.OnDestroy 调用 Close 并释放目标纹理。该路径不调用正式入口资格、战果提交或发奖，不能证明新增关自然开放和全套战斗 HUD。

## 独立结果

|项目|结论|复核结果与依据|
|---|---|---|
|正式配置|passed|V/static.py、ind.py 及 R1-config.json 对原表、9421c12bc 旧导出、现行 bytes 和导表暂存。804 项顺序一致，新增 500 项前置、三路、波次、名称、推荐、各项奖励和资源路径符合来源。70047×1000、70008×50000、83106～83115 各 10。|
|源表与资源|passed|V/excel.json 核对四簿与 before，旧行数据保留，新增行字段与导出一致。1096 个目标 GUID 唯一，涉及 161 个原包，逐项 SHA256 核对。1000 组、4000 身份、81 模型、95 播放、29 弹道。V/geometry.json 核对 UIFight 映射、骨架二进制、434 动作名和时长、事件列表及装配点。F/fixed-late-sample.json 的 13 房间各两次加载释放，含共享 map_35。原生加载通过不表示全部地图均有自然实战。|
|特效与声音|passed，限资源和装配|V/shader.log 核 72 个效果、225 材质、41 种程序。16 个未引入的原溶解槽均属于仅声明 _MainTex 的 program-1.glsl，未见活动采样器缺失。回读 program 36、163、66，修复的 5 个效果 6 槽指向独立材质。房间反应声 30002 及音量 0.5 有引用，未把静音视频检查算作逐声听验。|
|生产逻辑|passed|独立重新编译执行 V/rerun.ps1，正式 Assembly-CSharp.dll 哈希 `15136d7705579c41d54020d759204a2900b8e99f97962a07651fcd735db6f373`，只读隔离输入 `d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd`。V/deps.py 和 rerun.py 独立从原怪物组推导三波，分别核对两份 JSONL。均 500 胜、1500 路、4500 波，14 技能均出现，实发为空。开发侧 22546 回合 291538 动作，复算 22593 回合 291904 动作。FightResolver.cs 第 118、163～165 行每次新建尝试 ID 派生随机流，分次动作数有差异。另核 111001、120050 三人弱队全败。118026 隔离战报首路首领首轮 8000033 的五次同效果对五人生成 25 个效果记录。|
|主线交接|passed，限依赖|V/deps.log 按 tbchaptertask、tbtask 核 [425 行](MAINLINE-HANDOFF.csv) 顺序、条件参数、目标链、直接前驱、推荐值及日期。359 项追到固定战，242 项历史缺口消除，146 项直接首通中 100 项指本批。63952 先过 110040 且至第 15 日，经 111001～111004 到 111005。第 40 章 NextChapterID 仍为 0。未派发后续章节，未签自然战力、经济及跨玩法。|
|检查与编译|部分通过|F/check.log 的代码检查通过。原架构检查 OXA_CONDITIONAL 仍为 incomplete，F/symbols.json 的无符号、UNITY_EDITOR、DEVELOPMENT_BUILD 三组补充检查均无问题。F/compile-d.json 编译等待结束，console-d.json 错误为零。源码索引 stale，未刷新。|

## 旧关回归和媒体

C/DFIX500-Pre4/20261218-070103-27b912d4 与 C/DFIX500-R1/20261218-070402-394e7b8c 分别以 1920、2400 高度从同一合规隔离检查点运行。按 V/ledger.py、media.py、events.py 检查父链、点击命中、战报、收据与重启。两次各过 107007，均三路胜，仅新增当次收据和该首通，70047 增 2，70008 增 100，回城及完整重启未重复。按不同关卡统计仅 1 关，不能累计为两关或算入 500 关。Pre1～3 中断，Pre1～4 双镜像、原生命名空间、逐值哈希与恢复后编辑器状态均一致。

- R1 片 2 的 4.659～16.1 秒与 boss-*.png 互证。四档高 1920、2160、2340、2400 及模拟安全区均见怒涛海崖、当前第 7 关、奖励和推荐 954041。静图底边不全，原片同段可见完整关闭键及两端高度关闭、重开，2160 和 2340 仅验几何。安全区最后一次为 (0, 0.0266666673, 1, 0.933333337)。
- R1 片 3 的 14.0476 秒出发、23.2935 秒战斗、53.3444 秒结算、58.06 秒返回，片 3 约 23.6～39.9 秒三路未见主城按钮。Pre4 片 1 约 53～70 秒可见三路依次结束，70.1 秒汇总，约 73 秒回城。
- **接受的工具限制**。用户指出隔离预览露出主城按钮，独立核 V/DFIX500-R1-4/event-atlas-0039000-0042000ms.jpg，111001 在片 4 的 39～42 秒全部 16 个采样均见底部主城按钮。三张相机面总高 1710，画布高 1920 时上下各留 105，RawImage 不拦截射线，存在潜在穿透。用户确认无影响时可保留，测试期间不操作 Unity。该条仅适用于本次隔离预览，正式入口未复现。


## R1 终检与签收边界

- **隔离表现 passed，限三路生产播放。** V/R1-lanes.json 的 111001、111005、112026、113050、114025、115026、116050、117001、118026、119025、120050 共 11 个实测战报，覆盖 10 区。33 路都渲染至第三波结束，11 次释放后查询均返回空。独立抽看片 20（118026，map_44）约 13 秒下路、20 秒中路的飞行首领、亮色攻击和受击，以及片 29（120050，map_48）约 33～38 秒三路不同步施放和命中。未见新的遮挡或缺模，保留上述工具限制。原片为代表性抽看，未声称逐帧视觉或音频全验。
- **封片 passed。** V/pts.py 以 ffprobe 读取视频流包 PTS，与 video-timestamps.tsv 逐帧比对，核 MP4 和索引 SHA256。R1 共 31 片 51204 帧，最大时间差 0 秒。片 1→2、2→3 暂停约 0.5 秒，未跨越本批战斗节点。片 3 以后相邻片交叠，覆盖全部摄像机样本。V/Pre1-pts.json 至 Pre4-pts.json 共 5 片 4169 帧也均对齐。
- **隔离存档差异。** V/events.log 与 final.log 复核了 9 个检查点及 00008→00009（88c1a3a1→827faa6a）。预览期间没有点击请求。仅 home.homeentity.village 内 4 个子对象变化。IdleProduction 推进 idle.throughMs。HospitalEntity 第 337～339 行对应 129、133 从 GoingToWait 转 Waiting。RecruitEntity.Dynamic 第 225～231 行的到期自动刷新使计数 3→4、池 44→45，候选、随机态及到期时间随之更新，pool:45 的 costItemId 和 costCount 均为 0。HomeVillageEntity.Manor 的时间推进与 RefillManor 使 manor.now、本方及三个对手 nextSpawn 更新。任务、首通、战报、战斗收据、集结、钱包与其他字段不变。隔离阶段未写入关卡业务结果。
- **恢复 passed。** V/DFIX500-R1-media.json 及 V/DFIX500-R1-receipts.json 复算双镜像、收据与重启。restoration.json 的 SHA256 为 `f6a1b0425cf922b65ea53a410ae2d1b53a5ef5a4d3d42422aaccbac496067f76`。用户 typed 和完整命名空间逐值及规范哈希一致，活动备份为 false，录制 PID 列表和错误为空。编辑器已停止且未暂停，末次 Console 无错误。终检 939 项候选哈希未变。

截至 2026-12-18 15:40 +08:00，R1 整批独立复核约 36 分钟，使用 1/3 轮。在上述限定范围内签收正式配置、资源、全量生产计算、代表性隔离播放和旧关共用回归。无待修的本批产品失败。架构原报保持 incomplete。现有隔离检查点仍在地区 7，未为验收清前置或改日期。新增关自然挑战、实际首通、实际发奖、真实存档重启均为 0，500 关均待自然业务联验，其中 489 关也没有隔离动态样本。旧关回归和新关隔离播放不替代后区真实入口、地区切换、材料消费、任务派发或完整经济联验。保留外部前置，建议停止，不耗用后续轮次。
