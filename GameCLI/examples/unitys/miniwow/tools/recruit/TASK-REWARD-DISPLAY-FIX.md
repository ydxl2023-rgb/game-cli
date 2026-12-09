# 3-2领奖显示越界修复

2026-12-05用户现场：`UIHomeOpening.PlayRewardQueue`第79行`rewardSprites[slot]`越界。60325真实已Claimed，账本70008=400、81001=7，金币20910、村庄2级；奖励已提交，不能再次补发。最新领奖后原档双备份SHA `73da56584502b54a9683326d46ded738962c573dc887bccbb8002275de9dacef`，保护记录`client/Library/GameCLI/ChapterOneCloseout/20261205-122746-reward-error-native-protection/protection.json`，禁止还原此前未领奖档。

## 原机制、目标与差异

原客户端实际`Zombie/TaskProxy.TaskReceiveRequest`处理成功ack后按领取类型通知`ReceiveChapterTaskRewards`；`BuildingGameMode.ChapterTaskRewardsAnim`按每项`TbItem.Data(id)`获取原图和名称，每项最多6个散落图，0.8秒后显示逐项名称数量。`UIPlayerSceneRewardCom.Play/OnUpdate/OnHide`控制飞向玩家、回收和隐藏状态，不再授予经济奖励。服务端授奖事务不能由客户端还原，本地沿用已签收的库存/任务收据事务。

目标`HomeSystem.OnTaskClaimed`仅成功Claimed后发给`UIHomeOpening.PlayTaskRewards`，实际队列从序列化`rewardItemIds`查索引，再取`rewardSprites`及`HomeBuildingItem.NameTextID`→`CommonText.Get(int)`。`StopTaskRewards`随Deactive/Unref清空队列和所属实例；表现与已持久奖励独立。原作按物品身份消费；本地因UGUI原生图引用使用已有共享显示表和并行序列化数组，不引入新加载器或替代动画。

根因是70008同时缺共享显示表和预制引用，IndexOf=-1；仅限制索引/吞异常/跳过图标仍会丢失原作显示或随后查表失败。本次按现有机制补齐源`HomeBuildingItem`70008、原`永恒晶钻`名称及原说明，复用已安装`ui://CommonIcon/big_zuanshi`对应`Assets/Data/Widgets/Common/Icons/big_zuanshi.png`，原PNG字节完全相同、GUID `f9e8f346455c5ae42871954107cec12a`。原FGUI itemID/来源及meta/哈希见`client/Library/GameCLI/TaskRewardDisplayFix/original-item-and-resource.json`。不改奖励数量、任务状态、经济代码、原动画或资格。

源表由`configure_reward_display.py`通过现有UnityCLI excel dry-run/insert最小追加，名称ID240016/说明240017；正式e2cs导表及各现有验证通过。随后仅调用已有`MiniwowStoryDetailsSetup.RefreshRewardItems`，经PrefabUtility绑定原预制，保留GUID；实际差异只有新增ID和对应Sprite，未手写YAML。第一至第三章以及10010的已交付奖励依赖全部核对，不声称其他未实施章节完整。

## 验证与此前结论更正

上轮4/4中，奖励数额、防重和持久化仍有账本支持；领奖后约1.19秒即Stop、未等动画结束且原Play中没有Console采样，不能证明奖励UI或当次无异常。独立R在原报告追加更正，不删除失败或覆盖旧证据。

本次候选6095文件，manifest SHA `990d7cf579de4c3302034457d8661270f4785a3bc9309a6b1bd2a6a4887207ee`，相比村庄修复仅9个配置/生成/绑定文件改变，未改运行时代码。正式导表、编译、代码和架构检查通过，development漂移stale559保留未刷新；静态覆盖限制随原报告保留。独立验收需在原Play内完整观察图标、caption、队列结束和实例清理，然后采样Console；补遮盖/返回、播放退出/重进，以及最新已领奖档不重复发奖、之后正常奖励可播。独立结果待R正式记录，不以旧4/4直接复用显示结论。

保护采集先保存真实Console与逻辑存档；暂停Play的GPU捕获没有产生帧，超时保留为工具失败。恢复帧后使用现有Editor GameView截图，随后Stop并完成上述最新原档双备份，无经济请求重试。

12:42 R归还Unity：本轮`20261205-123825-task-reward-display-live`所有runtime要求通过，完整真实领奖看到两种原图和名称数量，队列及实例自然回基线，原Play内Console0；遮盖/恢复、播放中返登、重开后普通金币展示及完整重启防重均通过。展示复播明确不发经济奖励。最终停止并精确恢复最新73da原档，6095候选无漂移；离线审片与正式结论由R继续记录。

12:43 M正常登录恢复用户主城：60325仍Claimed、当前跟踪60327，金币20910、永恒晶钻400、狮鹫哨7，全部物品/收据/装备/招募/英雄金币/编队与本次用户原档相同；未再次领奖或推进其他任务。Console0，Play保持供用户继续。证据`client/Library/GameCLI/ChapterOneCloseout/20261205-124251-reward-display-user-resume/`，其中`user-business-preserved.json`记录逐项比较。

R最终签收：RD01–RD04 4/4 passed、failed0/incomplete0，两片quick/ui-motion及两个必要caption整帧审查通过，无新增产品缺陷。`tools/multi-party-battle/acceptance/task-reward-error/SUMMARY.json` SHA `3f1b95fbd48a59a7e6f489169185b5e8912486dc09c1eafe0330c193932bae1b`；完整漏检更正和本次验证在同目录`REVIEW.md`。村庄等级原四组在新候选上的差异复验签收为`acceptance/village-level/SUMMARY-after-reward-fix.json`，前三项按runtime未变复用，领奖项使用本轮完整实跑；旧坏候选摘要保留3/4而不重写历史。
