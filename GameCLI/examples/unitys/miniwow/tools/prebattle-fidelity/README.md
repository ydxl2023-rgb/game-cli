# 首次战斗前体验还原

## 本轮授权与证据边界

2026-11-27 用户授权还原新存档登录至首次战斗开始之前的所有体验，包括可见的集结/部署准备，不开发战斗计算与胜负结算。按 miniwow / Oathx 规范执行，不提交或推送。

用户原作账号已到较后进度，无法直接回放新手阶段。用户明确要求依据配置表和已反编译代码推理；当前运行的微信小游戏只用于核对仍可访问的UI、动画和交互。不重置原作账号，不购买道具、不领取奖励推进原作进度。

证据分为：A 原配置；B 反编译客户端代码；C 当前原作运行画面；D 本地 Unity 回放。A/B 可确认确定性步骤，C 不能冒充早期流程实测。缺少服务器规则的内容明确列为待证实，不用任意本地规则宣称完全一致。

## 验收范围

登录 → 原视频与对白 → 60001 取水/交易行灭火/领取 → 60002 旅店与医院灭火 → 60003 清障救人 → 60004 加伦招募 → 60101 医院修复 → 60102 买花 → 60103 制药 → 60104 治疗 → 60105 首次探索 → 60106/60112 领哨吹哨 → 60113/60114 凯与托比入场接收 → 60107–60110 旅店修复/买鱼/制食/进店用餐 → 60111 原探索、关卡、集结与部署入口。

每一段记录触发者、操作入口、空间挂点、角色行为、UI/特效/声音、业务提交/领奖时点、中断恢复。任务 Completed 不是体验一致的验收依据。

## 初次只读审查基线

|编号|已确认差异|证据与目标|
|---|---|---|
|PF-01|取水立即提交，无飞入阶段；携水仍idle/run、无0.7移速倍率|BuildingPlayer.ReceiveResAnim/SetWaterState；HomeOpeningRuntime.Tick、ActorShape|
|PF-02|到位直接喷水1.5秒，遗漏水飞出与转向/禁移阶段|GuideStoryController.Story1_3/Story2，BuildingPlayer.FlyItemAnim；HomeOpeningRuntime.Tick|
|PF-03|水量、救火、领奖和对话仍含固定屏幕临时布局|tools/opening/design.py，原ConversationPage/BuildingResTipsBubble/BuildingOpBubble；tools/opening/ORIGINAL-COMPARISON.md|
|PF-04|原喷水和火灾组粒子尚未完整恢复|HomeOpeningScene.ShowRescue 为LineRenderer；原 e_jiaoshui_1 与火灾组依赖需核对|
|PF-05|治疗启动仍依赖跟踪任务，而非角色服务行为|HospitalSystem.UpdateTreatment；原BuildingHeroStateGotoHealing/Healing|
|PF-06|首次探索直接去出口、固定8秒后一次采药并回医院|HomeVillageRuntime.MoveExplorer、ExploreEntity；原BuildingHeroStateExplore先经GetTransferHeroPos再ExplorePoint，UIExploreMapView有可见事件链|
|PF-07|吹哨直接播视频，缺0.2秒可点哨子和2秒chui演出|RecruitSystem.OnContinue；原UIHornAnimationView.CreateEffect/PlayStage1、StoryManager.Story1|
|PF-08|凯、托比对白/入场被任务领取切成串行|HomeRecruitRuntime.Tick、RecruitSystem.OnOpen；原StoryManager.Story2在60113中连续演出两人，Story3给托比接收气泡|
|PF-09|旅店页面手动安排用餐，没有自动前往RestWaitPoint、RestPoint后消费|InnSystem.OnRest、InnEntity.Execute；原BuildingHeroStateGotoRest/Rest；60110有体力大于0仍去休息的引导条件|
|PF-10|首关只选择并提示准备，缺实际集结/部署的战前行为|BattleEntrySystem.OnGather；原UIBossListView.RefreshBattleData/GroupMatchRequest|

独立只读审查：prebattle_review。审查未修改文件或存档。旧FIVE-TASKS文档中的临时商店/医院页面已被后续独立系统替代，不能按旧文档重复重建。

## 数据库状态

本轮已通过 tools/development-tasks/tasks-db.mjs --list 读取实时状态。MW-009、MW-021的done属于此前限定交付，不等于本轮完整体验验收。MW-010、MW-020、MW-024仍有未完成范围；MW-022为review。不得据本轮研究将任务批量标done。

## 当前原作观察

用户提供已运行的“小骑士冲冲冲”微信窗口。关闭购买确认与交易行返回主城，未执行购买。当前显示后期任务“装备蓝品质的人数(1/3)”；探索进入“西部旷野”，已不是首区域新手状态。此运行画面仅用作通用UI与交互依据。

## 执行状态

完整首战前体验仍在实施，不能将下述开场段通过视为全部完成。

### 已实施的开场部分

