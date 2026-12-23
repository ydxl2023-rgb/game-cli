# 类型名称分配专项对照

2026-12-23。Miniwow 与 development 的 Oathx Core、Entity 分别在同一组 Unity 2022.3.61f1 Player 编译参数下编译，在独立 x64 Mono 进程执行。每个项目、每项测试先预热 2000 次，随后执行 100000 次。日志每行依次为测试名、当前线程累计分配字节及平均纳秒。原始记录见 [修改前](before.txt)、[隔离候选](candidate.txt) 和 [同步后](after.txt)。从 Miniwow 根目录运行 pwsh.exe -File tools/performance/audit22/type-test/run.ps1 复核当前源码。单次计时只用来辅助观察。

原 XEntityManager.QueryEntity 使用 typeof(T).Name 作为字符串键，保持原字典及缺失异常，按泛型复用键，创建和销毁沿用相同名称。原 XEventModule.HasEvent 和 Trigger 按实际类型名称查找。具体类型匹配时复用泛型名称，值类型查询避开装箱，基类和接口通过弱键表复用实际类型名称。保留 XEventDispatcher 对虚方法的调用及注册、卸载时序。未缓存实体实例、监听者或查询结果。两端仅修改 XEntityManager.cs 和 XEventModule.cs。

Miniwow 测试实体取名与事件取名分别为 56 和 64 B/次，单独 GetType 及已有字符串键字典读取均为 0 B。QueryEntity、命中 HasEvent、单模块单监听者引用类型派发分别从 56、64、128 B/次下降到 0。类型名长度、监听逻辑和模块数会影响实际结果。首用、值类型进入 IEvent 回调的装箱、业务回调和完整游戏帧不在零分配承诺内。

兼容性覆盖同名冲突、缺失实体、实体替换、基类和接口事件、值类型判定、空参数、正常取消、模块卸载与重载。原版与修复版均有一项独立缺陷：回调内调用 Unsubscribe<T>(id) 直接改动正在遍历的列表，会抛 InvalidOperationException。日志以 KNOWN 单列，未解决。修复时需另测同事件嵌套、跨事件重入及回调异常后的清理。框架编译提示 XAppTracking.cs 的未使用异常变量。未运行完整游戏或 IL2CPP。
