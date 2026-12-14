# MW-076 追加原件与目标复查

本次仅复核资料。没有运行 Unity、修改客户端或工单，也不计作验收。执行 python tools/task-dialogue-guide-foundation/supplement/study.py 可复算，工作目录为产品根。源为 research/config-study/tables、research/code-study/managed/decompiled/HotUpdate/Zombie 和现有 matrix/targets.csv。targets.csv 每个任务与每个所查节点一行，按 tbchaptertask.TaskId 数组次序从 tbtask.JumpType 沿 tbguidetask.NextID 保留完整成功路径，未对任务编号作排序。共 82 个不同任务、87 行关联。主城 63 个任务中有 5 个先后涉及两个键。

## 对话附图

* guide.json 保留两次清单校验、原件 URL、哈希、原包项及引用。调用 tools/prebattle-fidelity/recover-assets.py，仅重定向其输出到本目录。清单 DefaultPackage_106.202611191278 和 106.202611271075 的 assets_data_ui_atlas_guide.bundle 指向同一原包，110560 字节，MD5 8d04945ea3ecf63d65e6e474d5486a09，文件 CRC c27c6d60。下载原包 SHA256 与 wxecf0e106809a477d/resources.csv 对应记录相同。第二版复用已下载原包独立校验。两次解出的 guide_fui.bytes 和 guide_atlas0.png 均与产品已有提取件逐文件 SHA256 相同。二进制缓存留在本目录的 research 和 extracted-resources 下，由 .gitignore 排除。
* tools/fairy_catalog.py 解出 Guide 包 aqqh0ijt 共 18 项。仅 3031001 引用的 hub_bg_28 存在，332×251。3030001 的 hub_bg_29 与 3033001 的 hub_bg_30 均无同名项。资源库 miniwow_resources.resource_search 同名查询也仅返回 28。research 和 extracted-resources 下检索 bytes、bin、json 对 29/30 的命中为对话表与配置包。扫描本产品 135 个 ZIP 条目名，无 29/30、guide_fui.bytes、assets_data_ui_atlas_guide，全部可列目录。这项检查不包含嵌套压缩内容。research/RESTORE-2026-11-30.md 所述 D:/sv_client/extracted-resources.zip 当前未在 D:/sv_client 找到，不能声称已核其内部内容。
* 两图均需补含这些命名项的原版包或带映射原件，未用 28 或其他图替代。

## 主城 8 键和 20 节点

UIUtils.GetChildCom 第 347 行附近对 GList 数字段先 ScrollToView 再 ItemIndexToChildIndex 和 GetChildAt。普通组件可按数字命名。UIMainView 第 295、298 行附近绑定 UIMainTabsCom 及 UIMainActivitiesCom。以下路径省略 Main/MainPage/。工单号均为 MW 前缀。

|键|节点及真实去向|仍需接入的业务和工单|
|---|---|---|
|ActivityButtonListCom/Activities/0|1055005，61201 要求 OpenSystem [4]，原首充页触发 RequestOpenSystem(FirstRecharge)|首充展示与打开回执 036|
|ActivityButtonListCom/Activities/2|1055001，61421，SignSevenDayPage/GetBtn|签到领奖结果 039|
|ActivityButtonListCom/Activities/3|1055003，61423，TaskActivityPage/Tasks/0/GetBtn|成长试炼领奖结果 040|
|Tabs/1|1026002、1027001、1031001，Estate 1020 条件 ChapterTask 61507，展开 MansionFuncBtnsPanel|府邸面板、圣印装配 044 和强化 045，另有 076 原链矛盾|
|MansionFuncBtnsPanel/MansionFuncBtnList/0|1027002、1031002，LordMainPage 进入快速强化或 StatueChangePage|实际强化 045、装配 044|
|MansionFuncBtnsPanel/MansionFuncBtnList/2|1026003，Pet 1076 条件 63509 和 ServerDay 7，后继 PetGachaPage/DrawTenBtn|62202 目标 HaveStatueNumber [1,1] 数量 3 为绿色圣印装配 044，原链却指向宠物，076 待补原依据，未查到独立宠物工单|
|Tabs/2|Trial 1039 条件 61501，PlayModePage。1025003 竞技场，1035001、1035006 地下城挑战，1054001 扫荡|实际参战 042，64226 另涉 053，地下城挑战 043、扫荡 047|
|WorldBtn|Manor 1058 条件 62701，ManorProxy.EnterManor(-1L)。1058002 派工，1059002 秘境，1060002 战役，1061002 光环，1071002 仅进领地，1073002 助威提示，9014002 抢夺|派工采集 048、049，秘境战役 049，光环和抢夺 050，助威 053|

活动位置依 UIMainActivitiesCom.Refresh、IsOpened、OpenActivity 与 tbmainactivity 动态生成。开放过滤、排行去重、推送与超八项收折影响索引，表中去向依据任务条件和后继按钮推断，不能长期将索引绑定为活动 ID。功能区依 UIMainTabsCom.OnInitialize、InitMansionFuncBtnsPanel。

本地 config/Home.xlsx 中 104 FirstPurchase 隐藏，102 SevenDayLogin 和 105 GrowthTrial 可见开放，403 Mansion、404 PlayMode、406 World 可见锁定。Systems/Home/HomeSystem.cs 的 OnHomeEntry 通过 RequestEntry 后发布 HomeEntryRequested。地图预览另处理，订阅方 HomeSystem.Hero.OnHeroEntry 和 ShopSystem.OnHomeEntry 分别处理英雄与市场。其余入口反馈无法打开上述业务页或提供相应结果。8 个键均不能用现有按钮替代。复查工单时 076 进行中，上述外部玩法工单为计划状态。

## 难度确认键和 19 节点

targets.csv 的 Level/ExploreDifficultPage/BaseCom/ConfirmBtn 行逐项记录区域 2 至 20 与任务、引导、方法和工单。每条均为 CumulativeAdventureSelectArea，切换地图后指向 ExploreBigMapPage 对应数字区域，再到该键，NextID 为 -1，FNextID 为 0。

原 Level 包用 tools/first-battle/fidelity/exact/decode_ui.py 复查，确有 ExploreDifficultPage 720×1560，BaseCom 指向 DifficultBaseCom，含 ConfirmBtn。HotUpdate C# 中查无 ExploreDifficult、DifficultBaseCom 调用。UIExploreMapView 第 165、194 行附近打开大地图，UIExploreBigMapAreaCom.SetData 按区域数字命名，OnClickArea 第 119–140 行对锁定区域提示，当前区域关闭后开地图，其余区域直接调用 LevelProxy.RequestAdventureSelectArea。第 499–515 行附近按响应取 currentStage 的难度、当前区域和英雄并通知 SelectedExploreMap。未见确认环节。

本地 UIExploreBigMap.cs 第 74 行附近发送 ReqExploreAreaSelect，ExploreSystem.Area.cs 第 30–76 行 OnAreaSelect 处理锁定与实际选择，仅 Applied 上报并切换页面。041、066 已具备选区消费者，均已结单。076 仍缺原难度确认调用依据与对应消费者。未据静态组件自行增加确认、代点击或伪造回执。
