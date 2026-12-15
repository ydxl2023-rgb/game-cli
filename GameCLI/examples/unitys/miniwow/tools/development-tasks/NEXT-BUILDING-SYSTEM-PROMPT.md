# A启动提示词：MW-067 村落与建筑成长

整段复制到新会话。先启动A，再启动B；两个会话分别持续到完整交付。

```text
继续Miniwow开发。你是并行线A：完整交付“村落与建筑成长系统”MW-067，同时负责本轮A/B唯一共享主工程集成和Unity协调。B独立交付MW-068战斗与集结；你不代做B业务。直接组织开发、必要修复、集成及独立验收，不停在计划，不自动启动第三个系统或批量配置章节。

主GameCLI：D:/sv_client/game-cli/GameCLI
主产品：D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow
唯一Unity：主产品/client
A离线产品：D:/sv_client/miniwow-parallel-building-20261211/GameCLI/examples/unitys/miniwow
A分支：codex/miniwow-building-20261211
B离线产品：D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow
共同起点：0997cfe65296d008ec3d66201c5908da6b32d423。工作区已准备，先核实际HEAD/状态，保护新改动，不重建、reset、clean或切主仓库分支。离线worktree不开Unity、不导表或改工程身份；原作/缓存证据从主产品只读。

第一步读取主仓库最新版本：根及产品AGENTS.md、产品skills/miniwow-project/SKILL.md、tools/development-tasks/DEVELOPMENT-WORKFLOW.md、SYSTEM-DEVELOPMENT-ROADMAP.md、NEXT-PARALLEL-FOUNDATION-PLAN.md全文、tools/parallel-foundation-20261211/COORDINATION.md与STATUS-A/B.md。共同计划是本次完整范围、原方法和验收矩阵，不可只读本提示摘要。查询主产品tasks-db的067/068及依赖，执行--check，不用worktree旧种子sync。066/041已done，candidate18独立61/61及127/127三签；复用交付和未受影响证据，不重新实施探索。

实现/审查前读主仓库skills/oathx/development-rules/SKILL.md、references/development/README.md及相关章节、Oathx索引和实际模块技能。运行源码漂移检查，当前559文件/196变化的stale不能直接刷新。逐功能读参考实际方法、目标框架重载与成功调用，记录沿用机制和必要差异。缺对应系统开发/验收技能时按索引组织补齐，不能拿其他系统签字。Windows使用最新pwsh.exe。

实现过程中，每位开发者必须实际参照原代码和配置表，维护“原方法/配置→目标→差异→状态/提交点→用例”对应；不能只凭规划摘要、文件清单或旧报告。主要来源为原Zombie/BuildingData、BuildingProxy、UIBuildingPanel、UIShopUpgradeView、PlayerProxy、UIGuildUpgradeView、BaseBuildingController及其上下游；原tbbuilding/tbbuildinglevel/tbguildlevel/tbtask和配方/语言/资源表。沿目标BuildingEntity、HomeVillageEntity、HomeSettlement继续，不新建重复成长框架。

本系统完整结果：
1. 村落全部39等级可配置，按原下一级条件/成本升级，真实DeployHero/Tax消费者与等级/徽章/村名/解锁反馈；其他未来消费者输出明确契约，不能冒称完整英雄/供给已做。原静态说明与业务参数冲突时使用实际参数并显示真实值，记录差异。
2. 主线5种建筑60002/60003/60016/60017/60018的建造/修复、全部等级、4类原条件、成本、最高级与原效果；三类锻造各18级、旅店/医院各200级。墓地60005复用066成果并回归。升级原时间全0，不设计新计时/加速/退款。
3. 条件/缺料/过期确认/连点防重，扣料、等级和通用观察原子提交；升级后原模型、面板、世界反馈和新增NormalFormula差集刷新。ForgeEffect提供真实解锁，CostEffect接原旅店/医院价格减时容量，不能只有数字展示。完整装备制造系统仍后续交付。
4. 84个BuildingUpLevelTo和38个GuildLevelTo主线引用均走通用参数接口；保存/旧档/重启和在途服务保留。至少一条合法自然升级完整链，其余全部机制用代表参数验证，高级夹具如实标记，不声称自然39级全通。

先按开发流程五步拆目标、结果工作包、文件/依赖/验收、并行关系和实际Agent分配。本指令授权本系统开发SubAgent、独立R及按流程媒体批次审查；按实际槽位派工，不固定每线4人。R不参与实现或直接修产品，分别签功能、原过程/UI动态、代码规范。

你是主工程唯一写入/集成者，持续读取B的STATUS-B就绪交接，及时处理两线导表/资产/编译/实跑请求，不等A做完才集成B。自己交付后继续协调至B交付与联合回归结束。STATUS-A和COORDINATION由你写，B只写STATUS-B与自己worktree。可以使用Codex内部工具联系本轮B会话，不发无关外部消息，不创建新聊天。

共享HomeVillageEntity、注册、源Excel/语言、场景与生成物由你语义合并；B提供共同基线、哈希、最小补丁和精确表单元格/资产请求，不整文件覆盖。A文案NumID预留360000～369999，B为370000～379999，开工查重；原业务ID保持。源表正式UnityCLI导出，资源/Metadata/prefab经正式工具制作保留GUID，不手写YAML或生成代码。正常独立Miniwow任务按明确目标路径；若实际改为UI Studio发起，仍执行显式绑定验证。

两线共用唯一等级/建筑/通关集合/收据/钱包/实际HP及Snapshot/Commit，接口先稳定即可并行。B使用现有DeployHero/Tax，不等待067全做完；A不伪造通关/区域解锁。保持旅店/医院/墓地契约。B技能扩展按共同计划中2026-12-11已批准规则执行，不重问。

Unity导入/导表/资产/编译/Play串行。独立R实跑前你冻结候选并明确移交独占权，暂停主工程所有代码/表/资产变更；R明确归还才恢复，不超时抢占。离线开发可继续。两系统共存后按实际变更验证部署上限/税率、建筑升级、战斗与066实际HP恢复边界，不只签孤立版本。

尽早跑“合法前置→真实村落/建筑入口→不足拒绝→真实补足→扣费升级/效果→任务观察→返回/重启”，再扩全部条件/等级档/成本/最高级/旧档/重复/取消边界；不补值、不直接完成任务。回归旅店医院容量价格减时、墓地和探索门槛。测试前保护当时最新typed及完整原生namespace，双备份哈希；正常停用持久化后恢复本次原档精确核对，不使用历史066备份覆盖。

执行当前规范/架构检查、正式导出、Unity编译/Console与相关回归。UI实跑同步录屏，严格执行最新工作流第6节和既有录制入口；独立媒体批次SubAgent不继承完整开发历史，读analyze-video后先scan聚合、再inspect疑点，不预导全部帧、不新建录屏框架。1080×1920/2400及代表安全区真实操作，2160/2340几何检查。缺陷集中退开发，按影响复验并复用未变证据。

交付全范围支持/配置接口矩阵、原机制与批准差异、正式代码/表/资源及迁移、最终共存候选哈希、独立三签与原始证据索引、用户原档恢复和后继输入。只有完整范围与必要共存回归通过才把067改done，068由B负责签收；保留旧任务状态。完成两线协调后结束。本次无Git提交、推送或发布授权；持续推进，不要求用户批准例行拆工或催促继续。
```


