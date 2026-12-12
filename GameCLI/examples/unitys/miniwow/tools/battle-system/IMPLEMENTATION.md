# MW-068 完整战斗与集结基础

执行入口：主产品 `tools/development-tasks/NEXT-BATTLE-SYSTEM-PROMPT.md` 与 `NEXT-PARALLEL-FOUNDATION-PLAN.md`。共同基线 `0997cfe65296d008ec3d66201c5908da6b32d423`。本文件记录 B 实际实现，不能据开发自检视为独立验收。

当前完整验收仍未通过。首次实际101005功能链已保留，固定结果返回按钮不可见与随机结果空引用均已形成独立失败证据；fix05原生制作/几何已通过，动态复验待新冻结候选。7/12按用户明确允许的隔离原配置夹具验证，原自然入口前置单列未通过，不冒称自然通关。当前主工程仍由A的完整动态独立R持有，B全部主写暂停。

## 目标及工作包

1. 复用真实所有权、部署名单/村落容量、装备属性、集结动作和唯一聚合提交；补全主线参数和冻结输入边界。B主Agent负责 BattleEntryEntity/BattleDeploymentEntity/BattleSystem、FightRuntime 及播放/UI；共享 HomeVillage 的最小语义改动交 A 合并。
2. 全主线 PassedBattleId 闭包证明必要机制、资源与配置接口，`battle_closure` 维护 config 证据/脚本/精确请求及两套原结算 UI/原生作者。先交101005/101007/101012代表切片，再证明全部引用可通过同类配置支持；不冒称自然全章。用户后续明确批准 7/12 隔离夹具，实际自然前置保留未通过，见 SCOPE-DECISION-20261211.md。
3. `battle_rules` 负责 FightResolver/FightRuleSnapshot/FightReport 及纯规则类型。新配置解释器规则版本4；保留版本2/3与狩猎现规则，报告格式独立版本化。按已批准系数/说明执行伤害、治疗、护盾、Buff，场次流与确定累积概率沿既有机制。
4. B主Agent补有序状态播放、血盾/原Buff/死亡及清理，原资源由 A 正式制作；与规则接口稳定后并行实现。
5. `battle_acceptance` 为独立 R，仅核来源、准备/执行验收与退缺陷，不修产品。A冻结共存候选并明确移交Editor后实跑；媒体按独立批次另派无历史审查。

规则、配置闭包、播放可并行；schema先协商。A是主工程唯一合并者和Unity调度者；离线不导表、不打开Unity、不写生成C#/YAML/meta、不改身份。主仓库 B 仅维护 STATUS-B。未授权提交/推送/发布。

## 主Agent实际机制核对

原文件位于主产品 `research/code-study/managed/decompiled/HotUpdate`，目标文件位于 B `client/Assets/Scripts`。

