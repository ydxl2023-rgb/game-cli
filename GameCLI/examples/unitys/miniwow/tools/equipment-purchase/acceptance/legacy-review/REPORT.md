# candidate04 旧战报与持久档兼容性复核

2026-12-07，R 的只读复核子 Agent。结论：可精确复用历史 ruleVersion 2/3、formatVersion 3/4/5 的生产 JSON 往返及显式旧播放迁移证据；不能用它替代本轮预约、召回、服务竞争和中途重启实跑。未发现本轮新增字段被误写为第二存档或使旧数字枚举改义。

本报告只审读文件并在本目录生成报告/索引。没有启动或操作 Unity、访问注册表、安装测试输入、恢复用户档、修改正式代码/配置/资产/任务状态，也没有 Git 提交、推送或发布。下面的新运行均明确归属于父 R 的已有独立执行，历史运行仍是历史运行。

## 冻结身份与审读边界

- equipment-purchase candidate04：6373 文件，manifest SHA256 `bc8b2ebaa92f93acd8c2ca9764b6892fb23bd4a928d7924449dda7a7ae458d9c`。本次重新逐项计算当前文件 SHA256，6373 项无不符。
- dungeon-tax candidate05：6343 文件，manifest SHA256 `5ced89d3c900bb9e239fc9de5d1f88c4d02e416a11d0f550363bb0d5af8bb176`。两份清单作者输入范围不同：31 同路径项变化、34 新项、4 旧 tools 输入未被新 manifest 收录；后者不是正式产品文件删除。完整路径与前后哈希见 INDEX.json。
- equipment03→04：6369 项不变，仅 HomeEquipmentPurchaseRuntime、HomeTaxRuntime、HomeVillageEntity、HomeVillageRuntime 四个源文件变化，无增删。已实际读四处 service-priority patch 及当前方法；变化在 Healing/Rest 对 Tax/Buy 的优先级和真实医院末角判断，不在战报序列化及税收公式。
- 已读共享规范、development README/SYSTEMS/FRAMEWORK、Oathx index、Home/Actor development 和 acceptance、Entity/Core，以及产品/适用 AGENTS。development 漂移检查返回 stale：559 文件、196 变化，原始输出见 development-drift.json，未刷新基线。此检查不是全量源码审阅。实际方法覆盖在下表，文件哈希在 INDEX.json。

## 历史原始证据重新核验

