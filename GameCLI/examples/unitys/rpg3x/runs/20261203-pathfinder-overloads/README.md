# 寻路便捷重载（2026-12-03）

统一操作入口仍是PathfinderService。Runtime新增整数/GridCell/F64Vector3D的FindPath、TryFindPath、AddAgent/TryAddAgent、SetDestination/TrySetDestination重载；还提供TryWorldToCell、GetCellCenter、IsBlocked便捷调用。Unity/PathfinderServiceExtensions.cs提供Vector3与float速度适配及TryGetAgentPosition，不持有独立状态，不暴露底层。引用oathx.pathfinder.unity与using Oathx.Pathfinder即可直接navigation.TryFindPath(Vector3,Vector3,out path)。Runtime仍无Unity引用。

坐标语义：世界XZ按origin/cellSize落到所在格，Y不选层，路径端点与注册位置取格中心和烘焙高度。越界不夹取，上界排除。TryFindPath失败返回false但保留非null结果与InvalidStart/InvalidGoal/Unreachable，起点错误优先。Unity XYZ均须finite且处于Q32.32范围，含未参与选格的Y。

TryAddAgent拒绝重复/占位/阻挡/非法速度与坐标，不留半注册状态。TrySetDestination表示接受请求，不是到达或全局可达承诺；预约模式可接受动态阻塞目标等待重试，独立模式要求角色静止且立即存在有效路径。其他既有安全边界不变。

验证：
- 外部程序集CoreTests：整数/格/世界等价，负origin、非单位cellSize、忽略Y、上界、无效端点/不可达、注册失败原子性、目标模式通过。
- 原FacadeTests回归通过，外部底层访问边界未放开。
- 真实Unity Vector3探针：正常查询、NaN/Infinity/float溢出、失败优先级、注册/速度、目标实际到达及Vector3位置读取通过。
- 独立审查无阻塞缺陷；代码与架构检查均0issues。
- development漂移检查559文件无变化。临时探针移出Assets保留txt，最终编译与Console见记录。未提交或推送。
