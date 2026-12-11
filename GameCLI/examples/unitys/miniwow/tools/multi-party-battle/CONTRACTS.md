# S1 契约：多人编队与101002

2026-12-04。S2接口冻结1；S3具体调用面在059/062独立签收后补充，现阶段禁止正式实施063。依据A/B机制对照及用户本轮明确批准。框架与原作方法证据见各角色MECHANISMS及source hashes；development漂移保留stale，按本批方法核对。

## 权威身份与存档

HeroCollectionEntity 是唯一归属投影，HomeVillageSave 是已有单次原子提交。此阶段原作HeroList按heroMeta.id唯一，沿用现产品配置键作拥有英雄键；不生成重复英雄副本。FightParticipant `ownedHeroId`标识拥有者，`modelId`查模型，`instanceId`标识本场动作对象，`slot`标识本场队内有序位置。三者不得混用。

M新增 HomeVillageSave.heroGoldById（额外英雄金币），primary沿用heroGold；缺失额外金币在迁移/真实招募Commit时按对应RecruitHero.InitialGold初始化一次。HeroCollection.Restore必须更新已存在英雄，不得每次恢复初始金币。M提供村庄 `ReadHeroGold(int heroId)`，以及处理隔离候选的 `internal static long ReadHeroGold(HomeVillageSave next, int heroId)`、`internal static bool SpendHeroGold(HomeVillageSave next, int heroId, long amount)`；拒绝未拥有/负消耗/不足，失败不改状态。

## MW-059

保留已签收首抽139及原cost81001×1。用户已批准：之后仅原版143/127/139三候选按20:20:20本地抽取；结果与PRNG状态在同一事务保存；已拥有按原tbhero.ChipID/TranslateChip转碎片，无重复拥有实例、不扩池/等级刷新。该规则明确是本地规则，不声称还原服务器池生成/随机数算法。

A定义RecruitSave事务身份、收据、PRNG和pending结果字段。每次新合法请求有独立身份；重试旧身份不再次扣费/累计；pending未确认不接受新抽。仍由HomeVillageEntity.ExecuteRecruitCall复制候选、调用RecruitEntity规则、Commit一次。若需更改参数签名，A给M精确最小hunk。免费/剧情收据不计常规次数。结果先提交再表现；关闭/重启保留pending，确认仅清理表现意图，不重抽/重扣。A给精确源表/文案行请求，M用UnityCLI合并后导出。

## MW-062

B拥有Blacksmith实体与页面的实现；显式selectedHero和owned equipment实例。Primary旧入口默认仍支持；职业Common或同职业、材料/金币/真实归属均在事务内校验，取消不提交，重试不重复交易。更换旧装备按原方法处理并记录。

保留旧equipped武器字典作为当前唯一武器真值；本阶段五配方均原Weapon，禁止凭空扩出Armor/Ring配方。B提供 `CaptureAttributes(HomeVillageEntity village, int heroId)`，独立快照含heroId、基础/装备Attack/Health/Armor、equipmentIds、规则版本。属性由归属和装备派生，不持久第二份缓存。原表绝对值与本地战斗换算分开。多部位统计若本阶段原输入不可达，R核证范围后判定，不能伪造产品装备通过。

## S3 方向与必须保留的边界

用户已批准101002独立本地v3，由M/B写清确定换算与算例，R复算；保留101001 v2兼容。原模型/波次/技能表现有源表依据，服务器技能数值无法证明时明确本地选择。

FightLane.members有序列表；旧hero显式迁为单成员。B拥有FightReport/FightRuleSnapshot、计算、Runtime/BattleLaneView及播放消费者；A拥有BattleDeploymentEntity、BattleEntryEntity/System和对应UI/VM（063获准后）。跨方调用签名先由M协调。旧报告不按现配置重算历史奖励。

原一级村庄DeployHero=4、三队；原UIGatherTeam提供每队5头像。产品采用4部署/每队5的本地限制，不声称客户端已证明服务器每队硬上限。现四合法英雄可2/1/1，未见第二个队内头像独立等级门槛。总第5部署仍锁，不实现058。草稿取消不提交；保存部署与本场快照分开；名单入场后不可被外部更改污染。

实施前原方法复核修正：UIDeployHeroView.OnClickHero→RequestDeployHero ack是每次点击即时入驻/离驻，Back仅关闭，deployBtn为快速上阵；没有独立保存草稿。故本批部署沿用即时提交，原计划“草稿取消”只适用于确有未提交选择的操作，不发明保存页。P04该子分支交R按原码证据判断；容量/锁/离驻、取消未提交选择/集结仍必验。部署持久名单与本场快照继续分开。

S3接口冻结：保留FightResolver.Resolve(stageId,HeroEntity[])的旧v2；新增Resolve(stageId,HeroEntity[][],BlacksmithAttributes[])及内部Resolve(stageId,HeroEntity[][],FightRuleSnapshot)。属性按heroId关联；FightRuleSnapshot复制已得属性，不查后续变化。FightLane.members为新报告唯一成员真值，GetMembers仅在旧报告空members时兼容hero。新报告不重复写可变hero副本。

同场换位另用internal Resolve(stageId,FightParticipant[][] frozenParty,FightRuleSnapshot inputs)，只重排冻结的初始成员值。v3绝对health不得当healthPercent重建虚假HeroEntity；不得从绝对HP比例反推而改变舍入。最终HP按instance/ownedHeroId保存在report；沿用已签收v2的跨场策略，本批不新增持久掉血、经验或未知英雄金币战利品，不宣称已恢复原服务器完整养成结算。

