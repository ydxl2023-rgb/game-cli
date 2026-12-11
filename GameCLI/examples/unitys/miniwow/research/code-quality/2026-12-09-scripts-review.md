# Miniwow Scripts 代码质量审查

审查日期：2026-12-09。总分 **7.3 / 10**。

后续：本报告保留优化前的审查基线。高频存档复制这一项已按用户确认的简单、低 GC 方案实施，具体改动与独立最终审查见 [局部优化审查记录](2026-12-09-snapshot-hotpaths-followup.md)。其他问题未在本次修改范围内。

第二项后续：页面加载失败回调已完成局部修复，见 [失败回调最终审查](2026-12-09-widget-failure-followup.md)。其他未列为已修复的问题仍保留原结论。

第三项后续：村庄交易实体与战斗 Runtime 的直接依赖已分离，见 [职责调整最终审查](2026-12-09-trade-runtime-followup.md)。业务规则与原成交时序保持。

第四项后续：铁匠、旅店、医院三页的实体输入已显式化，见 [页面输入阶段审查](2026-12-09-page-input-followup.md)；招募气泡也已由 HomeSystem 提供实时实体输入，见 [招募气泡最终审查](2026-12-09-recruit-input-followup.md)。本项列出的四个 Widget 共 11 处全局实体查询已移除，原问题按已列范围关闭。

第五项后续：UI 请求发送入口与公共消耗品组件职责已整理，见 [UI 请求入口最终审查](2026-12-09-ui-intent-followup.md)。按本次讨论取消 createdFrame 的强制要求，Miniwow 不补该字段；原判断据此修正。已列发送旁路及三处排队请求完成整理，本项按修正后的范围关闭。

第六项后续：五个重点类的职责整理已整体完成，见 [五类重构独立最终审查](2026-12-09-five-class-refactor-review.md)，已提交 `9cb57a5a`。

第七项后续：主界面数量缩写已复用现有配置中的完整文案格式，见 [数量文案优化记录](2026-12-09-amount-text-followup.md)。至此本报告原始七项按各自确认范围全部关闭；7.3分仍是优化前基线，未重新进行整体评分。

代码目录与编码格式较成熟，主要扣分来自高频全量存档复制、部分领域代码与运行时耦合、UI 依赖获取分散，以及统一 UI 请求契约未完整落实。适合继续维护和开发；增加玩法前应先处理这些边界，避免扩展成本随存档和功能数量增长。

## 范围与评分

目标为 `examples/unitys/miniwow/client/Assets/Scripts`。全目录共 271 个 C# 文件，其中 Config 下 51 个为导表生成文件，手写代码 220 个文件、35,949 个物理行。检查器统计为 36,169 行，差异来自每文件末尾换行的统计口径。

| 维度 | 得分 / 10 | 评价 |
| --- | ---: | --- |
| 代码目录与模块归属 | 8.5 | Systems 按玩法分组，UI/VM 基本归位，Config 与手写代码分开；少数通用控件已携带具体业务依赖。 |
| 代码结构与可维护性 | 7.0 | 顶层启动和系统生命周期清晰；Home 聚合及战斗展示类仍集中多类变化。 |
| 职责分离与依赖方向 | 6.5 | System 之间未发现直接引用；Entity 查询 Runtime、Widget 自行组装多实体依赖削弱了分层。 |
| 项目规范遵循 | 8.0 | 自动规则无 error，成员文档覆盖完整；UI 请求帧信息、发送入口及个别固定文案仍有缺口。 |
| 性能与失败路径 | 6.5 | 高频深复制有明确调用证据；部分 UI 打开回调没有按目标框架的失败契约处理。 |

五项等权平均：`(8.5 + 7.0 + 6.5 + 8.0 + 6.5) / 5 = 7.3`。这是基于当前静态证据的工程质量评分，不是功能完成度或发布验收评分。

## 检查方式与证据

已读取根目录、Miniwow 与 client 的 AGENTS.md，应用 development-rules、miniwow-project，以及 Core、Entity、Widget、Widget Extension 的相关约定。已读取 development 源码研究入口、SYSTEMS、CONFIGURATION、FRAMEWORK、AUTHOR-STYLE 与 GamePlugin 标准。

全目录执行代码规则和架构扫描；人工重点追踪 GamePlugin/RuntimeSystem/Master、Home/村庄事务、招募、旅店、铁匠、医院、任务以及战斗入场/战报/展示之间的调用。没有逐行审计全部 3.6 万行代码，没有执行 Unity 编译、Play Mode、性能采样或完整业务回归，没有修改客户端源码及资源。

