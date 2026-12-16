# 圣印界面、原包与预检记录

## 复现

从 Miniwow 产品目录执行 `python tools/statue-system/ui/decode.py` 和 `python tools/statue-system/ui/effects.py`。两者使用已有 FairyGUI 解析器、UnityPy、项目提取目录及 `client/Library/GameCLI/Continuous/cache106`。解码结果见 [source.json](source.json)。Lord 包为 `assets_data_ui_atlas_lord_6d062d7be1e2b2846fe8762da7d6c8fd.bundle`，原 TextAsset pathID 为 -1386979765013292212。Main、Common、FunctionIcon 和 EquipmentIcon 使用项目已提取包。70044 必须匹配 EquipmentIcon/e15bbk349r，同名 CommonIcon 的图像不同。特效源与临时图集保存在 `client/Library/GameCLI/StatueSource`。

唯一 Unity 操作者在正式导表及编译后，确认编辑器停止，按顺序向 `client/Library/GameCLI/StatueSystem/ui.request` 写单行 `dry-run` 和 `apply`。每步检查同目录 `ui-<模式>.json` 的新时间与 ok 字段。入口为 `Assets/Editor/MiniwowArenaSetup.Statue.cs`，复用试炼与塔的图集裁切、九宫格、原生控件转换、预制及 WidgetMetadataPrefabGenerator。正式执行同时挂接 Home 的 Entry403、解锁目录、独立圣印奖励预览和塔扫荡实例列表。塔扫荡复用 UITower 的 dropScroll，保留原有 22 个非扫荡固定格，使用 SyncScrollRect 的 UIStatueItem 原型取代旧扫荡预制内的固定格。塔自身制作器在以后重建时也挂同一原型。预览阶段不生成预制，预制上的 Metadata 预检与保存发生在 apply 阶段。首次 apply 出现 Back 与多个 back 图片重名，现已指定 BackClick 并重新生成。

运行 `python tools/statue-system/ui/check.py` 回读正式产物，更新 [界面静态覆盖](coverage.json) 与 [原图及 GUID 表](images.csv)。首轮集中修复后页面 33 个绑定、行 6 个绑定、奖励预览 4 个绑定、塔 44 个绑定全部匹配，四份预制均无悬空本地引用。132 个图像路径具备原生资产及 meta，含 40 个圣印图标、8 档品质框。核实 14 个原生特效及其 33 份导入依赖。特效制作复用 MiniwowOpeningEffectsSetup.CreateEffect 与 BuildingUpgradeEffect，已核材质引用 Home/Opening/RecoveredParticle.shader。源特效以原包模块还原，材质使用项目既有还原 Shader。字体复用 Common/Fonts 的汉仪劲楷和方正兰亭。清单包括控制器其他状态引用的资源，数量不等同于同屏展示数。

## 原代码到界面

原方法位于 `research/code-study/managed/decompiled/HotUpdate/Zombie`。项目界面位于 `Assets/Scripts/Systems/Statue`，资源位于 `Assets/Data/Widgets/Statue`。development 的 UIShopProductCell.OnDestroy 及本地 UIArenaHero 的行绑定用于核对释放，实际采用 UIWidget.Ref → Bind、SyncScrollRect 原型、VList.Clear 与 Remove 的旧 VM 解绑机制。主页面由 UISystem.OpenWidget 的完成回调进入，HomeSessionClosing 或系统卸载时由 CloseWidget(Type[]) 取消在途加载并释放页面。漂移检查返回 stale，未刷新共享基线。

|原调用|当前实现与核查点|
|---|---|
|UIMainTabsCom.OnInitialize / InitMansionFuncBtnsPanel|主城第二项检查 Estate，展开四项原菜单，仅第一项接入 Lord。其余项显示锁，点击背景收起。装配时另查 Statue 开放，两个条件同在 61507 领取后满足。|
|UILordMainView.OnShow，UIStatueMainCom.ChangeTab|首开进入圣印，强化位于索引 1。原包 Tabs 只有 0、2 两个控制器页，StatueUpgradeCom.visible 为 false，原 ChangeTab 没有升品分支。按本次授权接通原升品组件作为第三个可见页签。未展示符文、能量及合成入口。|
|UIStatueEquipAndRuneCom.OnChangeKind / OnRenderStatue / StatueRedDot|过滤已装备项和指定部位，阶降序、定义品质降序、部位升序，相同条件保持获得顺序。背包显示项绑定实例 ID 和过滤后行号。空部位可装配，红点对照已穿戴同部位的阶、品质。|
|UICommonStatue.Show、StatueProxy.GetQualityByQualityLevel|定义品质整数除以 2 得框档，+1 变体沿用同档框。详细卡片页眉按同档控制器 URL 取图。UIUtils.GetAttrColorByQuality 为附加词条数值色来源。|
|UIStatueChangeView、UIStatueDetailCom.Refresh、UIStatueDetailView|点击背包后对比当前与候选，首次装配隐藏空卡，单卡居中。背景取消，候选卡替换或去分解，已装配卡可跳本部位强化。原调用没有单独卸下按钮。|
|UICommonItem.OnClick、UIStatuePreviewView.OnShow、UIStatueDetailCom.Refresh|61507 任务奖励项 InspectClick 传入配置定义，待随机词条显示问号。手领后从 task:61507 的回执取长整型实例 ID。扫荡回执按已通关层与提交版本筛选，每个实例各占一个可点击的 Choose 行，包括定义相同的重复项。预览通过实例 ID 与定义复核，显示原属性及词条颜色。背景 Dismiss 关闭，保留原奖励界面。|
|UIAttributeCheckView.ChangePage|总览分两个区展示固定和随机加成，按原职业属性 ID 汇总，未使用独立符文页。|
|UIStatueStrengthenCom.SelectStatue / StrengthenStatuePartFinish|使用选中部位的当前与后继配置、消耗及余额，快速强化回读所有变动部位，显示各部位前后等级。|
|UIStatueUpgradeCom.SelectStatue / UpgradeStatueFinish|仅选择已装配实例，消耗定义指定物品。显示下一品质、基础值、已有附加词条和新随机位，成功时触发升品主效果和逐条扫光。|
|UIDecomposeStatueView.FilterBag / OnRenderStatue / OnInitialize|按阶和映射品质过滤未装配实例，保留取得顺序，最多 100 个。单选播放 0.75 秒二次曲线预览，确定后锁选择并播放原特效，1.6 秒才发送分解请求。退出取消未提交请求。|
|StatueProxy.RequestTotemDecompose、UIUtils.ShowRewards|分解到账后使用 UIChapterReward 公共奖励弹窗。70043 材料说明复用 UIChapterTask 的 PreviewVisible 物品分支、PlacePreview 定位和当前库存值。UIStatue 借出说明层的方式同 UIGrowthTrial.InspectReward，关闭时恢复原父节点。|

