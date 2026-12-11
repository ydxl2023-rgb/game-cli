# Candidate13 独立静态配置子签

2026-12-10，独立配置验收辅助 `/root/config_acceptance13`（未参与产品实现）。复核时刻 2026-12-10T11:57:26.184674+00:00。

**子签：静态配置范围通过，未发现本范围产品缺陷。** 候选13 manifest SHA256 `1d8ad3b54733877ae42f8e39fa76d9997c43de076ea48a0f97d96b3d3ef16121`；8093 条候选文件当前逐 SHA256 全部一致。只读产品、原表、源 Excel、正式导出及代码；未启动 Editor、编译、Play 或导表，未修改产品、Excel、公共执行源或任务状态。

## 复核方法与证据边界

先读根/产品 AGENTS、产品技能、Explore acceptance、共享 development-rules、development README/CONFIGURATION、config-study/code-study 入口以及原表字段。实际读取原方法而后断言：`LevelProxy.RequestAdventureRandomEventLevelUp/AdventureRandomEventStaminaRequest/RequestAdventureRandomEventStaminaBuy/IsAreaUnlocked`，`PlayerProxy.IsMeetCondition/GetConditionDesc`，`UIExploreUpgradeLevelView.Refresh/SetUpgradeProbs`、Tips 的 ACK dropList，`ExploreSystem.ExploreHeroExecuteState.OnEnter/OnExit`，`UIBuyStrengthView.Refresh/OnClickBuyBtn/OnSecond`，`GraveyardProxy.RequestFinishRevive/RequestSpeedUpRevive/GetMaxReviveNum/GetReviveTime`，以及原 `UIGraveyardUpgradeView.OnShow`。

目标实际读 `ExploreEntity.Area/Level/RandomEvent/Dispatch/Horn` 对应消费与提交方法、`GraveyardEntity.Advance/Arrive/SpeedUp/Complete`、`UIGraveyardUpgrade.Invalidate`，并核 `GamePlugin.ReadConfigFiles/TryGetExcelFields/LoadConfigDirectory<T>` 与生成的 Config 字段。沿用正式资源名→生成配置类→Excel 字段的加载机制；本次只检验静态映射，不替代真实资源加载与事务回放。

development 源漂移检查为 `stale`（索引 559 文件，变化 196 项），原始结果保存在本次证据目录。未刷新基线，未据此声称全源码已审阅；本次结论采用已实际读的当前方法。

独立脚本 `audit.py` 使用 ZIP/XML 读取所有实际存在的数据行，忽略不可靠的 worksheet dimension；没有调用 prepare/build 机制生成预期行，也不依赖开发验证器作唯一证据。按源字段类型比对每行正式 bytes，整数/ID/顺序精确，Excel→C# single 的浮点以 float32 位值核对，未配置可选 string 的 null/空值按既有导表语义视为同一空值。另只读运行现 `verify_export.py` 交叉检查（不带 skip-resource）。

原始证据：`client/Library/GameCLI/ExploreSystem/acceptance/config-review-candidate13-r01/independent-audit.json`（完整逐项结果、逐源 SHA、资源 GUID/SHA、外部阅读依赖及副本索引），`development-verifier-crosscheck.json`（开发校验器交叉检查），`development-source-drift.json`。本报告是未冻结 acceptance 文档；不修改候选 manifest。

## 原表→Excel→正式导出

