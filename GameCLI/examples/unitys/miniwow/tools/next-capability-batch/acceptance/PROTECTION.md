# 本批用户档保护记录

2026-12-06。M 持有 Unity 租约并执行捕获；R 编写工具、审查实际清理调用链并离线核对归档，没有操作 Unity 或用户存档。

首轮 `client/Library/GameCLI/NextCapabilityBatch/20261206-0900-current-user-protection/` 已保存最初 Home 的 live/typed/native 双副本。正常 Return 返回 true，但45秒内 Login 未就绪，Stopped 的 retiring Runtime 组件尚未销毁；原始 CLI 日志保留。M恢复最小化窗口并确认环境走帧后，原正常 Return 自然完成，Login Ready、Runtime实例0。没有以盲停、恢复历史档或注入业务处理该环境问题；此轮失败不能算能力通过。

M随后在 Login 态重新捕获成功，唯一恢复源为 `client/Library/GameCLI/NextCapabilityBatch/20261206-0857-current-user-protection/`（名字不作为时间排序证据，capture-summary记录实际UTC）。原业务双备份SHA256 `d37db8c7ca010e5355766d0268967e47b60b7f5adfb1f06f295cc37234f219be`；完整namespace7值文件SHA256 `7258e8615d9ae43871bf7179848094944533d258164023a324cf747f608b5eef`。R离线核查11类快照各双副本及既有protect业务双档，全部字节相同且哈希匹配，见protection-integrity.json。0900最初Home证据仍保留，不覆盖或替换为测试输入。

实际清理方法已读：`MasterSystem.OnReturnToLogin→Unload`清pending并卸业务，再`OpenLogin→RequestActivation/ActivateSystem`于后续帧加载；`HomeSystem.UninstallHome`取消引导/初始化、关闭所属Widget、`RuntimeManager.DestroyRuntime<HomeRuntime>`移除注册；`HomeRuntime.OnUnloadEnter/Reconcile`释放交互/Actor，异步卸场景后进入Stopped；`RuntimeManager.DestroyWhenStopped`等Stopped才Destroy对象。注册0不等于组件/场景已清完，因此捕获工具同时要求Runtime实例为空。沿现有机制等待，不增加业务生命周期镜像。

后续每次开跑/换档/完整重启应先执行既有短检：当前帧推进、视口、后台配置、画面可解码、输入实际生效及真实射线。CLI反射能返回不代表游戏帧在推进。保护工具默认不访问Unity；只有M持租约使用--capture才执行已授权正常停用。最终恢复仍需在结束时按本目录PLAN的顺序执行并独立核对，本页捕获通过不代表恢复已完成。
