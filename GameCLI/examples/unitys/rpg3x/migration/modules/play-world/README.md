> 当前结构已更新：IPlayWorld 已删除；PlayWorld 位于 Systems/World，Home 世界实现位于 Systems/World/Home。下文保留最初实现记录，最新结构见 ../world-layout/README.md。

# Composed PlayWorld

本轮替代此前HomeWorld作为纯逻辑对象、HomeSceneHost作为桥接组件的设计。未创建HomeService/WorldService。

```
GamePlugin.Update
  -> active RuntimeSystem.Update
     -> HomeSystem (owns HomeWorld only)
        -> HomeWorld : PlayWorld : XActionStateMachine, IPlayWorld
           -> HomeLogicWorld : ILogicWorld
           -> HomeRenderWorld : IRenderWorld
```

IPlayWorld/PlayWorld位于应用层Fight/World，不放进纯逻辑Battle程序集。HomeWorld为普通C#对象，管理资源、输入、相机、固定步调度、逻辑帧订阅以及场景加载和卸载。IPlayWorld提供只读logicWorld/renderWorld引用与Start/Update/Close和ready/failed/closed通知，持有者不应绕过组合世界重复推进内部对象。

HomeLogicWorld原为上一轮HomeWorld，仍独立封装Battle/Pathfinder、无Unity依赖；IWorld重命名ILogicWorld。HomeRenderWorld管理HomeActors根节点与XFightRenderer；IRenderWorld消费帧并进行显示插值。HomeSceneBindings保留原场景组件GUID与三个资源字段，仅在Bind时提供引用，没有Update、战斗创建或销毁职责。HomeCamera/HomeJoystick仍是Unity表现组件，不进入Battle。

XActionStateMachine在rpg3x本地Core快照移除MonoBehaviour/Unity引用，保留状态API，并修正Pop越界、Enum比较、重复入栈与enterFlag清理；没有修改development或其他产品。状态为Created、Loading、Running、Closing、Closed。加载和关闭入口异常不会丢失状态；清理失败保持Closing，不虚报Closed。

应用时钟沿用XApp->GamePlugin，在现有模块集合上推进活跃RuntimeSystem，HomeSystem override Update只转发给HomeWorld；没有额外MonoBehaviour更新器或第二套模块注册表。原参考框架没有RuntimeSystem.Update，本轮补齐该空虚方法和统一调用点。Home世界只在Running时推进；HomeSystem停用后Close通过框架协程完成，不要求继续更新已停用的System。

关闭先解除输入和帧连接、释放逻辑与渲染，再等待尚未完成的异步加载并卸载所拥有场景，最后恢复入口相机和监听器，发closed通知，System才清空句柄。CloseScene轮询loading.isDone，避免两个协程同时yield同一AsyncOperation。已有场景被拒绝时不会卸载他人场景。

验证：HomeLogicWorld28项、PlayWorld13项及状态机独立.NET测试通过。真实Unity确认观察到未完成加载后关闭、重复Close、加载前取消、重复加载保护；登录Home、摇杆零A*、动画连续、平滑转向、松手/输入替换、退出重进和远距离角色移动PASS ALL。第一次集成暴露并修复双协程等待同一AsyncOperation问题，原失败记录保留。证据runs/20261204-play-world。

仍未涉及服务器认证、网络帧同步、完整英雄技能/属性迁移及Player/手机验收。配置Player分支仍明确未接，代码检查的条件编译review不能当作Player通过。
