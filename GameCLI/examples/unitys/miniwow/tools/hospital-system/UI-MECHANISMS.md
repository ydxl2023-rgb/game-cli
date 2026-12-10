# 医院页面机制与当前实施边界

2026-12-09，MW-065开发侧记录。用户明确授权完整医院实施；本记录不签功能、动态或独立验收通过。当前Unity工程是用户显式指定的`miniwow/client`，没有根据UI Studio名称推测写入目标。共享Unity导入、编译、制作和Play由主Agent排队。

## 原方法到目标所有者

|已读原方法、输入和状态|目标机制与提交边界|沿用与明确差异|
|---|---|---|
|`UIConsumableShopView.OnInitialize/RegisterMessage/HandleNotification`：原Goods身份作为列表点击数据；原料、成品和任务变化分别刷新；按buildingId过滤消费通知|`HospitalSystem`订阅业务事件，`UIHospital.Invalidate(HospitalEntity, HomeEntity, TaskCollectionEntity)`接收强类型实体并投影。`VMHospitalItem.productId`保持实际配方身份|不复制Proxy单例/MessageManager；UI不写库存或医院服务，不让System持VM|
|`OnShow`：医院style=1，加载`e_ui_bg_priest_1/e_ui_bg_priest_1`，遍历本院现有消费者，取生产开关；`OnHide`：DestroySpine、逐人Dispose/Clear及升级表现清理|保留现`UIHospital.prefab`及原RoomSpine/Priest/CounterSpine；只增量接`Products/Materials/Patients`；由当前UISystem与Widget释放页面|不复制旅店页面、NPC或旅店手动排人弹窗。历史单患者Spine停用，恢复原`ShopHero`的本人BodyIcon/计时条。医院世界路线、InHealingPoint、出院反馈由Home实际运行者持有|
|`Refresh/RefreshDetail/OnRenderConsumable`：原Goods顺序，初选最后档，恢复比例、`Time-CutCdSec`和最终售价，库存状态驱动empty；商品卡保留原棕色底/浅字/选中箭头|`HospitalEntity.CaptureServices`提供同序`BuildingService[]`；Widget保持显示选择，通过`ReqHospitalRefresh`取当前输入，卡和详情投影相同配置|保留1～200级同一机制；51级六档恢复值按本轮已批准规则由正式配置/Entity提供，UI不修负索引或另算价格|
|`OnRenderMaterial/OnClickMaterial`：按原配方原料操作，最后档缺货气泡，成功ACK后0.5秒飞料及3秒进度；表现结束没有第二经济提交|主Agent现Snapshot/Commit提交真实1:1批次；成功后`PlayProduction(productId, manual)`读取当前材料卡的图和位置。`manualCooldowns`仅属于页面表现，关闭清理|1:1即时提交来自既有明确本地批准，3秒表现不冒称原服制作时钟；持久自动3秒/目标10规则属于Hospital，不由页面运行或关页终止|
|`OnClickAutoCraftBtn`：请求切换后按实际响应投影原selected控制器|`ReqHospitalAuto.enabled`携带新意图；`Invalidate`投影已提交的`hospital.automatic`；原开关图与勾选图|不从按钮状态当持久真值，不在关页时关闭后台生产|
|`AddHero/RemoveHero`：按真实heroId增删，随机取完整heroArea，右侧翻转，按Y排序；`UIConsumableHero.SetHero/OnUpdate`读取本人BodyIcon和StartTime/EndTime|`VMHospitalPatient.heroId`对应本院实际Healing服务；`UIHospitalPatient`复用当前SyncSprite、SyncScrollRect，`ShowTreatment`读取同一服务的startTicks/endTicks；无新时钟和新恢复账本|原ShopHero根pivot(.5,.89,true)转换为native(.5,.11)，Body原0.6缩放只应用一次；heroArea映射现响应式Room的完整归一区域，不缩窄为经验范围。此映射是产品现画布适配，不冒称FGUI关系逐像素等价|
|`BuildingHero.HeroStartUseConsumable/HeroFinishUseConsumable/OnDispose`：按heroId过滤；医院入InHealingPoint，开始行为气泡；完成反馈、回HealingPoint、FinishState/SelectAction，并唤醒等待；销毁释放AI/模型/挂件/计时|Home医院世界运行者持路线/模型/表现，Hospital持服务与deadline；页面只显示真实患者，页面开关不取消已付款|没有以BodyIcon替代世界治疗链；本页只能证明显示消费者，真实移动、仲裁、付费、中断、出院和再次探索必须由最终候选独立重放|

等待原因使用Entity的`HospitalWaitReason`，按当前实际英雄姓名与原反馈文案显示；不推断FIFO，不以按钮禁用代替业务重新校验。

