# MW-075 商店账本与声明输入

本记录针对 2026-12-14 开发过程中一次脱离用户档的业务检查。正式运行与独立签字以 ROUNDS 和最终交付为准。

## 机制对应

|依据与字段|正式配置及业务入口|消费者与提交语义|
|---|---|---|
|ShopProxy.RequestShopData、RemoveHideGoods，PlayerProxy.IsMeetCondition、IsFeatureUnlock，tbshopshow.Feature、tbfeatureunlock.UnlockNeedCondition|propShop.xlsx 的 ShopSetting.RequiredTaskID、MarketTaskID，ShopGoods.ShopType、LockHide、RequiredLevel。ShopEntity.IsAvailable、IsMarketAvailable、IsUnlocked、GetOffers|交易行与集市分别核 TaskCollectionEntity.IsClaimed。金币按当前村庄真实 Goods 枚举，不对 ID 排序推断进度。未支持类别拒绝。79 行原配置均未隐藏锁定商品。|
|UITradeMarketView.RefreshMaterials、tbitem.Tier、tbshop.Sort、tbbattlearea.QuickBuyNum|ShopGoods.Tier、Order，ShopArea.QuickBuyNum。读取 ExploreEntity.InitializeAreas 维护的 unlockedAreas 成员资格，ShopEntity.IsTierAvailable 验实际档位|交易行六档，现有 UIShopPurchase 用最高已开放材料地区取快捷值。医院材料气泡由 HospitalEntity.CanNavigateMaterialSource 同时检查目标档位和购买前置。ContextGuideRequested.sourceItemId 随 TaskGuideRunner 当前链传递，经 1022001 ShowMain、1022002 Navigate(60019)、HomeResidentGuide 到达后给 ShopOpenRequested.tier。取消或链结束清除上下文。旅店使用现有库存与配方，未发现该无参商品查询调用。|
|UIShopCommonComponent.OnRenderGood，tbguildlevel.Goods、tbshop.Group、UnlockCondition、Price、Discount|067 HomeVillageEntity.CaptureSettlementParameters → ShopEntity.GetOffers。每组取满足等级的最高版，组内都锁定时预览最低版。ShopEntity.Usage 按 Group 读 goldUsage|例如六级预览 413，七级可付 12000 玩家金币购 83009 两个。按原报价，无二次折扣。货币来自村庄 items，不取英雄钱包或税款。|
|UIShopBuyView.OnSliderChanged、OnClickNumList、OnClickBuyBtn，ShopGoodsMeta.price、limitTimes、maxTimes，ShopProxy.RequestBuyShopGoods、RequestAuctionHouseItemBuy|ShopGoods.CurrencyIDs 与 Prices 完整数组，Amount、Limit、RepeatType，ShopSetting.MaxQuantity。ShopEntity.Select、Confirm、IsCurrent、CheckPurchase、ApplyPurchase|一次选择记录商品、展示期和已用份数。确认时再核前置、分组版本、库存时期、份数、余额及数量上界。重复币种合并，checked 乘加，成功前不写钱包。HomeVillageEntity.Purchase 只用一个 Snapshot 候选，Commit 完成后才由 ShopSystem 通知到账与飞物。|
|UIMarketShopView.OnClickRefreshBtn、RefreshGoods、OnSecond，MaterialShopRefreshMeta，tbglobal.MaterialShopRefreshStage、MaterialShopFreeRefresh、MaterialShopDiamondRefresh|ShopSetting.RefreshHours、RefreshSeconds、RefreshItemID、RefreshLimit。ShopEntity.Advance、NextRestock、NextAllowance、RequestRefresh、ConfirmRefresh、ApplyRefresh|ShopSystem.UpdateShop 通过 HomeVillageEntity.AdvanceShop 在页面关闭期间推进。确认刷新核当时世代、额度周期和本世代已买份数。取消抛弃待确认状态。手动补货无直接发货，额度为零返回 NoQuota。|
|UITradeMarketLogView.GetLog，tbtask.FinishConditionType、Param1，tbchaptertask.TaskId|ShopTradeReceipt 记录真实 UTC ticks、来源、时期、份数、到货量及完整扣费。GetMaterialTrades 只取北京时间当日 materialTrades。GetShopTypeCounts 按类别累计份数，GetPurchaseCounts 按物品累计实际数量，GetFreeHornCount 按 ShopSetting.FreeHornOfferID 与真实零扣款集市收据过滤|60102/60108 用实际累计物品单位，61418 只观察免费发货，401、403、410 等不混淆。商店类型 6、18 来源各自独立，不沿用通用页面硬传 MineWar。无日期的旧汇总不进日报，无模拟销售或税收。|

