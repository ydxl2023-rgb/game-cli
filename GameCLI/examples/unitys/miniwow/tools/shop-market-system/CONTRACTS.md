# MW-075 商店与集市契约

## 输入与装配

- 正式源为 config/propShop.xlsx 和 propCommonText.xlsx。执行 `python -X utf8 tools/shop-market-system/configure.py --write` 可从当前供应表和已提供的素材清单重建。备份在 client/Library/GameCLI/ShopMarket/source。生成前检查 propLanguage 的 EN、CNTC、JP、KR 非空数，本次为零。
- 本机只有 .NET 10，PowerShell 7 设置 `$env:DOTNET_ROLL_FORWARD='Major'`，执行 `pwsh.exe -File tools/town/export-scene-config.ps1`。e2cs 导出后，安装前与安装后均通过 configure.py 校验。四表 ShopGoods、ShopSetting、ShopShow、ShopArea 对应 79、1、2、20 行。价格数组保留每个币种和份数，原 CurrencyID/Price 仅展示首价。空价为免费。商品名称说明使用物品表和语言字典。ID 190004 的物品名与商品备注不同，沿 UIShopBuyView.OnShow 用物品名称。
- Unity 只用本产品 client。脚本编译成功后在停止编辑态按序写 Library/GameCLI/ShopMarket/views.request 为 preview、apply。每次等 views.response 的 command、ok 和写入时间，保存独立副本。apply 内逐个运行 WidgetMetadataPrefabGenerator.Generate 预览和生成。UIHome 的 Entry201 保持原绑定，由 TaskGuideTarget 注册原 token。
- [商品矩阵](PRODUCTS.csv) 根据实际导出的商品和各级 Goods 生成。EligibleLevels 为该版本实际可购等级，VisibleLevels 包含尚锁定的首版本。每个商品的静态核对不能替代运行证据。

## 机制和消费者

|原始证据|配置和业务决策|提交、消费者与可核记录|
|---|---|---|
|UIMainFunctionBtnsCom.OpenFunction、UIShopMainView.OnShow/OnClickTabList|Home.json 的 201 Market。ShopShow.Order 对应原序 18、4。Feature 0 和 1013 分别为无条件及指定任务|HomeSystem 校验后发 HomeEntryRequested。ShopSystem 接入 HomeReady，会话关闭取消时钟，解绑定并关闭三种页面。交易行独立沿商人 60019|
|PlayerProxy.IsMeetCondition、IsFeatureUnlock、tbfeatureunlock、tbchaptertask|原 ChapterTask 用 FinishedChapterTasks，GuildLevel 用大于等于。离线任务沿已领取。61431 在 61418 前，不能按数值排序|TaskCollectionEntity.IsClaimed 和 ShopEntity.IsMarketAvailable。任务 61418 原引导 1029001～3 依次指向功能入口、集市页签、免费号角按钮|
|ShopProxy.RequestAuctionHouseItemList、AuctionHouseItemListResponse.tire、UITradeMarketView.RefreshMaterials|本地批准以真实探索地区 1～6 对应档位，手动入口选最高档。按物品 Tier、原 Sort。医院来源引导从上下文沿原 ShowMain、Navigate 传入档位|ShopEntity.IsTierAvailable、GetOffers。HomeVillageSave.shopPurchases 为永久用量。旧 purchases 在原材料缺少按 ID 计数时读取一次，双字段不求和|
|UIShopCommonComponent.OnRenderGood、tbguildlevel.Goods、tbshop.Group|限定本级清单，显示每组最高达标版本或最低未达标版本。按原价，Discount 不重复乘。413 在 6 级可见，7 级起买|CaptureSettlementParameters → GetOffers → ShopLedgerSave.goldUsage，按北京时间日界和 Group 共享。玩家库存 70001 扣款，英雄个人钱包及未领税款独立|
|ShopInitResponse.refreshTime、MaterialShopRefreshMeta.nextRefreshTime、MaterialShopRefreshResponse.goodsList、UIMarketShopView.OnClickRefreshBtn|本地固定七种商品。北京时间 0、8、16 补满，主动额度 70049 首次迁移/创建 1 次，每 86400 秒固定相位补至 1。任一免费品有余均提示，原实现只检查首个免费品。钻石刷新配置为空，不推断单价|ShopEntity.Advance、RequestRefresh、ConfirmRefresh。取消清待定请求，确认检查世代、额度周期和使用量。刷新单独清库存用量，不写购买历史、不发货|
|ShopGoodsMeta.goods/price/limitTimes/maxTimes、ShopBuyResponse.oldGoodsId/goodsMeta、UIShopBuyView.OnShow/OnClickBuyBtn|每单 1～100 份，按连续已解锁区域读取 QuickBuyNum。复核资格、版本、周期、用量、全部价格和容量。购买事件按份计，物品按实际数量计|Select → Confirm → HomeVillageEntity.Purchase → Snapshot → CheckPurchase → ApplyPurchase → Commit。借助同一候选扣发、记录收据和任务历史。此后才发 HomeVillageChanged 和播放飞物。没有原服务器回包，以上规则为本地适配|
|tbtask 的条件 124、67、46，UIShopCommonComponent 原硬传 MineWar|60102/60108 读累计物品，61418 只读 401 免费发货收据，商店类型 6/18 按真实购买份数报告|ShopSystem.ReportPurchaseProgress → TaskEntity.Apply 按条件和参数匹配绝对值。自然恢复、赠送、付费号角不计入免费来源。消费和补货不冲销|
|UITradeMarketLogView、UIExtensions.FlyToBag|仅显示北京时间当日实际材料成交时间、件数和花费，未知旧时间不回填，无转售收入|materialTrades → GetMaterialTrades → UIShop.ShowLog。与税单分离。付款成功即到账，独立 0.6 秒飞物随后释放|
|tbitem、tbbattlearea、已有医院、旅店、070 招募和 072 搜索|材料、哨子 81001、号角 83008、搜索券 83009 均读写现有 items|HomeEntity.RefreshVillageResources、ExecuteHospital、RecruitEntity、AdvanceHorn、ExploreEntity.Search 共享库存。号角先结算自然恢复，达到容量停止恢复。购买不增加使用或胜利|

## 输入边界

预检读到受保护用户村庄 2 级、18873 金币。033 natural-green-complete 已验档 3 级、23475 金币，适合 6001 和 409。执行时先查当时用户档。隔离输入会保留实际任务存档，以临时配置将集市门槛指向同档已领取的 60101，只测门槛之后的功能，finally 还原 61431。另测真实 61431 未领取锁定。未伪造任务领取、未自然推进 14 章。声明等级和地区只覆盖对应机制，未声称自然达 7 级或地区 6。声明时钟不修改操作系统。

交易行装备转售归完整装备基础系统。挂机、重复资源铺量、英雄卖料、活动、公会、PvP、领地及支付不在本次范围内。
