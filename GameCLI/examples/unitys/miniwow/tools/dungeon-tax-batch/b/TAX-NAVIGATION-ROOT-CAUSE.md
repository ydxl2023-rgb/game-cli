# 税页正常任务导航断点

2026-12-06；由 M 的 candidate03 真实运行暴露，B 只读定位。副本胜利与各英雄真实纳税已有独立账本；这里不重打战斗，也不把税余额存在算成税页已可达。

运行 `20261206-152243-party-development-dungeon-keychain` 实际60330手领后60431 Active，点击TaskClick发1025001，等待30秒仍没有UIHomeTax且Console无error。首次旧observer未包含玩家guide所有权，`routes=[]`只描述税英雄路线，不能用其推断玩家路径。随后M的r09运行 `20261206-153513-party-development-dungeon-keychain` 记录guide nodeId0、原生60020路径空；153914外部诊断确认同目标下 agent 与现有stateless路径查询都为空，条件性 `tax-navigation-query-candidate.patch` 被拒绝，未当作修复应用。

精确原作依据：`research/config-study/tables/tbguidetask.json[1025001]` 是 `Action=Navigation, ActionParam=["Tax_60020/Collider"]`。根目录反编译的 `research/code-study/managed/decompiled/HotUpdate/GuideManager.cs.Navigation` 从272行开始，298和312行对所找GameObject直接使用 `val.transform.position`。`BuildingPlayer` 在131–142行消费该位置，442行MoveTo调用原NavMeshAgent.CalculatePath。原方法没有把BoxCollider.center加进导航目标。

产品 `HomeNpcSelection.GetNavigationPosition()` 先前使用 `entrance.TransformPoint(center)`。税Collider对象原点为(-14.61,35.71,16.70)，旋转Y45°，center(.22,0,-3.13)；错误偏移后的地面目标约(-16.66768,35.1614,14.3312)，落在原导航的非连通区域。SamplePosition成功只证明找到附近网格，不保证从玩家营地可达。路径空经HomeVillageRuntime报告arrived=false，TaskGuideRunner走FailureNextID0正常结束，所以没有资源加载error，但税页确实打不开。

最小修复是恢复原 `Collider.transform.position` 导航，center/size只留给现有IsNearby交互体积。M已在正式HomeNpcSelection中改为 `return entrance.position;`，B没有改产品。此统一纠正影响60002/60017/60019及60020，最终自然连续流程覆盖其实际入口；不增加Tax特判字段，不选近似税点，不放大采样半径，不将空路径当到达。

`resident-navigation-source-origin-evidence.json` 保存本次原作方法与当前M修改的哈希。原来源UI/资源及此前“中心导航可复用”的结论，应以本条实际方法复核纠正；未刷新development共享baseline冒称全源审阅。

外部只读诊断源码 `TaxNavigationDiagnostics.cs` 编译在忽略目录 `client/Library/GameCLI/DungeonTaxBatch/tax-navigation-diagnostic-r02/`。`Observe()`读取GuideRunner/各owner实际引用和路线；`Targets()`列TaxPoint1/2、EntranceBubble、Bubble、ColliderTransform、错误中心、实际Collider.ClosestPoint（组件存在时）、源Box虚拟ClosestPoint，以及60002/60017/60019/60020原点/中心的两套真实PathStatus/corners、交互体积重叠、agent类型/AreaMask/Obstacle。编译成功只说明外部诊断可加载；原点修复是否实际到达并开页、领取/重复/奖励清理，需要M续档实跑和R独立验证。
