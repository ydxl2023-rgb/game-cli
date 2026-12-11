# HP／探索／灵魂圣所职责静态复核

R `/root/reviewer`，2026-12-10。此轮仍无 Unity 调用、用户档写入或产品修改。源码在 M 集成中发生变化，最终必须按冻结manifest差分复核；本文不能替代实际流程/UI签字。

## HP、战斗与事务

实际阅读并复核 `HeroEntity.ReadHealth/ReadMaxHealth/ReadHealthPercent/MigrateHealth/RecoverHealth/Restore`、`BlacksmithEntity.CaptureAttributes(HomeVillageSave,int)`、`HomeVillageEntity` 构造与 `Commit`、`FightResolver.CreateAlly/ResolveHunting`、`FightRuleSnapshot` 相应重载、`BattleEntryEntity.Gather`、`HospitalEntity.Request/Advance`。

- healthPoints是唯一当前实际HP。缺项按本owner旧百分比ceil迁移，已有值仅裁0..当前真实装备最大HP，不被旧百分比覆盖；Commit后恢复既有Hero实体投影。0不由药物或Math.Max(1)复活。
- 最大HP复用既有装备快照的baseHealth+equipmentHealth；没有独立属性公式。新v3 current/max分别从实际HP和相同真实装备最大HP转换，细伤保留在原HP字典。v3 dead输入拒绝，旧v2路径仍按其历史百分比算法；旧report按冻结playback复制，不借新字段重算旧报告。
- 狩猎在BeginMapMove受理时冻结实际hero/monster/装备/rule/报告，执行完成才在同一村庄事务写HP、扣能、发原明确材料和event receipt。反向单位换算对负差按C#整数截断，死者显式0；表现层没有结算入口。
- 医院Request用实际HP比值判断80%与首次主英雄例外；付费到达、药品、收入、deadline及完成收据仍在实体规则/唯一Commit中。部署、探索、购装和服务资格读相同实际HP及未完visit，不增加第二钱包或健康状态。

截至本次静态阅读，没有发现新的确定性数值/事务缺陷；下面的旧医院反馈单位问题单独退开发处理。实际并发、旧档、浮字、截止和界面仍保持未签。

## 附件、路线和释放

实际核对 `ExploreSystem` 安装/停用/会话结束/时钟、`HomeExploreDispatchRuntime.Tick/Clear`、`GraveyardSystem`、`HomeGraveyardRuntime.Tick/RetireRoutes/Clear`、`HomeRuntime` 与 `HomeVillageRuntime` 的Ready/Attach/Release转发，以及 `ExploreEventDetailView`、BigMap相机/RT/renderer释放和Ghost私有材质释放。

- 探索和圣所释放先关闭各attached gate并清该owner路线/句柄；重装后明确Attach才由HomeVillageRuntime.Tick重建。持久派遣、visit、deadline和receipt不随视图释放清空。
- 当前世界到达使用 `FireEvent` 同步发送，实际Actor Waiting且到真实末角才发送。System核HomeReady和routeOwner，Entity核hero/dispatch或visit/phase。没有将Moving枚举或到期当世界到达。
- 同tick先Retire旅店/医院/圣所旧路线，再由各新owner安装。圣所Leaving确认之前仍由visit排他，结束后才让新行动接管。
- `OwnsExploreRoute/OwnsGraveyardRoute` 以当前对象引用认证；实际Tick gate及同步事件是其配套条件。源码不能证明卸载/重装、旧世界消息、加载取消或UI清理实际成立，这些在P4逐阶段实跑。
- detail当前源已改同def新step身份、旧对象引用即刻清空、独立camera、RT/死亡反馈释放及浮点时间。原图/动作资源的实际可见性必须由最终候选录像验证，不因代码中有Destroy而签收。

## code-development05 的人工review

该原始报告为267文件，status=passed但仍有10条review项；architecture-development03为321文件/13系统、无静态issue。两者只作为其源SHA范围的开发检查，不扩为最终规范签字。

| 位置/规则 | 实际分支与人工判定 |
| --- | --- |
| GamePlugin.ReadConfigFiles / OX020 | assets null/empty是配置来源失败的明确false结果，后续startup拒绝；没有拿空配置继续启动。 |
| GamePlugin / OX017 | 已读全部3组UNITY_EDITOR分支。Editor使用AssetDatabase本地目录；Player Local明确报MINIWOW_LOCAL_CONFIG_REQUIRES_EDITOR并false；bundle分支另用既有加载器。未将未实跑Player编译说成通过。 |
| ActorEntity.Initialize / OX020 | null/无效spawn、无路径、非有限坐标等属于Initialize(bool)明确拒绝边界；不创建部分有效actor。 |
| BattleEntryEntity.SelectRandom / OX020 | ReadRandomEvent可不存在/已退役；null/非Available/配置消费者不符返回Locked，不发奖或集结。 |
| BattleRandomMapCellView.Show / OX020 | 空实例是该单元格明确清空/隐藏状态，返回false；不是绕过必需绑定。 |
| BuildingEntity.GetUpgradeRequirement / OX020 | 缺失或不包含地区的唯一unlock集合明确返回该MapId未满足条件；不会将null当已解锁。 |
| ExploreEntity.ReadRandomEventConsumer / OX020 | 缺实例或地区/配置不符为Invalid，未交付消费者为Unsupported；不造普通/绿色替代。 |
| HomeEntity.InitializeActors / OX020 | spawns缺失/空或重复初始化返回false；候选actor失败有释放路径，不补猜配置ID。 |
| HomeScene.Initialize / OX020 | scene生命周期明确bool拒绝，失败释放现绑定；保持必须原生引用，不用查找fallback补缺资产。 |
| TaskEntity.TryClaim / OX020 | 有奖励但缺receiver返回MissingRewardReceiver，尚未开始发奖；无奖励任务不要求该可选接收器。 |

