# 旅店 UI / Home 世界机制与集成交接

本轮为 MW-064 的实现工作记录，不是独立验收结论。A 负责 Inn UI/VM、Home 世界适配及正式 AssetDatabase 作者；共享存档、Inn 规则/调度、公共事件及 Excel 由 M 合并。Unity 的编译、作者 dry/write、Play 和录制均由 M 排队，A 没有执行共享 Unity 命令。

## 实际参考与差异

已读根/产品 AGENTS、产品 Skill、用户列出的系统计划与交付、共享 development-rules/AUTHOR-STYLE、development 的 README/SYSTEMS/FRAMEWORK/CONFIGURATION、Oathx 的 core/entity/widget/widget-extension/avatar。源码漂移执行结果为 stale，559 文件；没有刷新基线，也不宣称完成全库逐行审查。

实际原方法及哈希见 `source-ui.json.methods`；原 FGUI 组件、图片 URL/路径和哈希见同一文件的 `components/assets`。`inspect_source.py` 只读取提取包，不导入 Unity。

|原方法 / 类型|沿用与目标|提交、取消、清理|
|---|---|---|
|`BuildingHeroStateGotoRest.Check/OnEnter/OnBreak`|一般耗尽与 60110 例外由 Inn 规则判定；HomeInnRuntime 只消费真实 visit，使用原 RestWaitPoint、insideUnitCircle 半径 2 与 Actor 路线|未到店不收费；世界到达带 visitId/heroId/phase 交回 Entity，旧路由不可替新访问提交|
|`BuildingHeroStateRestQueue.OnEnter/OnExit`、`BuildingHero.HandleNotification`|实际满员/缺货/本人钱不足等原因由 Inn 保存，Home 只显示相应原等待语句；M 在补货/结束后重检|A 不新增 FIFO 或第二套英雄 AI；高优先级动作拿走世界路线时仅释放本场景路由所有权|
|`BuildingHeroStateRest.OnEnter`|实际走到 RestPoint 才由 Inn 到达复核消费；GoingToRest 是真实保留名额|世界不写钱包/库存/恢复值；本人身份一直按 heroId，不按列表下标|
|`BuildingHero.HeroStartUseConsumable`|Dining 才隐藏实际英雄；HomeOpeningScene 与 TownActorBinding 均读逐英雄已付费状态|GoingToRest 仍显示真实行走，Leaving 恢复模型；隐藏 Shape 不重置 Actor|
|`BuildingHero.HeroFinishUseConsumable`、`BaseBuildingController.GetExecuteHeroOffsetPos`|恢复后在原 RestPoint 加 Hotel 原 15 槽随机偏移；独立 MoneyFloat.in2 使用真实恢复单位，随后立即释放下一动作|INN-R03 修正为启动独立反馈后同帧报告 Leaving→Complete；不等待 1.75 秒动画才准探索。不新增离店回走|
|`UIConsumableShopView.Refresh/OnRenderConsumable/OnRenderMaterial/RefreshDetail`|按完整 Goods 顺序投影产品/原料，默认最后产品详情、实际库存和最终售价；原组件素材与既有页面继续复用|只在配置成员改变时更新列表成员，普通刷新修改现有 VM；原手动每批提交后播放 3 秒制作和 0.5 秒原料飞行|
|`UIConsumableShopView.AddHero/RemoveHero`、`UIConsumableHero.SetHero/OnUpdate`|实际 Dining 身份使用原 BodyIcon 与各自持久 start/end 倒计时；新增 VMInnDiner 与手动选择器 VM 分开|房间角色是原 BodyIcon，不用同一主英雄 Spine 代替全部消费者；每个 VM 保留真实 heroId|
|`UIConsumableShopView.OnClickAutoCraftBtn`|原自动开关控件发送持久 enabled 意图；业务节拍、目标和在线所有权由 Inn 持有|用户批准的目标 10、3 秒/批、1:1 和不离线追产为本地规则；关页仅结束页内动画|
|`BuildingGameMode.TriggerEnterBuilding`、`BuildingPlayer.ReceiveResAnim`|实际玩家进入原旅店触发范围，PeopleBubble+1.5 起飞 5 币，0.1 秒间隔、0.25 秒二次曲线、玩家+1 终点、中点+2 控制点|复用现 UIHomeHospitalEntry 原流程，在 0.5 秒回调请求领取，0.75 秒清完余币；没有新增页内领取捷径|
|`BaseBuildingController.CreateMoneyFloatCom`、`UIMoneyFloatCom.Show`|本次真实付款在建筑 tips+0.5 飘实际 paidGold；领取成功结果在玩家+2.5 飘实际入账；恢复在实际英雄+2.5 飘 recoveredPower|in/in2 原全部轨道经现 BuildClip 制作。FloatVisual 只持有独立表现，跟随现有 Transform，下一餐/下一探索不截断，动画自然销毁，Home 卸载 Clear|
|`UIBuildingPanel` 及现产品医院升级效果|Inn 沿既有通用升级事件；UIInn.PlayUpgrade 只转发原提交效果，正式作者复用医院已安装原 Glow/Commit 资产|原 Inn prefab 没有这两个新引用，作者补齐独立隔离舞台。没有新增升级规则或第二升级页|

