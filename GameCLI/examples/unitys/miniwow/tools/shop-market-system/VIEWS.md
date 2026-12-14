# MW-075 页面、组件与反馈

本记录区分源码、原生装配和可见运行结果。这里只记录前两项，动态表现、射线、业务提交和存档恢复须查正式候选的独立证据。路径均相对 miniwow。

## 装配入口与依据

- [组件解码](resources/source-ui.json)提供组件、子节点的几何、颜色、缩放、控制器和列表模板。[独立图像清单](resources/manifest.json)以包名、资源名和 itemId 区分同名图片。ShopGoodsItem 使用 Common 包的 jjc_bg_2。原始调用位置见 [SOURCE-AUDIT](SOURCE-AUDIT.md)。
- 业务源位于 research/code-study/managed/decompiled/HotUpdate/Zombie。下表中的方法栏注明具体使用点。配置源为 config/propShop.xlsx 和 config/propCommonText.xlsx。运行时代码位于 client/Assets/Scripts/Systems/Shop，生成控件绑定由 Oathx 包提供。
- 根漂移检查为 stale，559 个文件中 196 个哈希不同。沿用 [DEVELOPMENT-REFERENCE](DEVELOPMENT-REFERENCE.md) 的变更边界，未写回索引。实际核对 development 下 Systems/Shop/UI/UIShop 的 OpenPage、ReleasePage 和 Unref，Common/UI/UIShopProductList 的 Invalidate、CreateCard 和 OnDestroy。Miniwow 切换时销毁旧页，外层 UISystem 拥有整个 Widget 的打开和关闭。内部商品列表使用目标 XRes.LoadAsync&lt;GameObject&gt;(string, Action&lt;Object&gt;)。每个内部组件请求单独核对象身份，防止快速切换 A→B→A 的第一次回调写入最后一次页面。
- 核对当前 client/LocalPackages/com.oathx.widget 的 UIWidget.Ref、Bind、Unref、VM.Set、MetadataSyncFactory 的 VList.Clear、SyncScrollRect.Add/Remove、SyncSprite.Sync/UnSync、SyncGroup 以及扩展包的 Fancy 同步器。商品和日报使用一个 VList 和一个 ScrollRect 绑定，模板放在 viewport 下并与 content 并列。变化时按身份复用投影或清理后重新添加。移除走列表原生 Remove 和 Unref。SyncScrollRect 不处理 Modify，故不靠替换单个列表元素刷新。固定槽位用私有序列化引用。绑定按钮经 UIShop.cs 内强类型意图发送，购买弹窗改变滑条上下界时暂时解除回调。
- 原生编辑器入口为 client/Assets/Editor/MiniwowMarketSetup.cs。停止状态下主 Agent 通过 client/Library/GameCLI/ShopMarket/views.request 依次提交 preview 和 apply，读取同级 views.response。编辑态预演只在预览场景和临时加载的 prefab contents 构建。apply 使用 PrefabUtility、SerializedObject 和 Oathx.Widget.Editor.WidgetMetadataPrefabGenerator.Generate。每个 Widget 先跑 dry-run，再生成并读回目标数。没有调用含医院迁移的旧 MiniwowShopSetup。
- 720 宽源坐标换算到 1080 宽采用 1.5 倍。UIMarketShop 和 UIShopPurchase 全屏根为双轴拉伸、sizeDelta 为零。页签与刷新装饰贴底，标题及资源栏贴顶，中部商品视口上下拉伸。SafeAreaLayout 映射市场前景，底图填满全屏。居中弹窗保留各自源坐标系内相对位置。交易行沿用此前场景、三列牌、原 Spine 和已适配的主体。

## 来源与消费