实际执行命令（从 GameCLI 根目录）：

```text
node integrations/codex/cli/gamecli.mjs verify code --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3 --output examples/unitys/miniwow/.ai-debug/scripts-quality-code-20261209.json
node integrations/codex/cli/gamecli.mjs verify architecture --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3 --output examples/unitys/miniwow/.ai-debug/scripts-quality-architecture-20261209.json
python skills/oathx/references/development/index_sources.py
```

当前主机只有 .NET 10 运行时。首次执行因缺少 .NET 8 运行时失败；随后仅在本次命令进程中设置 `DOTNET_ROLL_FORWARD=Major`，使用仓库当前检查器运行成功，没有改动工具或系统运行时安装。

| 检查 | 结果 |
| --- | --- |
| verify code | passed；`oathx-code/13`；220 个手写文件；0 error、10 review。 |
| 规则 SHA256 | `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b` |
| XML 成员注释 | 检查器识别 4,311 个成员，4,311 个带文档；不代表注释语义全部经过验证。 |
| verify architecture | passed；`oathx-architecture/1`；271 个文件提供上下文，识别 12 个业务 System；0 issue。 |
| reference drift | stale；保留原始输出，未刷新参考源码哈希基线。相关机制以本次实际打开的方法为准。 |

原始证据保存在 Miniwow `.ai-debug/scripts-quality-{code,architecture,reference-drift}-20261209.json`；两项正式检查报告还保存在客户端 `Library/GameCLI/Verify/`，包含源文件 SHA256。代码检查的 51 个 Config 排除项与实际生成目录一致。命名规则另含自有 Assets/Editor 等资产范围，其通过结果不等于对 Editor 工具做了完整质量审查。

架构检查覆盖具体 System 类型依赖，不证明 Entity/Runtime/Widget 间依赖合理；接口、任意反射和动态调用没有完整语义覆盖。代码规则仅检查默认激活的预处理分支，GamePlugin 的 Player 分支没有经过本次编译验证。

## 具体问题（按处理价值排序）

### 1. [P2] 在帧更新和轮询中反复完整复制村庄存档

定位：`Systems/Home/UI/UIHomeRecruitEntry.cs:44、60`，`Systems/Home/HomeVillageEntity.cs:297`，`Systems/Inn/InnSystem.cs:448、455`，`Systems/Home/HomeVillageEntity.Inn.cs:29`。

`UIHomeRecruitEntry.LateUpdate()` 在场景可交互时，每帧调用 `home.village.Snapshot()`。该方法对整个 HomeVillageSave 执行 JSON 序列化再反序列化；存档含物品、招募、探索、战斗收据和最近完整战报等。这让几个气泡的可见性计算随整个存档增长。

旅店的 `UpdateMeals()` 每约 0.1 秒先取得 `before` 全量快照，随后 `AdvanceInn()` 又先取全量快照才判断有无状态变化。没有变化时仍至少进行两轮复制，页面打开后的刷新还会额外复制。

影响：主线程序列化和临时分配与总存档规模相关，增加 GC 和帧耗时风险。本次没有 Profiler 数据，不声称已经测得某个掉帧值。

建议：保留现有隔离候选与统一 Commit 的事务语义；将只读展示改为所需字段的窄读取/快照，业务变化时更新气泡资格，LateUpdate 只投影屏幕位置。旅店先以只读状态判断是否需要推进，再建立事务候选。无需新增第二套存档或缓存生命周期。

### 2. [P2] UI 打开失败回调未完整处理目标框架允许的 null

定位：`Systems/Home/HomeSystem.cs:298`，`Systems/Home/HomeRuntime.cs:181`，`Systems/Task/TaskSystem.cs:107`。

目标包 `UISystem.OpenWidget<T>()` 的实际异步与同步重载都允许将 `null` 传给完成回调，例如预制创建/绑定失败。`HomeSystem.OnOpeningOpened()` 直接把 widget 传给 `HomeRuntime.BindOpening()`，后者调用 `widget.BindScene()`；该路径会产生空引用并中断开场初始化。任务的 `OnAnnouncementsOpened()` 在队列非空时直接调用 `widget.Show(announcements.Dequeue())`，失败时也会抛异常，并已取走待显示任务。

影响：资源失败没有在当前业务步骤完成清理，Home 就绪流程中断，任务提示可能丢失。这里是核对目标框架契约后的确定分支缺陷；没有在运行时注入资源失败复现。

