# 藏品属性与战斗离线复核

在 Miniwow 产品目录执行 `pwsh.exe -NoProfile -File tools/relic-system/attributes/Run.ps1 -AssemblyPath <MINIWOW_OFFLINE程序集目录>`。使用仓库已有的 Mono 离线运行工具，编译结果 `relic-attributes.exe` 与主操作者的临时程序集一起清理。仅在进程内构造隔离样本，读取正式导出的 Excel 配置，不操作客户端存档。

## 计算依据

- `HomeVillageEntity.ManorAura.AddAuraModifiers` 提供通用属性以及仅求生命值的两条现有路径。`HomeVillageEntity.AddRelicModifiers` 读取本次传入的村庄，按持有物逐一取当前等级、当前星级，以首成员索引找到完整套装并取最低星档。每套只计一次。按配置表引用维护弱引用索引，未缓存玩家状态。
- `BlacksmithEntity.CalculateEquipment` 按职业叠加到本次属性。已有六项基础属性交给 `HeroEntity.ReadBase`，其余用 `BlacksmithEntity.ModifierType` 映射到 `HeroStat.Capture` 和 `FightRuleSnapshot.FreezeLearnedSkills`。多来源同类型叠加后进入战斗快照。既有 `FightResolver.NormalizeHero` 仍根据标准化生命、攻击、护甲计算战力。
- 开放日复用 `ExploreEntity.CalculateServerDay` 与 `ReadServerDay` 同一入口。development 源码检查为 stale，211 项变更，未刷新基线。参考工程 `ShopEntity.LoadCatalog` 的配置加载和按需建索引原则，产品按当前表身份区分重载。

## 2026-12-30 开发自测

程序集 MVID 为 `cb2ae1f2-bfe3-4576-8133-d488b5c7f03f`，复跑原始输出在本机 `offline.log`。合成池只含全量整件，等权随机抽取并按实际收据确认，首次 160 抽，复跑 210 抽收齐 46 件。试验库存预置 5000 张测试券，与实际双池概率及自然经济无关。未设置抽取结果、持有、等级、星级、任务进度、战力、时钟或战果。

|职业|英雄|校验属性类型数|原始单位生命上限|标准化战力|
|---|---|---|---|---|
|0|125|19|10879|2626|
|1|129|18|10140|2289|
|2|133|20|8377|2555|
|3|137|19|3675|2057|
|4|141|18|10140|2663|

各职业对照独立汇总的 0 级、0 星全量配置与首日八套套装效果，排除第 22 日才开放的八套。五组均通过，生命标量与完整属性相符，重复查询战力一致。英雄 125 调用 `FightResolver.ResolveHunting` 处理事件 1，两次均产生有效回合，参与者最大生命、攻击、护甲由 100、20、8 变为 1889、524、213，之前的战斗快照仍无新增修饰项。

本记录没有覆盖自然经济、完整客户端操作、22 日实际激活、所有技能及非基础属性的战斗分支，也未验证养成、重置、存档恢复、重启和 UI。不能据此签收正式验收。
