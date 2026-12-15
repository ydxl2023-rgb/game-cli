# 配置、业务与取证依据

## 章节来源

原表位于 research/config-study/tables。以 tbchaptertask.TaskId 原数组为唯一顺序。StoryManager.GetCurrentUnfinishedMainTaskID 先检查待领，再找进行项。TaskProxy.GotoTaskGuide 取 JumpType 调 GuideManager.StartGuide。原 TaskInitResponse 给出当前章节，离线版本由 TaskCollectionEntity.AdvanceCompletedChapter 逐项核 Claimed 后读取 NextChapterID，零后继停止。TaskSystem 启动和实际领取成功后都走该路径，OpenChapter 按数组创建实例并拒绝重复派发，旧代表仅按 CapabilityRequiredTaskID 规则承接。激活基线和收据沿用原实现，未改玩家数据结构。

development 的 GamePlugin.ReadConfigFiles 从 Excel 字段名装配 IConfigData，LoadAsyncConfiyDirectory 供编辑器加载，运行时走 XRes.LoadBundleAsync(string, Action<AssetBundle>)。本产品沿用现有 GamePlugin、e2cs 和生成字典。源码索引检查 stale，未刷新历史索引。只由 UnityCLI Excel set 预览和写入 TaskChapter D13:D16，逐张表重读比对。官方 tools/town/export-scene-config.ps1 首次因缺 .NET 8 未执行成功，进程级 DOTNET_ROLL_FORWARD=Major 使用已装 .NET 10 重跑成功。语言簿由官方导表重存，独立核对值未变。TaskChapterConfig.bytes SHA256 3b92b8e4ee04be7bfade67c47948687a98360c547a70142ebb1c887a571a5447。十四章后继 0，第十五章没有开放。

[matrix/tasks.csv](matrix/tasks.csv) 逐位列出条件参数、引用、原说明、经济前置和导出对应行。[引导](matrix/guides.csv) 的既有目标类别来自 MW-076 开发时清单，missing 有六项，当前判断如下。自动领取仍仅限 60003、60004、60112、60113、60114、60218。保留前批批准的两张附图与新手六人规则。

|引导节点|当前依据|验收边界|
|---|---|---|
|1055005、1055001、1055003|HomeEntity.ActivityTarget 与 UIHome 按可见活动顺序生成路径|须核按钮 0、2、3 的真实页面，首充只查看，FirstRechargeSystem 在页面就绪报告 OpenSystem 4|
|1055002|UISevenDaySign.prefab 实际 targetKey 为 Activity/SignSevenDayPage/GetBtn|VillageTaskObservations 用已领取天数，可投影先前收据|
|1055004|UIGrowthTrialRow 按 vm.index 绑定 Tasks/{index}/GetBtn，TaskGuideRunner 处理动态行|原 UITaskActivityView.OnClickGetBtn 单项与阶段奖分开。验证 growthTrialCount 需单项到账|
|1009005|原 UIExploreBigMapAreaCom 直接请求，LevelProxy.RequestAdventureSelectArea 返回成功才通知选区|静态困难确认控件不构成运行时确认，核实际区域 2|

## 经济与开放

- 61195、61198、61419 读取 regularCount。原历史档 8 次、8 名、81001×25、83008×7、70001×35918、铜 0。HeroResource 中世界和战斗双就绪为 125、127、129、133、137、138、139、141、143、145。实际抽取有重复转片，九人逐槽按持有人去重。不可把候选总数当实际拥有数。
- 61309、61311、61313 需 101008 及每店 1100 金。蓝品 110201～205、110211、110221 的 PaperID 为 0。单件需铜 24、对应 76008/76009/76010 ×10、村金 67，个人价 265。三槽各三件合计铜 216、各色材料 30、村金 603、个人付款合计 2385。预约与成交分开，柜台发币 0.5 秒后成交，动作等待和气泡另核。第 14 章旅店、医院 11 级分别以 61428 和 580 金为前提。
- 61417 的 TaxSystem 报告累计税金领取次数。历史档已有 18 次，激活后完成不能证明新收税。须对照副本结果、交税、领取前后和挂机独立项。
- 61316 实领才开放每日任务，直到 61431 领取前每日第一，随后集市第一。DailyTaskSystem 页面就绪报告 OpenSystem 1。MW-037 两层宝箱原件和 80003、80004、80007～80011 等外部消费缺口单列。61418 看 401 成交，402 不替代。61420、61422 领取分别开放签到、成长试炼。沿用批准的累计登录日期、补领和试炼七个本地日。未更改时钟、概率、目标或付费状态。

上述为静态契约和理论用量。运行覆盖另看交付矩阵和独立报告。
