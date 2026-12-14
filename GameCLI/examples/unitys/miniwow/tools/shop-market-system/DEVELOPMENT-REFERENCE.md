# MW-075 development 参考与目标契约核对

2026-12-14。只读源码研究；最终范围已收敛为资源准备后停止。本文不代表业务实现、Unity 导入、动态验证或正式验收完成。本次只新增本文，没有操作 Unity、改业务代码、改共享参考文档或刷新 baseline。

已读根 AGENTS、development-rules、development README、CONFIGURATION、SYSTEMS、FRAMEWORK、AUTHOR-STYLE，以及 Core、Widget、Widget Extension 和 Shop 开发 skill。产品计划为 `tools/development-tasks/NEXT-SHOP-MARKET-SYSTEM-PLAN.md`；后续以用户最新资源范围为准。

## 漂移结果与实际阅读范围

在 GameCLI 根运行 `python skills/oathx/references/development/index_sources.py`，exit 1，`status: stale`，索引 559 个文件。原始结果包含大量 TMP/第三方/生成 JS；这不是本轮全量源审查。没有运行 `--write`。哈希差异本身不能证明语义变化，也不能仅凭当前行数推断只是换行。

本轮实际完整阅读了相关 changed 文件：

- development `Systems/Common/Utility/CommonText.cs`。
- development `Systems/Shop/Common/UI/UIShopProductCell.cs`。
- development `Systems/Shop/Common/VM/VMShopProductCell.cs`、`VMShopProductList.cs`。
- development `Systems/Shop/UI/UIShopTab.cs`、`Systems/Shop/VM/VMShopGroup.cs`。
- development `LocalPackages/com.oathx.widget/Editor/WidgetMetadataPrefabGenerator.cs` 的 Generate、BuildFields、节点候选/类型解析主链。
- development `Assets/Editor/GameCLI/ShopPageAnimations.cs` 的 Restore、Verify、RestoreEffects、Store；`GameCliUguiAnimations.cs` 的 Apply 主链；`ShopVisualRepair.cs` 仅商品预制抽取片段。没有将这些制作脚本的其余方法或 `ShopMonthCardBuilder.cs` 全文记为已审核。

另读未列为 changed 的 development ShopEntity 全文、ShopSystem 全文、UIShopProductList 全文，及下表列出的目标实际方法。旧参考说明仍适合作为导航；当前未发现必须为本轮资源导入先修改共享 CONFIGURATION/SYSTEMS/FRAMEWORK 才能继续的冲突。下面列出的目标包缺口保留为后续实施边界，不在资源范围中顺手修复。

## 资源、动画与 Metadata：本批应沿用的机制

以下 `development/`、`miniwow/` 均指 `examples/unitys/<工程>/`。