## 引导、适配与边界

1031001～1031005 和 1027001～1027005 的六个静态键列于 coverage.json，动态 Bags/0 使用 TaskGuideTarget.BindKey，原表的 pageList/0 在此版本 LordMainPage 组件树和 UILordMainView 中均不存在，实际挂在可点击的 ComponentTabs 第一个圣印页签。没有强按实例或任务 ID 排列首项。62202 的宠物引导未改绑。

制作采用 720×1560 原始控件和 1.5 倍宽度换算，顶部、底部、可伸缩列表分组，弹窗遮罩反算安全区外边缘。短屏晋升附加词条与基础值分栏。预检样本 `client/Library/GameCLI/Continuous/statue-preflight2/20261216-103130-d2c5d53d` 中 bag.png 和 geometry-bag 记录第一项 ID 2，实际按钮位于行内 Choose。该次样本包含替换、取消、强化、分解及尺寸变化，发现短屏标题裁切、属性标题压层、箭头与下一级文字贴叠、分解灰态白边、空状态文字被盖。修正后重新原生生成，最终动态结论以独立整体验收为准。

原包有未自动播放的 in_12、in_34、in、out 时间线，相关可见方法未直接调用，未作为自动转场强制触发。原版实机录像未在所核资料中找到。比较、详情、属性总览与奖励预览均使用项目现有 GrowthPopupBackdrop，在帧末捕获画面、缩放到 720 宽并叠加遮罩。原包 BlurBG 的模糊算法未证实，未新增着色器。下拉选项取自原包 GComboBox 初始化块，列表使用 KindComboBox_popup 的尺寸与 KindComboBox_item 的控件、原按下图和字形，由原生 Dropdown 管理选择。阶数下拉原包止于十阶，品质止于传说，全部项可见更高品质。强化与升品基础属性使用 AttributeCom 的六行名字、当前值、箭头及下一级值。奖励预览及装配比较采用 SmallAttributeCom，已穿戴单卡详情与部分附加属性仍用富文本排版。上述差异仍需独立整体验收核实。

开发预检 `client/Library/GameCLI/Continuous/statue-preview-dev/20261216-104342-94b4d5e6` 留存 definition-preview.png 和 grant-preview.png，到账图显示盾战圣印一阶，攻击 128、护甲 64、生命 514。原脚本在 CloseClick 中心遇到可点击的圣印奖励卡，未完成关闭流程，后续改点卡片外的实际空白处。此处仅记录开发预检，独立验收以整批记录为准。

## R1 集中修复记录

回读 `Continuous/statue-R1-inventory/20261216-104636-96bfe714` 的 poor、quick、promotion、enhance-1920、enhance-2400、change-3、auto、stable 系列，以及 `Continuous/statue-R1-chapter/20261216-104807-4ea1a99b` 的 loot、1031005 等截图。两处路径均相对 `client/Library/GameCLI`。

- 短屏强化原先由中部和底部分别偏移，三行属性与材料在 1080×1920 尤其是上下各留 96、64 像素时相交。新布局按安全区高度统一压缩上方留白、属性行距及底栏空白。低于 1760 设计单位的安全高度再整体等比缩小。返回栏背景沿上沿向下延伸，按设备实际底部留空补齐。晋升材料保持图标比例，强化与晋升按钮下移，成功等级反馈改在顶部显示。
- 分解及扫荡原型改回居中轴点，避免物品与勾选标记错位。塔奖励原型独立关闭 Badge、Selected 和 n15。点击项与已提交实例对应。
- 装配候选与当前卡使用各自的原生逐行属性。当前卡显示部位强化值，候选卡按相同属性 ID 对比。附加词条用 defId 配对，同值和缺失匹配不显示方向。无附加词条时隐藏该区域。标题、描边、阶数颜色直接取原 StatueDetailCom 两个颜色控制器，未指定某品质时取该控件默认值。绿色标题和阶数为 #4FEC18，描边为黑色。
- check.py 对照原包检查两份界面各 24 个颜色、双卡 18 个名称格与 18 个数值格及方向图标、两份底栏、六张伸缩背景、塔原型关闭状态和 70043 的展示配置。以上为预制和元数据回读，屏幕是否实际遮挡、选择响应与到账结果以独立复验记录为准。
