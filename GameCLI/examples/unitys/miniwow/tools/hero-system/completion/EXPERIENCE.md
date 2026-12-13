# MW-070 英雄经验与升级契约

2026-12-13，复用 MW-069 的唯一归属、成长、装备属性、实际 HP 和 HomeVillage 存档。本文记录实现依据和开发自测，不签独立验收，也不追加验收轮次。

## 原作依据与必要差异

|实际核对的原方法/字段|目标消费者与提交点|沿用机制及本地差异|
|---|---|---|
|`Zombie/HeroData.SetData`、`GetLevelExp`、`UpdateExp`、`UpdateLv`|`HeroEntity.ReadLevel`、`GrantExperience`、`AdvanceEarnedExperience`、`HeroCard`|原 Exp 为累计量，当前区间减前一级 CostValue。原方法接收 ACK，没有权威发放或升级器；按用户批准的本地规则实现到账和跨级。|
|`Zombie/LevelProxy.OnAdventureHuntingNotice`，`response.heroExp/heroLevel/hp` 和 `hero.delayModify`|`FightResolver.ResolveHunting` 冻结输入；`ExploreEntity.AdvanceDispatches` 在实际 Executing 结束、eventReceipts 首次接受时提交 HP、经验和事件|保留事件执行时点及真实参战者；不把详情播放、重放、历史或任意页面访问作为收益来源。|
|`tbherolevel` 的 CostID、CostValue、NeedBuilding.Type/Lv；`tbhero.MaxLevel`；`tbguildlevel.HeroMaxLevel/HeroInitLevel`|`HeroLevel` 保留源字段；`ReadLevelLimit`/`MeetsLevelBuilding`/`AdvanceLevel`；`InitializeGrowth` 仅初始化新人|按当前行累计阈值跨入下一级；HeroMaxLevel 是暂时上限，MaxLevel 是最终上限。暂时受限不清经验；后续合法村庄/建筑变更的同一次 Commit 自动重处理已到账经验，不授予免费经验。|
|全部 3420 行 NeedBuilding 都为 `{Type:60023,Lv:1}`；`BuildingRequestLevel.ResolveRef` 为空；原 tbbuilding 只有 60001..60021；BuildingType 枚举为 0..21；客户端未找到该字段的业务消费|`HeroGrowthSetting[1].NeedBuildingVillageType=60023` 配置映射；`MeetsLevelBuilding`|原字段保留。**用户在本次执行中明确批准**将60023 Lv1映射到现有村庄等级；不是原服解释或恢复出的建筑。其余条件精确读取实际建筑ID/等级，不存在则阻止升级。既有研究 `research/config-study/README.md` 的“不能据此补造建筑”结论仍成立。|
|当前20个狩猎事件怪物40001..40020的 `tbmonster.Exp` 全部为0；`tbglobal.HeroExpAddValue1=60`|正式 `ExploreDispatchEvent.MonsterExp`；`HeroGrowthSetting.ZeroMonsterExperience`|正 Exp 用原值，零 Exp 用60，是用户批准的本地规则，不能称为原服经验发放算法。未新增金币或物品奖励，也没有接通其他玩法经验来源。|
|`Zombie/UIHeroArchiveDetailView.OnShow`：未满时显示经验，达到 cfgHero.MaxLevel 使用 max 控制器；随后仍有覆盖 expBar 的历史赋值|`HeroCard.maximumLevel/maxLevel/levelLimit/levelBlocked`；UI由主集成者接入正式文案|满级读数不给负区间；最终行 CostValue=0 不用于清累计经验。产品显式给出最大等级标志，避免照搬重复覆盖条形显示的历史写法。|

原资料均来自产品 `research/code-study/managed/decompiled/HotUpdate` 和 `research/config-study/tables`。没有运行原服服务或把 ACK 消费端称为服务端算法。

## 来源、保存和消费者

`HeroEntity.GrantExperience(next, heroId, sourceId, amount)` 仅接受正经验、实际拥有者和非空来源身份。调用者必须已经验证自己的真实来源，并传入现有村庄的 detached candidate；方法不另存 PlayerPrefs。唯一来源键为 `heroId:sourceId`，收据包含实际英雄、来源数量、封顶后实际到账、前后等级；已存在时拒绝且不改变状态。满级来源仍记一次收据，实际到账为0，防止后续重放。

狩猎使用 `dispatchId:sequence` 原事件收据。事件开始时冻结 `heroId`、`experienceVersion` 和 `experience`，经验数量仅在实际战报胜利时为正。执行结束时必须同时满足冻结身份与当前事件收据吻合、战报胜利、experienceVersion>0，才进入经验入口；HP和经验与事件次数/收据在同一次 `HomeVillageEntity.Commit` 落档。旧已冻结对象缺字段时版本为0，不补发；失败数量为0，不发；详情及战报播放只有读路径。

经验始终累计，最终封顶值为原英雄最后一级的前一级 CostValue。125 的1至2级阈值800，2至3级累计1700；59至60级累计239600，60级行CostValue=0。多级升级不逐次扣除经验，不把最终0阈值当归零命令。村庄或建筑门槛阻止时已到账经验保留；`Commit` 在新的门槛状态上重处理，`HomeVillageEntity` 恢复也重处理旧已到账经验。不会向历史收据回写之后的新等级。

