# 养成事务隔离测试

在 Miniwow 目录用 `pwsh.exe -NoProfile -File tools/relic-system/progression/Run.ps1` 运行。.NET 10 工程直接编译生产逻辑 RelicDraw.cs 和 RelicProgression.cs。测试使用内存余额和合成配方，持有、星级、等级、收据均通过业务操作产生。冷却测试向纯计算方法传入时间参数，不改系统时钟。

## 业务边界

- 调用者解析正式配置和资格，提供本次配方、已到达的地图、上限、UTC Unix 秒及以秒计的冷却。费用和返还为正数且非空。兑换入口应先验证所选碎片与正式配方的关系，调用端不能信任 UI 报价。未将测试数值写入产品。
- 养成操作使用 progressRevision 区分旧请求。待确认抽取存在时不能操作。按顺序批量升星时，同一藏品只有连续星级才会进入下一步，所有费用先在局部余额中累扣，成功后统一写回。重置先扣费再返还，保留星级，按共享 lastResetUtc 计算冷却。
- 参照 development 的 ShopEntity.LoadCatalog 分开配置和操作。沿用 Miniwow 的 HomeVillageEntity.StrengthenStatue 和 Candidate、Commit 所采用的村庄候选事务边界。与自动购买到无法继续的机制不同，此批次按一次选择整体成功或失败。XEntityManager.QueryEntity 与 TryGetEntity 的缺失行为不同，本层直接接收候选对象，无新增实体查询和生命周期。源码漂移检查为 stale，未改参考基线。

## 2026-12-30 10:49:39 测试

.NET 10.0.201 编译 2.21 秒，0 警告、0 错误，5 组均通过。

|场景|已覆盖|
|---|---|
|合成与共鸣|零抽档合成及升级后 IsValid，费用不足、重复合成、旧修订、地图条件、等级上限及持有计数|
|升星|累计消耗、批次中途不足、重复步骤、连续升两星、多目标、单次升星、上限和重放|
|重置|费用不可由返还垫付，首笔成功、保留星级、零级拒绝、冷却前一秒和到期点、时间回退、内存 JSON 往返|
|转换|非法配方、同项扣返、末笔上溢回滚、重复请求|
|与抽取衔接|待确认拦截，确认后以所得材料合成，单独维护抽取与养成修订|

源文件 SHA256

- RelicDraw.cs `42722618DBF4E0D7AD193DECAD85439D07B72352FE61B70054D005094C4680B1`
- RelicProgression.cs `D69B4D9F0F94892BE6247F3E39A187BC05367433C6445E74DA2D1BE18C5FD4DA`

临时输出 `C:\Users\Admin\AppData\Local\Temp\RelicProgressionTests-4cde4b22d9ff43868416a04514dc0dfb` 已清理 148273 字节，无遗留。未控制 Unity、接触玩家存档或执行正式验收。正式配置、实际候选写入、重启、UI 和动态表现仍需集成验证。
