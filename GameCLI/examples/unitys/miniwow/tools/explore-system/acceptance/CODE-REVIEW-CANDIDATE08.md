# Candidate08 独立代码、职责及来源审阅

结论：本报告覆盖的 C01、C03、C04 和 C05 静态范围通过；未发现仍未关闭的确定代码规范或职责缺陷。功能、动态UI、真实编译程序集对应和最终用户档恢复由独立R报告签署，本报告不替代这些签字。

审阅者 `code_review`，未参与本轮实现，未修改产品、Excel或其他验收者报告，未操作Unity、用户档或数据库。仅在本验收报告与专属Library证据目录写入。日期2026-12-10。

## 候选与精确范围

- 产品：`examples/unitys/miniwow`，Unity `client`。
- 最终候选：`client/Library/GameCLI/ExploreSystem/candidate08/manifest.json`。
- manifest SHA256：`00f910778603d121bf339db98feffbcd4741906f68d320155370cdb8431fb237`；8074项，独立逐文件活hash核对零漂移。
- 原HEAD：`40fee36d6a7340090c87e73131bb65eb3369f5b2`。对其产品C#差分和未跟踪新增源，核对86个手写文件：42个既有文件的实际差异与相关调用方、44个新增文件全文。包含12个Editor文件；并读新圣所Shader。不是全仓库全源逐行审计。六项原已dirty规划/定义不冒称本轮实现。
- `scope.json`保留开始审阅06时的86文件SHA；`scope-candidate08.json`记录相同范围的最终SHA。旧文件审阅粒度是完整变更及所需方法，不宣称每个旧文件全文重读。
- 06→07按`logicalSource`归一后：6个产品文件、MECHANISMS及4份规范文本改变。policy快照目录重命名不冒作68份业务变更。07→08仅MECHANISMS的`OnCreate`更正为实际`Bind`，全部代码、配置、资源SHA一致。

原始证据均在 `client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`。关键索引：`audit-candidate08.json`、`scope-candidate08.json`、`actual-reference-reads.json`、`candidate06-to-07-logical.json`、`candidate07-to-08.json`、`unity-gameview-il.txt`、`unity-assembly-source.json`。这些清单说明身份与范围，不以生成清单代替人工阅读。

## C01：静态规则与人工规范

实际读取并保留最终code/architecture原字节，逐项sourceSHA与当前文件核对一致：

|检查|结果|覆盖及局限|
|---|---|---|
|code-candidate08|passed；273 sources；全部SHA一致|project-handwritten运行时规则；含10个review提示，不是零提示。Editor只有namingSources命名扫描，不能称Editor通过全部自动规则。|
|architecture-candidate08|passed；327 sources、13系统；全部SHA一致|源码符号分析；不覆盖任意反射、动态派发、所有接口间接依赖或Unity程序集行为。|
|人工Editor与新增源|passed|检查12个Editor文件本轮差异/新增全文及运行时变更的命名、英文XML、成员顺序、单声明、120列、事件、常量、原生作者边界。未将旧HEAD的无关长行归入本轮，也未据此扩大重构。|

06的两组确定问题已退开发：新增作者5处代码超过120列；动画验证直接重复动画名字符串。见保留的 `CODE-REVIEW-CANDIDATE06.md`。07/08的5处只拆行，动画验证复用现有 `ExploreEventAnimationNames` / `ExploreCloudAnimationNames`；集合和值不变，独立重新读取并扫描代码行确认关闭。

最终10个review逐项判定：

|位置/规则|人工判定|
|---|---|
|GamePlugin.ReadConfigFiles / OX020|接受。目录为空、Bundle失败回调缺资产有真实失败结果，返回false由启动边界消费，不吞成成功。|
|GamePlugin / OX017|已读UNITY_EDITOR分支：本地配置走AssetDatabase；非Editor Local明确拒绝；Bundle有独立路径。没有签Player构建或发布。|
|ActorEntity.Initialize / OX020|接受。外部初始化数据允许被拒绝，先校验再复制路线；未伪造有效actor。|
|BattleEntryEntity.SelectRandom / OX020|接受。无事件/非Available/错误定义返回Locked，结果有消费者。|
|BattleRandomMapCellView.Show / OX020|接受。无发现是正常空态；先隐藏并清eventId，再返回false。|
|BuildingEntity.GetUpgradeRequirement / OX020|接受。缺解锁输入意味着条件未满足，返回该条件；两个正式村庄调用现均传唯一unlockedAreas。|
|ExploreEntity.ReadRandomEventConsumer / OX020|接受。缺/错区实例返回Invalid；合法而未交付消费者返回Unsupported，不改抽奖权重。|
|HomeEntity.InitializeActors / OX020|接受。重复/缺初始化集合明确拒绝；先建候选并在失败释放。|
|HomeScene.Initialize / OX020|接受。原生必需绑定和actor缺失拒绝，后续绑定失败Release；并非通过查找兜底掩盖错误。|
|TaskEntity.Claim / OX020|接受。仅有实际奖励而无接收者时返回MissingRewardReceiver；已有无奖励任务可直接完成，未吞奖励失败。|

