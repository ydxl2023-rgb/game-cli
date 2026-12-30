# HomeVillageSave

|字段|类型|存储位置|
|---|---|---|
| arena | ArenaSave | section.arena |
| growth | Dictionary&lt;int, HeroProgress> | section.growth |
| heroReceipts | Dictionary&lt;string, HeroReceipt> | section.heroReceipts |
| heroExperienceReceipts | Dictionary&lt;string, HeroExperienceReceipt> | section.heroExperienceReceipts |
| taskCalls | Dictionary&lt;int, long> | ledger_taskCalls |
| graveyard | GraveyardSave | section.graveyard |
| healthPoints | Dictionary&lt;int, long> | ledger_healthPoints |
| hospital | HospitalSave | section.hospital |
| inn | InnSave | section.inn |
| idle | IdleProductionSave | section.idle |
| tax | HomeTaxSave | section.tax |
| settlementLevel | int | village.settlementLevel |
| recruit | RecruitSave | section.recruit |
| deployment | BattleDeploymentSave | section.deployment |
| explore | ExploreSave | section.explore |
| blacksmith | BlacksmithSave | section.blacksmith |
| items | Dictionary&lt;int, long> | ledger_items |
| buildings | Dictionary&lt;int, int> | ledger_buildings |
| buildingUpgradeReceipts | HashSet&lt;int> | ledger_buildingUpgradeReceipts |
| settlementUpgradeReceipts | HashSet&lt;int> | ledger_settlementUpgradeReceipts |
| receipts | HashSet&lt;int> | ledger_receipts |
| heroId | int | village.heroId |
| healthPercent | int | village.healthPercent |
| heroGold | long | village.heroGold |
| heroGoldById | Dictionary&lt;int, long> | ledger_heroGoldById |
| recruitmentAcknowledged | bool | village.recruitmentAcknowledged |
| purchases | long | village.purchases |
| passedStages | HashSet&lt;int> | ledger_passedStages |
| assemblies | Dictionary&lt;int, HashSet&lt;string>> | section.assemblies |
| fightReceipts | HashSet&lt;string> | ledger_fightReceipts |
| lastFight | FightReport | village.reportId → reports |
| fixedFailureSeen | bool? | village.fixedFailureSeen |
| shopPurchases | Dictionary&lt;int, long> | ledger_shopPurchases |
| shop | ShopLedgerSave | section.shop |
| materialTrades | List&lt;ShopTradeReceipt> | section.materialTrades |
| crafts | long | village.crafts |
| recovery | HeroRecoveryPhase | village.recovery |
| healingEndTicks | long | village.healingEndTicks |
| hospitalRevenue | long | village.hospitalRevenue |
| hospitalCollections | long | village.hospitalCollections |
| innEnergyInitialized | bool | village.innEnergyInitialized |
| innMeals | long | village.innMeals |
| energyPercent | int | village.energyPercent |
| innRestEndTicks | long | village.innRestEndTicks |
| innCrafts | long | village.innCrafts |
| innRevenue | long | village.innRevenue |
| questValue | long | village.questValue |
| createdDay | long? | village.createdDay |
| daily | DailyTaskSave | section.daily |
| firstRechargePopupDay | int | village.firstRechargePopupDay |
| firstGiftStartTicks | long | village.firstGiftStartTicks |
| firstGiftDays | List&lt;int> | section.firstGiftDays |
| growthTrial | GrowthTrialSave | section.growthTrial |
| relicDraw | RelicDrawSave | section.relicDraw |
| sevenDaySign | SevenDaySignSave | section.sevenDaySign |
| statueParts | Dictionary&lt;int, int> | ledger_statueParts |
| statueRevision | long | village.statueRevision |
| statueUpgrades | long | village.statueUpgrades |
| tower | TowerSave | section.tower |
| totems | Dictionary&lt;long, TotemInstance> | section.totems |
| lastTotemId | long | village.lastTotemId |
| campaign | CampaignSave | section.campaign |
| manor | ManorSave | section.manor |
| mysticRealm | MysticRealmSave | section.mysticRealm |