最终适配补充：原AddHero在固定FGUI heroArea中取一次随机X/Y。当前可变UGUI父区需要用归一同点anchor保存这两次随机结果，朝向及Y排序按对应anchor分量保持原语义，使同一活跃患者在2400→1920安全区时随父区域缩放，无需重绑或重抽随机。Task和患者原组件没有避让机制；作者以实际含Outline/Shadow的完整Graphic外延为前景随机带预留任务区。等待文字仍是原VM逐英雄换行，局部原生ScrollRect/Mask与Text PreferredSize只让完整内容可滚读，不新增业务/计时或改原字号。实际极值、遮挡及纵拖以最终独立记录为准。

C09原生图中NPC附近绿色“医院”不是世界气泡透页：R2实核原ShopScene.npcName（n3_nl42、绿色/Outline），原Initialize取npcName、Refresh设buildingData.Cfg.Name，目标NpcTitle对应此原节点。其下黑黄条是原ConsumableShopPage.craftBar；OnClickMaterial成功后共享3秒显示，自动/手动实际成功飞料可与患者治疗同时呈现。不能仅凭位置接近倒计时把它们误归世界反馈或历史残留。

## 已核实际目标框架与成功调用方

- 目标`com.oathx.widget/Runtime/UIWidget.cs`的`Ref/Unref/ReleaseBinding/Send/Post`：Metadata按字段索引同步，Bind只绑定本次VM；每次点击新建请求，sourceKey由Widget登记。本轮保留旧VM字段相对顺序，仅追加绑定，不手写桥接生成代码。
- 目标`MetadataSyncFactory.cs`的`SyncGroup/SyncScrollRect`：Group固定直接子节点，不能接动态人数；ScrollRect在Viewport直接孩子找IWidget模板，再克隆到Content。当前Remove按实际VM身份解绑/销毁，允许原Y排序后正确删除。采用已有ScrollRect，不新造列表框架。
- 已读extension的`SyncFancyView/SyncFancyGridScrollView`，它们已有虚拟化/点击绑定能力；本院最多六档药品/三患者，不需要另加Fancy能力或全局列表封装。
- 目标`UISystem.OpenWidget<T>(Action<T>,Transform)`与`CloseWidget(Type,Action,bool)`实际源码：loadingMap请求所有权由框架负责；Close先移除该键，迟到加载不能重开旧页。页面没有新增generation/requestVersion。
- 当前成功调用方`UIInn`的原消耗品列表与`UIInnDiner`只作为同一原`UIConsumableShopView/ShopHero`机制的已运行目标参考，未照搬旅店业务、NPC、世界或手动选择器。相同原`ConsumableShopPage`在当前1080竖屏中的分区、Bonus子项几何取已验证的同组件目标适配并冻结为`tools/hospital-ui/consumable-layout.json`；它记录来源资产/原组件SHA。医院保留自己的style/三层priest/图标，所复用的是原作本来共用的布局关系，不将目标响应式差异冒称原FGUI坐标逐像素等价。development的`ShopSystem.Refresh/OnDetive`核对强类型Widget调用与数组关闭；其中旧IsActive重复判断、订阅lambda和历史格式不覆盖当前共享规则。

本轮执行`index_sources.py`返回stale559项，与规划所述相符。只核本次涉及的具体方法，不刷新整个来源哈希，不声称全源码逐行审阅。原件来源与逐文件哈希在`ui/source-evidence.json`；本页纠正历史医院资料中的Home持UI、单患者Spine即原ShopHero、无多档切换/无自动开关等当前结论。

## 正式制作与代码边界

正式手写源码位于`Systems/Hospital/UI`、`VM`及`Assets/Editor/MiniwowHospitalSystemSetup.cs`。主Agent单写HospitalEntity/System、Home/Hero、共享Excel和世界集成。原3秒进度与逐次0.5秒飞料分开：每次真实成功立即创建自己的`UIHospitalMaterialFlight/VMHospitalMaterialFlight`，仍用当前SyncSprite加载本次原图，原0.5秒完成后逐个Unref/Destroy；共享3秒bar只重启自己的progress coroutine，不取消已存在飞料。关页逐个取消本页真实句柄与图像，没有新经济提交、自动工作或并行生产账本。

在主Agent排队取得Stopped Editor、源表已正式导出、脚本编译后执行：

```powershell
pwsh.exe -NoProfile -File tools/hospital-ui/install-complete-ui.ps1
```

首次没有三份cell时仍先运行`install-full-page.ps1`，其`prepare-full-page.py`只写三份新cell的UGUI JSON/manifest，不复制资源或写Unity。正式CLI逐份dry-run/write并添加实际Widget；原生作者随后dry-run/write，按实际原组件复位完整几何/色彩/字体/Body缩放，实例化模板、绑定列表/私有引用，并调用真实`WidgetMetadataPrefabGenerator.GenerateAt`逐份dry-run/write。当前已安装cell的完整增量入口`install-complete-ui.ps1`依次调用页`-BindOnly`（不重建原三份cell）、新缺料泡正式UGUI/native/Metadata链。请求以pending完整写入后Move，避免Editor读半文件。