现有“安排英雄用餐”是已批准手动输入适配；本轮仅把它扩为实际已拥有英雄选择器，显示本人钱包/唯一行动力单位、可取消的未付费访问。角色自动服务仍由 Inn 判定，不从 UI 发起自动恢复。该选择器是本地输入扩展，不能宣称为原服独有页面。原有收入按钮不增加到内页。

## 框架实际契约

- 读过目标 `UIWidget<T>.Ref/Unref/Bind/ReleaseBinding`、`MetadataSyncFactory.VList/SyncGroup/SyncScrollRect`、`SyncFancyView/SyncFancyGridScrollView` 与 UIShop/UIShopOffer 成功调用方。采用现 SyncScrollRect：原型是 viewport 直接子节点，实例进入 content，Ref 绑定实际 VM。没有复制列表创建/解绑框架。
- 读过目标 UIWidget.Send 的实际请求重载，细胞通过稳定产品/英雄 ID 构造 UIRequest；系统不持有 VM。VM 源字段由已安装 WidgetGenerator Roslyn analyzer 正式生成，不写 `.g.cs`。
- 原 UIInn 的 29 个绑定字段保持顺序，新增列表/开关/选择器/飞料字段仅追加。原料/产品共用 VMInnItem；真实房间消费者使用窄 VMInnDiner；手动身份/资格输入使用 VMInnHero，避免虚假展示占位。
- 固定场景点/模板/文本引用由正式作者写入 private SerializeField；运行时没有按节点名查找绑定。世界角色继续通过既有 HomeEntity / ActorEntity / ActorShape，未创建并行世界或钱包。
- HomeRuntime 卸载先释放 HomeVillageRuntime 的路线/独立反馈，再清场景/Actor。HomeInnRuntime 的退出所有权只保留当前 Leaving 的 visitId，Clear 清空，避免 INN-R02 的长会话累积。
- `InnHeroArrived/InnIncomeEntered.routeOwner` 携带真实 HomeInnRuntime 附件；HomeVillageRuntime 只用 ReferenceEquals 检查现 inn 引用，HomeRuntime 另要求真实 Ready。沿现 BattleAssemblyReady.owner 的实际对象所有权，没有增加 generation、会话镜像或计时。InnSystem 在当前 Home 附件仍存在时才处理，已退休世界的 Post/到达不能在新登录附件里收费或领取。

## 正式制作与证据入口

`Assets/Editor/MiniwowInnSystemSetup.cs` 通过 AssetDatabase/PrefabUtility/EditorSceneManager 操作既有资源，保留 prefab、图片和 clip 的现有 GUID；没有手写 YAML。可由正式 UnityCLI 调用 `InstallWorld(bool)` / `InstallPage(bool)`，或 M 通过原有 Editor 请求队列传入：

```json
{"operation":"world","dryRun":true,"resultPath":"<本机绝对原始结果路径>"}
```

