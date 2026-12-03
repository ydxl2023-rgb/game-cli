# 墙距与路径平滑验收（2026-12-03）

状态：独立代码/规则验收通过，Unity Editor实测通过。新增GridClearance软代价，标准/分层寻路可选接入；GridCrowd实际移动支持最多8原始路径点的保守直线简化。性能场景默认preferred2/penalty2/smooth=true；库默认仍保留旧行为。没有修改Level0或业务Battle接入。

## 依据及安全边界

沿用现有GridMap不可变地图、AStar邻接/工作区、DynamicGrid版本失效、GridCrowd整段预约和轮转预算；development漂移检查559文件无变化。只扩展独立定点导航包，不引入Unity NavMesh/浮点运行时。GridPath保留原始格子路径，公共GridAIAgent.SetPath约束不放宽。

软墙距不改变可达性；静态障碍/边界按Chebyshev格距离计算，临墙格距离1。每格进入成本增加max(0,preferred-distance)*penalty。动态障碍仍硬阻挡，不参与静态软代价重建。平滑矩形全部可走、同高度、零墙距惩罚，整段预约至到达；四向仅轴向。坡面/靠墙角保留必要节点。角色仍按直径0.7格使用；静态检查半径0.5不代表多人预约支持直径1。

## 正确性

- ClearanceTests：墙边路线向内至少移动1格（测试preferred3/penalty2，从z1到至少z2，非全程保证）、窄通道可达、zero兼容、100随机加权Dijkstra对照通过。
- SmoothingTests：平地14条原始边合并2段（跳过12点）；动态墙角、隆起高度、四向斜线拒绝；对向/交叉/临时封路/窄路/预算公平/12角色600tick确定性回归通过。
- 原HierarchyTests3000随机检查、DynamicTests重叠障碍与失效回退等回归通过。
- 非实现Agent独立验收见independent-review.md。
- 代码0错误，1项OX020人工复核：可选regions=null具有全图搜索语义；架构0问题。Unity最终编译及Console检查见本目录。

## Unity实测

Unity2022.3.62f2 Editor / Intel i7-11700F，32角色、1/30秒固定tick、600步、每渲染帧最多2搜索、Hierarchical、seed731。

|地图|跳过中间点|动态障碍变化|完成目标|重叠/阻挡违规|平均ms|P95 ms|最大ms|
|---|---:|---:|---:|---|---:|---:|---:|
|64x64|913|6|15|0/0|0.259|0.851|2.160|
|500x500|895|6|0|0/0|2.834|11.867|17.920|

计时只含Crowd.Update，排除目标分配、障碍修改、碰撞采样和渲染；不是总帧耗时。500地图长路径在20秒模拟窗口内没有完成目标，不能声称验证全部最终到达。新安全检查增加开销，长段保守预约可能增加拥堵；本次是路径形态优化，不是吞吐提升承诺。

静态search报告含墙距惩罚，其cost不能和原几何cost直接比较。原始文件unity-*-dynamic.json与unity-*-search.json。截图unity-small.png仅展示运行，不代替几何正确性测试。临时探针已移出Assets保留为SmoothingRunProbe.cs.txt，Unity退出Play。没有提交或推送。
