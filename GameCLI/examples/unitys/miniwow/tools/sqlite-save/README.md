# Miniwow 本地存档

## 入口与保护

这是单本地角色的离线产品。现有 Login 进入同一个角色，未提供本地账号切换。在此身份范围内一个库只允许一条 profile。Windows Editor 使用 persistentDataPath/Editor/miniwow.db，Windows Player 和 Android 使用各自 persistentDataPath/miniwow.db。Editor 与 Player 的原生偏好命名空间不同，不能用一个库抢先接管另一端的旧档。不要将测试库复制到正式路径。若增加账号或角色，先实现由真实稳定身份选库和旧档归属检查。

在正式工程首次进入业务后，存档将自动导入。此次测试仅在新目录、独立命名空间和个人档的只读输入副本上运行。保留原三个 PlayerPrefs 键，绝不回写。本人正式档如需恢复，先停止游戏并确认正式库、两个原始镜像及外部哈希。优先在独立新目录还原验证，正式替换需另行授权。不要删除现有数据库强制重导。磁盘备份和恢复工具见 [save-db](../save-db/README.md)。

## 来源和适配

- 来源为工作区 HEAD 3fb3a6684 和任务开始时保留的本地修改。开发任务库只读查询 MW-005 in_progress、020/054/076/077 done、057 planned。本专项不改工单状态，资源库不参与游戏运行。
- [漂移结果](../../outputs/sqlite-save/drift.json) 包含 196 项变化。核对 development 的 XEntitySerialize.GetSerializeFilePath、临时文件替换及 .bak 恢复、SettingsEntity.Save 和 StorageKey.For，以及目标 LocalPackages 的 XPluginManager.FireEvent、XPluginUtility.PostEvent、QueryEntity。共享参考基线未刷新。沿用成员表达式旧键、Entity 权威、持久化目录与发布前验证。FireEvent 在当前调用栈执行，PostEvent 排队。业务观察可能反过来触发写入，必须先提交再通知。
- RPG3X LocalServer 构造 DataBaseService，通过 Run 线程处理已接入的 RPC 请求，停止时等待 worker 结束。DataBaseService 用 SqlDatabase.Open、逐版 Migrate、同一 ISqlSession 参数化 Transaction。Miniwow 复用独立 SQL 包，保持本地同步 UI 交互及原 NPC、动画与结算时点，不安装 LocalServer。见 [包来源](../../client/LocalPackages/com.oathx.sql/README.md)。
- 游戏主线程独占长连接和会话文件锁。事务回调同步，不做网络、等待或 Unity 调用。使用 SQLite DELETE 回滚日志和 FULL 同步，等待写锁最多 100 ms。单写者无需 WAL 检查点线程。工具使用 SQLite 在线备份，可读取已提交的 WAL 视图。主线程仍可能被慢盘及争锁阻塞，忙锁异常向上传播，不自动重放付费业务。

## 模型与升级

[全部村庄根字段及类型](FIELDS.md) 由 mapping.py 从全部分部定义生成，和 [实际绑定](../../client/Assets/Scripts/Systems/Home/Storage/MiniwowStore.Fields.cs) 对应。[嵌套字段合同](contracts.csv) 由 contracts.ps1 反射 JSON.NET 实际合同生成，含村庄与任务可达的 76 种对象和 830 个可读属性。按 Owner、JsonName、Type 递归查看，集合元素按 Type 中的类型继续展开，值对象的实际输出遵循对应转换器。完整 SQL 见 [Create、Upgrade、Import](../../client/Assets/Scripts/Systems/Home/Storage/MiniwowStore.cs)。每个整数沿用原类型，SQLite INTEGER 使用有符号 64 位，回读窄化使用 checked。配置 ID、时间和定点值不经浮点数。嵌套 JSON 数据沿用 DTO 原属性、转换器、可空字段和集合类型。

|对象|主键、约束及读取方式|
|---|---|
|profile|slot 固定为 1，initialized 取 1 正式或 2 隔离。hasVillage 标识村庄是否已创建。opening 对应 HomeOpeningPhase，chapter 对应 chapterId。guides 与 dialogues 保存 guideGroups 和有序 pendingDialogues。attempt 保存最后一次结算身份。|
|village|slot 固定为 1。恢复状态、个人金币、旅店、医院、每日边界等按标量列更新。reportId 为 0 表示无最近战斗。|
|ledger_*|12 个集合，原 id 非空唯一，有数量时另存 amount。按 rowid 还原插入顺序。含道具、建筑、英雄钱包与生命、任务计次、交易及升级收据、战斗记录和雕像。|
|section|25 个复杂域，每个 name 对应模型属性名，version=1。仅序列化有变化的域。英雄成长与技能、装备、医院与旅店、生产、招募、阵容、商店、税收、探索派遣、竞技场、庄园、高塔、签到、首充及其他记录都保留原嵌套业务结构。单域内部仍整体更新。|
|task|原任务 id 主键，ordinal 唯一，progress、status、baseline、carry 对应进度、稳定状态 0～2、forgeBaseline 和 forgeCarry。Claiming 仅为同步执行状态。|
|reports|id 为本库稳定身份，format 1 原战报 JSON UTF-8，2 原始 gzip 字节。按 format 和 SHA-256 digest 唯一，复用前核对字节。最近结算、活跃或退役随机事件、发现收据、竞技场及战役记录引用同一不可变内容。已付集结与已结算内容不同则分别保存。未完成狩猎、秘境等恢复上下文仍属于活动数据。引用位于标量或嵌套 JSON，按需解析，缺失抛错，不生成替代战斗。未清理历史行。|

