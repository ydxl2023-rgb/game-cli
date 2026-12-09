# 下一能力批次交付记录

2026-12-06。本批由M集成、A/B隔离实现、R独立验收，已交付已明确规则的能力增量与C原始资源准备。功能/UI/代码结果分别见[独立验收](acceptance/REPORT.md)、[原始运行索引](acceptance/RUN-INDEX.json)及[最终交接](acceptance/FINAL-HANDOFF.json)。自然第四至六章、MW-061/028/029/031未通过；桌面Inspector目视仍incomplete。没有执行Git提交、推送或发布。

## 实现范围与依据

|能力|实际实现|依据、差异和独立验收边界|
|---|---|---|
|A：固定关卡与列表|101003/101004原配置、怪物/50003/50004、8000001三击/63%/吸血、map_0与首通奖励；原VList/SyncScrollRect配置行替代固定两关入口|沿已批准固定v3最小确定编队、RegularRewardPolicy=0；原Drop1003/1004未知项未恢复。未复制101002报告、未写关卡ID专用规则。78/78为开发离线检查，R真实战斗结论另列。|
|A/B：随机目标|通用SkillRandomTargets配置，138初星1380101随机至多3个活敌、65%伤害；效果选择冻结在原战报|原客户端消费服务器目标，服务器PRNG缺失；本地仅从已有attempt身份派生局部流，复用LCG，无新增持久seed、不触招募流；换位保持场次身份。|
|B：英雄激活奖励|原30138→HeroActiveEffect138及30127等参数沿HomeVillage统一奖励候选/Commit，归属、重复碎片、任务收据、pending展示同步；独立原获得页与未确认恢复|不把AutoUse留库存冒称拥有；不增加regularCount、不自动部署；保留首抽原0→1自动部署修复。138原初星只开1380101，未提前开2/3星；初始钱包0，不添加无授权50万。|
|B：人数观察|HeroEquipmentLevel读取唯一真实装备英雄；EquipHeroTimes读取合法当前部署居民，分别接60540/60755目标6/7和60754目标7；既有容量6/7沿用|不混用归属、装备、部署与累计招募。服务器累计口径未取得，当前部署解释依据原后续“雇佣8个英雄入驻村庄”消费者及既有机制，限制见B机制记录。|
|D：对话与连续配置|60432原铁匠3036、60644原狮鹫3041；真实Active任务与RequiredBuildingLevel决定对话优先，60002经营与对话只有一个导航所有者；原章4→5→6数组与奖励连接|最后一句确认才完成，手领奖励独立；不按任务ID写分支。76001铜锭补原HomeBuildingItem和已有奖励图映射，新增启用章节奖励预检，不另造奖励框架。|
|C：源码/资源/接口准备|原事件id/defId/status、原地图入口、201001五波/map_11、真实回村TaxPoint及税页/报告消费链，归属Explore/BattleEntry/FightRuntime/HomeVillage；同版五原包/13节点/4网格/材质/纹理/shader输入已补齐，七皮肤/Play/特效可复用|正式没有map_11/rm5及C怪物身份接线，Home原税点没有业务序列化引用；资源准备不是运行就绪。发现、号角取消/失败策略、随机波次分配、收益分账/税率、未知掉落裁剪仍待定，未落新业务方案，061不通过。|

实施契约见[CONTRACTS](CONTRACTS.md)；原实际方法/调用链、目标重载、提交与清理见[MECHANISMS](MECHANISMS.md)、[A](a/MECHANISMS.md)、[B](b/MECHANISMS.md)、[C准备](C-PREPARATION.md)。development源漂移仍stale（559索引、196变化），相关旧结论先纠正，未仅刷新哈希，未声称全量原源码审阅。

## 已取得的独立运行结果

