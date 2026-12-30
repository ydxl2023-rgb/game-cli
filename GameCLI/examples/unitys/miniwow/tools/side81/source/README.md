# MW-081 支线原始证据复核

2026-12-30。按 Miniwow 根目录运行 `python tools/side81/source/verify.py`。脚本只读并输出核对结果、组件实值、消费者行号和输入 SHA-256。本次返回 0。核查的是提供的同版本客户端、资源及当前导出，不能替代交易实测、原服记录或独立验收。未操作 Unity、用户档、数据库或历史审计文件。

## 六条配置

[开放表](../../../research/config-study/tables/tbtaskunlock.json)、[任务表](../../../research/config-study/tables/tbtask.json)、[引导表](../../../research/config-study/tables/tbguidetask.json) 对照产品 TaskUnlock、Task、TaskGuide、Language 导出。表内数值由脚本从原表遍历，保留奖励顺序与重复槽。完成奖励均为 70008。

|任务|开放条件|条件类型与参数|次数|触发奖励|完成数量|引导首步|业务来源|
|---|---|---|---:|---|---:|---:|---|
|150001|领地 ≥2|97 OpenSystem，参数 7|1|70065×100|300|1068001|商队预览，待 MW-086|
|150002|63213 已完成且开服日 ≥2|118 RelicDrawTimes|10|190004×10|500|1032006|藏品抽取|
|150003|63509 已完成且开服日 ≥7|133 PetDraw|10|59001×10|500|1026001|宠物捕捉，待 MW-084|
|150004|63817 已完成且开服日 ≥15|134 BookDraw|10|70055×10|500|1067001|专精书抄录，待 MW-085|
|150005|区域 7 已开放|162 EquipmentEnhancementCount|1|76101×20、76110×2、76104×20、76110×2、76107×20、76110×2|300|1028001|装备强化|
|150006|61431 已完成|46 ShopTypeBuyCumulativeTimes，参数 18|1|70001×4000|300|1069001|金币商店|

六条均 ShowTips=true，Priority、NPCTalkID、GuideConversationID、TipsDelayTime 为零。可达引导节点 28 个，均为弱引导且 NeedSave=false。脚本逐节点对照 GroupID、类型、动作及参数、成功和失败边。保留主线 62202 的原表 1026001 → 产品 1031001 已批准差异，支线 150003 仍按原表。

## 原始客户端消费者

以下代码相对 [HotUpdate](../../../research/code-study/managed/decompiled/HotUpdate)，无前缀的文件位于 Zombie 子目录。

- PlayerProxy.cs 第 680–710 行逐项判断，有一项未满足即返回 false。MapId 调 LevelProxy.IsAreaUnlocked 检查集合成员，见 LevelProxy.cs 第 701 行。ChapterTask 查 FinishedChapterTasks，TaskProxy.cs 第 278、411 行来自状态 2 及服务端初始化 finishedTaskIds，不能把待领奖状态 1 当作已领取。ManorLevel 与 ServerDay 均取 ≥。PlayerProxy.cs 第 144、287 行读取 serverOpenDay，独立于 createDay。
- TaskProxy.cs 第 438–442 行按 ack.sideTask 顺序初始化列表，和 chapter、unlockTask、orderTask 分开。第 290–320 行同 ID 原位替换，新 ID 插在首位，状态 1 播放提示，再按类型发 RefreshSideTask。第 352–368 行按 ID 删除后通知。GetSideTasks 支持多条。RequestTaskAccept 的唯一调用是 UIOrderTaskView.cs 第 78 行。原客户端没有支线手动接取按钮。
- UIMainView.cs 第 210、316、370、448、610–688 行初始化与通知共用刷新。只显示列表中第一条状态 1，否则第一条 0，否则隐藏。显示描述、`( 当前/目标 )`、第一份完成奖励图标和数量。0 点按经 GotoTaskGuide 读 JumpType，1 点按单 ID 发 TaskReceiveRequest，传 Scene。未找到另一个支线列表页、轮换按钮、独立红点或自动对话调用。
- TaskProxy.cs 第 545 行按 TipsDelayTime 毫秒延时，Common/TaskFinishTips 不阻挡输入，全屏，层级 Top + 498，使用描述，首个过渡结束关闭。第 138–175 行领奖成功后普通物品走 ReceiveChapterTaskRewards。BuildingGameMode.cs 第 544、693 行每种最多六个场景掉落，角色周围半径 2–3，0.8 秒后角色头顶展示品质色物品名及数量，间隔 0.83 秒。
- TbTaskUnlock 和 TriggerReward 仅命中表加载和数据类。客户端未提供服务端派发算法、同批排序、触发奖励结算时刻、旧档补发和计数基线。建议按满足门槛后自动派发、表序逐条头插、一次性原子入账、仅观察激活后真实业务提交处理。此处列出推断边界，最终本地裁定以本轮授权记录为准。