参考 development ShopEntity.SelectProduct、ConfirmPurchase 的选择与确认分离、库存余额及容量检查。实际目标框架 XEntityManager.QueryEntity<T>() 按类型查询现存实体，缺失即抛错。HomeVillageEntity 已有 Snapshot、Commit 和 PlayerPrefs 整体原子边界，沿用该边界，未复制参考的演示钱包。漂移仍为 559 项中 196 项字节差异，已核上述实际方法与目标生成类的 List<int> 字段，未更新共享索引。详见 DEVELOPMENT-REFERENCE.md 与 SOURCE-AUDIT.md。

## 本地规则与迁移

- 原请求协议只证明客户端入参与响应。固定七商品、每 0/8/16 点自动补货、手动同量补货、地区随真实探索解锁、金币同组共享日限均为批准的本地规则。原刷新提示只检查第一种免费商品；这里按要求核所有免费项。未开钻石刷新。
- 新建或首次载入无 shop 的存档，HomeVillageEntity 构造逻辑一次性初始化 shop.originTicks 和 items[70049]。后续以该起点每 86400 秒补至一份。即使满额也记录最新 quotaCycle，避免消费后重放旧周期。dayTicks、marketTicks 只前进，marketUsage 按世代清空，goldUsage 按北京日清空。离线跳过的多个周期只应用最后一个有效周期。
- 交易行 Never 直接使用按原商品保存的 shopPurchases，旧首种材料仅在缺失对应键时读 purchases。两者并存不相加。可重置限购与累计购买历史分开。旧档不重建无时间交易。收据随真实订单累积，当前没有归档或截断。
- 商店发号角前先推进 ExploreEntity.AdvanceHorn，达到或超过自然恢复上限后停止倒计时。购买的整份奖励按原数交付；原号角页面的付费补给与自然恢复仍按既有容量规则处理。商店交付不叠加付费补给次数。其他消费者读同一 items。
- 过期或缺币拒绝不产生订单或收据；跨界时可单独持久化已经到期的自然恢复与时钟推进。成功清除待确认选择；选择和刷新弹窗都不存档。真实历史与版本身份随存档保留。

## 开发检查边界

在产品根执行 `pwsh.exe -NoProfile -File tools/shop-market-system/check.ps1`。使用当前 Unity 自带 Roslyn、编辑器 Bee 响应文件及 Mono，编译输出放入 Library。没有进入 Play，不调用真实 PlayerPrefs 保存、导表或制造任务收据。此次耗时约 5.4 秒。原始输出 `client/Library/MW075/ledger-check.log`，SHA256 `750B3B8B7EEEAFF89FDC3C4F3C8D6DDD287C5FC655B9B78A279A9A0756E71807`。编译有既有 RecruitCallingView.light CS0108 警告。

TradeCheck.cs 加载正式 ShopGoods、ShopSetting、VillageSetting、HomeSettlement、ExploreHornSetting。声明隔离输入使用 2036-12-15 北京零点前五分钟为迁移起点，显式传入各边界 ticks。通过 detached HomeVillageSave、只读村庄投影和真实规则方法完成 602 个断言。覆盖六档顺序和地区资格、39 级 54 版本、陈旧分组确认、日限和日期过期、无前置的集市拒绝、免费及付费数量、跨三个补货点、24 小时、离线与回拨、旧双字段、余额、限量、溢出、JSON 往返、任务来源、日报及取消后迟到操作。声明的多币测试复制一个商品后追加重复币种和第二币种，未改正式配置。额度耗尽由隔离输入设置，没有伪造消费订单。

上述检查中部分订单直接调用内部核价及候选应用方法，跳过 UI 与资格控制，以单独覆盖金额和库存。没有证明自然到达章节、真实点击确认刷新、消费者完整链、实际保存重启、原片动态过程、玩家档恢复或独立三签。
