# 首次联合交接 C0 独立静态验收

2026-12-15。配置、冻结身份与自动检查通过。人工规范有一项退回。动态功能、用户档恢复与媒体另判。本次核查没有操作 Unity、改动产品或重跑正式用例。下文原始证据根为产品目录下的 `client/Library/GameCLI/MW078`。

## 冻结身份与工具证据

- `c0.json` 冻结于 03:13:18 UTC，SHA256 为 `ce3f4e98c115ee02100fc3ed8bda84d04515e8e625a5f92c752447828c69cbfd`。独立复算 12,532 个唯一路径全部同哈希。目标为 miniwow/client，项目与 Unity 身份分别为 `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`、`83c29c9f-21c1-4597-9691-6707ca146fa7`。另复算 [来源清单](../matrix/sources.json) 29 项全部一致。
- `code-final.json` 的 417 份源码和 `architecture-final.json` 的 518 份源码逐条同冻结哈希。规范 oathx-code/13，规则 SHA256 为 `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。0 error、11 review。OX017 位于 GamePlugin，编辑器走 AssetDatabase，本地模式在非编辑器明确失败。OX020 十项在 GamePlugin、ActorEntity、BattleEntryEntity、BattleRandomMapCellView、UIBlacksmith.Deal、ExploreEntity.RandomEvent、UIHero、HomeEntity、HomeScene、TaskEntity，分别有缺资源、非法出生或事件、空格或空装备或空技能、缺绑定和缺奖励接收方等实际拒绝或空展示路径。六个变更文件均不在这 11 项内。
- 架构报告含 18 个系统、0 issue。扫描在 Systems 模块边界内做源符号分析，无法证明反射、接口间接引用、非激活分支、模块外装配和运行时行为。自动风格检查排除生成 Config。另核 `compile-final.json` 已等到 isCompiling 为 false，`console.json` 在 03:12:20 UTC 的 error 过滤为 0。此处只确认编辑器编译和该次 Console。

## 人工退回

**C0-S1，招募展示规范。** [UIRecruitCall.cs 第 265～271 行](../../../client/Assets/Scripts/Systems/Recruit/UI/UIRecruitCall.cs#L265) 新增的 RefreshResultVisibility 为自定义 void 操作，第 268 行以裸 return 提前结束。该方法不是框架委托或重写方法，不适用固定签名豁免。按共享 development-rules 第 226、279 行，简单显隐可保留 void 并正向包裹有效状态下的赋值，或按实际调用方需要给出有意义的 bool 结果。复验关注无效投影、奖励层就绪及最后一张关闭后的结果层复位。该规范问题不证明画面仍有透叠。

## 章链与业务事实

独立按 tbchaptertask 数组索引读取原表，核 `MW-054.json` 与 `MW-078.json` 顺序、chapter-task-capabilities.csv、[96 行矩阵](../matrix/tasks.csv)、propTask 的 Task、TaskGuide、TaskChapter 与对应正式 bytes。96 个任务 ID 唯一，后四章数量为 5、5、9、14。核原条件名及值、形状、三参数、列表和奖励、跳转、建筑、NPC、对话、延时、目标和语言反查。追踪正常与失败边共 168 个引导节点，原组、保存、类型号、后继和失败边与 Excel 对齐，表达式与导出一致。tbtaskunlock、tbguidetrigger 没有直接以这 96 个 ID 触发的记录，后 33 条没有新增 NPCTalkID 或完成对白。矩阵中自动项为 60003、60004、60112、60113、60114、60218。

- 对比 bab4d35e 的非空单元格，propTask 49,135 个值只变更 TaskChapter D13～D16，0 依次改成 11、12、13、14。propLanguage 14,244 个值无差异。核 `chapter-11-dry-True.json` 至 `chapter-14-dry-False.json` 四对预览和实写。第十章末位置 61194，十一章首位 61195，十四章首位 61431、末位 61430、后继 0。TaskSystem.InstallTasks 和 OnClaim 均走 AdvanceCompletedChapter，逐项要求已领。原 UIMainView 对当前章先找可领，再找进行项。位置顺序不保证实领顺序。
- 历史输入 `MW054/20261214-105718-late/0975-terminal-natural-preferences.json` 重算 SHA256 为 `9f539c30778cb496936e23d2e4ad54b134128c2fe7eef98ea21346ea72f8f697`，与 976 对齐。63 条主线及额外任务 10010 都是已领，60 张不同村庄收据。regularCount 为 8，含 125 共 8 名英雄，81001 有 25、83008 有 7，余额 35918，铜为 0。自然输入 `MW054/natural-r2/20261214-105502/interrupted-natural-preferences.json` 哈希为 `8f1c205b54ac96dfc8fc4211b80a1261b50daf6c84170e3f35fcb9d664e1be9a`，12 项已领，8 张收据，余额 18860，已获 129。068 是 null，069 及 interrupted.png 显示招募对白。此处不计 60114。
- HeroProgressFor 读取常规招募累计。CountEquippedHeroes 按主人去重并匹配实际穿戴的阶和品质下限及指定槽，CountEquipment 按已售的阶、品质、槽精确过滤。原 tbheroequip 和正式蓝品 110201～205、110211、110221 为 Tier 1、Quality 2，三级店常规配方、PaperID 0。每件需要铜 24、对应 76008、76009 或 76010 共 10 份和 67 村金，英雄支付 265。三级店分别需要 101008 和 1100 金。两座 11 级楼分别需要 61428 与 580 金。
- 61308 和 61417 有累计口径风险。BattleSystem.ReportProgress 与 TaxSystem.RefreshTaxPages 会回报历史实际结果，历史输入已有 18 次税金收取。仅凭任务待领无法证明本章新副本或税金交易，纯挂机和联合领取须分别核账。不能根据原任务形状推定服务端重新计数。
- 原 UIMainActivitiesCom、TaskProxy、UIDailyTaskType2View、UISignSevenDayView、UITaskActivityView、ActivityProxy 及原引导对照后，61201、61431 的本地观察分别在 FirstRechargeSystem.Observe 手动就绪和 DailyTaskSystem 的 Presented 之后，参数 4、1。[矩阵](../matrix/tasks.csv) 的 TaskProxy.RequestOpenSystem 仅为原协议入口。按正式配置 61194、61316、61420、61422 对应首充、每日、签到、试炼。每日的 SelectDailyTarget 随 61431 收据更新。原 401 对应免费 83008×1，每日限一次。试炼 1055003→1055004 从 Activities/3 到首行 GetBtn，原单项走 TaskReceiveRequest 的 Backpack 分支，阶段另走 TrialOfGrowthReceive。原 1009005 保留 ConfirmBtn 路径，但 UIExploreBigMapAreaCom 对异区直接请求，LevelProxy 成功后才更新区域。产品 OnAreaSelect 仅在 Applied 报告，不能要求额外确认点击。

## 原件及表现边界

独立解码 FairyGUI 原包 Main、Fund、Activity、Task、Hero、Guide、Forge、Level、Common 的对应组件。原 MainPage 的 FunctionBtns 和 ActivityButtonListCom 起点分别为 (634,275)、(21,278)。DailyRewardBox 的 Effect0 和 Effect1 同在 (77,78)，未找到 extracted-resources 内以 ef_baoxiang_kelingqu 命名的原件。仍需保留 MW-037 两层特效与 80003、80004、80007～80011 未接消费者的边界。14 种主线奖励图逐一匹配原 CommonIcon 原件 SHA256，品质框、七个蓝品的图标与框及图纸路径均在候选内。未以静态路径代签着色和可读性。

- 原 BuildingHeroStateRestQueue、BuildingHeroStateHealingQueue 均有补货发言和退出清理。原 ChatCom 为 88×69。原 BuildingHeroStateBuyEquipment 延后 0.5 秒成交，BuyEquipmentWait 停留 2 秒。C0 以 HomeEquipmentPurchaseView 每帧清空后记录成交矩形，旅店和医院分别按 100、110 的顺序预留未冲突等待框。离开时先隐藏再销毁。相交期间后一个提示可能一直隐藏，移动、退出和安全区恢复须实看。没有发现按片号、英雄或任务分支。
- 原 HeroProxy、UIHeroCallingView.OnHide 先开结果再启用新英雄队列。解码 HeroCallResultPage 与 NewHeroPage 均为 720×1560，入场各有 1 和 32 个轨道项。产品 RecruitCallingView 在清除 sequence 后调用 CompleteCalling。目标 UISystem.NotifyOpenWidget 先置顶再回调，TryGetWidget 查存活栈。ResultCloseClick 的直接父节点确为 ResultVisible。新英雄就绪后隐藏结果，队列清空后立即关闭奖励页再重投影，AcknowledgeCall 拒绝有未确认新英雄的对应收据。真实射线、返回和连续画面需由实跑另判。

本次独立审查只写本报告。共享源码漂移仍为 stale，未刷新基线。未把预检或历史档算作本候选自然链通过，也未分配额外轮次。
