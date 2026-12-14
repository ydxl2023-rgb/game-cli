# MW-075 第一轮独立功能审查

**暂不签通过。** material 后段因导航工具失败未验，另有两项拒绝路径缺运行证据。其他七组已执行，未发现可归因于商店交易的确定账务错误。仅签功能范围，界面动态与规范另审。

依据为 client/Library/GameCLI/ShopMarket 下 candidate01.json（10837 项，SHA256 407523b407a28108d0f9513eacbcf3b0ed736bd5593301c74ed81a9a6df32217）、preview03 和 runs/20261214-034925-958972-round1。下文数字为该目录原始 JSON 前缀。重算清单中含 Shop 及关联配置和实体共 290 文件散列一致。独立复核未改候选、验收工具或运行 Unity。development 漂移检查报告差异，未写基线，不能据此声称基线全绿。

## 原机制和配置

- 回查 HotUpdate/Zombie 下 ShopProxy 的购买、初始化与刷新、UITradeMarketView 材料页、UIShopBuyView 的 QuickBuyNum 与份数、UIMarketShopView 免费及刷新、UIShopMainView 页签、UIShopCommonComponent 锁定与售罄、UITradeMarketLogView 日报、PlayerProxy.IsMeetCondition 及 zfoocs 的 ShopGoodsMeta、购买与刷新协议。原端请求由服务端返回货单。这里按批准规则本地计算库存、周期、额度与等级版本。任一免费项未领就确认，来源使用实际类型，不沿用通用组件硬传 MineWar。
- 独立读取 propShop.xlsx 全表与正式 bytes 对列核值。按 tbshop、tbitem 比对 79 个商品的货物、档位、份量、价数组、排序、分组、条件、锁定、折扣、限购和周期，核 2 个 tbshopshow 显示、39 级 tbguildlevel.Goods、20 区 tbbattlearea.QuickBuyNum，商品与显示文案经 CommonText、Language 回查原语言，商品及支付图标路径和 meta 存在。tbglobal 在京时 0、8、16 点补货，70049 每 86400 秒上限 1，钻石刷新空。tbfeatureunlock 1013 对应 61431，tbchaptertask 第 14 章先 61431 再 61418。
- ShopEntity.GetOffers 只在当前 Goods 分组择版本，Confirm 复核门槛。HomeVillageEntity.Purchase 在快照中结时钟、查报价、处理号角恢复、校验完整价格并合并重复币种，ApplyPurchase 后一次 Commit。Advance 用单调周期、日期、世代，限购与累计分离。ExploreEntity.AdvanceHorn、BuyHorn 按同物品读写，免费观察仅取真实 401 免费收据。号角自然恢复与原付费补给本轮为静态复核，未声称各自完成新的动态整链。
- 复查 tools/shop-market-system/TradeCheck.cs 与 client/Library/MW075/ledger-check.log 的 602 条隔离断言，含六档、旧 purchases 回退、999999 跨年仍售罄、缺币、越界、重复币种与多价拒绝、日报跨日、401/402 重领拒绝、403 不计免费、39 级覆盖 54 版本、升级同组限购、跨日及旧报价。该记录仅作隔离证据。

## 首轮实测

- 001–029 合法检查点村庄 3 级。迁移前史 6001 一份，无虚构日报。011 两份扣玩家金币 23475→23415，77001 为 52→54，累计 3，支付 60 的单张收据。014 独立派遣增量 0。016 重复确认 NoSelection，020 打开日报，024/026 份数 11→1，027 取消无交易。011 实际任务观察 77001 累计 3、77011 累计 1、类型 6 累计 46，对应 tbtask 60102、60108 和类型条件。
- 033–049 自然 409 扣 4000 加 100 钻，组 1 使用一次，类型 18 累计 1，重启保留。130–166 声明六级和六区，413 可见锁定，2–6 档实切，6016 百份扣 90000，77006 加 100。167–179 声明七级，413 扣 12000 得 83009 两张，付费搜索后剩一，重启仍一。用户档二级，合法检查点三级，未声称自然解锁 413。
- 050–096 真实未开放，隔离门槛替换为已领 60101 后恢复。取消刷新不改账。071 号角 20→21，ItemPurchaseCount(83008) 为 1，只有 402 未领仍需确认，078 世代 1→2，额度 1→0，未自动发货。079 钻石 770→970，083 扣 500 得 5 哨子，免费观察仍为 1，095 重启保留。180–198 独立购买 405，招募哨子 19→18，普通招募 6→7，重启核余。各商店提交帧英雄钱包和税款均未动。未制造 61431 或 61418 任务收据。
- 097–129 声明 Int64 时钟覆盖京时 16、0、8 点，过期购买确认未扣发，额度截止前一 tick 为零，到点为一，跨五天仍一，回拨和重启保留。199–211 声明初始相位后关页走真实时间，209/210 距截止分别为 −23.4770713 秒和 +0.9193374 秒，额度 0→1，下次时间恰增 86400 秒。

## 集中补验与恢复

1. 工具失败、业务未验。029 后 CompletionObserver.Navigation 经普通居民定位 60018 抛出 no reachable native ground。医院独立 hospitalCollider 需按 HospitalReviewObserver.Navigation 的实际医院路线处理。补同档自然材料批购、背包、真实生产扣料及产出、返回与完整重启核账，区分同期派遣。
2. 证据缺失。补无额度再点刷新明确拒绝及过期刷新确认拒绝，核额度、钻石、世代和收据无额外变化。自动跨界自身应有的补货单独核算。
3. 032 有 4 条 previous-domain GC handle 错误，无栈。其余七组及 final-console.json 错误为零。保留原记录，复验材料时核是否复现。
4. protection.json 中 native、typed 和完整命名空间的原件与镜像三对 SHA256 已逐份核同。typed-backup.fingerprint 解码与 typed-restored 完全一致。restoration.json 的 exactTyped、exactNamespace 均为真，命名空间摘要与保护记录一致，backupActive 为假，录制进程和清理错误为空，final-editor 已停止且未暂停。
