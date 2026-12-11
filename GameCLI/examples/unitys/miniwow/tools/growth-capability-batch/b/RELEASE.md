# MW-033 B 开发交接

本目录是隔离交付；B 没有操作共享 Unity、修改产品 Excel、运行用户存档或更新工单状态。实际集成和独立运行结果由 M/R 补充，本文不作为通过证明。

`release.json` / `release.patch` 是最终源码清单与哈希；`candidate/client/` 保持产品相对路径。M 已合并的 BuildingEntity、HomeVillageEntity、HomeSystem.Settlement 以 M 当前版本为准，核对补丁即可，不整文件覆盖探索或其他集成改动。其他共享 Home/Scene 文件也只合本补丁中的表现差异。不得重新运行 prepare_core.py 等早期制作脚本覆盖最终候选。

## 已完成的机制与源码

| 原作输入、状态、动作及提交 | 当前机制与本次增量 |
| --- | --- |
| BuildingData.LevelId/NextBuildingLevelCfg；UIBuildingPanel.Refresh、OnClickUpgradeBtn；BuildingProxy.UpgradeBuilding、OnBuildingUpgradeFinish | 沿用集合 BuildingEntity、HomeVillageEntity.Snapshot/Commit 和现有经济存档。PassedBoss=8 读取原 passedStages；没有第二通关集合。请求携带实际展示的 expectedLevel，重复或过期输入拒绝。本批仅支持 BuildSeconds=0，非零明确拒绝，不虚构计时队列。 |
| 铁匠60002002 PassedBoss101004、70001×1100；医院60018002 GuildLevel2、70001×280 | 两组参数共用同一事务。医院等级源表本来已在；GetService 当前级价格、耗时和商品消费者继续沿用。原 ConsumableProxy.GetGoodPrice 同为 Mathf.RoundToInt，因此医院50×1.03→52；恢复时间仍5−1=4秒，容量仍3。不能将原本就有的完整等级表称为本批全部计时升级交付。 |
| UIEquipmentShopView.UpgradeFinish刷新panel并PlayUpgradeEffect；UIShopUpgradeView.OnShow差集NormalFormula | 原铁匠页增加实际等级、下一等级费用/条件、升级按钮及原Go。升级提交后播放成功粒子并打开独立成功页，展示精确前后级和新开放的配方差集。退出关闭页面，已提交结果不回滚。 |
| UIUtils.ShowUIEffect／DestroyUIEffect：已有GGraph/GoWrapper所有权，根pos/rot=0、scale=1 | 复用现透明UI相机机制（HomeOperationArrow、RecruitCallingView），234像素/原世界单位；原粒子用现MiniwowOpeningEffectsSetup.CreateEffect重建。成本满足才启用原loop，原one-shot以实际IsAlive结束，关页释放实际相机/RT/实例，不另造超时。 |
| 原60002002.NormalFormula包括旧110001～5与绿110101～5；UICommonEquipment Tier×10；交易只核职业、预约/库存与本人钱包 | Excel负责10配方及实际属性、材料、售价、品质。Level是首次开放的建筑级；Tier1显示10级，与英雄等级没有等同关系。现预约→召回/适用税→Point60002→0.5秒成交→2秒动作及2+4反馈的业务代码和时钟保持。只扩现反馈的实际装备表、trim几何及品质框。 |
| 原110101、110104增强0级基础属性 | 110101：护甲82、生命987；110104：攻击69、生命439。沿用已批准的确定性基础属性，不增加未知服务器随机词缀、战力算法或英雄10级门槛。 |
| 60861/60862 三参数(1,1,1)；源61310(1,2,1)、61312(1,2,0)及装备消费者共同说明参数顺序 | Tier／Quality／EquipmentType。累计制造/交易观察从现forged/sold按实际配置元组统计；普通旧观察仍保留。没有按工单或60861、60862特判计数。当前源码不含原服累计比较实现，本批使用当前两个等级已配置的精确元组，不宣称已覆盖后继所有语义。 |

