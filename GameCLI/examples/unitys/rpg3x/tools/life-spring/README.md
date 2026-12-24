# Home 生命之泉

`HomeWorldGeometry/Buildings/LifeSpring` 的世界坐标是治疗中心。场景绑定、战斗建筑 99991 和设施 14 指向同一对象，交互点在泉边。水井独立负责取水。移动泉体时需同步 propFacility 的交互点，并重新烘焙 HomeGrid。

## 首次修复

第 12 天起，已修复旅店的小镇由 propTaskDirector 规则 29 派发任务 62024。首次修复消耗 60 木材和 100 金币，沿用施工倒计时和重建存档。已解锁的泉水保留。未解锁时保留导航占地，建筑生命为零，关闭泉水、治疗、回撤与攻击目标选择。仅任务能启动首次施工，战损重建入口在解锁后可用。

## 数值

在 config/propConst.xlsx 的 CONST_HOME_RUNTIME（90001）中编辑下列字段，使用项目 e2cs 导出。百分比使用 0–100 的整数。

|字段|默认值|用途|
|---|---:|---|
|springRadius|5|XZ 平面治疗半径，单位为 Unity 世界单位。导航在 80% 半径上采样 24 个点，环上应有可到达的空地。|
|springHealPercent|8|每个模拟秒恢复的最大生命百分比。0 停用。|
|springRetreatPercent|20|低于此值时主角和驻村英雄自动回撤。0 关闭自动回撤。|
|springResumePercent|100|达到此值后恢复原有战斗和巡逻。请设为高于回撤阈值且不超过 100。|

## 美术和验证

使用 Blender 5.2 在独立后台进程运行 build_spring.py 可以重新生成 art/life-spring/LifeSpring.blend 和对应 FBX。脚本会重建当前 Blender 场景，源模型采用顶点色，UV 的第一维标记石材、水面、水流和浮晶，第二维记录水流进度。Unity 的 LifeSpring.prefab 维护材质和粒子。Healing 使用世界坐标，仅实际治疗事件产生绿色加号。

生成废墟时在 Blender 命令行的脚本路径后添加 `-- --ruined`，输出 Ruined.blend 和 Ruined.fbx。预制的 Intact、Ruined 两个节点保留相同的地面尺寸，共用 LifeSpring 材质。BuildingShape 根据生命值切换模型和特效。

隔离存档验证记录见 runs/20261221-farm/spring，涵盖首次修复、材料扣除、治疗和入侵目标。