|原方法/配置与调用|目标机制及沿用|必要产品差异/提交/用例|
|---|---|---|
|GroupBattleController.PreLoad/CreateHero/CreateMonster；GroupBattleGameMode.OnInitialize/OnDispose|FightRuntime.OpenRooms 与 BattleLaneView.Open/StartWave，按战报实例/模型创建房间并由Runtime回收；不从英雄UI猜归属|服务端报告替换为已批准本地冻结报告；101004兼容与新原配置实际入口/多队/波次|
|GroupBattleController.ToNextAction/ToNextRound/ToNextFight，胜败、庆祝、转房、最终FinishGroupBattle|BattleLaneView.AdvanceAction/CompleteEncounter 及 FightRuntime.OnReadyUpdate，动作完成后推进，全部路播完才通知结算|无原服算法，维持v3顺序/100回合和掉落；倍速只改表现；失败/超限/中途退出|
|BattleCharacterEntity.Attack/HitTarget/BeHit/BeAffected：有序effect在HitTimes+DamageTimes，盾伤害计入飘字，Buff Add/Remove/Trigger独立消费|BattleLaneView有序消费FightEffect/FightTarget；新增报告字段可空，旧报告无新字段仍走旧语义|新格式6冻结盾/Buff而非按当前配置重算；多目标/同hit追加治疗/盾破裂/状态到期|
|UIBattleCharacterAttr.AttachCharacter/OnAttrChange：max=max(HPMax,HP+Shield)，HP与合计两填充0.1秒线性UI tween，盾图标随Shield>0|扩现BattleHealthIndicator.ChangeAttributes；复用现DOTween.To/SetUpdate(Manual)/Goto和页面池Detach释放；原序列化shield/shieldIcon已有|单位转换沿v3，UI不结算；盾溢出最大HP/盾破裂/中断tween/回收重用|
|BattleCharacterEntity.AddBuff/RemoveBuff/TriggerBuff/ClearBuffs、BattleBuff.LoadParticle/OnDestroy、SpriteBuff.Trigger、FreezeBuff.Attach/OnDisable|沿现BattleLaneEffects作用域新增逐实例Buff表现，以冻结play/show输入驱动，死亡/转房/退出清理|客户端表现不证明原服务端触发算法；数值由解释器及原表触发/叠层/到期字段输出；本地差异逐项记录在rules证据|
|CharacterTeam.Enter/Leave/SortCharacter/Move|继续现BattleLaneView.Arrange、Root、原列/间距/挂点及角色死亡表现，名单和属性留Entity/Report|保留已有原列与本地槽位映射；不另建Actor状态真值|
|DungeonProxy.EnterGroupBattle/RecordProgress/FinishGroupBattle/FinishGroupBattles：收集所有路结果、服务端ACK后改英雄/通关并显示结算|BattleSystem.OnFinished核当前Runtime完成通知→CaptureFinishedReport→HomeVillage.SettleFight一次Snapshot/Commit→任务观察和UI；各场收据防重|固定/随机副本延续非持久HP，不照搬原服死亡/经验/未知掉落；狩猎才持久实际HP。A/B/A、失败不奖、首胜/重复/重启分别验|
|原部署每次点击即时提交；集结真实世界路线/等待/返回|复用 BattleDeploymentEntity / BattleGatheringView / Home集结仲裁；村落DeployHero只读现当前等级；取消不制造额外奖励|不新建英雄/装备养成，收据和单一HP不复制；容量/忙碌/恢复/死亡/取消返回及旧档|

## 参考框架与漂移

已读 development README/CONFIGURATION/SYSTEMS/FRAMEWORK/AUTHOR-STYLE，以及 Battle/Widget/WidgetExtension/Actor/Entity相关规范。运行 index_sources.py 得 stale（559文件，196变化）；不刷新全局基线。文档中的配置载入、UISystem loadingMap取消、Runtime异步释放及实体聚合归属继续适用；按本轮实际目标重载核对，不把全索引视为全源码审阅。

各开发者独立来源证据分别在 `rules/`、`config/`；独立R在 `acceptance/`复核。本文件尚未代表编译、运行或独立三签通过。


## 4.1 结算与根聚合接入

原`Zombie/DungeonProxy.FinishGroupBattles`按fixBoss分流；`Dungeon/UIGroupBattleOverviewView.OnShow/SetTeam/Again/CloseView`与`UIRandomGroupBattleOverviewView.OnShow/SetTeamItem/OnHide/CloseView`均实际复读。原Again先await Quit再开ExploreMap/BossList；目标BattleSystem经FightRuntime原返回过渡，DestroyRuntime后等IsStopped，再沿同一OnOpen/OnStage，实际openingRequest在sessionclose时取消。不是自动下一战。

BattleSettlementEntity在Gather冻结原FightSettlement/FailureTip、唯一当前区域/解锁真值及任务收据条件；BattleDeploymentEntity同attempt交换保留该上下文。原GuideManager.StartGuide实际读TbGuideTask8000006(Strong/Conversation3046/NeedSave/Group8000)，并非同ID TbGuide的Create；消费已有ContextGuideRequested/TaskGuide契约。

HomeVillage共享最小差异：新增nullable fixedFailureSeen；新档false，有旧实际固定败报可证则迁true，其余旧史null不伪称首败；实际失败与战报/收据同Commit。随机在既有TaxEntity.AccrueBattleIncome后读取该attempt真实gross/net/tax分队收据冻结teamResults，未知逐队掉落仍为空，不使用怪物配置gold假充已发货币。固定/随机不持久副本HP，狩猎单独沿既有实际HP契约。以上交A语义合并，禁止覆盖其建筑聚合修改。

配置开发与根诊断均保留正式源表/生成约束。正式导出首批通过，既有UnityCLI写入不刷新worksheet dimension导致openpyxl只读默认截断；verify_formal_export.py reset_dimensions扫描实际源XML，并逐全源字段/1222提案行核对。该修正不刷新源基线，也不绕过差异。