|范围|完整数量/范围|静态结论|
|---|---|---|
|大陆/地区|4 stage、20 area，每组5区|原名称、组内区域顺序、等级区间、Boss完整集合、双门槛、坐标、地图/详情/图标资源及预览映射一致|
|地区门槛文案|区域2～20共19条|按原 SceneName + BattleName +“通关”，逐原 tblanguage 还原；RequiredBossIDs/TextIDs平行一致|
|独立探索等级|193行/20区|当前UpgradeNeed、同区Level+1的NextID、行Reward、五品质Weight逐项一致；保真实80→91间断，20个各区末级无下一行|
|固定探索事件|80行，每区四类/每类20|原ID/AreaId/EventType/Weight/MonsterId与执行时间一致；非狩猎三类按本区材料各1|
|发现定义|223行|品质0/1/2/3/4分别20/34/48/61/60条；原战斗ID、成本、奖励、图标保留；仅def1/2为Available，其他221为Unsupported|
|狩猎|40001～40020共20怪物/20攻击播放|原攻击/HP/护甲、等级/列、攻击片段/命中/伤害延迟/弹道及偏移逐字段一致；Skill/DropItem空、Gold/Fame/Exp为0，未造额外奖励|
|灵魂圣所|60005、feature1041、60005001～10|原建造/升级成本、条件、时间、空Model、容量10～19一致；feature1041原60101条件；独立GraveyardSystem10013静态装配|
|号角|一行|83008，上限20；100个70008/次、每天10次、每次1、3600秒恢复1；北京时间偏移8为既有批准规则|

等级数逐区为 `3,6,6,8,8,8,11,11,11,11,11,11,11,11,11,11,11,11,11,11`。完整ID清单和各行权重总数在 JSON；实际存在总和100、1000、999，目标按当前行总和抽选，不强制整千，也不因Unsupported重归一。配置行正确不签抽样运行结果。

六本源 Excel 的19个工作表共2505条业务记录、19295个字段与正式导出比对。覆盖明细如下；记录数按非空实际键计，末行号单独列出：

|工作簿/表|记录数|字段比较|实际末行|
|---|---:|---:|---:|
|propExplore.xlsx/ExploreArea|20|400|23|
|propExplore.xlsx/ExploreStage|4|24|7|
|propExplore.xlsx/ExploreLevel|193|2123|196|
|propExplore.xlsx/ExploreRandomEvent|223|2453|226|
|propExplore.xlsx/ExploreHornSetting|1|10|4|
|propExploreDispatch.xlsx/ExploreDispatchEvent|80|640|83|
|propExploreDispatch.xlsx/ExploreDispatchSetting|1|17|4|
|propExploreDispatch.xlsx/ExploreDispatchHero|7|35|10|
|propFight.xlsx/FightModel|70|2100|73|
|propFight.xlsx/FightPlay|41|1025|44|
|propFight.xlsx/FightRule|6|108|9|
|propHomeBuilding.xlsx/HomeBuilding|4|28|7|
|propHomeBuilding.xlsx/HomeBuildingLevel|412|4944|415|
|propHomeBuilding.xlsx/HomeBuildingCost|412|1648|415|
|propHomeBuilding.xlsx/HomeBuildingCondition|52|312|55|
|propHomeBuilding.xlsx/HomeGraveyardSetting|1|4|4|
|propHomeBuilding.xlsx/HomeBuildingItem|58|638|61|
|propFunctionSystem.xlsx/FunctionSystem|13|65|16|
|propCommonText.xlsx/CommonText|907|2721|936|

## 参数与批准差异

原 `ExploreHeroExecuteState` 将 AdventureEventExecuteTime 加到毫秒 CurrentTime 并在 OnExit 停计时器；目标按秒乘 TicksPerSecond。狩猎/采矿/钓鱼/采药分别 **3 / 2.499 / 7.267 / 1.599秒**，没有把原值当秒。

原三采集实际材料按区域 RewardPreview + tbitem 核对。采集每次各1是本产品明确批准规则；地区6～20确实重复第6档材料，不造第7档。原 `tbadventureyield` 21行内111/166/218只作不误用的外部研究反证，未用于单次掉落。目标当前结算只对实际RewardItemID/RewardAmount入账，狩猎事件RewardItemID/Amount为0。

手动升级目标扣当前配置成本并发下一行Reward，与已批准方案一致；原客户端ACK有current/next/dropList，服务端原权威结算实现不可由此恢复。60756/60432分别保既有等级/发现任务资格，不新增探索经验或 `ExploreProgress` 领奖。原ExploreProgress字段没有据本次资料新装业务消费者。

