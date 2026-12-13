# 珠宝店与裁缝店任务接入

2026-12-11。复用 RepairFacility、服务器事务结算、FacilityRepairView 和通用修复按钮，不新增商店专属任务代码或协议。

## 配置

现有旅店→医院→商店→狮鹫→铁匠铺之后，追加珠宝店62006、裁缝店62007。各消耗10金币、奖励10金币，施工3秒，自动领取。这里实现建筑修复与NPC解锁，不包含购买珠宝或制作服装的业务界面。

|设施|建筑|NPC资源|站位|
|---|---|---|---|
|7 珠宝店|99995 / rubble_building-60016-6034b8473a1e7dfc69d3|23001，不持武器|保留用户点位(-8.47,0,35.62)、Yaw108.20002|
|8 裁缝店|99994 / rubble_building-60003-83a4ac9a4dcd4df8bae3|25001，不持武器|(5,0,43)、Yaw90|

两模型使用前次交付的 jeweler/tailor repaired prefab，原破损模型保留。裁缝场景节点通过Unity编辑器API移入Buildings，世界Transform不变，新增EditorOnly NpcAnchor；已有七个站位不改。使用现有NPC编辑器可继续调整并同步Excel。

## 存档兼容

DataBaseService.Login先补齐新任务记录，再根据设施门槛处理解锁：UnlockTask=0维持默认开放；其余仅保留对应任务已领取的解锁。旧设施7的默认开放记录因此被移除，需完成珠宝店修复。已完成的其他建筑、英雄、装备、技能和货币保留。所有任务unlockFacilities目标的Facility.UnlockTask与该任务ID一致；配置验收覆盖此约束。

原怪物入侵条件IsFacilityUnlocked(5)不变，没有擅自改变既有战斗节奏。

## 验证记录

- development源码漂移检查：current，559文件。
- 配置源及精确导出验证：runs/20261211-jeweler-tailor-config。
- 场景差异、旧存档模拟、完整七任务流程证据：runs/20261211-craft-facilities。
- 测试采用独立GUID数据库，不重置用户任务和资产。

结果：accepted。最新完整流程 PASS ALL，包含七任务真实按钮点击、八个设施站位可达、新旧存档兼容、扣费和领奖幂等、施工暂停/恢复、NPC显示、退出与重登。已检查实际Game截图和场景遮挡射线；裁缝初始站位不可达、第二候选被树冠遮挡，最终(5,0,43)可达且NPC全身可见。没有移动树木或覆盖用户原七个站位。

运行代码/架构检查零error；最终Unity Console零错误。独立只读验收task_source_review通过，旧1–7站位及裁缝原世界Transform保持。临时Editor脚本已删除；源码与运行证据保留在tools/runs。未执行独立Player构建。
