# MW-075 第 1 轮独立规范验收

2026-12-14，独立复核人 review_code。**代码与架构、配置引用、静态绑定通过**。只读审查，无产品或验收程序更改，未启动 Unity。功能、动态画面、最终停用及还档分别由对应验收者及总交接核定。过程中有四条 Unity 域错误，详见下文。

## 候选及证据

以下相对路径以 client/Library/GameCLI/ShopMarket 为根。candidate01.json 的 SHA-256 为 407523b407a28108d0f9513eacbcf3b0ed736bd5593301c74ed81a9a6df32217，观察器 preview03。独立重算清单 10837 个文件，差异 0。原始核对汇总保存在 code01/direct2.txt。

独立调用既有 CodeVerify，工具 SHA-256 为 1da6e4d7a3af7e4fba86e27f6c3383fde2d76634147178a5759e19f1656be3ea。结果在 code01 下的 checks.json、code.json、architecture.json、naming.json、editor.json 和相应 stderr。运行时代码及架构各 352 文件，命名 779，另查 Editor 三文件共 1446 行。无 error。运行时 10 条 review 均在本次未改文件，包括 GamePlugin 两条及 ActorEntity、BattleEntryEntity、BattleRandomMapCellView、ExploreEntity.RandomEvent、UIHero、HomeEntity、HomeScene、TaskEntity。Editor 唯一 OX020 在 MiniwowMarketSetup.cs 第 542 行，说明文字用无子项的滚动区，先创建 viewport 和 content 再返回，商品网格另建模板，空参数语义成立。

## 人工交叉核对

- 独立运行 development 的 index_sources.py，559 项中 196 项字节漂移，未刷新基线。对照 development ShopEntity 的 SelectProduct 和 ConfirmPurchase 以及目标 UISystem 的 OpenWidget、TryGetWidget、CloseWidget 和 XRes.LoadAsync。产品使用已有 HomeVillageEntity 的快照和提交保存余额、库存与收据，保留选择与确认分离。复查 ShopEntity、ShopSystem、ShopFlight、对应 UI 与 VM、Home 和 Task 接口与引导改动、Editor 的 MarketSetup、ShopResourcesSetup、ShopProbe。未发现新增阻断性规范问题。漂移清单不作为全库源码已读证明。
- 核原 ShopProxy 买货和补货、UIShopMainView、UIMarketShopView、UIShopCommonComponent、UIShopBuyView、UITradeMarketView、UITradeMarketLogView 与协议字段。产品按实际来源结算，通用组件中的 MineWar 常量不作为交易来源。补货按约定应用全部时点，70049 使用本地专用额度。原交易行的数量与份数有不同消费者。查 tbtask、tbchaptertask，60102 和 60108 分别指向 77001 和 77011，第 14 章先 61431 后 61418。免费号角按约定过滤 401 的零扣费成功记录，避免混入其他 83008 来源。这里只确认代码和配置链。
- 从 tbshop 的 258 行独立筛出 6 类 18 行、4 类 7 行、18 类 54 行，完整 ID 集与 PRODUCTS.csv、ShopGoodsConfig 相同。逐行核商品、每份数量、完整价格数组、限购、周期、排序、分组、锁定隐藏、等级、折扣及图标路径，核 39 级 tbguildlevel.Goods 与 HomeSettlement。audit.py 与 configure.py --verify 另通过，含 2 页签、20 区域、96 文本。SceneConfigExport/output 中 ShopGoods、ShopArea、ShopSetting、ShopShow、CommonText、Language 的 6 份生成 C# 和 6 份 bytes 与 Assets 逐字节相同。apply-114651.json 的 7 对 dry-run 和实绑共 89 字段，目标数相等且无 issues。
- 复看 runs/20261214-034925-958972-round1。032-material-console.json 有 4 条相同的 Release of invalid GC handle，提示 previous domain，无文件、栈或行号。未见 C# 编译错误。049、096、129、166、179 的 error 查询均为 0。保留过程异常，不据此推断根因，也不签署全程 Console 零错误。最终 Console 以本轮收尾原件为准。

复用限定于哈希不变的来源、配置、代码、绑定及对应依赖。修改表或生成物需重核差异及消费者，修改 UI、VM、预制体或生成器需重核对应绑定。代码或检查器变更须重跑受影响的规范检查。运行时 Console、动态及恢复证据不由本签复用。
