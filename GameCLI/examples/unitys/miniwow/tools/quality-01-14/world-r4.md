# 主城 R4 开发交接

修改仅限 client/Assets/Editor/MiniwowInnSystemSetup.cs 的世界画布排序和停止态增量入口。未操作 Unity、数据库、提交或手改 YAML。未改主控的切片处理。本轮未引入运行时按帧扫描、排序、对象分配或额外生命周期。

## Q13 入口与成交

直接读取 main_fui.bytes，MainPage 的 TouchLayer、BubbleLayer、EntranceBubbleLayer、ActivityButtonListCom 的子序为 0、1、2、32。BuildingInteractiveModule 132、634–646 在触发有效且无操作框时显示入口，购买不隐藏入口。BuildingHeroStateBuyEquipment 110–114、BuildingHero 869–895 把金额、属性、赞词放在 BubbleLayer。UIMountCom 83–88 直接投影。

qa3-store 35.050、37.100 原帧分别出现 +185 盖蓝箭头、赞词盖主体。60003 的 Bubble 和 EntranceBubble 同父同 xz，y 分别 38.8 和 39.2，金额加原 0.5 后仅差 0.1。原 MoneyFloatCom、BuyEquipmentBubble、BuildingEntranceBubble 均底中锚点。未改变偏移、动画或时长。按原层级，箭头可能反过来挡住瞬时金额或赞词，须复查，不把排序通过等同于所有信息可读。

核 client/LocalPackages 的 IWidget.cs 69–75、UISystem.Start 115–128 和 Home.unity。入口 UIHomeBuildingEntries 属 background 0，HUD UIHome 属 center 1。原三个子画布和入口打平。现在三者共同使用 background−1，环境 −5，父级 PlayerInputCanvas 仍 50。预览、应用和复核沿用 InspectWorldLayer，每次按指定 ownerType 绑定计划哈希，重开验证子画布、父级、GUID、引用和屏幕边界。

## 主控操作

停止态关闭 Home 场景。使用 client/Library/GameCLI/InnSystem/setup.request。ownerType 依次 HomeEquipmentPurchaseView、HomeHospitalWorldView、HomeInnWorldView。每个对象先单独完成三步再开始下一对象，场景保存会改变下一份计划输入。每次写独立 resultPath。

1. operation 为 world-layer-preview。核 inputs.ownerType、before.effectiveOrder 0、bubbleOrder −1、entranceRuntimeOrder 0、headerRuntimeOrder 1。
2. operation 为 world-layer-apply，传同组最新 planSha256。核 ok、afterReload.effectiveOrder −1。
3. operation 为 world-layer-verify，核 ok 和重开顺序。三者全部完成后可分别再 verify。

同一入口若省略 ownerType 沿用旧旅店默认值。无需 Install。独立验收请看饰品入口近身实点、金额和赞词全程、HUD 及英雄服务等待画面。

## Q06 和 1100 建造牌

BuildingHeroStateGotoHealing 54、GotoRest 52 与 HomeScene.CalculateHospitalPatientRoute、CalculateInnRoute 都为等待点加半径 2 的平面随机偏移。HomeHospitalRuntime、HomeInnRuntime 仅在实际到达且可呈现时按 actor.position 发言，两 WorldView 仍挂本人上方 2.4。交叉验收 accept-e3 的 93 条可见记录中最大投影偏差 0.000196。未发现离屏拉回或偏离本人的新依据。九人同处时聊天和角色仍可能互遮。保留资格、人数、时长和挂点。

qa3-door 40.950–41.148 的建造牌位于活动图标之后。检查点 1 中 60002、60003、60016 已 3 级，60017、60018 已 11 级，未建 60005。HomeBuildingCostConfig 600050011 金额 1100。UIGraveyardEntry 在 background 0，活动在 center 1，与原层级顺序相符。BuildingInteractiveModule 294 对墓地仅启用触发，未找到将此成本牌挪开活动区的规则。NEXT-EXPLORE-SYSTEM-PLAN 36 及 066 交付保留本地首级 1100 建造入口。没有实证支持隐藏或移动。活动白字叠浅底的可读性仍需记录。

漂移检查 stale，559 文件，未更新基线。复核 development/ShopVisualRepair 27、113–115 的原生载入、保存、卸载模式，场景沿用产品既有增量。git diff --check 对本文件无错误。编译、原生操作及独立验收交主控。
