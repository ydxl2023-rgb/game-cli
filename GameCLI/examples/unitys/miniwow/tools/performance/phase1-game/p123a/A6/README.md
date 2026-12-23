# A6 建筑服务研究与对照

研究时仅在本目录留证，未启动 Unity、连接运行中的 Editor、操作存档或更改 Oathx。漂移 [drift.json](drift.json) 为 stale，560 个文件中 205 项变化，未刷新共享索引。原版两个源码文件的字节来自本批次 [projectstart.json](../projectstart.json) 核对过的工作区。

## 参考和范围

- development 的 GamePlugin.ReadConfigFiles 解包 IConfigData 并经 FieldInfo.SetValue 绑定 Excel 表，ShopEntity.LoadCatalog 在业务侧按 NumID 排序并初始化。GetPageItems 的按页筛选示例仍在每次调用时排序，不适用于本次热路径。Miniwow 的 GamePlugin.ReadConfigFiles 按名称和类型校验，依次绑定三张 IReadOnlyDictionary。Config<T>.GetData 返回本轮反序列化的新字典。失败可能留下部分字段，业务只在完整装配成功后安装，不能把失败当成热切换成功。无需改 GamePlugin、导表或序列化。
- 实查目标 XEntityManager.QueryEntity<T>() 缺对象抛异常，TryGetEntity(string, out XEntity) 用于可选查询。HomeVillageEntity 已拥有 BuildingEntity，提交成功后调用 buildings.Restore 更新等级，退出经 HomeVillageEntity.Destroy 调用 buildings.Destroy。XEntityManager.Shutdown 调用实体 Destroy，基类 XEntity.Destroy 释放组件。无需新增实体注册、全局静态缓存或刷新事件。
- BuildingEntity.GetServices 先取 buildingId * 1000 + Max(1, Level(buildingId)) 对应等级，再按 LevelID 筛选 homeBuildingGoodsConfig.Values，按 Order 稳定排列。负恢复量在取产品前拒绝，GetService 即使只读首行也须保留组内后续错误。商品价用原单精度加成和 Mathf.RoundToInt，时长取 UseSeconds 减 CutSeconds。库存、已成交价格、实际钱包与条件由使用方读取。热查询仅复用由静态三表决定的结果。
- InnEntity 和 HospitalEntity 的 CaptureServices 被执行、预约和选择流程调用。两页 RefreshRecipes 依赖 Length、索引、首尾对象比较及实际库存。旧核验工具 InnQuoteMatrixReview、HospitalQuoteReview 用 Length，两个审查观察器及 CompletionReviewObserver 使用 LINQ。NPC/QueryMicro.cs.inc 使用索引和直接 foreach。保留这些读取能力。
- HospitalSystem.OpenHospital 在设置 openingRecipes 后调用 UIHospital.Prepare，闭包 ReferenceEquals 用于拒绝迟到回调。共享同级列表后不能继续用列表做请求身份。可用本次传入的实际完成委托进行引用比较，保留各取消点和同步完成顺序。不得将重复开页信号合并为永远跳过预热。

## 复验

在本目录或 Miniwow 目录通过 pwsh 7 执行，标签必须全新。

~~~pwsh
python -B verify.py originalNew original
python -B verify.py candidateNew candidate
Get-FileHash originalNew/rows.csv,candidateNew/rows.csv
~~~

[原始结果](original1/test.log) · [配置及源码指纹](original1/inputs.json) · [逐行服务](original1/rows.csv)

工具在临时 .NET 10 程序集直接抽取 BuildingEntity 构造与 Level、GetService、GetServices、Restore 方法、BuildingService 类型和项目生成的三张配置行定义。由同版 Config<T> 和 SDK 自带 Newtonsoft.Json 读取实际三张 bytes。离线 Excel 静态引用仅用于替换表身份，不写正式配置。空 XEntity、有限域下的 nearest-even RoundToInt 为替身，不能替代 Unity Mono 实测。无游戏数据库、角色、存档、资源或时间调整。独立内存级夹具覆盖同 Order 保序、等级和商品切换、价格和时长替换、缺等级、缺产品、负恢复量、失败后恢复及旧结果只读性。循环按 10,000 次 GetService 加 GetServices 和直接 foreach 统计调用线程分配。

