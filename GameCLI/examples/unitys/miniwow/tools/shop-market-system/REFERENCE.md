# MW-075 实施参考与版本边界

最终机制见 [CONTRACTS](CONTRACTS.md)，逐商品见 [PRODUCTS](PRODUCTS.csv)。原方法与配置核查见 [SOURCE-AUDIT](SOURCE-AUDIT.md)，目标框架与漂移复核见 [DEVELOPMENT-REFERENCE](DEVELOPMENT-REFERENCE.md)，交易提交与装配分别见 [LEDGER](LEDGER.md)、[VIEWS](VIEWS.md)。原资源解码与依赖见 [RESOURCE-DELIVERY](RESOURCE-DELIVERY.md)。最终签字和证据按 [ROUNDS](ROUNDS.md) 和 [EVIDENCE](EVIDENCE.md) 读取。

以下为早期基线记录。3 行商品、单价交易及尚未接入等状态仅适用当时版本。本次已完成 79 行、三类库存规则、来源计数和日报窗口。跨期存档仍保留原始材料成交历史。

## 实施前局部核对记录

基于 8d433269。实时工单查询结果为 025、067、070、072 done，018 in_progress，038、075 planned。未改工单。

## 参考工程

源码索引报告 stale，559 个文件中 196 个原字节哈希不同。140 个将 CRLF 转 LF 即匹配，56 个未以单一换行转换复现。逐文件行数与索引一致。索引入库提交 87a16eb7 至 HEAD 对 examples/unitys/development 的 Git 树差异为空，当前参考工程没有 Git 工作区变更。不能推断所有原始字节差异的原因。未写回基线。

实际核对 development 的 ShopEntity.ConfirmPurchase。它先处理待确认身份、库存、余额、到账与计数容量，再写余额。产品已有 ShopEntity.Confirm 和 HomeVillageEntity.Purchase → Snapshot → Commit。保留独立的待选状态和共享存档，在快照前拒绝溢出，收据和货币、物品、计数同一候选提交。保留本产品成功后取消选择、失败可调整数量的行为。

当前目标 UISystem.OpenWidget<T>(Action<T>, Transform)、TryGetWidget<T>(out T)、CloseWidget(Type[], Action, bool) 由 ShopSystem 负责。本次没有改动窗口生命周期、元数据或生成文件。日报按 UTC ticks 转北京时间，沿用 TaxEntity.ReportDay 的日期口径，独立读取购买收据。旧累计量无日期，不回填。

## 数据检查与运行边界

运行 `python -X utf8 tools/shop-market-system/audit.py`。只读比较十张研究表和规划 CSV。79 行的身份、品类、价格数组、每份数量、条件、排序等与目录一致。39 个村庄等级在各自 Goods 内选档，16 组、54 个版本都有可购等级。413 在 6 级展示锁定，7 级满足门槛。区域 1 快捷值为 1、10，2 至 6 增加 100。当前正式 ShopGoods 仍只有 3 行。

ShopProxy.RequestBuyShopGoods 发送 id、count，成功后通知 goodsMeta、oldGoodsId。UIMarketShopView.OnClickRefreshBtn 检查首个免费条目就退出循环，批准的本地规则要求同时检查两个免费条目。UIShopCommonComponent 硬传 MineWar 的路径不能作为类型统计依据。表中 14 条商店类型累计条件指向 6，150006 指向 18。60102、60108 是 124 累计条件。61418 是 67，83008 还有付费来源，仅靠物品累计无法识别 401。以上为核查结论，未接入新增任务。

## 实施前限制

仅既有单价材料路径写入带日期的收据。新收据随存档增长，尚无归档策略。GetMaterialTrades 为只读查询，未接日报窗口。未改正式 Excel、资源和预制。未接入多币、免费购买、分组限购、时钟刷新、其他档位与跨系统消费。未验证真实玩家存档和窗口。