|实际参考方法|沿用机制|本产品必要差异与边界|
|---|---|---|
|development `client/Assets/Editor/GameCLI/ShopPageAnimations.cs:17` Restore|按原 controller GUID 加载完整原生图，必要时复制 clip、用 AnimationUtility 重映射 float/PPtr 绑定，生成 AnimatorOverrideController；PrefabUtility 保存预制|当前 Miniwow 资源来自原作商店/集市，不套用 SV 页面名、固定路径、NewPeopleGiftView 特例。优先保留原生 controller/clip/对象引用依赖，不重建简化默认动画代替完整图。|
|同文件 RestoreEffects、Store（约 150、187 行）|SerializedObject 恢复引用，使用 GUID 与 local file ID 精确定位子资源；已有资产 CopySerialized，无则 CreateAsset，保留既有 GUID|必须记录未解析的引用和实际类型。脚本存在不代表每个源效果均可还原；源组件程序集和 Shader/Spine 依赖应在目标中核实。不要对同名既有资源直接覆盖皮肤。|
|development/目标 `GameCliUguiAnimations.Apply`|design.animations 有界曲线经 AnimationUtility 生成 clip/controller，dryRun 校验；重复生产 CopySerialized 保存资产身份|目标 `client/Assets/Editor/GameCLI/GameCliUguiAnimations.cs:15` 仍是单默认状态/单 layer 和有限 float 绑定；拒绝 weighted curve，未通用支持 PPtr、任意 controller graph。这不是完整原生动画转换器。|
|development `ShopVisualRepair.cs` 商品抽取片段|LoadPrefabContents → SaveAsPrefabAsset 建独立商品卡 → InstantiatePrefab 保留嵌套引用 → 保存原页面，finally UnloadPrefabContents|本批沿实际资源依赖做 Unity 原生导入/保存；不复制参考业务节点或其固定数据。共享图标归 Common/Icons，页面与专属动画归 Shop，独立小卡依共享 Micros 规范归档。|
|目标 `client/Assets/Editor/MiniwowShopSetup.cs:124` Move|AssetDatabase.MoveAsset 迁移既有资产并保留 GUID，目标已存在时不随意替换|**不要整套触发旧 `tools/shop-ui/bind.request`**：Poll 还执行 MigrateHospital、读取现 ShopGoods、重写既有卡和主页面/弹窗（35–47 行）。这超出本次仅准备新资源的范围。|
|development WidgetMetadataPrefabGenerator.Generate / BuildFields|反射 VM Binding 字段，按节点候选名称唯一匹配，解析 ISyncAction 的组件类型，生成 Metadata.className/classGuid/metadatas；有 issue 不写；PrefabUtility 保存且 finally 释放 contents|目标已扩展 `GenerateAt(string prefabPath, string uiName, string vmName, bool dryRun, string objectPath)`（目标文件 30 行），可限定内嵌 Widget；Generate 转调 GenerateAt。正式 CLI dryRun→写入，不复制只支持根的旧版。新业务/VM 尚未实施时不为资源准备伪造完成 Metadata。|
|目标 `client/LocalPackages/com.oathx.widget/Runtime/UIWidget.cs:118` Ref、186 Bind、217 Unref|检查 VM 类型与 Metadata，解绑旧 VM，建同步器列表，订阅 PropertyChanged，DelayInitialize 后 Bind；失败 finally 解绑；相同 VM 直接成功|字段顺序与 Metadata 索引必须一致；只在 Bind 连接一次交互。资源/预制导入成功不证明 Ref、按钮或业务已通过。|

Metadata 自动生成依赖**真实目标组件**，不是仅凭字段名：例如 SyncScrollRect 必须指向 ScrollRect，SyncGroup 指向 RectTransform。GenerateAt 内的编辑器查找是制作期行为，不能作为运行时 Transform.Find 兜底绑定的许可。已有非空 Metadata 也不能证明字段与真实组件正确。

## 已读业务与框架事实，留待后续实施

这些记录来自范围收敛前已经完成的读取，未据此扩展本批业务。