结算仍最终一路播放完成→验证当前attempt→一次村庄Commit（progress+reward+receipt）→通知。原101002首通两项81001×3和70008×100，B定义兼容旧firstClearReward的firstClearRewards；M合入SettleFight。集结只写assembly，不写通关。A/B/A迟到结果保留B；重复首通不再发放；任务手领奖励独立收据。退出沿用已签收放弃未提交场次策略，不发明续播。

用户后续明确批准常规掉落裁剪：客户端只包含服务器DropID1002、无内容映射，故本批不生成未知常规/重复掉落。保留独立常规奖励接口和空策略配置，仅发已知首通两项；不声称原服无掉落。

v3确定公式：maxHP=ceil(totalHealth×100/576)，currentHP=floor(maxHP×healthPercent/100)，资格HP>0时最少1；attack=max(1,floor(totalAttack×20/60))，armor=max(0,floor(totalArmor×100/576))。伤害max(1,floor(attack×coefficientBps×100/(10000×(100+targetArmor)×divisor)))并clamp当前HP；仅敌方沿用既有wave.DamageDivisor=3，友方1。所有数值参数入源表。每回合双方依slot确定行动与选敌，死亡立即排除；100回合上限明确判负。技能效果遵循源列表顺序和目标，129的25%追加使用每第4次符合条件普攻的确定本地替代，Boss两回合吸血持续施放回合与下一回合，不依赖播放速度或帧率。原服务端随机、伤害与触发未知部分均列本地差异，R按规则及算例复算。

## 所有权和推进

A正式实施059、B正式实施062；只改隔离工作区。共享实体、配置/导表、资源/预制/Metadata、数据库均M单写；A/B给最小补丁，不整文件覆盖。R只读审核和独立运行，不修产品。R签收059/062之前063不实施、不in_progress。B可离线准备060依据，技术依赖仍仅025。

每工单必须保留原作文件/版本/实际方法→输入、校验、状态变更与提交时点→目标机制→沿用及必要差异，含失败、取消、清理。自检及编译不代替R独立运行；33项及UI六门槛逐项留原始证据。最终候选真实招募/合法装备→多人→101002完整胜利→回城→重启是硬门槛。

## S3 实施接口与明确适配

R已签收059/062并解除063实施依赖。持久BattleDeploymentSave version1/slots，slot为0..4，lane为1..3，默认null不提交兼容投影；报告FightParticipant.slot为1..5，在保存边界减1。HomeVillage单写ExecuteDeployment/FastDeploy/SaveDeployment，委托Entry的唯一策略；仅Applied/有效已变位置Commit，不复制资格或属性计算。场中门禁由System检查当前Runtime，原点击即时提交，Back不另存。

快捷部署原客户端只发请求/消费服务器名单，未知服务器选人算法。本产品必要离线差异：按当前已有Power降序/ID升序，取实际容量内合法拥有者，轮流分配三路；不称原服务器算法。手动首次139入驻保留旧三路并追加第一未满队，得到2/1/1。资格保留现有本地活血/医院/探索离开/旅店休息门禁。未实现058升级；只读真实settlementLevel及原39行DeployHero。

资源实际消费修正：原UIBattlePassage是制作模板，原MiniwowBattlePassageSetup实例化进UIFight后才添加/绑定BattlePassageView。新安装只修改UIFight序列化passage，Gather/OutcomeDetails各15个真实槽；不向raw模板加空组件或宣称其已具业务View。六英雄Spine复用Town原GUID，原输入15文件字节相同/3atlas仅换行差；本批误复制FirstBattle的三目录经S0不存在及SHA核验后原生删除，保留命令事实（asset delete不支持dry-run，未将其输出冒称预览）。

SourceBattleParticle仅适配实际36材质的7个原Uber程序，含trail/自定义顶点流与37采样状态；源码/组件版本移植是明确渲染适配，原程序/纹理/mesh/物料参数及实际消费者有证据，仍须当前Unity ShaderUtil/真实技能画面与生命周期验证。不以原PNG或编译通过替代U3/U6。

S4资格补证（v8）：上文“探索离开”区分显式新手旅程和常规被动派遣。显式旅程 IsAway() 且配置 HeroID 与当前英雄相同才拒绝；常规派遣沿用原 ForceGather/OnBreak 的集结接管机制，由现有 FightRuntime 所有权使 HomeExploreDispatchRuntime 停路、ExploreSystem 将派遣置 Suspended 并换 dispatchId，迟到 arrival 不结算。部署不清空探索、不伪召回、不放宽HP/医院/休息/归属/容量。原方法、源hash和取消清理见 a/formation-design/MW-063-V8-PASSIVE-HANDOFF.md；实际自然60321四名英雄可形成2/1/1。

S4结果页修复（v14）：UIFight 实际 passage 内每个奖励卡只拥有自身一个 Whistle 和 RewardQuantity；按真实 grantedRewards 绑定原81001/70008资源、数量和显隐。仅使用原生 PrefabUtility 修改奖励区并保留GUID，移除本批误生成的两个已预览身份节点。原 CommonItem 消费和失败/清理机制见 b/D060-reward-card-owner-v14.md。临时任务 Scroll 沿用原过渡生命周期，不删除或强制隐藏；独立验收仍须实际画面及live状态。
