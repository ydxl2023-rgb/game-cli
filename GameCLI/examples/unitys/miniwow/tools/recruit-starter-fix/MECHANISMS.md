# 新手固定六人招募纠正

2026-12-07，用户在60540（5-2）发现仅五名英雄并明确要求修正。取代此前“首招139、随后三候选可重复”的本地新手规则。仅本修复范围；不改任务人数、不赠英雄、哨子或金币、不回滚旧消费或碎片。

## 实际依据与必要差异

|来源实际方法／输入／状态／提交|目标现有机制|本次沿用与纠正|
|---|---|---|
|tbglobal.HeroCallFirst：Pool=[143,127,139]、DrawHero=139；60113/60114取得129/133，125来自开场|RecruitStep/RecruitHero/RecruitResult正式Excel导出配置，当前英雄归属由HomeVillage持有|固定六人为125/129/133/139/143/127。没有新增名单、成本或权重配置，因此不改Excel或生成代码|
|HeroProxy.RequestCallHeroInitData/RequestCallHero：消费ack.callPool、结果与数值；UpdateCallPool保留零权重，UIHeroCallMainView.Refresh读取实时池|RecruitEntity.Call在隔离HomeVillageSave校验、选择、扣费、记录pending结果；HomeVillage.ExecuteRecruitCall通过Snapshot→Commit统一持久化|首招139沿用。后续未集齐时过滤实际已拥有者，按现有权重在缺少者中选择；集齐才恢复三候选重复转片。客户端源码没有服务端选取实现，不伪称证明143/127固定先后。该纠正来自用户本次原作体验说明|
|原招募确认后播放HeroCallingPage，结果与新英雄展示独立，关闭/跳过不重新抽取|RecruitSystem.OnCall/OnCallResultClose、UIRecruitCall及RecruitCallingView既有持久结果/原光效/确认；AcknowledgeRecruitCall精确receipt校验|不改提交时点、扣1哨、原动画/结果、初始钱包、重复碎片数量、首次自动部署或后续手动部署。新结果pendingCallRuleVersion=2；旧版本已提交pending结果原样恢复和确认，不重新计算|

旧档兼容：不使用regularCount<3之类次数门槛。即使已抽3次或更多，只要127/139/143仍有缺少，下一次真实招募只选缺少者。不会在读档、刷新页面或升级时自动补发。

读取了development README、SYSTEMS、CONFIGURATION、FRAMEWORK、AUTHOR-STYLE及共享development-rules，目标HomeVillage Snapshot/Commit与RecruitSystem实际调用和清理路径。源码漂移仍stale559；不刷新共享基线冒称全文审核。目标没有新的框架调用或重载，沿现实体快照、唯一聚合及Widget生命周期。

## 验证范围

独立验收需检查两种新手取得顺序均无重复、五人旧档缺127必得、齐后重复转片、哨不足拒绝、重复请求/待确认拒绝、旧pending结果和完整重启、实际原招募入口/动画/结果/确认及恢复最新用户档。真实六人拥有不等于已装备六人；60540仍观察真实装备人数。

共享Unity由M编译/冻结后交R独占，R不参与产品实现。RecruitEntity提供只读GetCallProbability，与实际Call共享同一缺少者过滤；Widget只格式化原basis-point/F2文字。保留原VM字段顺序，追加三概率和三显隐，正式Metadata绑定已有概率节点。原零概率call控制器的勾角标在旧扁平导出中被丢弃，本次用现有两图与原几何恢复三组；零概率文字留空，不引入0%替代表现。作者仅通过现MiniwowChapterSetup.Poll的显式请求操作同一预制，没有新加载器或轮询器，详见[a展示机制](a/MECHANISMS.md)及[零态来源](a/ZERO-STATE.md)。

原资产制作计划误用了仅能在Play调用的CLI call；实际制作改为Stopped时向原`tools/chapter-two/install.request`写入`call-probabilities-plan`／`call-probabilities`，等原`install-result.json`匹配operation并核对ok和details。错误命令保留于TOOL-FAILURES，不当作产品通过。原MiniwowRecruitTransactionProbe的重复边界输入也同步纠正为三候选均已拥有，以免旧工具继续要求新手缺人时转片。