|结果|真实输入和证据|
|---|---|
|D自然前缀通过|候选02的20261206-101430-party-natural-prefix。合法第三章自然档实际5英雄；真实修铁匠、手领10010、3036中断/完整重启/最终确认、60432手领30铜锭/15微光、重复不重发、奖励自然清理后原Play Console0及完整重启。录像scan及奖励9.8–14.5秒inspect确认原纹理和自然消失。|
|第6名合法127取得|同候选同自然前缀，原5哨实际抽139/143/143/139/127；前四各转10碎片，regularCount3→8、哨5→0、归属5→6，部署仍原4人。未选择seed、补资源、扩池或加保底；本次命中不构成有限哨子的保证。|
|60644第二对话参数通过|early-d-01中声明独立fixture，原3041与60004真实导航、中断/完整重启、末句完成、手领/重复、普通招募入口恢复通过。其配置数组实际属章5。仅在精确差异确认后复用，不作为自然第五章通过。|
|B奖励事务12项通过|候选02，20261206-101956-party-detached。未拥有/已拥有、30127/30138、重复收据、混合奖励、错误/溢出与队首确认等独立事务结果由R保留；这部分detached能力输入不冒充自然60753进度。|
|B激活UI/恢复通过|20261206-102555-party-activation-ui。真实60753领奖事务新增138、初星1/原模型/锁技能展示、30138不留库存、regularCount不变、不自动部署；未确认字节完整Stop/Play恢复，再确认和再次重启不重发；金币奖励自然清理后原Play Console0。前两次观察器Vector3序列化失败保留为工具无效运行，不计产品通过。|
|B装备6通过|20261206-103052-party-equipment。最后127真实交易使60540装备人数5→6；个人钱包-113、铁匠待收+113、玩家道具不变，重复Sell不重发，完整重启保持。该能力输入与自然材料/资金来源分别注明。|
|B装备7成功/不足通过|20261206-103510-party-equipment与20261206-104626-party-equipment-insufficient。两组独立结果均passed，初始装备/前置明确declared，最终加入与交易actual；不是自然章节或自然138收入证据。不足钱包、取消/重启和完整恢复按R原始账本保存。|
|B随机目标/集结取消通过|20261206-105302-party-random-targets。真实七人集结生成138原3目标报告，实际活敌1因此命中1；同一真实attempt双解析相等且live不变。脱离live五敌参数1/3分别选[-1]与[-1,-3,-2]，各为互异活敌且顺序冻结，明确不是生产波次自然战斗。原生Back无通关/奖励，完整重启、原Play Console0及7值恢复。|
|B实际Swap/原3目标执行通过|20261206-121506，真实MemberClick/SwapClick射线换位，live swapped.report保留原attempt。10100301 round1的1380101面对3活敌命中[-8,-10,-9]，原位live仅1目标；不是脱离live参数。RepeatCapturedResolution与换位报告精确一致，live不变。实际取消/完整重启无通关或奖励，模型/粒子实际出发播放在05另行验证。|
|B实际138技能播放与房间标题通过|05的20261206-124523-party-fixed-boundaries：138实际hero_20038、2003801源火系/3弹道，原HitTimes .533后逐目标消费；normal→speed2保持同一冻结报告。两关三路房间名各为3.碎石坡/4.林间岔路。172个外部原帧样本、真实Text/原图/录像scan与定向inspect共同验证；短跑取消不替代03完整通关。|
|A旧报告/重复/迟到/失败清理通过|05的20261206-125300-party-fixed-boundaries：实际A→B后旧A及已存在结算/集结收据拒绝且aggregate精确不变；四报告按生产SerializeObject→Parse保留旧format3/4和新5原字段/数值/版本，CanonicalCapture一致。单101004模型声明故障→清理→立即新场Back；中途Return→新B后旧完成/关闭/加载回调均不改新owner，完整重启/原Play错误0。初次内存Single/Double工具误判保留，不计产品失败。|
|B获得页加载失败/迟到恢复通过|05的20261206-130859-party-reward-lifecycle：真实60753后声明null资源，归属/收据/钱/pending保留、Home恢复、loadingMap清；正常恢复页面并原生确认、完整重启不重发。另一组持有加载→正常Return→交付真实迟到资源，不重建页；Home重进恢复pending、确认/自然清理/原Play错误0。仅声明注入的单条Unable to load UI resource原始错误单列保留。|
|B双pending优先级/号角清理通过|05的20261206-131535-party-reward-priority：paid Call先显示，原生ResultClose不再收费，关主Call后同Play显示pending138；Horn60112 Active/未领奖，原视频自然结束→AutoClaim原10金币/receipt60112→同Play显示pending138，regularCount8不变、确认后重启不重发。组合明确为声明fixture。132205同类Horn另补自然奖励清理：tracked7/rootChildren9→tracked0/rootChildren2、播放false/queue0后原Play立即错误0；7.7–10.5秒inspect见金币自然消失。已有间接事件链有效，无新增产品补丁。|
|A实际101003/101004合法通关与A04关闭|候选03，20261206-110334-party-natural-fixed-battle→111052-party-natural-fixed-battle。同实际负局后typed字节继续，真实FastClick均衡2/2/2，两关分别三路全胜、原总结果/回城/完整重启Console0；未注入装备、个人钱包或资源。101003首奖83008×1/70008×100，101004首奖83003×1/70008×100，真实创建/最终报告各91个有序HP效果的身份/HP账本独立通过，公式/技能由另一v3审计分开检查。本行不代签全部重复/迟到/旧档/倍速边界或自然章节。|
|A05同Play后派发两参数通过|候选04，20261206-114628/115139两组任务章界fixture分别真实手领60435/60644。原实际passed/assemblies不改，60543/60756新章派发当下即Completed/progress1；重复TaskChanged两次aggregate/tasks精确不变、原奖励自然清理Console0、完整重启/候选零漂移/恢复7值通过。只证明参数化观察，不代自然章。|
|D真实101003→升级3前置贯通|候选04，20261206-120837-party-natural-upgrade，未经修改的实际101004末档659359…继续。原生LeaderPlate/UpgradeClick支付玩家金币3000，村庄2→3/容量6→7，英雄钱包/装备待收/其他道具/收据/通关/集结/部署/归属均不变；动画自然结束、回村/完整重启Console0，60330仍Active，7值恢复。|

