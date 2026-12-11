# 主集成人工复核

2026-12-06，候选02。本页是实现/职责复核，不代替R的运行、UI和自然章节结论。

- HomeVillage仍持有唯一库存、个人钱包、归属、领奖收据与持久提交。AutoUse只改detached候选，碎片/quest溢出在Commit前；已有任务收据不再次发奖。展示队列只保存未确认结果，不复制归属或钱包，未增加存储键。
- 普通招募与原首抽自动部署路径保留；奖励激活不增加regularCount、不改招募随机流、不自动部署。原1397任务单任务奖励ID唯一，因此用原任务收据+物品ID确认展示，无新UUID。138初星只解锁1380101，另外两技能仅展示原解锁条件。
- SkillRandomTargets是配置字段，沿FightRuleSnapshot复制。局部流来自现attempt身份，沿已有LCG无放回选择，Swap使用同身份，结果冻结在原effects。未新增全局随机状态、存档seed、加载器或取消代次；抽样实现不冒称原服务器PRNG。
- 对话与设施导航共享原TaskPresentationAction/路网。实际已派发Active任务及真实建筑等级决定可用对话，Home不同时接受经营路线；提交时再次核对。无任务ID特判，最后确认及独立领奖时点保留。
- 装备、拥有、部署、普通招募累计分别接线；观察读取唯一装备实例/合法部署并报告绝对值。TaskChanged重放沿TaskEntity只接受进度上升的门槛，重复观察不累加。
- 原列表沿VList/SyncScrollRect与单模板，行用配置ID，选择仍经BattleEntryEntity校验。实体管规则，Widget投影并发意图；无具体业务System互调。
- 资源/Metadata通过AssetDatabase及正式生成器制作，保留旧map_0、UIFight、UIBattleEntry、UIBattleDeployment、UIHomeOpening GUID。旧骨骼读配置复用，无冗余目录；未手写Unity YAML或生成代码。
- 铜锭补原HomeBuildingItem并沿RefreshRewardItems绑定，启用章节普通奖励先核原Sprite，AutoUse由获得页展示。未改变奖励事务，不以跳过未知图标掩盖缺配置。
- 138钱包不添无授权金币。C发现、费用失败策略、波次、分账/税率及未知掉落仍待定，能力夹具不证明自然6/7装备或章节完成。

全项目oathx-code/12检查155个手写运行时文件、0error；架构oathx-architecture/1检查202文件/11系统、0issue。Editor制作工具另经A/B/M同版Roslyn复核。保留报告中的规则SHA、排除、review和限制；静态通过不证明视觉、动态交互、反射路径、全部生成/第三方代码正确，源符号架构不替代Unity编译。

制作阶段发现并修复旧Boss模板、Title重名、品质牌同名误选、旧骨骼路径硬拼及Call子树重复pivots键，原失败与精确修复保留；新能力仍由R在冻结候选独立实跑。

候选03集中退修人工复核：GetTask对未派发ID是调用方错误，原TaskCollection.GetTasks只返回实际实例，原ShowOutcome已经允许null；因此只改OnFinished查询，不增加新任务状态/Dispatch/包装方法，结算和收据原样保留。新UI请求统一ReqRecruitCloseHeroReward并归主UI源文件，同四处强类型路由更名，payload/handler/存档不变，无字符串/反射消费者。技能错位由对应框0/.5/1锚点差异引起，原生仅修两RectTransform，未隐藏错误图或整页重建；精确内存反推旧字节SHA证明其余对象/引用不变。全工程当前代码与架构检查、Unity编译/Console0已通过，动态复验归R，Inspector目视限制仍单列。

候选04人工复核：仅BattleEntrySystem一文件把已有HomeReady历史重放用于后派发TaskChanged，并保留VillageChanged入口。没有维护第二份次数/生命周期/取消代次；从一次真实快照读通关集合与集结收据，分别按原condition/stageId发绝对值，部署有效性只决定人数事件。TaskSystem仅向实际实例Apply，Active/next>progress门槛使重放收敛，不创建未来任务、不发奖。当前全工程两项静态检查及Unity编译/Console0通过，原始报告保留排除及反射/生成/第三方/动态限制，不能把11个开发stub检查或0issue替代R同Play派发与UI/自然运行证据。

## 当前静态报告的人工提示

候选05代码报告passed、0 error，仍有7条severity=review，不宣称代码报告0 issues。155文件/28447行/3444成员的风格范围、Config生成目录等排除和OX031额外资产命名范围以原报告为准；架构202文件/11系统0 issue。代码报告SHA256 `fb11789f7d25311f0567a7551f614bb1ddb5ee335b2da5d71afcac2d9c784979`；架构报告SHA256 `2c59381bf4fc1f0406b157bb0a29865008305f3656c4c1c32fb32c6d502cb668`。7条提示与04相同；当前新增ShowLane参数/文档与动态NameTextID赋值未新增提示。

|提示位置|实际方法核对及边界|
|---|---|
|GamePlugin.cs:359，OX020|ReadConfigFiles的null/empty资源是配置加载失败结果，目录/Bundle加载回调将其bool传给启动完成端，不装默认表掩盖失败；本轮未改该方法。|
|GamePlugin.cs，OX017|已读UNITY_EDITOR import/本地目录加载分支和非Editor Local显式MINIWOW_LOCAL_CONFIG_REQUIRES_EDITOR/false分支；本轮Unity Editor编译覆盖Editor，不宣称非Editor构建或全部符号验证。|
|ActorEntity.cs:220，OX020|Initialize为bool事务校验：拒绝null/无效spawn或重复初始化，不安装部分路线。HomeEntity逐个候选失败会Destroy已建候选；本轮无改动。|
|HomeEntity.cs:262，OX020|InitializeActors在空town上原子安装整组；null/empty或已有实例返回false，失败清理候选。HomeRuntime实际调用方记录MINIWOW_TOWN_BINDINGS_INVALID并停止就绪流程；不是吞错后继续。|
|HomeScene.cs:251，OX020|Initialize同时检查生命周期owner/实体与序列化场景绑定。HomeRuntime的false分支Release场景绑定/演员并记录MINIWOW_TOWN_ACTOR_BINDINGS_INVALID；本轮未扩展/迁移这些历史检查。|
|UIHome.cs:300，OX016|FormatAmount是已有动态数字的中文“万”单位格式，非本轮新增固定页面文案。保留为现有语言格式限制，不声称已经多语言化该单位；本批新固定文案均走源表。|
|TaskEntity.cs:127，OX020|奖励receiver是可缺失的会话集成；有奖励而未注册时明确MissingRewardReceiver，任务不标Claimed/不发奖。该分支有定义结果，不是对必需依赖无意义判空。|

这些是本轮人工核对事实，不构成对历史文件全量风格/设计豁免；没有借review提示改造任务范围之外的系统。

候选05人工复核：房间名称来自冻结report.stageId，而非可切换入口状态；只用现有BattleEntry.NameTextID/CommonText，不增加名称缓存/关卡特判。原CapturePlayback报告、动作/结算/清理及视口等22个相关方法与04原字节一致，整文件差异限文档、ShowLane签名/标题赋值/唯一调用。已有配置覆盖旧101001/2与新101003/4，实际旧fmt3/4报告都有有效stageId，未补猜测默认值。当前全工程检查、Unity成功编译及Console0独立保留，标题/138实际播放/剩余失败清理仍归R动态验收，不能用开发5份归档检查代签。
