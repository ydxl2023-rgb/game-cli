# UI 请求入口与公共展示职责：最终审查

日期：2026-12-09。实施者：独立上下文 subagent `unify_ui_intent_routes`。最终审查者：父 agent `/root`。

结论：**本轮审查通过，无阻断问题。** 修改 10 个既有 C# 文件和 3 份规范资料，没有新增运行时文件或框架机制。初始审查第五项按本次修正后的要求关闭；不代表其他全部 UI 行为已作完整审计。

## 实际变化

- 招募世界气泡通过 Send 发送 ReqHomeRecruit，由 HomeSystem 独立回调转交原 RecruitOpenRequested，保持配置中的 buildingId 和同步时序。没有复用包含其他条件与路由的 OnResidentVisit。
- ConsumablePagePresentation 用两个覆盖式 Action 回调报告当前显示的 guideId、buildingId 和 expectedLevel，不再直接派发 ContextGuideRequested 或 HomeBuildingUpgradeRequested。
- UIHospital、UIInn 在 Bind 连接具名回调，通过自己的 Send 发送所属主 UI 文件定义的升级/前往请求；System 具名订阅并转交原领域事件。现有升级事务、导航和反馈所有者不变，不以查询当前配置替换已显示载荷。
- 两页只在传入 VM 与当前 VM 身份一致时清除组件回调，然后沿用 base.Unref；其他 VM 的解绑不影响当前页面。组件原有 Awake/OnDestroy 按钮监听保持，不增加 listener 叠加、绑定标记或重复关闭管理。
- 开场影片结束、确认跳过，以及招募影片结束三处请求改用 Widget.Post，保留排队行为，由现有 DispatchRequest 自动登记实际 Widget 类型的 sourceKey。按钮返回发送端接受结果，不将其当作业务成功。

## createdFrame 要求修正

本次讨论确认该字段当前没有实际用途，实施方案取消强制补齐要求。Miniwow 的 UIRequestEvent 完整源码未改，没有加入字段、过期判断、去重或超时机制。

共享 development-rules 已取消 createdFrame 强制句，CONFIRMED-CONVENTIONS 记录本次决定及人工检查入口，SYSTEMS 区分 development 参考实现的历史字段与当前要求。参考工程和其他产品已有字段保持，历史报告保留其当时结论，本记录修正初始第五项将该字段缺失列作必须处理问题的判断。

## 独立审查与参考机制

沿用目标 UIWidget.Send/Post → DispatchRequest → GameUISender → XPluginUtility 的实际方法，Send 同步、Post 排队。参考 Blacksmith 的 Widget 请求 → System 转交领域事件模式；产品必要差异是医院/旅店通过共用展示组件报告当前显示的参数，回调由各 Widget 持有，System 不接管 VM 或按钮委托。

父 agent 审查完整最终 diff，并独立对照 26 项源码：公共组件的 Awake/OnDestroy、投影及效果方法，气泡 Bind/场景与实体绑定/LateUpdate，旅店投影、列表、RefreshTimers、UpdateMeals，医院投影、治疗和生产，以及原居民入口与气泡打开回调均未改变。组件已无业务事件派发，UIRequestEvent 未变。

目标 Ref 对相同 VM 不重复 Bind；非缓存页关闭先 Unref 再销毁，Unref 仅对匹配 VM 清除绑定。新增回调与此契约配合，没有新增代次、生命周期镜像或缓存。sourceKey 由实际发送 Widget 登记，领域通知仍保留原业务事件身份。

## 最终验证

以下证据路径相对 `examples/unitys/miniwow/`。实施目录：`.ai-debug/ui-intent-routes-20261209/`；父审查目录：`.ai-debug/ui-intent-review-20261209/`。

| 检查 | 实际结果与证据 |
| --- | --- |
| 父审查源码对照 | 26 项通过；父审查 source-comparison.json |
| 父审查独立复跑路由夹具 | 36 项通过；父审查 routes-independent.json |
| 全项目规范检查 | passed，220 个手写文件，0 error、原有 10 review；verify-code-final.json，oathx-code/13 |
| 全项目架构检查 | passed，271 个来源、12 个 System，0 issue；verify-architecture-final.json |
| 最终来源核对 | 两份报告全部 220/271 个来源及夹具 14 个来源 SHA256 匹配；父审查 final-evidence-audit.json |
| 实际 Unity 编译 | completed，isCompiling=false，2026-12-09 15:22:23 中国时间；compile-final.json |
| Unity Console | 最终及父审查独立查询均为 error totalCount=0；console-errors-final.json、父审查 unity-console.json |
| Git 差异检查 | git diff --check 通过 |

夹具使用完整真实 UIWidget 源码、真实 UIRequestEvent，以及提取的 GameUISender、XPluginUtility 队列、页面 Bind/Unref/按钮和 System 转交方法。覆盖请求来源、显示参数、同步转交、每次新建请求、重复 Ref、无关 VM 解绑、匹配解绑、重新绑定、发送器缺失、发送接受与业务完成的区别，以及三处 Post 的来源和 FIFO 顺序。

Unity/Metadata/VM 边界与 System 订阅装配使用明确替身；不是实际 RuntimeSystem 重复激活验收，也不是原生完整页面点击、影片播放或退出重登测试。没有访问用户 PlayerPrefs，没有修改 VM 绑定、Prefab、场景、配置、存档或框架包。代码/架构静态检查对动态分派、反射、接口间接调用和非默认预处理分支仍有覆盖限制。

## 简单性与开销

新增两种按钮回调在页面绑定时赋值，操作时创建强类型 UI 请求并同步转交现有领域事件。相比原直接派发，每次该类操作多一个 UI 请求对象；没有逐帧新增工作、快照、定时器、通用 DTO 或事件总线。主要收益是职责和来源明确，不宣称减少全部操作分配或测得帧率提升。

参考漂移检查仍为 stale，已核对本轮实际方法，没有刷新参考基线。未作 Profiler、真机或完整视觉验收。整体初始评分不自动重评；大类职责整理与数量单位文案仍为后续独立问题。
