# B 独立验收准备，尚未运行

2026-12-06。当前 Unity 租约仍归 M。以下仅离线工具准备，不能计为新增能力、UI 或自然章节通过。

- `HeroActivationReviewObserver` 对真实 `TaskEntity.Claim → HomeVillage.Grant → HeroCollection.ActivateReward → Commit` 使用临时聚合与临时 key，30127/30138 × 新增、额外一份、已拥有、碎片溢出、后项奖励溢出、questValue 溢出，共12组；比较 live 原档/实体不变、旧 JSON 缺 pending 字段默认空、整个批次原子性、重复收据和匹配确认。临时对象及 key 在 finally 清理。
- `run_b.py activation-ui` 用明确声明的60753前置夹具执行真实任务领奖/原生获得页/普通金币奖励自然清理，并把实际提交但未确认的原字节单独归档后重启恢复；该原字节的来源含前置夹具，不称自然章节。拥有138不增加 regularCount、不自动部署、不把30138当库存保存。
- `equipment`/`equipment-insufficient` 明确声明既有装备和后章资格；最后第6/7人的部署与个人钱包实际交易走原生指针。不同英雄、职业、容量6/7、任务60540/60755，以及7人任务60754各自读取真实聚合；夹具不证明材料或钱包自然来源。
- `random-targets` 在声明7人资格夹具上实际将138加入部署、真实选关与集结；审原始三目标战报和同attempt再解析确定顺序。五敌最大1/3仅脱离live输入的通用参数夹具，保留原配置和报告，随后实际Back取消，检查无通关/奖励并完整重启。此切片不认证实际战斗播片；由A专项覆盖。
- `StageListReviewObserver` 通过实际绑定模型的 public `stageId` 属性选取原生行，并用 EventSystem 顶层射线与有限ScrollRect拖拽交互，不用stageId专用业务事件。
- `WidgetInspectorReviewObserver` 只选择实际原生prefab页面/子Widget并读取Metadata身份。配合computer-use实际Inspector截图与前后type/引用对照，不能仅凭Metadata生成判通过。

源机制复核：原 `TaskProxy.TaskReceiveRequest(Scene)` 将 `HeroActiveEffect` 从场景奖励分离交 `UIUtils.ShowRewards`，普通项走 `ReceiveChapterTaskRewards`；目标沿既有同聚合 Commit，把权属及待展示收据一起持久化，沿UISystem的OpenWidget显式回调、CloseWidget数组重载、Unref清理。该本地事务是服务端领奖回执的必要产品差异。重复碎片沿现有RecruitResult批准的10，不新增抽池或保底；正式138 InitialGold为0，未推断税金或收入规则。

已读目标 Widget `UIWidget.Ref/Bind/Unref/ReleaseBinding`、`UISystem.OpenWidget/CloseWidget/UnloadWidget`、`Metadata`、当前源生成器与 `WidgetMetadataInspector.DrawSyncType`。Inspector的type是权威、hash只是缓存；将检查实际重绘后type/组件引用不变并留Console。development漂移仍stale，未刷新基线。

最新离线编译：`client/Library/GameCLI/NextCapabilityBatch/acceptance/observer-b-preview-04/compile.json`，exit0，dll SHA256 `dd4cb174c7dd685281dfb83e4ffd3d2f4ad799b523f9fda774f2d32c2ceef41f`；明确 previewOnly，未操作Unity，未绑定正式冻结候选。冻结后重新编译及核对候选再运行。

工具的静态和编译验证不证明完整33项、首次三章、MW-028/029/031。自然第6名的既有真实五抽来源已独立保存于EARLY-D01，不将其扩展成必然命中承诺。