建议：按现有约定使用 `if (widget)` 包裹初始化，在失败分支明确释放业务展示所有权并沿用现有返回登录/失败通知；任务队列在展示成功前保留。不增加超时、请求追踪或通用兜底状态。

### 3. [P2] 村庄领域事务直接查询具体战斗 Runtime

定位：`Systems/Home/HomeVillageEntity.cs:881、902`。

`ExecuteBlacksmith()` 与 `CompleteEquipmentPurchase()` 直接通过 `RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>()` 决定是否可交易。业务实体因此依赖具体运行时注册状态；脱离场景验证交易规则时也必须满足该全局依赖。

这不是具体 System 之间的直接引用，所以架构检查通过与此问题并不矛盾。存档聚合拥有成本/产出的统一提交是合理职责；查询表现运行时的所有权属于编排边界。

建议：由 System/现有动作所有者取得战斗占用事实，并在交易入口完成当前步骤的可用性判断；实体保留余额、库存、英雄、收据和交换规则。需要进入实体的占用条件以明确输入表达，避免实体反向查询场景组件。

### 4. [P2] UI 自行获取多个全局实体，刷新输入不完整

定位：`Systems/Blacksmith/UI/UIBlacksmith.cs:114、347`，`Systems/Inn/UI/UIInn.cs:119、339`，`Systems/Hospital/UI/UIHospital.cs:99`，`Systems/Home/UI/UIHomeRecruitEntry.cs:57`。

四个 Widget 文件共存在 11 处 `QueryEntity` 调用。铁匠 SelectTab 自行查询 BlacksmithEntity、HomeEntity；旅店 OnProduct 自行查询 InnEntity、HomeEntity、TaskCollectionEntity，再调用 Invalidate。医院和旅店即使已接收刷新参数，内部仍额外查询任务集合。

影响：阅读 Invalidate 的参数无法得知全部依赖；页面选择逻辑与全局实体注册、多个系统数据所有权耦合，难以用独立输入验证展示，也不便复用。

建议：沿用 System 向 Widget 传实体/投影的现有方式，补齐一次刷新的必要输入；页签、选中项等纯展示状态仍由 Widget 维护。不要因此把所有投影计算搬进 System，System 不接管 VM。这里只读实体的行为不等于修改业务状态，也不能将约定的 `Invalidate(entity)` 本身判为违规。

### 5. [P2] 统一 UI 请求的帧信息和发送链路存在缺口

定位：`Systems/Common/UI/UIRequestEvent.cs:5`，`Systems/Home/UI/UIHomeRecruitEntry.cs:120`，`Common/ConsumablePagePresentation.cs:212、218`。

共享开发规范要求 UIRequestEvent 在创建时记录本地 `Time.frameCount` 为 `createdFrame`，反序列化保留原值。当前基类只有 `sourceKey`，扫描到的 72 个直接派生请求类均继承这一缺口。

招募气泡点击直接 `FireEvent(new RecruitOpenRequested...)`；公共消耗品页面的升级/前往按钮也直接派发领域事件。这些明确的 UI 业务请求没有经过 `UIWidget.Send`，不会执行框架 `DispatchRequest()` 的来源登记，事件定义也没有采用主 UI 文件中的 `Req<系统><动作> : UIRequestEvent` 契约。

建议：在共享基类补齐约定字段及反序列化语义；由所属 Widget 绑定组件的业务意图，经现有 Send 发送主 UI 定义的请求，System 再发布领域通知。保留立即派发时序，不机械改成 Post，不为此另建事件总线。

### 6. [P3] 变化集中在少数大类，partial 尚未形成清晰的职责边界

定位：`Systems/Battle/BattlePassageView.cs:665、1148`，`Systems/Battle/BattleLaneView.cs:507`，`Systems/Home/Scene/HomeScene.cs`，`Systems/Home/HomeVillageEntity*.cs`。

当前 BattlePassageView 为 1,618 行，BattleLaneView 为 1,341 行，HomeScene 为 1,184 行；HomeVillageEntity 四个 partial 文件合计 1,470 行，HomeSystem 两个 partial 合计 1,073 行。

扣分依据不只是行数：BattlePassageView 同时掌握编队按钮、世界角色和导航、传送门过场、房间状态、统计与结算动画；HomeVillageEntity 同时提供多个玩法的专用事务入口，并已混入 Runtime 查询。修改不同功能容易集中触碰同一类及其生命周期。

