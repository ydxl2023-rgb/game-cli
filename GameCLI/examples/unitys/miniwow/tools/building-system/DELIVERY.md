# MW-067 村落与建筑成长：最终交付

2026-12-12：完整69/69按约定范围通过，功能、原过程/UI动态、代码规范三份独立签字齐全。最终主报告见[独立交付](acceptance/extra-round5-concentrated-r01/REPORT.md)，[69项矩阵](acceptance/extra-round5-hospital143-independent-r01/COVERAGE-69-FINAL-R.json)、[三签与范围](acceptance/extra-round5-hospital143-independent-r01/FINAL-SIGNATURES-R.md)。医院、旅店和建筑的声明输入与自然流程按报告分别记录；当前用户原档精确恢复。

本文件以下保留开发阶段历史，原“等待最终独立验收”不再代表当前状态。原始录像、运行日志和用户存档不随Git提交，原件位置/SHA保留在[证据索引](acceptance/extra-round5-concentrated-r01/FINAL-EVIDENCE-INDEX.json)。

# MW-067 村落与建筑成长交付记录（等待最终独立验收）

本记录是A离线文档收口，不是最终验收签字。主工程的源表、Unity、保存及集成仍只由root协调；本次只读已有结果与当前源码，没有重跑已过检查，也没有写主工程或操作Unity。

## 39 / 464 / 126 范围与接口矩阵

|范围 / 原字段|已交付接口与唯一所有者|当前消费者与来源|后继消费者界限 / 待R|
|---|---|---|---|
|39村落行：原tbguildlevel的等级、条件、NeedItem|HomeVillageEntity.CanUpgradeSettlement / UpgradeSettlement(tasks,expectedLevel)，当前行+next行条件/原成本/过期复核；同一Snapshot/Commit持久化成本、level、收据|HomeSystem.Settlement / UIHomeSettlement真实入口；配置最高39及缺配置拒绝，无免费fallback|完整自然村落链、最高级代表、过期/防重与最终候选保存回归待R；高等级夹具不当自然通关|
|DeployHero、Tax|从唯一真实settlementLevel读取HomeSettlement当前行；CaptureSettlementParameters亦提供脱离参数|BattleDeploymentEntity.Capacity读取DeployHero；BattleEntryEntity及HomeVillageEntity.Dungeon、UIHomeTax读取Tax；没有第二村落等级或复制常量|实际部署/集结资格、逐英雄税单/收取及A+B结算共存由最终R签；参数可读不代替实际消费者验收|
|HeroInitLevel / HeroMaxLevel / SupplyMax / AdventureTeamNum / Goods|CaptureSettlementParameters()→heroInitLevel / heroMaxLevel / supplyMax / adventureTeamNum / goods，goods.ToArray；无新存档状态|目前是明确可读的未来输出契约；现DeployHero/Tax消费者直接按唯一等级读配置，不伪称已调用Capture|未实现英雄成长/初始等级授予、供给储存、冒险队、多商品村落商店；不因表字段或UI预览存在而授予能力。新消费者应读取当前输出，不复制成长状态|
|39级名称/徽章/原Icons/UnlockDesc|HomeSettlement配置保留NamePath/RankPath/RankLevelPath/Benefit图文及UnlockDescriptionTextIDs；UIHomeSettlementUpgrade原DescriptionList|实际参数展示与原静态Icons语义冲突有来源记录；原只有1级UnlockDesc非空，2～39结果说明保持空|不造新UnlockDesc，不把静态原说明当当前真实参数；最终UI/动态/安全区仍待签|
|464建筑级：三锻造各18、旅店/医院各200、既有墓地10|BuildingEntity.Level/GetUpgradeRequirements/GetUpgradeCosts；HomeVillageEntity.GetBuildingUpgradeStatus/GetBuildingUpgradeRequirement/IsBuildingRequirementMet/UpgradeBuilding；内部BuildingEntity.GetUpgradeStatus只由持有者送入权威状态；0级首建统一事务|五类454行+历史墓地10行；条件四类读取当前任务收据/实际passedStages/区域集合/村落等级；成本按ItemID聚合|原全489行另25行不冒称本轮实现。缺首级/中间/当前、满级、混合条件、不足/重复、旧档等由最终R矩阵收口|
|CostEffect：PricePct/CutCdSec/PeopleNum/Goods|BuildingEntity.GetServices以真实当前级投影price/seconds；Inn/Hospital用原容量与访问记录|GetServices.price=RoundToInt(basePrice*(1+PricePercent/100))；seconds=UseSeconds-CutSeconds；两系统原容量门禁保留|服务在途冻结价/截止/队列/HP不在升级中重建；历史批准150+150恢复映射保留，不借本系统重做服务或抹除原负索引证据|
|126图纸身份、54 ForgeEffect等级的NormalFormula|GetNormalFormula(buildingId[,level])保原顺序；GetAddedNormalFormula(buildingId,previous,new)原Except；零级旧集合为空|HomeBuildingFormula126身份与七原图纸Sprite；UIBuilding投影当前集合，UIBlacksmithUpgrade投影差集；既有BlacksmithEntity.GetRecipes将解锁集合与当前10个BlacksmithRecipe求交|指定level的GetNormalFormula及差集仅无状态读取/结果展示；实际制造必须读当前真实等级解锁集合。完整126制造、饰品/防具制造、强化及完整装备成长未实施；不能用图纸可见/参数存在声称这些后继系统完成|
|122主线参数：84 BuildingUpLevelTo +38 GuildLevelTo|VillageTaskObservations.ReportProgress→TaskEntity.Apply绝对真实当前值；原条件类型与参数匹配|恢复/升级后可重放观察，原任务领取奖励/收据仍由Task拥有|不按任务ID完成任务，不补通关/探索区域；122不是126图纸，最终真实观察与共存待R|
|世界修复与升级：原InitialModel/ModelPath/EffectTrans/PeopleBubble|HomeOpeningScene / HomeBuildingWorldView；HomeScene与HomeRuntime只做既有桥接，状态仍HomeVillage拥有|原导航到达→五币0.75秒提交；3秒烟/倒计时后切模型，14帧结果与烟并行；六建成模型复用，医院旧首次流不重复烟|输入门禁/取消/支付/返回/医院旧链、2.2秒升级光及5.2秒烟尾清理、世界原挂点真实动态需最终R；业务BuildSeconds仍0，不新建成长计时|
|保存、缺配置与新收据|Snapshot/Commit唯一事务；新增receipt集合旧档默认空；CaptureSettlementParameters要求当前配置存在，调用者不可制造假默认行|当前配置只读；当前行缺失CanUpgradeSettlement拒绝；goods/配方数组脱离持久状态|实际旧档/服务访问迁移、完整重启、原档完整namespace与typed恢复、退出释放由最终R签；文档/离线deserialize不代替实际迁移|

