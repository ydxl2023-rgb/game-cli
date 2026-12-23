# A2 研究与复测入口

2026-12-23，以下研究以 A1 客户端为起点，A2 改动和实测见文末。漂移检查为 stale，共 560 文件。包含两端资源管理器相关变化，未刷新索引。所有 Unity 运行由主操作者在全新隔离工程进行。

## 已实测的框架边界

按 audit22/widget-test/README.md 直接编译两端当前 UIResourceManager.cs、UILoader.cs，各自 9 项通过，见 development-widget.log 和 miniwow-widget.log。开发源使用 ToLower，产品使用 ToLowerInvariant，并在 Shutdown 清理 SyncSprite 的 pending。两端 PreloadAsync<T>、运行时类型重载和 LoadAsync 空回调共享 BeginLoad。异步加载的真实消费者在回调前取得独立引用，预热只占一份。测试替身只覆盖所测 API，不能代替 Player。

在本目录运行 python -B repro.py。脚本读取 Miniwow MetadataSyncFactory.cs 的完整 SyncSprite 类实现，复用 audit22/widget-test 的替身和原始资源管理器，临时项目只模拟 Unity 对象和手动加载完成。见 repro.log 的输入哈希及逐步计数。两次预热产生一次加载和一份持有。A、B 绑定同图后共 3 份。解绑 A 后 B 仍显示，解绑 B 后仍为 3 份，预期 1。复用 A 后旧请求迟到未覆盖当前图，但旧图引用仍为 1，预期 0。最终原图 4 份，预期 1。

## 第二阶段移交

- 已复现。VMHeroCard 和 VMBattleDeploymentHero 使用 SyncSprite。UIWidget.ReleaseBinding 调用 UnSync，SyncSprite 在 MetadataSyncFactory.cs:301 起通过 LoadAsync 取得资源，替换时只改 pending，迟到请求直接返回，UnSync 清图但未归还资源。影响所有使用路径绑定的 SyncSprite，包括 FancyGridScrollViewCell.UpdateContent 的旧 VM 解绑及新 VM 绑定。旧图未覆盖与旧持有得到归还是两项独立结论。
- 源码风险。UISystem.LoadAsyncWidget 的泛型与 Type 入口分别在 491 和 537 行取得 GameObject，loadingMap 请求取消后只阻止旧页面创建。FinalizeCloseWidget 在 1028–1031 行解除绑定并销毁非缓存实例，未发现按路径归还 Prefab。最小场景为反复打开、关闭 cacheWidget 为 false 的 UIHero 或 UIBattleDeployment，核对相同 prefab 键和页面实例。另一条场景为首开加载未完成时关闭，再等旧回调。不得在业务页手工调用 Unload 来抵消框架持有。
- 源码风险。SyncImage 和 SyncRawImage 使用 Unload(obj)，其缓存查找使用 obj.name，取得时使用小写完整地址。需在同名异址和替换后复测。英雄和布阵的上述卡片使用 SyncSprite，不能把全部增长归于名称不匹配。

## Game 侧实施依据

development 的 UISevenDayLogin.Bind 绑定意图，Invalidate 更新展示。Miniwow 的 HomeSystem.Hero.OnRosterOpened 读取 HeroCard 快照后 Invalidate，UIHero.Bind 还需按原时机预热详情资源。当前每次 Bind 都从 backgrounds、qualities、trades 和 heroAbilityConfig.Values 拼接去重。GamePlugin.ReadConfigFiles 反射替换生成表对象，资源目录来自预制实例。可按配置对象身份和实际序列内容复用有序路径，并在每次 Bind 继续调用框架 PreloadAsync，确保失败和失效仍有重试机会。不可跨重载持有旧配置，不增加永久跳过预热的标志。

BattleSystem.OnDeploymentOpened 会在布阵就绪时关闭英雄页。OnDeploymentClose 只关闭布阵。UIBattleDeployment.RefreshHeroes 已检查 ID、战力、等级再决定重建，VList.Add 接入 SyncFancyGridScrollView，FancyGridScrollView.Add 每次更新全部现有 items，FancyGridScrollViewCell.UpdateContent 对每个更新的旧 VM 先 Unref 再 Ref。预填充 VList 直接绑定时需注意初始 UpdateContents 与增删时的 items 属于不同集合，不能在未核对刷新与滚动情况下替换绑定机制。

## 运行方法及限制

