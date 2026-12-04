# MW-062 原作方法与目标机制

2026-12-04，开发 B 的源码阅读与实施对照；开发自检及M集成不等于R独立签收。原版本为本地 wxecf0e106809a477d，HotUpdate.dll SHA256 `744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415`；逐文件 SHA256 见 source-sha256.json，原表选行见 original-config-selection.json。无原服交易调用。

## 制作

原 `Zombie/UIForgeView.cs` OnShow / GetCurNum / GetMaxNum / OnClickForgeBtn：输入 buildingId、CfgHeroEquip；数量四舍五入，1～10，按 FormulaCost 检查每种材料，最大值取材料整除最小值；关闭只是关闭页面。`ForgeProxy.ForgeEquipment` 根据装备类型查所属建筑，提交 buildingId/forgeId/num；仅成功 ack 把新装备实例加入仓库、调用关闭回调并播放制作完成页。`UIForgingView.OnShow/OnHide` 的1秒进度发生于成功返回之后，隐藏释放 NPC Spine，动画不拥有发装权。失败 ack 不入库、不关闭成功页。

目标 `BlacksmithEntity.SelectRecipe/ChangeQuantity/GetMaximumQuantity/Forge` 与 `HomeVillageEntity.ExecuteBlacksmith`：选择不扣费，操作复制整个村庄候选，逐材料校验后统一扣费/增加单调装备 id 和 forged 统计，Commit 一次，随后 Cancel 清选择。沿用该机制，补实际入口的数量/非法选择保护及重复确认。产品差异是离线原子候选替代服务器 ack，已存在1秒展示，不能让展示再发装备。仅首级五种普通武器，不新增随机词缀、强化或其他建筑。

## 交易、取消与归属

原 `UIEquipmentDealView.OnShow/OnRenderDealList/OnClickDealBtn` 以明确 heroData 与 buildingId 打开页面，按装备实例展示。TradeType.Common=999 或英雄 TradeType 匹配才可交易，费用从英雄 Gold 支付。`ForgeProxy.DealWithHero` 标记 dealing 并通知世界移动；`BuildingHeroStateBuyEquipment.OnEnter/BuyEquipmentProcess` 到建筑后0.5秒提交 `ForgeProxy.SellEquipment(equipmentId, heroId)`。`OnSellEquipment` 仅成功 ack 更新 heroMeta、移除仓库实例，返还旧装备由 ack.revertEquip 表达；失败不假定已交易，dealing 会解除。`OnBreak/OnExit` 停止移动与 timer；Break 清目标装备、解除占用。`ForgeProxy.HandleNotification(DeployHero/BreakHeroBuyEquipmentAction)` 和 OnSecond 的15秒过期负责清理未完成占用。

当前目标 `BlacksmithEntity.SelectHero/Sell` 按明确selectedHero（旧入口未显式选择时只兼容primary）与shelf装备instance执行；选择时校验HeroCollection归属，提交时再次校验归属、职业Common或匹配、该英雄余额和库存。通过M的ReadHeroGold/SpendHeroGold区分primary和heroGoldById；所有扣费、旧武器返shelf、新归属、收入与sold在HomeVillage的同一候选/一次Commit完成。不会把选中英雄的装备或余额投影到另一英雄。取消/关页只清 pending，重复确认因选中实例已消费被拒绝；新合法事务须重新选择。产品必要差异：延续当前已交付的明确确认后直接离线提交，不在本批另实现原作世界取货 AI；必须如实说明，不宣称完整原作移动流程一致。

## 属性与计数

原 `HeroData.SetData` 从 HeroMeta.attr 读取权威属性、equipmentMetas 按 EquipmentType 保存；`UpdateEquipment` 按类型替换。`GetAttribute` 仅在 TotalAttribute.Addition 非 None 时使用 `base * (1 + addition/10000)` 后转 long；该方法不能证明服务端如何叠装备。`GetEquipmentAttr` 返回首个匹配装备/词缀属性，不能拿它当全部装备求和公式。`UIEquipmentDealView` 由 `defId*100+enhanceLevel` 查增强表显示装备属性。

