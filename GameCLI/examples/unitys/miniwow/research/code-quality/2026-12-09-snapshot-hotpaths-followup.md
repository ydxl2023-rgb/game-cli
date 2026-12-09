# 高频存档复制优化：最终审查

日期：2026-12-09。实施者：独立上下文 subagent `optimize_snapshot_hotpaths`。最终审查者：父 agent `/root`。

结论：**本次局部代码审查通过，无遗留阻塞问题。** 审查与验证范围为招募气泡、旅店定时推进和页面计时更新，未对整个旅店系统重新执行完整产品验收。

## 实际改动

- 招募气泡通过 `HomeVillageEntity.CanShowRecruitWorldEntry` 查询当前资格，继续沿用 RecruitEntity 的规则和角色真实阶段，移除每帧村庄 Snapshot。FindStep 改直接遍历，TaskCollectionEntity 增加直接查询活动任务的入口，省去临时任务列表。
- `AdvanceInn` 在现有实体状态上推进，有变化才调用一次现有 Commit。生产、到期恢复、自动访客、等待和占座顺序保持；未增加 Needs 门控、事件缓存、版本号、状态机或事务框架。
- 生产用 `out int producedProductId` 返回本次实际成功的商品，仅在外层保存成功后暴露，移除 before/after 两份存档的比较。
- UIInn 的周期入口只刷新 Dining 倒计时、进度和手动生产冷却；完整投影继续由页面打开、任务变化和实际业务变化触发。周期入口不重建列表。
- Craft 先计算材料余量、产物库存和计数，再集中赋值；恢复先算结果并取所需记录，再登记收据和赋值。
- 更新 Editor 原有探针的 16 处调用以适配 out 参数；本次没有执行会临时改写真实 PlayerPrefs 的旧 VerifyRules。

共修改 8 个 Assets/Scripts 文件及 1 个既有 Editor 探针。没有改存档键、存档 DTO/战报格式、VM Binding 字段顺序、Prefab、场景、配置表或框架包。

## 审查中退回并修正的内容

首版在恢复与生产中增加了广泛的静默拒绝分支，可能把原有异常或恢复语义改成无限停留 Dining。已退回实施者，最终改为在赋值前完成 checked 计算，保留错误向外传播；没有加入静默坏档兜底。

最终再次审读周期计时入口，仅对 Dining 格式化随时间变化的服务文字，其他阶段文字留在完整投影。单次完整投影末尾补计时，保留新打开页面的即时显示。

## 最终验证

审查者独立执行的原始证据目录：`examples/unitys/miniwow/.ai-debug/snapshot-hotpaths-review-20261209/`。

| 验证 | 结果 | 原始证据 |
| --- | --- | --- |
| 全 Assets/Scripts 代码规则 | passed，220 个手写文件，0 error，原有 10 review | verify-code-final.json |
| 全项目架构规则 | passed，0 issue | verify-architecture-final.json |
| 最终候选源码哈希 | 两项规则报告的 sources 与当前文件全部匹配 | 两份报告的 sources；初始记录 initial-source-hashes.json |
| 独立复跑源链接隔离检查 | 41 项通过 | harness-independent-final.txt |
| Unity 最后一次编译 | 完成，isCompiling=false；2026-12-09 11:44:37 中国时间 | 实施目录 unity-compile-final02.json |
| Unity Console | error 总数 0 | 实施目录 unity-console-final02.json |
| Git 差异检查 | 无空白错误 | git diff --check |

实施与夹具目录：`examples/unitys/miniwow/.ai-debug/snapshot-hotpaths-20261209-1135/`。其中 IMPLEMENTATION.md、implementation.diff、final-source-hashes.json、harness/source-manifest.json 保留机制、差异与来源证据；最终规则/计时结果为 harness-result-final.txt。

41 项检查涵盖：空闲无快照/无保存；生产启动、未到期、实际产出、失败、目标竞争、重新进入不补算；到达后付款与重复到达拒绝；主副英雄恢复和旧付费截止迁移；重复收据；同一 tick 的生产→恢复→释放座位顺序；暂停时继续生产和已付费结算；溢出前该操作不留下部分修改；保存异常不返回成功商品；UI 冷却、计时与列表成员复用；气泡的前置、到达、再次移动、遮挡和场景重开。

夹具直接源链接实际 InnEntity、HomeVillageEntity.Inn、UIInn、UIHomeRecruitEntry、RecruitEntity、TaskCollectionEntity 等文件；HomeVillageEntity 的相关简单方法取自当前源码。Unity、配置、Building、VM 和持久化服务使用明确替身，所有状态为声明的隔离输入。未读取或写入用户 PlayerPrefs。

## 分配证据与边界

审查者独立复跑在 .NET 10 下测得：

| 隔离测量 | 小档 | 加入 100 KB lastFight 载荷 |
| --- | ---: | ---: |
| 1,000 次气泡更新 | 112,040 B | 112,040 B |
| 1,000 次空闲旅店推进 | 40 B | 40 B |
| 50 次旧 Snapshot 整档复制对照 | 600,040 B | 57,401,280 B |

40 B 为该组测量创建 Stopwatch 的固定开销。结果说明测试中的热点读取/空闲推进不再随战报载荷扩大分配；旧整档复制仍随载荷增长。

这不是目标设备的 Profiler 数据，也不是整个 Unity 场景零 GC 的结论。夹具的 Building.GetServices 返回预建数组，真实实现仍会创建服务数据；其他现有世界投影、业务变化后的完整投影、保存序列化、倒计时字符串仍可能分配。本次不扩展优化这些路径。未执行真机性能采样、完整原生 UI 点击/导航流程、完整自然业务回归或新的全系统验收。

## 保持的产品语义与必要差异

沿用 development ShopEntity.ConfirmPurchase 的先校验/计算后赋值风格、SettingsEntity 的变化后保存，以及 Miniwow 既有事务聚合和产品服务顺序。development 没有可直接套用的等价旅店。

本次按用户明确确认的原地更新语义执行：业务检查和必要溢出计算先于该操作赋值；存盘异常继续向外传播，但不提供整档内存回滚。其他手动交易、实际到达付款等操作仍沿用原 Snapshot/Commit 路径。

`paused` 仍不暂停自动生产或已付费用餐到期结算；它抑制新自动访客并影响等待原因。没有改变付费提交时点、恢复效果、重复收据、在线生产清理与名额规则。

参考源码漂移检查仍为 stale，本次核对相关实际方法后没有刷新无关参考基线。初始 7.3/10 为优化前的整体审查评分，本次只关闭高频整档复制这一项的约定改动范围，其他审查问题没有自动视为修复。
