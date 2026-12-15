# MW-040 独立验收 R1

结论为 **blocked**。本轮使用一次正式运行机会，共用旧档链及关闭态检查通过，人工规范有两项退回。成长试炼开放后的玩家链缺合法前置，未签收。未改变第一批、MW-076 或章节轮次。检查及运行均在 miniwow/client，以下证据相对 client/Library/GameCLI/MW040，原片视觉审查另列。

## 版本与复核

- candidate01.json 的 SHA256 为 b4b4311cf7569a65d2a8362654026aa3e89ea4e270b75d1748e6af4c8c5f87bc。独立重算所有 12537 条路径，无差异。code5.log 全项目 417 个文件，oathx-code/13 通过，11 条 review 在既有文件。arch5.log 518 文件、18 系统、0 issues，静态分析不覆盖 Unity 程序集、任意反射和非默认条件分支。compile5.json 已等待，console5.json 及两次 final-console.json 错误均 0。
- config4.log 五表各 1、5、15、5、13 行，59 条引导步骤。独立追查 tbactivity 5、tbactivitybase 1003、tbmainactivity 6、tbtaskorientedactivity 5 和 TaskField 索引。85 任务跳过 90055，按 tbtask.TaskName 分 15 组、首件积分 83001 合计 158。tbtrialofgrowth 只有名称。tbprogresstask 301～305 要求 5、25、50、80、120 分，普通 31156、额外 31145，PayAmount 分别 30、98、198、328、648 元。
- 原 UIMainView.OnShow → UIMainActivitiesCom.Refresh 依活动开放和配置序动态过滤，超 8 时外显 7，试炼红点 115001。ActivityProxy.IsOpen 使用服务端 open，非 show。功能 1026 依 61422，原服务端期限不可由前五天开放文本推定。依本轮批准本地规则，领前置当天起算七个本地日，不循环。仅领取试炼任务到账观察 99。原 UIMainView.OnClickTaskBtn → TaskProxy.GotoTaskGuide → tbguidetask 1055003/4 的弱引导，UIUtils.GetChildCom 将列表索引映射子项。候选 TaskGuideRunner.FingerTarget 改查实际活动槽，UIGrowthTrialRow.Bind/Unref 注册与回收当前行 GetBtn。GuideManager.CompleteStep 自身不发奖。
- 原 UITaskActivityView 的每日解锁、倒序选择最后可领日和组、TaskProxy.OrderTasks 顺序 1/0/2、锁定日奖励汇总、单项 Backpack 飞行与 UIActivityScoreView 普通/额外热点是不同链。ActivityProxy 请求 progressID + highReward，成功回传进度及奖励。UIPopupQueueManager.PopupGiftActivity 限 TemplateTask。独立使用已有 decode_ui 读 activity_fui.bytes，成长 IsGrowth=1 隐藏 pageList、HeroIcon 禁触摸、HeroInfoBtn 独立。Tasks 位于 (19,868) 大小 687×553，TaskCom 680×173，GetBtn 仅可领奖状态可见。积分弹窗 Rewards 位于 (67,299) 大小 591×988，两个领取热点各 273×127。apply4.json 载明 51 张图、5 日、Metadata 及本页引用材质 pass；仅静态对照，不签实际绘制或动态。
- 业务静查 HomeVillageSave.StartGrowthTrial 与章节收据同次提交，HomeVillageEntity.TryGetGrowthTrial 双核收据及日期。ReceiveGrowthTrial 与 ClaimGrowthTrial 分表验参，CommitTrial 在分离快照校验库存与溢出后提交，额外权益为零。VillageTaskObservations 只报 tasks.Count。招募两路径、升星、随机集结在村庄事务记录增量，装备查询 CountEquippedHeroes，登录按日期去重。圣印塔、采集与抢夺、领地等级、竞技场、圣印、藏品和佣兵前置按 config/consumers.csv 各行 owner、requiredProducer 联验，不以零进度签收。Seal 封存待补发，无真实邮件或支付。cases.log 与 CalendarCases.cs 仅确认空收据往返、日期、错误阶段编号、临界值、重复谓词、无权益和封存边界，未执行领取事务。

## 实跑及恢复

