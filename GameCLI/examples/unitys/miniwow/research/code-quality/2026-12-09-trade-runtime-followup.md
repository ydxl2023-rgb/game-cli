# 交易实体与战斗 Runtime 解耦：最终审查

日期：2026-12-09。实施者：独立上下文 subagent `separate_trade_runtime_dependency`。最终审查者：父 agent `/root`。

结论：**本项职责调整审查通过，无阻塞问题。** 三个源码文件共 11 行新增、6 行删除；没有新增字段、缓存、事件、管理器或通用上下文类型。

## 依赖与规则归属

- HomeVillageEntity.ExecuteBlacksmith 和 CompleteEquipmentPurchase 各增加一个必填 `bool battleOccupied` 参数，没有默认值。两个方法移除 RuntimeManager/FightRuntime 查询，保留原来的首个拒绝分支。
- BlacksmithSystem.OnAction 在调用前即时查询当前 FightRuntime，通过 Unity 对象原有隐式 bool 转换取得占用事实，再传入实体。Sell 仍受原有占用限制，Repair、Forge、Collect 不因该值新增限制。
- HomeEquipmentPurchaseRuntime.Tick 在每笔实际提交前单独查询；没有将结果缓存到字段、帧首或循环外。原集结/战斗早期阻止逻辑保持。
- Entity 继续拥有交易资格、余额、库存、装备、预约身份和提交规则；System/Runtime 负责提供当次运行环境事实。

独立搜索确认所有 HomeVillageEntity partial 已没有 RuntimeManager 或 FightRuntime 引用。依赖输入显式化使交易规则可脱离具体 Runtime 注册环境验证；本项没有宣称性能提升。

## 主体与调用审查

父 agent 独立比较 HEAD 与最终代码的四个相关方法。只对批准的查询替换、局部占用变量和新增实参作归一化后，两个实体方法、OnAction 和 Tick 的主体均保持一致。原余额/库存/预约/收据规则、Snapshot/Commit、0.5 秒成交及后续等待/清理代码没有调整。

证据：`examples/unitys/miniwow/.ai-debug/trade-runtime-review-20261209/body-comparison.json`。

## 验证

| 检查 | 最终结果 | 原始证据（以下路径相对 Miniwow） |
| --- | --- | --- |
| 全项目代码规范 | passed，220 个手写文件，0 error、原有 10 review | .ai-debug/trade-runtime-review-20261209/verify-code.json |
| 全项目架构规则 | passed，0 issue | .ai-debug/trade-runtime-review-20261209/verify-architecture.json |
| 最终候选来源 | 两项报告全部 sources 哈希匹配，夹具 manifest 9 项来源匹配 | 两项报告；实施目录 source-manifest.json |
| 审查者独立复跑 | 56 条隔离断言通过，含夹具准备断言 | .ai-debug/trade-runtime-review-20261209/harness-independent.json |
| 实际 Unity 编译 | 请求完成，waited=True、isCompiling=False，exit 0 | 实施目录 unity-compile.log |
| 审查者独立读取 Console | error totalCount=0 | .ai-debug/trade-runtime-review-20261209/unity-console.json |
| Git 差异 | 无空白错误，产品代码范围仅三个目标文件 | git diff --check；实施目录 final.diff |

实施目录为 `examples/unitys/miniwow/.ai-debug/trade-runtime-separation-20261209-1235/`，含 README.md、final.diff、final-source-hashes.json、source-manifest.json 和原始验证输出。

夹具源链接真实 BlacksmithEntity、HomeEquipmentPurchaseRuntime，并提取五个实际村庄方法；Unity、场景、配置数据与内存 Commit 为明确替身，不含 PlayerPrefs 或 Unity 程序集。已独立检查夹具来源和断言后复跑，没有读写用户存档。

隔离验证覆盖：占用时 Sell 与 Complete 首分支拒绝且不改选中项/预约/余额/装备/收据；空闲预约与成交、重复提交和错误预约身份；Repair/Forge/Collect 的占用输入等价；旅店/医院/税/探索占用及余额、库存、建筑的原有拒绝；到达前不成交；同一 Tick 首笔事件注册战斗后第二笔使用最新值；Tick 原早期判断之后新注册战斗仍被成交前查询发现；原早期 guard、等待和清理保持；Unity 对象隐式真假语义保持。

## 边界

本次没有改变战斗占用口径为 IsReady 或播放阶段，没有将集结表现状态额外传入 Entity。必填参数由正式调用方在操作前即时取得，不保存第二份战斗状态。

参考机制沿用 development 的 Entity 规则与数据操作、System 编排分工，以及目标 RuntimeManager.QueryRuntime 的现有注册查询和 Unity 对象真假语义。Miniwow 产品交易顺序保持。参考源码漂移为 stale，已读相关实际方法，没有刷新无关参考基线。

未执行完整原生角色移动/柜台点击回放或真机验收；本次以源码主体核对、实际 Unity 编译及隔离边界验证支撑局部职责调整。初始整体评分不因单项完成而自动重评。
