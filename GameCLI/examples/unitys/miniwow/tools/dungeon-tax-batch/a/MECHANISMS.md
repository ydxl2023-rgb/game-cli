# A 实施依据与沿用机制

2026-12-06；本记录是开发依据/人工review，非独立验收。正式Unity操作全部由M执行。A未触碰用户Play、native namespace、测试输入或正式资产；只交隔离最小patch。

## 读源与漂移

已读适用AGENTS、miniwow-project/group-battle、development-rules、AUTHOR-STYLE、SYSTEMS/FRAMEWORK/CONFIGURATION、battle development、widget。实际方法哈希见reviewed-source-hashes.json。development-drift.json返回stale：559文件、196变化；没有刷新源基线。历史文档不是随机规则批准依据；此批用户明确批准的五项仅在本计划范围替代旧C未批准/54000秒到期结论。

|实际原方法及输入/状态/提交|当前目标机制|沿用与必要产品差异|
|---|---|---|
|LevelProxy.RequestAdventureInit(456)、OnAdventureRandomEventCreateNotice(577)/RemoveNotice(589)按事件id字典；UIExploreMapView.CreateRandomBossCom(842)按defId查配置，status2手领，否则携eventId开BossEntrance|ExploreSave.randomEvents及ExploreEntity partial；Advance/AdvanceDispatches真正Executing完成时在同HomeVillage候选发现；UIBattleEntry显示单未处理实例|沿原实例/定义分离与状态点击；本地批准60432手领后下一真实事件发现，未处理不重复，无自动到期。def1/area1→201001原表；不添加发现率/搜索或借旧timer生成|
|UIBossEntranceView.OnInitialize/OnShow传area/battle/event/rate；HeroProxy.GroupMatchRequest(443)请求成功设置groupMap与actioncharges，DissolveGroup(477)回包清组|BattleEntryEntity.SelectRandom/Gather→原FightRuntime.Assemble→原BattleAssemblyReady→HomeVillage.RecordAssembly|原入口与原部署、集结成功提交保留；号角83008×1由M单次经济事务扣，预览/加载未成功不扣；成功后取消/失败不退为本轮离线批准差异|
|201001原WaveRule Normal/Normal/Mixed/Elite/Elite，各3–5/3–5/3–5/2–4/2–4；group10013普通五种各100、group20013精英两种各100，BossMonster为空；服务器选波算法未取得|FightRuleSnapshot构造首次深复制全部配置/实际属性并抽各路编队；Capture及BattleDeploymentEntity.Swap沿原inputs/attemptId；FightResolver仍解算原v3|批准本地每波含两端MinMax、原权重，混合slot0精英其余普通。PRNG本地Guid派生System.Random，与招募/探索随机流分离，不冒称原服PRNG；换位/倍速不重抽；90001只用于入口图形|
|DungeonProxy.EnterGroupBattle(158)消费逐路战报；FinishGroupBattle(218)所有路完成后FinishGroupBattles(227)，只有ack.fixBoss&&ack.win写passedFixBoss，随机独立结果页/heroGold/heroReward.tax|同FightReport/Resolver/Runtime；OnFinished用当前runtime完成notice引用验真，SettleFight按mode分支；M从最后已接受assembly结算|mode/eventId/defId/taxRate和enemy.gold随报告冻结。随机不写固定passedStages/首奖。有效终局胜利路Gold分给全路参战者/最后接受槽位，失败路0，取消/中断不结算；原未知材料掉落不新增|
|UIBossEntranceView.OnHide取消cts/销毁预览；UIUtils.ShowSpine(486)持有graph目标，旧目标/已dispose不创建图形|当前UISystem.LoadAsyncWidget两重载用loadingMap请求object/reference身份；CloseWidget移除请求；UIResourceManager.LoadResource保证null终止结果；两UILoader重载已读|沿当前框架。无新加载器、业务取消代次或超时。当前FightRuntime.OnOpened还校验Runtime引用，旧A回调不关闭B；CloseEntry取得所属event/attempt并调用M取消事务|
|原MapCell三段track、BossEntrancePage.in；原组件158×248和720×1560，sprite原offset、padding与scale9|沿decode_ui.component、prepare_map_items.padding/scale9；复用MiniwowBattleMapCellSetup.BuildClip；原生PrefabUtility/AssetDatabase+SerializedObject保存|单未处理实例只需原native组件，父UIWidget仍Send类型意图。地图in→.5s idle、popup原按钮错开弹入。Common已有三精确padded资源复用GUID；未知Drop区域不承诺，倍率只1。popup模糊暂用原范围dim，90001目标缩放仍需M/R实际视觉核，不把脚本生成当动态通过|

