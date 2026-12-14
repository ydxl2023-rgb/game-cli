# MW-072 配置、业务提交和证据边界

原作输入为用户提供的 wxecf0e106809a477d 快照。原方法在 research/code-study/managed/decompiled/HotUpdate/Zombie，配置在 research/config-study/tables。本地生成和发放规则依据 2026-12-13 确认方案。未连接原服。下表中的覆盖数字表示输入及静态绑定，实际可播放范围另列。

## 消费者矩阵

|原方法或字段|目标消费和差异|提交时点与复核入口|
|---|---|---|
|LevelProxy.RequestAdventureRandomEventView、Refresh、Receive 及 Create/Remove 通知。tbadventurerandomevent 的 ID、AreaId、Quality、TypeEffect.BattleId、Reward|ExploreEntity.DrawEvent、ReplaceEvents、AdvanceEvents。按当前地区等级权重选品质，再等权选定义和未占用原位置。20 区、193 等级、223 定义，品质 0 至 4 各有 20、34、48、61、60 条。实例标识与定义分离|探索完成补一个。搜索和日历更新各自使用 HomeVillage 快照一次提交。见 SEARCH.md、search-declared-boundaries 和 search-after-payment|
|tbglobal.AdventureEventRefreshNeedItem、AdventureRandomEventRefreshStage、AliveTime、ShowNum、RefreshNum。UIBattleSearchView.OnShow、RefreshBattles、RefreshTime 和 UIExploreMapView.CreateRandomBossCom|ExploreSearch 和 BattleSearchView。每区三槽。北京时间 0、8、10、12、14、16、18、20、22 时刷新，离线只补最近一次。新实例 54000 秒。已付、待领及旧无期限不替换。原点位和品质图标随实例更新，复用 GrowthPopupBackdrop 截取静帧，非实时模糊|成功手动搜索消耗 83009 一张并按请求保存回执。自动更新用独立记录。重开和重复请求不计费。62101 等任务与商店 413 为后续来源，检查点没有券。真实点击使用声明库存|
|UIBossEntranceView 的 eventID、HeroProxy.IsGathered、GroupMatchRequest 和 BattleGroupCost。tbbattle.Scene、RecommendPower、MonsterShow、Transform|BattleEntryEntity 和 BattleSystem 在正式集结前验证实例、归属、队伍及资源。随机预览按战斗 ID 匹配，避免异区同品质误用。4 个可用场为 201001、201002、201003、202001。原场景为 map_11 和 map_2|RecordRandomAssembly 首次受理扣原号角并保存阵容与报告，取消或失败不退。再次恢复已付报告不重复付费。反序列化后没有旧内存计算输入，保留已冻结布局，不能借恢复换阵重算。参见 boundary-paid-save、boundary-restarted、boundary-Cancel|
|NormalMonsterGroup、EliteMonsterGroup、WaveRule 的 Rule、Num，tbmonstergroup.Monster.Id/Num，tbmonster.BaseAttributeRange、Column、MonsterQuality、Gold、Skill、AttackPlayId|223 场各五波，446 组，1561 怪，23 种原地图。FightRuleSnapshot 采用已有普通、混合、精英三种规则。所有这些怪物的 Skill 为空，没有可达新主动技能、技能效果或 Buff 链。英雄继续使用 068/070 的 FightModelSkill、FightSkill、FightSkillEffect、FightBuff 及目标和播放逻辑|冻结后只按本场 FightReport 播放。旧报走 CapturePlayback 迁移。检查 independent.py 中 encounters、playback，活跃战斗另核 rooms、paid、settled|
|tbskillplay 的 Animations、HitTimes、DamageTimes、Particles、HitParticle、Sounds、FireBullet、BulletParam|126 个攻击播放 ID，普通弹道 39、曲线弹道 1，其余无弹道。沿用 070 play_fields、new_play、projectile。BattleLaneView.QueueFrozenProjectiles 和 BattleLaneEffects 消费。怪物骨骼、几何、挂点、特效和 HUD 房间按原身份排列|area2-refs.json 与 verify_area2.py 查实际 GUID 及并行数组。未安装的 219 场不参与开战，保持发现概率。未装模型的显示高度为 0，随对应原资源测量，不可借用其他模型|
|RewardPreview、tbitem.ItemType、BattleDrop、MonsterQualityDrop、Monster.Gold|未找到服务端 DropID 内容表。保留源引用，102 种正权重 Material 按 Num 加权，每次一份。每条胜路只计真实已杀精英实例，整体至少两胜再抽 BattleDrop.Num 次。其他掉落、经验及材料税均未添加|FightMaterialDrops.Freeze 在初次生成波次后建立有序候选，随付费场保存。Assign 按获胜路槽位和全队槽位分别轮转。旧场没有候选不补发。实际结算经 TaxEntity.AccrueBattleIncome 提交，UIBattleRandomOutcome 按路投影。见 FROZEN-MATERIALS.md|
|TaxProxy.RequestSubmitItem、ReceiveTax、DailyReport，HeroData.GetTaxBag，BuildingHeroStateGotoTax 的 Check、OnEnter、TaxProcess、OnBreak、OnExit，tbguildlevel.Tax|沿胜路分摊、单人取整和冻结税率。个人净额、材料暂存、应交税、可领税和领取收据分开。零金币纯材料也排队。UIHomeTaxReport 按实际提交北京时间分日，无时间历史不填今日。挂机未开放|本人行走到点，飞物后首个跨 0.5 秒节点提交。交付进入背包，领取税金只发金币，地图奖励另领。TAX-DELIVERY.md 与 tax-live-samples、tax-result、自然场 walks 分别核实|
|tbtask 条件和实际参数|BattleSystem.ReportProgress、ReportSearchProgress、TaxSystem 发布绝对进度。TaskEntity.Apply 按条件、参数及当前激活状态匹配。17 条随机胜利、4 条领取、4 条地区品质和 1 条购买。指定地区品质使用实际获胜事件，不能从当前地图反推|自然档实际任务和分离的 26 个配置消费者分别计证，不声称自然解锁 21 章及以后|

## 工程依据

源码索引检查返回 stale，保留原索引，未刷新基线。核对 development LoginSystem、MasterSystem 的订阅和实体获取，目标 LocalPackages 中 XEventModule.Subscribe<T>、XEntityManager.TryGetEntity(string,out XEntity) 和现有 BattleSystem、ExploreSystem、HomeVillageEntity 的事件及快照路径。沿用同一 Runtime、配置入口、UISystem 与原始场景，无平行战斗管理器。

源 Excel 按 MW-070 completion/apply_source_plan.py 批量差异机制先预演后应用，再运行 tools/town/export-scene-config.ps1 和 e2cs。当前安装 .NET 10，以 DOTNET_ROLL_FORWARD=Major 运行 .NET 8 工具。导出前检查语言表外语列为空并留原文件。校验器保留历史断言，新增集合从原表推导。开发期原始导表日志和候选清单留在 client/Library/GameCLI/RandomDungeon，采集在 client/Library/GameCLI/MultiPartyBattle/acceptance。媒体和用户档不进版本库。