新库在同目录唯一 .import 文件中建 v1 表并按顺序迁移到 v2，v2 新增任务顺序唯一索引。三个旧键在同一事务中导入，读回模型比对后执行 quick_check 与 foreign_key_check，关闭文件再发布。中断遗留 .import 可留作取证，不会被选为正式库。已有库检查版本、身份和村庄标记，明确拒绝未知版本、损坏或已有初始化标记却丢失主库的情况。旧模型缺失字段沿用 DTO 默认值，原 Hero、Shop、Explore 等配置依赖迁移仍由首次创建 Entity 时执行。迁移本身不派发任务、不结算战斗、不刷新随机数。

## 事务和新系统接入

1. 先读 [内存所有权说明](../save-memory/README.md)。系统负责调度，Entity 提供标量和最小视图。Widget 禁止直接 SQL、写入存档和调用全村诊断 Snapshot。候选必须覆盖所有嵌套调用实际修改的域，特别是收据和免费奖励。
2. 每个新 DTO 字段必须同时审查生成复制、相等判定和数据库映射。执行 tools/save-memory/generate.ps1 与 python tools/sqlite-save/mapping.py。仅生成绑定不实现版本升级。已发行结构变更要追加连续 Migrate 步骤、补齐历史字段、明确空值和默认值，验证新旧库双向账本。
3. 更新候选，校验余额、唯一性和溢出，提交成功后才发布。经济奖励与领取收据、对应已完成任务的 Claimed 状态在同一事务内。之后章节推进、界面和通知走既有系统，重启通过 AdvanceCompletedChapter 和 ReconcileRewards 补偿。独立任务保存失败从最后提交的内存基线恢复。开场边界成功写入后才修改 phase。
4. 正常经济写入仅同步差异。诊断 Export 和隔离 Replace 可处理完整三键，Replace 禁止用于正式库。切换检查点须关闭原业务实体。正式发布前复测重复领取、异常中止、恢复、代表流程和窗口性能。不得把工作区旧版工具读到的 PlayerPrefs 作为新库证据。

## 复验

使用 PowerShell 7。compile.ps1 从当前 Library/Bee 编译响应文件生成独立离线程序集，使用 MINIWOW_OFFLINE 去除 Unity 原生偏好入口。check.ps1 使用本机受保护的 20261222 输入目录，调用 x64 Unity Mono 和 StoreChecks。输出保留在 client/Library/MW-DB-20261222 下，仅发布去掉个人内容的证据。frame-run.ps1 和 build-android.ps1 是本轮独立副本专用脚本，前者会暂存并替换副本的脚本目录。禁止对正式工程执行副本切换。测试和验收见 [结果](RESULTS.md)。


### 本机复测顺序

测试驱动只供本轮独立工程和已核验的输入，先使用 PowerShell 7 子进程运行。不要把旧式 Editor 驱动连接到正在使用的 Unity。原始资产副本、个人三键、带身份的回滚库和历史检查点只在本机保存。

1. 在 miniwow 根目录使用 pwsh.exe -File tools/sqlite-save/compile.ps1 和 pwsh.exe -File tools/sqlite-save/check.ps1。默认生成 delivery 副本。要保留多次结果，可让 compile.ps1、check.ps1 及 contracts.ps1 使用同一个新的 -Variant 目录名。check 生成新检查目录。使用 python -B tools/sqlite-save/interrupt.py check-20261222-171244 在该次检查的全新副本中实测进程异常终止。脚本只终止自己新建的子进程。
2. 先按 [历史工具](../save-db/README.md) 生成受保护的章节与状态输入。scaling.ps1 读取 chaptersA、statesA 以及基线检查副本。order.ps1 使用 after 和 order-candidate 对比修订前后保存。load-timing.ps1 使用 before 与 order-candidate。此处 before 为原项目程序集，after 为 SQLite 首版，order-candidate 加入任务持久顺序修复。脚本名和基线目录为 20261222 本机记录。复测时用同等用途的副本替代这些目录。
3. frame-run.ps1 的 -Build before 或 after 选择程序版本。默认个人三键只读副本，-Late 使用第 41 章，-Trade 使用第 15 章交易档，-Recovery 使用第 20 章，-Paid 使用第 21 章。-Counters 只用于独立的 after 统计，采样脚本会复制到一次性项目，构建前必须重新从交付目录同步 Scripts 和 Editor。resume.ps1 以第 41 章待结算库为输入，必须使用未插桩的候选副本。执行前确认无相同副本的其他 Unity 进程。
4. 以各对照组先旧后新的顺序把目录传给 frames.py。此次目录均位于 D:/MWBuild-20261222，依次为 before-20261222-172037、after-20261222-171856、before-20261222-172235、after-20261222-172416、before-20261222-173107、after-20261222-172821、before-20261222-173807、after-20261222-173950。缺少帧号、设置不匹配、输入哈希不一致或存在异常则拒绝汇总。首次未进入 Play 的 171725 和误选章节的 172632 不纳入比较。
5. python -B tools/sqlite-save/metrics.py 从原始文件计算统计。python -B tools/sqlite-save/ledgers.py after-20261222-174808 after-20261222-174915 只读核验游戏实际产生的账本。历史对照保留最初采样，任务顺序修复后的复测另存 task-order。新增任务时保持数据库已有 ordinal，只把新发的任务附到末尾，界面顺序继续由当前章节配置决定。不得按 UI 排序覆盖历史任务。
