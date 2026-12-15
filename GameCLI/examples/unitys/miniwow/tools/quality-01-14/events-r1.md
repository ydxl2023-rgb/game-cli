# 活动第一轮实施交接

范围 Q01–04。原始画面与 PTS 见 [独立复核](events.md)。本轮仅提交给操作者的源文件变动，未运行 Unity，未写预制、数据库、经济或进度。以下不是验收记录。

## 参考与边界

- 已运行 python skills/oathx/references/development/index_sources.py，结果 stale，索引涉及 559 个文件。相关差异直接核对 development 的 Common/UI/UIRewardEntry.Unref、SevenDayLogin/UI/UISevenDayLoginSlot、Editor/GameCLI/ShopVisualRepair.Apply。前者释放绑定，槽位使用 UIWidget 与 Metadata，后者通过 PrefabUtility 隔离加载后设置已有节点。沿用该职责及 Miniwow 原有原生入口，无需改共享源码学习结论或刷新全库基线。
- 目标包 UIWidget.Ref/Unref、Active/Deactive 负责绑定与显隐，UISystem.TryGetWidget、CloseWidget(Type[],…,immediate) 负责已加载页面和关闭路径。目标 DailyTaskSystem.OnClaim、CloseReward、Close、UIChapterReward.ShowDaily、GrowthPopupBackdrop.Capture 是本次提示的时序依据。没有新增加载代次、实体状态、VM 字段、列表、运行时按路径查找或其他系统改动。
- 参照原版 Zombie/UIFundTaskMainView、UIDailyTaskType2View、UIUtils.OpenShowRewardListBubble、UITaskActivityView.HandleNotification、UIExtensions.FlyToBag/FlyItemToTarget 及 growth-trial/ui/original.json 的 LockBtn。产品保留已用 UGUI、授权本地业务和原有截图层。未把推断的装备店收款纳入每日条件。

## 修改

1. Q01。UIDailyTask 新增序列化 Text closeHint。沿用 ownsReward 原有真值区间，获取所有权即禁用该 Text，早于奖励窗请求和静态截底。正常关闭及失败释放恢复，预览遮罩 Button dismiss 继续独立工作。MiniwowDailyTaskSetup.Page 和增量入口都绑定 Panel/Dismiss。
2. Q02。UIDailyTask.Invalidate 按当前宝箱捕获对应阈值。ShowStage 先复用 UIChapterTask.PlacePreview 选择方向和箱体中心，再按 viewport 内的标签下缘及箭头高度让位。横向以半个箭头宽度为内边距，气泡平移时反补箭头偏移。现有 1080 宽、498 宽预览、60×33 箭头下，预览中心限于 ±261，左右至少 30 个画布单位。阈值底部比箱底低 44.75，向下预览随之下移。不影响物品和章节气泡。
3. Q03。UIGrowthTrial.MoveReward 把复制的 Icon 锚点及枢轴重置为中心，取 Frame 中心作起点。将原槽一单位水平向量换算到飞行父节点，沿用原件等比缩放，当前预制从 0.55 起飞，不再从 1 起飞。积分仍落在 ScoreFlyAnimTarget，其他项仍飞向 BagImgCom，保留 0.6 秒、四次方缓动、终值 0.3/0、袋子淡入弹动及原排序时点。飞行过程中会经过新行，不以延迟结算遮掩。
4. Q04。GrowthTrialSetup.Row 与增量入口只处理 Locked/LockBtn。复用 ExploreLevelGrayscale.mat（ae66293bfe69df54ca0498c4b52ba5ca），恢复白色乘色，将原绿色描边取亮度，保留白字和解释点击。参考 MiniwowExploreLevelSetup 的现有按钮处理，Spine-SkeletonGraphic-NormalPass.cginc 中片元执行 UnityGet2DClipping 与灰度混合。未写材质或其他按钮。

## 唯一 Unity 操作者

1. 编辑器停止播放并编译，检查 Console。以 client 为工作目录，确认 ProjectSettings/GameCLIProject.json 为 p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3、83c29c9f-21c1-4597-9691-6707ca146fa7。申请入口也会执行 RequireIdentity。确认 Library/MW037/request 无其他待处理请求。
2. 依次向 Library/MW037/request 投递纯文本 activity-preview、activity-apply、activity-verify。每步用同目录唯一临时文件写完再重命名，每次等待 Library/GameCLI/Continuous/daily-surface 下对应模式的新 GUID JSON，核对 mode 和 ok=true 再继续。预览在隔离实例演练并检查磁盘状态未变；应用仅保存未匹配资产；核验只读。应用和核验均须 hintAfter、lockAfter 为 true。原生保存逐文件执行，中断后按读回重试，未核验通过前不要运行每日领奖。
3. 仅应变化 Assets/Data/Widgets/DailyTask/UIDailyTask.prefab 与 Assets/Data/Widgets/GrowthTrial/UIGrowthTrialRow.prefab。无需重建页面、Home、VM、Metadata。变更前两者 SHA256 依次为 F852EA349F87B1F5C2FB9192C64E89124573A98B5BF1423E97C426391608805F 和 2D99F4F2987834175BAEA179EBDB5281BE50740520B55C7EB2E424ED1C30A508。
4. 源文件 git diff --check 已执行，只有 UIGrowthTrial.cs 工作区换行提示。code、architecture、编译、Console、原生预制及实录由主操作者留证。独立验收请复核 1920/2400 安全区下每日奖励层和关闭后的提示数量、两箱尖角与门槛、试炼飞行首帧及连续重排、灰态滚动裁剪和解释点击、正常领取行不变。2160/2340 核边界。对照实际增量及收据，未在本轮自行签收。
