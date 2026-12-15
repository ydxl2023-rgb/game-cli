# Q08–10 第一轮开发交接

2026-12-15，基于 Q0。仅调整下述 C# 和制作入口，未启动 Unity、改数据库、改配置或手写 YAML。未自验。编译、原生预制应用、代码与架构检查和录像复验由集成与独立验收执行。

## 原因与沿用机制

- 原件及录像见 [trade.md](trade.md)。参考库 drift 检查 python skills/oathx/references/development/index_sources.py 返回 stale、559 文件，未覆盖基线。查阅 development 的 Shop/Common/UI/UIShopProductCell.OnDestroy 释放 VM，目标 UISystem.OpenWidget、LoadAsyncWidget、UIResourceManager.BeginLoad / CompleteLoad、GameUILoader.LoadAsync 与 SyncSprite.Sync。Miniwow 的 com.oathx.bundle/Runtime/XRes.cs DoLoadAsync 本地编辑器分支在 AssetDatabase.LoadAssetAtPath 后 yield WaitForEndOfFrame，回调晚于同帧文本。SyncSprite 路径分支在回调前清图，目标 UIResourceManager 缓存命中则同步通知。集市原每次切换另发列表模板 XRes.LoadAsync，已显示新页标题和底栏。
- Common/UI/WidgetSpritePath.Prepare 按地址去重，使用同一 UIResourceManager 的 LoadAsync<Sprite> 及已安装 UIDefaultCacher。按真实回调计数，包括加入在途请求的消费方。无固定等待、截屏、遮盖或新缓存。失败沿框架错误日志，铁匠和拍卖行回原打开失败分支，集市释放请求可重试。资源准备时保留原主城，准备完成才请求页面呈现。
- Q08 的 BlacksmithSystem 在原 openingRequest 所属期内按 GetRecipes、库存及 Recommend 准备图、品质框及头像。ShopSystem 对交易行当前档和实际转售列表准备物品、卖家图和框。关闭、换请求或会话结束后旧回调不再打开旧页。零额收款由 BlacksmithSystem.OnAction 检查当前店余后直接返回，无第二次保存或 HomeVillageChanged，不改 BlacksmithEntity 的业务记账。
- Q09 的 ShopSystem 在打开时按 GetOffers 及 ShopShow 准备两页当前商品、币种、价格及页签图。marketRequest 只拥有首次资源准备至打开完成，CloseShop 清除。UIMarketShop.SetTemplate 接收同一原模板，每次切换仍由 ReleasePage 解绑并移除旧组件，再按当前页边距实例化、Ref、Display。移除旧列表的异步等待字段，保留原列表、滚动、卡片和任务目标。若打开后更换了等级组、进入其他材料档或出现新转售条目，新图仍走正常异步路径。缓存归属和释放沿框架会话，不引入自建全局字典。
- Q10 的 Common/common_bg_9 图块由 tools/equipment-system/resources/manifest.json 的 g1d8o2bx/q2mybk3404 定位。MiniwowForgeCatalogSetup.Supply 和 MiniwowBlacksmithConfirmationSetup.AddQuoteTitle 共用原固定标题生成逻辑。复用语言 TEXT_TRADE_CONFIRM 30322「确定购买」，从导出 bytes 读取，按既有 1.5 比例将 370×45 源尺寸标题居中放入 610 宽 Quote 顶部；沿用标题字体、描边，关闭射线。该标题为生成时固定文案，不承诺运行时语言切换。未改补给确认、取消及单独制造流程。

## 仅集成执行的原生增量

停止播放、编译完成后，在 client/Library/GameCLI/EquipmentSystem/blacksmith-layout-request.txt 逐次写入下列命令。每次等新 blacksmith-layout-result.json 的 action、ok 和 sha256，避免读取旧响应。先核对 preview 返回路径 Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab 和 expected，再按预览哈希应用。

1. quote-preview
2. quote-apply <第一步 sha256>
3. quote-verify

应用只在 Quote 直接子级缺失时加入 SupplyTitle，读回 matched=true、text=确定购买。没有新增 Binding，不需重生成页面或重导 Excel。

独立复验需保留点击至首帧的时间，核验冷开三店、转售、切页、快速关闭重进和 61418 原按钮身份。再查同帧收款派发和保存次数、补给取消与另点打造。不能用准备时间掩盖冷开延迟，资源加载异常、操作前后若发生库存或任务更新须分别记录。
