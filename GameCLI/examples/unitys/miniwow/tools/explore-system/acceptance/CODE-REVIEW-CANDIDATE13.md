# Candidate13 独立代码、原作与职责审阅

结论：candidate13 在本报告与保留的08/09/10/11报告合并覆盖的 C01、C03、C04、C05静态范围通过。C12退回的规范、布局与历史战报登记问题在当前源码/native静态范围已闭；未发现尚未关闭的确定代码规范或职责缺陷。功能、原过程UI、实际生命周期、C02程序集身份和最终用户档恢复不由本报告签署。

审阅者：`code_review`，2026-12-10。独立于产品实现与Unity操作者；本人未修改产品、Excel、用户档、数据库或公共执行源，未操作Unity。缺陷均退开发，本次只新增审阅报告与Library原证据；开发者M结果不代独立运行或视觉签字。旧失败12草案、三份准备草案及08至11正式报告均保留。

## 精确候选与实际范围

- `client/Library/GameCLI/ExploreSystem/candidate13/manifest.json`：8093项，SHA256 `1d8ad3b54733877ae42f8e39fa76d9997c43de076ea48a0f97d96b3d3ef16121`。本人独立UTF-8读取并逐文件核SHA：零漂移。按logicalSource归一后，与`projection-compat-repair13-development01/early-freeze/manifest.json`逻辑差分为零。34条不可变政策快照与实际原政策源SHA也均相同。
- 相对12恰8项变化：UIExploreLevel.prefab；MiniwowExploreLevelSetup.cs；HomeVillageEntity.cs；BattleSystem.cs；新纳入的实际已读原DungeonProxy.cs；CONTRACTS、MECHANISMS、freeze_candidate.py。无Excel/规则格式/材质/共享shader增量。文档明确历史已结算不能因展示ready新增assembly、Rect必须保原坐标及placeholder原因仍属推断。
- 本次同时覆盖尚未正式签字的C11→C12 UI修复：MapName末尾绑定与原全区完成投影、区域动态PanelTitle、Upgrade/Max可见与MaxClick、产品灰度材质、Preview Screen背景Capture(null)、Graveyard正式静态caption及实际Metadata Inspector作者。两个正式源Excel和导出已独立按旧记录/顺序比对。
- 合并实际手写源索引为93个文件，其中15个Editor。C11的91文件索引本轮补列实际已读的VMExploreLevel和MiniwowBattleMapCellSetup，不能把旧索引未列的文件冒称旧签已经覆盖。新增文件按实际全文，原文件按原始基准精确变更与涉及方法/调用方复核；不是93文件均逐行重读，也不是全仓库全源审计。原总基准仍为`40fee36d6a7340090c87e73131bb65eb3369f5b2`，六项初始dirty规划边界沿08，不用后来HEAD缩减范围。
- C11及以前唯一HP/装备max/旧单位、医院Leaving与已付deadline、Freeze v3/单次Commit、Graveyard、attached门、强型UIRequest、D05根/D06刷新及固定格恢复、D07云材质时钟、D08新旅程seed等未受本轮改动的结论，按精确源SHA复用旧证据；不称本轮重跑原309配置审计。

独立原证据位于`client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`：`audit-candidate13.json`、`scope-candidate13.json`、`candidate12-to13-difference.json`、`candidate13-native-independent.json`、`actual-reference-reads-candidate13-addendum.json`及原始检查JSON复制件。本次三个源码及原方法/本机重载SHA另见`acceptance/preparation/candidate13-repair-static-before-native-r01.json`；C12配置与9手写源审阅见`ui-repair-static-review-r01.json`和`candidate12-source-read-index.json`。所有索引只记录实际阅读，不能代替阅读本身。

## C01：自动原件与人工规范

