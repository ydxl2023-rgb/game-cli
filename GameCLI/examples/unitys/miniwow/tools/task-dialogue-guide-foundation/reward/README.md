# 章节页奖励依据

原 HotUpdate/Zombie/UIChapterTaskView.cs:122 → TaskProxy.TaskReceiveRequest 默认 Popup → UIUtils.ShowRewards 在非空时先关闭旧 Common/RewardPage，再打开新实例。UIRewardView.OnShow/ResizeList/OnRenderItem/CloseView 按 148 方格、真实数量、首项起始、空白点击关闭。只接收已提交奖励数据，不写经济或任务。激活与 Scene 路径由所属业务单独处理。

Common/RewardPage 原件 ui://g1d8o2bxl3dvr，源组件与动效见 tools/growth-capability-batch/a/level-ui-source.json 的 RewardPage/RewardPanel/RewardItem，原包 SHA256 0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202。沿用 MiniwowExploreSupplySetup.BuildReward 已制作的 UIExploreHornReward.prefab，同一原图、动效、遮罩、截图时机、底部关闭与宽适配，单件水平布局改回源 666×650 居中、行列间隔 0、每行四个 148×148 的格子。全主线表单次最多 7 项，最多两行。核对目标包 SyncGroup 绑定固定子项、SyncScrollRect 查找 viewport 直属 IWidget 原型并按 VList 实例化、FancyView/FancyGridScrollView 的滚动复用、WidgetMetadataPrefabGenerator.Generate/GenerateAt 及 GrowthPopupBackdrop.Capture/Release。非缓存单次展示复用章节 UIChapterTaskReward.Create、VMChapterTaskReward 和 SyncScrollRect，保留 UIExploreHornReward 的 RewardTemplate/item 原生动画路径和 GrowthPopupBackdrop；MiniwowChapterTaskSetup 必须先生成该原生格子，MiniwowChapterRewardSetup 在隔离预制中复制其 Metadata。复用项目现有静态奖励标题及关闭提示，不改变语言切换能力。

tbchaptertask → tbtask.Reward → tbitem.Icon/Quality，共 34 种。UICommonItem.Show 按物品 Quality 选框。复用 HomeBuildingItem 原图及 Common/Icons 的 common_bg_21 到 common_bg_25，九张新增图从项目原 FGUI 提取物按 manifest.json 的源 ID 与 SHA256 检查并经原生导入。prepare.py 只暂存 propTask.xlsx 新增 TaskRewardDisplay(ID, IconPath, QualityFramePath, Tier, Star, ShowType)，不删除 AutoUseItemIDs。资源展示不证明物品消费、激活或到账。

## 原生交接

evidence/reward1-True.json 记录旧验证把已有 83008 错误限定为 Common/Icons，现区分已存在的 Battle/Images/big_horn.png 与新增图片。evidence/reward2-True.json、reward2-False.json 已完成原生预演与保存，含正式 Metadata 生成。复核 UIChapterReward.prefab 的 VMChapterReward、VMChapterTaskReward、RewardTemplate/item、TierVisible 及 StarOneVisible，34 行导出 Tier、Star、ShowType 和原表一致，34 项安装图均与清单 SHA256 一致。evidence/native-console.json 对应原生步骤错误数为零。尚须运行核实批次显示、激活反馈顺序、点击和释放，后续 Totem 显示需核原 Common_Tier 文案。