额外职责：System只编排实体、事件、页面/时钟；Widget用强类型Invalidate和UIRequestEvent/Send，不执行HP/库存结算；VM保持私有显示/输入字段，动态截止由实体投影。当前自有探索/墓地代码未发现另造System generation/requestedActive副本；没有运行时按名字补UI绑定。原生制作器/配置反射、生成字段、默认预处理分支及跨模块静态分析限制仍须随最终报告保留。

此后已有7个被code05索引的源发生变化：Battle/UIBattleEntry、Battle/VM/VMBattleEntry、ExploreEventDetailView、ExploreSystem、ExploreSystem.Level、Home/Scene/HomeHospitalWorldView、HospitalEntity。因此不能直接沿用code05为最终全项目检查，M须重跑并由R按差分复核。

## 医院旧反馈单位：已退开发的P2

扫描69个旧hospital run的143份typed preferences，**未找到恰好Leaving的typed档**，不声称当前索引合法输入已实际触发。真实原始trace `client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-195257-party-hospital-early/hospital-observations.jsonl` 第104行/frame2211存在129的 `77ee6b83bc1a44509734fe2719692355`、phase4、recoveredHealth50、无healthPoints；trace SHA `e455bbf0fe2b42c6f2dfc223e6fa268e7bf80d5d2e84e04f1884858103fdc66a`。这是旧声明受伤分支中真实付款/治疗的记录，不能称自然狩猎伤害。

已完成Leaving会先Commit，若在世界释放反馈之前退出/重启，新attachment的exits集合为空，HomeHospitalRuntime会调用BeginRecovery。既有hospital不进入Migrate，旧50个百分点会被新无%浮字误作50实际HP。旧Complete被runtime跳过，不会重播；旧Healing到期通过新的RecoverHealth覆盖实际增量，问题仅旧已完成反馈语义。

已向M退回最小建议并见其源码修复：per-visit HospitalRecoveryUnit缺省LegacyPercent，只有新实际完成同事务写ActualHealth；旧记录数值、HP、付款、deadline和receipt不重算。当前BeginRecovery按版本决定是否保留%。这是输出记录元数据，不是第二HP真值。观察器/50ms trace已同样按record区分单位。尚需 `hospital-compat` 脱离边界及真实旧Leaving加载浮字、新完成浮字验证，不能因源码修复而标passed。

## early03 真实伤害数字复核

M开发early03是失败候选：原始Console有一条idle动画异常，经同步HomeVillageChanged回到UpdateExplore而终止协程；不能拼成完整核心通过。原件 `20261210-120630-party-explore-early` 保留，Python traceback文本因执行中工具源更新而行文错位，必须以该run归档源核行号，后续工具源也执行期冻结。

独立只读核实143在poll第40行/frame204由922降819，对应已受理 `3a46becfc9a2489889571ad810536ac9:2`、event1/monster40001；冻结normalized161→143，576:100负差截断得到819。沿用existing `check_v3_effects` 核2个伤害目标与143 basic/skill、怪basic效果通过；FightModelConfig SHA与early03 manifest相同。不能再从“首怪弱”推成所有英雄无伤。

证据 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/early03-original143-injury-v3-audit-r01.json`，仅该M原件的独立数字复核，不签R实际运行、世界/医院或完整核心。r04重新枚举当前Registry后仍native7/typed3/双备份exact，canonical保护不变。

七组规则的全部运行缺口和61行执行批次见 [RULE-COVERAGE-R.md](RULE-COVERAGE-R.md)。后续 candidate02 的独立 P1 已完成六组规则871个子判定、自然主/非主用餐核心及经济/物理路线复核；这不等于61项全量签收。`preparation/candidate02-P1-hunting-effects-independent-audit-r01.json` 另复用既有独立 effect auditor，逐一复算140份声明脱离报告和11份实际世界冻结报告，264个伤害目标及相应治疗/状态检查全部通过；狩猎 DamageDivisor=1依据当前原方法实际调用，与候选源码SHA相同，不套副本wave1的除数3。该审计不证明完整调度/连击反击频率或画面，实际临床、复活、生命周期和完整三签仍待执行。
