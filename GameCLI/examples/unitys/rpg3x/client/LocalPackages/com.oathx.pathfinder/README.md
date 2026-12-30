# Oathx Pathfinder

标准定点网格 A*，不依赖 Unity NavMesh。版本 0.1.0，Unity 2022.3。

## 单位半径

通过 `PathfinderService.AddAgent` 或 `TryAddAgent` 传入可选的 `radius`，单位为世界单位。正半径会启用局部分离。已注册的单位可通过 `GetBodyRadius(id)` 查询，候选站位用 `CanStand` 检查。默认值 0 保留旧调用的单格预约和原有分离规则。

直径超过一格的单位使用带净空检查的 A*，避开过窄的门和转角。普通单位保留流场及路径平滑。移动时允许短暂穿插，停止后按双方半径之和分离。建筑仍使用网格硬阻挡。

## 包结构

- `Runtime` / `oathx.pathfinder`：纯 C#，只依赖 `oathx.maths`，禁止 UnityEngine 引用。
- `Unity` / `oathx.pathfinder.unity`：`GridMapAsset` 序列化适配，将资产转换为独立运行时网格。
- `Editor` / `oathx.pathfinder.editor`：物理采样、网格生成、资产保存、Scene 预览和路径测试。

现有定点类型保持 `Oathx.Battle.Maths` 命名空间，实际程序集已提取为共享 `oathx.maths`。寻路包不依赖 Battle 或 Render。

## 编辑器使用

1. 打开地图所在场景，菜单 **Tools → Oathx → Pathfinder → Grid Baker**。
2. 地面准备 `TerrainCollider` 或普通 Collider。Terrain 拖入窗口后默认启用 **Follow Terrain Bounds**，自动对齐地形位置与尺寸；需要裁剪范围时关闭此选项，手动设置 Bake Bounds。**Use Terrain Bounds** 可手动重新对齐。包不会给场景自动添加 Collider。
3. 设置 Ground Layers 和 Obstacle Layers，两者必须分离。普通物体使用启用的 Renderer 或非 Trigger Collider 的世界包围盒，不要求额外添加 Collider。未勾选障碍层时窗口会提示。
4. 设置 Cell Size、Maximum Slope、Maximum Step、Agent Radius、Agent Height，以及是否允许八向移动。Bake Bounds 的顶部须在待采样地面之上。
5. 点击 **Bake**，成功后立即保存 Grid Asset 和 Scan Profile。首次未绑定网格时选择一次保存位置；未绑定 Profile 时自动在网格旁创建。修改烘焙设置或地形边界会清除旧预览，需要重新生成；超过格数上限时先增大 Cell Size。绿色为通行格，红色为禁行格；采用32×32分区预览：远景蓝色分区轮廓不代表通行状态；近景显示绿色通行/红色阻挡格线。每次重绘最多生成4个详细块，最多缓存128块，关闭窗口或预览失效时释放缓存。
6. **Save Grid As...** 用于将当前网格另存为其他 `.asset`，同时复制并绑定独立 Profile；后续 Bake 更新副本，不改写原 Profile。修改场景碰撞体后必须重新烘焙，旧资产不会自动改变。
7. 填写世界坐标 Path Start / Path Destination，点击 **Find Path**，Scene 中以青色绘制完整格中心路径。

使用物理射线采样每格中心和四角，检查坡度、局部高差和地面支持。普通障碍按世界包围盒覆盖格子，顶部高出该格地面超过 Minimum Obstacle Height，且底部低于角色头顶时阻挡；然后按角色半径扩张禁行区、地图边界和不可跨越高差边。烘焙可以取消，取消/失败不会保存资产或留下旧预览供误保存。范围不足一格的边缘条带被排除，单次最多 1048576 格，半径最多为 16 格。

## Grid Graph 编辑工作流

