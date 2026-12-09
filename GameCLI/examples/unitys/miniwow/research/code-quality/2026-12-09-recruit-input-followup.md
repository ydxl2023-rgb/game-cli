# 招募世界气泡输入整理：最终审查

日期：2026-12-09。实施者：独立上下文 subagent `separate_recruit_bubble_inputs`。最终审查者：父 agent `/root`。

结论：**本轮审查通过，无阻断问题。** 仅修改 HomeSystem.cs 和 UIHomeRecruitEntry.cs 两个既有源码文件，38 行新增、8 行删除。结合上一阶段，初始审查第四项列出的四个 Widget 共 11 处全局实体查询已移除；不代表其他全部 Widget 已完成依赖审计。

## 实际变化与职责

- HomeSystem.OnRecruitEntryOpened 在有效 Widget 回调中获取 HomeEntity、TaskCollectionEntity、RecruitEntity，调用 BindEntities，然后沿用 HomeRuntime.BindRecruitEntry 绑定场景。
- UIHomeRecruitEntry 新增三个私有实体引用；每帧直接读取当前实体状态。引用不是业务状态副本，村庄替换其内部存档状态后仍通过 home.village 读取当前数据。
- LateUpdate 仅删除原有三行 QueryEntity，场景交互门禁、显隐判断、屏幕深度判断、相机选择和位置投影均保持原文。CanShowRecruitWorldEntry 和 CanShowWorldEntry 的业务规则仍归实体。
- Bind、BindScene 和五个点击相关方法主体均未变；点击发送契约留待后续独立处理。
- 没有新增快照、逐帧请求、DTO、版本计数、计时器或同步缓存，没有修改 VM、Prefab、场景、配置、存档及框架包。

## 生命周期与参考依据

已核对 development HomeSystem.Refresh → UIHome.Invalidate 的显式实体输入机制。产品差异是世界气泡需要在 LateUpdate 跟随场景，因此在打开时绑定三个已有实体引用，随后持续投影，不增加每帧 System 请求。

GamePlugin.InstallEntities 在插件启动创建实体，UninstallEntities 只在整个插件退出时销毁；当前业务源码未发现这些实体的运行时替换入口。Home 退出先立即关闭包括招募气泡在内的所属页面，再销毁 HomeRuntime。UIHomeRecruitEntry 声明 cacheWidget:false；目标 UISystem.FinalizeCloseWidget 对非缓存页先 Unref 再 Destroy，UIWidget.ReleaseBinding 清空 vm。旧页因此在原 LateUpdate 的 vm 门禁处停止，新页的打开回调重新提供实体与场景。

基于以上实际契约，没有增加 Unref 清引用、代次标记或另一套关闭管理。框架 loadingMap 对关闭后的在途加载保留已有取消所有权。参考源码漂移检查仍为 stale，本轮已核对相关实际方法，没有刷新基线。

## 最终验证

证据路径相对 `examples/unitys/miniwow/`。实施目录为 `.ai-debug/recruit-bubble-inputs-20261209/`，父审查目录为 `.ai-debug/recruit-input-review-20261209/`。

| 检查 | 结果与证据 |
| --- | --- |
| 独立源码对照 | 15 项通过；完整 LateUpdate、绑定、点击方法及未改领域/场景文件已对照 HEAD；父审查 source-comparison.json |
| 独立复跑源码与生命周期契约 | prepare.py 的 18 项通过；实施目录 source-contract-checks.json |
| 独立复跑源关联行为检查 | 21 项通过；父审查 harness-independent.txt |
| 全项目代码规范 | passed，220 个手写文件，0 error、原有 10 review；verify-code-final.json，oathx-code/13 |
| 全项目架构规则 | passed，271 个来源、12 个 System，0 issue；verify-architecture-final.json |
| 最终来源核对 | 两份检查报告的 220/271 个来源及夹具 14 个来源 SHA256 全部匹配；父审查 final-evidence-audit.json |
| 实际 Unity 编译 | completed，isCompiling=false；2026-12-09 13:24:04 中国时间，unity-compile-final.json |
| Unity Console | 最终查询及父审查独立查询均为 error totalCount=0；unity-console-errors-final.json、父审查 unity-console.json |
| Git 差异检查 | git diff --check 通过 |

行为夹具源链接完整 UIHomeRecruitEntry，并提取真实 OnRecruitEntryOpened 和 BindRecruitEntry 方法。覆盖当前输入引用、三个实体状态变化后无需重绑、原 resident 参数划分、交互门禁、镜头后方显隐、坐标变化、Overlay/Camera 相机参数、逐帧不再查询管理器、VM 释放后停止投影及新页重新绑定。

夹具的 Unity、VM、业务实体规则使用明确替身，框架关闭顺序通过实际源码核对，VM 清空在行为夹具中模拟。它不是完整原生 UI 点击、真实退出重登或招募玩法验收；没有读取或修改用户 PlayerPrefs。首轮 verify-code.json 的成员排列错误已修正，最终结论使用最终源码对应的 -final 报告。

## 性能与范围

本轮逐帧路径没有新增对象创建，减少三次全局实体查询。没有进行 Profiler 或真机分配采样，不将隔离夹具或源码对照表述为整个投影调用链绝对零 GC，也不宣称测得帧率提升。

本轮关闭的是初始第四项的已列依赖问题。UIRequestEvent 的 createdFrame、点击发送旁路及大类职责整理仍为后续独立问题；初始整体评分不自动重评。
