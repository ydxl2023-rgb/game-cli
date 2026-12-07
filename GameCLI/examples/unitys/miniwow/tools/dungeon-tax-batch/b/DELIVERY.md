# B 税点、税页最小集成输入

2026-12-06。这些是隔离实现输入；B 没有改正式 Assets、源 Excel、存档或操作 Unity。M 负责语义合入、正式导表/制作、编译和实跑，R 独立验收。未把这些静态输入标为能力通过。

## 可集成补丁

- `tax-navigation.patch`：已先交 M；HomeTaxRuntime、HomeVillageRuntime 的场景附件和 Tick、HomeScene 两原税点序列化引用及 CalculateTaxRoute。M 已告已合入，不能重复覆盖。
- `tax-ui-runtime.patch`：HomeSystem 的最小订阅/清理/导航钩子、独立 HomeSystem.Tax partial、原入口 Widget/VM 的末尾增量、税主页/报告/报告行 UI 和 VM。主文件须逐 hunk 语义合并，保留 M 同时增加的奖励事件处理。
- `tax-editor.patch`：MiniwowTaxSetup 原生制作后处理。只供 M 统一操作共享 Editor；正式 UGUI 生成先 dry-run，再导入，再 Apply，最后分别对四个 VM 做正式 Metadata dry-run/生成。

`DELIVERY-INPUTS.json` 保存每个隔离新文件及修改前快照的 SHA256，不是正式最终候选哈希。新 VM 必须通过已有 VM 生成机制生成属性，不能手写其自动生成部分。

## 精确共享契约

沿 M 的 HomeTaxSave/HomeHeroTaxSave，调用 CapturePendingTaxes、CaptureTaxes、SubmitHeroTax、ReceiveTax、taxBalance；只读取原 HomeVillage 聚合。动态率从产品 `homeSettlementConfig[level].Tax`，原 1/2/3 级为 20/21/22；资格为 `homeTaxSettingConfig[60020].RequiredTaskID=60101`。四个文案别名为 TEXT_TAX_RATE、TEXT_TAX_ROW、TEXT_TAX_PENDING_ROW（TEXT_TAX_TITLE 可留在源表作静态本地化资料）。动态文案始终 CommonText.Get 后 string.Format，目标 CommonText 没有 params 重载。

主英雄 125 用 VillageSetting.ActorID，其他英雄用 RecruitHero.ActorID；M 已分配 127→9、139→10、143→11、138→12。B 没有向 ExploreDispatchHero 追加自动探索角色。待税时先等已有真实 dispatch Home，再安装 ActorEntity.FollowRoute；原 NavMesh 的实际末角到达、Actor Waiting、0.5 秒后通知精确 receiptId。集结/战斗接管停止且清除仅本附件拥有的路线，持久待税不清；HomeRuntime 释放演员及附件，无另加取消代次。M 在派探索处抑制待税英雄重发。

公共通知 HomeHeroTaxArrived 由导航片段声明。UI 业务请求集中 UIHomeTax.cs。领取金额和 Guid 随显示余额冻结；同余额重复点击是相同收据，成功后余额刷新。交税只转待税→税余额；手领税才发 HomeRewardsGranted，复用 M 扩展的原奖励队列。事件20钻/500金不由本页领取。税报告显示累计真实 entries；没有冒称每日归零、挂机或未实现掉落。

## 原作实际链路与目标重载