## C03：职责、唯一状态与原作风格

人工沿方法和调用方得出以下静态结论：

|范围|实际读取及判定|
|---|---|
|唯一HP/装备上限|HeroEntity的ReadHealth/ReadMaxHealth/MigrateHealth/RecoverHealth/Restore；BlacksmithEntity两个CaptureAttributes；HomeVillageEntity构造/Commit。healthPoints是唯一当前整数HP；装备上限复用同一真实属性快照，旧百分比仅缺项迁移，迁移ceil封顶，零不复活；每次Commit只裁超限，不补满。|
|医院旧档与反馈单位|HospitalEntity.Request/Arrive/Advance/CanVisit及HomeHospitalWorldView.BeginRecovery。已付服务冻结药效、截止、支付未在迁移中重建；旧Leaving缺省LegacyPercent保留原值与百分号，只有新实际完成同时写ActualHealth和治疗收据。|
|冻结v3及提交|FightRuleSnapshot新狩猎构造、FightResolver.ResolveHunting/CreateAlly/CreateEnemy/CompleteCombatant/TakeTurn；ExploreEntity.BeginMapMove/AdvanceDispatches；村庄Snapshot/Commit。冻身份、装备、模型、规则、原/缩放单位及完整结果；只由Entity在执行截止一次收据事务写HP/能量/材料。新普通战斗读实际HP，旧报告仍读冻结数据；没有把固定/随机结算改成持久扣HP。|
|地区/等级/发现|ExploreEntity.Area/Level/RandomEvent及村庄两个分部；Building的两个门槛调用；BattleSystem相关调用。current、unlock、view分别所有；193级按同区next，当前成本与下一行奖励；发现保eventId/defId/地区/等级，未交付消费者明确拒绝，无平行地区账本或探索经验。|
|灵魂圣所显式子依赖|GraveyardEntity/Save、村庄Graveyard分部、System、HomeGraveyardRuntime/WorldView/Ghost/Bubble和全部UI/VM。Hero仍拥有HP，Entity拥有队列/截止/费用/收据；普通与加速同一Complete事务，已到期先免费完成，重复/不足不扣款。System编排事件/时钟/页面，未持VM；Widget强型投影、Send发送新UIRequest，不进行复活或扣费。|
|世界与生命周期|HomeExploreDispatchRuntime、HomeVillageRuntime/HomeRuntime/HomeSystem、相关税/购装/医院/旅店分支。到达校验原实际终点、dispatch/visit/阶段和当前附件。attached字段是调度附件所有权，不是业务健康/行动镜像；Release先撤门再Clear，未建第二AI、路线或资源框架。|
|页面与资源|大地图/详情/预览及圣所Widget/VM/作者全文；各自释放纹理、相机、模型、Spine临时材质和绑定。页面沿UISystem已有加载所有权，没有复制页面代次。显式序列化固定引用；Editor查找只用于原生作者，不混作运行时UI绑定。|
|共享Backdrop|Capture/CaptureFrame/Release/FitViewport/FitBackdrop及尺寸通知。一次surface、借用父Canvas/射线状态原样恢复；finally还临时RT与active target；尺寸变化只按rootCanvas重映截图/遮罩和居中裁切UV，保比例、保纵向方向，不重拍或触业务。OnDisable/Destroy幂等释放。|
|D04原生入口|RepairMapRegionEntry只改既有RegionLabel Image.raycastTarget和Button.targetGraphic；原生Load/Save/Unload配对，dry-run有明确返回。全作者同样设置；没有增加透明假按钮或新业务路由。plan/native同GUID，false→true，target仍原RegionLabel；正式Metadata36/72/0证据已读。真实射线由R复验。|

以上沿普通方法、Try/bool/out和邻近失败处理完成；新增队列/收据/附件/显示状态分别对应用户明确的持久服务、重复防护、真实异步清理和原表现需求，未发现无业务必要的通用包装或多层异常体系。try/finally位于真实资源释放边界。跨具体System无新直接依赖，统一事件用于交接；实体之间的共享聚合规则没有冒充System相互调用。

## C04：实际原方法、框架重载与批准差异

已读根/产品AGENTS、产品Skill、共享development-rules/AUTHOR-STYLE、development README及CONFIGURATION/SYSTEMS/FRAMEWORK、Oathx索引和Explore/Graveyard/Hospital/Battle开发及验收、Core/Entity/Widget/Widget Extension等相关规则。运行源码漂移检查为stale；保留 `source-drift.json`，未刷新baseline，也未声称审阅196个变化全文。

