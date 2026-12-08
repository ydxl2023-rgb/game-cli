# MW-032 integration contract

M owns Excel, generated output, shared persistence and Unity operations. A's staged runtime reads only formally exported Config.Excel tables.

## propExplore.xlsx / ExploreLevel sheet

|Field|Type|Meaning|
|---|---|---|
|ID|int|Original CfgAdventureRandomEventLevel.ID|
|AreaID|int|Original AreaId|
|Level|int|Original Level, separate from hero level|
|NextID|int|Actual next configuration ID; 0 only at the original final row|
|CostItemID|int|Current row UpgradeNeed.Id|
|CostAmount|int|Current row UpgradeNeed.Num|
|QualityWeights|List<int>|Original Weight, position is original quality ID 0..4|
|RewardItemIDs|List<int>|This row Reward.Id, paid when entering this row|
|RewardAmounts|List<int>|Corresponding exact Reward.Num|
|AllowUpgrade|bool|Product stage support; true only when this batch supports entering its next row|

Rows: ID1 area1 level1 next2 cost83003×1 weights[100,0,0,0,0] rewards[] AllowUpgrade=true; ID2 area1 level2 next3 cost83003×1 weights[20,80,0,0,0] rewards70008×50 AllowUpgrade=false; ID3 area1 level3 next0 cost83003×1 weights[0,0,100,0,0] rewards70008×50 AllowUpgrade=false. Row2 remains genuine level2, next3 remains visible. Unsupported level3 is rejected before any debit; do not label level2 as the original maximum.

HomeVillageEntity.UpgradeExploreLevel(ExploreEntity explore,int areaId,int expectedCurrentId): Snapshot → explore.UpgradeLevel → Commit only Applied. ExploreSave.areaLevels is an optional Dictionary<int,int>; absence means the area's lowest original level, and reading old saves never creates a new write.

## propCommonText.xlsx additions

Keep stable NumID allocation with M. Required aliases / Context:

|ID|Context|
|---|---|
|TEXT_EXPLORE_LEVEL_TITLE|探索等级|
|TEXT_EXPLORE_LEVEL_AREA|新生平原|
|TEXT_EXPLORE_LEVEL_CURRENT|当前等级|
|TEXT_EXPLORE_LEVEL_NEXT|下级等级|
|TEXT_EXPLORE_LEVEL_COST|{0}/{1}|
|TEXT_EXPLORE_LEVEL_UPGRADE|升级|
|TEXT_EXPLORE_LEVEL_LIMIT|本阶段暂未开放更高探索等级|
|TEXT_EXPLORE_LEVEL_MAX|已经升级到最高等级|
|TEXT_EXPLORE_LEVEL_INSUFFICIENT|探索升级道具不足|
|TEXT_EXPLORE_LEVEL_CHANGED|探索等级已变化，请重试|
|TEXT_EXPLORE_LEVEL_SUCCESS|探索等级提升|
|TEXT_EXPLORE_LEVEL_PROBABILITY|{0:F1}%|
|TEXT_EXPLORE_LEVEL_QUALITY_NEW|新解锁|
|TEXT_EXPLORE_LEVEL_QUALITY_UP|概率提升|
|TEXT_EXPLORE_LEVEL_REWARD|获得奖励|
|TEXT_EXPLORE_LEVEL_QUANTITY|{0}|
|TEXT_EXPLORE_LEVEL_FORMAT|{0}|
|TEXT_EXPLORE_LEVEL_QUALITY_0|普通|
|TEXT_EXPLORE_LEVEL_QUALITY_1|绿色|
|TEXT_EXPLORE_LEVEL_QUALITY_2|蓝色|
|TEXT_EXPLORE_LEVEL_QUALITY_3|紫色|
|TEXT_EXPLORE_LEVEL_QUALITY_4|橙色|

Area name can instead reference the existing correct alias from BattleEntry; prefer reuse. Fixed prefab captions are authored as original text; listed captions are localization input, not extra Entity state. Dynamic statuses use CommonText.

## Map entry

ReqExploreLevelOpen : UIRequestEvent has areaId. Original ExploreLevelBtn sends areaId from displayed map configuration. The current level caption projects ExploreEntity.ReadLevel(village.Snapshot(), areaId).Level and must refresh after HomeVillageChanged. Opening the level page leaves the map visible; closing the level popup returns to map. Closing map/session also closes level/tips owned popups.

## Pending source gaps

Gathering per-event output quantities and random dungeon discovery opportunity timing are server-only in recovered client. Do not implement proposed outputs or general weighted discovery until M supplies the explicit human decision. Existing approved first ordinary dungeon and introductory herb adaptation remain unchanged meanwhile.

M subsequently supplied explicit user approval for exactly those two differences. ExploreDispatchEvent requires RewardItemID/RewardAmount; ExploreRandomEvent requires Quality. Source methods do not become original server-drop evidence because a local difference was approved.

## Minimal original horn supply / propExplore.xlsx ExploreHornSetting sheet

Generated class ExploreHornSetting, Excel.exploreHornSettingConfig[1]. All int fields: ID=1, CostItemID=70008, CostAmount=100, DayBuyLimit=10, OnceBuyNum=1, ItemID=83008, Capacity=20, RefreshSeconds=3600, RefreshAmount=1, ResetUtcOffsetHours=8. Original input is tbglobal.AdventureRandomEventStamina; only day boundary UTC+8 and old-save initialization from current time are explicit offline decisions supplied by M/user.

ExploreSave.horn: optional ExploreHornSave, null in historical saves. This single object owns nextRefreshTicks, dayKey, purchased, and purchases HashSet<string>. M wrappers:

- bool AdvanceExploreHorn(ExploreEntity explore): Snapshot → explore.AdvanceHorn(next,DateTime.UtcNow.Ticks) → Commit only changed.
- ExploreHornStatus BuyExploreHorn(ExploreEntity explore,string purchaseId): Snapshot → explore.BuyHorn(next,purchaseId,DateTime.UtcNow.Ticks) → Commit only Applied (the clock has already been advanced by existing ExploreSystem loop before a player operation).

Original StrengthBtn on real map sends ReqExploreHornOpen (M map integration). Popup UIExploreHorn / VMExploreHorn, Bindings closeClick / buyClick. Button names CloseClick / BuyClick; page shows actual inventory/capacity, remaining daily buys, actual diamond balance/cost, and minute countdown. Reuse the original BuyStrengthPage geometry; success displays actual one-horn outcome without a second credit.

Additional CommonText aliases / Context:

|ID|Context|
|---|---|
|TEXT_EXPLORE_HORN_LIMIT|号角已达上限|
|TEXT_EXPLORE_HORN_DAILY|购买次数不足|
|TEXT_EXPLORE_HORN_CURRENCY|钻石不足|
|TEXT_EXPLORE_HORN_COST|{0}/{1}|
|TEXT_EXPLORE_HORN_CAPACITY|{0}/{1}|
|TEXT_EXPLORE_HORN_REMAINING|每日限购:{0}/{1}|
|TEXT_EXPLORE_HORN_RECOVERY|{0}分钟后，会恢复{1}个号角|
|TEXT_EXPLORE_HORN_SUCCESS|获得号角×{0}|
|TEXT_EXPLORE_HORN_REPLAY|该笔购买已完成|