## 原投射物机制补齐与版本隔离

根完整读取`BattleCharacterEntity.Attack/FireBullets`、`NormalBullet.OnAwake/Fire/OnDestroy`、`CurveBullet.Fire/OnMove/LoadParticle`、`ScatteredBullet.SetData/Fire/OnMove/LoadParticle`及`ParticleObject.Speed/Initialize/Play/Stop`。与独立R/配置复核一致：190主线Play全部单动画/0或1 cast、无HideModel/ParticlePoint新机制；必要子弹含Normal45、Curve6、Scatter2，Team7及原8000004/5多FireTime。未铺160项是内容资源，不能将其中Curve/Scatter/Team当作已支持。

`FightProjectile`独立表60行21列保留原类型、FireTimes顺序、HitPosition/Point、Offset、MoveTime/Normal TotalTime、H/V范围、Rotate/Reverse/Interval。只对新泛用场次冻结到nullable action.projectile；不扩原FightPlay生成类型，旧v2/v3 action JSON无新增默认字段。实际selectors单独冻结，primary directHit标记随有序效果复制，嵌套Buff通知不冒充原直接命中粒子。

Lane按原Character逐目标或Team分组；Normal/Curve用原平均端点，Scatter每组每目标独立原二次贝塞尔，按原视觉Unity.Random.Range采控制点，不读取或改变数值System.Random/attempt流。Curve/Scatter Linear，Normal InSine；MoveTime0+TotalTime>0在末端持续；bullet独立延时与生命周期不被父action结束提前销毁，Close统一清理。旧nullable缺省走原播放，数值规则与奖励不在视觉层计算。

ParticleObject实际Speed只改Particle simulationSpeed/rootAnimator/Spine speed，不改Trail.time；目标保原Trail.time，播放时Clear、同owner销毁。此前“Trail.time应除speed”的推断已撤销，不当作原机制。目标手动Particle时钟仍只转换速度一次；补rootAnimator.speed、收集原inactive chufa子粒子但未激活不提前模拟。两个散射原独立TrailRenderer由独立原生作者精确恢复。

新随机201001/2选Version4及原map11 RoomPath；现已付assembly/旧report保原冻结版本，不按当前表重算；号角、实例/品质/次数、胜队真实killed-gold/税金与副本非持久HP契约不变。原狩猎保持v3/单一实际HP，实际消费者ExploreEventDetailView读ExploreHuntingSave，未调用BattleLaneView。纠正早期差集结论：30044 确在当前14关的24个Play引用中；独立实际101005出现2次、201001失败批出现3次，声明专项另补几何/生命周期边界，不能将“已安装”或动作计数单独当作媒体通过。

开发证据：`config/projectile-source-developer-check.json`68检查/1260原字段相等；`projectile-geometry-checks/evidence.json`实际已安装Unity程序集24/24（无stubs，不覆盖Mono/粒子/时序）；根494源码/151实际程序集+WidgetGenerator编译0，9份源码code13零issues，87规则含旧12逐JSON相等。独立交接`handoff/projectile-code-01.json` SHA36d9a5fca04b737a6c5c80811aea7df97adf8ecf99f5feda87cf24d84e39aa00；R复核及A原生/实跑未完成。

## 当前离线修复与独立边界