参考用户指定的 [Unity-AstarPathfindingProject](https://github.com/NarDevGH/Unity-AstarPathfindingProject/tree/master) 中 `GridGenerator.cs`、`GridGeneratorEditor.cs` 与节点连接设计；该仓库源码标记版本 4.2.17。这里为独立实现，未导入其源代码、编辑器资源或依赖。

- **Grid / Scan / Preview** 分组显示待扫描尺寸和已加载地图的实际范围，避免将两种范围混淆。
- **Save Profile As / Load Profile** 保存及恢复扫描范围、格大小、坡度、台阶、角色尺寸、LayerMask、四/八向与腐蚀次数。建议 Profile 保存在 `Assets/Editor/Navigation/`；它只用于编辑器。加载 Profile 关闭 Follow Terrain Bounds，防止场景地形覆盖存档范围；再选 Terrain 可重新对齐。
- **Erosion Iterations** 为额外的 0–16 圈四邻域腐蚀，在 Agent Radius 安全距离之后执行。无邻居、不可走邻居或过大高差会使本格在下一轮禁行；默认 0 保持原扫描行为。
- 关闭 Follow Terrain Bounds 后可在 Scene 中拖动扫描中心；拖动使旧预览失效，支持 Undo。
- 开启 **Edit Path in Scene** 可拖动起终点，自动重新寻路；面板输入坐标同样重算。端点 Undo 保留扫描地图，扫描设置 Undo 清除过期地图。
- GridMapAsset 使用紧凑 Inspector，不展开大数组；点击 **Open Grid Baker** 直接载入该地图。

这不是完整 A* Pathfinding Project 的替代版：当前只做轴对齐单层方格，不支持旋转网格、六角格、多层桥面、地形连接的动态重烘焙或 RVO。运行时继续使用自己的定点数标准 A*。

## 唯一运行时入口：PathfinderService

业务、Unity示例和编辑器路径查询统一使用 `Oathx.Pathfinder.PathfinderService`。AStarPathfinder、HierarchicalPathfinder、IPathfinder、DynamicGrid、GridCrowd、GridAIAgent、GridClearance、GridPathSmoother 均为internal，外部程序集不能创建或持有它们。下文这些名称只说明内部算法，不是对外API。

GridMap/GridMapAsset是输入数据与Unity存储适配，PathfinderOptions是配置，GridPath/GridCell/PathStatus/PathfinderAgentState是返回数据；不属于可绕过服务的操作入口。

```csharp
using Oathx.Pathfinder;
using Oathx.Battle.Maths;

GridMap map = gridAsset.CreateMap();
var options = new PathfinderOptions
{
    algorithm = PathfinderAlgorithm.Hierarchical,
    wallClearanceCells = 2,
    wallPenalty = f64.FromInt(2),
    smoothPaths = true
};

var navigation = new PathfinderService(map, options);
navigation.AddAgent(1, startX, startZ, speed);
navigation.SetDestination(1, goalX, goalZ);
navigation.Update(deltaTime, searchBudget);

if (navigation.TryGetAgentState(1, out var state))
{
    // Copy this fixed-point position to the render layer.
    var position = state.position;
}
```

单独请求路径使用 `navigation.FindPath(startX, startZ, goalX, goalZ)`。`TrySetObstacle(ownerId, cells)`替换障碍，拒绝覆盖角色与已预约路段；`RemoveObstacle(ownerId)`移除。`StopAgent(id)`安全停止，`RemoveAgent(id)`注销角色释放预约。角色状态是值快照，没有Update/SetPath可调用，业务只能由服务统一推进。

每张地图/每场战斗独立创建服务实例，不使用静态全局单例。输入map不可变，options在构造时读取，后续修改配置对象不修改已创建服务。服务的角色和障碍操作由同一逻辑线程调用；地图变化重新创建服务。默认Standard、墙距2/惩罚2、开启避让和平滑。算法、clusterSize、墙距与平滑可由options配置。

`avoidance=false`仅用于显式独立跟随模式（允许角色互相重叠），同样只能经服务操作。独立模式存在已注册角色时拒绝新增/移动动态障碍；SetDestination要求角色已停止，并同步查询；非格心位置会先以正常速度回当前格中心，不会瞬移。此模式支持服务的 `SetAgentPath(id, path)`；启用避让时拒绝直接下发路径，必须使用SetDestination，防止绕过预算与预约。

纯C#宿主可构造GridMap，无需Unity资产。walkable/absoluteHeights按z*width+x排列，高度为绝对世界Y。公共路径结果只读，path.cost包含启用的墙距惩罚，不能当作世界米制距离。地图四/八方向及高度连接规则保留，失败状态区分InvalidStart/InvalidGoal/Unreachable。

## 当前边界

- 单层 XZ 高度网格；每格只保留从上向下命中的最高地面，不支持同一位置同时存在桥上/桥下通道。
- 一个网格针对一组角色尺寸和通行规则烘焙；不同体型应使用各自的地图。GridMapAsset 保存通行结果，GridBakeProfile 单独保存完整扫描参数，不保存场景 Terrain 引用。
- 这是离散采样与保守格子阻挡，精度受 Cell Size 限制；小于格尺寸的地形洞或细碎表面仍需缩小格子并人工检查。
- 提供 GridAIAgent 基础路径跟随及 GridCrowd 格子预约避让，支持保守的平地路径简化，不实现多层连接或技能逻辑。输出原始格中心路径；跨格直线移动必须通过 GridCrowd 的安全平滑和预约。
- Unity 编辑器物理采样使用 Unity 浮点数，完成后量化并保存。运行时 A* 只用定点与整数。各端应加载同一烘焙资产，不能各自烘焙后假定结果一致。
- `GridMap` 不可变；修改静态地图需创建新地图和寻路器。寻路器复用私有工作区，同一实例通过锁串行查询，不修改共享地图；返回的路径独立于工作区。

验证记录在产品 `runs/20261202-pathfinder`：400 随机地图与 Dijkstra 对照共 3012 项检查，Unity Editor 地形/障碍/悬崖/保存测试，以及 Battle 回归。

Editor 物理查询基于 Unity [PhysicsScene API](https://docs.unity.cn/kr/2022.3/ScriptReference/PhysicsScene.html)。


坡面显示：绑定 Terrain 时，预览各交点使用实际地形高度，相邻格子共用交点；不再将整格画在中心高度的水平面上。未绑定 Terrain 或超出其边界时使用相邻格中心高度平均近似。线段之间的细小曲率受格大小限制，地形修改后仍需重新烘焙。

## 性能测试与 AI 示例

打开 Samples/Performance/Scenes/PathfinderPerformance.unity 后点击 Play。先执行独立随机查询性能测试，再运行32个定点 GridAIAgent 自动巡游。配置与测量边界见 Samples/Performance/README.md；大地图长路径可能超过帧预算，动态阻挡与角色局部避让见下文。

## 分层长路径与搜索缓存

内部标准A*保留全图最短路径语义，复用数组与二叉堆，使用 generation 标记和预计算合法邻接，避免每次查询初始化全图。单实例持久数组约21 bytes/格，500x500约5.25MB，另有堆容量与结果对象；不是零分配。

内部分层寻路器使用相同内部搜索契约。先把每个16x16分块细分为真正连通的区域，再在区域图做BFS规划，沿区域路线及一圈邻区执行细层A*。同一区域直接标准A*，走廊细搜失败则回退全图；输出完整逐格路径，GridAIAgent无需改变。每次切换地图应重新构造寻路器，预处理不是零成本。

该模式是分层走廊搜索，不是逐帧分段执行，也不保证全局最短。搜索与预处理目前仍同步，不能承诺所有请求都小于帧预算。优先速度可选Hierarchical，要求最短路径可选Standard；可接入下述动态阻挡层。

性能场景 Inspector 新增 **Search Mode**，默认Hierarchical，可切换Standard；报告附带预处理时间、查询校验值及总路径代价。相同queryChecksum的报告才是同批查询对比。visitedCount在分层模式包含区域和格节点，不能把它全部解释为格子数量。

2026-12-03 本机Unity Editor、500x500合成地图200次查询：原版平均14.756ms，缓存优化Standard平均10.891ms，最终Hierarchical平均4.134ms/P95 11.443ms，全部成功。分层总路径代价增加9.82%；随机极端测试最大增长56.88%，没有固定次优上界承诺。见产品runs/20261203-hierarchical-pathfinder。

## 动态阻挡与局部避让

`DynamicGrid` 在不可变 GridMap 之上维护独立阻挡层，按 ownerId 替换/移除格子集合，重叠障碍使用引用计数；有效通行状态改变才递增 revision。动态层只关闭静态可走格，不改变地形高度或打开静态墙。

通过PathfinderService.TrySetObstacle/RemoveObstacle管理障碍，不对外暴露DynamicGrid。障碍变化后检查剩余路径，失效时保留目标并重新寻路；失败有重试冷却，请求数受预算限制。搜索仍为同步调用，预算不是单次查询耗时保证。

GridCrowd 用固定点位置、格子/边段预约阻止占位、对穿和交叉斜线冲突；拥堵时等待、按行进方向侧让并重算。所有 Crowd 修改在同一模拟线程执行，返回的 GridAIAgent 仅供读取状态，不得直接 Update/SetPath 绕过预约。新增/移动障碍必须通过 TrySetObstacle，拒绝覆盖当前角色或已预约路段；直接写底层 DynamicGrid 不具备此保护。移除障碍调用 navigation.RemoveObstacle。

这是保守的离散局部让行，不是 ORCA/RVO，不保证任意密集拥堵或单格死巷都能解开。测试使用直径0.7格角色；更大体型须重新设计预约范围。每段移动仍有路径对象分配，未宣称零GC。角色大小、障碍膨胀与烘焙格距必须匹配。

性能场景启用 Dynamic Avoidance 后以1/30秒固定步长运行，最多4步/渲染帧，所有步共享该渲染帧寻路预算；每90步交替封路/移除，600步输出 pathfinder-dynamic.json。检测、可视化、目标分配、障碍更新在 Crowd.Update 计时之外。验收记录见产品 runs/20261203-dynamic-pathfinder。

## 离墙偏好与安全平滑

性能场景默认启用 Wall Clearance Cells=2、Wall Penalty=2、Smooth Paths。统一入口默认使用相同墙距和平滑配置，算法默认Standard。

使用上面的PathfinderOptions配置；旧代码自行拼装底层类的方式不再对外开放。

GridClearance 预计算到静态障碍及地图外格的八邻域格距：临墙可走格距离1，距离达到preferredCells时惩罚为0。每次进入格子增加 `max(0, preferredCells-distance) * penalty`。这只是软偏好，不扩大硬阻挡，不会封死原本可走的窄通道；必要时仍会贴近墙边。角色半径的硬安全间距继续由烘焙设置负责。此代价场不随动态障碍更新，动态障碍仍参与硬阻挡与平滑检查。

标准A*对新的加权代价最优；分层模式仍可能次优。path.cost现在包含启用的墙距惩罚，不能将其当作纯几何距离或直接与未启用代价的报告对比。

GridCrowd 每次最多向前尝试8个原始路径点，选择安全直线段；整段轴对齐包围格必须可走、无动态阻挡、同一高度，且启用clearance时全部为零惩罚。四向地图仅合并轴向直线。坡面、墙边及复杂角落保留逐格移动，避免穿过地形或切回墙边。这是折线简化，不是Bezier曲线，也不承诺输出全局最少拐点。

整段包围区域在移动完成前保持预约，障碍不能插入其中；遇角色占用时缩短候选段直到退回单格。GridPath保留原始路径，GridAIAgent公共SetPath校验不放宽；仅Crowd内部可下发已经验证和预约的跨格段。静态包围格检查可覆盖半径不超过0.5格的扫掠，但当前多人避让仍按测试直径0.7格使用，不能混淆这两个约束。

测试记录：产品 runs/20261203-path-smoothing。平地用例14条原始边合并为2条移动段，跳过12个中间点；墙角/动态封路/隆起地形/四向约束与旧避让回归通过。库仍为定点数运行时，不依赖Unity物理寻路。

状态中的needsPath/reachedCount表示跟随路段状态，不能据此判断最终目的地；请用HasDestination。统计属性是预约调度统计，独立模式返回0。

## 坐标重载与 Try 调用

FindPath/TryFindPath 支持 `(int sx, int sz, int gx, int gz)`、`(GridCell start, GridCell goal)`、`(F64Vector3D start, F64Vector3D goal)`。Unity适配程序集额外提供Vector3扩展重载；仍用同一个navigation实例调用。TryFindPath返回true仅表示Success，失败时out GridPath仍非null并保留InvalidStart/InvalidGoal/Unreachable。

AddAgent/TryAddAgent、SetDestination/TrySetDestination 同样支持整数格坐标、GridCell、定点世界坐标与Unity Vector3。TryAddAgent对重复ID、非法速度、阻挡/占位/越界返回false，不保留半注册状态。TrySetDestination表示接受目标而非保证到达；预约模式允许动态阻塞目标等待重试，独立模式要求角色停止且当次找到路径。

世界坐标按XZ查找所在格（考虑map.origin和cellSize），Y不作为选层依据，返回/注册/目标位置仍是格中心与烘焙高度；不把越界位置强行夹到地图内。上边界不包含在地图内。TryWorldToCell只负责转换，不代表该格可走；IsBlocked可直接检查GridCell或世界坐标。

Unity调用方的asmdef需引用oathx.pathfinder.unity，并使用Oathx.Pathfinder命名空间；纯Battle只引用oathx.pathfinder，使用定点重载，Runtime保持noEngineReferences。

```csharp
using Oathx.Pathfinder;
using UnityEngine;

if (navigation.TryFindPath(transform.position, targetPosition, out GridPath path))
{
    // Read the immutable path.
}

if (navigation.TryAddAgent(1, transform.position, 4f))
{
    navigation.TrySetDestination(1, targetPosition);
}
```

Unity浮点输入会检查XYZ全部分量的非有限数与定点范围，再量化；Y虽不参与选格，也须通过此检查。不能用NaN/Infinity/超范围值参与地图索引。详细边界测试见产品runs/20261203-pathfinder-overloads。

## 编队轮廓槽位

统一入口 `GetFormationContour(center, options)` 接受F64Vector3D、GridCell、整数x/z或Unity Vector3中心。返回只读FormationNode列表，不改变地图、不注册或移动角色。所有几何运算在Runtime使用定点数。

```csharp
var nodes = navigation.GetFormationContour(transform.position, new FormationOptions
{
    shape = FormationShape.Star,
    nodeCount = 20,
    radius = f64.FromInt(5),
    innerRadius = f64.FromInt(2),
    rotationDegrees = f64.FromInt(30)
});
```

|形状|参数|最少节点|
|---|---|---:|
|Circle|radius|3|
|Star|radius、innerRadius|10|
|Triangle|width、depth|3|
|Trapezoid|width（后底）、topWidth（前底）、depth|4|

默认Circle/12点/radius5；Star为五尖角、五凹角的非自交轮廓，innerRadius须小于radius*cos(36°)。各相关尺寸范围[0.001,10000]世界单位，节点上限4096。参数无效抛ArgumentOutOfRangeException，中心加偏移超出定点范围抛OverflowException，不静默绕回。

圆形等角采样；多边形保留全部顶点，再优先细分当前最长间隔，边内等距、全轮廓近似均匀。顺时针排列、不重复闭合终点。0°朝+Z，正旋转朝+X；圆/星/三角形首点朝前，梯形首点为前左顶点。三角形/梯形中心是局部包围盒中心，不是面积质心。

每个节点包含：slotIndex稳定序号，position精确几何位置（保持center.Y），cell所在格，navigationPosition烘焙格中心，status=Walkable/Blocked/OutsideMap，sharesCell标记与其他槽位共用同一格。越界节点的cell为(-1,-1)，navigationPosition无效；未删除或挪动任何节点。旧结果是快照，障碍变化后重新查询刷新。

Walkable只检查静态地图和动态障碍，不代表角色可达或当前预约可用。编队分配需处理sharesCell、阻挡与越界，再通过SetDestination/TrySetDestination下发目标；实际角色仍移动到格中心，不保证精准落在几何轮廓点。该接口提供轮廓，不填充内部，也不负责角色到槽位的匹配策略。

测试及真实采样图见产品runs/20261203-formation-contour。


## 手动方向直移

摇杆/键盘调用 `MoveAgent(id, F64Vector3D direction, f64 deltaTime)`，不调用 `SetDestination`、`FindPath` 或 `TryFindPath`。服务将方向归一化后使用已注册速度计算定点XZ位移，并分段检查网格阻挡、边界、台阶和其他角色预约。受阻时可沿单轴滑动，不进行自动绕路，也不要求落在格中心。返回值表示实际位置是否变化。

`StopAgentImmediately(id)` 取消当前路径并保留当前位置，适用于松开摇杆和切换输入。原 `StopAgent(id)` 仍保留完成当前预约段的路径停止语义。MoveAgent会先取消旧路线，因此之后同一tick的 `Update` 不会让该角色沿旧路径再移动一次。调用方每逻辑tick只给该角色一次直移时间预算。

点击目的地/AI导航继续调用SetDestination；从自由点切回路径模式时以正常速度回当前格心再沿路线走。碰撞仍为格子占用近似，不是精确网格/胶囊碰撞。证据见产品runs/20261203-home-direct。


## 百万格分区与分段寻路

1024×1024地图、1单位格可通过同一入口使用：

```csharp
var navigation = new PathfinderService(map, new PathfinderOptions
{
    algorithm = PathfinderAlgorithm.Partitioned,
    clusterSize = 32
});
```

预计算区内连通区域及跨区门点。查询先验证可直达且没有墙距惩罚的完整邻接线路；否则使用确定性整数启发式区域A*，每8个区域及周边区域组成一次细搜，将分段结果拼接为完整邻接路径。保留高度、禁穿角、软墙距成本和动态阻挡检查。动态变化使某段失败时回退完整A*，确保不会因选择了坏门点而错误宣布不可达。分区结果不保证全局最短；动态回退仍可能较慢，当前调用为同步完成，不是逐帧耗时预算接口。

这是**全图驻留、分区搜索**。没有实现区块流式加载或卸载。基准1024墙图中单个Partitioned服务约40.23MB额外保留托管内存（不含共享原图/Unity资产）；同机Standard约34.61MB。区域索引用空间换查询速度。手动MoveAgent继续直接进行邻近阻挡检查，不触发A*。

Home已完整烘焙1024×1024（1048576格）、1单位格，原点XZ(-542,-506)，原中央65536格数据完全保留。Home选择Partitioned/32；此前仅 Collider 的静态布局中1045750格通行、2826格阻挡（包围盒规则更新后的数据见下节）。100个实际地图Unity Editor查询平均0.860ms/P95 1.578ms，全部成功；合成跨墙100查询Release基准平均4.415ms/P95 5.784ms，Standard112.804ms/P95 126.721ms，路径成本+0.39%。这些是指定环境/地图数据，不是所有地图或移动设备帧预算保证。

Grid Baker加载资产时使用资产本身的XZ范围；百万格预览远景使用一个合并轮廓Mesh，细网格视锥剔除，最多128详细块。地形高度/位置/尺寸变化清理预览缓存。大图端点测试使用Partitioned并复用服务，拖动端点不重复构造整个区域索引；小图沿用Standard。碰撞体或地形改变后仍须重新烘焙导航数据。

验证入口：产品`runs/20261203-partitioned-navigation/`，包括随机正确性、动态重算、实际Home跨旧边界移动和Scene视图缓存预算。

## 障碍高度与 Layer 规则

- **Minimum Obstacle Height**：物体包围盒顶部相对该格采样地面的最低阻挡高度，默认0.05 Unity单位；严格大于才阻挡。它与地面坡度/台阶用的 Maximum Step 独立。
- **Ignore Obstacle Layers**：从 Obstacle Layers 中排除这些层，优先于普通和精确检测。
- **Precise Obstacle Layers**：这些层使用真实 Collider 与角色空间的重叠检测，保留拱门、树冠下净空。相关 Renderer 和 Collider 都应设置到精确层；普通层 Renderer 的包围盒仍然独立生效。精确层 Renderer 缺少自身或子物体的有效非 Trigger 精确层 Collider 时明确报错。

只收集目标 PhysicsScene 中活动、启用的场景组件，跳过持久资产和编辑器预览场景。普通 additive 场景共享同一个 PhysicsScene 时会共同参与扫描。不会根据物体名称忽略任何模型。头顶完全高于 Agent Height 的物体不阻挡。

Home 使用全部非 HomeGround 层作为障碍候选，Ignore 为 Nothing，现有 HomeObstacle 层用于精确检测。1024×1024重新烘焙后1045539格可走、3037格阻挡；验证记录见产品 runs/20261203-obstacle-bounds。改变模型位置、尺寸、Layer 或参数后需重新 Bake（成功后自动保存）。