上述原始run均位于`client/Library/GameCLI/MultiPartyBattle/acceptance/`，具体完整名称/候选/输入/媒体哈希由RUN-INDEX及R报告定位。功能/UI缺陷均已按候选精确差异复验关闭，原失败不覆盖。桌面Inspector原生Selection/Repaint、Metadata类型/GlobalObjectId/引用与GUID已核，目视仍incomplete：标准computer-use import被可信RPC模块目录限制拒绝，未修改信任或绕过；不以引用检查替代Inspector目视。文中Console0口径为error查询0，预期故障注入与工具失败按原始记录单列。

## 自然位置、合法来源与账本

候选02合法连续档实际停在**第四章60330 Active**，未伪造副本事件、税金或跳任务。自然续档为`20261206-101430-party-natural-prefix/natural-prefix-final-natural-preferences.json`，SHA256 `ecc3fb76ca167cb2d410605e6d5fc7599e0e16f1e18ce0152752cc47aabb3dfc`，syntheticGameplayFields为空。拥有125/127/129/133/139/143，regularCount8；它是测试自然链续档，绝非用户原档恢复源。

候选03继续的合法实际战斗末档为`20261206-111052-party-natural-fixed-battle/actual-stage101004-postbattle-natural-preferences.json`，SHA256 `6593592c8514c43e3b117d38dc7e07c7cb1468064b2a363d0bf7dfe017674db4`；101003检查点SHA256 `9690baa82b3454eb5e9998e1ce8c224ee260406bc45525c7c083928067cf0bf3`。它们的syntheticGameplayFields均为空，仍在60330，跨候选失败修复续跑不拼接成一次最终自然章节通过。

