# 探索成长与必要号角供给：实现依据

2026-12-07。A 的隔离源码在 `staged/`，M 单写产品 Excel、公共存档、正式资源及 Unity。本文是源码研究/实现记录，不是独立运行验收；R 执行后的真实结论另记。

## 原过程到目标已有机制

|原输入/状态/动作/提交/取消|目标已有机制与本批沿用|必要差异/边界|
|---|---|---|
|`UIExploreMapView` 的 ExploreLevelBtn 使用区域当前/下级配置ID打开升级页；成功通知更新显示|地图仍是已交付 `UIBattleEntry`，M 增加原控件入口与动态等级；事件传区域ID，ExploreSystem 负责 popup|只区域1，本批不做区域切换或搜索整套 MW-046|
|`UIExploreUpgradeLevelView.OnShow/Refresh/RefreshUpgradeCost/SetUpgradeProbs`：当前行 UpgradeNeed，真实库存/当前及下级、各品质权重按总和转概率，点击够才请求|`ExploreEntity.ReadLevel/NextLevel/UpgradeLevel`；`HomeVillageEntity` 唯一 Snapshot→Commit 事务；Widget/VM/Metadata 只投影/发意图|旧档没有 `areaLevels` 时只读原初始行，不构造第二存档或经验系统；消息携 expectedCurrentId，重复/旧消息在扣费前拒绝|
|`LevelProxy.RequestAdventureRandomEventLevelUp` 发送 areaId，ack.current/next/dropList 才刷新；`UIExploreUpgradeLevelTipsView.OnShow` 逐项显示真实奖励与新/提升品质|同次村庄事务扣当前行成本、写下一行ID、发下一行Reward；成功后才开原成功页；没有另发一次奖励的回调|区域1原ID1/2/3均读取。1→2扣83003×1，进入2奖励70008×50；2的真实next3/蓝100%仍显示，AllowUpgrade=false明确本阶段未开放，不能把2称原max|
|`ExploreSystem`：真实世界派出→原曲线路径移动→实际事件状态→按 tbglobal 毫秒等待→SettleDelayModify/RequestHeroArrive→下次移动；Leave回原点，再交世界所有者|现有 ExploreDispatchRules/Save、HomeExploreDispatchRuntime、ActorEntity/Shape、地图原movieclip/行动力段复用；只在Executing完成的同一村庄事务扣pending体力、加count、产出/发现|沿用已验收三采集子集、capacity5、每完成消耗1、初始采药8秒适配不变；不增加未知狩猎伤害/经验/掉落。持续三事件时长来自原1.599/7.267/2.499秒；现有地图状态与时钟不依赖页面是否显示|
|原 `LevelProxy` 采集通知只含服务端给的 stamina/heroExp/heroLevel，采集 TypeEffect=null；`tbadventureyield` 是离线收益定义，不能作每次掉落|在原Executing完成点加现有next.items，和体力/count共一次Commit，不建产出账本|用户本批另行明确批准：采药77001×1、钓鱼77011×1、采矿76001×1；不是恢复的服务器数量，不从111/166/218离线收益表换算|
|原副本create通知含defId/id/xy，等级表只给品质权重，客户端没有原发现率/触发算法|现有 DiscoverRandomEvent 单个未处理实例约束保留；已Available/Assembled/Reward实例原样保留，只有没有未处理事件的真实完成点产生新实例；选定def/位置/唯一eventId一起落盘|用户明确批准：每个合格完成点一次机会，按当前等级权重抽品质、再从同品质正式配置取实例，不保底、不重进重抽。原首次普通60432技术开放条件保留；普通/绿色都此门槛；权重2级20/80不等于必绿|
|原 BuyStrengthPage 只关/买；`UIBuyStrengthView.OnShow`请求剩余次数/下次恢复时刻，OnHide停止页面秒钟；购买重查次数和钻石|ExploreSystem现有session clock推进现有库存；`ExploreHornSave`附在同一个ExploreSave，wrapper只在NeedsHornUpdate为真克隆提交；页面显示真实deadline，没有第二恢复计时器|原 tbglobal：100钻→1号角、每日10、上限20、3600秒恢复1。服务器日界客户端未实现；用户明确选择UTC+8零点。旧档首次now+3600，不补历史。恢复独立于页面开关|
|`LevelProxy.RequestAdventureRandomEventStaminaBuy`成功ack后`UIUtils.ShowRewards`→原Common/RewardPage；购买反馈不是再次奖励|唯一purchaseId收据与钻/号角同次Commit；只有Applied新结果打开UIExploreHornReward，replay不重复奖励/反馈弹窗；普通关页不退款已提交值|只补本批合法号角供给入口，无额外商城、赠币、全体力系统|
|原 Common RewardPage.in转调RewardPanel.in，RewardItem.in缩放；close背景关闭，资源随页释放|复用现有MiniwowBattleMapCellSetup.BuildClip及当前Ease5/26/29精确烘焙；ExploreRewardMotion仅OnEnable播放/OnDisable停止，原生Animation和PrefabUtility保存|原RewardPanel标题/板淡入和BackOut/BounceOut保留，item0→.8的.25秒保留；没有动作结束再发经济结果的回调|

## 原始 UI 与资源

