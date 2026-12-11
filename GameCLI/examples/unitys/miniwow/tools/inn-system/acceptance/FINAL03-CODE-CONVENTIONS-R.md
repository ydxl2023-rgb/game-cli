# final03 代码规范与职责独立签字（R）

候选6725文件/manifest SHA25635b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b。R独立于实现，仅写验收工具/报告；本签字仅覆盖当前旅店及必要共用差异的代码、职责与框架契约，不代替尚在进行的完整功能/媒体及最终原档恢复门禁。

## 实际复核

R本次重新逐方法读InnEntity、InnSystem、HomeVillageInn、HomeInnRuntime、HomeInnWorldView、UIInn、UIInnDiner、BuildingEntity.GetServices/IsAvailable、HeroEntity.RequestTreatment/BeginTreatment、HomeVillageRuntime.Tick，以及Explore唯一行动力/Recall、Home/税/购装互斥点。早期原方法学习和相关模块复核沿已有独立记录，不以文件索引声称全库逐行阅读。

本轮再次运行source drift，原件`client/Library/GameCLI/InnSystem/acceptance/independent-final03-source-drift.json`，exit1/stale/559文件196变化；未刷新baseline。相关结论以实际目标源码与原方法核对更新，未用旧报告代替方法阅读。

- InnEntity只对现HomeVillage的detached Snapshot规则操作，统一Commit保存个人币/库存/收入/visit/deadline/收据。无第二钱包/库存/恢复持久化；主energyPercent/100与非主dispatch.stamina/capacity为唯一来源，不重建dispatch补满。
- InnSystem持现Coroutine、异步打开request与收入presentation所有权，不持VM。订阅用具名On回调，OnDetive先UnsubscribeAll，再卸时钟/原生关窗。业务UI事件全在主UIInn源，载荷只有productId/heroId/自动bool；Widget负责VM/选择/列表。
- 实际目标XEventModule.GenericCallback<T>是void，Subscribe<T>(GenericCallback<T>)。事件回调保留目标签名，不为套用其他框架bool重载改接口。实际RuntimeSystem.Active负责重复激活及失败清理，业务OnActive无重复状态机；LoadSystem末帧完成不当世界就绪，Inn沿HomeReady/HomeSessionAvailable。
- 实际UISystem.OpenWidget<T>(Action<T>,Transform)异步，Inn调用前IsActive，显式局部回调OnLoaded→OnOpened正向if(widget)初始化；CloseWidget(Type[],Action,bool)使用独立局部types数组。目标CloseWidget(Type)移除loadingMap所有权，迟到加载由框架拦截；Inn的openingRequest用于确切guide请求替换与完成归属，无平行generation。
- 实际UIWidget.Ref校验Metadata/VM、绑定通知/DelayInitialize、Bind结果与失败Unref；UIInnItem/Hero/Diner复用Widget/VM/Metadata。Diner不建加载框架，只在现SyncSprite回调真实sprite前隐藏Image，Unref后清图。源FGUI原Y深度使visual sibling与源VList下标不同；本产品local包SyncScrollRect.Remove最小改为ReferenceEquals(widget.GetVM(), element)，先Unref再Destroy，Clear在vm=null后跳过待Destroy者。当前补测实际3/2/1/0及非空Clear/重开已passed，动态审片仍由R2独立关闭。
- Home世界复用原Actor/实际NavMesh/RestWaitPoint/RestPoint，InnEntity.Arrive验证visitId/hero/phase，InnSystem再验证当前Home routeOwner；迟到owner没有收费权。R04原OnBreak.StopMove→新OnEnter机制落实为Tick开头RetireRoutes，后续新路线安装及Inn服务Tick顺序保持。当前02真实counter多点到达/.5成交、03真实Exit已独立重放。
- 已付费deadline及恢复百分比冻结；自动work是在线未提交所有权，退出丢未提交work而保存开关，付费deadline恢复分别处理。FloatVisual只管原动画视觉时长，不阻挡下一动作；exits每Tick只保留当前Leaving，Clear释放全部。
- 文案源propCommonText及正式导出；价格、恢复、减时均取正式配置，51+六档/非主Ceil/自动10份3秒为用户本地批准差异，不称原服。手动提交与3秒表现分离、0秒按原值；任务只报通用BuildingUpLevelTo、实际产物CumulativeBuildItemTimes、完成餐次UseCostItem和收入计数，不调用任务完成或按任务ID专用业务分支。

## 当前检查与人工review

R逐项重算M原始报告sources SHA：`final03-integration/code-author-final.json`209手写源、4277/4277成员文档、0error，全部源当前一致；`architecture.json`260源/11系统通过，sources全部当前一致。51项生成/不属手写排除有明确报告；项目GamePlugin在完整项目检查内，未只查Inn目录。

10项review已独立读实际位置：资源加载null/空→false是装配失败；Actor/Home actor/Scene初始化缺输入→false是拒绝部分安装；SelectRandom缺可用event→Locked、地图cell空→清显示/false是正常可选输入；未来unlockedAreas缺失→未满足MapId；Task奖励接收器缺失→MissingRewardReceiver不伪领取；UIHome“万”为未改历史动态数量格式，不由旅店宣称全UI本地化。UNITY_EDITOR真实本地加载由当前Unity编译/Play覆盖，不外推Player/Bundle发布。

真实compile成功原件`final03-integration/compile.json`及`final03-map01/compile-preservation-diagnostic.json`；末两次初始compile请求operation canceled为失败保留，未刷绿。实际runtime/editor/Widget程序集晚于对应最新源，`assembly-coverage-final.json`含逐程序集覆盖；独立observer27源亦对当前实际程序集编译0，后续完整Play多范围无产品Console错误。Editor作者、元数据与引用不能由Roslyn静态符号证明，另有原生127检查/R2独立20检查及1507对象保存复核。反射、事件语义、物理到达和资源释放仍必须由原生/动态证据互证。

结论：当前旅店及必要差异的**代码规范/职责/框架契约签字通过**。不以此提前签功能或原过程/UI动态；候选变化后按差异重审，无Git提交/推送/发布。
