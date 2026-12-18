# 地区开放与返回

对照原始 tbbattlearea.UnlockNeedCondition、NeedServerOpenDay 和 propExplore / ExploreAreaConfig。两个条件同时满足才可解锁。

|地区|前置首通|北京自然日|本批终关|主线切入|
|---|---|---|---|---|
|6 灰烬矿脊|105030|3|106030|本批从 106016 后继续|
|7 风暴海岸|106030|4|107040|43-5|
|8 赤沙荒原|107040|5|108040|48-7|
|9 冰霜高地|108040|7|109040|53-7|
|10 巨魔台地|109040|10|110040|58-7|
|11 月影废墟|110040|15|无|63-7|

ExploreEntity.Area.cs 的 InitializeAreas 仅在缺失时初始化 createdDayTicks。AreaDayStart 按 ExploreHornSetting[1] 的 UTC+8 取零时。最早资格为该零时加所需日数减一天，同时必须已有对应终关首通。RefreshAreaUnlocks 检查两项后扩展已解锁集合。区域选择和实际浏览分离，ExploreSystem.OnAreaCovered 在云层期间关闭大地图并派发 ExploreAreaSelected，BattleSystem.RefreshEntry 按当前地区取首个未通或末关，UIBattleEntry.InvalidateStages 切区清旧列表。关闭大地图本身不提交选择。

地区 11 没有固定入口。UIBattleEntry.InvalidateArea 清引导键、隐藏固定按钮并将 displayedStage 归零，BattleSystem.OnStage 收到零值时仅显示不可用。重新选回有固定入口的地区会重新打开按钮。此处为源码判断，实际切区、日期资格、完整重启及返回证据以 [验收记录](ACCEPTANCE.md) 为准。

