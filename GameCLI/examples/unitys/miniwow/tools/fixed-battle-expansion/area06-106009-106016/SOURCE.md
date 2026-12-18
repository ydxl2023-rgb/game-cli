# D-FIX 地区 6 第一批实施依据

基线 main，01f4490dd18f68127136ec8dbfc9742738f27ba7。用户指定独立工程 miniwow/client。开发前全游戏盘点和提示词为未跟踪文件，保留原件。2026-12-18 tasks-db 的 check 为 78 条，missing、changed、dangling 均空。060、068、069、070、072、076、077、051 已完成，071、073、052、057 planned，055、056 blocked。list、ready 和逐单 get 在本机 DFIX。没有对应正式单。D-FIX 为盘点索引。

## 原件与产品路径

原件相对 research/code-study/managed/decompiled/HotUpdate。反编译客户端能证明客户端读取和响应流程，无法证明原服随机抽取、伤害算法或掉落裁决。

|原件|本批沿用的产品机制|
|---|---|
|Zombie/UIExploreMapView.CreateFixedBossCom、LevelProxy.RequestAdventureBossList、UIBossListView.OnRenderBoss、SelectLatestBattle、RefreshBattleData|地区 6 焚骨矿窟固定点 (553,536)，取 tbbattlearea.Boss 原序。UIBattleEntry.InvalidateStages 在 ExploreArea.BossIDs 中筛选已安装的 Mode 0，再按前一行和 passedStages 计算 Locked、Latest、Cleared。DropTips 控制特殊物品。BattleEntryEntity.Check 另核 60101 已领取、英雄非空、全表上一固定关通关。ExploreEntity.RefreshAreaUnlocks 检查地区天数和 RequiredBossIDs，不能替代逐关资格。|
|Zombie/HeroProxy.GroupMatchRequest、DungeonProxy 的 GroupBattlesData、GroupBattlesBag、Dungeon/GroupBattleController.PreLoad、CreateHero、CreateMonster、ToNextAction、ToNextRound、Destroy|本地 BattleDeploymentEntity 校验，BattleEntryEntity 取真实上阵实例、装备属性和配置。固定战沿用 MW-068 的 FightResolver、规则 4、行动序 5、报告格式 6。FightRuntime.OpenRooms 依据冻结路径由 UIFight.GetRoom 找到预制，建立独立场景和三路相机。完成后卸载场景，回调核当前实例。|
|Battle/BattleMonsterEntity.Init、GetNormalPlayId、Injured、Die，Battle/BattleScene 及 Dungeon/UIGroupBattleMainView|BattleLaneView.Spawn、Play 和 Apply 分别处理骨架、动作和逐目标效果。沿用 FightPlay 时间、射弹、命中点与已有技能效果。新首领动作、声音差异与材质见 [ASSETS](ASSETS.md)。既有 Continue 在战斗中切换 1×/2×，不改变结果。|
|Zombie/DungeonProxy.FinishGroupBattle、FinishGroupBattles 汇总后发 GroupBattleRecordFinishRequest，Dungeon/UIGroupBattleOverviewView 读取 passedReward、CloseView、Again|BattleSystem.OnFinished 先核运行实例并取冻结战报。HomeVillageEntity.SettleFight 以 attemptId 去重，以 won 且无 passedStages 为首次胜利，在同一快照中追加奖励和进度。ReportPassed 发 PassedBattleId 的关卡参数及绝对值 1。再显示结算，回城无需再次领取。登录重报历史进度。|
|Zombie/TaskProxy、BuildingProxy，tbchaptertask、tbtask、tbfeatureunlock|任务条件由 TaskEntity 消费。VillageTaskObservations.ReportProgress 报村庄等级，固定战事件来自 BattleSystem。HomeVillageEntity.CanUpgradeSettlement 读 106010。ExploreEntity.UpgradeLevel 读真实 83101。未伪造第 41 章激活。|

## 原始配置与投影

[逐关](battles.csv)与[逐怪](monsters.csv)由 config.py 读取 research/config-study/tables 的 tbbattle、tbbattlearea、tbmonstergroup、tbmonster、tbattribute、tbmonstersound、tbskillplay 等和 NativeGeometry 实测值生成。关卡名称与正式语言表回读比对，场景、首领、胜路均与给定八行相符。tbbattlestage、tbbattletask 不替代固定关定义。每关独立读取普通组 5、精英 2、首领 1。生命、攻击、护甲用属性 4101、4100、4107，沿前批输入输出换算。英雄技能、Buff、属性和弹道沿已装配表，新增两行播放定义。原表两段 3～5，按既定本地口径三路分别为普通前三、首普通加双精英、首领。每关两个候选普通身份未编入固定波，64 身份中实际波次引用 48 种。不能从客户端反推原服选怪概率。

## 框架、制作与回读

源码漂移检查为 stale，559 文件索引。涉及 development 的 Shop、示例、编辑器、XPluginManager 及包。核对 XPluginManager 的类型与泛型装卸、事件派发和 GamePlugin.ReadConfigFiles / TryGetExcelFields，本批未新增插件或改分发。两工程均按 TextAsset、IConfigData.GetName/GetData、Excel 静态字段装配，产品额外拒绝空值、重复、类型不符或缺表。共享基线未更新。原生绑定与异步链接见 ASSETS。

- 产品根使用 pwsh 7.6.9，进程 DOTNET_ROLL_FORWARD=Major。备份四个工作簿，语言表外语列为空。config.py --apply 沿用 UnityCliExcelService dry-run、写入、回读。首轮导表因 tools/recruit/verify.py 沿用 106008 上界停止，扩充到 106016，保持集合精确检查。
- tools/town/export-scene-config.ps1 使用 e2cs 正式生成。config.py --verify --staged 和 --verify 对暂存和安装目录分别核验。propRecruit、propFight、propCommonText 为输入，propLanguage 为导表生成。propActor、propExplore 和既有战斗技能等未改。106008 保留原值。导表连带更新 tools/task-config/validation.json 中相关哈希。
- Editor 制作入口只在显式 request 且非 Play 时消费。旧房间 GUID、旧模型数组前缀与历史配置行均核对。新增配置用稳定数字主键，无关卡专用运行分支，没有新存档字段。

## 入口共享预览

原 UIBossListView.RefreshBattleData 的奖励列表与 BossListPage 的 DropItems 由同一关卡数据驱动。原始反解几何见 ../../next-capability-batch/a/ui/original-stage-list.json，n25_iu02 为 692×158，缩放 0.55，列距 15。产品按 1.5 倍坐标系保留已有横向布局，按 n27、n28、CombatPower、GatherBtn 相对 y 恢复纵向间距。隐藏历史单个样品。Editor 的 InstallRewards 通过 PrefabUtility.InstantiatePrefab 实例化 UIBattleSettlementItem，只在嵌套实例打开 Quantity，保留共享模板。重复制作会销毁旧 DropItems，查找原有战力节点时过滤已经销毁的引用。生成器按名称匹配，搜索子页的标题和反馈沿用序列化引用并加 Search 前缀以消除歧义。原生计划和应用操作为 boss-items-plan、boss-items-apply。

沿用 Oathx.Widget 的 SyncScrollRect、Viewport 模板与 Content 子项，VMBattleEntry.dropItems 随选关同步。UIBattleEntry.FirstClearItems 按 FightResolver 的旧版本标量和新版数组分别给出奖励。旧哨子没有显式边框，FirstClearFrame 只接受同品质的唯一非空边框。未增加领奖接口，也未修改结算与抽取。框架装卸、元数据与旧入口的独立核验见 REVIEW。
