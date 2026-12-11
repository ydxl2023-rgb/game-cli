# 区域探索持久接口与边界

候选冻结前的实现契约。独立结果以同目录交付页及 R 同候选证据为准；本文不签运行通过。

## 唯一状态与提交

所有变化沿 `HomeVillageEntity.Snapshot → Entity规则 → Commit`，健康、本人钱包、玩家物品、服务与收据不分库。`healthPoints[heroId]` 是唯一实际整数HP，具体迁移、上限、药效及新旧反馈单位见 [HEALTH-CONTRACT.md](HEALTH-CONTRACT.md)。主英雄沿既有 `energyPercent`，其他英雄沿本人已有 dispatch.stamina；已有0值不是缺项，不能以重建派遣补满。七位当前已交付英雄使用真实Actor，最多六个未归Home的旅程；这不是新增英雄所有权或重写战斗部署。

## 地区、等级与建筑

|接口/状态|消费者与保证|
|---|---|
|`ExploreSave.currentAreaId`|当前目的地，不是解锁凭据。`TrySelectArea`仅Applied计`areaSelections`；Locked/Unavailable/AlreadySelected不累计。|
|`createdDayTicks`|村庄读档构造时一次初始化，北京午夜以UTC ticks保存；新档/缺项旧档当天为第1天，已有起点不重置。|
|`unlockedAreas`|Explore唯一解锁集合；原PassedBoss与ServerDay按AND。建筑MapId消费此集合，切回旧地区不会锁回建筑。|
|`viewedAreas`|实际小地图背景及原详情场景就绪后的view ACK，不能把选择成功代作资源已就绪。|
|`areaLevels[areaId]`|每区原193行之一的配置ID。手动升级核当前区/解锁/任务/expectedCurrentId，扣当前UpgradeNeed、发下一行实际Reward；没有探索经验。|
|`RequiredBossTextIDs`|与原RequiredBossIDs逐项平行，只用于原SceneName+BattleName+通关的条件显示，不安装或假称已交付这些固定战斗。|

当前正式固定战斗仍为101001～101004；原二区101012及后续自然章节是真实依赖。声明前置输入能验证机制和真实切区，不能改称自然101012或完整14章。医院/旅店11级61428与地区解锁的依赖方向保留。

## 世界、事件与收据

每个真正受理的新出发旅程（Departing）在同一现有事务中沿既有Guid机制自然生成一次seed，事件sequence从0开始；取消意图时更换GUID本身不生成seed。现有在途/挂接/读档不重置seed或已冻结结果；暂停取消后重新受理的新出发旅程按新旅程生成seed。不搜索seed或改权重。`dispatchId + sequence`确定一次接受事件；世界到达还核当前Home附件、冻结身份/阶段、真实Actor到终点。派遣按 `Departing → Moving → Executing → LeavingMap → Returning → Home`；主动召回与集结沿既有Recall/Suspended机制。旧附件释放后不会在下一帧重装路线，重挂才恢复持久意图。

地图接受下一事件时保存原路径、事件定义和待扣行动力；狩猎另保存真实属性/装备实例、模型/动作、v3规则/单位和有序结果。执行到期由Entity将 `eventReceipts`、行动力、实际HP、计数、三采集对应材料各1份及发现一起提交。UI只读冻结结果，不重算、不发奖。原20只狩猎怪物无金币/经验/掉落，本地不增加这些奖励。

未提交的切区/召回结果沿既有离线取消语义丢弃，已提交收据保留；不冒称原服务端延迟结算协议。原地图离开和实际世界Transfer返回完成后，其他服务/行动才获得该英雄。

## 发现与后继消费者

`randomEvents[eventId]`保存独立的defId、areaId、discoveryLevelId、坐标、状态和已付场次；升级、关页、换区及重启不重新抽取已存在实例。所有223定义、地区等级及五品质权重按原表；不把未交付品质改抽绿色或加保底。

普通/绿色沿现有已交付消费者处理集结、冻结战斗与手动领奖。定义合法但缺对应战斗内容时，`ReadRandomEventConsumer`返回Unsupported，页面明确不可消费，不伪装可打或已领取。完整搜索、其他品质战斗、Drop/税金和固定章节铺量属于后继交付；未见消费者的ExploreProgress不新建通关领奖。原三材料预览、完整列表和物品泡只显示定义及当前库存，不发预览资源。号角复用原已批准100钻/日10/上限20/3600秒/UTC+8接口。

## 灵魂圣所显式子交付

见 [灵魂圣所开发记录](graveyard/DELIVERY.md)及[原机制矩阵](graveyard/MECHANISMS.md)。`graveyard.visits[heroId]`保存visitId、队列序号、原截止、效果、支付和阶段；`graveyard.receipts`防重复恢复/扣费。普通10秒免费恢复100%当前真实最大HP；81玩家金币70001加速与完成/HP/收据同事务，截止已到先免费完成。本人币与钻石不参与加速。

死亡英雄真实到GraveyardPoint、RebirthPoints等待/复活、出场并重新参与既有行动选择；医院/旅店不会复活。页关闭不断服务，卸载只清本附件路线、泡、模型和材质，恢复后按原visitId/deadline继续。原1～10级费用、条件及容量10～19是正式配置；临时Group不冒充战斗部署槽。

## 原生投影修复契约（candidate12准备）

地图场景名与关卡名分别绑定 MapName/StageName，DetailTitle原用途保留。等级标题读取当前区；next配置不存在时隐藏升级/成本组、显示原已满级按钮，点击只显示既有MaxLevel提示。RewardPreview的Screen背景只Capture(null)一次；真实Popup父子继续原借用/还原协议。圣所“复活耗时（秒）”仅解释既有Seconds，10秒/免费全HP/81玩家金币规则及所有截止、收据保持。上述变更需同候选实际M与独立R复验，静态绑定/编译不算功能通过。

已结算战报的展示就绪不具备新集结提交权：复用lastFight/fightReceipts，只读返回，不为缺少assembly的旧格式补收据。fresh场次原ready/支付/任务不变。UpgradeVisible分组严格保原Rect局部坐标和原比例，不能以Button可受理代替实际可见。
