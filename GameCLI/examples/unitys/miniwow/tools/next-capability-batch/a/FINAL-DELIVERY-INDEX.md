# A 交付索引

2026-12-06。当前正式候选02共6225文件，manifest SHA256 `c55ff357a5b3bbc4c7e1e1b9fb71e30a90c27ceb2ffe1e732360ecef0fa87996`，路径`client/Library/GameCLI/MultiPartyBattle/next-capability-candidate-02/manifest.json`。本页为A开发交接；R仍独占Unity验收，不由A签收。下列194个正式源码/源表/导出/资源及meta与候选02逐项比对无差异，完整路径、GUID、候选/当前SHA及22项来源和10份原生制作收据见[final-evidence-manifest.json](final-evidence-manifest.json)。没有操作正式工程、用户档、Unity、数据库或Git提交。

|正式交付|实际文件与来源|
|---|---|
|固定关卡与既有战报机制|`BattleEntry/FightResolver.cs`、`FightRuleSnapshot.cs`、`FightReport.cs`、`FightRuntime.cs`、`BattleDeploymentEntity.cs`、`BattleEntryEntity.cs`、`BattleEntrySystem.cs`；其中原快照/报告/Runtime机制沿用，随机目标和同场次换位为最小增量，共享System还含B人数观察。按manifest读取M实际版本，不用早期隔离整文件覆盖。|
|参数化原Boss列表|`BattleEntry/UI/{UIBattleEntry,UIBattleStage}.cs`、`VM/{VMBattleEntry,VMBattleStage}.cs`；正式`UIBattleEntry.prefab`、`UIBattleStage.prefab`。沿VList/SyncScrollRect、真实stageId和passedStages；StageTitle区分原页Title，保留原标题GlobalObjectId。|
|Excel及正式导出|`config/{propFight,propRecruit,propHomeBuilding,propCommonText}.xlsx`；`Assets/Data/Jsons/Excels/{FightRule,FightLane,FightWave,FightModel,FightPlay,BattleEntry,HomeBuildingItem,CommonText}Config.bytes`及对应正式生成C#。原表选行、完整Boss字段、DropTipItemID及语言/物品源请求均保留于本目录；Excel共享内容不全部归A。|
|原生资源及制作|`Assets/Editor/{MiniwowFixedBattleSetup,MiniwowBattleStageListSetup}.cs`；`FirstBattle/map_0.prefab`及原七种怪物Spine链、`UIFight.prefab`奖励图目录。新号角图沿原big_horn GUID复用，新证书在`Common/Icons/big_cert_1.png`；BossList六张原图复用、两张原小图新增。正式制作/完整Meta生成收据由M保留在NextCapabilityBatch/integration，manifest列精确路径与SHA。|

|代表参数|原配置及能力输入|
|---|---|
|101003|三路固定最小阵列：30015/30016/30017 → 30015/30020/30021 → Boss50003；原map_0、至少赢2路，首通83008×1与70008×100。|
|101004|三路固定最小阵列：30022/30023/30024 → 30022/30027/30028 → Boss50004；原map_0、至少赢2路，首通83003×1与70008×100。|

两Boss均原攻击134/生命748/护甲59、Skill8000001；现v3完整参数为CD2、全敌三击6300bps后自身10000bps吸血状态2回合。完整原池30015～30021及30022～30028均已配模型；30018/30025使用原moster_4_chailangren，在候选02已导入，未进入上述确定阵列，不能称它们已实际参战通过。该模型由同版manifest/CDN按MD5/CRC/size恢复；原8节点、CAB/PathID、3个payload SHA及Spine测量见[monster4-source.json](monster4-source.json)、[monster4-bounds.json](monster4-bounds.json)。源manifest `DefaultPackage_106.202611191278.bytes` SHA256为`eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`，原表与原图/正式资源逐项SHA见清单。

原实际方法、输入/状态/提交、目标重载与清理对照见[MECHANISMS](MECHANISMS.md)、[reviewed-source-hashes](reviewed-source-hashes.json)。沿原DungeonProxy最终结束确认、BattleUtility逐动作/目标转换与当前Runtime/聚合结算，未复制101002报告或写关卡ID专用规则。服务器公式/波次抽取算法未取得；沿已批准固定v3的确定最小编队、归一化及`RegularRewardPolicy=0`。原Drop1003/1004未恢复，不宣称原服无常规掉落，也不把该策略扩大为未批准C经济规则。138的原RandomEnemy由通用SkillRandomTargets控制，既有attempt身份派生局部LCG并冻结目标，不增加持久seed或消费招募随机流；原服PRNG仍未知。

开发离线[results.json](resolver-check/results.json)为**78/78**：两关6英雄真实裸装属性2/2/2输入均3路胜、5%HP失败、Boss实际三击/63%伤害/状态、场次冻结及旧101001/2动作兼容；另随机目标1/3参数覆盖无放回及身份重复计算。它们是能力夹具，不是自然六英雄取得或Unity实际通关证据。最新A隔离Roslyn9文件0 issues、离线编译0错误；正式代码/架构/Unity/Console见M交付及原始候选02检查。独立实跑、视频scan/inspect、迟到结果、完整重启、旧报告、资源清理与用户档恢复，以[独立验收计划](../acceptance/PLAN.md)、R后续正式报告及[M交付](../DELIVERY.md)为准，A不自行宣布通过。

DEFECTS中的A01（Boss旧模板）、A02（仅两关按钮）、A03（嵌套Title冲突）**修复均已进入候选02，待R动态复验**。A03原生修复后row/page Metadata分别9/9、24/24，原失败与精确修复证据保留；结构成功不代替实际列表验收。早期72检查未证明Boss技能，已被78专项补证替代，原失败不抹除。当前自然第四章60330及061/028/029/031的受阻/签收归M/R，不以A能力结果替代连续章节完成。

新增独立缺陷A04：R在自然六人合法4/1/1部署下取得101003真实负局1/3，结算后因查询尚未派发60543抛错，结果页被阻断。原负局/无通关/无奖励及原Play异常保留，不改写为通过；[最小退修](settlement/README.md)只使用已派发任务集合可选查询，已完成静态/离线编译，待M集中合入下一候选与R动态复验。它不在候选02内。