运行目录：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-174440-party-dungeon-runtime-declared-boundaries/`。该次执行冻结的是 dungeon-tax candidate04，前后 manifest SHA256 均 `c3ca415164ada893abeb9a4538016ad5fc9151eebb058d01be4ecc5d9d86aaad`，changed 为空。随后历史05的精确复用边界仍由 `tools/dungeon-tax-batch/acceptance/reuse-final-candidate05.json` 保留。

| 实际输出 | 原输入 | rule/format | 播放动作数 | 当时结果与本次文件核验 |
| --- | --- | --- | ---: | --- |
| actual-archive-roundtrip-0.json | candidate02-boundary-inputs/actual-legacy3-report.json | 2/3 | 56 | 原字段保留、canonical Capture 相等、播放定义完整、活跃聚合不变均 true |
| actual-archive-roundtrip-1.json | candidate02-boundary-inputs/actual-legacy4-report.json | 2/4 | 56 | 同上 |
| actual-archive-roundtrip-2.json | 20261206-110334-party-natural-fixed-battle/actual-committed-report.json | 3/5 | 62 | 同上 |
| actual-archive-roundtrip-3.json | 20261206-111052-party-natural-fixed-battle/actual-committed-report.json | 3/5 | 62 | 同上 |

逐份重算源文件 SHA256，与输出的 sourceSha256 相符；输出内嵌 source 等于真实原输入；递归检查原键、数组位置和值保留，typed 与 captured 的完整 JSON 结构相等。机器索引保留四份源文件和输出的独立哈希。这里的 Python 复核只校验 retained JSON，不冒称重新执行 Newtonsoft 或 Unity。

实际 helper 是 `tools/next-capability-batch/acceptance/FixedBattleReviewObserver.cs:182` 的 ArchiveRoundTrip：File.ReadAllText → JToken.Parse → ToObject<FightReport> → SerializeObject → report.Capture → CapturePlayback；它在前后序列化 village.Snapshot 比较活跃聚合。原 runner 在 `tools/dungeon-tax-batch/acceptance/run_runtime_cases.py:282` 逐份调用并断言四个结果。不是只引用上一份 REPORT 的摘要。

本轮与历史受测候选的 FightReport、FightModel/FightPlay 相关十个清单依赖全部哈希相同。尤其 format3 的 CapturePlayback 会在缺少 playback 时按已记录 caster/model/playId 显式引入配置；相关配置也未变，故这条依赖已检查，不能只凭 FightReport 文件相同省略它。format≥4 缺少冻结 playback 仍明确抛错，没有退回重算战斗。

## 实际方法、既有机制与必要差异

以下路径相对 `client/Assets/Scripts/Systems/`。

| 实际方法/状态 | 复核结果与沿用机制 | 本轮差异及判定范围 |
| --- | --- | --- |
| BattleEntry/FightReport.Capture、CapturePlayback、FightLane.GetMembers、FightAction 构造参数的 JsonProperty | Capture 是 Newtonsoft 深复制；legacy 单英雄仅在 members 缺失/空时走 hero；inputs 为 JsonIgnore。FightReport、FightRuleSnapshot、FightResolver 与05完全相同。 | mode 默认0仍 Fixed，旧 eventId/defId/taxRate 可缺省；不会把旧报告解释成随机201001。保留历史往返结论。 |
| Home/HomeVillageEntity 构造、Snapshot、Commit | 唯一权威仍 HomeVillageSave；从统一 PlayerPrefs 键反序列化，Snapshot JSON 深复制，Commit 先写 JSON/Save，再替换 state 并 Restore 现有集合。 | 本次没有另加迁移加载器。原随机 Assembled 重启转 Available、原招募钱包迁移和 settlement/inn 缺省流程仍可见。旧报告不因恢复而走 SettleFight。 |
| Home/HomeVillageDungeon.SettleRandomFight、SubmitHeroTax、ReceiveTax、ClaimRandomEvent | 此文件与05逐字节相同；按 event/attempt 收据结算，gross/net/tax 分账，真实交税与手领独立。固定 SettleFight 先按 mode 路由。 | 新预约不进入该收入/税/首奖契约；税路线时序确实变化，不能用旧公式证据代替本轮税点竞争实跑。 |
| Blacksmith/BlacksmithSave；BlacksmithEntity.orders、CapturePurchases、CompletePurchase、CancelPurchases | BlacksmithSave 与 B 保留的05源码逐类文本相同；其 base 文件 SHA256 精确匹配05 manifest。持久字段仍 nextId/shelf/equipped/forged/sold/revenue。orders 是未序列化的 XEntity 私有运行时集合。 | 预约有 purchaseId/equipmentId/heroId/recipeId/price/committed，不在 HomeVillageSave.blacksmith 内。成交经唯一 Snapshot/Commit，之后 MarkPurchaseCommitted 只保留动作等待；旧档缺 orders 不会复活预约。 |
| HomeVillageEntity.CompleteEquipmentPurchase/RecallEquipmentBuyer | 实际提交前检查战斗、Healing/Rest、待交税和 dispatch Home，并精确调用 CompletePurchase(purchaseId)。 | 新的柜台提交入口及召回是本轮运行要求，历史即时销售测试不能复用为柜台时点通过。 |
| Explore/ExploreDispatchSave、ExploreDispatchRules.RecallForPurchase/ArriveDispatch | 从当前 Git HEAD 读取的历史 ExploreDispatchSave SHA256 精确匹配05 manifest，再与当前类型比较；Save 类完全相同，旧 enum Home..Suspended 的0..6逐一保持，仅尾部追加 Recalling=7。 | 新召回改变 dispatchId/endTicks/phase，取消未完成事件，不制造完成计数；ArriveDispatch 要匹配原 hero/dispatchId/phase，才从 Returning/Recalling 置 Home。旧0..6身份兼容为静态通过；7的真实移动/重启需本轮证据。 |
| Actor/ActorEntity routeSpeedMultiplier、FollowRoute、Initialize、Update、WarpTo、Destroy | ActorEntity 由 Home actors 集合持有，不在 HomeVillageSave 中；倍率默认1，路线完成/WarpTo/Destroy恢复1。FollowRoute仍复制原导航点；第三可选参数0保留旧基速。 | 新11.2/9.6运动与动画速度是本轮变化，旧运动录像不覆盖。不存在从旧存档读取 Actor routeSpeedMultiplier 的路径。 |
| HomeTaxRuntime.TaxRoute、HomeEquipmentPurchaseRuntime.CounterRoute；HomeRuntime.OnUnloadEnter/HomeVillageRuntime.Release；BlacksmithSystem.OnDetive/OnSessionClosing | 两种 routes 均 scene attachment 私有临时字典，持久真相仍税收据和唯一村庄聚合。Home卸载先清购买路线/特效，再释放 scene/actors；Blacksmith停用与正常session关闭清 orders。 | 临时 route 不被序列化。未成交预约退出丢弃、已成交保留是明确离线差异，不称为原服务器断线算法。父R的Return/重启/竞争检查承担动态清理判定。 |

目标框架实际核对：XEntityManager.CreateEntity 的 Type/泛型重载均实例化并注册；RemoveEntity只移除管理集合，不等同于调用 Destroy，所以这里实际清理还依赖 Home 卸载与 Actor.Destroy；XEntity.Destroy 只清组件。没有把框架 RemoveEntity 当自动清空预约的证据。目标 Newtonsoft 包3.2.1（13.0.2）的实际 Runtime XML 已核对 SerializeObject(Object)、DeserializeObject<T>(String)、JToken.ToObject<T>() 与 DeepEquals 重载；没有虚构带额外 options 的调用。development ShopEntity.ConfirmPurchase 的确认重检可复用，样例即时交付不是原世界柜台流程。

## candidate04 的已有实际旧档补证

父R保护源 `client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/typed-after-normal-return.json` SHA256 `4d6970b59c764502f40cf801b8fc9301103560e8d5f1ffe9319ed65cdad5d8bc`。其 lastFight 为 stage201001、rule3、format5；blacksmith JSON只有六个既有字段，无 orders。

只读核对父R的三组已结束运行：115619 rest-tax、121849 insufficient、122616 postcommit-restart。三组 candidate-before/after 都指向本次04 SHA，changed为空；exact-input-actually-loaded 的 lastFight 与保护源对象完全相同。各 full-native-namespace-restored 与本次 full-native-namespace-stopped 七项逐值相同，base64解码后的村庄生产 JSON 字符串与保护源字符串逐字相同；final-editor-status 均 Stopped，restoration-summary 均 activeBackup=false。原始文件各自哈希已收录。

这补证实际新候选能加载并保留当前 rule3/format5 原战报，不意味着三组 fixture 都是自然来源，亦不把 scoped-result 中 productAcceptancePassed=false 改成全产品通过。122616 的购买提交前置由父R专门记录；本子报告只确认旧战报加载与最终恢复，不扩称该交易首次提交也由04实跑。

## 可复用与仍须独立判断

| 范围 | 判定 |
| --- | --- |
| rule2/format3、rule2/format4、rule3/format5 原字段/动作/播放定义/JSON Capture | passed，保留历史独立运行并经本次精确依赖复核；没有重复安装旧档实跑 |
| 新旧固定/随机报告分类与既有收入/税收据契约 | 静态兼容通过；旧计算/序列化证据有效，Gather新取消预约需本轮判定 |
| BlacksmithSave、旧dispatch数值0..6、运行时字段不入村庄持久档 | 静态通过，有匹配05哈希的真实旧源码对照 |
| 当前rule3/format5实际加载、完整native七项与生产JSON恢复 | 父R已有04执行提供补证，本次重新核文件/精确值；未操作Unity或注册表 |
| 预约取消A→B、同件/同人竞争、Recalling=7、途中服务/税点竞争、实际速度、购买前后完整重启、资源清理 | 交父R按本轮原始轨迹/录屏/边界报告签收；历史JSON不能代替 |
| 04上的真正新档连续六章 | 本报告没有执行或签收。05唯一真新档历史六章事实保留，不改写成04新档 |
| Inspector全量目视、全源码人工审阅、Player构建/远端服务器算法 | 未覆盖，不宣称通过 |

全部机器证据见 INDEX.json；可重跑本目录 build_index.py 只读重算。报告不更新任何工单状态。