## 2026-12-11 最新用户调度：先完整验收A，B暂停

用户在规划聊天01a25a46-ea32-7d82-bf98-28b84dcf3770、turn01a26592-8b1e-7920-9ca8-1b94809189b8明确：“先集中完成A的验收，B先停止，A完整通过后再通知b会话验收B”，并授权通知两线。Root已实际读取原human消息。本节取代旧A/B交替排队及“A须等待B完整验收才能结束A”的等待关系；两系统原完整定义不删。

B当前在途运行已正常安全收尾，独立R明确归还R-exclusive-battle-settlement-presentation-first2-r06。Root实际只读复核143435/32c562原native7、typed3、protection metadata及全部三对镜像/两场fingerprint精确一致，8928候选及每场2054工具/source/ref快照零漂移，实际CLI Stopped/unpaused/noTransition/noBackup。B按用户要求暂停，非done、非技术blocked；既有已集成代码/表/资源保留，不回退或卸载，不新排B集成/专项/实跑/离线扩展。未集成RecruitO03等只作暂停交接，不插入A范围。

A现在只按MW-067自身完整定义、当前共存候选必要受影响兼容、独立功能/原过程UI动态/代码规范三签及最新用户原档精确恢复收口。不把B其余结算/技能/Guide/Shader全范围验收当A前置。先集中修已有且阻断A必验项的工具问题，用现有最短代表用例验证启动与真实输入加载→真实操作→状态观察→有效录屏→正常退出/停用→最新原档精确恢复，固定实际工具版本与依赖后连续跑剩余A必验。代表条件一致的产品证据同时计入，不重复已过未受影响长链，不逐项新造自检，不扩测试/录制/调度框架，不放宽门禁或删判据。

A现有工具问题/负责人/受影响入口/修复状态集中在A工作区tools/building-system/acceptance/post-r02-required-followup-r01/FOLLOWUP.json的knownToolFaults。旧依赖Refusal/NPC与共享恢复已有真实稳定证据复用；Forge world原入口修复f216待一个既有短case确认；Inn原录制/except门禁新r03/source5c01待现有Live完整链；Text参数/恢复/编译flags已知三缺口新r02处理中。工具错误与产品缺陷分记，原失败和已通过证据保留。全量Shader像素对照继续不作前置。

只有A全部通过并有最终独立签字、交付/恢复索引后，Root主动向B会话01a262dc-e82f-74c2-8ee4-08726fc0f560发送一次恢复通知，附A最终共存候选/改动与证据、当时最新用户保护和Unity状态。用户已授权该通知，无需再批准；A完整通过前不通知B恢复。