`prepare_level_ui.py` 复用已验收 `tools/first-battle/fidelity/exact/decode_ui.py` 的实际 package/component 读取器和原图 padding/scale9 机制。`level-ui-source.json` 记录包哈希、原 component itemID、子节点几何/控制器/transition，以及每张原图来源/像素哈希/输出/复用路径。

新页面均为原独立控件与素材；没有整屏贴图。Canvas 1080×1920，MatchWidth=0，root拉伸；原720×1560坐标参考只作为safe region内的中心关系，不成为全局2340高度。Common RewardPage底部说明按原bottom relation改为安全区底边99画布单位；原Tips Rewards节点是1114×173且父scale=.6，因此实际可见宽1002.6，未重复缩放子CommonItem。

原ExploreUpgradeLevelPage、ExploreUpgradeLevelTipsPage、BuyStrengthPage本身transitions均空；CommonPopupMiddle也没有in/out，未凭空增加等待。只有原Common RewardPage链有上述原动作。

另核 `GComponent.Setup_AfterAdd` 的 block4实例controller/property覆盖及 `GButton.Setup_AfterAdd` 的 block6标题覆盖。原UpgradeBtn的color page2选择common_button_4（红），BuyStrength.buyBtn page1选择common_button_3（黄），两者不能沿用CommonButtonBig默认蓝。按钮标题“升级/购买”与号角页标题“号角”也由该原实例覆盖核实；`RepairColors`仅修这两页源控制器色/描边，保留Metadata与几何。该局部修正不要求重跑经济全链。

主升级五品质行固定数量/顺序，用已有SyncGroup，五个子Widget分别正式生成Metadata。成功页只显示正权重品质，用已有SyncScrollRect与一个模板，原控制器sprite[]由AssetDatabase序列化；奖励同样用既有列表机制。69张原依赖中能按相同像素哈希找到现有正式资产的直接复用，不重导。当前同名`Common/Icons/common_bg_21.png`与原padded像素不同，明确保留旧资产；新精确padding保存`Common/Icons/OriginalPadding/common_bg_21.png`，不覆盖其他页的GUID。

## 目标框架、重载和漂移

开发入口/作者风格/配置/系统/框架章节及core/entity/widget/widget-extension/bundle技能已读取。主Agent已执行漂移检查，仍stale（559索引，196变化）；A不刷新全量基线，也不把索引当全量源码审查。

实际核对：

- 参考与目标 `XCoroutine.Run(IEnumerator)/StopCoroutine(Coroutine)`：沿用现有session clock句柄和成对停止，不新增计时代次/全局调度框架。
- 目标 `RuntimeSystem.Active` 已处理重复激活/失败Detive；本业务OnActive只订阅和安装，不再自建active布尔状态。
- 目标 `XEntityManager.QueryEntity<T>`缺失抛错，`TryGetEntity(string,out)`不创建实体；任务新激活观察沿已初始化Home实体生命周期，ReportProgress确认`IsInitialized`，不凭UI对象存在代表库存就绪。
- `UIWidget.Ref/Unref/ReleaseBinding`：Ref接Metadata与VM DelayInitialize后Bind；固定Group一次建VM后只更新字段，避免重复Ref。页面均noncached，关闭销毁其列表/动画所有者。
- `UISystem.OpenWidget<T>(Action<T>,Transform)`显式完成回调；`CloseWidget(Type[],...,immediate)`最终调用Type关闭并移除loadingMap所有权。关闭地图、sessionClosing、OnDetive会关闭四个Explore页面并取消未完成加载，不复制另一套generation字段。
- `MetadataSyncFactory.SyncGroup`按直接子顺序绑定固定数量，`SyncScrollRect`从viewport下的非活动IWidget模板实例化并绑VM；作者保留该结构，不另写列表生命周期。
- 当前 `WidgetMetadataPrefabGenerator.GenerateAt`按Binding字段的Pascal/Click后缀候选找唯一节点；因此实际按钮为UpgradeClick/CloseClick/BuyClick，正式脚本`bind-metadata.ps1`先dry-run后生成，不手写Metadata或生成类。
- 参考CommonText已漂移为`Get(int,params object[])`，目标仍`Get(int)`；本地消费严格用`string.Format(CommonText.Get(id),...)`，不为一页扩新包装。首轮M编译发现误用参考重载后已纠正，不能将原失败记作通过。
- M重新核对真实e2cs标量bool读取器后确认数值1/0契约。CLI将JSON布尔写成Excel文本true会被该目标导表器解析成false；AllowUpgrade、IsElite已由M通过正式Excel dry/apply重写1/0再导出。不能仅见Excel单元格文本true就宣称运行bool已正确。

## 验证与保护边界

A没有操作Unity、导表、持久化命名空间或数据库，也没有写`client/`和`config/`。M按最小补丁集成并正式导表/制作/编译；R独占候选执行自然入口、两组参数、失败/重复/取消/重启/旧档、真实视频与存档恢复，均不由本文预先签收。

旧 `AdvanceDispatches` 允许按保存UTC deadline追赶地图Timed阶段；它永远不能越过Departing/Returning真实世界导航。A保留该既有机制、冻结eventId/seed/sequence/path和提交阶段，不另建离线收益循环；新增产出后该恢复行为由R专项核对，不能从旧“counts但无奖励”的签收推导本批全部恢复已通过。
