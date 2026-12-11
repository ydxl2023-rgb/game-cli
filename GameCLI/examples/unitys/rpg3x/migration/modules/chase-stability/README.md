# 怪物追击连续性

状态：self-tested，2026-12-09。

根因在当前C#导航接入：Home MonsterControl.Chase强停重算；GridCrowd.SetDestination再次打断移动；GridAIAgent.SetPath在非格心处从waypoint0恢复，先退回格心。频繁目标更新会在相邻段尚未走完时再次中断。行为树持续Chase不会逐帧退出，排除该原因。

修复仅涉及HomeVirtualWorld.AI.cs与本地pathfinder/GridCrowd.cs：重定向直接交寻路服务；相邻已预约段完成再接新路径，无限平滑长段仍及时中断。已通过保守连续起点扫掠检查的相邻段使用SetReservedSegment；拐角、障碍和坡高不满足时保留原安全路径。没有新增表现滤波、降低转身速度或改变全局路径策略。

独立回归位于../../../runs/20261209-chase-audit：NavTests/final-check.txt覆盖非格心前进、频繁贴墙重定向无反向、长路径下一tick改向、障碍拒绝；smoothing-regression-v2.txt覆盖12人600tick确定性及不碰撞、相向避让、动态阻挡、预算公平和窄通道。

Unity证据位于../../../runs/20261209-chase-stability：ChaseProbe.cs经真实UI登录，使用隔离数据库自然刷出三怪，角色直行12秒、转向8秒、停5秒，记录逻辑位移。before.csv与after.csv约760tick；comparison.json中>120度反向60→5，>60度转向60→7。真实场景包含绕障、攻击停步及避让，此数据不等于纯追击速度基准；专项贴墙测试反向为0。Console错误0，正式代码/架构与变更代码检查通过。探针从Assets移除，未做Player构建。
