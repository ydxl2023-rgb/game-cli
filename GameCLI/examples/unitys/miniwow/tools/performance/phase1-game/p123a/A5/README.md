# A5 任务事件实现与验证

本批次改动 9 个源码文件，见 [补丁](changes.patch)、[改动前文件](before/)、[改动前后散列](files.log) 和 [机制依据](STUDY.md)。verify-sources.py 按 projectstart.json、A5-files.json 逐文件复核 9 份实现和 4 份原始任务配置，全部一致。实施前再次核对 [漂移清单](drift-implementation.json)，未重置旧基线。

## 实现

* TaskCollectionEntity 保留全量任务字典和持久顺序。在章任务、单任务、旧存档完成校验后依原枚举顺序登记活跃任务和各条件组。每组成员变化时使已发布范围失效，下次读取时生成稳定数组，后续读取复用 ReadOnlySpan。允许进入新一层派发时立即读取新范围，外层仍持有原范围。按 ID 的查询只在对应活跃条件组内匹配，返回单元素切片。组为空直接返回。
* TaskEntity 仅在所属集合中通知活跃边界变化。完整恢复前临时实例及回滚后失效实例均不影响现有索引。正常完成只从两个组移除，恢复已发布实例到活跃态时按原次序重建。Save 捕获异常后清空索引并沿用 committedTasks 恢复，Destroy 同步清理。没有改写任务 DTO、存储和领奖入口。日常任务与成长试炼的独立实例没有主线所有者。
* TaskSystem.OnProgress 只变更遍历来源。空集合仍不触发参数校验，已发任务非空时在筛选前保留负值异常。任务参数匹配、变化顺序、对话、持久化及之后的通知均留在原位置。不会接触正在派发的监听集合。
* VillageTaskObservations 的两条混合条件广播遍历活跃范围，以保持不同条件间的发布顺序。锻造基线、招募、庄园、高塔与竞技场计次只读对应条件组，保留原计数规则。竞技场两处内部传参改用 ReadOnlySpan，不再为了传递列表而复制。原 GetTasks 仍供原有审查工具、非进度派发场景使用，招募操作资格校验和战斗页面标记不在这批派发范围内。

## 验证与限制

* [A5 代码检查](../A5-code.json) 通过。架构检查仍有 10 项 OXA_CONDITIONAL 及 MiniwowStore 存储键引用 TaskSystem 的 OXA001，和 A4 逐文件、规则、消息比较相同，见 [差异](verify-delta.log)。未改变存储键。Roslyn 现场 Editor 响应编译 [indexed 诊断探针](indexed.log) 通过，保留原有 UIGrowthTrial 和 RecruitCallingView 的 CS0108 警告。实际 Player 构建与操作见主批次证据。
* 运行 pwsh.exe -NoProfile -File check.ps1 执行纯内存规则测试。使用实际 TaskCollectionEntity、TaskEntity、TaskProgressReported、生成任务类型及 4 份任务表。测试隔离了 XEntity 基类、存储及奖励接收器，未打开数据库或玩家进度。第一轮测试器未处理收据 Newtonsoft 特性，保留 [编译错误](check-1.log)。测试适配去掉这两个特性后 [第二轮通过](check-2.log)。共 114 章，19,834 组查询，按原全量遍历需检查 146,676 个对象，实际候选 1,674 个，顺序与对象身份逐项相同。这是规则查询样本，不能换算为实际帧耗时。
* 用同一条件多任务模拟持有外层范围、完成、重复、激活新任务、嵌套读取、重新恢复活跃实例，核验范围和顺序。另核对负值、重复派发、对话去重、奖励接收器拒绝与递归领取、模拟写失败后旧引用、章节切换、重载和释放。该测试不验证 SQL 本体、实际发奖或界面，Player 证据分别判定。
* 复算方式为 python -B compare.py 两个诊断样本目录以及一个新 JSON 输出路径，参数按旧样本、新样本、输出顺序传递。taskEvents 是正常业务事件全过程计数，taskbench 仅为只读候选查询。第 113 章的初始诊断样本没有活跃任务，该场景只能验证大量历史收据下的空选择，不能据此断言活跃定向查询或多任务表现。