原 BaseBuildingController.PlayUpgradeEffect 声明存在，但当前原反编译文件没有调用它；不能据此擅自追加世界 ef_ms_shengji_jianzhu 动作。原 WeaponStore2 的模型节点和依赖已精确恢复；首级与二级引用同10个原网格/同材质，17个Transform来自二级原对象。该静态模型与现首级导出的历史范围一致，保留原炉火ParticleSystem/Renderer omitted清单，不把其说成本次两种UI升级特效。

## 原资源及正式制作输入

- `configuration-contract.json` 是给 M 的合并需求。现 HomeBuilding60002 沿用 M 已合 Name30601/Npc30642/EntryGuide1000001/GuideConversationID0；原 UIEquipmentShopView 另读全局 ForgeGuideConversation8000005，二者不是同一字段。
- `imports.json` 是独立PNG来源、目标和SHA；`sprite-layout.json` 是10把实际装备的原未裁尺寸/offset/packed尺寸；`equipment-gears.json` 保留CommonEquipment品质0→common_bg_21、品质1→common_bg_22原GearIcon映射。
- `UIBlacksmithUpgrade*.json` / `.materials.json` 为正式 UGUI 输入。结果列表是原 SingleRow、居中、columnGap−24，产品1.5倍率后cell231×235.5、间距−36。原成功页直接池化 TbItem.Icon，未添加原页没有的品质框、星或等级；卡片/确认/英雄装备页仍使用原品质框。
- `ShopUpgradePage-animation-source.json`、`RewardPanel-animation-source.json`、`upgrade-animation.json` 为原两层in轨道及现原生动画工具的输入。只转换已有alpha/scale轨道，保留原时间和ease5/26/29。
- `building-upgrade-effects-source.json` / `-imports.json` 是现collector产生的两种原粒子及依赖；贴图在 `isolated/client/Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/`。仅拷该目录三个PNG，不拷隔离目录中的旧试作Blacksmith/UpgradeEffects副本。
- R 的原bundle/manifest/CRC/MD5/长度证据在 `../acceptance/UPGRADE-EFFECT-*.json`；原bundle在产品 research/downloaded-bundles。B已实际运行现collect-effects到隔离root，未导入Unity。
- `weapon-level-two/scene.json` / `asset-manifest.json` 是二级原节点与首级已安装依赖的精确映射。原生制作直接复用 Assets/Data/Scenes/Home/Opening/weapon-built 下已有GUID，不再重复导入网格/材质。

## M 独占 Unity 的执行顺序

使用现 `tools/hospital-ui/bridge.ps1` 的 UnityCLI 和正式 VM 生成器。先完成源 Excel 合并及导出，再生成所有受影响VM，不手写生成类。以下是具体调用对象及先后；读取各Preview的当前返回值再传给Apply，不用历史hash。

1. 合并源码；导出QualityFramePath等实际源表；正式生成VM；compile、Console。
2. 按imports导入并核SHA（已存在目标先比较内容、保留GUID）；将隔离Common/Micros/BuildingUpgradeEffects三个PNG导入对应目标。共享Native模型/预制/表仍由M单写。
3. `ugui UIBlacksmithUpgradeEntry --json <B>/UIBlacksmithUpgradeEntry.json --manifest <B>/UIBlacksmithUpgradeEntry.materials.json --prefab Assets/Data/Widgets/Common/Micros/UIBlacksmithUpgradeEntry.prefab --no-scene-replace`，先加`--dry-run`，再正式执行。对UIBlacksmithUpgrade同样操作，目标为Assets/Data/Widgets/Blacksmith/UIBlacksmithUpgrade.prefab。
4. 新cell添加UIBlacksmithUpgradeEntry组件，正式widget-metadata（先dry-run），VMBlacksmithUpgradeEntry只绑定Icon。后续Native作者保留此Metadata，并绑定其原trim数组。
5. 通过 `call --invoke-type MiniwowBuildingGrowthSetup --invoke-member <方法> --args-json <数组>` 调用：ApplySpriteImports；PreviewEffects→ApplyEffects(sourceHash)；PreviewUi→ApplyUi(forgeHash,resultHash,entryHash)。现作者只操作指定既有预制及正式导入的新预制。
6. 对下表受影响Widget执行正式widget-metadata，先dry-run再执行。特别复核结果Recipes为ScrollRect，原型是viewport的直接子节点，不是content子节点。
7. PreviewModel→ApplyModel(sourceHash)；PreviewPurchaseBindings→ApplyPurchaseBindings(sceneHash,recipesHash)。两项各自紧接当前Preview，避免别人的场景保存使hash失效。
8. 重新compile和Console，按现统一布局/安全区规则核对新结果页和变化区域，再冻结当前候选给R。B没有把静态代码检查当成Unity编译或运行通过。

