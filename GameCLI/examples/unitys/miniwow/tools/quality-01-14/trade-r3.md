# 第三轮开发交接 · 每日预览、制造、交易与服务

2026-12-15。只改 UIDailyTask、BlacksmithSystem、UIBlacksmith、UIBlacksmith.Deal 及独立用例 service_case.py。未改预制、配置、存档或业务规则，未启动 Unity，未运行真实用例。上轮证据与资源加载机制见 trade-r1、trade-r2、accept-e2、accept-w2。原作文件均指 research/code-study/managed/decompiled/HotUpdate/Zombie。

## 机制与范围

复跑 development/index_sources.py 仍 stale，未改基线。沿用前两轮 reference Study 的窗口 API、原 VM 及 Unref 机制。复核本地 com.oathx.widget 的 UIResourceManager.LoadAsync<T> / BeginLoad / CompleteLoad、MetadataSyncFactory 的 VList.Exists，以及 com.oathx.widget.extension 的 UISystem.OpenWidget<T>、LoadAsyncWidget、TryGetWidget、CloseWidget。现有 WidgetSpritePath.Prepare 对同批路径去重，缓存命中和加入在途请求均归同一管理器。每次预览只准备当次所需图集项，避免将整个目录作为打开父页的前置条件。没有加截图、延迟、遮罩或第二套缓存。

- **Q18**。原 UIDailyTaskType2View 181–201 在已达标时单独领取，查看分支按当箱 Reward 调 OpenShowRewardListBubble。产品的 UIDailyTask.PreparePreview 在当前箱子、积分或行内物品按钮触发时，按 UIChapterTaskReward.Create 相同的 taskRewardDisplayConfig 图标和非空品质框准备。回调匹配当前选择、可见按钮及窗口、日期和领取状态后执行原绑定与布局。重复点同一待加载按钮不重复申请，不同目标、刷新、关闭、解绑会废弃旧请求。可领取分支和提交后的 UIChapterReward 原样保留。30/60/90 箱配置共用 83008，另一格分别 70047、70047、81001，积分 20005。对应地址已逐一查盘。
- **Q19**。原 UIForgeView 79–116 由目标配方装填成品、图纸和 FormulaCost。qa2-store 的 110111 是普通配方，目录只用成品，故首次确认时独有的图纸和 76001、76006、70001 图标迟到。现只在点选时准备该配方 IconPath、PaperIconPath、QualityFramePath 与实际成本的 FullIconPath。196 配方与 616 条成本映射的上述地址均有文件。BlacksmithSystem 保留请求身份直至资源和原生窗口都完成，分两次核对 UIBlacksmith.DisplaysRecipe 的当前页与筛选列表，再 SelectRecipe 和刷新。重复点同一项忽略，切目标、切页、升级、取消、关店和会话退出释放所有权，原生关闭同时移除 loadingMap。失败不提交选择，允许重试。原药材图、升阶、交易、报价的费用及扣款时机未改。
- **Q20、Q15**。原 UIEquipmentDealView 346–369 交易后关闭详情，按原状态给独立 UIUtils.Tips。产品保留死亡拒绝、普通前往及两种服务中反馈的本地规则。原售出时静态 Feedback 文本跨在买家卡片上。现在商店页 ShowFeedback 统一用已有 TransientFeedback 和 GrowthFeedbackMotion.Play，购买预约、失败、成交、原列表锁定/余额不足及升级拒绝复用同一实例。该实例已序列化，字号 33，不拦截射线，按原画布顶层重播两秒曲线，归一化进度 1 时停用，没有另建叠层计时器。制造确认内既有独立拒绝和供应弹窗维持原流程。服务判断沿用 InnEntity.IsServing、HospitalEntity.IsServing（2、3、4 分别为已占位前往、正在服务、退出），排队 phase 1 不算服务中。HomeEquipmentPurchaseRuntime.Tick 继续等服务释放再走向柜台。

同类路径排查边界。每日列表首次行绑定、已领取弹窗，装备买家肖像/职业图、属性评级图、升阶及库存变化的新增条目也使用路径绑定。当前未看到它们独立缺图的原片证据，未改成预载所有英雄、所有商品或整表奖励。此次等待资源完成限定于实际主动打开的每日预览和制造确认。验收宜查首次、缓存、切换、取消、连续切配方、跨日和不触发二次入账。Q20 还需看两秒全程、快速关闭、重复反馈及后续成交覆盖。

## Q10 合法路径

BlacksmithEntity.Quote / CanProduce 和 Forge 的期望是当前店、实际持有图纸或普通解锁、数量及库存上限有效、材料真缺且 BuyoutPrice 为正。全表仅 76055、76077、76078、76079 为正，单价 100。对应 12 项全需实际图纸，110301–110305、110311、110321、410401–410405；普通配方无一可报价。低阶纸也存在，不能简单按等级判定。只读扫描 client/Library/GameCLI/Continuous 下 440 个 checkpoints，未见这 12 个纸 ID 的正库存。导出配置未见这批 ID 的直接任务或商店奖励。旧 tools/equipment-system/acceptance/equipment_batch.py 345–357 的 paperwork 人工替换等级、材料、图纸及钻石，无法用作本轮原档。

将来有合资格原档时，按真实商店选择对应可用等级和图纸，经 SelectClick→ConfirmClick 查看差额和「确定购买」，SupplyCancel 核原物和钻石不变，重新点 ConfirmClick、SupplyConfirm 只扣报价并增缺料，再点制造才可消耗纸。验收余额不足和取消另取真实状态。此次无合规可执行输入，不能签收，未伪造图纸。

## Q15 真实时机及隔离用例

440 份 Continuous 检查点的医院及旅店 visits 均未处于 2、3、4。沿用签封驱动的 sign 输入（assisted/20261215-065918-20927b93/checkpoints/00020.json，SHA256 850f9db744dd82da24182c5693c7675ae961f81fa3437a3fd0c3b07586684b32），由主控将 service_case.Service 注册为 (Service, 'sign') 并包含脚本哈希。无独立启动入口。使用原录制、保护、回读与恢复链。此档 60018 一级，77001 余 57，UIHospital.AutoClick 实际开生产，三秒一批，治疗四秒，核医院生产批次/材料差、队列及发言变化。若有时机，沿 60003 戒指 20、110121、185 价的现有流程，仅从可命中的有钱、未锁买家挑选。等候最多 10 秒，选中后最多 4 秒核同一 visit，在付费治疗状态且观察到剩余至少 1.2 秒时才点一次 DealButton，保留下一次读数和时限判断。柜台结算最多观测 24 秒，不重发订单。证据包括 positions、progress、transactions、检查点、patient-counter.jsonl 与未达条件的说明。需独立核实际派发时刻、同一访客服务状态、提示文案、治疗结束、实际出发、单次扣费、旧物去向及队列变化。未出现真实窗口时只能记缺证。旅店另受 HospitalEntity.IsVisiting 优先级限制，不用等待代替休息证明。

开发检查。GameCLI verify code 返回 passed，四个文件仅原有 UIBlacksmith.Deal.cs 229 的 OX020 review（无穿戴时明确显示空槽）。git diff --check 无错误。Python -B -X utf8 只读验证 service_case 可导入，以 qa2-store 原戒指交易轨迹复算 check_payment 命中 F1354。旧轨迹只用于校验解析器，不能代签新服务。实际编译、录制与独立签字由主控协调。
