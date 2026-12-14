# MW-054 集成与证据入口

2026-12-14，基线 1464eb3c96b43ec5e1dba4bd82552664d87393e8 与现场未提交变更。用户要求直接实施本批，不提交、不发布。63 项配置已集成，三轮整体验收未通过。自然新档 12/63，历史档专项到第十章全领重启。MW-054 和 MW-034 均未签收。详见[逐项交付矩阵](results/delivery-63.csv)。正式轮次只看 [ROUNDS](ROUNDS.md)。

## 任务与配置

- [数据库拆分和第 11～14 章前置](tickets/README.md)及[逐项矩阵](matrix/tasks.csv)。按 tbchaptertask.TaskId 依次为 18、5、4、5、5、4、6、5、6、5。MW-054 63 项，MW-078 接后 33 项。MW-055 依赖 078。主线 754 个位置仍唯一。旧计划和历史报告不是本轮运行证据。
- [条件、奖励、经济和开放](matrix/README.md)与[导出统计](matrix/economy.json)。[原引导](matrix/guides.csv)、[对话](matrix/dialogues.csv)、[物品](matrix/rewards.csv)按原表 ID 关联。未把原服务器通知、随机结果或掉落预览当实测。前六章保留原数组、战斗、招募、营业、恢复及领奖事务。按用户确认保留原 60003、60004、60112、60113、60114、60218 自动领取，其余 57 项手领。前四项空奖励看任务记录，不能补造村庄经济收据。
- chapters.py 核对原表后用 UnityCLI Excel 预览和实写 TaskChapter D9:D12，逐表值复查。只改变四个后继。更新 task-config 和 growth-capability-batch 的在用导出断言，历史候选不改。原有 60756 及五代表 ID 作为旧档识别配置保留。第 10 章 61194 为数组末项，整章领完后 NextChapterID 为 0，不派第 11 章。章序不等同强制串行。原 UIMainView 和 StoryManager 优先待领，领取后再看数组内进行项。第 7 章首项 60972 不覆盖旧档已达成的待领状态。
- [MW-034](shops/README.md)补齐两个交谈步骤、两条原台词、四条语言和原立绘。三店需按真实入口点击，按原 UIBuildingEntranceBubble.OnTalk 先面向气泡世界点、收箭头再发访问意图。GuideManager 的 TriggerEnterBuilding 显示箭头，PlayerNavigatingFinish 结束导航步骤。产品按实际到达展示箭头并完成导航，离开入口、失去资格或点击时隐藏。交谈回调才结算。旧装备三轮和批准后专项见 [077](../equipment-system/STATUS.md)，未重置。
- [MW-071 局部资源](heroes/README.md)只新增 137、141，两人在原 1 池，沿用职业与实际掉落机制。第 9 章前可得 23 哨。原 UIHeroCallMainView.OnClickFirstCallBtn 缺哨只提示去集市。405 对应集市尚未开放，411 门槛村庄 5 级，12004 属另一个限时商店。全耗尽且还没有第八位可部署英雄时，没有查到本批可持续补哨途径。正常路径可等候候选含新英雄，再在同池用 1 哨和两次 80 钻抽取。未更改抽取概率、门槛或给免费资源。
- 3030001 和 3033001 引用的 Guide 附图在现有版本原包缺失。用户要求生成。用 imagegen 结合原 3031001、Conversation_hero_20033、Conversation_doghouse_1 和当行台词生成[两张本地图](illustrations/assets.json)。图内场景、构图和字样属于本地创作，不能声称是原包还原。沿用原 332×251 比例位置和 MiniwowConversationSetup，保留原始 3031001。首次导入见 MW054/dialogue-True.json 和 dialogue-False.json。
- MW-017 补齐本批[六项开放投影](unlock/features.json)。原 PlayerProxy.OnFeatureUnlockNotice 汇总 ShowPopup，UIFeatureUnlockView 按组显示图标、名称、点击关闭。用户批准离线以首次真实领奖后显示，同一任务合并，旧档不补发。章节领奖先关闭奖励再显示，HUD 领奖直接排入展示。开放资格仍归各系统。61194 后不实现邮件、首充及游戏圈。

## 原始依据与技术边界

源码漂移 index_sources.py 返回 stale，559 项中 196 项变化，未刷新共享基线。实际比对 development 与产品 GamePlugin.ReadConfigFiles、TryGetExcelFields，目标 XRes.LoadBundleAsync、UISystem.OpenWidget、CloseWidget 两种重载、UIWidget.Send 和 GrowthPopupBackdrop.Capture/Release。沿用正式 Excel 静态映射、类型和重复校验、Metadata、框架加载取消及关闭回收，未引入新存储或新的加载器。原 TaskProxy 更新与领取按本地 TaskEntity.Claim、TaskSystem.OnClaim、TaskCollectionEntity.ReconcileRewards 落地。旧章全领后 InstallTasks 或领取调用 AdvanceCompletedChapter，OpenChapter 仅复用直接后继中命中的代表，原实例的进度与基线不重建。DispatchCapabilities 在存在正式后继时拒绝旁发。未伪造历史基线。