| Widget | 新增/变化的正式绑定目标 |
| --- | --- |
| UIBlacksmith / VMBlacksmith | title→Title；upgradeVisible→UpgradeVisible；upgradeAvailable→UpgradeAvailable；upgradeRequirementVisible→UpgradeRequirementVisible；upgradeCost→UpgradeCost；upgradeRequirement→UpgradeRequirement；upgradeClick→UpgradeClick；upgradeGo→UpgradeGo |
| UIBlacksmithEntry / VMBlacksmithEntry | itemFrame→ItemFrame |
| UIBlacksmithConfirm / VMBlacksmithConfirm | resultFrame→ResultFrame；paperFrame→PaperFrame |
| UIBlacksmithHero / VMBlacksmithHero | equipmentFrame→EquipmentFrame |
| UIBlacksmithUpgrade / VMBlacksmithUpgrade | closeClick→CloseClick；previousLevel→PreviousLevel；nextLevel→NextLevel；recipes→Recipes(ScrollRect) |
| UIBlacksmithUpgradeEntry / VMBlacksmithUpgradeEntry | icon→Icon；其他geometry为Native序列化引用，不是VM绑定 |

## 验证、边界与合法输入

`code-review.json` 使用当前35规则，23候选C#零error。唯一OX015指向编辑器作者查找已存在的Model挂点，属于原生装配，不是运行时UI查找。B未执行正式项目architecture、Unity编译、Play、Console或UI录像；这些仍由M/R在最终集成候选执行。

source drift仍为stale559/196，未刷新基线。实际核对了源BuildingProxy/BuildingData/UIBuildingPanel/UIEquipmentShopView/UIShopUpgradeView/UIUtils/ForgeProxy/UIEquipmentDealView/UICommonEquipment/ConsumableProxy，以及目标UIWidget.Ref/Active(bool)/Deactive/ReleaseBinding、UISystem.OpenWidget/CloseWidget、SyncScrollRect/SyncGroup/Fancy调用和现成功页面/清理路径。目标CommonText只有Get(id)，因此格式化用string.Format，不能按文档写不存在的Get(id,args)。参考RewardEntry的近期嵌套解绑变化已阅读，本次cell没有新增嵌套VM，保留同一VList避免重复订阅。

R建议两次独立的真实六章检查点，各正常升级/手领60860后制造：125(Tank0)/110101和139(Mage3)/110104。两配方均18铜、8兽爪、67玩家金币，售价185为英雄本人金币。原8+6兽爪不够同档制造两把，不能测试时补2个或谎称循环来源已完成。用户原档和合法来源收据由M/R本轮保护、核对；本目录没有用户存档内容。

验收至少观察升级前后真实金币/级别、医院服务52的实际扣费/收入、五旧配方保留/五绿配方开放、两种职业/材料不足/职业拒绝、实际0.5秒前后交易及取消/重复、任务手领收据和完整重启。新RT和ParticleStage应在普通关闭、结果关闭、停用/返回登录以及one-shot实际完成后按其所属页面生命周期释放。通用消费者上的可选原粒子字段保留对现旧Inn预制的兼容；本批Native只给医院/铁匠装配，不扩Inn经营。
