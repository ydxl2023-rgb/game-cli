# 3-1兄弟引导漏配修复

2026-12-05。用户在当前第三章任务60321点击HUD时报`No task presentation handler accepted: Navigate`。实际Task60321的Guide1000040执行Navigate60021，但RecruitStep只注册了首章60106和第二章60217的兄弟对话，`RecruitEntity.FindStep`找不到当前可用交互，因此TaskPresentationAction按严格契约抛错。

## 原作与沿用机制

原`tbtask60321`要求FinishTalk、NPCTalkID3037，原`tbguidetask1000040`指向兄弟60021；`tbconversation3037`仅3037001一行，肖像为已安装的Conversation_brother_1。原`BuildingInteractiveModule.SetBroState/TriggerSetEntranceBubble`按当前任务和建筑类型显示对话入口，`ConversationManager.StartConversation`结束回调进入`TaskProxy.RequestTaskFinishTalk`。原跳过会结束对话并触发回调，隐藏/退出本身不完成。

目标沿用已有`RecruitEntity.FindStep`校验前置领取、当前Active及未完成收据，`RecruitSystem.OnPresentation`接管真实路线，场景到达才打开原UIRecruit，最后确认由`HomeVillageEntity.ExecuteRecruit`一次提交对话收据，再经`ReportProgress`报告FinishTalk。任务奖励继续由HUD手动领取，和对话完成收据分开。取消导航、返回登录、异步页面关闭和迟到回调沿已有所有权机制，不新建替代处理器或吞异常。

必要产品差异仍是既有本地事务代替原服务器请求；仅补本次任务所需配置，不实现村庄升级、MW-058或第三章整章。未修改运行时代码、资源、任务完成条件、Guide、奖励数量或后续章节状态。

## 配置变更与验证

- propRecruit源表增加60321 Conversation/60021/前置60220/对话3037/AutoClaim0和原3037001对话行。
- propCommonText增加原姓名、台词映射；兄弟姓名复用现语言项，仅新增一个原台词语言值。
- collect.py同步这两项来源，防再生成时漏回。正式UnityCLI Excel dry-run/write后，沿现e2cs导表与全配置验证；生成C#与bytes均来自导表，没有手改。
- 精确差异确认既有RecruitStep/Dialogue/CommonText/Language全部行保持不变；已安装原肖像复用，无新资源。
- 编译、代码与架构检查通过，保留静态检查覆盖限制；源码学习漂移仍stale559，未刷新基线掩盖变化。

独立R六项真实交互验证：当前用户档HUD导航到兄弟、真实摇杆中断再点、对话返登取消重开、最后确认只Completed不自动领、10金币手领及重复拒绝、Completed/Claimed两状态完整重启。原始证据位于`client/Library/GameCLI/MultiPartyBattle/acceptance/20261205-095112-task31-live`，独立结果见`tools/multi-party-battle/acceptance/task31-fix-review.md`。

本次使用今天新捕获的用户档保护记录`Library/GameCLI/Task31Fix/20261205-094128/protection.json`，SHA256 `070c6490da6db26a826e26eb6ed1171935a507380f9c0c1f783b765b03e16248`，测试后精确恢复；未使用前批S0覆盖用户新进度。候选6095文件SHA `af9c816f344fe3759d4bdad90593b75e36aa28172e430d1be26f7343a972d44d`，测试后无漂移。未启动或验收3-2，未将本修复冒称父章节完成。