实际读过的原方法和文件SHA见 `actual-reference-reads.json`，包括：HeroData.GetAttribute/UpdateHp/Dead/Rebirth，ConsumableProxy开始和两个完成分支，ExploreSystem移动/执行/离开/路径/延后提交/派遣/RemoveHero，LevelProxy初始化请求/选区/升级/解锁，GraveyardProxy全文、两复活状态、BuildingHero入场/开始/完成/Ghost，UIManager截图与背景设置、原地图可见组/拖动/焦点/区域状态、原墓地页面/行和升级页。原作反编译是客户端证据，未运行原作或声称取得服务器算法。

对stale涉及机制实读development当前XCoroutine、XEventDispatcher.Load/Unload/Dispatch、XPluginUtility.Fire/Post、XEntity通知/销毁，并核目标对应实现及RuntimeSystem：**当前Load已经调用Active**，产品sealed Active的现有幂等保证必须保留；参考文档中的历史描述不能替代实际重载。派发时卸载延迟删除仍由原dispatcher负责。没有据stale直接刷新结论基线。

目标UISystem两个CreateWidget、两个LoadAsyncWidget、OpenWidget和CloseWidget数组/Type均实读：根不会替换anchors，关闭移除loadingMap所有权；数组complete不是所有关闭动画完成。目标XEventModule实际仍为void订阅，未按另一产品bool重载猜测。UIWidget.Send/Ref/Unref实际读过，来源登记/新请求按既有机制。

SizeSelectionCallback另以离线Cecil直接读取安装的2022.3.61f1 `Managed/UnityEditor.dll`，保留程序集SHA及四个方法IL：确为public `void(int, object)`；更新selectedSizeIndex后调用UpdateZoomAreaAndParent、再更新targetSize。Geometry三个getter签名和Public/NonPublic反射flags匹配。未向运行中的Editor执行调用。

原实际long HP、原GraveyardPoint/RebirthPoints、原队列/行为泡/截图机制均能对应目标。北京时间建档日、三采集各1份、离线v3狩猎与单位回转、未完成召回取消、10秒免费满HP及81玩家金币加速明确是用户批准的产品规则，不冒称原服务端算法。原Group特例未偷换为固定部署槽。Backdrop center-cover是明确目标适配，不误称原fill4即NoBorder。旧AUTHOR-STYLE索引中的历史G盘源码当前不可用，已记录无效读取；不冒称重新读过该旧样例全文。

## C05：配置与原生制作的静态范围

独立脚本 `audit.py`只读原表和最终正式导出，309项比较全部通过：193级ID/地区/等级/成本/五权重/奖励/NextID，20区通关与日期门槛/全部Boss/预览，4stage，80事件原枚举/权重/怪物/四执行时间/本区各1材料，十级圣所容量10～19/10秒/HP100/空Model及70001×81。另实际检查英雄首级576与装备属性来源、怪物40002原攻击1965/生命113/护甲94的不同单位；没有按显示血条100误解原属性。

读配置准备的源行映射、ensure_schema/apply_plan和正式e2cs导出路径：新增schema缺口单独处理，业务单元格走既有CLI dry-run/apply，正式导出校验先于安装；数字ID和CommonText路径保持。未运行这些写入动作。

独立R的 `preparation/current-commontext-independent-typed-and-export-audit-r01.json`记录906正式行、773旧行逐值保留、别名/数字ID唯一与源导出一致。本审阅者核对其中四个实际源文件SHA当前全相符；这是明确引用的另一位独立审阅者原证，不冒称本人逐行重读所有翻译Excel。

新作者实际使用AssetDatabase/PrefabUtility/SerializedObject/正式Metadata，GUID复用、finally卸载和声明的原空模型边界可核；未发现本轮作者手拼YAML/meta或手写生成C#。本报告的源表比较不是所有表字段/所有资源可见效果的全覆盖；源Excel全字段、资源/GUID全部对应和原生实际制作执行仍合并R的独立原始证据。C05这里签上述静态部分。

## 编译证据与未运行边界

读取并原字节保留compile/code/architecture/console-candidate08。08复用07结果，不伪称重新调用；源码SHA一致支持该复用。compile原件07:34:18Z为completed、waited=true、isCompiling=false；console原件07:35:58Z错误总数0。原始CLI JSON不自带sourceSHA，不能仅凭文件名证明程序集；本报告不签C02，交由独占Unity的R结合fresh observer/程序集和会话核对。

未运行Play、未验证真实顶层射线、适配动态、合法核心链、计时竞态、资源回基线、用户原档保护恢复或任务done；不签这些功能/UI结论。已关闭静态缺陷不意味着D04运行复验已通过。最终交付仍须同一候选的功能、UI动态及本规范签字齐全。

保留工具无效轮于 `invalid-tool-runs.json`，包括最初git相对根、审计脚本parents层级和一次错误程序集路径；纠正后均重新执行，没有把工具失败算产品失败或通过。本报告签字不产生提交、推送、发布或数据库状态变更授权。
