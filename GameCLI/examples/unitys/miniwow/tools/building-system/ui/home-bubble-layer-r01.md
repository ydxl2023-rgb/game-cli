# 原 BubbleLayer → Header 前后层窄修

实际原MainPage child顺序：BubbleLayer1、EntranceBubbleLayer2、顶部底图n197=8、ResList9、LeaderCom10。BuildingHero.CreateChatBubble→UIMainView.GetBubbleLayer返回index1容器；原MoneyFloat也加入该层。原GComponent按默认Ascent绘制，原BubbleLayer/LeaderCom的overflow都是Visible0，无专门Header裁切。不同合法owner不消除Header被遮的可读性缺陷：本次确是原前后层映射遗漏。

目标主App与Home原生Canvas均ScreenSpaceOverlay、sortingLayerID0；失败运行018观察Header祖先center的实际sortingOrder1。主Home的InnWorldPresentation本来无独立Canvas，private canvas指父PlayerInputCanvas，继承50。因此它盖在Header之上，与原顺序相反。两必要原帧30.772/33.563已只读查看；完整源包child/overflow及原生negative记录在home-bubble-layer-source-r01.json。

本包仅MiniwowInnSystemSetup.cs：为既有InnWorldPresentation增加/复用owned Canvas，overrideSorting=true、sortingLayerID仍0、sortingOrder=WidgetLayer.background0；private view.canvas改绑该真实渲染Canvas。父PlayerInputCanvas50、joystick/输入域、RectTransform、所有模板/hero引用、speech2.4及Runtime都不改。原speech与money均属BubbleLayer，故一起恢复到Header之前。无mask/clamp/stack/隐藏，未添加Raycaster、未每帧排序。原InstallWorld也调用同一小配置方法，避免重作者回退；已有OnUpdate移到private区只修成员顺序。

## 原生执行

复制作者及source-r01.json。Stopped idle且独占、Home尚未加载（apply必须由工具自行打开/关闭/重载，避免关用户已打开的场景）。沿已有 `Library/GameCLI/InnSystem/setup.request`，JSON含operation、resultPath：

1. `world-layer-preview`：返回planSha256、源/目标hash和negative-before；守护原main_fui与证据一致、当前SceneConfig指定Home、Home/meta、UIHome、实际首个enabled启动场景、EditorBuildSettings及作者本身。
2. `world-layer-apply`加精确planSha256：仅改owned Canvas及view.canvas；save后取afterSave，再关闭工具打开的Home并重新OpenScene，取afterReload。
3. `world-layer-verify`：再次读取实际保存的native状态，要求owned override0层、projection字段真实指向own、renderMode/sortingLayer与父相同且排序低于运行时center1。

原生输出记录mode/sortingLayerID/order/override/native renderOrder、Screen尺寸、root/speech/money/recovery实际Stopped屏幕bounds、逐字段GlobalObjectId。应用前后严格比较旧refs、heroIds、父Canvas、Mask/RectMask/Raycaster数量不变，屏幕bounds每项偏移不得超过0.1px，scene GUID保持。原parent canvas50不变；Header运行时1来自实际观察及UISystem.Start，而App静态序列化center0不能冒充运行时值。

没有新VM或Metadata字段，仅现Canvas序列化引用重绑。必须核正式保存/重载输出及场景diff，别把Editor投影当作已验的active runtime边界。R还需在原镜头位置补实际Header可读性、owner/消息不变、active Canvas顺序、屏幕bounds/坐标、收入与恢复动效，以及map/facility显隐和joystick。旧失败片原样保留。

开发检查：差分CodeVerify无新增issue（旧作者9→7项，保留原有问题）；491源/151真实Unity/框架程序集及WidgetGenerator离线诊断exit0，当前作者SHA与该编译输入精确对应。未操作Unity、主、存档或R工具。r02四CS保持封存，本包不碰logic WorldSetup。