- `BuildingHeroStateGotoTax.Check/OnEnter/TaxProcess`：taxGold/税包非空→两个原 TaxPoint 的真实 MoveTo→0.5 秒后 RequestSubmitItem(heroId)。OnBreak 停移动及 timer，OnExit 停 timer。目标 `HomeScene.CalculateActorRoute` 原 NavMesh 和 `ActorEntity.FollowRoute` 克隆路点、ActorEntity.Update 到实际 Waiting；沿用真实路线/到达提交，批准差异为本地精确收据和持久待税，不能照抄网络表现无条件清零。
- `TaxProxy.RequestInitData/RequestReceiveTax/OnTaxUpdateNotice/RequestDailyReport`：余额、领取、逐英雄提交/记录分别消费；目标沿 Village Commit 统一收据。B 不复制 Proxy 单例或第二钱包。
- `UITaxMainView.Init/Refresh/OnClickReceiveBtn/OnHide`：原本并发 tax 与 idle；本产品只显示真实税源，整个未授权 idle 区及 info 入口不生成。`UITaxReportView.OnShow/OnRenderItem/OnHide` 的列表投影沿现有 SyncScrollRect/VList；本地保留累计记录，没有未经批准的日期清零。
- 已核目标 `UISystem.OpenWidget<T>(Action<T>, Transform)` 和 LoadAsyncWidget 的 loadingMap 所有权、CloseWidget(Type[])→CloseWidget(Type) 关闭加载所有权、TryGetWidget 的当前页面查询。页外 IsActive 校验，页就绪回调后刷新；不新增 loader 或请求代次。
- 已读目标 `UIWidget.Ref/Bind/Send`、ButtonClick(Button)→bool、SyncClick/UnSync、SyncInteractable Boxed<bool>、SyncScrollRect 的 viewport 单一 Widget 模板和 content 增删、WidgetMetadataPrefabGenerator.BuildTargetCandidates。ReceiveClick 与 ReceiveInteractable 共同匹配 ReceiveButton，不手写 Metadata。列表行 VM 保持同一 VList，只按实际行更新/增删。
- 已读 development 的 SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE 及实际 development UIHome.Bind。development drift 返回 stale（559文件、196变化）；没有声称全源审阅，没有刷新共享 baseline。当前选择机制以实际目标重载为准；不把历史文档里的旧框架代次结论拿来重复实现。

## 原资源与正式制作

`source-tax-ui.json` 由现有 `tools/first-battle/fidelity/exact/decode_ui.py` 直接读取同版 tax/common bytes，保存原组件、控制器、关系、文字、字体、原包哈希。`build_tax_inputs.py` 只生成 UGUI 输入/materials/imports，不写 Unity。12 次素材引用中 8 项以 PNG SHA256 匹配已装正式资源而复用原路径/GUID；其余是原独立 Tax 图片，M 正式导入。没有全屏截图。

原页面720×1560按1.5等比，保留中心关系映射到1080×1920，税源区原位置、按钮和报告保留；未授权的 idle 区及其说明不显示。报告行扩展为两行以呈现实际 gross/net/tax 状态，属于明确本地账本展示差异；源报告只有税款单行。原按钮覆盖解码另核：receive 是 CommonButtonBig 默认蓝 `common_button_2`，close 原 icon 是 `common_button_1`，report 是 Tax/cons_button_1。

原场景 `/RecoveredBuildingScene/BuildingRoot/Tax_60020` 的 EntranceBubble/Bubble = (-16.1,40,15.19)；Collider=(-14.61,35.71,16.70)，Y旋45°。原 BoxCollider `.../BoxCollider/2192__f9b622d536fc.json` 对GO PathID258，size(3.91,2.29,6.68)、center(.22,0,-3.13)。TaxPoint1/2 为原 Transform878/1119。Binder 序列化这些实际原节点，不用运行时 Find；仅制作时定位。

## 经济下界与未通过项

原怪30085..30089 Gold=5，30090/91 Gold=15。原五波全杀每路为115..205，均值160。21%税两人路每人净45..82；22%税两人路45..81，三人路30..54。白装110001..5原售价113。138零钱包在两人路两场最坏90不足、三场全胜保证至少135；三人路最坏需四场。初3号角+101003首奖1共4，若领138前已花2，只余2场，不能保证资金。必须按真实随机结果和路线算，不可挑seed、赠款或擅接号角供应。

原铜6011为 AuctionHouse，一铜10金、Never、Limit999999，无额外条件；缺24铜的合法成本240。原新号角商品虽然存在，未纳入批准范围，不实现购买。普通哨子商品及原 market 入口另按 M 安排核对。

静态输入 JSON 和手写新增行宽已检查，尚未完成 Unity 编译、Code/Architecture、真实点击、税点录屏、重启和独立验收。必须保留这些限制，不能以本说明签 done。