原版覆盖 464 个等级，400 个有服务，64 个为空，计 2,100 条。逐行文件 SHA-256 为 306bab77a9608b20d1ca604fd2437640393cb2ef339424589c6c7a4757262bb0，秒数输出原始 float 位。空组 GetService 抛 IndexOutOfRangeException，缺等级或产品抛 KeyNotFoundException，负恢复量抛 InvalidOperationException。10,000 轮合计分配 13,474,320 B，校验和 2,450,000。此处为离线方法测试，未覆盖正式营业流程、UI、动作时序、升级及库存提交。

## A6 实施与复验

[正式代码检查](../A6b-code.json) 已通过，保留 [初轮命名及空行问题](../A6-code.json)。[架构检查](../A6b-architecture.json) 未通过。与 [本批开工前](../before-architecture.json) 按文件、规则、严重性、信息比对均为同 11 项，10 个预处理检查，1 个 MiniwowStore.cs:17 的旧任务键类型引用。未更改存储实现。编译由主 Agent 独占，见 [隔离发行版编译](../A6-compile.log)。

- BuildingEntity 以当前提交等级确定 LevelID。BuildingServiceIndex 首次查询按 Order 稳定排列再按 LevelID 建组，保留同序字典枚举次序。组内价格、时长和恢复量仅依赖实际三张静态表与该等级，第一次需要时才按原顺序检查、求值并发布。三表任一身份切换即重建，切换建筑等级只选择对应组，Destroy 清除索引。没有缓存英雄余额、库存、工作队列、实际支付金额或动态业务判断。
- BuildingService 属性改为只读。BuildingServices 封装私有数组，以直接索引和 ReadOnlySpan 枚举器读取。已检索的运行时入口和 UI 统一用 ReadServices；CaptureServices 仅供旧外部复核工具显式获取分离的数组，满足既有 Length、LINQ 与序列化需求。未改变 NPC/QueryMicro.cs.inc 的索引和直接 foreach 测法。查找商品无捕获式 FirstOrDefault。两页每次仍从村庄当前库存按原顺序 checked 求和。无选中项时选择原有最后一项，重复目标保持异常。
- HospitalSystem 保留单次实际预热完成委托来区分同一组配方的多次开页。预热前写入身份，重复、取消、失效回调保持拒绝，完成进入 UISystem 前清除；离开、停用和导航取消的 3 处清理均保留。

[候选初轮](candidate1/test.log) 和 [调整 API 后的候选](candidate2/test.log) 的 2,100 条商品输出与原版逐字节相同。10,000 轮离线线程分配均为 0 B，校验和 2,450,000。独立测试中建表时的分配不在热查询循环内。正式 Player 指标、真实界面、经济行为与存档结果由主报告单列。

### 同一最终工具复验

[原版重测](original2/test.log) 与 [候选重测](candidate3/test.log) 的 [旧逐行结果](original2/rows.csv) 和 [新逐行结果](candidate3/rows.csv) SHA-256 与第一轮相同。最终工具 10,000 轮旧版分配 13,472,240 B，候选 0 B，校验和相同。两次旧版分配有 2,080 B 差异，保留两份结果。新增反射检查确认同一 BuildingEntity 在 464 个等级来回恢复时仅使用同一个服务索引，Destroy 后已释放。覆盖每条商品选中和查找、首项默认、无匹配、末项回退。

[医院异步检查](OpenChecks.cs.inc) 由 verify.py 抽取候选的真实 OpenHospital 方法和 openingRequest 成员，使用返回同一配方实例的本地替身，覆盖第二次请求先发起后收到旧回调、重复回调、取消、加载失败、失活和同步准备成功。该检查仅验证请求身份与分支，没有启动真实页面、加载图片或对 UI 动画作结论。复测需使用新标签代替原示例目录。
