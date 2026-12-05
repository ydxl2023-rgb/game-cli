# 逻辑世界与渲染世界生命周期拆分

状态：self-tested。范围：rpg3x 本地 Home 世界，2026-12-04。

## 职责与调用

- HomeSystem 继续只持有 HomeWorld。
- PlayWorld 保留旧 XFightLogic 的 Load / Ready / Fight / Dead / Reset / Over。删除四个加载标志，只判断 ILogicWorld 与 IRenderWorld 是否 Ready。
- ILogicWorld / HomeLogicWorld：Created → Initializing → Ready → Running ↔ Paused → Stopped。构造只保存配置，Start 安装导航、Runtime、Actor 并发布初始帧，Run 才启用固定步推进。纯 C#，不依赖 Unity 或渲染。
- IRenderWorld / HomeRenderWorld：Created → Loading → Ready → Running → Unloading → Closed；加载失败先 Failed 再清理。Pause 回到 Ready 保留资源。场景、控件、角色视图、模型/动画依赖校验、摄像机恢复与卸载归渲染侧。
- XFightRenderer 是底层帧消费者，不再实现整个渲染世界接口。

HomeWorld 准备持久英雄并进入 Load；调用渲染侧 Load。由于当前导航资产绑定于场景，渲染加载后通过回调交出 GridMap 纯数据；HomeWorld 构造逻辑世界、订阅帧、调用 Start。初始帧创建角色表现，渲染校验模型和动画控制器后 Ready。下一次组合世界更新检测双方 Ready，Home 调用 Run 同时启动两侧，再绑定手动输入。

Fight 退出先释放操作绑定，随后暂停两侧；Over 不代表销毁。进入 Fight 时任一侧启动失败会回滚已启动侧和输入绑定。Close 释放逻辑并让最后的 Despawn 帧到达渲染，随后请求异步卸载；等待 render.closed 后才发出 HomeWorld.closed。加载中关闭等待在途请求完成后卸载，不复活已关闭世界。

## 参考与差异

参考只读旧工程 programmer/code/Scripts/Game/Fight/XFightLogic.lua 的 InitStateMachine、OnLoadUpdate、Run 与 Destroy，沿用玩法状态、准备完成后运行、销毁独立。按用户最新分层要求，不继续把四个资源门槛放在玩法状态机。渲染准备当前为本地串行加载/依赖校验，不虚构旧特效预加载缓存。

使用目标 Core/XActionStateMachine 现有普通类机制；HomeLogicWorld 用明确的状态转移与定点 Update，无 Core/Unity 程序集依赖。development 漂移检查 current（559 文件），沿用配置表场景路径与框架 RuntimeSystem 更新入口。场景绑定 GUID、资源布局、摇杆直移规则未改变。

## 验收与限制

证据位于 runs/20261204-world-lifecycles：逻辑独立 .NET 测试 42 项；真实 PlayWorld + XActionStateMachine 的独立组合测试 28 项，子世界为测试替身。代码检查覆盖 Assets/Scripts 手写代码，零 error，保留 7 个原有 review；架构检查零 issue，均为语法静态覆盖，不代表全部运行行为。

Unity 运行回归结果以 unity-result.txt 为准，覆盖真实登录、加载前取消、加载中取消、视觉缺失失败清理、Over 暂停与恢复、摇杆/动画/转向、输入替换、退出重进和地图外围导航。

死亡、重置、结算业务仍是扩展点；未验证 Player 打包、手机或服务端。
