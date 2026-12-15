# 活动第二轮实施交接

仅 Q02 箭头与 Q03 撞击，依据 [交叉验收](accept-w1.md)。只交代码和生成入口，未手写预制、未启动 Unity、未改库、未自签。共享约束及 development 和本地框架方法见 [首轮交接](events-r1.md)。沿用原有 PrefabUtility 隔离编辑、序列化字段和 UIWidget 生命周期，不改 VM、Metadata、收据及进度。

## 原件复读

通过 tools/opening/audit_original_ui.package 只读解析 extracted-resources/assets/data/ui/atlas/common/common_fui.bytes。CommonShowRewardListCom 的 n38_k27q 为 common_icon_5_8，40×22，pivot=(0.5,1,true)，实例 RGBA 237、217、144、255。BagImgCom 为 82×80，pivot=(0.5,0.5,true)，仅子图 n0_109kb 即 expl_button_6，(0,0) 82×80。tools/growth-trial/ui/original.json 复核同一组件与图，背包不是任务列表子件。

原作 Zombie/UITaskActivityView.HandleNotification 399–413 首件飞往积分，其余由 UIExtensions.FlyToBag 动态挂到 GRoot，距右 110、距底 400。飞行 0.6 秒、淡入 0.2 秒、撞击光圈同一 end，包放至 1.1 再复位，延迟 0.2 秒后淡出。原 TaskActivityPage 为 720×1560，Tasks (19,868) 687×553，行高 173、间距 5，FinishCount (545,14) 84×34，GetBtn (483,56) 209×111 乘 0.65，Rewards 起点 (29,67) 乘 0.55。设计高度下包中心 y=1160，第二行进度 y=1060–1094，原式并不保证按钮都无遮挡。未主张原版有自动避让。

## 修改与静态核对

- Q02。MiniwowDailyTaskSetup.Page 恢复阶段预览箭头实例 #EDD990FF。增量只按 UIDailyTask.arrows[1] 读到 RewardBubble/Arrow，并验证 sprite 地址、非射线和颜色。普通物品箭头、方向、两侧留边与门槛补偿不变。
- Q03。GrowthTrialSetup.Bag 与增量统一为中心枢轴，保持右下锚与 (-165,600) 原坐标。增量从 UIGrowthTrial 的 bag 和 bagEffect 引用检查父层、尺寸、锚及两者位置。原效果为 e_ui_wuping_huode_1 单次渲染，不改粒子资源。
- 短屏问题在 qa1-activity 17.13714 的第一行进度。1080×1920 下若只改中心，包中心 (915,1320) 会覆盖 y=1323–1374 的进度。产品有短屏、SafeArea、立即重排，故 UIGrowthTrialRow.BagDestination 在领取后且列表重建前用原奖励末格右界、当前领取按钮左界求空隙。当包进入按钮列且间隙足够时移到两者中间；按列表上下沿与包半高钳位，避免侵入页签。只移动当次实例，保留未激活预制挂点。MoveReward 将撞击光圈重置到当次实际包中心，积分仍指向原积分挂点。沿用原来数量、动画与结算次序，不等待动画后才发放。
- 只读核 TaskConfig.bytes 和 GrowthTrialTaskConfig.bytes，85 条均为三奖励，原图格宽 154，间距 26。据预制等比换算，末格右界 496.05，按钮左界 753，落点 x≈624.53，放大 1.1 后两侧仍各约 60.8 画布单位。短、2160、2340、2400 无额外安全区时落点 y 分别估计为 1362、1560、1740、1800，模拟上下合计 160 后两端估计为 1362、1640。仅算静态几何，不代替粒子可见区、文字、点击和重排的运行验收。git diff --check 无错误，两个试炼运行文件有 CRLF 提示。

## 主控操作

1. client 编译、Console、项目与停止态核验同首轮，检查无待处理 Library/MW037/request。每步在同目录写唯一临时文件再重命名为该请求文件。
2. 依次投递 detail-preview、detail-apply、detail-verify。每次等 Library/GameCLI/Continuous/daily-surface 下新生成的对应模式 GUID JSON，mode 必须相同、ok=true。preview 校验临时实例且持久状态不变。apply 与 verify 的 arrowAfter 和 bagAfter 必须都为真。仅改 Assets/Data/Widgets/DailyTask/UIDailyTask.prefab 与 Assets/Data/Widgets/GrowthTrial/UIGrowthTrial.prefab。
3. 独立复核两箱预览的颜色和贴合，正常物品箭头不变，检查 1920 与长屏、模拟安全区的三格原点、积分、背包及光圈中心、进度和按钮，重排后确认实际行身份与唯一到账。未触发的状态另列。
