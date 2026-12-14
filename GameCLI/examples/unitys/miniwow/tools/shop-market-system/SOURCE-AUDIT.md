# Shop 资源准备阶段：原机制只读核对

2026-12-14。按用户最新收敛，本记录仅服务资源准备；未实现商店业务、未操作 Unity、未签功能或 UI 正式验收。源码为原包反编译客户端，不包含原服务端。下列路径相对产品根。主 Agent 后续可据此准备资源，准备完成即停。

## 读取与方法

已读根/产品 AGENTS、miniwow-project、development-rules、AUTHOR-STYLE、Shop development Skill、development README/CONFIGURATION/SYSTEMS、`NEXT-SHOP-MARKET-SYSTEM-PLAN.md` 全文和商品目录 CSV。SV Shop Skill 提供框架职责约束，其 Recharge/礼包业务和资源不作为 Miniwow 商品页的来源。

`python skills/oathx/references/development/index_sources.py` 返回 stale（files=559），含 development ShopProductCell/VMShopProductCell/VMShopProductList/UIShopTab/VMShopGroup、XEventDispatcher/XPluginManager/XEntity 等变化。未更新结论或刷新 baseline，本资源研究不把旧 development 结论当新实现依据。

实际只读执行既有 `tools/first-battle/fidelity/exact/decode_ui.py` 的 load_package/component（截取 main 前定义），解码原 `shop_fui.bytes` 和 `common_fui.bytes`，核对 children、controllers、transitions、列表模板；并按本地保存的 `GButton.reference.cs.txt:466–537` 读按钮扩展。未写生成文件。Shop 包 SHA256 为 `a271ee490785e38dba16d47ec94b4e835bf4a8cabaec7c3d1d33d2f1c636d57f`。

注意：`extracted-resources/fairygui/**.json` 只是包条目元数据；`tools/opening/audit_original_ui.py` 只读基础几何。后二者不能证明控制器/动画已恢复。完整解码器能读过渡轨道，但并不执行 FGUI 布局或证明 Unity 播放一致。

## 原页面和公共依赖

|页面 / 原 ID|必须准备的实际结构与资源|原代码证据|
|---|---|---|
|ShopMainPage / nm79bk341w|720×1560；titleTxt、closeBtn、infoBtn、tabList、resList；背景 jishi_bg_6，Common/common_bg_6_3、common_title_25_0、jjc_title_7、hub_bg_7；CommonPageTabButton、CommonRes、BackButton、CommonButton2|`research/code-study/managed/decompiled/HotUpdate/Zombie/UIShopMainView.cs:82` 按 Feature 过滤；`:131` 切页销毁旧组件并更新资源栏；`:159` 异步组件；`:167` CommonInfoPage|
|MarketShopPage / sgbfbk341c|goodList、refreshBtn、costLabel、freeNumTxt、freeTimeTxt；jishi_bg_5/2/3/4；CommonButtonBig、Shop/CostLabel；state 0/1/2 为有免费刷新/钻石刷新/无刷新|`UIMarketShopView.cs:118` 请求并排序；`:161` 免费按钮、余量、售罄/锁定；`:204` 未领免费二次确认；`:246` 倒计时|
|ShopCommonComponent / 8ve1bk342e|goodList；与集市共用 Common/ShopGoodsItem，非现交易行三列卡|`UIShopCommonComponent.cs:80` 读 showCfg.ShopType；`:96` 周期限购/条件锁定|
|ShopGoodsItem / Common sgbfbk341r|nameTxt、remainTxt、lockTxt、itemCom、buyBtn；jjc_bg_2、common_bg_6_2；sellout 0=普通、1=售罄、2=条件锁定；内嵌 BuyButton2/free 0=普通、1=免费、4=无钱，costNoEnough 0/1|`UIMarketShopView.cs:161–201`；`UIShopCommonComponent.cs:96–148`|
|ShopBuyPage / h9cgi2y|BlurBlackBG、CommonPopupMiddle、CommonItem；nameTxt、descTxt、numTxt、CommonSlider（shop_bg_4/3 与 CommonSlider_grip/common_icon_23）、加减 CommonButton2、numList/NumButton（common_button_17）、CommonButtonBig、CloseButton；common_bg_6/5|`UIShopBuyView.cs:79` 区域 QuickBuyNum、名称说明/每份图标、滑条；`:127` 数量费用；`:158` 快捷数量；`:170` 确认分支|
|TradeMarketPage / s72ubk340k|保留现三列材料卡 MarketBigItem；ShopScene、BuildingPanel、TierBox、PageList、CommonRes、LogBtn；Tabs 材料/装备、IsEmpty；TierBox popup/item 仍需按真实引用闭合|`UITradeMarketView.cs:150` 原镜头/NPC；`:178` 清理；`:282` 列表；`:358` 按物品 Tier；`:443` 卡片|
|MarketBigItem / myukbk3425|goldshop_bg_11/9/5/12、Name、Item、ExDesc、BuyBigButton(common_button_3_0)，IsEmpty|`UITradeMarketView.cs:443`|
|MarketItem / s72ubk340z|是装备分支卡：CommonEquipment、HeroHead、BuyButton、jjc_bg_2、goldshop_bg_5；IsEmpty/Type。准备原依赖不代表装备转售业务完成|`UITradeMarketView.cs:387`|
|TradeMarketLogPage / s72ubk3418|BlurBlackBG、CommonPopupBig、common_line_2、common_bg_8、cons_icon_1；Gold、Logs/Shop LogTxtCom(s72ubk341a)，虚拟滚动列表|`UITradeMarketLogView.cs:37` 请求；`:78` type3 销售/type4购买格式，毫秒时间转本地|
|CommonCheckBox / Common fhdg68|content/content2、btnConfirm/btnConfirm2、btnCancel、btnCheck/CommonCheck；OnlyConfirm、twoRow；common_bg_15、common_line_2/1、CommonButtonBig、BlurBlackBG|`UIMarketShopView.cs:225` 刷新确认（showCheck=false）；`UICommonCheck.cs:54–140` 赋值与确认/取消|
|CommonInfoPage / Common k25zbk34cv|CommonPopupMiddle、common_bg_6、CommonInfoContent 内 content 滚动文本、CloseButton、BlurBlackBG|`UICommonInfoView.cs:17–43` title/content、打开重置滚动|