|核查|独立结果与边界|
|---|---|
|code.json|passed；273 sources/44718行/5289成员均文档化；逐sourceSHA零差。10条reviewRequired与11完全相同，其涉及源码SHA也全部相同，沿08逐条人工判定，不能称零提示。|
|architecture.json|passed；327 sources、13系统，逐sourceSHA零差；不能覆盖任意反射/真实运行时派发。|
|Editor人工复核|本次新增/改动作者、private helper、真实Inspector窗口、材质及原生绑定已实际阅读；成员分组、XML、命名、返回职责与新增列宽通过。Editor自动仅命名覆盖，不把273 runtime扫描称全Editor规则覆盖。|
|compile-current-repairs|原件completed、waited=true、isCompiling=false，UTC11:33:13.7593090。原CLI无sourceSHA，不能由此独立签C02/实际程序集加载。|
|console-after-native|原件error0，UTC11:36:01.4972046；仅该时刻记录，不等于本审阅者运行或动态全分支通过。|

已修UI-C04的新throw123列；旧Page XML现第617行122列及HomeVillageEntity第416行121列为既有继承边界，不借本次扩改。原10条人工提示的分支与空值语义未因本轮源码改动改变，无需用新增guard消除提示。

## C03/C04：UI投影与职责

实读原UIExploreUpgradeLevelView.OnShow/Refresh及FGUI IsMax/MaxBtn状态：PanelTitle读正式区域NameTextID，NextLevel结果决定UpgradeVisible/MaxVisible，MaxClick只沿原反馈显示已满级，不发升级请求。批次不支持升级仍是正常按钮拒绝，不误设满级。VM仅末尾追加绑定，无平行业务状态；正式Metadata保留原字段次序与对象引用。

UI-C01已闭：原选vendor材质虽名称含Grayscale，实际shader不具灰度分支；当前产品专有ExploreLevelGrayscale.mat使用实际Spine/SkeletonGraphic Grayscale、GrayPhase1、StraightAlpha和CanvasGroup关键字，Max Backing实际引用产品material GUID，vendor不改。

UI-C02已闭：实读原UIExploreMapView.CreateFixedBossCom，MapName保留全区已通关投影，读取正式area.BossIDs.All(passedStages.Contains)和既有TEXT_EXPLORE_AREA_CLEARED。必须纠正审阅者早期触发描述：一区原/目标均12关101001..101012，现有4关子集通过不满足全区完成，不能以4关当触发证据。

UI-C03已闭：新增Inspector/helper/window/LevelButton/material统一位于全部public/internal方法之后；按作者职责分组，不靠自动命名报告冒签Editor顺序。

实读原UIExploreRewardPreviewView、UIExploreMapView预览入口、UIManager.ShowViewAwait与UIView层语义：地图是Screen、预览是Popup。Preview保留previous作为真实归属检查，Capture(null)避免借用Screen地图Canvas；共享GrowthPopupBackdrop捕获/Release不另建。未把截图surface当业务真值或新增借用协议。

实读原UIGraveyardUpgradeView，hpLabel实际展示ReviveEffect.CdSec；正式caption“复活耗时（秒）”澄清数值单位，不改HP或复活规则。独立只读ZIP XML核CommonText/Language各新增一行，全部旧值及旧顺序一致；正式两个导出各只新增一条，旧记录完全一致。

实读目标WidgetMetadataInspector.OnInspectorGUI/DrawMetadataFields/DrawPropertyFields/相关DrawPropertyField与SyncPropertyFields：真实Inspector会按反射字段顺序校验并可能重建Metadata，因此末尾追加与实际GUI验证有必要。已读Root的三目标实际Repaint/绑定身份相同原件，不能冒称本人操作GUI。本次native后的UIExploreLevel正式验证15字段/30目标、零缺失，classGUID正确；旧UIBattleEntry验证37/74及其Inspector证据按未变源保留。

## UI-C05：五旧Rect零缩放修复

R新视觉退回普通升级按钮/成本组不可见后，本人独立对照C12与source-before五个原Rect的fileID，确认SetParent(upgrade,true)重挂使原四个one、CostItem(.7,.7,1)全部归零；原anchors/pivot/size/anchoredPosition未变。不是只读开发者结论。

