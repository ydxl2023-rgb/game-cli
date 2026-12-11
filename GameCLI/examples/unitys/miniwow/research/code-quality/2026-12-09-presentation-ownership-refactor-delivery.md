# Miniwow 表现所有权与村庄规则重构开发报告

日期：2026-12-09。开发基线：`304e87f3`。本报告由实现 agent 编写，独立审查由主 agent 执行；不是独立验收结论。五类作为一批实施，原方案保留在同目录。未提交 Git、推送、发布或更改配置包/数据库。

## 最终职责

|原目标|最终保留职责|本批移出的职责|
|---|---|---|
|BattlePassageView|集结、战斗、结果阶段衔接，虹膜/加载转场，显式绑定与关闭|BattleGatheringView 拥有集结表现、世界行走和出发；BattleFightHud 拥有战场成员/Boss/三路 HUD；BattleOutcomeView 拥有已接受结果、奖励卡和统计|
|BattleLaneView|报告游标、演员/血条、Spine 完成、房间 DOTween、倍速和结束通知|BattleLaneEffects 拥有粒子、source/legacy 弹道、连击图标与清理|
|HomeScene|场景绑定、导航、ActorShape、世界挂点、投影、组合清理|HomeSceneInput 拥有采样和指针状态；复用 HomeSceneCamera 处理跟随/设施/集结镜头；领域恢复位置由 Village 明确查询|
|HomeSystem|唯一订阅、场景/Runtime/UI/会话编排|普通 HomeResidentGuide 持有当前任务导航握手；不注册额外 System 或事件模块|
|HomeVillageEntity|唯一存档状态、Snapshot/Commit、原子交易、收据、战斗结算|购物资格/候选应用归 ShopEntity；招募结果确认归 RecruitEntity.Rewards；增加明确恢复位置查询|

新增六个具体运行时类；没有增加通用框架、恢复阶段枚举/游标、额外 ready/generation 或 createdFrame。保留现有序列化 DTO。Home 恢复位置选择保持原六步顺序及即时采样失败处理。HomeScene.Release 在组件缺失和部分初始化情况下安全；正常输入资格仍由真实组件查询，不镜像 bool。原指针探针改读 Input。

Lane 清理已证实的逐帧 `Where/ToArray`，在换波时明确移除销毁模型；效果时间和倍速仍使用原时钟。Home 同次资源刷新复用已有派生实体，资格查询不再为布尔判断复制整档。Purchase 失败前置检查、单次快照与单次 Commit 保留。未测 GC.Alloc/CPU 数值，不据静态删除声称零分配或量化加速。

## 源码研究与实际机制

已读取根、Miniwow、client AGENTS，共享 development-rules，Oathx 索引及 Battle/Home/Actor/Entity/Widget/WidgetExtension/Core 适用章节，development README/SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE，产品 runtime-conventions/group-battle；已核实际参考方法及目标 LocalPackages API。`source-drift.json` 返回 stale（559 项），未刷新基线。方案中的源码清单不是本报告的通过证据。

|实际参考机制|本批采用与产品差异|
|---|---|
|development RuntimeSystem 的装卸/帧末通知，HomeSystem 页面编排|HomeSystem 继续统一生命周期；帧末不当作 Miniwow 场景 Ready，保留原 HomeRuntime 就绪契约|
|目标 UIWidget.Ref/Bind/Unref/Send 与 UISystem loadingMap、OpenWidget/CloseWidget 实际重载|三个表现子组件不各加载窗口/缓存 VM；换阵请求由 UIFight.Send；不增加取消世代或页面就绪镜像|
|XEntityManager.Update/QueryEntity 与 HomeEntity.InitializeActors/ClearActors|Actor 逻辑仍由原实体推进；普通导航协作对象不另注册系统|
|原作 GroupBattleController 动作完成推进、路结果与离场完成分离|继续消费本地冻结报告，保留 outcomeReady 早于 finished；粒子完成不触发伤害/游标|
|原作 NormalBullet/FireBullets 的起终点、FireTime、easing、释放|BattleLaneEffects 原样接管 source 与 legacy 两路径；不重算目标、伤害或报告身份|
|原村庄 Snapshot/Commit 与 Recruit 确认头顺序|Shop/Recruit 计算回归领域，聚合提交/账本仍统一；未拆交易为独立持久化|

## 原生资产与制作链

通过固定 `MiniwowPresentationOwnershipMigration` 执行 dry-run/apply/verify。manifest 保存四资产 155 条原始映射，12 条为真实无消费的序列化历史绑定，其余143条保留；另一个无消费字段未序列化。旧父字段最终删除，没有兼容僵尸字段。既有目标非默认冲突及 composition 非空冲突明确失败，目标 Home dirty 时拒绝，不关闭未保存场景。

最终 `native-final-idempotent-apply.json` 的 changedAssets 为0；`native-source-rebuild.json` 实际通过 map_0=11、map_11=11、UIFight=111、Home=10 条比较，productionVerification 成功，temporaryAssetsRemoved=true。来源链不是复制最终字段：复制原生结构后重建 Effects 和整个 Fight overlay，执行固定/池/英雄/随机地图及集结/成员/Boss/路线真实制作入口；Home 使用原世界/导航结构，再执行当前 Town/Player/Hospital/Camera 绑定。没有重建任务外世界美术。

