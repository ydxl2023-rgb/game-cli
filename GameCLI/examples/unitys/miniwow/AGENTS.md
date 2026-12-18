# Miniwow 项目约定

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