## Gold/供给预检

普通30085..30089 Gold全5；精英30090/30091全15。90001 Gold2不进入战斗。每胜利路总Gold为115～205；21%税时2人每人净46～82、3人31～55；22%税时2人45～81、3人30～54，槽位余数可差1。税按个人gross向下取整；每人net+tax=gross。

原装备Price113，138初始钱包0，须60753真领→真实部署打随机才能装备。总原3号角加101003首奖1。第四章真实首胜用1号角后，沿既有已批准的绝对进度投影，第五章60437若已由历史真实总胜满足，不强制再打一场；到138时可能还留3号角。22%税的二人路下界每场净45，三场真实胜利合计至少135，可覆盖113；三人路下界每场净30，三场90仍不足。部署与是否已胜按实际报告，失败仍耗号角。不得挑seed/重置/注入钱包。当前5人两对路线可先关键链，不等第6人；125独路允许失败但至少两路真实胜。第6人只走现5哨合法抽取，不保证127。

## 人工review（当前整合版只读）

核对了M HomeVillageDungeon/ExploreRandomEvent、SettleFight/RecordAssembly分支、构造重启释放、A core/entry、FightRuntime/Deployment及目标loadingMap。

- 实例eventId与defId、battleId不混用；重复同event/attempt只更新accepted.assembly，不重扣。claimed后允许下次真实完成生成新实例，同def不同event可分别结算。
- 税率由RecordAssembly实际成功时修正并ApplyAssembly回运行时；换位再次同步同attempt税率，最终分余数按最后接受槽位。
- 终局从accepted.assembly.Capture读取，killed按目标health0实例HashSet并按enemy.instanceId分组，胜利路独立分配，不受总战败抹除；钱包/待交税/事件胜利状态/receipt同Commit。
- CancelRandomAssembly仅匹配Assembled及attempt，释放Available，保留费用收据；当前runtime引用挡旧A→新B；关闭后UI请求由框架取消，不添加代次。构造把Assembled→Available，不自动胜利/续播。
- 旧report缺mode时默认Fixed，format3/4播放迁移与format5冻结playback未动；fixed first-clear和assembly计数仍原路径。随机victories独立报告AssembleRandomBossTimes（原任务60330/60437参数均0），税领取由Home单独计数。
- 用户当前合法60330五人两对可首次实跑；若无探索行动力，要真实旅店恢复并等待Executing完成，不能造发现。

此静态范围暂未发现阻断新契约的确定缺陷。编译、source/map13节点/预览大小、真实射线/动画、自然账本、取消竞争及重启需M开发实跑与R独立证据；不以以上review替代。


## TaskMeta与60437历史进度（复核纠正）

详见TASK-SEMANTICS.md。原TaskProxy只是服务器TaskMeta的初始化/通知消费者，未取得type91的原服务端累计或激活后算法；不能声称客户端证实任一算法。此产品保留用户明确要求的“同Play新任务历史进度投影”：TaskEntity.Apply仍消费匹配条件的真实绝对值，本批随机总胜通过独立condition91观察接入，不增加激活基线、任务ID分支或强制新消费。因而第五章60437若已被第四章真实胜利满足，可以在新章派发后完成；不人为再扣第二个号角。固定集结、固定通关、随机胜利、税领取计数继续分离。该项是沿既有批准的本地投影适配，非声称原服务器对type91累计算法已复原。