- `propOpening.xlsx` 新增携水速度倍率、资源飞行数量/间隔/时长/弧高/角色挂点高度，通过正式 e2cs 导出，未手改生成代码。`configure-opening.mjs` 可重复更新，`tools/opening/build.mjs` 保留相同列。
- ActorEntity 保存携水状态和实际移动速度，ActorShape 在独立状态中播放原 Spine 的 `idle_water` / `run_water`。沿用 XActionStateMachine，不在 UI 中移动角色。
- HomeOpeningRuntime 在真实到达后分开处理取水飞行、消耗飞行与救火时长。普通手动移动取消导航；已接受的飞行阶段锁定移动，之后按原作释放移动。
- 开场气泡使用原井口/建筑 Bubble、PeopleBubble 挂点及 GuideStoryController 中的偏移；5 个资源图标由预制预先绑定。第二次取水支持井口按钮导航。
- 对话改用 ConversationPage 原面板、标题条、装饰及底部布局；逐字显示间隔 0.05 秒，第一次点击补全文字，再次点击继续。当前仍使用已导入的 NPC 肖像，原 FullBody 对应变体尚待资源确认，不能称为完全同图。
- 第一次取水完成后显示任务栏；60001 通过主任务栏领奖，不再使用临时居中领奖按钮。
- 正式 UGUI dry-run/write 和 widget-metadata dry-run/write 已通过，最新 31/31 绑定；增量原生安装器只绑定新增挂点，不重建历史火灾、营火和建筑资源。
- 独立审查指出的自动取水残余输入已修复，只在自动导航到达时清零；井口使用1.0、玩家携水使用0.8原比例。清障/救人的倒计时独立使用原 `BuildingConstructCountDownCom` 两张素材、填充方向与 `ceil(seconds)s` 语言格式，避免随操作按钮隐藏。

### 当前实测证据

2026-11-27：连续新档 Movie → Introduction → FetchWater → CarryWater → Thanks → 主任务栏领奖 → FetchSecondWater → CarryHotelWater → HotelThanks → CarryHospitalWater → SecondClaim → ClearDebris → RescuePerson → AwaitRecruit，已通过 `verify-opening.ps1`。角色在 CarryWater 时水量10、`idle_water`、速度4.2；救火后水量0、`idle`、速度6；第二次点击井口自动到达后两次位置采样一致；旅店耗水后剩5、医院耗尽余水。Console 0 error，正式报告 `opening-runtime.json` 的 passed=true。该结果不覆盖60004招募后的玩法，也不证明尚缺特效的视觉一致性。

`dialogue-runtime.png`、`water-runtime.png` 保存初次实际渲染。首张水量截图暴露文本裁切，已修正预制文字溢出设置；`water-final-runtime.png` 确认数字10已可见。原始 CLI 请求与返回保留于 `tools/hospital-ui/runtime-evidence.jsonl`。后续补充将不可点击的首次井口/携水气泡排除射线阻挡，仅第二次取水井口接受按钮点击。

测试检查点 `client/Library/OpeningQA/prebattle-user-20261127-1716.json` 保留测试前当前进度（60111）。各次回放使用新命名检查点，最终成功回放检查点为 `prebattle-user-20261127-173940.json`，与首次检查点内容一致，已在 Home 卸载后恢复；不使用历史 ui-polish 检查点覆盖用户新进度。原作微信存档未修改。

本地正式 CodeVerify：94个业务文件0 error、7个人工review提示；架构11系统0 issue；3个编辑器文件0 error、1个编辑器资产查找review。见本目录报告。参考源码漂移检查559文件为current。此为本地规则结果，不冒充远端项目模板验收。

PF-04～PF-10以及原指引手、完整气泡动效、原 FullBody 立绘、声音和整个新档连续回放尚未完成；禁止据此将数据库全部标done。

独立审查还确认：取水0.5秒提交、末图0.75秒落地，消耗0.75秒恢复移动再灭火的时序符合原代码。仍未解决资源气泡底图旋转/原点击图层、操作箭头和in/out动效、对话独立跳过及0.3秒入场点击阻断。以上继续作为原作一致性缺口保留，不以新预制生成成功替代验收。


## 当前恢复状态（2026-11-30）

旧审查表保留为发现时的基线；当前状态以 [录像核对记录](VIDEO-20261130.md) 为准。原抱桶牧师、商人/旅店/加伦 FullBody、喷水、三栋建筑火焰、外围火线和导航终点已恢复。资源气泡旋转、独立跳过和0.3秒阻断已修复。任务栏新增原配置章节编号并按 TaskCom 尺寸重新制作。

资源取得、转换和用途记录：`recover-assets.py` → 每包 provenance；`collect-effects.py` → `effects-source.json` / `effects-imports.json`；`index-recovered.py` → `research/resource-catalog/recovered-opening.json`。本次12包346对象已通过既有 resource-db.mjs 增量同步，未覆盖 annotations；e_ui_jiantou_1 仅已提取，尚未接入运行。

最新回放增加任务编号及屏幕位置断言，居民名称在主场景可见、地图/铁匠页面所有权事件期间隐藏、结束后恢复。页面显隐项测试的是现有事件契约，不冒称已解除后期建筑锁定并完整游玩该页面。所有检查点逐次新建并恢复。