两显示表行不是按 Id 排序：`research/config-study/tables/tbshopshow.json` 原顺序为 GoldShop(18, Id3) → Material(4, Id1)。金币页 Function_76、资源 70001、CoinMarket_Title/Info；集市 Function_44、资源 70001/83008/70008、Market_Title/Info，Feature1013。按配置实际内容准备页签和资源栏图标，不能复制 ShopMain 二进制里历史示例标题/页签作为当前真值。

## 动画、声音、Spine 和特效

六个页面 ShopMainPage、MarketShopPage、ShopCommonComponent、ShopBuyPage、TradeMarketPage、TradeMarketLogPage 均无 FGUI transition；不要凭 SV Shop Skill 新加商城进场动画。存在于公共依赖的动画仍应保留：

- CommonCheckBox `in`：group alpha 0→1，0.25s，ease5；group y591→541，0.5s，ease26。`UIView.cs:66–70,98–104` 取得并打开时播放 `in`。
- CommonCheck `in2`：n22 缩放 0→1、0.333333s、ease26；旋转 -10.35→2.71（0.291667s），再到0（0.125s），ease31/customEase记录为空。不是本刷新确认必播：该分支 showCheck=false；不能凭存在认定已播放。
- CommonItem `anim`：border/icon 横向缩放 0.56→1.35→0.9→1，每段0.133333s/ease5，并有 tag/title/n21 的位置轨道，总0.4s。此为公共组件动画存在证据，Shop 买入代码调用的是飞物，不是直接 Play(anim)。
- HeroStar `anim`：icon scale1→1.5、0.5s、ease5、repeat=-1/yoyo；是否展示由物品星级决定。
- 原按钮扩展：BuyButton/BuyBigButton/BuyButton2/CommonButtonBig/CommonButton2/BackButton/CloseButton/NumButton/CommonButton 均 sound=null、volume1、downEffect2、value≈0.95；CommonPageTabButton mode2/downEffect0，CommonCheck mode1/downEffect0。按钮 down 缩放不是 FGUI transition，准备时不能遗漏。上述为组件默认值，实例 override 仍需制作端核对。
- 原 `StartGame.cs:65–66` 设置默认按钮音 `Assets/Data/Audios/Sound/ui_short.wav`；恢复音频实际为 `extracted-resources/assets/data/audios/sound/ui_short.0.m4a`。六页和已解码公共过渡未见专属声音轨道；不是全应用无其他声音的结论。
- 交易场景 `UITradeMarketView.cs:164,490–521` 加载 `Assets/Data/Spines/e_ui_bg_trading_1/e_ui_bg_trading_1.prefab`，同时展示 role_01 并播 idle；`OnHide:178` 取消 cts、销毁 Spine、恢复 Home/镜头。现产品有 `client/Assets/Data/Widgets/Shop/Spine/` 的原 skel/atlas/png/Skeleton/Atlas/Interior.mat；role_01 在 `Assets/Data/Scenes/Town/Spine/role_01/`。应复用并核材质/骨骼，不重复导入。
- BuildingPanel `UIBuildingPanel.cs:58,113` 分别加载 `e_ui_shangdian_shengji_1` 和 `_2`；`:116` 销毁升级特效。现产品 `Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/` 已有对应 prefab。保留本次实际页面的升级表现依赖，不据此扩大建筑业务。

