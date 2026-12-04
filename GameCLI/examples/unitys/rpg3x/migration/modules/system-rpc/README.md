# GamePlugin 统一 System RPC 生命周期

参考 development GamePlugin.Load/Unload 的 Install/Register/Active 机制，但不照搬忽略安装失败、泛型绕过和卸载失败提前退出的问题。目标基类 XEventDispatcher 的 Type/泛型/UnloadAll 各自执行，不会自动转发，因此本产品覆写五个入口；没有修改 Core 包或 development。

GamePlugin 加载 Install → Register → Active；失败清理，重复加载返回原实例。卸载立即停用、注销、Uninstall，沿用队列延后移除；重复卸载幂等。待移除期间重载抛明确错误，下一次 Update 清队列后可重新加载。UnloadAll 快照逐个卸载、汇总异常，始终清空集合和移除队列。Startup 中途失败同样释放已经安装的系统、RPC 和实体。

LoginSystem 删除自注册/注销。HomeWorld 是动态对象，仍保留自身注册/注销。无需改动生成器、协议名或数据库。

验证：runs/20261204-system-rpc，独立 SystemProtocolProbe 检查真实插件/RPC 生命周期边界；HomePartitionProbe 验证真实登录→Home、关闭登录后迟到响应、退出重进与已有角色保持。临时探针在验收后移出Assets，具体结果见证据。

RPC Runtime 仅补充 UnregisterProtocol 的安全查找：未知/未完成注册的方法跳过，已注册方法仍移除，支持注册中途失败时清理。没有修改生成器或通信协议。

最终结果：独立生命周期17项检查 PASS ALL；Unity 登录/Home、加载取消、退出重进与既有角色快照全部通过；临时 Editor 探针已移除。产品代码和架构检查 error 0。
