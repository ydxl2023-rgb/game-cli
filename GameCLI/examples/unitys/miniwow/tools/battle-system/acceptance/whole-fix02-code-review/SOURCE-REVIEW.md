# MW068 末轮前 · 第 2 整轮产品集中修复独立源审

**SOURCE PASS，限四份产品源码和六条原生引用请求。** 基准 518cc153c9c773c8a85da83debd00a1c0666ac8787574435c91c66d43adf11dd。实核 B-CONSOLIDATED-02-FINAL.json，SHA256 6a504b85535a0948e6abf496cbe6d68b8d3462ce8a7e3372b8bdc8be597f799d，14 个 sourceManifests 引用哈希均相等。四份原始源码、目标源码及离线编译快照一一相符，见 four-source.json，SHA256 e762b297ec053c7380e5b632da1443734834555021b371c0157fd7868bb5af26。未执行 Unity、CLI、工具或现场写入。不签外置工具、实际预制保存、真实命中、动态表现、运行时 Console 或全系统。

## 原始机制及本地差量

按 development-rules、原作风格、开发学习文档、Oathx Battle 验收及开发、Widget 与 Actor 相关条款，重跑源码漂移检查为 stale 559/196，未刷新。原证据参见 whole-r02/ISSUES.md、label-readback 两报告和 whole-mechanism-readback-r02/READBACK-21、READBACK-31-32。

1. **BattleHealthIndicator fa46b138**。原 UIBattleCharacterAttr.OnAddBuff、OnRemoveBuff、RefreshShowBuffs 按存活加入顺序首次去重，前三图加省略；UIBattleBuffDetailView.Refresh 对 ShowSort 稳定排序。目标保留本地战报 buffId 与 sourceId 复合键，以新增有序键列表补足字典复用空槽不能维持存活顺序的问题。新键追加、既存键更新不移动、未知触发不补造、删除只去指定键，Detach 同时清空。CaptureBuffs 按该顺序过滤并按 ShowId 去重。既有 BattleNumberPresenter.RefreshBuffDetails 依实际 owner 转交，UIBattleBuffDetails.Invalidate 保持 OrderBy 同级顺序，已有行更新、移除多余行。未改变战报输入、数值或实际 Buff 持续规则。无必要以字典原始遍历次序代替玩家实际可见图标。
2. **BattleLaneView 6f16fe14**。原 BattleCharacterEntity.MoveInTeam 第 626 行拒绝非 Live，UIBattleCharacterAttr.OnDiedOrFled 淡出，OnMoveInTeam(false) 才淡回。目标 Open 与 AttachIndicators 的 alliedHealth 和 alliedBars 都源自同一 formation.GetMembers 的实例 ID。真实动作按 change.instanceId 写回 alliedHealth。仅在 FadeHeroHealth 恢复正可见度时过滤生命为零者，进入换波的淡出、死亡 0.5 秒、实际复活 0.1 秒独立 Fade 和战斗时钟未变。没有以删实例或改 HP 消除空条。
3. **BattleFightHud 0d58d562**。UIFight 原根的 Surface1、2、3 分居 1、3、5，BattleNumberLayer 为 6，UIBattlePassage 实例为 17。原 FitBattleLane 将整条 overlay 放回 Surface 下，导致 NumberLayer 后画。新做法只将结束子树放回 Passage 的 LaneOverlays 下，按实际 Surface 中心及尺寸定位并拉伸对应 Shade。Boss 条与路线详情仍在各自 Surface，数字和血条仍用原 BattleNumberPresenter 的 layer；LaneEnd 子图 Shade 和 ResultSeal 保持非射线，RouteOutcome0–2 动画仅写它们的 alpha，采样根和相对路径仍成立。Show/Hide 对 lanes 的统一显隐适用于移回的结束层。
4. **UIFight d95a983d**。原 UIGroupBattleCom.Init 使用 BattleName，来源 GroupBattleCom 文本右侧 9 设计单位、右对齐及随文字宽度响应的背景。新 FitStage 仍读原 NameTextID，经同一 Text.preferredWidth 加文字边距、维持背景与初始宽差，标签及背景都按右侧安全区偏移。ShowLane、Begin 及尺寸或安全区改变沿既有 FitBattleViewport 调整。未根据关卡写死名称、改原表或改变排行和结果。

## 引用与命中边界

独立只读解析现有 UIFight 和 UIBattlePassage 原文件。三个 stageBackings 按 Surface1 至 3 为 2880691852476766485、8544276269546495509、8160978433092258417。laneShades 必须用外层嵌套实例 5079976666830382219 对应原 GUID 2b18267b8f886a34d86d5955b76ddaf8，Shade0 至 2 的源 RectTransform 为 2364370353360990185、4714539402901265129、6092275719075853983。均与封包相符。源 fileID 不可直接充当外层本地引用。两个新增私有 SerializeField 数组均须完成正式保存、重新加载、递归引用核对，缺任一会阻断实际布局。

StagePlate 本来可射线，仍属更低的 Surface。新前景 Shade、ResultSeal 不抢射线。现有 BattleCharacterAttr 的透明 Details Button 可射线，Attach/BindBuffs 通过原 Button 监听，CanInspectBuffs 仍需已附着、alpha≥0.5、有可见状态。Detach 关闭持有的详情并移除监听。仅凭层级和监听不能证明运行时前景命中。保留实际第 21 项的六键五行、同窗清空还原、关闭及真实点击证据要求。第 31、32 项需同时核早波死亡者后续不复显、另一成员实际复活、活人图标、结束紫条与相邻路可见，按原速度、时钟及旧回调门禁实测。长短标题的实际字形、安全区和原随机/固定代表画面仍需独立媒体核对。

离线 concentrated-02-c 记录 537 源、151 引用、exit0。hud/code-verify.json 覆盖 3 源 244 成员，无 issue；未把它扩签为全部 4 源的新正式检查。现差量未引入跨系统具体调用、新事件、独立时钟、硬编码展示文案或业务防御状态。原结算、收据、经济和配置继续按未变范围复用。最终 Q01–04 须结合实际整轮候选和正式检查复核。
