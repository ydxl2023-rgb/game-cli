# 来源与差异矩阵

原始表以 research/config-study/tables 下的 JSON 为准，哈希见 input.json。代码定位相对 research/code-study/managed/decompiled/HotUpdate/Zombie 和 client/Assets/Scripts/Systems。实测值见逐关 battles.csv、monsters.csv、skills.csv、rewards.csv 和 scenes.csv。

|依据与消费者|基线差异|本批处理|
|---|---|---|
|UIBossListView.SelectLatestBattle、UIExploreMapView、tbbattlearea.Boss → BattleEntryEntity.Check、UIBattleEntry|已支持，缺正式行|按原数组顺序追加 500 关，保留 Mode 过滤及推荐战力|
|PlayerProxy 的 ServerDay 和 PassedBoss、LevelProxy.passedFixBoss、DungeonProxy 固定战胜利响应|开放和恢复已支持|沿用 ExploreArea 双条件和首通集合，没有写入资格|
|tbbattle、tbmonstergroup、tbmonster → FightResolver.Resolve|缺数据，原服候选抽取规则不可见|保留 5 普通、2 精英、1 首领的独立身份。沿用批准的本地三路规则，各路前三普通、首普通与两精英、首领，三路全胜才首通|
|tbheroskill、效果与播放表 → FightModelSkill、FightPlay、BattleLaneView|14 种技能逻辑已支持，缺 28 项播放|24 项 ImmediateDamageBase 引用按序保留，8000033 的五次 4400 与 8000017、22、24 的三次 6300 保持重复项。无新增控制、召唤、被动或 Buff 机制|
|原包 106、怪物声音、技能粒子 → UIFight.GetRoom、FightRuntime.OpenRooms|缺 14 套首领、48 个效果预制和对应房间引用|使用原生制作链，复用 13 个地图、67 套普通与精英模型及 6 个反应声音，材质差异见 ASSETS.md|
|HomeVillageEntity.RecordAssembly、SettleFight、BattleSystem.OnFinished、ReportPassed|事务已支持|不更改本地奖励、失败、重试与恢复规则。新关未联验自然进度|
|tbchaptertask、tbtask、tbfeatureunlock → 主线观察|242 项有前提缺口|按 425 行重新交接，不变更章节或任务状态|

development 漂移检查返回 stale，扫描 559 个文件。原报在 Fixed500/drift.json。对照 development 与目标的 GamePlugin.ReadConfigFiles、XRes.LoadBundleAsync(string, Action<AssetBundle>)，沿用 XBundleCoroutine 调度及配置装配。目标 TryGetExcelFields 按名字和类型核验，保持拒绝缺表与重复项的契约。实际装配沿用 InstallFixedBattles、BindRandomArea、BindMineTimeline。原有场景使用 UnloadSceneAsync，Editor 房间检查成对 LoadPrefabContents 和 UnloadPrefabContents。本批不新建加载器，不刷新共享基线。

自然服务器进度和完整实战仍需用户合法推进。没有为原服务器不可见逻辑另设推测规则。隔离采样沿用 MiniwowBattleSessionProbe.Playback 的原生房间机制，按当前 Open 数组重载和 AttachIndicators 适配。ReplayFrozen 会触发 BattleAssemblyReady 及 FightFinished，故不走该路径。