当前ReparentUpgradeControl保存并恢复以上Rect字段，SetParent(false)，CostItem从实际原UpgradeCostItem.scale读取xy/z1，其余恢复one；窄修和全作者均复用。helper不会在再次修理时保留已损坏scale0，且明确处理新Full组与旧SourceCanvas的pivot差异，无新布局组件或运行状态。

独立重新解析正式保存前后prefab的270个YAML文档：全部文档ID相同；恰五文档变化；剔除m_LocalScale行后五文档均逐字相同；其余文档完全相同；meta完整字节相同。四scale=(1,1,1)，CostItem=(.7,.7,1)。这核闭静态native问题，不等于实际画面及按钮过程通过；旧C12失败证据不删除。

## D14：历史旧战报与新鲜登记边界

实际读原DungeonProxy.EnterGroupBattle、RecordProgress、ReconnectGroupBattle、FinishGroupBattle及FinishGroupBattles完整分支：原按服务端提供的battleIdx/冻结战斗恢复，最终ack集中更新金币、HP、死亡、经验、税包和固定通关。原客户端没有本地收据算法；当前本地attempt/fightReceipts是既有必要产品差异，不能冒称复制原服实现。

实际读当前HomeVillageEntity.RecordAssembly/SettleFight与Dungeon分部RecordRandomAssembly/SettleRandomFight/CancelRandomAssembly完整分支；BattleSystem.OnAssemblyReady/OnFinished及调用方；FightRuntime.Prepare/OnLoadUpdate/OnGatheringReady/CaptureGatheredReport/ApplyAssembly/CaptureFinishedReport/PresentSettlement。

HasFightReceipt只读复用原固定结算的lastFight/fightReceipts事实，不新增集合/标记。RecordAssembly在fixed/random分派前拒绝已结算attempt，因此format3有结算证据但缺assembly时，不为历史展示补组队收据/任务，也不进入Random扣号角/税率冻结。System在当前Runtime/owner/真实ready检查之后遇历史直接返回，避免旧Random落入原登记失败CloseEntry。Entity执行业务防重，System只编排；未把结算事实放VM或资源层。

新鲜未结算仍走原真实ready：固定集合登记及任务；Random首次支付、冻结taxRate、同attempt updating。Prepare继续CapturePlayback不Gather/Resolve；完成仍核Runtime完成所有权后原SettleFight，重复结算只清显示副本奖励，不发新的Passed/Changed。未改HP、税率规则、战报格式或已存报告。相邻OnSwap会保存部署，本签不把正常Continue/Return兼容展示扩大成所有历史交互都只读。

R192528真实rule2/format3已结算报告在ready新增assembly的原件已读；本次修复针对该确切原因。旧四实际组合、新鲜Fixed/Random真实登记/结算、任务与税仍须R对最终候选独立运行，未由本报告签署。

## C05静态：灰度预编译、原机制与证据边界

实际读取本机2022.3.61f1 UnityEditor.xml的CompilePass(Material,int,bool)与IsPassCompiled(Material,int)重载；forceSync明确等待指定material/pass变体编译。目标现有灰度shader只有Normal pass0。作者仅对产品材质先设属性/keywords再CompilePass(material,0,true)，不改共享shader/vendor、Editor全局async设置或runtime UI状态。正式作者原件回报grayscalePassCompiled=true、真实shader名；这不是本人执行证据。

蓝色矩形归因在文档明确为与Editor异步placeholder相符的推断，不改写旧失败帧；单次Editor预编译不承诺跨Editor重启、所有mask/keyword变体均已覆盖，后续实际首次显示仍需录像。必要性来自这次具体缺口，不引入通用warmup框架。

源码研究漂移检查仍stale/559项/196变化，未刷新baseline；涉及具体原方法与目标实际重载已重新读。当前政策34条liveSHA相同。未受影响的既有原作/Framework证据按源SHA复用，不把源清单当全文阅读或把Root/M执行当本人签字。

最终三签中，本报告仅提供上述有范围的代码、原作与职责静态签字。真实功能、原过程UI、实际程序集与最终完整档恢复由各独立责任者另签；此时M193630等开发运行尚不构成本人或R通过。