所有现行制作/修复/探针与外部 observer 已同步真实 owner；Editor 的固定 authoring adapter 支持共享资源多 owner 写入，运行时不探测旧字段。历史 source JSON 中已迁移的 BattleEntry 路径在读取时按固定已知映射适配，没有改历史源输入。结构模板字节不变，原资产 meta 和双项目 ID 不变。新增的六个表现/输入组件使用 Unity 原生生成 script meta。

最终原生 ForceReserialize 删除 UIFight 中18个无用 stripped 引用代理。逐项证据 `native-stripped-proxy-cleanup.json`：每个仅被 retired gatherRoles/bossFills/resultRoles/resultProfessionCells 引用，当前引用0，其对应嵌套 UIBattlePassage 源组件仍存在；没有删除真实对象或 GameObject。独立审查另有全 Assets 引用扫描及源对象证明。初次身份检查失败原始报告保留，不概括为所有旧 fileID 均保留。

## 实际开发验证

原始输出位于仓库根 `.ai-debug/five-class-implementation-20261209/`；这些是本次执行输出，不引用旧运行报告充当新证据。独立主审证据另在 Miniwow `.ai-debug/five-class-refactor-review-20261209/`。

|检查|实际结果/证据|
|---|---|
|原生编译与 Console|`compile-final.json` 完成；`console-final.json` 总数0；此前预期故障输出另存 fault-probe-console-before-clear.json|
|全项目代码/Battle/Home/架构|冻结复查 `project-frozen.json`、`Battle-frozen.json`、`Home-frozen.json`、`architecture-frozen.json`；全项目226手写来源，架构277来源；policy oathx-code/13，SHA256 0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b|
|新增 Editor 规则|`editor-code-frozen.json`、`editor-rule-classification.json`；有效文档/顺序/空行/列宽已修。4个 OX027 是本次固定原生编辑资产路径、1个 OX015 是迁移清单路径定位，人工判 N/A；未改检测器或拆字符串绕过|
|Home 原生输入|home-ready、home-transition、input-VerifyPointerCapture、input-VerifyCancellation、input-VerifyRules、shop-runtime-rules 输出；真实输入/取消与领域规则通过|
|旧档/报告|serialization-detailed、legacy-native、old-player-semantic-diff；旧原始整档精确相等为 false，唯一语义差异是新增缺省 inn:null，没有丢字段。当前整档/ReportCapture roundtrip true；真实 ruleVersion2、缺 inn/level/wallet 迁移与收据覆盖；缺钱包/等级按原 ctor 合法提交|
|真实旧路径流程|自然首关集结→传送→战斗→结果、实际切速和关闭；departure-trace、speed-switch、battle-progress、result-close/retired|
|冻结多人报告1×/2×|原存档101003 format5/rule3六人报告；replay-1/2-trace、final、close、retired；3621/1740帧，source弹道最大2、粒子最大11，各路完整cursor边界/最终六人生命相同；same-report-comparison.json 全true。独立主审逐动作核对冻结报告亦通过|
|录像|multi-gather-battle-result-final.mp4：原帧保留，因采集方向切换仅5.5s以后vflip，Home/集结段方向不变；没有据采集方向修改产品UI|
|存档保护|隔离前保留三键原始 checkpoint；player-restored.json 恢复成功，未拿真实玩家档开展回放|
|当前账本/冻结所有权探针|DataChecks 同时清除 singular/plural 奖励以真正构造缺失奖励；`ledger-probe-datachecks.json` 原生通过原子拒绝、runtime/save脱离来源、notice篡改拒绝、移除实时配置后播放/结算、迟到attempt拒绝、旧报告导入。`compile-ledger-probe.json`、`console-ledger-probe.json`、`ledger-probe-restored-verified.json` 保留编译/无错误/三键恢复；最后Editor停止|

## 已保留失败与边界

最初六次 source rebuild 因旧来源路径/旧 overlay 制作顺序失败，原输出以 native-source-rebuild-attempt* 保留，问题修复后由最终完整重建通过收口。奖励审计初次把2个可见槽与4项美术库混淆，已同步当前审计；开发 source-rewards-audit 的后一次 false 是在 Close 之后调用，不能作奖励通过证据。主审独立 live 结果页复查成功（其 native/live-rewards.json）。旧 DataChecks 最初只清 singular firstClearReward，未能真正构造缺奖励；同步 plural 后已原生通过，原失败仍保留。

开发 result-2400.png 实际为物理窗口461×765裁剪，不能证明完整2400布局；主审将使用真实backbuffer独立检查。开发没有覆盖所有计划矩阵组合或做完整自然章节重跑；已有冻结多人回放覆盖 source，旧首关覆盖 legacy。独立验收补充项及最终结论由主审报告负责。Editor 已明确交接主审，之后开发报告/哈希采集不操作 Editor。