候选04在该真实原字节后完成升级3，实际升级后typed SHA256 `f7aa11e1a4a918a0eb71ea3eff9c6c99b4113effbb496c5f9832bf498fc28597`，原始run `20261206-120837-party-natural-upgrade`。它仍是测试自然链续档，用户结束恢复源始终独立保护目录，不拿它覆盖原用户进度。

|来源/事务|各自记账与限制|
|---|---|
|真实修铁匠|玩家金币21010→19910，建筑0→1，不预发材料；10010另行手领微光10/训练物100。|
|60432原奖励|铜锭+30、微光+15，最终铜30/微光25；收据唯一，不预发60437。|
|后续材料已证原配置|60437另奖铜30/微光15；7配方需要铜84/微光35，差24铜可沿既有真实6011商品每铜10金币购买；未把三奖合成初始库存或称无限来源。|
|第6名127|仅沿已有5哨真实抽到；405需实际集市入口、12004属限时店、411要求村庄5级，均未当当前随意补给。|
|第7名138|60753原AutoUse能力已通；自然任务尚未走到。初始个人钱包0，后续装备资金不能由无授权赠款填平，真实收益依赖未决C。|
|升级3|60543集结101003不代替通关。现已以真实101003胜利和原生3000玩家金币支付实际贯通村庄3/容量7；058旧夹具仅复用未改边界，不代自然资格，也不代60651所在第五章通过。|

玩家金币、英雄个人钱包、铁匠待收、税金和事件奖励分别记账。能力夹具和原有6/7容量专项只证明对应机制，不填补自然经济链。

## 候选、检查和保护

当前候选05：`client/Library/GameCLI/MultiPartyBattle/next-capability-candidate-05/manifest.json`，6225文件，SHA256 **`88cf811791cf0d308dedf3128b9e79ed94f515ff0ec810df18a150f4cbd7c197`**。能力原候选02 SHA256 `c55ff357a5b3bbc4c7e1e1b9fb71e30a90c27ceb2ffe1e732360ecef0fa87996`；退修03 SHA256 `d8e7afe9f69d3df1101142813893a5a8e6df9d166a2b70cc0c74c0f338b9b36a`；退修04 SHA256 `ccd2ea655262e1df631048d65612786196f871aee8c99278df6534c411d9b727`，均6225文件。[candidate02-to03](candidate02-to03.json)保留精确6文件差异及原生仅两RectTransform字节证明；[candidate03-to04](candidate03-to04.json)仅BattleEntrySystem一文件；[candidate04-to05](candidate04-to05.json)仅FightRuntime/UIFight两处名称传参文件、22个相关方法原字节一致，无新增/删除、配置或资源改变。manifest含逐文件源码、源表/正式导出、资源/meta、Packages与ProjectSettings哈希。HEAD保持`4eee5f46c3b1438ba9f0938dac67cf5c868e773e`；已有首抽13行修复及AD01–AD07独立7/7纳入开工基线，两个ExecuteRecruitCall重载保持基线方法体一致，见[first-call-baseline-preservation](first-call-baseline-preservation.json)。

[baseline-to05](baseline-to05.json)以开工时含用户未提交修复的6120文件为基线：49文件改变、105新增、0删除，LocalPackages/Packages/ProjectSettings均0变更。此清单覆盖正式代码/配置/资源，不把tools文档和忽略的存档/录像缓存假装已纳入正式资产manifest。

当前全项目oathx-code/12（155手写运行时文件）和oathx-architecture/1（202文件/11系统）通过，原始结果`client/Library/GameCLI/NextCapabilityBatch/{code,architecture}-candidate05.json`；Unity成功编译`integration/20261206-122733-148642.json`、保存`20261206-123027-315646.json`、Console0 `20261206-123027-714800.json`。代码为0 error、7条review已人工逐项核对，架构0 issue；人工职责、状态必要性、提示核对及报告SHA见[REVIEW](REVIEW.md)。静态覆盖排除、反射/生成/第三方路径、非Editor构建与UI动态限制不被passed覆盖。git diff --check通过；初次编译CLI取消和过早读取仍在运行快照的工具失败保留，未计通过。

