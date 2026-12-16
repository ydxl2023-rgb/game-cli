# 第 15～26 章副本与搜索交付

2026-12-16，开发起点 44466fb7。这里记录资源制作与静态回读。独立运行、同档进度与本批轮次见同目录独立报告和总台账。MW-046 的验收要求先取得 62102 实际胜利，再取得 62107 合法付费搜索。开发阶段没有这组实战收据，不能签收。没有使用 MW-072 的声明胜场或旧档付费凭据作为新证据。

## 原始依据与本批改动

- 原表位于 research/config-study/tables。tbbattle 的 Sequence 13～24、AreaId、BossMonster、两类 MonsterGroup、WaveRule、Reward 和 DropTips 对应 102001～102012。原 102001 和 202001 已装配。本次接入 102002～102012 的 88 个怪物 ID、11 个入口、11 条规则、33 路、33 波及 2 条新增播放，表内 102002、4、6、8、10 的首通奖励完整保留 83004×1 和第三项 70008，DropTips 也指向 83004。BattleEntryEntity.Check 读取前一固定关的真实胜利，UIBattleEntry.InvalidateStages 按地区 BossIDs 更新行状态。沿用原有 v4 本地解算与固定最小编队，普通、混合、Boss 三波；同原表随机范围的差异延续首矿实现。重复首通以 HomeVillageEntity.SettleFight 的 passedStages 和 attemptId 去重。
- 原 Zombie.HeroProxy.GroupMatchRequest 提交 areaID、battleID、eventID，DungeonProxy.EnterGroupBattle 读取服务器各路战报，RecordProgress 和结束请求分离。产品以 BattleEntryEntity.SelectRandom、HomeVillageEntity.RecordRandomAssembly 冻结已付阵容与战报，首次集结扣 83008×1。BattleSystem.OnFinished 对照当前 Runtime 完成身份，SettleRandomFight 校验事件、已集结状态及 attemptId，由保存的战报判胜和去重。BattleSystem.ReportSearchProgress 按实际事件 areaId 和 defId 的品质分组，纯预览、失败和自动刷新不得贡献指定胜场。保留已批准的本地计算、支付后取消不退及旧场不追发约定。
- 原 UIExploreMapView.cs 第 275 行按 Feature.EventRefresh 控制搜索按钮。tbfeatureunlock 1029 要求领取 62101，显示解锁页。原 UIBattleSearchView.OnInitialize 先拒绝已集结与余券不足，LevelProxy.RequestAdventureRandomEventRefresh 按当前区提交。原 FairyGUI 解码见 ../random-dungeon-system/search-source.json 的 BattleSearchPage、SmallMap、SearchBtn，搜索页原设计 720×1560。沿用 MW-072 页面、计时、动效及原 0.6 小地图缩放。本次补齐 HomeFeature 1029、CommonText 17001029、ExploreSearch.FeatureID 和 UIFeatureUnlock 的 Function_1 图标。HomeVillageEntity.SearchDeadline 在手动功能未开时返回零，BattleSearchView.Refresh 隐藏按钮；ExploreEntity.SearchEvents 在实际扣费前再次检查该配置。原 60432 保留为随机发现和自动日历门槛。晚于解锁的重复请求、集结中、余券不足、无可替换位置均不应新增 purchases。成功提交一张 83009，累计只读 purchases.Count。没有改任务 ID 特判或改动旧档。
- 参考 development GamePlugin.ReadConfigFiles / TryGetExcelFields 的 Excel 映射，目标 XRes.LoadAsync 泛型转 Type 重载、LoadBundleAsync 经原协程，现有配置与房间框架不变。源码漂移脚本返回 stale，未刷新基线。资源使用 MiniwowBattleFoundationAssetsSetup 的 CreateScenery、BindRandomArea、BindMineTimeline、BindPage、BindAreaEntrance 和 MiniwowFeatureUnlockSetup.BindFeatureCatalog，均在 PrefabUtility 隔离内容中保存并 finally 卸载。既有技能未含新 Boss 的 MAINUVANI，按原 GLSL 程序 10、146 增加 frac(_Time.yy * _Ani.zw)，4 沿用原 MAINUVCLAMP。使用到的原程序为 1、4、7、10、145、146。24 个材质在 shader-audit.json 中均匹配，实机动态效果仍需另核。
- 102001～004 为 map_1，005～008 为 map_13，009～012 为 map_12。007～012 额外恢复船长 moster_61_chuanzhang，原包 assets_data_spines_moster_61_chuanzhang_223a0891e6957b3109bce7c18c78ae4f.bundle，Spine 4.2.43，scale 0.01，攻击 80010 和多段技能 8000010，5 个原特效。其余同模型按原身份复用。地区 2 随机场原 map_2 增补 21 个 ID 的挂点、骨骼、测量高度和三个独立 MonsterShow 预览 91102、91103、91106。现 223 项中 7 项可用，其他 216 项未扩展，MW-073 整单仍独立。

## 自然来源和数量

|区域 2 定义|品质、关卡|材料池（每次抽一份）|额外抽取|
|---|---|---|---|
|4|普通 202001|76011、76012～14|1|
|5|绿 202002|76011、76015～17|2|
|6|蓝 202003，62302|76011、76018～20|3|
|7|紫 202004，62102|76011、76021～23|1|