## 引导跳转及业务观察

[GuideManager.cs](../../../research/code-study/managed/decompiled/HotUpdate/GuideManager.cs) 第 111、376、431 行会检查组、打断上个弱引导，按顶层路径取目标，每 0.1 秒重查，至多 10 次。无目标关闭手指并中断。UIGuideFingerView.cs 的 SetFinger、OnClickTarget、OnClickCloseFinger 将手指和 ActionMask 对准控件中心，遮罩大小取目标尺寸，0.2 秒后允许点透，弱引导隐藏四周阻挡，非目标点击中断，目标点击推进。六条路径均先 ShowMain。

|任务|后续目标，按顺序|
|---|---|
|150001|FunctionBtns/6 → 等待 0.5 秒 → ConvoyMainPage/previewBtn|
|150002|Tabs/1 → MansionFuncBtnList/1 → 等待 0.9 秒 → RelicCataloguePage/relicDrawCom/tenExploreBtn|
|150003|Tabs/1 → MansionFuncBtnList/2 → PetGachaPage/DrawTenBtn|
|150004|Tabs/1 → MansionFuncBtnList/3 → BookMainPage/drawCom/drawTenBtn|
|150005|Tabs/0 → DeployHeroPage/PageBottomTab/pageList/1 → HeroMainPage/deployCom/deployList/1 → HeroDetailPage/pageList/1 → equipmentCom/strengthBtn → EquipmentStrengthDetailPage/stengthBtn → 缺行|
|150006|FunctionBtns/0 → ShopMainPage/ShopCom/goodList/0/buyBtn → ShopBuyPage/buyBtn|

**1028007 仅成功边断开。** [原始二进制](../../../extracted-resources/config-tables/tbguidetask.bytes) SHA-256 为 `e9dcacc3f9b0268c07c12ff3b662ba090618b7744cff5f5c68b6b82797006114`。按 Zombie.Table/CfgGuideTask.cs 构造顺序及 tools/config-study/LubanReader.cs 读取 1594 行，逐字段与 JSON 一致，无剩余字节。1028007 的 NextID=1028008，FNextID=0，导出 FailureNextID=0。两表都无 1028008。[历史 trace](../../mainline-dependency-audit/audit.py) 第 133–140、152–156 行以参数 fail 标注遍历表，即使经 NextID 到达缺行也写入该参数。因此 [validation.json](../../joint5357/audit/final/validation.json) 两项是同一缺口的两次检查，[guides.csv](../../joint5357/audit/final/guides.csv) 第 3131 行也记录 success=1028008、fail=0。GuideManager.CompleteStep 失败且 FNextID=0 时结束，成功转到 GoToStep 缺行时报错返回。保留原始缺口，不补造节点。若本地中断并释放遮罩，应作为安全处理记录。

