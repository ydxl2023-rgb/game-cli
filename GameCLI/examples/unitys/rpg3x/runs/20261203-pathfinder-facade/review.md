# 独立入口封装验收

只读产品代码审查并执行独立外部程序集测试，未操作Unity。

- 初审发现独立模式Stop冻结导致后续无法SetPath，以及动态阻挡上可出生；实现者已修复并复验。
- 底层算法、动态层、Crowd、Agent和平滑类均internal，无InternalsVisibleTo；公开操作集中PathfinderService。
- options只在构造消费，无引用留存；AgentState值快照不暴露Agent。
- Crowd停止保留在途预约至当前段终点；移除释放预约与轮转列表。
- 独立模式停止完成当前边后释放剩余路径，可重新下发目标；独立模式有角色时拒绝动态放置，行为明确但不等同完整动态避让模式。
- 已独立复跑FacadeTests外部程序集用例：stop/resume双模式、options隔离、移除、障碍及地图隔离/public surface通过。
- 新增ReviewTests独立用例通过：旧快照不随移动变化、avoidance模式拒绝SetAgentPath绕过、移除后可在原预约区域设障碍、独立模式动态阻挡出生拒绝。

结论：封装和上述行为验收通过。Unity编译、Sample/Editor运行由主Agent串行验收；历史runs中同程序集白盒测试仍可访问internal，它们不是外部业务API示例。