初始用户恢复内容锚点为本轮实时捕获的`client/Library/GameCLI/NextCapabilityBatch/20261206-0857-current-user-protection/protection.json`，业务档SHA256 `d37db8c7ca010e5355766d0268967e47b60b7f5adfb1f06f295cc37234f219be`；完整native namespace共7值，SHA256 **`7258e8615d9ae43871bf7179848094944533d258164023a324cf747f608b5eef`**。最初运行态/typed证据在0900目录；每次测试重新捕获当时最新状态，双备份、哈希及输入分离，恢复源按各run收据记录，不用自然测试续档或历史S0。

最终实际恢复源为`client/Library/GameCLI/NextCapabilityBatch/20261206-1321-r-horn-cleanup-current-user-protection/protection.json`。R在2026-12-06 13:26:50（UTC+8）只读终检：最新捕获与初始7值逐项全等，正常Return/Runtime归零/引擎session缓存Save/typed Restore/Fingerprint/Stop后，完整7值精确恢复、双备份校验、无活动backup，Editor Stopped且无Play转换、Console error0；候选05全部6225文件零漂移。原始[FINAL-HANDOFF](acceptance/FINAL-HANDOFF.json)保存status/Console/来源/哈希，结束后没有再次Play。

集中退修见[CANDIDATE03-REPAIR](CANDIDATE03-REPAIR.md)：A结算查询、B获得页锚点、新请求统一ReqRecruitCloseHeroReward并归主UI三项入03，后派发进度重放入04，冻结关卡房间名称入05；原声明位置补丁已被统一命名/位置补丁取代，不重复应用。R独占期间保持候选冻结，按精确差异复验。产品缺陷及原失败证据见[DEFECTS](DEFECTS.md)。原机制/素材开发清单见[A索引](a/FINAL-DELIVERY-INDEX.md)、[B索引](b/FINAL-DELIVERY-INDEX.md)、[C资源输入](a/MATERIAL-DUNGEON-RESOURCE-INPUTS.md)及各自哈希清单；C原始输入inventory SHA256 `fedbe1a80a085860e80de82fc89c2dadbb18e61eeaba0539464f0bb4136ba3a2`。

任务数据库最新check仍63项、无missing/changed/dangling。058/027/059/060/062/063保持done；061/028/029为in_progress，031为planned。本轮没有用能力通过更新自然章节done；031真正新档连续前六章条件未满足。

最终只追加进度notes，未改状态/定义；原始before/after为`client/Library/GameCLI/NextCapabilityBatch/database-final-progress.json`，最新check/get/ready为同目录`database-final-*.json`。[final-integrity](final-integrity.json)再次只读核对全部6225正式文件零漂移、HEAD未变、R三份最终报告哈希相符及工单状态保留，交回后无Unity操作。独立索引收录33个原始run（含失败、无效与partial记录）和39段scan，逐项判定以R矩阵为准。

R最终REPORT SHA256 `7c354e65ae2ff6b6b7d601969f9bb5fad8391981ca447e37a59d8066945eac04`；RUN-INDEX SHA256 `7416ed59359f6b494894d085910e79686ee7f6817c94c3d75b4fcf3cf2bb05f6`；FINAL-HANDOFF SHA256 `0f73a45ead8189eaf9903822e32f51e488601d830031812ac87395a9bb003f3d`。development仍stale559/196，已修正实际涉及的旧结论，未仅刷新基线或声称全量源码审阅。

原始存档、CLI日志、录屏和分析缓存保留本地忽略目录，不声称已随Git交付。正式源码/Excel/资产meta和必要工具留工作区，未提交。