- 原始探针来自 audit22/core/AuditProbe.cs。可对隔离探针执行 python -B add_census.py 输入文件 新输出文件。调用者负责公司名、路径及隔离校验。附加字段仅在 count 或 full 测点采集，pending 记录未完成加载数，warmN.tsv 记录预热键，ownersN.tsv 记录两个页面的场景实例和图像组件到 Sprite 实例的映射。组件显示同一图不证明某次取得的责任人。清点会增加开销，不能当成无探针长测。
- 将 ui30.tsv、ui100.tsv 复制到本批隔离 run.py 旁。沿用原始启动、登录和弹窗检查，退出命令由 run.py 追加。两页各单独首开再做 30 或 100 热轮，按计划抽查逐键计数。布阵首开从英雄进入，此后复用既有 ReqHeroDeploy 业务事件测试布阵，最后额外同帧切换 6 个筛选，关闭后检查英雄已关闭，再重开英雄。此为事件路径，不代表逐次指针操作或双页长期同屏。
- 完成后运行 python -B ownership.py 原始标签目录 30 新输出目录，或将 30 改为 100。输出 census.csv、keys.csv、windows.csv、summary.json。退出码 1 为存在波动或实例异常，需检查具体键及原因。2 为未采增强字段且无波动。异常日志、状态错误、未完成或非空 pending 将拒绝核算。逐键净增按热轮结束减首次关闭统计，分位取线性插值。切页窗口在动作发出后至下一次动作前，单独列开关，清点窗口排除。整个缓存含同期后台活动，净增长不等于新增物理内存。
- 本批 Player 开关页数据见 [引用复验](../OWNERSHIP.md)，滚动与时序见 [录像对照](../ACCEPTANCE.md)。同屏与取消按证据分开判定。

## A2 实施及对照

- Hero/UI/UIHero.cs 在 Bind 保留原始预热时点。按 heroAbilityConfig 的对象身份存放无 Unity 引用的去重地址数组，表更换即使用独立结果，旧表无持有者时弱键不阻止回收。每次打开比较预制的三组拼接路径内容，发生变化则重建。每次仍走 PreloadAsync，已预热的同路径由框架判定命中，失效允许重试。配置由 GamePlugin.ReadConfigFiles 反序列化后按表换引用，假设该静态表未被原地修改。
- Battle/UI/UIBattleDeployment.cs 的 RefreshHeroes 保留原来条件、排序、成员、属性、点击索引和空列表。原 VList.Clear 与逐条 Add 会同步触发 FancyGridScrollView.Remove/Add → UpdateContents → Refresh → 可见格重绑。现在重建时先填充未发布的 VList，再通过 VM 属性整表发布一次。SyncFancyGridScrollView.Sync 通过 TryToArray 交付包括空表在内的完整内容，已发布列表不再增删。旧表仅作为旧事件源引用组件，业务不持有旧表。相同队列仍按行原地刷新选中与星级。不能同时在已发布列表上继续使用 Add/Remove，因为同步器增删路径另持 items。未改 VM、预制、关闭、动画或框架代码。
- [compare_paths.py](compare_paths.py) 离线提取两版清单计算，用真实预制三组路径和 570 行能力表核对。[两轮结果](paths.log) 的 133 个有序地址一致，配置替换、恢复、预制路径变动通过，预热后的 1,000 次清单遍历每轮从 7,704,000 B 降到 0 B。仅为 .NET 10 Release 的清单准备，不含实际 Preload 调用成本、Unity Mono 或整页开销。
- [compare_grid.py](compare_grid.py) 离线编译两版 RefreshHeroes、真实 VList、SyncFancyGridScrollView 和 FancyGridScrollView.Add/Remove。内存替身提供输入、模型、显示端计数，未操作存档。[14 组](grid.log) 的最终投影及次序一致，28 条初始可见数据整表更新次数 28 → 1，等级或战力变化 56 → 1，选中和星级变化保持 0 → 0。包括五职业、空表、恢复。该实验未模拟滚动定位、Unity 实例、布局或异步回调，仍需真实 Player 验证。
- 全工程 [verify code](edited-code.json) passed。UIHero 的 OX020 为原有 ShowSkill 无技能检查，UIBattleDeployment 无新项。[verify architecture](edited-architecture.json) 未通过，11 项与 [A1 前](../before-architecture.json) 的规则、路径和行号一致。git diff --check 两文件通过。源码前镜像为本目录两份 .before，改后 SHA-256 见两份离线对照日志。
- 以上调整减少无意义预热准备和重复重绑，未为已证实的 SyncSprite 归还缺失或疑似 Prefab 所有权问题添加业务规避。是否实现稳定持有者下逐键零增长仍按本批真实运行记录判定。