队列位置为 `client/Library/GameCLI/InnSystem/setup.request`。每个操作先 dry，再 write；page 的正式 Metadata 由目标包 `WidgetMetadataPrefabGenerator.GenerateAt` 逐个 dry/write，并追加原始返回到 `Library/GameCLI/InnSystem/metadata-evidence.jsonl`。

- World：原 RestWait/Rest、Hotel_60017/PeopleBubble/Bubble、现玩家/逐英雄 Shape、原 ChatCom、原 MoneyFloat.in/in2；新增 10 张高档原料/食物正式图标，原路径/哈希由 source-ui 及 B 配置验证器核对；旅店人数与待收标记复用已经恢复的共享建筑标记。
- Page：产品和原料完整水平列表、原房间 BodyIcon/cd、原自动开关、手动已拥有英雄选择器、原物品详情、GUID 不变的旧 UIInn；房间原三层 Spine 保留。
- Metadata 路径：`UIInn/BusinessVisible/ProductPanel/ProductsVisible/Products/Viewport/ProductTemplate`；`UIInn/BusinessVisible/MaterialPanel/Materials/Viewport/MaterialTemplate`；`UIInn/Room/Diners/Viewport/DinerTemplate`；`UIInn/HeroesVisible/HeroPanel/Heroes/Viewport/HeroTemplate`；UIInn 根及新增 Home 世界标记。

原作者 `MiniwowInnSetup` 是旧首版输入，不应在本轮完整 page 之后重新运行以覆盖列表；当前完整作者为上面的 MiniwowInnSystemSetup。页面布局、输入、房间人体图尺寸、长屏/安全区、原动画可见性及 Inspector Metadata 都必须在正式候选由 M/R 检查，A 的源码/作者完成不能代签通过。

正式布局输入由 `tools/ui-adaptation/build_rules.py --asset UIInn` 窄生成，其他 31 项现有规则逐值保留；完整作者改动后的详情、手动入口路径已同步。`MiniwowUiAdaptationSetup.ApplyInnLayouts(bool)` 仅处理 UIInn 和既有 Home 入口，原始报告使用独立 `inn-` 前缀。选择器内容继承 HeroPanel 的安全区，详情和手动入口继承业务根/Header，不重复套安全区。

手动制作的 3 秒仅禁本次被点的实际产物材料卡；其他配方与自动生产保持输入。该页内误触保护使用非持久的展示时间，不是消费/恢复或经济提交时钟；自动制作不续延手动冷却。飞料在下一渲染帧根据实际 productId 读取当前绑定材料卡的坐标和图标，不回退到首档或上一次手动点击坐标。

## 独立缺陷修复范围

- INN-R01：重启的 Dining/Leaving 只从既有存档恢复到原可达 RestPoint，覆盖医院/recruit/dispatch 的默认出生投影；不改变 deadline、钱、库存、收据或行动力。Leaving 原偏移只在该场景首次启动一次。
- INN-R02：退出 visit 的表现所有权随当前有效 Leaving 集合回收，卸载彻底清空。
- INN-R03：动画与下一动作分离，启动恢复反馈后立即确认释放服务；Inn 暂停时同一到达可重发，Warp/Float 不重复启动。新动作/新访问不销毁旧 Float；Home 卸载才释放。

以上修复由 R 提出、A 修改；全部仍须 R 在 M 冻结候选后按影响复验。早期非主真实链由 R 独立执行，不能据此替代最终主英雄/多容量/高级参数/UI 的完整验收。

M 的 `complete-presentation01` world 作者 write 曾因错误遍历 BlacksmithHero 全 57 条展示配置而在 RecruitHero 查不到身份，保留原始 NRE；此错误属于开发作者，不能计为运行验收。已修为只使用 Village 主英雄和现有 RecruitHero 六条实际 Home 支持身份，并在 dry-run/任何导入和原节点销毁之前预验证其 ActorShape 挂点，write 只消费预验证映射。失败发生在 scene Save 之前，旧 Home 场景保留，没有用 Git 回退文件。