地区保存创建首日1、北京时间午夜推进、缺起点旧档仅初始化一次是批准本地日界；它不等于原服ServerDay。PassedBoss与天数分别判断，选择地区不代替解锁集合。这里只签配置/静态消费，不签自然门槛达成。

圣所10秒/100%最大实际HP、免费普通复活及81玩家金币70001加速为明确批准效果；原字段CdSec/HP/PeopleNum与目标参数一致。目标按截止Ticks、最大HP百分比向上取整封顶并在同收据事务扣玩家items；未运行验证支付、复活、路点、队列、反馈或竞态。狩猎仍使用既有获批v3规则101004，这不是原服务端公式。

## 本轮caption与旧文案/翻译

只新增 `TEXT_GRAVEYARD_REVIVE_TIME_CAPTION / 92130303 / 复活耗时（秒）`；既有prefab的静态StatCaption已是该文字，数值仍由 `current.ReviveSeconds.ToString()` 填入Seconds。原UIGraveyardUpgradeView恰将CdSec放入hpLabel，因此该文字澄清单位，不改变恢复数值。未在本次执行翻译或回写。

**计数澄清：改caption前906条CommonText业务记录，当前907条；旧表数据实际末行935，当前936。旧“935行”只能解释为工作表末行号，不能写成935条业务记录。** 按稳定ID逐字段（非物理行号）比较，旧906条所有字段以及旧1857条Language的ID/NumID/Desc/CN/EN/CNTC/JP/KR全部原样；现1858条Language，只有新增caption一条。旧两份正式CommonText/Language bytes的906/1857条记录也逐ID全对象保持。EN/CNTC/JP/KR全部为空，无既有翻译丢失。

独立读取的原字节保护来源位于 `client/Library/GameCLI/ExploreSystem/ui-repair-development01/source-before/`，不是候选13冻结输入；已保原字节副本和以下SHA：

|原保护对象|SHA256|
|---|---|
|propCommonText.xlsx|`bee9045dcbd5f2585ffe65c9a815a355d0904d105391be482e60959d89a393be`|
|propLanguage.xlsx|`b27fc60ae5d471d198cda77a0bcb5ddcbdf07184f1ad103622755403be2a25be`|
|installed/client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes|`c2f4ff82bf6d7107041940cb89dd95ada4031a9c3ccec7fe90d621d5baa5cb42`|
|installed/client/Assets/Data/Jsons/Excels/LanguageConfig.bytes|`1ae9dd940139f6504e36b4e7b7b672bb489b816f16fa8a0769e5b94008e95b46`|

## 资源配置

开发验证器规定的194项必需资源（含对应meta）全部通过；独立重建同一194项集合后，再扫描HomeBuildingItem已有其他资源，合计212项。212项逐个验证文件、meta、有效32位GUID、SHA与候选一致；这里签的是静态引用/安装身份，不签加载、视觉、动画或交互。

额外18项均是既有HomeBuildingItem资源：6个食物图标、6个药品图标、经验/金币/哨子/号角图标各1，以及两张其他材料图标。它们不是本轮新增18个探索资产，也不与194混为同一计数。具体路径：

- `Assets/Data/Widgets/Battle/Images/big_horn.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_1.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_2.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_3.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_4.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_5.png`
- `Assets/Data/Widgets/Common/Icons/ApItem_6.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_1.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_2.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_3.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_4.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_5.png`
- `Assets/Data/Widgets/Common/Icons/HpItem_6.png`
- `Assets/Data/Widgets/Common/Icons/big_exp.png`
- `Assets/Data/Widgets/Common/Icons/big_gold.png`
- `Assets/Data/Widgets/Common/Icons/big_whistle.png`
- `Assets/Data/Widgets/Common/Icons/material_76002.png`
- `Assets/Data/Widgets/Common/Icons/material_76005.png`

## 原表SHA与未冻结阅读依赖

