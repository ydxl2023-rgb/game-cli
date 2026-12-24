# 招募英雄表现全部拆分

2026-12-23。用户明确授权一次拆完剩余招募英雄，目标以资源独立和维护方便为主。范围仅为招募英雄表现，建筑、特效、英雄归属和业务规则未改动。

## 交付结果

- 本轮新增 45 个独立 prefab，连同此前 11 个，当前 56 个招募英雄全部采用已有按需加载机制。主英雄 125 不在这 56 个招募英雄中。
- Home 原生依赖从 1127 降到 857，静态 Spine 从 55 降到 10。当前个人进度的隔离副本进入后有 14 个实际 Spine，显示英雄仍为 129、133、143、139；此前同档是 56 个实际 Spine。
- 原有 62 条逻辑角色绑定、Home GUID、此前 11 个 prefab 的字节摘要保持不变。新增 45 个表现的骨骼、材质、动画参数、局部位置/缩放/旋转均与原场景一致。3414 个其他保留场景对象的序列化内容未改变。
- 增加编辑器入口 `Tools/Miniwow/Extract Recruit Visuals`。按当前 RecruitHeroConfig 的非零 ActorID 选择英雄，先校验再拆分；已完成者保留。适用于已经制作好逻辑根的招募英雄，不代替业务配置、导表或语音源资料制作。

## 拆分时补齐的联动

完整场景交叉引用检查发现两类仍直接引用表现实例的消费者，不能只删除原 Visual：

1. 现有 6 个招募英雄 Ghost 组件改为绑定稳定的 ActorShape，在当前 Spine 实例就绪、隐藏和替换时接续。原主英雄 Ghost 保留。原 Ghost shader、实例材质覆盖和 MaterialPropertyBlock 公式不变，不修改死亡或复活业务规则。
2. 57 份英雄点击语音配置改为绑定稳定的 ActorShape，由其检查当前 renderer 的可见性和 Bounds 命中。逐条核对原始 actorId 与全部 AudioClip GUID/顺序；最近距离判断和随机播放机制不变。正式语音和墓地制作工具同步支持独立表现。

ActorShape 使用局部消费者订阅，不依赖 Graveyard；订阅立即交付当前实例，禁用时配对退订。释放通知在 Destroy 实例之前发出，Ghost 先清理自有材质。共享资源仍由既有 XRes/Bundle 机制管理，没有新增全局缓存或资源加载系统。

退出复验还捕获一次“逻辑角色先 Destroy、资源随后完成”的错误：Refresh 因 phase=Stopped 返回 false，被误报为动画资源无效。现在在 XRes 完成后、实例化前检查所有者是否已释放；不会为已释放角色创建表现。原始错误片段保存在 owner-release-failure-evidence.txt。

相对本轮开工，运行时代码实际净增 65 行，涉及 ActorShape、HomeGraveyardGhost、HomeSceneInput；其余运行时代码未改。这些增加对应上述实际联动和退出边界，不把资源拆分描述为零运行时代码改动。

## 来源和验证

沿用 development/目标工程 `XRes.LoadAsync<T>(string, Action<Object>)` 的既有重载和独立资源协程；取消本地协程阻止迟到实例交付，不宣称取消底层请求。ActorEntity.Destroy 的 Stopped 语义、HomeRuntime.ReleaseActors、原 HomeGraveyardGhost.Invalidate/Clear 和 HomeSceneInput.EndPointer 已核实际方法。目标采用 Spine，保留既有逐角色状态机，不引入另一套 Avatar 或加载管理器。

遵循 development-rules、源码学习、Bundle/Avatar、Actor 和 Miniwow 资源所有权/依赖规则。漂移检查仍为 stale：560 文件、211 项变化，未刷新基线。独立 agent 只读审查了订阅/清理、语音身份与顺序、作者先验证后写入，以及退出 guard；未把该静态审查称为另一次独立 Unity 运行验收。

- 新增资产和保留场景对象的全量数据核对通过，见 asset-invariants.json。
- 全 56 个英雄完成加载中取消、首次显示、隐藏、重建、实体身份、渲染归属和命中可见性检查。最终全量运行 666 条断言通过；现有 6 个招募 Ghost 均覆盖绑定和清理，4 个当前拥有英雄使用零生命的隔离测试副本验证原死亡材质，未改正式进度。
- 全量运行收尾的上述退出错误修复后，执行 36 条定向断言，包含未注册的临时 ActorEntity 在加载中 Destroy、零迟到实例、重新绑定原角色、实际回登录再进入。该轮额外捕获 Application.logMessageReceived，新增 error/exception/assert 为 0。没有为几行退出 guard 重跑不受影响的全部英雄。
- Android 目标实际构建 58 个包：56 个表现包和 Town/FirstBattle 两个既有共享包。实际 manifest 与 109 个标签静态图均无循环，见 bundle-dependencies.csv。部分角色仍依赖约 52.8 MB 的传递资源闭包；本轮没有重分既有共享包，也没有做真机资源加载验收。
- 最终 Unity 编译通过，临时驱动移除后的 Console error 为 0。全项目代码检查 passed；架构仍为既有 11 项问题，与上一轮逐项一致，报告保留原规则和覆盖限制。git diff --check 通过。

本轮用于资源和维护验证，没有重新做足以支持结论的性能对照。原始日志中的点击进入耗时仅为单次隔离样本，部分是死亡测试副本或重入；不能作为首次冷加载提速结论，也不包含 Editor 进入 Play 的等待。

## 数据保护和清理

所有 Play 使用隔离存档，路径和各副本必要的 profile.initialized/死亡测试变化记录在 protection.json。正式个人库的逻辑内容、文件 SHA256 和修改时间均与本轮开工一致，见 personal-store-after.json。未恢复或覆盖个人进度。之前批次待复查的前后保护副本继续保留，不因本轮一致就删除。

没有创建独立 Unity 工程。临时构建精确目录为 `D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client/Library/DeferredActorAll/bundles`。构建完成后逐项核对已完成状态、Git 未跟踪、路径、非链接、SHA256 和独占打开检查，保留清单/报告/摘要后删除 59 个构建二进制，释放 53,068,339 字节（50.61 MiB）。完成复查时 C 约 128.32 GiB、D 约 119.11 GiB 可用。

原始日志、测试驱动实际源码、必要异常证据、存档保护副本和来源保留。voice-provenance.json 继承旧源文件时间，属于必要来源而不是过期测试输出。未清理无关 native23 批次。编辑器恢复 Edit Mode、App 场景，保存目录环境变量和后台运行设置已恢复。