|来源组件、原方法|实际组件及入口|数据、变化与退出|
|---|---|---|
|ShopMainPage nm79bk341w，UIShopMainView.OnShow / OnClickTabList / ShowComponent / OnClickInfoBtn|UIMarketShop，GoldTab、MarketTab、InfoClick、CloseClick。说明层 InfoPanel 使用 CommonInfoPage、CommonPopupMiddle、CommonInfoContent 和 InfoClose|ShopShow.Order 对应 18→4，Feature1013 未满足时集市页签隐藏。Resources 和 ResourceIcons 按当前页投影，标题、说明和页签名均用 CommonText。说明开启重置滚动。|
|MarketShopPage sgbfbk341c、ShopCommonComponent 8ve1bk342e，UIMarketShopView.OnRenderGood、UIShopCommonComponent.OnRenderGood|UIMarketShop.PageHost 下异步实例化 UIMarketList。金页商品下边距 139、集市 340，上边距均为 248。UIMarketOffer 对应 Common/ShopGoodsItem，234×333，列数 3，行列间距 6|ShopEntity.GetOffers 解析真实来源；Remaining 和 IsUnlocked 决定剩余、锁定和售罄。ShopGoods.Amount 为每份件数。CommonItem 质量边框按解码控制器页序映射。免费按钮直接请求，付费打开购买框。|
|UIMarketShopView.OnClickRefreshBtn / RefreshGoods / OnSecond，CommonCheckBox|RefreshClick、PromptPanel、RefreshCancel、RefreshConfirm。用原 CommonCheckBox 的 group 淡入及位移，不展示复选框|代币、计数和截止时间读 HomeVillage。业务层检查所有未领取免费项，保留用户批准的额度上限。补货与额度倒计时分开显示，禁用钻石刷新。取消仅清除确认，接受重新检查。|
|ShopBuyPage h9cgi2y，UIShopBuyView.OnShow / OnSliderChanged / OnClickNumList / OnClickBuyBtn|UIShopPurchase。MinusClick、PlusClick、QuantitySlider、ResetQuantity、AddOne、AddTen、AddHundred、ConfirmClick、CancelClick|ShopArea.QuickBuyNum 决定增量，首档不显示加百。ShopSetting.MaxQuantity 与剩余份数共同限制每单。图标旁为每份数量，滑条为份数，价格按份数计算。保留现有库存与持有量提示。|
|TradeMarketPage s72ubk340k，UITradeMarketView.OnChangeTab / RefreshMaterials / OnRenderMaterialItem|UIShop、UIShopOffer，TierClick、TierOptionClick、TierOption2 至 TierOption6、SelectClick、LogClick|已解锁档位切换后在原有卡位更新商品身份、物品、档位与余额。材料和装备分页位置保留。当前范围不提供装备转售。|
|TradeMarketLogPage s72ubk3418，UITradeMarketLogView 的 type 4 购买记录|UIShop.LogVisible、Logs、UIShopLog、LogClose。使用 CommonPopupBig、LogTxtCom，按 550×32 和间距 4 组织滚动列表|GetMaterialTrades 读取北京提交日，显示提交时间、交付件数、名称和实际金币。没有销售来源时销售额为 0。日志层用商品收据，与税收分离。|
|61418 指引|UIHome/Entry201 的真实按钮、UIMarketShop/MarketTab、UIMarketOffer/BuyClick|TaskGuideTarget 使用 Main/MainPage/FunctionBtns/0、Shop/ShopMainPage/tabList/1、Shop/ShopMainPage/ShopCom/goodList/0/buyBtn。共享卡模板只在 FreeHornOfferID 对应卡激活最后一个目标。|

## 反馈与清理

UIExtensions.FlyItemAnimation / FlyToBag、UIShopCommonComponent.HandleNotification、UIMarketShopView.HandleNotification、UITradeMarketView.HandleNotification 为飞物依据。ShopSystem.CommitSelection 提交后使用成功的 offerId 找当前槽位，UIShopOffer 或 UIMarketOffer 启动 ShopFlight。移动过程中不再提交交易。每次实例独立，MovingItem 从图标中心飞向右下相对位置 (−110,−400)，移动与缩小共 0.6 秒。Bag 用 Common/expl_button_6，先淡入 0.2 秒，落点脉冲每段 0.1 秒，延时 0.2 秒后淡出 0.2 秒。Arrival 使用 Assets/Data/Widgets/Shop/Resources/Effects/e_ui_wuping_huode_1.prefab，沿用 RecruitCallingView 的隔离相机和透明 RenderTexture 方案，关闭时解绑相机并释放纹理及舞台。按钮下压复用 BuildingRepairButtonPress 的 0.95 比例与原 ui_short.wav。页签无缩放。确认层以 0.25 秒淡入、0.5 秒纵向位移进入，取消时停止。页面本身未新增源组件中没有的入场过渡。

## 装配记录

主 Agent 生成的本地原始结果存于 client/Library/GameCLI/ShopMarket/。preview-114143.json 的 SHA256 为 7F965F9D30ACF2AEBB318BBC7FC7532C71A537D285E961A3E966FBBA82CF907E。apply-114147.json 的 SHA256 为 E61F85C68E8CDC5B86D5BBEFE11B3612C438DC72086FF9A919402EC4468D6344。首次成功装配中以下 7 项 dry-run 和 generated 的绑定字段数与目标数均一致，每项 issues 为空。

|Unity 预制路径，前缀 client/Assets/Data/Widgets/|VM|目标数|
|---|---|---:|
|Shop/UIMarketOffer.prefab|VMMarketOffer|14|
|Shop/UIShopLog.prefab|VMShopLog|1|
|Shop/UIMarketList.prefab|VMMarketList|1|
|Shop/UIMarketShop.prefab|VMMarketShop|32|
|Shop/UIShopPurchase.prefab|VMShopPurchase|16|
|Common/Micros/UIShopOffer.prefab|VMShopOffer|7|
|Shop/UIShop.prefab|VMShop|18|

装配结果仅证明当前记录中的预制及绑定已生成。可见动作、按钮命中、动画时长、跨日窗口、购买和重启结果须在冻结候选中分别核实。
