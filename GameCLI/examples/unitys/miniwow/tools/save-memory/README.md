# Miniwow 存档内存边界

## 来源与适配

参考 development 的 HomeSystem.Refresh。沿用 XEntityManager.QueryEntity<T>() 取已注册实例，Widget 在 Invalidate 中接收投影。目标 LocalPackages/com.oathx.entity 的 QueryEntity 在缺失时抛出，不能用查询替代初始化。com.oathx.core 的 XPluginUtility.FireEvent 通过 XPluginManager.FireEvent 同步分发，PostEvent 进入队列。任务通知可能同步触发其他业务，所以播放、任务观察和领奖仍沿用原调用点，通知前冻结所需的标量、数组或集合。源码漂移检查输出在 outputs/sqlite-save/drift.json，本次不更新共享基线。

Miniwow 使用本地结算。旧版 HomeVillageEntity.Snapshot 和 CaptureActivity 走完整或排除战报的 JSON 往返。现在界面通过 HomeVillageEntity.Queries.cs 中的投影、既有查询或规则方法读取。HeroCard.Build 每轮只保留一份独立库存，装备词缀按实例复制。布阵、区域等级、奖励星级、招募挂起状态均直接从 Entity 获取。HomeSnapshot 是独立的 Home 页面配置与顶部展示数据。HomeVillageEntity.Snapshot 专供诊断，主动恢复全部历史，包含磁盘读取，禁止用于正式 UI。

## 写入规则

1. 校验尽量使用已提交数据。按操作选择 Candidate(VillageWrite...)，位掩码仅限本地写入范围，与配置 ID 无关。根对象用 MemberwiseClone 复制。默认隔离 items、growth、healthPoints、heroGoldById，因为提交前的英雄初始化、累计经验和生命校正会写入这些字段。其他未声明分区只读。新增跨域调用必须同时扩充调用者的写入集合。特别注意探索旅程或派遣结束会发现随机事件，需要 Events。Inn 会更新派遣耐力，需要 Dispatch。Tower 发放图腾，需要 Statue。
2. 嵌套集合由 VillageCopy 的强类型重载负责。商店已成交 ShopTradeReceipt 只有只读查询和对外部库存的 Exchange，可共享不可变付款记录。派遣 Fork 在候选内共享已冻结的 hunting，后续只能整体替换。传给界面或诊断时独立复制。已归档 encounter、arena、campaign 只保留 reportId，视图需要回放时再取详情。高塔、秘境和进行中狩猎保存未结束的业务上下文。生成的 Excel 行只有私有 setter，FightConfigCopy 仅在战斗冻结时按公开属性复制，复制三类列表，新引用类型会明确报错，需扩展复制策略和验证 IL2CPP。
3. Commit 成功后发布 Entity 和原有业务事件。倒计时预览 previewIdle 与持久化的 idle 窗口分离，秒级预览仅更新独立计数器，收据只读。到上限、生命周期保存或发生其他提交时一并持久化。失败不把新结果发布给运行时。
4. DTO 改动后运行 pwsh 7 的 ./generate.ps1，使用 Roslyn 从 Systems 声明生成 Home/VillageCopy.cs，检查差异并重跑测试。必须人工核对新加的私有 JSON 字段、只读构造参数、继承、属性别名、Config 类型、JsonIgnore 和共享冻结对象。生成器维护独立的持久化例外，不能只改生成结果。同步更新 ../sqlite-save/mapping.py 和数据库版本迁移，并检查写入域和界面投影。

## 隔离复测

在项目根目录执行，LegacyCopy 只传已授权的隔离 JSON 副本。脚本不启动 Unity，不调用数据库和 PlayerPrefs。输出目录必须为新目录。

~~~powershell
$lib = "client/Library/MW-DB-20261222"
./tools/save-memory/check.ps1 -AssemblyDir "$lib/memory" -LegacyCopy "$lib/home.homeentity.village.json" -OutputDir "$lib/memory-check-new"
~~~

2026-12-22 的 x64 Mono 离线证据保存在该 Library 下的 bench-before64 和 memory-check2，均含 inputs.json 和 samples.csv。相同副本 SHA256 为 C366933DEF86DEFA0FC70967C9C28BF8BF7A04F138B315199D2A0124F9E97720。旧版 ActivityCandidate 分配 386368 B，P50 为 876.4 µs。旧版 Snapshot 为 8179264 B、15861.3 µs。新脚本逐份比对 3 个冻结战报的 Capture 序列化结果，再模拟运行时剥离历史后的状态，检查活动数据等价、候选初始值及集合隔离。每组预热 10 次，实测 60 次，P50 取排序第 30 项。仅计创建候选，不计规则校验、SQL、提交、GC 后续工作、绘制和完整游戏帧。

| 本次抽样写入域 | 分配 B | P50 µs |
|---|---:|---:|
| Core | 2344 | 1.0 |
| Deployment | 2688 | 1.2 |
| Events + Tax + Clears | 5872 | 4.3 |
| Forge + Daily | 4448 | 1.8 |
| Hospital + Daily | 3184 | 1.3 |
| Inn + Dispatch | 6496 | 3.3 |
| Manor + Daily + Trial | 4024 | 1.6 |
| Regions + Horn | 3104 | 1.9 |
| Shop + Horn | 3408 | 1.4 |

这些组合用于隔离测量不同写入域。具体交易可能还启用其他域。只读副本中没有出现的合法业务状态仍需机制测试。全部候选组合与旧版 ActivityCandidate 相比分配降幅在 98% 以上。诊断全量恢复的耗时不能用于推算日常页面收益。

## 代码检查复核

outputs/sqlite-save/memory-verify2.json 的 verify code 通过。OX020 在 VillageCopy 有 276 个复核提示，在 FightConfigCopy 有 1 个。两类 null 分支分别表示保留可选旧档字段缺失，以及区分仅一侧有值的持久化变更。它们必须能处理缺失的阵容、已过期的活动、旧版可空战斗字段和未开启的系统；不能在复制时补建新记录或把缺失和空集合判为相同。未对检查器添加例外。
