# D-INTEGRATION-02：真实领奖显示依赖缺失

已直接阅读主工程原始证据：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261204-162835-party-natural-I01-prefix/console-after-natural-prefix.json`。唯一error为`UIHomeOpening.PlayRewardQueue`第79行的IndexOutOfRangeException；没有把该显示异常当作奖励事务失败，实际+800金币及83008×3由R另验收据。

`reward-consumer-audit-v2.json`从当前原生prefab只读解析真实小端rewardItemIds与sprite数组，并核对实际TaskConfig/HomeBuildingItemConfig：

|实际领取|奖励|当前消费依赖|所需修复|
|---|---|---|---|
|60329|70001×800|HomeBuildingItem存在，slot0绑定原big_gold GUID|复用，不改此行或重导入|
|60329|83008×3|HomeBuildingItem缺行、prefab slot=-1|补唯一缺失物品行及原名/说明；直接复用现BattleEntry/Images/big_horn.png与GUID；原生RefreshRewardItems|
|10010|76002×10|HomeBuildingItem缺行、prefab slot=-1；原图已安装|补行及原名/说明；复用现Common/Icons/material_76002.png与GUID；原生RefreshRewardItems|
|10010|81005×100|HomeBuildingItem缺行、prefab slot=-1；原图本地已恢复未导入|补行及原名/说明；原生导入exact CommonIcon/big_exp；原生RefreshRewardItems|

83008原CfgItem为副本号角，ui://CommonIcon/big_horn，CommonIcon package/item=`p5rgfp2d/oaew1geiuwd`，原包版本、size/hash/CRC、PathID见`resource-request-v2.json`。原/现PNG SHA相同`6612e57b16e51cf6e0bddeb9559d56d85529855b96fae00d7c7a9c19fe3c9ce1`；现GUID=`02725889f707fa045898612247fd6e6c`。按M明确要求本轮直接复用现`Assets/Data/Widgets/BattleEntry/Images/big_horn.png`，不迁移路径、不重复导入，避免改变其他已冻结引用。

真实消费者：`HomeSystem.OnTaskClaimed`只在result=Claimed且Rewards非空时调用overlay.PlayTaskRewards。`UIHomeOpening.PlayRewardQueue`逐条在rewardItemIds找ID→按slot取sprite，再按HomeBuildingItem取NameTextID，用CommonText解析caption；这四条的全部链路都必须成立。只RefreshRewardItems而不补缺行仍无法得到缺失ID；吞Array.IndexOf错误或跳过奖励图会掩盖缺依赖。本次仅修源表/原生绑定，不加fallback、不裁奖励、不改已提交账目。

生命周期已读实际代码：进入内页由`HomeSystem.OnFacilityPresentation`调用CoverTaskRewards，隐藏root并暂停队列/elapsed；回城恢复可见后继续。每批完成ClearRewardInstances销毁所属图标及caption；队列结束置rewardPlayback=null。`UIHomeOpening.Deactive:74`及`Unref:88`都调用StopTaskRewards，停止协程、清空pendingRewards、销毁rewardInstances并归零句柄，不撤销已发奖励。现异常发生在70001实例已创建之后，尚未走批末清理，故R需用新候选正常重开/领奖并核销毁计数，不用旧错误会话证明清理通过。

新增独立复验要求：60329与10010分别真实手领，逐条观察原图/数量caption、无Console异常、重复点击无二次业务奖励；内页遮盖/返回继续、正常播完无实例残留、播放中退出/重开清空旧实例与队列且不重发奖励，1920/2400各检查真实点击及遮挡。M正式导表/导入/Refresh后补实际GUID和候选hash，再由R复验；当前仅数据/源码读证，未宣称UI通过。
