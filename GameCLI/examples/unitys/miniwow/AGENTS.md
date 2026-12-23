# Miniwow 项目约定

## 测试产物与磁盘清理

执行 [GameCLI 清理规则](../../../AGENTS.md#test-output-retention-and-disk-space)。大型测试和构建前、任务结束时检查输出盘，剩余不足 50 GiB 时立即排查。已结束测试的录像、截图、逐帧数据和 JSON/JSONL 原始日志按最后修改时间保留 48 小时。只清理确认属于测试输出的文件，长期保留验收结论、来源、必要摘要及异常定位证据。待验收或未解决问题所需的原始证据延后清理。

记录独立测试工程与性能构建的实际路径，包含工作区外副本。任务或性能验收结束后，核对进程、文件锁、源码差异和同步状态，自动清理已用完的临时工程与构建产物。跳过运行中的工程、用户存档及备份、未同步源码、配置、原始素材、Git 跟踪文件及归属不明的内容。不得穿越目录链接。复查释放空间，记录暂缓项并在下次检查时重查。

## 开发与验收

全项目强制执行[事件订阅生命周期规则](skills/miniwow-project/references/runtime-conventions.md#事件订阅生命周期)。订阅与退订按生命周期配对，派发期间禁止直接或间接修改正在遍历的监听集合。

全项目强制执行[静态配置业务索引规则](skills/miniwow-project/references/runtime-conventions.md#静态配置业务索引)。业务索引统一由 Game 层对应模块建立和维护。禁止在高频查询中反复全表筛选、排序或重建集合。

全项目强制执行[高频事件分发规则](skills/miniwow-project/references/runtime-conventions.md#高频事件分发)。按事件类型和有效状态组织订阅或索引，避免每次通知全量遍历业务对象或复制完整集合。

全项目强制执行[资源分层和依赖检查](skills/miniwow-project/references/runtime-conventions.md#资源分层和依赖检查)。公共包不得反向依赖业务包，禁止资源包循环依赖。涉及分包或跨包引用时核查构建报告。

全项目强制执行[高频数值查询规则](skills/miniwow-project/references/runtime-conventions.md#高频数值查询)。按需计算，统一公式，同一业务处理内复用有效结果。禁止为读取单个数值构建完整业务对象。

全项目强制执行[预加载幂等性](skills/miniwow-project/references/runtime-conventions.md#预加载幂等性)。统一使用 Oathx 公共预加载机制，框架改动须同步到对应维护源并留存核对结果。

Miniwow 全项目强制执行[资源所有权规则](skills/miniwow-project/references/runtime-conventions.md#资源所有权)。取得、共享、预热和归还必须有明确的责任方。用户已授权在确认 UI 资源引用失衡源于 Oathx 后，直接修复框架源码并同步到对应维护源。未确认的原因不得当作框架缺陷处理。

Miniwow 全项目强制执行[高频业务查询规则](skills/miniwow-project/references/runtime-conventions.md#高频业务查询)。单对象判断只读所需字段，禁止复制完整集合再筛选。仅确需独立数据副本时才允许 Capture。开发、审查和验收均适用。

高频业务查询必须避免闭包及不必要的临时对象分配。对大集合的高频重复查询，优先评估由权威数据持有者维护运行时索引。相关业务状态未变化时，禁止反复重建索引或全量扫描。

2026-12-18 用户批准[主线开发验收标准](tools/development-tasks/DEVELOPMENT-WORKFLOW.md)。全量自动检查，按机制代表实测，合法检查点分段复验。开发期不要求同档连续通章。自然经济与成长节奏后期专项处理，Android 真机暂缓。

本文件适用于 miniwow 及其子目录。开始本项目的研究、资源整理、设计或开发前，读取 [miniwow-project Skill](skills/miniwow-project/SKILL.md)，再按任务读取其中的专项资料。

- 继承 [GameCLI 工程约定](../../../AGENTS.md)。本目录的 Skill 只维护产品约定，Oathx 框架规范以共享 Skill 为准。
- 修改 Unity 代码前必须阅读 [development 源码学习文档](../../../skills/oathx/references/development/README.md) 及对应章节，执行源码漂移检查，再核对参考方法与目标框架实现；配置和装配任务必读 CONFIGURATION.md。不得按个人偏好另建已有机制。
- `client/` 是从干净基线建立的独立 Unity 工程，现已接入 Launch 与 Home。研究、文档或规范任务不授权修改客户端。用户明确要求实现某个系统时，即可在该任务范围内开发，无需再次索取相同授权。
- 原包、提取资源、反编译代码是参考资料；实际产品实现、配置和资源导入必须按项目 Skill 的证据与职责规则处理。
- Windows 命令使用最新已安装的 `pwsh.exe`，不使用 `powershell.exe`。
- 后续新手流程与游戏循环开发先查 [开发任务数据库](tools/development-tasks/README.md)：`miniwow_resources.development_tasks` 保存执行状态、依赖和验收条件。按工单 ID 查询当前状态，不把本地种子或历史验收当作最新进度；任务建档不等于已开发或自动授权执行全部任务。
- 用户说“继续开发”时，按[可复用开发流程](tools/development-tasks/DEVELOPMENT-WORKFLOW.md)读取最新进度并自行整理下一批范围；仅对查证后仍无法决定的产品问题提问，随后交付一段可整体复制到新会话的完整提示词。规划、拆工、规范、功能/UI对照和验收由Agent负责，不逐项要求用户确认；该规划请求本身不启动下一批实现。
- 最终功能、界面布局、素材、动效及操作时序须与提供的参考一致；明确批准的本地差异逐项记录。项目名称、技术路径、真实来源及历史验收事实保留，精简背景叙述不改变实现范围或验收标准。
- 本规范不自动授权 Git 提交、推送、模板发布或原作线上服务调用；按当次用户任务执行。

- 配置表默认使用数字 ID，禁止自行添加 TASK_10104、TASK_GUIDE_1000001 等字符串 ID/别名常量。语言表可使用字符串 ID；其他配置表仅在用户明确要求时使用。数字 ID 是稳定配置键，不是数组下标；引用与顺序按原数据保留。