飞物完整链：`UIExtensions.cs:143–211` 从 Common/CommonItem 建图标，起点为商品槽中心，终点为 Common/BagImgCom（图为 Common/expl_button_6），原坐标(root.width-110, root.height-400)；0.6s/ease数值10，图标移动并缩到0；落点创建 `e_ui_wuping_huode_1`，背包图 scale1.1/0.1s/repeat2/yoyo，先淡入0.2s，完成后延迟0.2s淡出0.2s并销毁。图标不接收点击。购买通知后触发，不能把飞完才到账当原扣费语义。

原调用：`UIMarketShopView.cs:109`、`UIShopCommonComponent.cs:74` 在 oldGoodsId 对应旧卡片位置飞出；`UITradeMarketView.cs:222` 材料 Item 飞出，`:237` 装备 Equipment 飞出。ShopBuy 自身关闭确认窗，不持有飞物。

原落点特效现有提取文件：`extracted-resources/assets/data/effects/prefabs/e_ui_wuping_huode_1.prefab.json` 和同目录 AssetBundle 子资产、`_serialized/...prefab.bin`。该 JSON 只有根组件引用，不是可导入的 Unity prefab；必须沿既有原生特效恢复工具恢复粒子/材质/纹理/Shader真实依赖，不能把 JSON 当成完成资产。此只读快照未在产品 Assets 找到同名 prefab。`expl_button_6.png` 当前可在 Battle/Images 找到；通用归档规则应由制作端处理 GUID 与共享引用。

## 资源准备应交给主 Agent 的清单

1. 按上表准备六页面和实际列表模板；集市/金币页共用 ShopGoodsItem，不复用交易行 MarketBigItem 冒充。
2. 源图闭合：Shop jishi_bg_2/3/4/5/6、goldshop_bg_5/9/11/12、cons_icon_1、jjc_bg_2；Common 背景/标题/线条/按钮/滑条及控制器 gear 图标；Function_44/76 页签。只按真实引用导入，避免全包铺量。
3. 按79原商品 `tbshop.Goods/Price` 与 tbitem 的 Icon/SmallIcon/Quality/Tag/Tier/Star 闭合商品/币种/槽框；至少包括70001、70008、70049、83008、83009、81001等实际消费图标。以源表为准，不以名称相同推断是同一 Sprite。
4. 公共确认/说明页、背包飞物图、默认点击声、落点特效；保留上文实际公共动画和按钮反馈。字体可复用 `Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf`、hanyijingkai.ttf。
5. 复用交易行 Spine、role_01、BuildingUpgradeEffects，逐项核现有原生依赖和引用。资源产出先 dry-run，再按正式 UnityCLI/AssetDatabase 流程导入与绑定，保留原 meta；本研究不执行它们。

## 保留的业务易错点（未实施）

`ShopProxy.cs:183–234` 的列表/刷新请求由服务器回包，并按 LockHide 过滤；客户端没有原服务端供货算法。`ShopGoodsMeta` 的 price 是列表，原卡/弹窗只显示首价不授权产品忽略其他价格。`UIShopCommonComponent.cs:47` 硬传 MineWar 是原代码问题，不能给金币商店沿用。集市原刷新检查在遇到首个免费品后 break（`UIMarketShopView.cs:215–220`），产品若要求任一未领免费品都提示，应按已批准要求实现而非复制该漏洞。当前阶段不实施这些业务修改。

本次已实际读 ShopProxy/六页/公共确认说明/UIView/UIExtensions/UIBuildingPanel/UICommonItem/StartGame。最新用户要求收敛后，完整 PlayerProxy、全部协议/原表逐字段审计和 Shop/HomeVillage/Task/Hero/Building/Search 消费者对比不再继续；商品目录全文已读不冒充所有原表逐行复审。未来业务实施前仍必须补足对应实查。本记录不是系统参考机制审计完成或验收签字。