|原表|SHA256|候选13已冻结|
|---|---|---|
|tbbattlestage|`f784fd0e9035af552748dedf1ca7ab8577990a8e1146a25fcc6d92eec792522d`|是|
|tbbattlearea|`af384bb7d18efb76f0e442b85737b04bb90910d4bcc871e1be413f1a0bfce1da`|是|
|tbadventurerandomeventlevel|`e14423bb40e805bb649780c118a84229ba4025354e9400f414d6c8dec9c9ce16`|是|
|tbadventureevent|`cc3290bc2bd0a69d5b8832d90384784bbe78d0cb71c80f19a93a76aa8fa01271`|是|
|tbadventurerandomevent|`4cdc8651d6dd4dd962aca1ec1ac13e3dcb8913904ce3cd578f92ad5c15dc6ba1`|是|
|tbglobal|`2f5c4cecdce81447ee7fc25b226f02be0e5c4054e3fa76f156337d9aae570368`|是|
|tbbattle|`a081ce415888441b6b1d59815b005524e00bf97b0b7d4f079c08bd00971757b2`|是|
|tblanguage|`bab68ca07af5008d687e1b53e24ca14ccbd6c353f2a2c08ff0bdb72c5c4fdbc4`|是|
|tbmonster|`56baa43d17924095bd69b5c038bb72acfe9a577e39f2508c3b97f2bafeffaf3c`|是|
|tbskillplay|`04030228038541827c2e0faec5dabb0ec802c5e959e645b8d641f7b6c86b6e38`|是|
|tbbuildinglevel|`ec5cb0bb267735e70f6b992f4e8be1d0237a81f87c64840a7e3ffb20846a5a12`|是|
|tbbuilding|`bc531472d1b5a30321a1e03f1328f581889df774434cd84b28c233ee539f0d06`|是|
|tbfeatureunlock|`2e3f27639a352290a2007d12c49b5aa8a05acff1f833a41225a2a7088c57f06e`|是|
|tbitem|`23f16c6cf10d4aab341180a641de1807ace6a64a4045ede20e2cc6ef41d7ebbd`|是|
|tbadventureyield|`1b02381e5860943ba703daf7fcf26070677aef51159ae41ea1676c037c146a0b`|否，仅外部阅读副本|

未冻结的额外原方法阅读依赖也已保原字节副本（`external-read-dependencies`）及当前SHA，不擅称候选包含这些文件：

|依赖|SHA256|
|---|---|
|PlayerProxy.cs|`e6c8691c968e57d31c813cd53d75aa24cd1b1498a5917cf504de0de7e77d1c6e`|
|GraveyardProxy.cs|`b614df3283931086a1b3d0c8e5114a5c1e81a76adc28222ef007d935c72c3e53`|
|UIExploreUpgradeLevelTipsView.cs|`4542aec95eb18e953c7f9b4ceda057b29747395ce190c4a66f7788c3958cd84e`|
|UIBuyStrengthView.cs|`5c61024b2ab4e90515a58ca1cd16b3926d8319dd6d44321e1b82c14d582f138c`|

这些外部只读证据只解释配置语义；未更改冻结脚本。原表与映射本身采用候选已冻结的实际源（tbadventureyield例外已明示），外部阅读依赖是否影响最终总签交Root/R判断。

## 工具失败与未签范围

本次自有验收工具先发生XML父节点格式化空白误读为字段、把未配置string的null/空值误判不等、长路径副本Win206三类工具问题。对应 `invalid-tool-run01..04.json` 保留；只修本次Library验收脚本后重跑通过。未改产品、源Excel、导出或公共验证脚本，也未把这些工具失败计作产品缺陷。开发验证器的完整数据/194资源交叉检查通过。

**未签**：自然101012通关、自然20区解锁/全部自然通过、高级服务自然建造，所有运行UI/动态过程、真实移动/时长提交/支付/恢复/存档防重、Unity编译与Console、最终合法完整链和用户档恢复。本子签不完成MW-066/MW-041或任何任务状态；这些由独立R持有Unity后按完整矩阵验收。

最终静态结论只适用于上述8093文件候选及明示外部阅读证据。