建议：优先在现有系统目录中按稳定展示职责提取组件/方法边界，并明确创建和释放所有者；保留村庄统一提交边界和战报驱动播放，不拆成多个独立存档，不新增无需求的 System 或镜像状态。此项是结构改进建议，不将大文件本身判为功能错误。

### 7. [P3] 数量单位仍有固定中文硬编码

定位：`Systems/Home/UI/UIHome.cs:330、333`。

FormatAmount 将固定单位“万”直接拼入显示文本。它属于业务选择和格式化的固定 UI 文案，不是日志或动态输入，应按当前规范进入 propCommonText。这也确认了自动报告唯一 OX016 提示需要处理。

建议：维护完整数量显示格式的稳定文案 ID，并由 UI 选择/格式化；保留原作的数量缩写行为。

## 已有优点与不应误判的内容

- 主要系统已形成 System / Entity / UI / VM 分工，VM 与 UIWidget 路径通过当前规则检查。Home/Common 为产品明确允许的目录例外。
- GamePlugin 的配置入口沿用 `cfgBundle/bundleSource → TextAsset/Bundle → IConfigData → Excel`，启动后再装配实体/系统；GameUISender、GameUILoader 同文件独立类符合产品约定。
- RuntimeSystem.Active 集中处理重复激活与失败停用；Master 常驻并通过配置 ID 装卸系统；没有把参考工程的旧直接 System 引用当作规范例外。
- 村庄事务使用隔离候选、成本和产出一起提交，再更新实体投影；任务奖励和战斗结算有实际收据机制。不能为了目录更整齐破坏这些一致性边界。
- 当前 BattleSystem.OnFinished 会先验证当前 FightRuntime 的完成报告身份，再调用 SettleFight。没有把旧版“开战即通关”等已修问题重复列为当前缺陷。
- UIInn 列表已按稳定商品 ID 判断成员变化并复用现有行；不能仅因重复刷新就推断重复注册按钮。
- 8 个 OX020 提示逐项核对后均有明确失败或可选输入语义，例如初始化拒绝不完整输入、未知事件返回 Locked、缺少奖励接收者返回专用结果；不将它们机械记为 8 个缺陷。
- OX017 是 GamePlugin 非默认预处理分支未检查的覆盖提示；本次未做 Player 编译，不能据此宣布构建失败。

## 参考机制核对记录

| 实际阅读入口 | 核对机制 | Miniwow 产品差异/结论 |
| --- | --- | --- |
| development GamePlugin.TryLoadAsyncConfiyFiles / ReadConfigFiles；目标 GamePlugin 对应方法 | 应用配置决定来源，按资源映射 IConfigData 与 Excel | 离线产品不安装无关 SDK/RPC；目标保留缺表/重复表失败与启动回调失效检查。 |
| development RuntimeSystem.DoLoadAsync；目标 RuntimeSystem / MasterSystem | 装配与业务就绪分开，帧末回调不代表资源准备完成 | 目标增加实际 IsReady 查询；不能按历史原方法复制其缺陷。 |
| development ShopSystem.Refresh / OpenProduct；目标 UIWidget.Ref / Bind / Send / DispatchRequest | System 协调实体与窗口，Widget 绑定与投影；统一发送入口登记来源 | 目标交易/剧情是 Miniwow 产品行为，UI 自行查询多个实体与发送旁路需要整理。 |
| 目标 UISystem.OpenWidget<T>、两个 LoadAsyncWidget 重载、CloseWidget(Type/Type[]) | loadingMap 拥有在途页面请求；失败可能回调 null；关闭取消加载所有权 | 不建议增加重复 generation 状态；回调缺陷依据实际重载而非方法名推测。 |
| 目标 XEntityManager.QueryEntity / TryGetEntity | QueryEntity 缺失时抛异常，不负责创建 | 不以添加无意义判空替代实体生命周期与依赖输入说明。 |

## 建议顺序

先消除帧更新/轮询中的全量存档复制并补齐打开失败分支；再统一 UI 请求契约、整理 Entity→Runtime 和 Widget 全局依赖；随后在新增相关功能时拆分已确认的大类职责。固定单位文案可随 Home 文案维护一并处理。

后续修改应针对真实机制增加必要验证：展示连续刷新不重复绑定，页面加载失败不产生空引用，旧存档/奖励收据仍可恢复，同一战报的结算身份保持一致；性能改善用代表性完整战报存档与 Profiler 数据确认。本次未执行这些运行验证。
