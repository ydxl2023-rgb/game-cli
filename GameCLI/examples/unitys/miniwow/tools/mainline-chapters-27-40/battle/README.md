# MW-056 战斗内容

## 关卡与准入

原作 UIBossListView 读取 TbBattleArea.Boss[index] 和索引前一项，按 passedFixBoss 决定已过、可选和锁定。UIExploreMapView 按地区查首关与当前未过关。产品 BattleEntryEntity.Check 在 60101 已领且有实际英雄时仍校验 Mode=0 的上一行通关，UIBattleEntry.InvalidateStages 按地区校验上一关。ExploreEntity.RefreshAreaUnlocks 还要求地区 5/6 完成 104030/105030，按创建日与北京时间计日达到第 2/3 天。没有直达任务关卡的分支。

|地图|原序与必打场数|每场胜路|首末推荐战力|本批新增随机预览|
|---|---|---|---|---|
|巨骸裂谷|104001～104030，30|2|118828～264451|204001～204005|
|血色庭院|105001～105030，30|2|341638～809985|205001～205005|
|焚骨矿窟|106001～106008，8|3|528127～606980|206001、206002、206004|

地区 6 仅按探索 1～3 级非零品质权重开放 0、1、3。其余随机事件保留未就绪，固定关 106009 起未开放。任务按 tbchaptertask 与 tbtask 联接，防止后续任务覆盖 104030→63508、105020→63805。上批 103030 的引导字段 90513 原样保留。实际胜利由 BattleSystem.OnFinished 核当前实例和冻结战报，HomeVillageEntity.SettleFight 提交后再按阶段 ID 触发 ReportPassed。重新登录重报历史通关，发奖仍走任务收据。

## 配置、模型与证据

- development 与产品 GamePlugin.ReadConfigFiles、TryGetExcelFields 从 TextAsset 反序列化 IConfigData 并按公开静态 readonly 字段装配。产品增加空值、类型、重复和缺表拒绝。沿用产品现有 Excel，未新增运行时分发逻辑。源码漂移检查为 stale，差异涉及 XPluginManager、商店和生成脚本等，未刷新基线。
- 复用 manor-plunder-cheer/lake_config.py 与 manor-mystic-realm/fight_config.stage 的组织方式，config.py --apply 和 updates.py 走现有 UnityCliExcelService 离线 dry-run、写入和逐行回读。加入 68 条 BattleEntry、68 条 FightRule、204 条 FightLane、204 条 FightWave、544 条 FightModel 与 FightModelSkill、10 条 FightPlay、52 条 FightSettlement 与同量 CommonText。已存在的随机权重、模型参数、投射物与技能表保留，补入 91 个实测模型高度、启用 13 条 ExploreRandomEvent。
- 继承固定副本 v4 与 OrderVersion 5。按原配置前两波最低人数 3 固定投影，第三波首领，原始属性用已有 HealthInput/Output 与 AttackInput/Output，保留原有本地规则，未调整胜率、结算或掉落。4 个投射物 80005、8000005、8000007、80013 对照原表逐字段核查。战斗技能由原 Skill、AttackPlayId、FightSkill.PlayID、FightSkill.EffectIDs 落至已有解算。
- assets.py 使用本机 Continuous/cache106 和 explore-system/world-ui/recovery/research/downloaded-bundles，49 个包与来源 SHA256 见 provenance.json。Spine NativeGeometry 读取 29 份原骨架，原包 moster_91_yezhu 的图集名及页名缺尾字母 u，导入前只规范图集文件名和 PNG 页引用。测量 635 个参战身份，10 间原地图含 37 个网格与 5 份材质。13 个新增特效沿 collect-effects.py 和原 shader 数据，校验程序 1、4、7、10、145、146、148、152、158、177、178、179。已有 huan_01_zhb 使用 SourceBattleParticle 的 MAINUVANI，和程序 10 一样用 frac(_Time.yy * _Ani.zw)。
- 复现时从产品根按顺序执行 tools/mainline-chapters-27-40/battle 下的 assets.py、config.py --apply，调用产品正式导表，再执行 config.py --verify。主控独占 Editor，在非运行状态通过 Library/GameCLI/BattleSystem/assets.request.json 分次提交 chapter-battles-plan 和 chapter-battles-apply，读取 assets.result.json。原生制作沿 InstallAreaExpansion、ImportInputs、CreateEffects、CreateScenery、BindRandomArea、BindMineTimeline、BindAreaEntrance 和 BindPage。PrefabUtility 在 finally 卸载编辑对象。UIFight.GetRoom 按冻结路径查实例，FightRuntime.OpenRooms 加载各路，卸载等待 SceneManager.UnloadSceneAsync 完成。
- 本机 client/Library/GameCLI 下 MW056-config.log 记录首批追加与 CommonText 历史空行导致的中断，MW056-config2.log 记录从实际已写行接续、CommonText 插入和高度回写。ChapterBattles 下 FightTableso_ziscuu、FightTables0l_bt_4v、CommonTextlgx1imiw、FightModelgzmjf3x7、ExploreRandomEventsv_yyjxb 保存原生服务记录。MW056/export4.log 记录正式导表。config.py --verify --staged 及 config.py --verify 已核对导出目录与安装目录。MW056-reproduce-assets.log 对应独立输出 ChapterBattleCheck，忽略输出目录名后 bindings、room-source、effects-source、effects-imports、bounds、shader-audit 六份 JSON 与 ChapterBattles 逐值一致。
- verify.py 只读原生资源、导出表和引用，生成 battle-assets.json，不能替代实际胜利、UI、动态时序及收据验收。

## 主控原生制作后回读

主控提交的 MW056/chapter-battles-plan.json、chapter-battles-apply.json 对应 10 间地图和 635 个身份。verify.py 实际通过 81 场，按 UIFight 的 roomPaths 与 stageRooms 对查 GUID、每个怪物的骨架与挂点、播放键和粒子、投射物、13 个新增预览以及 112 个导入文件的 SHA256。详见 battle-assets.json。地区 4 的 8000007 走 FightResolver.Mechanics.SelfAttrDamageProbBuff，地区 6 的 8000011 间接依赖 800001101/800001102，已有 DamageTargetApplyBuff 与 ChooseAllEnemy 处理，未引入新 AI 算法。此处记录静态链路，不据此认定每种技能已实际触发。
