# 场景任务奖励动画

用户红框为任务领取奖励的金币/材料散落收取，依据 `BuildingGameMode.ChapterTaskRewardsAnim`、`UIPlayerSceneRewardCom.Play/OnUpdate`、Building/PlayerSceneRewardCom及PlayerSceneReceiveRewardCom，而不是交易行支付或购买飞行。视频130～150秒片段对应首次医院、购买材料及领取任务奖励阶段；不能仅凭商人站位把动画接到购买事件。

## 当前实现

HomeSystem监听已有TaskClaimed，只有Claimed结果触发表现；没有更改TaskEntity、奖励发放或存档事务。UIHomeOpening.Rewards负责显示，读取Config.Task.Rewards；图标和名称通过HomeBuildingItem配置匹配，编辑器序列化绑定原Sprite。相同奖励类型换任务只改配置，不新增任务ID分支。

每种奖励最多6个图标；原46×47图标等比适配。开始于玩家位置+1.5高度，随机平面散布为insideUnitCircle×[2,3]；水平0.75秒线性、纵向BounceOut。0.8秒后以原20倍跟随速度吸向玩家位置+1，图标缩小至0.2；接近屏幕目标后移除。收取文字在玩家+3.5高度，按0.83秒间隔显示；保留原1秒上浮/消隐节奏。

建筑内页覆盖时排队等待Home可见；已有动画暂停并隐藏。页面关闭停止所属协程，销毁临时图标并清空队列。动画不冻结角色，吸入目标持续跟随移动位置。

模板通过正式UGUI dry-run/write生成；引用通过MiniwowStoryDetailsSetup原生Prefab序列化绑定。`reward-ui-source.json`及`PlayerSceneReceiveRewardCom-animation-source.json`保存原组件/transition与源哈希。

## 验证边界

完整新手回归之后，隔离验收把60102设置为已完成，再通过真实TaskClaimRequested和现有奖励事务领取：该步骤专门验证混合金币与材料奖励，不冒称重新游玩了60102全部前置操作。每轮先备份，最后恢复当前用户进度。

连续采样8帧检查图标散落/回收、同次金币材料数量、隐藏界面队列、重复领取不重播/不重复入账、结束后无残留。第一轮记录器延迟枚举已销毁Transform造成失败，已改为帧内ToArray快照；没有通过屏蔽异常处理。

最终回归passed=true，Console 0 error；检查点 Library/OpeningQA/prebattle-user-20261201-112423.json 已恢复并停止Play。混合奖励验证：峰值12图标，金币+10、宁神花+50，仅入账一次；隐藏队列、回收清理、重复领取均通过。8帧图标计数为 [12, 12, 12, 12, 10, 0, 0, 0]。代码检查0 error，架构0 issue；源码索引559文件current。