- UIRelicDrawCom.cs 第 78–82、263–279 行单抽与十抽分别传 CostNum 和十倍值。RelicProxy.cs 第 376 行仅成功响应更新免费次数、处理结果、发 RollRelicFinish。不能按结果格数量或指引点击次数计数。
- UIEquipmentStrengthDetailView.cs 第 391 行无装备、满级、UpgradeNeed 任一材料不足均不请求。HeroProxy.cs 第 746 行成功响应才更新装备并发 EnhanceEquipment。缺行不构成强化失败或成功依据。
- Zombie.Table.shop/ShopType.cs 枚举共 18 个值。tbshop 实有 12 类，18 是 GoldShop。tbshopshow 第 3 号展示配置为金币商店。脚本核对 409–462 共 54 条商品的类型、物品、数量、价格、限购、重置。409 需公会等级 3，每日限 1，4000 金币换 100 晶钻。UIShopBuyView.cs 第 170 行区分拍卖行和家族，普通购买经 ShopProxy.cs 第 207 行传商品 ID、数量，成功才回调并发 BuyShopGoods。表中参数指向商品所属类型，不以标签序号、货币或通用购买点击代替。

## 组件与资源

复用 [decode_ui.py](../../first-battle/fidelity/exact/decode_ui.py) 只读解码 Main 和 Common 包，核对 [inventory.json](../../home-ui/inventory.json) 的 Main 包及六张图哈希。原始 720×1560 MainPage 的 SideTaskCom 在 (0,1170)，398×86，左下关联，HideMainUI 页 0–3 显示，页 4 隐藏。taskBtn 在 (58,12)，340×62。原坐标从左上计。

- common_button_13 位于 (16,2)，缩放 0.8。外框 hub_title_5 / hub_title_7 在 (10,-4)，状态 0 / 1 分别显示。hub_title_3 位于 (40,-1)。reward 在 (20,5)，154×157，缩放 0.5。rewardCount 在 (37,53)，水平轴心 0.5。
- 按钮底图 hub_title_4 / hub_title_6 在 (-6,-6)，367×74。descText 在 (50,17)，valueText 在 (183,16)，后者关联前者右缘。20 号字，描边宽 2，描述与奖励黑边，进度 #2D2113 边。默认 #FFF5E4，状态 1 时进度与奖励变 #4FEC18。
- doEffect 与 finishEffect 分别位于 (0,0)、(0,1)，仅对应状态 0、1。原名 e_ui_zhixianrenwu_weiwancheng_1 与 e_ui_zhixianrenwu_wancheng_1。缓存 client/Library/GameCLI/Continuous/cache106 内本次找到两个对应 bundle，脚本输出当次可用路径及哈希。缓存可能被清理。
- Common/TaskFinishTips 的 in 过渡共 2.5 秒。背景横向展开至 0.375 秒，图标 0.292 秒开始渐显，标题 0.375 秒开始渐显，勾选于 0.542–0.75 秒放大。2.167 秒开始分批淡出，背景最后 0.25 秒收缩。组件数据仅说明原始参数，实际手指、射线、场景奖励、四档尺寸和安全区须由运行证据补足。

### 18 个枚举及 ShopGoods 接入边界

按同版本 Zombie.Table.shop.ShopType 从 1 顺排，并以 tbshop.ShopType.value 与 ShopGoodsConfig.bytes 的 ShopType 实际分组交叉核对。下表是商品配置行数，同一商品的多档版本分别计数。未导入该表不代表其他业务没有独立商店。

|类型|枚举|原始|产品 ShopGoods|本条件命中|
|---|---|---:|---:|---|
|1|Rogue|0|0|否|
|2|Normal|0|0|否|
|3|Fame|0|0|否|
|4|Material|7|7|否，实购 403|
|5|PvP|4|0|否|
|6|AuctionHouse|18|18|否，实购 6016|
|7|Family|0|0|否|
|8|Book|1|0|否|
|9|MineWar|5|0|否|
|10|MagicNight|23|0|否|
|11|LuckWheel|30|0|否|
|12|TimeLimitShop|7|0|否|
|13|ManorDiamond|7|0|否|
|14|ManorResource1|96|0|否|
|15|ManorResource2|0|0|否|
|16|ManorAdvance|0|0|否|
|17|ConvoyShop|6|0|否|
|18|GoldShop|54|54|是，实购 409、414、425|
