# 第一阶段优化开发提示词

> 历史参考。下文的测试场景及预算可复用，范围与授权已由两阶段计划替代。请使用[第一阶段新会话提示词](PHASE-1-PROMPT.md)，本阶段冻结 Oathx 框架。

请在 D:/sv_client/game-cli/GameCLI 对 examples/unitys/miniwow/client 开展第一阶段正式性能优化。授权修改本阶段相关业务源码、同步生成器、必要测试和文档，自行完成设计、实施、隔离复测和独立复核。不启动章节工单，不做 Android 真机测试，不提交或推送，不覆盖现有未提交工作。用最新 PowerShell 7。Unity 由唯一操作者管理，保留我的现有 Editor。不要启动带 PlayerConnection 的新 Development Player，不要弹防火墙授权提示或改防火墙规则。

先读三层 AGENTS.md、Miniwow 项目 Skill、当前开发工作流、skills/oathx/SKILL.md、development-rules 及 core、entity、widget、widget-extension、sql 模块，development 源码学习入口及相关章节。执行漂移检查，读实际参考方法、目标重载及成功调用方，记录机制和必要差异。核对 HEAD、工作区和 tools/performance/audit22/core/delta.json。先读 tools/performance/audit22 下总报告、问题表、独立复核、sql、framework、ui 子报告及 core/data/t113 的 idlegc30、idlecpu30、idleparents 和实际场景输入。原始证据在 C:/MWPerf22、D:/mwperf22，仅限本地，不覆盖旧轮。按 tools/sqlite-save、save-memory、save-db 最新规则，核对原生注册表两份完整备份和 SHA-256、正式库及其副文件和隔离标志。只在全新隔离项目、独立 company、全新绝对目录和经源日志与哈希验证的合法检查点副本测试。正式 Player 不识别 MINIWOW_SAVE_DIR，测试前先证明选库正确，不能用正式会话迁移。SQLite 源库按工具双备份并按外部哈希恢复。前后核对个人档。不得造数据、调时间、加资源或改进度。

本阶段仅处理主城旅店、医院、税务与交易预约判断中的重复读取。当前第 113 章带签到遮挡的 295 个诊断区间内，HomeInnRuntime.Tick 触发 8555 次 CaptureHospitalVisits，HomeHospitalRuntime.IsBusy 和旅店合计 17995 次 CapturePendingTaxes，合计同窗口全部调用者触发 TaxEntity.IsPending 1470400 次。确认当前行号和场景，重新采无遮挡基线。沿 HomeVillageRuntime.Tick、RetireRoutes、HomeScene.ShowVillage、HomeOpeningScene.ShowVillage 排查调用顺序，重点读 HomeInnRuntime.cs:56–76、HomeHospitalRuntime.cs:51–77/205–215、HomeVillageEntity.Dungeon.cs:89、.Hospital.cs:17、.Inn.cs:17、BlacksmithEntity.cs:437、TaxEntity.IsPending 及所有同帧写入与事件回调。

1. 保留 Entity 权威。只问单个英雄是否占用、是否有待交税、是否有预约时，由拥有者提供等价零分配标量读取。不能将可变状态、SQL 行或活动候选暴露给调用方。保留原判断顺序、短路、缺失语义、税单多条并存、取消与恢复。若确需索引，先证明更新边界和成本。不得在 Tick 顶部缓存本帧可能被同步事件改变的旧值。
2. 必须遍历时按原顺序读取，避免为内层判断复制整张表。核对 UI 投影脱离性、枚举时重入、候选写隔离以及中途提交和失败路径。避免不必要的闭包、Any、ToArray、ToDictionary、空集合和重复排序。保留每个原业务节点、NPC 到达和等待、飞币、治疗结算、派遣、税务、任务观察时机、持久化和回滚语义。不得降低画质、减少角色、降更新频率、改动画、关闭系统、绕过付款或使用强制 GC 掩盖增长。
3. 本阶段不改 SQLite 持久策略、表结构、全局事件机制、生命周期策略、UI 缓存、英雄数值及资源包。单列后续候选。所有正式变更都要能解释具体调用路径和可观察语义。

同机、同档哈希、同构建、同焦点与弹窗状态复测。第 1、10、41、113 章分段，确认签到及首充遮罩已关闭、主城可操作、真实移动被接受。独立测待机、往返移动、治疗与住宿、预约交易、回程交税、派遣、取消、任务收据、重复受理和完整重启，涵盖无记录、多记录及失败回滚。保存输入、编译结果、原始逐帧表、调用及字节统计、账本差异、长帧和恢复证据。区分 Release 墙钟、诊断插桩、离线微基准，不把 Unity Mono 返回的 0 当成零分配。可使用本地不联网的 Mono 回调做独立诊断，先验证分配哨兵。前后至少三组匹配窗口，剔除条件与全部异常同时列出。

验收要求为热标量读取 0 B，旅店/医院每英雄内层循环不再生成税单或住院全表，IsPending 次数从逐人全扫降到与状态变更相关的量级。将同条件主城自身分配下降 25% 作为首轮实验目标，未达到要给出剩余热点和证据，不能以调整输入或范围过关。比较 CPU Self、调用次数、每帧字节、P50/P95/P99、最大值、GC、订阅、内存、DB 写入和每笔资产收据；排查尾帧退化。至少 30 分钟正常运行和代表页面 30 次开关。由另一名只读复核者复算数据、独立验收功能 UI 和动态时序，缺陷退回实施。交付源码差异、实际运行证据、适用边界、风险与下一步，明确每项通过或未验证，不用口头承诺替代证据。