接口矩阵核对没有发现遗漏的39/464/126已约定输出。原逻辑机制文档遗漏了126图纸契约的明确数量、既有武器仅10条制造消费者的界限，并把shader写成旧适配/仅静态；本次已补齐说明，没有据此新增后继业务。

## 已完成的制作与限定证据

主已正式编译并原生执行shader preview/apply成功，原件为`client/Library/GameCLI/BuildingSystem/native-r02/growth-effects-preview.json`（SHA256 b444107950df2ffc89c12c7c0855de65142f294a5d99498ef784ce74e089016d）与`growth-effects-apply.json`（SHA256 2714db84062fc774422e8b757e77b8684136f4992064b526ffa53e07155f328c）。专用shader SHA256为`2e9a0955379cb20ac6c65b4df004e9f515df9a5ea4f0cfe5d73b51caa4700fb8`，GUID为`b9581483ec849ab47a3525191a6c917a`。原生结果覆盖五材质、七sampler、六prefab/60粒子；实际guang启用/xnantiao禁用和原stream列表已记录。见[只读结果摘要](logic/BUILDING-NATIVE-R02-READBACK.json)。

原program1/2/24/122、双mask通道/旋转、主UV custom、custom power及原native streams、完整材质uniform/texture/ST/关键词/queue已实施；原program1无depth采样，M_Smoke_16残留float不构成depthfade功能。七PNG mip0 RGBA SHA与原ASTC解码顶层一致；目标PNG重建及重新生成mip是明确资源差异，保原输入/采样/顶层像素SHA，不声称原压缩二进制与全mip逐像素相同。冻结制作前源包和native操作说明见[BUILDING-SHADER-MANIFEST.json](logic/BUILDING-SHADER-MANIFEST.json)与[BUILDING-SHADER-HANDOFF.md](logic/BUILDING-SHADER-HANDOFF.md)，保留原SHA，不改写旧证据。

既有正式39/464/126配置审计6778项、全历史15验证器以及16污染负例结果按原输入和原报告复用，本次没有重跑。独立R早期8412文件候选的210行限定规则输出（包含manifest计数行）与15项自然事务审计，见[EARLY-GROWTH-R.md](acceptance/EARLY-GROWTH-R.md)；这些限定证据不是最终三签。原raw runner全物品重启断言失败、普通探索77011+1的独立解释、已发现UI/HUD/旧shader失败及修复影响均保留，不因新的原生制作成功自动转为运行通过。

## 当前源码与最终待验

[CURRENT-A-SOURCE-HASHES.json](logic/CURRENT-A-SOURCE-HASHES.json)记录当前A离线46个源码/输入的精确SHA和主集成对应SHA，区分字节不同但文本等价的换行/BOM与共享语义合并。主已合入A/B的文件不得用A旧整文件覆盖；该快照是文档时点读取，不是最终全候选冻结manifest。当前原生WorldSetup主/A源码仅换行字节不同，已分别记录真实SHA；shader/audit程序输入保持已封存SHA。

功能签、过程/UI动态签、代码规范签仍由独立R对最终共存候选作出。待收口包括修复后的烟/光真实动态与资源/材质、村落自然升级、服务容量/价格/耗时及在途、医院和取消/移动门禁、页面HUD/底导航/生命周期、安全区、实际旧档和原档恢复、A+B固定/随机战斗与奖励/部署/税率共存，以及最终源码/Console/规范/架构和影响复验。当前没有以离线编译、原生author成功或早期210/15覆盖这些签字。


## 2026-12-11 r17当前验收边界

固定101005和随机201001已在B R03实际完整功能链/重启/原档恢复，随机仍有固定Overview残留透层P2，源一行修已集成而动态未复验。A村落缺配置13对象修及原子事务不变、两页文本溢出布局与返回值规范累计已正式编译，text原生120网格及既有Metadata13/26身份通过，真实回调/新录像和剩7case、NPC续链、60003/60016世界8代表、同widget缺配置序列尚待独立新冻结执行。不得将Native制作/已有自然村落升级/两B功能链当完整067/068三签。最新只读保护123548Z及后续新handoff为实际恢复来源，旧保护仅历史。
