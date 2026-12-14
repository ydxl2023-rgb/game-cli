# 第一轮集中修复 · 非地图页面引导

基于 independent/round01.md 第 1 组。原始资源与页面归属不变，沿用 MiniwowRecruitSetup.BindGuide 的原生 UITaskGuideFinger、非交互图形和按钮事件。检查 SyncScrollRect.Add/Remove，移除时先 Unref、帧末才 Destroy，不能用同帧 siblingIndex 推算新行。行索引取已过滤、已排序的展示序列，运行中调用 TaskGuideTarget.BindKey，Unref 时置空。静态键用原始大小写。组件只观察按钮，成功结算仍由各真实玩法提交。

|原调用与表中路径|现有交互与限制|
|---|---|
|UIMainTabsCom 对 Tabs/0 打开 Hero/DeployHeroPage，UIDeployHeroView 的 deployBtn|Home.xlsx Entries 402 Heroes → UIHome/Entry402/OpenClick，HomeSystem.OnHeroEntry → UIHero.DeployClick → ReqHeroDeploy。其他未实现主页入口不注册。|
|UIHeroCallMainView firstCallBtn、againCallBtn|UIRecruitCall.DrawClick 与 AgainClick 分别 Call(false) 与 Call(true)，显示由实际 continuation 决定。|
|UIConsumableShopView 的 panel/upgradeBtn|UIInn 和 UIHospital 各自实际 UpgradeAvailable/UpgradeClick。材料仍由原服务列表第一行选择，旅店旧 CraftClick 整体未激活。|
|UITradeMarketView.OnRenderMaterialItem 取 filterMaterials[index] 和 BuyBtn|UIShop 取 ShopEntity.GetOffers 的排序后位置。首档 77011 位于 0，77001 位于 1；UIShopOffer.SelectClick 调用原 ReqShopSelect。只把表中大小写匹配的主线 SellItems/0/BuyBtn、SellItems/1/BuyBtn 列为本次接入。|
|UIEquipmentShopView 的 panel/upgradeBtn、recommendCom，UIShopPaperCom.Refresh 的 paperList/2 与 /3|UIBlacksmith.UpgradeClick、RecommendClick；UIBlacksmithEntry.SelectClick 仅图纸页按 MatchesRecipe 筛选后的序号注册。库存页不借用图纸键。|
|UIForgeView.OnClickForgeBtn，UIForgeFinishView 单件 com → UIEquipmentDetailCom.OnClickDealBtn|UIBlacksmithConfirm.ConfirmClick 只在 Forge 模式启用；UIBlacksmith.DetailTrade 只在单件实际结果和对应实例匹配时启用，普通库存详情不接管。|
|heroCom/heroList/0/dealBtn、UIEquipmentDealView 的 dealList/0/dealBtn|UIBlacksmithHero.DealClick 使用 RefreshHeroes 排序后位置，UIDealItem.DealButton 使用 RefreshDealRow 位置，禁用或遮挡时不能宣称点击成功。|

MiniwowPageGuideTargetsSetup 在 Editor 原生隔离加载并保存，原预制身份不变。主操作者 evidence/pages1-True.json、pages1-False.json 对 10 个预制、14 处实际按钮完成预演与应用，检查到 UIBlacksmith 嵌套的图纸、英雄、交易按钮及结果按钮。已有 UIShopOffer 改为按行绑定。动态键初始禁用，统计时需结合运行时注册，不应从预制空键直接推断漏配。以上只记录静态集成与原生应用，实际点击和完整自然链以独立复验为准。
