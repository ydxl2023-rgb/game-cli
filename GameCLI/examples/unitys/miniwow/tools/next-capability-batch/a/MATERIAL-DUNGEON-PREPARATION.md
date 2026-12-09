# 材料副本与税金：已查接口与未决边界

2026-12-06，A补查；仅原方法/配置/资源准备，没有新增C业务、源表、存档或钱包。原始方法哈希、完整201001/事件1/怪物组和资源存在性在`material-dungeon-source-preparation.json`。

原`UIExploreMapView.CreateRandomBossCom`以`AdventureRandomBossMeta.id`为事件实例键，`defId`查`TbAdventureRandomEvent`、`RandomEventBossEffect.BattleId`查战斗；`status==2`点击手领，其他状态开原`Level/BossEntrancePage`。普通事件1指向201001，图标`ui://Level/expl_icon_45`。`AdventureRandomBossMeta`实际仅id/defId/status/x/y，**没有到期时间**。`LevelProxy.OnAdventureRandomEventCreateNotice/RemoveNotice`由服务器通知维护实例字典；客户端材料不足以推导本地发现率、定时移除或自动到期规则。

`UIBossEntranceView.OnInitialize`的真实按钮先核对事件仍在字典、已集结状态、余额及实际部署；`OnShow`携CfgBattle和真实eventId，倍率来自`Global.RandomBossRate`，`OnClickRateList`按原Feature门槛选择倍率。`HeroProxy.GroupMatchRequest(areaID,battleID,eventID,rate)`要求部署人数大于2；成功回包提供GroupBattleId/GroupAreaId/PartyActionCharges/groupMap。`DissolveGroup`由服务端回包清分组并更新英雄status；客户端没有证明退不退号角，不能据按钮预检推断扣费提交时点。

201001实际为`map_11`，5波Normal/Normal/NormalAndElite/Elite/Elite，普通池10013、精英池20013，**BossMonster为空**，`MonsterShow90001`只给入口预览。Reward为空；RewardPreview的Num在原`OnRenderItem`中除100显示百分比，不能直接发为奖励数量。BattleDrop1007×3、Normal Drop1001×1、Elite Drop2001×1均需权威Drop内容或批准方案。原票价83008×1能够由表直接确定，随机波次数量与分路、取消/失败退款、未知掉落裁剪仍待定。

原材质/模型皮肤：30085～30091和预览90001均沿已有七种基础怪物皮肤；其中moster_4_chailangren在A固定关完整池中已完成同版CDN恢复与原生安装输入准备，余六皮肤已经有目标Skeleton资产。是否已在正式Unity实际导入与绑定应看M/R证据；该资源清单本身不证明201001可运行。原场景的`extracted-resources/assets/data/models/room/map_11.prefab.json`及对应_serialized bin存在；目标现为map_0，本次不以旧场景冒充map_11。

`DungeonProxy.FinishGroupBattles`回包分别提供heroGold、heroReward每人的tax/items、HP/EXP等；固定通关只在ack.fixBoss&&ack.win写passedFixBoss，随机模式另开`RandomGroupBattleOverviewPage`。因此随机结果不能通过固定通关集合或固定首奖收据假装实现，仍应接同一个FightReport/Runtime和HomeVillage聚合，并明确模式/事件实例身份。

`BuildingHeroStateGotoTax.Check`读取本人税包或taxGold；`OnEnter`前往原TaxPoint1/2之一，实际到达后TaxProcess延迟提交`TaxProxy.RequestSubmitItem(heroId)`并清本人税包。OnBreak停止移动和timer，OnExit停timer。原TaxPoint节点的研究证据在`tools/town/inspection.json`、`tools/main-scene/scene.json`；应由现Home序列化引用接入，不能照搬原作GameObject.Find。

`TaxProxy`分别有taxGold、RequestSubmitItem、RequestReceiveTax、RequestDailyReport、TaxUpdateNotice。提交回包含heroId/gold，余额notice赋taxGold，领取回包清税余额并返回items。客户端没有权威税率、金币分账或服务端幂等事务实现；现产品必须在已有HomeVillage单次Commit、原收据和完整恢复边界内落实，不能另建税金钱包/存档框架。这些原接口与合法场景资源已可准备；没有经济方案答复前不写C新业务，也不宣称061/自然第四至六章可收口。