|文件/方法|核对事实|沿用与必要产品差异|
|---|---|---|
|development ShopEntity.LoadCatalog、InitializeCatalog、GetProducts、SelectProduct、ConfirmPurchase|配置提供商品与初始模拟余额；复制可变商品输入/查询结果；确认先消费待选 ID，再检查库存/余额/到账和计数容量，最后统一扣发|沿用 Entity 业务权威、选择/确认分开和确认复核。参考 demoBalance/demoTokens 是本地模拟，不是 Miniwow 原作钱包、背包、刷新和限购机制。|
|development ShopSystem.OnActive/OnDetive、OpenProduct/ConfirmPurchase|System 订阅、协调 Entity 和 Widget，退出清理选择并一次类型数组关闭所属页面|沿用职责；参考匿名订阅、同行 lambda 大括号等历史样式不覆盖当前具名 On 回调及排版规则。|
|development UIShopProductList.Invalidate/CreateCard/OnDestroy；相关 changed VM/UI|列表 VList + SyncScrollRect 与原生布局；当前 Invalidate 在已有 vm 时直接返回，属于一次装载；卡片仅 OnDestroy Unref；VM 图片仍用 Sprite；UIShopTab 是 FancyGridScrollViewCell + Metadata；VMShopGroup.icon 是未 Binding 属性|一次装载范例不能直接证明本产品动态刷新可重复投影。新图片字段依共享规范优先 string 资源路径；不用 Sprite 样例推翻 UILoader 机制。|
|development CommonText.Get|Excel 稳定 ID → Context；数值 Context 转 propLanguage ID；缺项/空文本抛错，带参 string.Format|继续用目标 propCommonText 源表与正式导表，不手写显示文案/生成类/bytes。本次未编辑 Excel 或运行导表。|
|目标 UISystem.LoadAsyncWidget 两重载（477、523）、OpenWidget（646）、TryGetWidget（820）、CloseWidget（852、868）|loadingMap 保存请求对象身份，close 移除所有权，旧回调不创建页面也不删除新请求；Open 即时 bool 不是资源就绪；TryGetWidget 查打开栈；类型数组 complete 只表示发出逐页关闭|沿用统一页面管理和取消契约，不另加业务 generation；重复 loading 同类型时不自动挂接新 callback。System 开前查 IsActive，显式完成回调，退出一次数组关闭。|
|目标 RuntimeSystem.Active/IsReady/LoadSystem/UnloadSystem|重复激活由 sealed Active 处理；激活失败 finally Detive。缺省 IsReady 仅 IsActive；Load/Unload 回调为帧末，不等 UI/场景完成|无需业务再建激活镜像；不把 frame-end 当就绪。|
|目标 GamePlugin.Startup、TryLoadConfigFilesAsync、ReadConfigFiles、TryGetExcelFields、InstallSystems|cfgBundle/bundleSource → 本地 AssetDatabase 或 Bundle 资源 → Config.assetName/IConfigData → public static readonly Excel 字段；全部字段读入后安装实体/系统；表内 InstallOnStartup 驱动装配|保留机制。逐字段写入不是一次事务快照。目标 config 没有 export.bat，正式入口由 config/README 指向 tools/town/export-scene-config.ps1；本批不导表。|

### 已核实的目标包缺口，不在资源阶段修复

1. `client/LocalPackages/com.oathx.core/Runtime/XEventModule.cs:30,289` 仅 `void GenericCallback<T>` 和 `Subscribe<T>(GenericCallback<T>)`；未有 Func<T,bool> 重载。共享 Core skill 明确 bool 版本首先在 rpg3x 本地包接入，不能假设 Miniwow 已有。后续若采用具名 bool 请求回调，须在获授权的框架范围补齐原注册路径，不能加业务 void 转发丢弃结果。
2. `client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs:1398` 的 SyncScrollRect 每次 Sync 追加匿名 containerChange 并创建全量 cell，不清旧列表；只处理 Added/Remove，不处理 Modify。UnSync 只检查 property.components 的 IWidget，但绑定组件实际为 ScrollRect，不会解除该容器订阅/清理 content cell。后续业务不得靠反复赋新 VList 假设自动替换清理；若需修复，应归共享同步器，不复制 Shop 列表管理。
3. 同文件 VList.Sort 不发布重排通知；SyncGroup（1522 行）仅按直接子节点顺序 Ref，不负责任意数量增删，UnSync 逐直接子 Widget 解绑。Fancy Sync 的 UnSync 也不提供通用容器解绑。这里只做静态契约核查，未执行列表生命周期实验。

这些是后续开发的具体能力边界，不构成本批提前实现市场业务或新增验收的授权。

## 交接边界

主 Agent 统一 Unity 资产操作。原生导入结果、GUID/依赖闭合、材质和动画检查、实际 Metadata 报告应由执行者另存原始证据；本文只提供来源和已核方法，不替执行结果签字。当前没有修改共享研究文档的必要；后续若刷新全局 baseline，仍须处理本轮未审查的其余 stale 文件，不能以本文冒充全量审查。