新页面局部预制位于`Widgets/Hospital/Parts`，仍归医院；共用图标沿`Widgets/Common/Icons`。主医院预制与原三层Spine、升级/任务/帮助/安全区保持原GUID和现绑定；旧`Patient/TreatmentProgress/ProductClick/CraftClick`节点只为旧绑定/guide保留并停用，真实输入转实际原料cell。固定文案由主Agent先Excel后导出，不把表或语言生成物作为手写输入。

飞料模板继续保留原序列化Rect引用，改由独立小Widget持唯一Icon绑定；主VM原先单飞料专用`flyingIcon`已删除，相关Metadata必须通过上面的真实生成器重新生成，不手改生成桥接或保留无用途VM转发。材料UI在真实点击及LateUpdate捕获当前Rect中心/尺寸；物品泡锚使用原20像素top offset的目标1.5换算，而非固定屏幕坐标。

缺料时恢复原`UICommonItemBubble.Refresh(itemId,jump:true,need:0,operate:false)`的实际子集：图/名/描述/拥有数量、原品质框/级别角标及原来源。`material-bubble-source.json`保存原CommonItemBubble/CommonItemJump/CommonItem/ItemTier完整相关组件、资源与来源哈希；来源原Jump.Desc为“商人”，不是先前转述的“集市”。只用源表SourceGuideID/SourceTextID/Tier/QualityFramePath，数量使用新CommonText格式，其余获取途径/前往/级别/商人均复用已存在稳定CommonText。静态Text沿当前作者ReadText保存，不增加运行时本地化组件或VM转发，不额外宣称语言切换。

来源可点击性由`HospitalEntity.CanNavigateMaterialSource(ShopEntity,TaskCollectionEntity,int)`提供，Widget不另算市场资格；System再次校验本人点击的materialId后只发原1022001 ContextGuide（ShowMain→现商人60019真实导航→Shop入口），不直接购买/补货，也不把后五种尚无实际商品的药材标成可购。原制作拒绝没有经济更改；来源按钮和外点关闭都走Widget.Send新请求，声明集中于UIHospital主文件。

物品泡的私有`safeViewport`由已有SafeAreaLayout正式区域映射，Panel继承此父区，外点Close背景仍全屏；Runtime按实际safeViewport.rect定位和夹边，不读Screen.safeArea代替模拟Apply(Rect)，不新建安全区机制。

旧`design.py → install.ps1`是历史首级完整重建流程，本次不运行它覆盖新页面；当前`install-full-page.ps1`是增量制作入口。旧`MiniwowHospitalSetup/MiniwowStoryDetailsSetup.InstallPatient`为历史单患者制作器，不承担本轮完整医院重建。

## 当前验证与后续门禁

开发侧已运行当前CodeVerify对7份本轮UI/VM/Native作者源码检查，0error/0review；`ui/development-code-check.json`保存规则报告及逐源SHA。三份UGUI manifest原图路径均存在；此为输入/静态验证，不等于UGUI已生成、Unity编译或运行验收。

首次实际Unity编译发现本页对`VList<T>`的非泛型枚举契约使用错误：`foreach var`取得object，且VList不提供泛型LINQ Any。已核实际VList及Inn成功调用方，改为显式`VMHospitalPatient/VMHospitalItem`枚举和现有`FindAll(...).Count`；数组与字典保持其真实泛型契约。原失败保留`client/Library/GameCLI/HospitalSystem/compile-first-console.json`，修复后的真实编译由主Agent独占执行，不用静态检查代替。该修复不改变业务、配置或原生资产。

early01独立R实跑发现材料空白和射线仅命中背景：原作者把MaterialPanel改为宽度stretch/sizeDelta.x=0，却遗漏SafeAreaLayout里原固定(.5,0)注册；OnEnable把宽度归0，内部Viewport变负宽，全被RectMask2D裁切。已同步注册原锚；详情迁入ProductPanel后移除重复旧注册，三个新列表及WaitingStatus只继承各自父区。没有关闭mask或加540位置补丁。R原件`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185839-party-hospital-early`保持不改；early02主Agent报告已经真实制药及非主129治疗→再探索，正式签收与媒体以R独立报告为准。

本轮后批11份UI/VM/Native作者开发侧CodeVerify0issue，见`ui/development-code-check-complete.json`。原生正式制作、最终飞料并发/物品泡/动态分辨率/安全区和最终候选编译仍由主Agent与R留原件；源码已写不等于这些检查已经通过。

实际Native dry/write/Metadata、Console与编译、冷图加载与多人3→2→1→0、6档滚动和详情选择、材料飞行与防重、关开/尺寸往返、1080×1920/2400和安全区射线、2160/2340几何及分段录屏由主Agent集成后交独立R签收。实际每项结果以最终候选/原始证据索引为准，本记录不代签。