- 原Buff非循环粒子移除后继续自然生命周期、循环粒子逻辑移除时销毁的修正见 `PRESENTATION-LIFECYCLE.md`。原DOTween外部DLL未恢复，正延迟回调不能凭目标DLL猜原实现；02已撤回，从未进主，当前主为01+format03。新眩晕修正只按原BuffPlay.Type=Freeze暂停动画，数值禁行动仍含原Dizzy/Frozen；独立源码已复核，Native尚待验证。
- 当前声明夹具开发数据是 `fixtures/NATIVE-MECHANISM-INPUTS.json`（12例）和 `fixtures/NATIVE-SETTLEMENT-INPUTS.json`（15例）。原方法/目标方法body hash、原表与正式导出字段、真经济结果与声明UI输入分别记录。开发数据不是独立断言或运行通过，R必须独立复核并执行。
- `handoff/sprite-pending-02/manifest.json` 是首次部署页白块P2的必要框架修复，只动现SyncSprite及UIResourceManager.Shutdown的该同步器清理。沿现UILoader/合并与缓存、Metadata/UnSync，等待时清旧Sprite并隐藏，当前请求真实成功才启用。第一版被独立源码审查退回缓存页面关闭后的Shutdown残留，保留failed原件，不能安装。第二版独立源码关闭该缺口；9个包源/101实际引用编译及25个受控断言通过，Native冷开、复用和7个射线目标仍未验。完整机制/共享消费者审查见该包README和consumer-audit。
- 原Item70047两个Common路径资源闭包请求与精确导入队列在 `config/item70047-icon-route/`；现固定Reward图有效，当前14条规则均不发70047。新增入口只处理精确两图，不重制8页、不送物品、不改表，正式导入仍由A执行。
- 结算验证器07只强化正对照和精确拒绝身份；原生05的实际8页/12非空几何结果仍有效，07自身Native待验。Native shader03保原UV断言，GPU时间微修分别恢复CPU/GPU真原值；二者源码已独立核，真实GPU与像素比较未通过前不签专项。


## Optional nonzero revival playback delta (queued after current legal-chain lease)

Independent source finding REVIVE-PLAYBACK-001 (`acceptance/runtime-source-review/revive-playback/SOURCE-REVIEW.md`, 04992362…) identified a necessary frozen-input/consumer gap, beyond missing content. Current seven owned models all have original RebirthPlayId 0, so this does not block their two legal chains. Original hero 151 is the only nonzero association (2005103); no ownership, skill, numeric advantage or model 151 was installed.

Frozen delivery pieces: configuration/DTO bde4e52a…; runtime three-source manifest 612c67bc…; four-room existing-original-particle mapping 76206084…. The event records the revived instance and detached original play at the existing local Rebirth decision. Playback follows the original simple .3-second idle/cast/hit and .5-second additional tail through the existing DOTween/particle ownership, with outer effect selection preserved and speed/close cleanup. The original server Revive-action generation is not recovered; the explicit local ordered-effect embedding is documented. Null/zero and older reports receive no inferred new choreography.

Latest actual 497-source/151-reference offline build passed, runtime three-file CodeVerify has zero issues. Configuration/DTO reflection checks passed 11 assertions; separately declared private-state Rebirth checks passed 19, covering owner identity, detached copying, bounded original heal, consumption, zero serialization and unchanged RNG. These are not full resolver golden or native/media signatures. New formal source export, native mapping, nonzero timing/close/speed/owner tests and old-report regression remain required after A integrates.

## Shader sampler measurement boundary

Native r08's draw has the expected center color, but the original 16 inspected resource slots contain no target SRV. A leftover sampler filter 85 / MaxAniso 9 cannot establish the target's effective policy. The identity gate correctly failed, and 14/56 program pixel comparison remains held. Independent addendum b5d5f64f… preserves the raw failure; diagnostics02 is being prepared to inspect 128 PS SRVs separately from 16 samplers, device/context/shader identity and bounded failure evidence. It will not disable ForceEnable, alter shader/mip/time policy or silently pair a resource with an unrelated sampler.

Revival source review found an additional original parenting requirement in `BattleCharacterEntity.PlayParticle`: the particle remains attached to the revived character root. Runtime01 remains immutable and requires additive runtime02 (`handoff/revive-playback-02/manifest.json`, 4a606386…). The two-file microdelta passes the actual ModelRoot and reparents the already-owned particle with world TRS preserved; normal cast paths remain unchanged. The final 497-source/151-reference offline build and two-file CodeVerify passed. Original 01 complete-source conclusions are held pending the independent 02 addendum; native following/movement and cleanup are still unverified.

Cumulative revival runtime01+02 source review is now independently passed: `acceptance/runtime-source-review/revive02-source-review/SOURCE-REVIEW.md` SHA acaab3be7ef6bfacaec0885913d0681fa44c8d0f2c1d6c1010b411ace3f2506f. The prior 01 complete-source statement remains explicitly withdrawn by its HOLD sidecar; it is not a separate accepted candidate. Required native evidence includes a still-live tail particle following its actual owner after movement, in addition to initial mounting, speed, ordered HP and close cleanup. The package remains queued after the repaired-ui-cold-r02 exclusive lease; no Main write or Unity operation was performed by B development.
