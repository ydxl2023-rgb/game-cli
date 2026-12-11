# 旅店独立验收缺陷

保留原失败及修复史，R不修改产品。以下保留初次预审、真实运行失败及修复史。当前final03已独立完成必要复验，R01～R04均关闭，无开放必需产品缺陷；历史描述中的“待验”属于当时记录。

|ID|优先级/状态|操作/预期/实际依据|责任与影响复验|
|---|---|---|---|
|INN-R01|P1，final03已独立复验关闭|付费用餐在完整重启/重建Home或旧deadline迁移后，到期应从原RestPoint出店显示模型和行动力反馈。预审版`HomeScene.CreateActorDefinitions`383起只按医院/招募/dispatch恢复Actor位置，没有读取inn Dining/Leaving；`HomeInnRuntime.Tick`83～90只为Leaving展示/确认完成，Dining和Leaving均不装路线/恢复位置，因此会从医院或recruit.End旧位置显示/出发。原`BuildingHero.HandleNotification`的HeroFinishUseConsumable明确`WarpTo(RestPoint + GetExecuteHeroOffsetPos)`。A随后增加Dining/Leaving的RestPoint出生恢复及Leaving一次Hotel15位原偏移Warp；R已重读公式与原实际方法一致，但没有本轮运行证据。|M/A处理世界位置恢复，保持既有付款、deadline和dispatch。修复后R完整重启与旧档迁移分别核实际Actor位置、模型/反馈、再出发与经济不重复；多英雄出店及未改付费账本按影响复验。|
|INN-R02|P2，final03已独立复验关闭|R01修复引入`HomeInnRuntime.exits`保存每次Leaving的visitId，预审Tick只Add、没有移除已完成/替换visit，Clear也不清；真实自动探索/用餐长期运行时每餐增一条，集合无界增长。随后开发增加每Tick按当前Leaving visit清理并在Clear时Clear；R已重读，运行尚未验。|M/A只保留当前有效visit的exit ownership或按现有visits清理，避免同visit重复Warp。R静态重读后以多轮/退出生命周期核有限数量及位置不重复变化。|
|INN-R03|P2，final03已独立复验关闭；early01原件保留|原`BuildingHero.HandleNotification.HeroFinishUseConsumable`在创建行动力MoneyFloat、RestPoint偏移Warp、FinishState(Rest)后立即SelectAction；没有等待反馈结束。当前Leaving被IsServing/Explore.Eligible/BattleDeployment阻挡，直到HomeInnWorldView.Finished(原in2完整时长)才Complete，增加了原过程没有的动作等待。M独立提出疑点，R实际重读原处理分支确认。|A研究并由M集成动作与独立反馈分离；出店Warp+反馈启动后恢复原动作选择，反馈不能被新探索或新visit截断。后续核动作释放时点、完整反馈、经济/完成计数不重发；不回写early01或中断早期非主链。|
|INN-R04|P1，final03已独立复验关闭；final02真实失败保留|`20261208-153444-party-ix-route`：真实购铜12（玩家−120）、真实锻造129兼容110002实例8后，声明仅Home1/5未付费等待边界。frame189实际129仍Moving/GoingToWait，原生取消→Complete，同一native帧经现正常aggregate接受实例8购装预留，价113/未提交。frame194～243的17样本中counter owner一直持有该订单、目标`(-2.06,35.1614,26.14)`且arrived=false；Actor6私有route却被换成仅当前位置`(-20.4066,35.1614,1.8967)`一个点，waypoint1、Waiting、位置完全不变，柜台无法到达/成交。Home Tick当前dispatch→tax→purchase→inn，而Inn.Remove的FollowRoute([position])在新counter安装后执行，与原ConditionStateMachine先OnBreak.StopMove再新OnEnter相违。|M按已核原机制将Inn过期路线清理移到Home新路线安装前，保留Inn服务表现Tick顺序；R不能改产品。复验本购装case的真实路线/终点/.5秒成交/动作等待/独立反馈，并重验cancel→Explore实际世界出口，不能只以状态Moving签走路。税同帧仍须精确界定覆盖，不由购装单例自动推定。|

静态预审版本：`HomeScene.cs` SHA256 `3018687a24b58017367b7015fa04aba8fd45676d36b9e1477c7165bdf06176c5`；`HomeInnRuntime.cs` `db28f5ece4ce21a63ca6b24843dd25389b2e053aa27bef9de430e3e54b6828a8`。后续候选变化须重读相关方法，不能将本行自动当最终候选失败或通过。

R04原件位于上述run：`actual-one-frame-cancel-and-normal-purchase.json`、`actual-owner-actor-route-after-single-frame-handoff.json`、`actual-counter-single-frame-handoff-frames.jsonl`、`actual-inn-single-frame-handoff-world-frames.jsonl`、同步分段录像、`final-natural-failure.json`。预留明确标为并发边界API调用，只有取消/购料/制作是实际原生指针，不冒称预留本身为自然UI操作。没有强制路由/到达/计时/经济提交。R2离线独立复核待回报。

R04 mandatory finally已核本次保护native7/typed逐值精确恢复、activeBackup=false、Stopped/unpaused UTC07:42:50.6076390Z、final02冻结6712文件无变化；随后M明确接收Unity租约。此历史恢复不能代替最终候选整体验收后的恢复门禁。

## final03最终独立关闭

- R01：09同步原MINIWOW_TOWN_READY在首世界Tick前捕获旧paid主英雄实际RestPoint出生；旧原deadline/已扣经济保持，当前自然/卸载/出店与独立反馈互证。FINAL03-THREE-CAPTURE-LEGACY-R2.md与主14 10/11原件。
- R02：原exits只保留当前Leaving且Clear释放，natural同源6餐/多次出店不累积旧visit，结束已付费全部Complete、float清空；独立卸载/重登迟到所有权也拒绝。当前静态/trace与R2生命周期报告通过。
- R03：出店启动原in2后立即原探索动作，float持续原完整动画并自然清空；不再以视觉时长阻挡下一动作，身份与实际gain一一对应。FINAL03-NATURAL-HANDOFF-R2.md。
- R04：final03同帧原生取消未付费129→现aggregate购装后，真实多点路线到counter，>=.5秒本人成交、动作等待/独立反馈自然清空；另实际多点到原Exit而非只看Moving。FINAL03-NATURAL-HANDOFF-R2.md、FINAL03-CANCEL-EXIT-R2.md。当前柜台离屏限制保留，可见原飞币/泡/money由FINAL03-COUNTER-VISIBLE-REUSE-R2.md按实际03五方法/十一字段/五保存子树/八资源+meta精确核对并重新scan/inspect复用。

MEDIA-R2-04完整heroArea/pivot/Body/bar/Y序及非空Clear/重开，MEDIA-R2-05原棕色价签，均在当前1920/2400原生与动态补证关闭。最终172014两补范围R2独立774源hash/131同帧native/4scan+2inspect通过，见FINAL03-CAPACITY-THREE-FOLLOWUPS-R2.md。

原工具失败另留原件，不等同未修复产品缺陷；按FINAL03-EVIDENCE-NOTES.md及closed-scope分类复用有效证据。完整35判据、三类签字和最后原档门见FINAL03-ACCEPTANCE-R.json。R不改产品代码，不提交/推送/发布，不启动下一系统。