已证五配方全部 Weapon=1。增强0绝对属性：110001 Armor60/Health724；110002 Attack50/Health322；110003 Attack91/Health322；110004 Attack50/Health322；110005 Attack30/Health322。属性4100/4101/4107分别为 Attack/Health/Armor。M已先合并BlacksmithHero的57行BaseAttack/BaseHealth/BaseArmor与五配方Slot/Attack/Health/Armor，再正式导出；B不手改生成文件。`CaptureAttributes(village,heroId)`只接受真实归属英雄，读取该英雄当前唯一武器归属，返回独立原单位基础/装备Attack/Health/Armor、equipmentIds和AttributeVersion，不新增属性缓存真值。CountEquippedHeroes/CountEquippedPieces/GetEquippedSlots分别统计真实人数/实例/部位。用户已明确批准060独立本地v3换算：HP ceil(totalHealth×100/576)、attack floor(totalAttack×20/60)、armor floor(totalArmor×100/576)，currentHP再按合法healthPercent计算；这是产品本地规则，未宣称原服公式。062接口始终保留原单位，消费换算只发生在060冻结快照中，详见CONTRACTS及MW-060-MECHANISMS。

人数=拥有至少一件装备的真实英雄数，件数=装备实例数，部位数=英雄实际装备类型的去重数；三者不能互换。当前合法产品仅武器，不能为多部位测试暗造裁缝/首饰能力；通用归属数据设计与后续真实配方范围需区分。

## 框架复用与差异

已读共享 development-rules、development入口/CONFIGURATION/SYSTEMS/FRAMEWORK、battle开发/验收、Actor开发、Widget及Miniwow group-battle；漂移见 source-drift.json，stale/559，未刷新。目标 `UISystem.LoadAsyncWidget` 用 loadingMap请求身份取消关闭后迟到创建；`OpenWidget<T>(Action<T>,Transform=null)` 返回接受而非就绪；关闭使用 `CloseWidget(Type[],Action=null,immediate)` 移除loadingMap。沿用现有 BlacksmithSystem 的 pending request ownership / named subscription / Invalidate / Close路径，不另加相同页面取消代次。目标 `UIWidget.Ref/Bind/Unref/Send` 使用Metadata及同步UISender。参考发展工程的状态/VM/事件职责沿用，业务公式和原 Proxy 网络不复制。最终仍须M执行全代码/架构检查、Unity编译和R独立运行。

## UI源复核修复（冻结增量v3）

ShopHeroDeal.n41源Common/common_bg_6 tint=(186,161,109,255)，不是白刷；HeroLevel.title align1/vertical0→UpperCenter，白色。ShopHeroDeal.n57 EquipmentLabel为(240,221,184,255)居中；原sprite有border才Native Sliced，不猜新增九宫格。HeroGold独立于主页面Gold，CanvasGroup/Mask等显式Unity fake-null检查。

原EquipmentShopPage.page controller只管paper/shelf/heroCom，不管recommendCom。UIEquipmentShopView.RefreshRecommend与RefreshPage分离；UIShopRecommendCom.Refresh既无dealHero也无forgeHero时status2，依旧显示60002.NPCIcon/NPCName与ShopRecommendCom.n46原说明。本批只恢复这一静态状态2结构，不实现RecommendForge服务器推荐、升级/探索导航或新增业务。完整page/ShopRecommendCom controller见original-shop-recommend-ui.json。NPC严格为CharacterIcon/NPC/hero_1，item hjka13i1，atlas100，148×217 packed位于400×350，offset119/126；派生还原padding后按原350×300 loader/.9/center-bottom/FillNone换算。两固定文案留source-commontext-request-062-ui.json本地化资料，当前直接写预制Text静态值；原BBCode仅转UGUI color标记，不增加VM字段或虚称语言切换。

等级从BlacksmithHero.BaseLevel源字段读取，与已核对57行初始level1属性同源；不依赖尚未安装060 FightModel，且不新增成长。

## UI根pivot与列表重核（冻结增量v5）

旧child-only解码遗漏了组件block0根pivot，导致装备与等级坐标错误，已按原字节修正。CommonEquipment的root160×160/pivot(.5,.5,false)、子级scale.5、原(-37,-39)，按GObject位置/缩放后绘制左上=(3,1)；原equipmentList无margin、SingleRow、viewWidth303、template92，GList.HandleAlign使用整数offset105，故现1.5画布equipment root=(439.5,88.5)，保留120×120原尺寸。HeroLevel的root70×70/pivot(.5,.5,true)令(130,122)为中心，经过HeroHeadPro的.8和画布1.5，badge左上=(118.5,104.4)，text=(124.5,123.6)。原block0/package/item/hash与完整计算见equipment-root-pivot-evidence.json/equipment-list-layout-evidence.json；派生10节点rect见equipment-geometry-v5.json。不是按截图尝试偏移。RecommendationMessage原autoSize0固定宽高，Native Wrap/Truncate/非BestFit，702×120和原锚点不变。
