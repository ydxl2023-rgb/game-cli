# 活动与公告复核

本次改动限 DailyTaskSystem、UIDailyTask、UITaskFinish。四单用 tasks-db.mjs --get 逐项回读，仍为 blocked，保留 MW-025 依赖。未操作 Unity、改档、改时或接入支付。下列运行证据来自已有隔离副本，新增检查仅覆盖逻辑层。

## 代码核对

原作路径为 research/code-study/managed/decompiled/HotUpdate/Zombie。development 索引仍为 stale，共索引 559 文件。复核 SevenDayLoginSystem.OnDetive 和 GiveReward，模板没有可直接复用的本地发奖。目标 com.oathx.widget.extension 的 UISystem.OpenWidget 可异步加载，在 NotifyOpenWidget 后才回调，TryGetWidget 查询当前存活窗口，CloseWidget 按类型关闭。未重写基线。

|范围|参考和实际处理|证据边界|
|---|---|---|
|MW-036|UIFirstChargeView.OnShow 展示 153 并请求初始化。FirstRechargeSystem.Observe 等待同页渲染且仍开放才报告手动查看，自动页只记展示。未改。|沿用 ../../results/TICKETS.md 中 61201 错页、呈现前取消、第五行及手领记录。旧录像缺口保留。|
|MW-037|UIDailyTaskType2View 对全部 receiveIds 请求任务奖，达标阶段单独调用 RequestDailyTaskProgressReceive。现有 ReceiveDaily 校验当天和资格，候选一次提交。修复加载期间可抢领另一层，以及关每日页误关他人奖励页。DailyTaskSystem 在拿到真实掉落后保留弹窗归属，UIDailyTask.Presented 在释放前拒绝新的领取和前往。|下文首箱运行建议。未改奖励、时间或消费者。|
|MW-039|UISignSevenDayView 的 GetBtn 请求 day 0，单格以 needDay 提交。SevenDaySignSave.Capture、SelectRewards、Visit 按真实日收据过滤，主线只观察已入账日数。|实档首日 70008 × 1000。离线同日重复领取无候选、第二日锁定、同日 Visit 不推进。未实跑跨日。|
|MW-040|UITaskActivityView.OnClickGetBtn 单项 Backpack，UIActivityScoreView 阶段另走 RequestTrialOfGrowthReceive。GrowthTrialSave.IsOpen 在起始日至第七日内开放，日历倒退拒绝。|90001 收据逐项匹配配置，83001 × 2、70008 × 100、81001 × 10。纯函数验证窗口最后一天、到期日及起点前。未实跑到期封存、邮件、额外权益。|
|公告|TaskProxy.Tips 依 TipsDelayTime 延迟，非交互卷轴播一次。原先只在启播前检查。现有队列检查章节及奖励页，覆盖签到、每日、试炼异步占用。已播放时保留 Scroll 原 Animator 状态，隐藏期间冻结可见计时，释放后续播，无再次入队。|待独立逐帧核已开播后插入弹窗及背景截图帧。未改过渡资源、层级或收据。|

## 离线检查

用独立 pwsh.exe 进程从产品目录执行 `pwsh.exe -NoProfile -File tools/continuous-01-14/closure/activity/Check-Receipts.ps1`。只读本机 Assembly-CSharp、导出表与 Continuous/assisted 下原件。脚本打印各输入 SHA256。首次执行遇 PowerShell 解包数组，保留原类型后通过。

070505-4f2e30bd 和 071511-5a02107a 各自 00001 → 00002 都从零增加一份活动收据，主线奖励当时均未领。将**已有**真实计数交给新建的正式 TaskEntity，61421 和 61423 首次 Apply 都完成，原值重放返回 false。TaskCollectionEntity 按章发出整组，TaskSystem.OnProgress 遍历所有已发任务，未以 GetTrackedTask 筛选。HomeSystem.OnOpeningOpened 与 OnVillageChanged 调用 VillageTaskObservations.ReportProgress。上述只能证明已存在的收据可以重放，不能证明两次原片发生在跟踪前。

## 每日实跑建议

screen-cover/20261215-091838-0607abc3/checkpoints/00007.json 为第一池，80001、80005、80006 均已达成。核同日后从任一可领 ReceiveClick 打开 UIChapterReward，20005 +30、70008 +60，daily.tasks 新增三项。关闭后点 Box0，83008 +5、70047 +5，daily.stages 新增 1，积分保持 30。已领 Box0 和未达 Box1 均只预览，点 Preview 背景关闭（对应 dismiss 按钮）。复核重进、重启和弹窗期间不得重复发放。

按 ../../../daily-tasks/CONSUMERS.csv 复核实际 ObserveDaily 调用。HomeReady 登录、随机集结首次提交、普通招募、旅店或医院首次有效收款共四种，每日理论上限 40 分。80003、80004、80007～80011 缺圣印塔、竞技场、领地、秘境、藏品、助威等真实消费者。现有原件不能覆盖 60、90 分，不用其他主线业务冒充。
