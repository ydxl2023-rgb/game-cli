# 第 28～33 章接续与月影湖

2026-12-17 开发侧核对。下述矩阵、实体恢复和资源引用均为隔离检查。自然经济、实机连续操作和独立验收各按实际运行记录判定。

## 开放、对话及观察

[59 项逐位矩阵](conditions.csv) 对照原 tbchaptertask.TaskId、tbtask、tbguidetask、能力 CSV、propTask 和已安装配置。第 28 章新增 4 项，第 29～32 章分别 10、14、11、15 项。第 33 章发 63301、63302、63011、63012、62908，NextChapterID=0。保留 63303、63304、63305、63306、63307、63308、62907、63309 定义。第 114 章只核定义，64224 未派发。

- 原 TaskProxy.OnChapterInfoUpdateNotice 整章接收任务，UpdateTask 按状态决定提示和完成记录，TaskReceiveRequest 独立领奖。原客户端未提供抢夺和助威计数的服务端算法。本地沿 TaskCollectionEntity.OpenChapter 同批激活，章内跟踪及手领顺序不作为新的计数起点。VillageTaskObservations.ReportProgress 对激活的抢夺和助威分别从 HomeVillageEntity.ManorProgressFor 读绝对值，任务 ID 限定，TaskEntity.Apply 匹配参数、限制上限。63011 仅接受采集提交，63302 读历史 Aura 等级，63012 读塔 10070。
- 原 BuildingInteractiveModule.TriggerSetEntranceBubble 经 ConversationManager 完成回调发送 TaskProxy.RequestTaskFinishTalk。沿用 RecruitEntity.FindStep、RecruitSystem.OnContinue、ReportProgress，前一次 62701 已领、新任务激活且无本次对话收据才可进入。1000040 对应 Bro_60021/Collider，Navigate(60021) 接组 3051、节点 3051001，原话、方向和兄弟雷恩立绘。普通手领。
- 装备使用 BlacksmithEntity.CountEquippedHeroes 对实际穿戴英雄去重。63003 取 Tier≥3、Quality≥4、Slot=-1，63002 奖励的 310411 为图纸。地区 3 品质 4 的副本必须有实际胜利，BattleSystem.ReportSearchProgress 按区域与质量分组，普通副本不匹配。63212 观察 103030，区域 4 的 RequiredBossIDs 也是 103030，63213 观察实际选择。60017、60018 均有第 31 级。
- development 漂移检查 stale，559 文件，未刷新基线。核对 GamePlugin.ReadConfigFiles/TryGetExcelFields 的 IConfigData 反序列化和 readonly 字段。目标沿 XEntityManager.QueryEntity 和 XPluginUtility.FireEvent 同步分发，无新系统注册或存档键。

## 历史档恢复

[复算入口](restore/run.ps1) 复用前批单独进程、Bee 编译参数与内存 PlayerPrefs。输入为 Campaign-R2Main/20261217-044451-75994808/checkpoints 下 00001、00005、00020，未写用户档。执行实际 Restore → RestoreSnapshot、AdvanceCompletedChapter、DispatchCapabilities、ReconcileRewards，未启动界面。每份两次恢复均保留 204 条任务状态、进度、锻造基线与携带值，其他所有键值不变。62811 进行中及待领仍追踪本项，已领追踪 62812，均仅新增四项且没有第 29 章。见[原件哈希与结果](restore/result.txt)。编译沿用 UIGrowthTrial、RecruitCallingView 两项 CS0108 警告。

## 配置、模型与特效

运行 lake_assets.py 解包、测量，lake_config.py --apply、dialogue.py --apply、chapter.py --open 通过 UnityCLI 服务预演再写 Excel。propFight 大批复用前批 fight_config.stage，首次单行写入 26 项后转批量追加。旧模型高度单行写入遇命令取消，按当前值重查并用本机 UnityCliExcelService 对余下 14 项离线预演、写入和读回。保留原权重。由集成人运行正式导表和 Editor 的 lake-completion-plan、lake-completion-apply。本机原始记录在 client/Library/GameCLI 下 LakeCompletion 和 ManorPlunderCheer。

- tbbattle、tbmonstergroup、tbmonster 对应 103007～103030，保留原战利品数组、三路和上批按原 WaveRule 最小人数投影的本地规则。区域 3 探索等级 3～6 还会抽到品质 1、2、4，因此同步启用 203002、203003、203005，沿用原战斗和掉落配置。沿 FightRuntime.OpenRooms 按冻结战报加载，BattleSystem.OnFinished 验证运行实例后调用 SettleFight，固定战斗仅在提交胜利时 ReportPassed。
- 原生制作仅新建 map_19，增量写入 map_16～18 对应身份。213 个新增绑定、3 个预览和 4 个萨特特效。80014、8000014 保留原播放点，技能三次命中在 0.7、1、1.3 秒。核对 GL 程序 1、4、7、145、152、184、189、195、196，沿既有 Route 和 ApplyOriginalStreams。原 Default-ParticleSystem 两份材质字节相同，内置 Particles/Standard Unlit 的程序二进制哈希不同，均已记录。已有程序 4 材质沿用 SourceBattleParticle 的 MAINUVCLAMP 运算，未改绑。
- 正式导出后 chapter.py --verify、dialogue.py --verify、lake_config.py --verify 和 verify_lake.py 通过。后者回读新旧 35 场的实际房间 GUID、模型引用、挂点和特效平行数组、技能命名粒子、奖励、35 场相关的 36 份导入文件及区域 2～4 地图引用。见[场次清单](lake-assets.json)。这些检查不证明所有原生画面、粒子时序或自然战斗通关。