- 20261215-024032-preflight，133.73 秒，读回 002、007、015、023。历史档 ReceiveClick 实点 61194 (882.75,1393.5)，unlock-pts.json 对应 3.171368 秒，新增唯一收据 61194。014 受控退出转入手动入口，018 一次渲染后事件 param1=4，022 重启无重复事件，015 对 023 的任务、英雄、收据相等。003、016、024 均锁定。
- 20261215-024344-R1，90.62 秒。仅执行一次 shared.py R1 observer1 --execute，退出 0。历史档完整重启后 002 自动页无手动观察，006、007 手动入口有一次渲染后观察。009、012 核 1080×2160/2340，015、017 核 2400 实点 Day5，018～021 核 2400 安全区 Day4，023～025 核 1920 Day5。shared-pts.json 对应原片 shared-window-video/capture.mp4 的 7.842408、10.010250、12.216326 秒，关闭 13.098371 秒，337 帧至 14.008397 秒。027 失败列表为空，003 与 028 任务及收据相同，030 已关闭。7 个 trial.json 全部 85 行、门槛 61422、未领、不可见、未开、请求 Invalid、计数零，时间戳大于 2^53。以上实点对象均为共用首充链。重启时 unity.jsonl 曾有 CLI 端点不可用，原流程等待就绪后成功，无工具阻断。
- 各自 protection.json 对应独立保护。两次 typed-backup.json 内 fingerprint 解码与 typed-restored.json 逐值相等，native-cache-match.json 通过，restoration.json 两项 exact 均 true。命名空间 SHA256 dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee，全档 SHA256 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93。最终 02:45:15 UTC 停止、未暂停、未切换、无活动备份和录制进程。

## 退回及未验

1. GrowthTrialSystem.CloseReward 和 Close 的 Type[] 单行初始化违反共享开发规范中关闭数组的逐行声明约定。
2. GrowthTrialSnapshot.status 使用整数表示固定任务状态，消费方按 0/1/2 判断，应复用 TaskStatus。上述仅需对修改范围复核，无需重复跑旧档。
3. MW-078 允许并自然抵达 61422 后需验证 61423 实际导航与首行命中、两组真实进度及奖励、未达标及重复拒绝、失败原子性、阶段两通道、存档重启、跨日到期、列表回收、遮罩、关闭重开及迟到回调、动效与尺寸。原始服务端和成长页实跑媒体缺证。当前章界内没有可重复执行的成长试炼业务链，未发现已实证的产品运行失败。

## R2 独立差异复核

**两项规范退回均已解决，整单仍 blocked。** candidate02.json SHA256 3339981259dc50613bce97a639b12eea4068f7a4ef274cb5ca31564d0dd72f29，独立重算 12537 项无差异，较 R1 恰 8 项变化。

- GrowthTrialSave、HomeVillageEntity.GrowthTrial、GrowthTrialSystem、UIGrowthTrial 改用 TaskStatus，复核未完成、完成、领取、排序与过期封存的语义一致。CloseReward、Close 按规范逐行声明 System.Type[]。OwnsReward 以已初始化且本页暂停输入为依据，拥有奖励层时合并关闭奖励和试炼，否则仅关试炼。实际打开中断、奖励层射线和关闭后的迟到回调仍待开放后验证。
- CalendarCases.cs 及其 csproj 通过 Product 别名直接使用 Assembly-CSharp 的 TaskStatus。独立在产品根运行 dotnet run --project tools/growth-trial/CalendarCases.csproj --artifacts-path client/Library/GameCLI/MW040/audit-r2，退出 0。audit-r2.log 的 23 项结果与 cases-final.log 逐行一致。config/matrix.py 与 consumers.csv 同步更正常规招募真实提交增量、随机集结首次扣费计次口径，同一次更新不重计，不要求胜场。
- code6.log 通过，11 项 review。arch6.log 518 文件、18 系统、零 issues，静态局限同 R1。compile6.json 等待完成，console6.json 错误 0。config-final.log 核 59 步和五表 1/5/15/5/13。未变更原生资源、源表、入口门槛、历史档和保护脚本，复用 R1 共用链、锁定、尺寸及恢复证据。本轮仅离线复核，没有启动 Unity 或再次使用历史档。R1 第 3 项的实际前置、业务、交互和媒体缺口仍保留。