升级只写 growth.level/exp 及经验收据；现有 healthPoints 不补满，不复活。随后沿原 `MigrateHealth` 只封顶当前生命。原钱包、装备、旅店/医院服务及 deadline 不修改。原 `HeroCollectionEntity.Restore` 刷新现有英雄实例；`BlacksmithEntity.CaptureAttributes` 仍消费同一等级、星级、装备。详情、部署排序、狩猎和**新**集结战斗由同一属性入口消费新等级；已有 FightReport/ExploreHuntingSave 冻结数据不重算。

`HeroCard` 对外新增 `maxLevel`（英雄最终等级）、`levelLimit`（当前村庄限制）、`maximumLevel`（最终满级）、`levelBlocked`（经验已达阈值但被门槛阻止）。最终满级时区间 exp/nextExp 为0，由 UI 显示满级文案，不显示0除0。门槛受限时仍显示已到账的区间经验，可超过当前区间，避免误报丢失。

## 参考框架与漂移复核

本子任务执行 `python skills/oathx/references/development/index_sources.py`：stale、559文件；未刷新基线。实际阅读 development `CharacterSystem.OnActive/OnDetive` 与源学习 SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE；该 CharacterSystem 仍有 IsActive 重复判断及匿名订阅，按当前规范不复制。业务不增加系统/定时器/第二套持久层。

实际核目标 `XEntityManager.QueryEntity<T>`（缺实体抛错）、`TryGetEntity(string,out XEntity)`（bool）；已有成功调用方 `HomeVillageEntity.AdvanceDispatches` 和 `ExploreSystem` 先取得现有实体、用 Snapshot→AdvanceDispatches→Commit；没有用 Query 创建替代实例。`HomeVillageEntity.Commit` 保存再替换 state 并 Restore，沿原事务机制补入成长重处理。未改框架包。

## 开发验证与未代签范围

临时自测位于忽略目录 `client/Library/GameCLI/HeroSystem/completion-experience/`，`Check.csproj` 直接链接实际 `HeroProgress.cs`，以最小配置/存档适配载入原始 tbherolevel/tbhero/tbguildlevel。`check.py` 及 `result.log` 保留开发命令与输出。**32个断言通过**：14次60经验到840触发2级、唯一来源及保存往返防重、5000连续跨级被村庄1级限制在5级、升村庄后按已到账经验到6级、最高60级累计239600封顶、long.MaxValue输入不溢出、来源未拥有/负量拒绝、未知建筑阻止及实际建筑满足后释放、原HP470与死亡0保持。该隔离输入不是自然经验来源证据，不证明真实狩猎或页面已验。

六个改动C#文件以当前 CodeVerify oathx-code/13 检查，规则哈希 `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`，最终 issues=[]。原始输出为同目录 `code-check.json`。Unity编译、正式源表导出、真实狩猎/失败/旧冻结事件、服务期限、详情/部署/新战斗/完整重启及三类独立验收由统一候选完成；本文不以开发隔离测试代签。

## 原输入SHA256

|文件|SHA256|
|---|---|
|Zombie/HeroData.cs|10c7c127c9289a00d268453e6b213aaaa1fae786cdb364f4ebf55c11e53ba359|
|Zombie/LevelProxy.cs|782dcf801125e69a3a1b300b4e8f2b572f23f5d5156884a570c5ad2f0e2ddd85|
|Zombie/UIHeroArchiveDetailView.cs|29c50f20094b44eb23e130f693bfe692f83ab20a7283e1460965bd022df62d71|
|tbherolevel.json|25bc86fd10d69e6bdab84ead6631dc7d2aa07ad4e3e7090bca6b4aefa6b57cf1|
|tbguildlevel.json|888b523afd72b55f6cd80096978289c04b1c61562a069fd7ed4062b79657b1af|
|tbmonster.json|56baa43d17924095bd69b5c038bb72acfe9a577e39f2508c3b97f2bafeffaf3c|
|tbglobal.json|2f5c4cecdce81447ee7fc25b226f02be0e5c4054e3fa76f156337d9aae570368|


## 经验显示原资源范围与本地差异

实际再次解码同版原 Hero FUI（SHA256 `59b8019f98083562b67d299f2fbca6a8e47a0d27351223631031cf4eb456b182`）：`HeroDetailPage`/`HeroDetailStarCom`没有经验条；后者只有等级、属性、升星及碎片区。同包没有 `HeroArchiveDetailPage` 资源，包含Exp名称的组件只有 `CallExpBar`。`UIHeroArchiveDetailView` 的 expBar/GetLevelExp 源代码可证明经验显示语义，但不能证明找到了该详情页的原布局。

完整组件/子节点、原路径、源方法SHA256及该缺口已保存 `hero-experience-ui-source.json`。现详情页新增经验显示是本地产品差异，复用已正式导入的原碎片条皮肤 `hero_bg_8_1`/`hero_bg_8_2`，不能称为恢复出的原HeroDetail经验条。原 `HeroFragmentBar2` 实际391×26，文字(159,-4)、73×34；产品经验位置/尺寸由主集成者适配，仍须统一动态UI验收。
