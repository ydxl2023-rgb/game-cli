# 第5轮集中工具修复建议（只读分析）

本文件不运行Unity、不修改生产代码。total04已结束；root统一实现工具修复，完成离线检查后，随最终候选与fresh用户档保护进入唯一total05。不得再为工具探测启动预验会话。

## E01制作就绪的准确边界

原始证据均在最后 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-134930-party-hero-completion-batch/`。`0567-E01-actual-craft-Inn.json`一次真实制作accepted=true；随后 `0568-E01-actual-craft-Inn.json` pointer.accepted=false，active=true、ownsRaycast=true、topHit=Select、interactable=false，point=[540,331.75]。before.items==after.items，未提交制作；当时fish53、food0、automatic=false、workId=null/workProductId0/workEndTicks0，129已780。现driver只隔墙钟3.2秒，并未观测实际VM/native交互就绪。

实际生产来源：`Systems/Inn/VM/VMInnItem.cs:46`的SelectInteractable绑定SyncInteractable；`UI/UIInn.cs:100`manualCooldowns字典；PlayProduction:227–244手工制作写 `Time.unscaledTime + CraftSeconds`并置VM false；RefreshRecipes:340按字典是否存在设交互；RefreshTimers:181/208–212实际deadline到后移除key并置true；InnSystem定时协程用WaitForSeconds(.1f)调用RefreshTimers；AnimateProduction:492起用unscaledDeltaTime推进原制作/飞行动画；Deactive清production/cooldown。配置CraftSeconds3/FlightSeconds.5。

这证明正确的等待条件归属，尚不能证明0568一定是生产cooldown错误。现有日志缺VM.SelectInteractable、Button.interactable/CanvasGroup继承、deadline/Time.unscaledTime、生产coroutine/frame以及刷新迭代。只凭ownsRaycast和墙钟sleep不足以归因。

## 一次集中补齐的就绪DTO与执行规则

1. 全部制作helper统一按productId定位实际当前UIInn实例和原绑定item，输出：widget实例/active、VM.SelectInteractable、Button.interactable与IsInteractable、父CanvasGroup interactable/blocksRaycasts、topHit/ownsRaycast、manualCooldown是否存在/deadline、Time.unscaledTime/realtime/timeScale/frame、production是否存在/进度、当前实际材料库存/配方需求/业务可用及产能。全部Vector/Rect/Bounds等只输出标量投影，不再返回Unity结构体。
2. 只读轮询实际页面、材料可制作、无未结束手工production/cooldown、VM及native按钮可交互且真实raycast命中；以推进中的真实帧和业务条件为准。就绪后仅执行一次原pointer，再验证原材料扣减/成品或真实生产状态/收据。不能强制enable、直接调RefreshTimers、改deadline/timeScale、反复click、用固定sleep替代证明。
3. 若材料/产能/业务资格不足，输出明确不可制作原因，允许既有合法实际收集/服务流程；不能注入物品、钱包或经验。若deadline已过、帧正常推进且预期刷新发生而VM/native仍禁用，完整记录该新增具体生产异常，停止此依赖链并列缺口，不能无限重试。
4. 从真实13胜typed精确恢复后，保留材料和已付服务时间。检查点现有fish55、food0、medicine8，129个人币499939、HP480；其真实inn visit `7a8cc012e8a04d078906be9b5b53da08` phase5已付17，power5/capacity5；dispatch `cb4eb45a1c8f4a04aa7a236ca8f56bc9` phase1/stamina5/sequence0。应先观察这条真实已出发旅程能否自然完成第14胜，不为制作而重建或覆盖原服务。不得把phase/time/seed改写成更方便输入。
5. 自然准则按该英雄累计真实收据总数14和实际首升判定，而非从每次handler新baseline再额外要求14条。其他英雄成长不替代129。随后同129属性→部署实际新战斗→结算返回→完整重启；125 Buff9说明代表单列，不能冒称其为129成长展示。

## 其余集中工具前置

执行前冻结最终--cases及依赖图；已知产品阻断直接blocked/incomplete，不调用依赖handler。函数结果与UI媒体结果分开，B11虽trace rooms3/finished但原片Login不能签native可见。所有native参数/模块所有者、typed三key envelope、冷Login前置、返回/cleanup、DTO全部Unity值类型、Int64字符串桥、popup后缀、Horn统一原pointer路径一次只读核完。后端/guard保持原window-video，真实Stop/Play重载放采集业务段外；每个finish失败也须确认原进程closed。

total05输入必须引用REVIEWED-CASES-TOTAL04.json及SHA，不能仅看最后raw failed/reused状态；其原始reuse链和R02/R04只读postcheck完整保留。新候选差异确定受影响项，预案31项与24复用见TOTAL05-IMPACT-PROPOSAL.json；若描述/Reward/UIHero/font等也改，再加对应L项。最终fresh保护、正常释放Stop、typed+完整namespace双镜像exact恢复、Stopped/unpaused/no backup及Console核对均必做。