本机原始记录相对 client/Library/GameCLI。MW054/before 是开工时工作区源表副本。MW054/export1.log 为 net8 缺失，按已有工作流仅导表进程使用 DOTNET_ROLL_FORWARD=Major。export2 为中间世界就绪不一致，export3 为旧六章截止断言。修正源表和断言后 export4、5 通过，英雄原生量测在 MW054/heroes/native.json。export6 包含 HomeFeature。所有原始用户镜像仅存本机，未复制进交付。
## 实际运行与缺陷

- [逐项交付矩阵](results/delivery-63.csv)在原始 63 行上添加实际操作、恢复和证据边界。冻结时的 [静态矩阵](matrix/tasks.csv)保留原值。自然新档证据只取 R2 前六项与同一档 R3 接续，明确不同候选及影响范围。R1 已失效的新档不参与累计。有效链已手领 8 项、自动 4 项，合计 12。除四个空奖励外的 8 张收据逐笔核对。60114 切换对白时 HornClick 已不可用，观察器返回 null，工具断言结束。剩余 51 项同档未验。
- 两店 61082、60859、61088、60869 及第十章升级、绿色装备人数、钱包、穿戴和重启均有[历史档专项正向证据](independent/r3-functional.md)。最后 61093 领取后保存，63 条主线全领，重启保留第十章，后继为空。只代表旧档终态。两店新增流程资源不足拒绝、取消、重复提交未全覆盖。MW-034 不签收。
- [R3 媒体复核](independent/r3-media.md)仍见 0006 补货提示相互遮挡，0491 裁缝、0882 首饰店成交末字被补货提示遮挡，0280 获得 141 时英雄奖励和招募结果双层透叠。分别归旅店和装备世界反馈、英雄招募展示。开场首帧闪白、真实摇杆、救援气泡和医院手指已有通过证据。未触发的剧情、引导、资源和不同画幅动态不外推通过。两个生成附图保留本地来源标注。
- [唯一轮次台账](ROUNDS.md)包含各轮原始索引和独立报告。正式共 5+2+3 次保护运行，20+12+79 段视频。清单由 results/index.py 核实，逐项记录由 results/join.py 汇总。数据库 [MW-054](tickets/final-054.json) 和 [MW-034](tickets/final-034.json) 均 blocked。未改历史基础轮次，未开始第 11 章。没有把未使用的独立玩法作为本批失败原因。

## 材料与引导路线复盘

1. 60869 原条件 HeroEquipmentLevel(1,0,2) 按品质下限。实际脚本固定做白饰品 110021，76004 仅 3/5，白本才掉落。前四场为绿本，第五场白本取得 4 份。五场是所选验证路线的代价。原 tbtask 61088 发 76007×16，这种材料用于绿饰品。原 UIEquipmentShopView.RefreshRecommend 调 ForgeProxy.RecommendForge，按当前楼级 NormalFormula 推荐。本地 BlacksmithEntity.Recommend 使用可用配方。原 1045001 指向推荐和制造，未提示先升级，一级只提供白品。这里有玩家引导风险，未擅改原指引。
2. R3 旧档 110 已过 101004，首饰店可升二级，村金 25256。76007 已有 22 份，绿配方 110121 扣 8 份，铜锭需 18 而仅有 6。可用常驻 6011 花 120 金补 12 个铜锭，升级 1100、制造 67，村金共需 1287，英雄另付 185。可以免去为白品反复探索。这是按该档和实装规则复算，未在 60869 另跑替代路线。第十章五人绿装消费及收据另有实证。
3. 第十章前四件绿防具需 72 铜，库存 7，单笔上限 100，本可合购 65 个。脚本逐件补 11、18、18、18，合计 650 金，额外跑三趟。第五件缺 8 个 76006，商店不卖。五场分别得 2、3、0、2、6，战斗及派遣也补入铜。五件绿饰品起始有 39 铜、46 个 76007，需求为 90 铜、40 个 76007。可按库存和同步收入合购缺口，减少往返。未在本轮实跑中途更换工具或改掉落。详见 [材料核算](matrix/README.md) 和[实际流水复算](independent/r3-functional.md)。
4. 本次 141 实抽入驻不保证其他档必出。哨子耗尽后未发现可持续补充来源。旧档小时恢复的号角和既有英雄资金不能视作新档可用余额。新档后续经济仍需实证。


收尾补核。绿饰品补铜实买 15、18、18，共 51 个、510 金。第十章两组可合并的补铜共花 1160 金，七次购买按当时库存可并为两次。第三轮候选结束后重算冻结的 11992 项，差异为 0。末次 CLI 为 MW054/end-status.json 和 end-console.json。Unity 停止且未暂停，错误 0，无活动测试备份或 ffmpeg 进程。三轮十次恢复记录均为 exactTyped 和 exactNamespace。
