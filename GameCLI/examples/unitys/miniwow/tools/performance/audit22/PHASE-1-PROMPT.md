请在 D:/sv_client/game-cli/GameCLI 直接执行 Miniwow 第一阶段 Game 层正式性能优化，目标工程为 examples/unitys/miniwow/client。授权修改本阶段相关 Game 代码、资源归属与引用、项目自有分包配置、必要生成器及输入、测试工具和文档。请自主完成实施、隔离复测和独立验收，不要只输出计划，不启动章节开发或第二阶段。

先读 examples/unitys/miniwow/tools/performance/audit22/PHASE-1-GAME.md，完整执行其中 A1～A6、基线和验收要求。结合 STATUS-16.md、原始报告及工具核对当前工作区。旧 NEXT.md 和 CACHE-NEXT.md 仅参考测试用例，以本提示词和新计划为准。按三层 AGENTS.md、Miniwow Skill、DEVELOPMENT-WORKFLOW.md 及 Oathx 开发规范完成源码学习、漂移检查和实际接口核对。使用最新版 pwsh.exe。

冻结当前 Oathx 框架，保留两端已有修改和未跟踪文件，不改 LocalPackages、development 或 PackageCache。先处理资源分层与循环依赖，再处理 UI 持有和归还、旅店医院与税务预约查询、英雄生命值计算、任务事件索引和建筑服务配置索引。只修 Game 层问题，确认属于框架的缺陷保留最小复现移交第二阶段，继续其余独立工作。禁止绕过依赖检查、改变画质、玩法、数值、存档语义和界面动态表现。不要实施异步数据库写入或配置二进制化。

保护个人存档和当前 Editor。按项目规则核验备份、哈希与实际选库，只在全新隔离工程和独立命名空间用合法检查点副本测试。Unity 单操作者，使用 Windows x64 Mono 非开发包，不启用 PlayerConnection，不修改防火墙，不跑 Android 真机。不得覆盖他人工作、提交或推送 Git。

分批保存配对证据。若旧依赖图阻断构建，保留失败证据，以 A1 后首个可运行版本作为后续业务优化的对照，单列分包验证。完成英雄和布阵 30、100 轮开关，最终候选主城连续运行至少 30 分钟。按工作流安排独立只读验收，核对功能、UI、时序、资源、账本和性能。交付基线 A、逐项前后数据、变更清单、原始证据路径及框架遗留问题。未验证项明确标注，完成第一阶段后停止。
