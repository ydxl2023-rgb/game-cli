# 页面加载失败回调：最终审查

日期：2026-12-09。实施者：独立上下文 subagent `fix_widget_failure_callbacks`。最终审查者：父 agent `/root`。

结论：**本次局部修复审查通过，无阻塞问题。** 仅修改 HomeSystem.cs、TaskSystem.cs，处理 UI 打开完成回调收到无效 Widget 的路径。

## 最终行为

- Home 主页面或开场页面回调收到无效 Widget：记录英文错误，通过现有 `XPluginUtility.PostEvent(new ReturnToLogin { failed = true })` 请求返回登录。失败分支不访问页面、实体或 Runtime，不继续初始化，也不发送 HomeReady。
- Home 成功初始化仍按原顺序执行；没有增加对子页面的就绪聚合状态。
- 任务提示页无效时只记录错误，保留 announcements 队列；任务进度和保存继续沿原逻辑执行。
- 后续有新的完成提示、且任务提示页尚未打开时，先入队，再通过现有 OpenWidget 发起打开；框架合并在途请求，成功回调排空当前队列。页面已经打开时继续即时 Show。
- 沿用现有停用时清空队列与 CloseWidget 取消加载的行为；没有新增状态字段、计时器、版本号、循环重试或通用错误框架。

## 独立审查依据

审读两个文件的完整差异，确认成功分支主体与调用顺序保持一致，失败返回采用排队事件，未在当前回调内直接卸载业务系统。

核对实际 UISystem 的 OpenWidget、LoadAsyncWidget(Type)、CloseWidget(Type/Type[]) 和 TryGetWidget：打开失败允许 callback(null)；loadingMap 按请求对象身份去重和过滤迟到回调，关闭先移除请求所有权。无需在业务系统重复维护同一取消状态。

核对实际 MasterSystem.OnReturnToLogin/Unload 和 HomeSystem.UninstallHome：返回登录的既有入口承担系统卸载；Home 原有关闭页面、停止初始化、关闭会话及释放 Runtime 的路径继续使用。此部分为源码核对，本次没有在原生运行场景中注入失败后完整重演登录返回。

## 最终验证

| 验证 | 结果 | 证据 |
| --- | --- | --- |
| 全项目代码规范 | passed，220 个手写文件，0 error、原有 10 review | .ai-debug/widget-failure-review-20261209/verify-code.json |
| 全项目架构规则 | passed，0 issue | .ai-debug/widget-failure-review-20261209/verify-architecture.json |
| 当前源码与报告来源 | 两项静态报告全部 sources 哈希匹配；11 个提取方法/类哈希全部匹配 | 两项报告；实施目录 source-methods.json |
| 审查者独立复跑 | 16/16 检查通过 | .ai-debug/widget-failure-review-20261209/harness-independent.txt |
| 实际 Unity 编译 | completed，isCompiling=false，2026-12-09 12:14:58 中国时间 | 实施目录 unity-compile.json |
| Unity Console | error totalCount=0 | 实施目录 unity-console-errors.json |
| Git 差异检查 | 无空白错误 | git diff --check |

实施目录为 `examples/unitys/miniwow/.ai-debug/widget-failure-20261209-121206/`，保存 IMPLEMENTATION.md、final.diff、final-source-hashes.json、source-methods.json 和原始验证输出。以上 `.ai-debug` 路径均相对于 Miniwow 目录。

隔离检查提取当前真实 Home 回调、Task 的回调/OnProgress/UninstallTasks、UISystem 打开/加载/关闭/查询，以及真实 XPluginUtility 队列代码；页面创建、实体、Unity 对象等外部边界使用窄替身。没有调用原生 UI 或持久化，没有修改用户存档。

覆盖的 16 项包括：两个 Home 空回调只记录并排队返回、没有 HomeReady；正常 Home/开场调用顺序；任务空回调不丢队列且业务保存继续；同步恢复与异步恢复；多个提示共用在途请求且各播放一次；已打开页面即时提示；停用清空并取消；旧请求迟到不能创建页面或消费替代请求。

最终修改文件 SHA256：

```text
HomeSystem.cs BB09F1A329C893DD8DF8FFB65EC4C76718BA39F3F9817583E8FD6CEBFB4397E4
TaskSystem.cs C52603F675941C33954C341A129F0007DD302FC175CB411667FAB69E77FF2CF1
```

## 范围边界

本次处理框架已经回调的无效 Widget。底层资源错误若根本不触发完成回调，仍属于原有资源加载错误契约的独立问题，本次没有通过新增超时或重试机制覆盖它。

任务提示页失败后，在后续新的完成提示到来时恢复打开；没有后台定时重试，退出系统仍按原生命周期清空提示。日志只报告本次加载失败，不伪造展示成功。

参考源码漂移仍为 stale；已核对相关实际方法，没有刷新无关参考基线。未执行完整原生 UI 交互回归或真机验收，未重新评估整体 7.3/10 初始评分。本次仅完成初始审查第二项的上述局部修复。
