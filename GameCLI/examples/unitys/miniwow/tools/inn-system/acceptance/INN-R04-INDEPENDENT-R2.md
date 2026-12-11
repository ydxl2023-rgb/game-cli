# INN-R04：取消旅店旧路线覆盖购装新路线（独立确认）

2026-12-08，`/root/inn_media_review`。独立只读复核已封闭run `client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-153444-party-ix-route/`。候选final02 SHA `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。**确认主R退回的真实产品缺陷INN-R04；本报告保留原失败，不因M已修源码提前签通过。**未参与实现、未用computer-use、未调用Unity/产品/存档。

## 合法准备与明确测试边界

本轮真铜购买库存金币−120，实际原生锻造确认产生110002实例8；前段视频保留商店数量/购买、锻造页与确认，原指针/前后实体与检查点可复核。后续仅以显式字段差异夹具设置129在Home/1行动力、未付费GoingToWait；保留真实已锻造实例、鱼、全部钱包、食物、收据及seed，不称为自然探索所得的1/5前史。

实际辅助器在同一个Unity frame先调用InnReviewObserver.ClickHero→真实HeroCancelClick射线，再调用既有EquipmentPurchaseBoundaryFixture.ReserveDeclaredConcurrency。后者是正常forge.SelectHero/SelectEquipment→HomeVillage.ExecuteBlacksmith(Sell)业务预留，不写私有路线/到达/金币或时钟；明确是声明同帧聚合边界，**不是同时点了两个真实UI按钮的自然操作宣称**。这一界面输入与正常业务预留的次序足以验证旧路线清理不得覆盖新所有者。

## 独立原始复算与动态确认

两个原始record均done且正常End：337帧/150帧，R2重算raw-manifest全部493文件size/SHA一致。按现encode_capture.py原时间戳、只垂直翻转形成审片副本，原帧未改：

|视频|长度/尺寸|SHA256|
|---|---|---|
|`media-r2/01-forge/final02-r04-forge.mp4`|30.40秒/720×1280|`62d536c0c9b74b8d11a532546d527976a4497a6424e3c51b16bc5a10a33aa85d`|
|`media-r2/02-handoff/final02-r04-handoff.mp4`|17.72秒/720×1280|`6a3aa94cfac79001a8a02dfee035c8257d6120241717c59fde5d0c7c8ef669ce`|

按analyze-video quick/ui-motion先scan并读3张时间轴图/索引，再inspect后段9.2～17.72秒，共4聚合图、0完整帧。可见真实旅店选择页取消、关页后129蓝色模型与购装等待泡仍在同一位置；周围角色/场景变化证明录像未整体冻结。数值和身份由真实counter/world实体数据核，不从缩略画面猜钱包。

frame189：129原GoingToWait、Actor6 Moving，实际HeroCancelClick accepted后visit Complete且没有旅店收费；同帧正常购装返回result0，order=`db327f21eb6f4f2cb8f95ae44e45efa4`，实际equipment8/recipe110002/本人price113、committed=false。

随后frame194～243共17份独立counter快照、实际5.092秒：Actor6始终Waiting，position=`(-20.4065914,35.1613922,1.89669681)`完全不变，私有route始终只有该当前位置一个点，waypoint=1。Counter owner仍持同一purchaseId，自己的destination=`(-2.06,35.1613922,26.14)`、arrived=false；XZ尚距柜台30.403。所有样本Editor未暂停、实际时钟推进、order未提交、129钱包不变；实例8仍在真实货架，未到柜台不扣113。Console错误0不等于路线正确。

这排除了假缺货/钱不足、未接纳预约、暂停时钟、未真实锻造或已经成交的解释。原inn过期路线在购装装好新路线后清理，给Actor塞回当前位置单点，Counter owner因为自己的route仍存在而不重新安装，造成可重复的所有权断链。

`media-r2/audit-r04-r2.py`独立复算输出`r04-data-audit-r2.json`，保留指针、实际全部17 actor/owner样本、经济首尾、route/counter原始trace SHA及恢复摘要。

## 修复验收边界

M选择沿原“先清旧动作再装新动作”机制，把相同stale-route循环移到HomeVillageRuntime.Tick前部；不添Actor字段/第二AI框架。本报告原动态失败保持。静态最小差异另审，新候选必须重放本case到真实柜台、0.5秒飞币成交、原等待与独立反馈，并复验取消→探索的实际原出口坐标与map进入，不能只看到dispatch Moving就代签物理出口。

主R本run finally恢复记录exactNamespaceRestored=true/native7/activeBackup=false、Stopped；R2只读引用该恢复原件，未恢复任何用户档。索引为本run `media-r2/INDEX-R2.json`，完整MW-064仍由主R整矩阵签收。