地区 2 为 20～29 级，过 101012 开放。ExploreLevel 第 7～12 行为该区 1～6 级，升级要求已领 60756，每级用 83004×1。紫概率依次为 0、5%、5%、5%、10%、10%，蓝依次为 0、0、0、0、50%、90%。首通矿井第 2、4、6、8、10 关合计可取得 5 个 83004，须实际在该区升级。不能预先保证某次出现紫本，62101 的十张搜索券不保证自然胜场。地区 3 的 RequiredBossIDs 为 102012，地图 map_6_0、explore_map_3 及图标已核实存在。未开放 103001 等后续固定关。

沿用 MW-072 FightMaterialDrops.Freeze/Assign，胜路实际击杀精英才给对应冻结抽取，整体胜利另给额外抽取。物资经英雄实际交付入包，税金手领与地图手领奖励互相独立。原服 DropID 内容未在原表恢复，沿已批本地权重，未改概率。62104～62106 的三槽分别为 1、0、2，各要求至少一名英雄。以配方 210301、210311、210321 为例，各用 76011×30、对应 76021/22/23×12、70001×162。合计通材 90、三种专材各 12、金币 486，成交价每件 885，另核英雄个人余额。绿装配方每件通材 18、对应专材 8，蓝装每件通材 24、对应专材 10。这里是配置成本，不代表已到账或首次缺口位置。

## 复核和制作入口

在产品根目录使用 pwsh.exe。既有原包缓存需保留 client/Library/GameCLI/Continuous/cache106、TowerSystem/mine/bindings.json 及 tools/explore-system/world-ui/recovery/research/downloaded-bundles。先运行 python tools/mainline-chapters-15-26/mine_assets.py，复用原解码、离线 NativeGeometry 和 collect-effects.py。源表计划见 mine_config.py 和 search_config.py，--apply 使用 UnityCLI 逐项预演及应用。本次早期写入受并发导表文件锁和编辑器令牌更新影响，余下改用 MW-072 同一批量工具 tools/hero-system/completion/apply_source_plan.py 对 mine-plan.json 先预演再 --apply 并回读。备份和差异记录在 client/Library/GameCLI/HeroSystem/completion/source-apply/20261216-192817、192818。搜索三表与后补五格 DropTips 的 UnityCLI 日志在 client/Library/GameCLI/MineExpansion/search、droptips。正式导表由主操作者统一执行。

原生制作只由唯一 Unity 操作者在编辑器停止且编译完成时执行。向 client/Library/GameCLI/BattleSystem/assets.request.json 写入单个请求 {"operation":"mine-expansion-plan"}，等待同目录 assets.result.json 的 operation 匹配且 ok 为 true 并另存结果，再同法请求 {"operation":"mine-expansion-apply"}。原生回读已见 ok=true。此操作会更新实际房间、入口和功能解锁预制，不可在运行中写入。

本次静态复核均通过，可复查以下命令。

```pwsh
python tools/mainline-chapters-15-26/mine_config.py --verify
python tools/mainline-chapters-15-26/search_config.py --verify
python tools/mainline-chapters-15-26/verify_dungeons.py
```

[逐场资源索引](dungeon-assets.json) 含 16 场房间 GUID、哈希、怪物与奖励。回读对比 290 行、16 场战斗、11 项新增文件输入、原生房间及 HUD、模型、技能特效引用、七个预览位置、1029 弹窗图标及地区 2/3 资源。实际战斗、扣费、回放、重启与分辨率均需独立运行记录才可签收。

## R6 实测增量

区域 2，62101 解锁后 83009 从 90 连续扣至 87，第三次发现定义 7。事件 2e072fe5dd814b509f0edd98334b07fe 进入 202004，83008 从 22 扣至 21，三路两胜，单次结算，六笔提交共 670，个人 514、税金 156，另列挂机 35455。胜后再次手动搜索，券从 87 扣至 86。62107 的历史累计在胜前已满足，第四次提供胜后付费证据。62102、62107 收据和紫装见 [R6 独立记录](independent/R6.md)。已有库存辅助，前三次用量未超过 62101 奖励的 10 张。没有改概率、指定掉落或以普通战斗抵扣。第 23 章蓝胜、取消与重复异常、重启恢复及画面证据未齐，MW-046 保留 blocked。

## R9 实测更新

第 23 章探索升级至 5 级，00075 实际付费命中定义 6，事件 9ca4774a14bf48479e791c5bb54254c0。00079 号角 23→22，00080 的 202003 三路全胜，attemptId 为 720b352ff9b64e70b03d40c304d70ca2。00081 十一笔全提交，毛额 860 为净额 650 与税 210 之和。村金增加 39947，含税 210、挂机 37737、副本 2000。00084 手领 62302 的 2000 另记。R6 紫色与 R9 蓝色已有两组真实参数，早先缺蓝胜的结论到此更新。MW-046 要求覆盖资源不足、重复、取消、重启与 UI。当前组合的异常及动态证据仍不全，保留 blocked。
