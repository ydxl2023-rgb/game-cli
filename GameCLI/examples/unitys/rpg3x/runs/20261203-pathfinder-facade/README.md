# 寻路统一入口（2026-12-03）

交付：Runtime/PathfinderService.cs 为唯一对外运行操作类，配置PathfinderOptions、算法枚举PathfinderAlgorithm、只读值快照PathfinderAgentState同文件。公开GridMap/GridPath/GridCell/PathStatus只提供输入和结果数据。AStarPathfinder、HierarchicalPathfinder、IPathfinder、GridCrowd、GridAIAgent、DynamicGrid、GridClearance、GridPathSmoother全部internal，无InternalsVisibleTo。

沿用现有搜索、动态失效、预约与平滑机制，构造内部对象，禁止调用方下发绕过预约的路径或获取可变角色。每个服务独立地图/障碍/角色，无全局单例。options只构造时读取，后改不影响服务。默认Standard、墙距2/惩罚2、开启平滑和避让。

公开功能：FindPath、IsBlocked、CanTraverse、IsPathValid、AddAgent、RemoveAgent、StopAgent、HasDestination、SetDestination、TryGetAgentState、TryGetRouteCell、TrySetObstacle、RemoveObstacle、Update。SetAgentPath仅独立跟随模式允许；avoidance=true拒绝。统计为预约模式统计，独立模式为0。

StopAgent完成当前段后停止，不瞬移；RemoveAgent立即注销释放预约。独立模式保留旧性能示例行为，角色可互相重叠；有角色时拒绝动态障碍新增/移动，避免绕过安全约束；独立SetDestination同步且要求当前停止。目标完成用HasDestination判断，快照needsPath/reachedCount是路段跟随状态。

## 调用迁移

Samples/Performance与Editor/PathfinderWindow已改为PathfinderService，没有旧底层引用。Editor预览显式墙距0保持之前最短格路径行为。Sample通过快照读位置，不再直接Update/SetPath角色；options后切换avoidance仅影响新建的第二个服务。

历史runs里的源码合编测试仍可访问内部实现，它们是实现测试，不是业务API示例；外部测试通过独立Runtime.dll引用验证真实程序集边界。包README已替换旧拼装示例。

## 验证

- FacadeTests：独立程序集引用；公共表面、两种模式停止恢复、配置隔离、移除、动态障碍、实例隔离通过。
- ReviewTests：值快照、拒绝直接覆盖预约路径、移除释放预约、动态阻挡出生保护通过。独立审查见review.md。
- 原平滑回归通过；本轮没有改变搜索/平滑算法。
- Unity64x64、32角色、600步：6次障碍变化、334次搜索、288次重算、跳过913点、完成15目标，0重叠/0阻挡违规，记录unity-dynamic.json。
- Unity独立模式32角色均移动，见unity-independent.txt；两个模式编译和运行正常。
- CodeVerify 0错误、架构0问题；OX020唯一人工复核是AStar内部可选regions=null代表全图搜索，有明确语义。
- development漂移检查559文件无变化。临时探针移出Assets，最终编译/Console记录见本目录。未提交或推送。
