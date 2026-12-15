# MW-034 两店历史专项

本页记录产品路线和离线核查。仅由本批唯一 Unity 操作者按总台账执行，所有结果由独立验收者判读。三个入口均从历史档启动，绝不加入自然链。当前没有本路线的实跑签收。

## 运行与保护

在 Miniwow 目录运行 `python -X utf8 -B tools/continuous-01-14/product/shops.py` 只核验 T1 和三份输入。实跑在同一命令后附加一个分支名和 `--observer productANew --execute`。执行前核本批重编译观察器对应 T1 源码，脚本用 `verify('T1')` 核冻结标记，`execute` 核实际候选观察器、引用及原件，全程继承 T1 双镜像保护与恢复。

单分支沿用 T1 的 360 秒指针派发截止，独立等待上限包括到店 65 秒、显示整句 45 秒、确认 25 秒、订单清理 110 秒、收款 15 秒。冻结工具的原生入口和恢复耗时另记，360 秒并非进程强制退出时间。同因重试上限 0，不循环调用入口。若异常，先核最近检查点、派发日志、实际收据、录像及恢复，不得因第二次派发不可达而重做交易。

历史输入均相对 `client/Library/GameCLI`。已离线核 SHA256、已领前缀、96 项奖励回执一致性和下列前提。

|入口|输入|SHA256|历史进度|
|---|---|---|---|
|armor-talk|MW054/20261214-105718-late/0004-entered-natural-preferences.json|fe998ba504d962734a9c2e749c0e842a23f1649b9490de96be080807086f1822|49 已领，60980 已领，裁缝店 1 级，61082 未提交|
|ring-talk|MW054/20261214-105718-late/0082-building-60003001-natural-preferences.json|8a4f14723331e7104ce86c735855176d540f995377dcb2ebe4b1077bc7d8a582|51 已领，60859 已领，饰品店 1 级，61088 未提交|
|sales|MW078/history/20261215-034039-late/0058-restart-recruited-natural-preferences.json|16606ba56ead002907548ca8d0a035b97d4ef537dd4991839b66db48ede10a99|66 已领，两店均 2 级，英雄 139 钱包及 11、12 号货架装备可用|

## 原作与判定

- 原作 `BuildingInteractiveModule` 在 `StartConversation` 的回调中 `RequestTaskFinishTalk`。实读 `tbconversation` 3039、3040 各一句，目标 `UIRecruit.OnContinueClick` 区分打字与确认，`RecruitSystem.ReportProgress` 按已完成记录回报。两条路线各在整句可见时中断，回登录后完整重启，检查未领未提交。重进原句后尝试同帧连点，核仅一条完成记录、奖励仍待手领，再走原任务页领取，核实际奖励差额、唯一收据和重启。
- 原作 `ForgeProxy.DealWithHero` 登记预约，`BuildingHeroStateBuyEquipment.BuyEquipmentProcess` 在到达后 0.5 秒发起出售，`OnBreak` 释放中断，`ForgeProxy.OnSellEquipment` 处理服务端响应。目标 `HomeEquipmentPurchaseRuntime` 由 `HomeVillageEntity.CompleteEquipmentPurchase` 本地结算。历史 `MW078/history/20261215-040633-late` 两条原始 counter 轨迹已用脚本的 `check_paid` 离线回算，通过的是旧白装正向样本。帧 1702 与 2949 的前一帧到柜时间分别为 0.4983686、0.499310255 秒，两件各扣 113。旧样本不覆盖本候选连点或失败分支。
- 本次每店以原件库存 110011、110021 依次确认、关店，立即回登录，真实帧采样区分已成交和未成交。已成交绝不重买。仅在观察到唯一旧预约、未成交、重启预约为空、库存及双方钱包和回执均未变时才允许同件重新下单一次，要求新预约 ID 不同。再次确认和收款各尝试同帧连点。核个人钱包、货架、装备、旧装退回、销量、收入和玩家金，最后完整重启。无需购买材料或额外制造。
- 冻结 `Chapter076Observer.DoubleTap` 按名称独立射线两次，先查指定页面拥有目标。仅应用于本路线已确认前台的末句、确认和收款。事后核两次命中和位置，第二次为空或被挡仅能证明入口关闭，不能算两次业务受理。回登录释放只能覆盖会话中断，不能代签 `HomeEquipmentPurchaseRuntime.Fail`。自然出现业务拒绝时保留轨迹待核，不注入故障，不改路径、钱包或时间。未实际出现的业务失败、二次提交、绿装、升级及布局专项仍需独立列缺证。

## 回读

原始证据位于 `client/Library/GameCLI/Continuous/shops-<入口>/<本次唯一目录>/`。逐项查 `source.json`、`shop-route.json`、`native.jsonl`、`actions.jsonl`、`transactions.jsonl`、`checkpoints`、`*-counter.jsonl`、double 和 actual-dispatches 快照、连续录像事件与封片、`restoration.json`、`duration.json`，异常另查 `failure.json` 和 Console。保留原片在本机。普通完成标记没有独立签收效力。
