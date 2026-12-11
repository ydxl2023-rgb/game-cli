# 页面实体输入整理：阶段最终审查

日期：2026-12-09。实施者：独立上下文 subagent `separate_page_entity_queries`。最终审查者：父 agent `/root`。

结论：**铁匠、旅店、医院三个业务页面的本轮职责调整审查通过。** 共修改六个既有源码文件，44 行新增、28 行删除。本记录是初始审查第四项的阶段交付，招募气泡的持续世界投影仍待单独整理。

## 实际变化

- 移除三页面共 8 处全局实体查询：UIBlacksmith 3 处、UIInn 4 处、UIHospital 1 处。各 System 将任务集合等必要输入显式传给 Invalidate，Widget 继续负责展示投影和 VM 更新。
- 铁匠页签和旅店商品选择保留各 Widget 既有本地选择字段，分别发送 ReqBlacksmithRefresh、ReqInnRefresh。请求定义在各自主 UI 文件，继承当前 UIRequestEvent，沿用同步 Send 和具名 Subscribe 回调。
- System 复用已有 RefreshBlacksmith/RefreshInn 获取当前实体并调用页面方法，没有读取或缓存 VM。
- ShowTradingShelf 只设置既有页签状态，随后由原 OnSelectHero 的刷新完成投影，避免程序化切页重复刷新；已核对只有这一处正式调用方。
- UIInn 选商品仍保持先同步刷新、再 SelectProduct 的顺序。按钮返回发送端接受结果，不将其当作刷新成功证明。
- 没有新增 Entity 引用缓存、状态字段、通用 DTO、管理器或事件框架；没有修改 VM Binding、Prefab、场景、配置表、存档或框架包。

## 独立源码审查

父 agent 将三页完整 Invalidate 方法与 HEAD 对照：除显式任务集合参数、移除隐藏查询、从该集合取得当前任务外，展示计算、升级条件文本、数据格式化及列表投影主体一致。三个目标 UI 文件已无 QueryEntity/XEntityManager 引用。

另对六个方法作原文主体比较：UIInn.RefreshTimers、RefreshRecipes、InnSystem.UpdateMeals 及三页 Bind 均未变。周期入口仍只刷新 Dining 倒计时、进度和手动冷却，没有回退为周期整页刷新或整档 Snapshot。

对应独立证据：`.ai-debug/page-input-review-20261209/projection-comparison.json`、`unchanged-methods.json`。

## 最终验证

以下证据路径相对 `examples/unitys/miniwow/`。

| 检查 | 结果 | 证据 |
| --- | --- | --- |
| 全项目代码规范 | passed，220 个手写文件，0 error、原有 10 review | .ai-debug/page-input-review-20261209/verify-code.json |
| 全项目架构规则 | passed，0 issue | .ai-debug/page-input-review-20261209/verify-architecture.json |
| 当前候选来源 | 两份报告 sources 全部匹配；两组夹具 manifest 各 8 个来源全部匹配 | 两份报告；实施目录 routing-source-manifest.json、harness/source-manifest.json |
| 审查者独立复跑路由检查 | 10 条检查通过 | .ai-debug/page-input-review-20261209/routes-independent.json |
| 审查者独立复跑旅店回归 | 39 条检查通过 | .ai-debug/page-input-review-20261209/inn-independent.json |
| 完整投影/周期源码契约 | 7 项通过，并独立核对三页投影及六个未改方法 | 实施目录 source-contract-checks.json；独立对照证据 |
| 最终实际 Unity 编译 | completed，isCompiling=false，2026-12-09 13:06:08 中国时间 | 实施目录 unity-compile-final.json |
| 最终 Unity Console | error totalCount=0 | 实施目录 unity-console-errors-final.json；独立 Console 查询另存于审查目录 |
| Git 差异检查 | 无空白错误，源码范围为确认的六文件 | git diff --check |

实施目录：`.ai-debug/page-input-separation-20261209-1330/`，含 IMPLEMENTATION.md、reference-mechanisms.json、implementation.diff、final-source-hashes.json 与原始验证结果。

路由夹具提取真实页签/商品选择、System 刷新和医院入口方法，源链接实际 RuntimeSystem/XEventModule；生命周期夹具只保留新订阅和既有 UnsubscribeAll，其他业务和原生 UI 使用明确替身。覆盖同步刷新顺序、程序化切页一次刷新、重复激活、停用/重开、当前页面查询，以及 Send 接受与实际投影的区别。

旅店夹具源链接完整 UIInn 和相关领域源码，验证提供的任务集合同时用于升级与当前任务显示、周期计时不复制整档、冷却到期解锁、列表成员及回调复用，同时保留生产/恢复相关隔离回归。所有输入为声明的隔离数据，没有访问用户 PlayerPrefs。

## 范围与限制

UIHomeRecruitEntry 仍有 3 处全局实体查询；它的持续世界投影输入生命周期没有在本轮调整，因此不能宣布初始第四项全量关闭。

两个新请求沿用当前共享基类；UIRequestEvent 的 createdFrame 缺口、其他发送旁路及更大的类职责整理属于后续独立问题，本轮未宣称它们已修复。

参考源码漂移仍为 stale，已核对实际机制，没有刷新无关基线。未执行完整原生 UI 点击/导航重演、视觉验收或真机性能采样。此次结论限于上述代码职责调整、实际编译及隔离验证，初始整体评分不自动重评。
