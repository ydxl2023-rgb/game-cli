# R5 交易修正与独立数据测试

## Q20 位置修正

qa4c-store 31.265、qa4b-service 41.479、qa4d-inn 63.209 的反馈在淡出上浮时与推荐行重叠。原 Zombie/UIEquipmentDealView.cs 346–369 将结果交给独立的 UIUtils.Tips。复核本地 MiniwowGrowthFeedbackSetup.Bind、GrowthFeedbackMotion.Play 和 GrowthFeedbackIn.anim。原两秒动画只驱动 Bar 子对象 Backing、TransientFeedback 的 y 与透明度。y 从 −57 到 0，0.125 s 到位、1.7083334 s 后上升至 +135，分段单调。94.5 高的条连同两端运动共需 286.5。推荐行占距顶 730–964，文字框 833.5–953.5，英雄列表从 1055.5 起。旧位置由屏幕高度决定，1920 时条扫过 778.5–1065，进入推荐文字区。

MiniwowEquipmentSetup.PlaceFeedback 从列表本身读取 Header、Recommendation、Bar 和两条位移曲线。按 Header 顶部 650 留出 24 间隔，条中心距画布顶 521.75，完整范围 339.5–626。GrowthFeedbackMotion.Play 将自己的根拉伸至真实根画布，子对象 Bar 使用顶锚，页面安全区向下缩进只增加与第一行的间隔。无需覆盖控件、截断动画或延时。只改列表 Bar 的纵向锚点与位置，确认页、交易规则、曲线和时长不变。MiniwowGrowthFeedbackSetup.Bind 列表重生成复用该方法，MiniwowBuildingPageSetup 和 MiniwowBuildingRepairSetup 克隆列表作为其他页面素材时恢复原中心，避免外溢。

开发规范与参考核对沿用 development 的 ShopVisualRepair 原生预制加载、保存、finally 卸载及项目既有 ReviewArrows 停止态请求机制。漂移复核 559 项仍 stale，未更改参考基线。全工程 verify code 已 passed，git diff --check 无空白错误。

由主控在停止态执行 pwsh.exe -File tools/quality-01-14/r5-tips.ps1。MiniwowUiPolishSetup.Poll 接收 Library/GameCLI/Quality/forge-tip-request.txt 的 preview、apply、verify，核项目身份，只在 apply 有差异时保存 UIBlacksmith.prefab。预期 before / after 依次为 1/1、1/0、0/0。需独立核原生结果及整段实机动画，不在此代签。

## Q10 合法路径复查

在 miniwow 目录执行 python -B tools/quality-01-14/quote_sources.py。Continuous 下 506 个 checkpoints 均能读出 village.items，目标图纸正库存数为 0。四个正价材料 76055、76077、76078、76079 单价均为 100。按 BlacksmithCost → Recipe → Shop.TierFormula 联查，60002 店关联 110301–110305 和 410401–410405，60016 店关联 110311，60003 店关联 110321，每条均要求同 ID 图纸。全部导出表精确数字匹配只有 BlacksmithCost、Enhance、Recipe、Shop 的配方定义或引用。复核系统源码 PaperID、TierFormula 及跨系统 blacksmithRecipeConfig、blacksmithShopConfig 引用，未找到从当前章节授予这些图纸的路径。集市买卖、装备与图纸库存不同，拆解 ReturnItems 也不返这批纸。旧 equipment_batch 人工改档不作为输入。

BlacksmithEntity.cs 265–269 通过库存筛选图纸，Forge 652 起要求资格、容量、材料有效；BlacksmithSystem.cs 600 附近仅缺料且 Quote 非空时打开补料。UIBlacksmithConfirm.cs 219 起确定才提交快照，取消只 CompleteSupply(0)。BlacksmithEntity.Operations.cs 131 起重新报价比对配方、数量、价格、材料键值，成功分支扣钻补料，没有自动打造。上述为静态证据。

## Q10 工具实测

pwsh.exe -File tools/quality-01-14/quote-r5.ps1 使用独立 .NET Framework 进程，编译输出仅入 Library/GameCLI/Quality/QuoteR5。直接加载现有 Assembly-CSharp.dll，SHA256 为 07E431F2015353C1CD11807D447798E3A5C30A029B3411DD5A8802AAC865A85B。使用本机 SDK 的 net472 Newtonsoft.Json 和 Framework netstandard 2.0 门面，在该进程内将六份原表反序列化到对应 Excel 字典。测试构造独立的内存对象作为输入，不加载玩家档、不操作 Unity、不调用成功成交、持久化或自动生成对象，不改产品配置。

实测 PASS total=196 eligible=12 refused=168。每项无图纸时均无报价。12 条符合条件的输入分别验证缺 12 件为 1200，缺 1 件为 100，持有足量时为空，两份图纸批量为 2400，只有一份纸不能报两份。直接调用真实 Change 拒绝分支，每条测余额不足、错误金额、数量、配方、空明细、错误数量值、错误材料键、缺纸、批量变化、缺口消失、店未修、满仓、错店和清除选择后旧请求。各次返回匹配错误码，完整内存对象序列化前后一致。

测试仅覆盖算法与拒绝，未验证实机报价窗、点击取消、成功补料与重启持久化。Q10 实机正链仍缺证，不以夹具替代真实历史档。

只读复核主控保存的 forge-tip-dev5a-preview、apply、verify JSON，全部 ok，差异 1/1、1/0、0/0。实测边界 339.5–626，标题 650，推荐行 730。当前预制相对仓库还含此前切片相关的嵌套 Image 类型与像素倍率覆盖，本次入口仅设置 Bar 两个锚点及位置。
