---
name: rpg3x-tasks
description: RPG3X 项目中开发 TaskSystem、任务链、导航、交互、学习、灭火和领奖解锁。
---

# 任务与引导

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从 propTask、TaskParameters、MasterEntity 和 TaskSystem 追踪激活、完成、领取与后继。按条件类型解析参数，避免按任务编号写分支。

## 实施

导航只负责抵达。LearnSkill 查持久等级，ExtinguishFire 验证已学、火源、位置与完整引导。修复由点击触发。服务器事务校验并保存，界面按已提交数据刷新。

村庄建筑首次修复和战损重建统一消耗 CollectRepairWood 目标指定的木材数量。新增修复沿用服务端扣费，禁止只在表现层消耗。交付物品或货币沿用收信飞行动画。

## 验收

验证缺条件、重复点击、自动领取、重登和旧档已解锁跳过。冰雨三处灭火后先救援、招募，再修医院和商店，买花、制药、治疗，再接狮鹫吹哨、双英雄招募、旅店和炸鱼补给。按章节 TaskIDs 排序，不能按任务编号排序。验收要核对招募去重、移动取消、提前提交与实际库存变化。见 [救援和生产](../../../examples/unitys/rpg3x/migration/modules/rescue-production/README.md)。

从 taskChapter 的 TaskIDs 获取有效招募配置，旧表未引用的同名条件可能没有角色编号。救援招募与健康招募按 rescueTaskId 区分。交易和制作复用已领奖配方，验证主线资源预留、重复请求、订单离线恢复和守卫与入侵存档隔离。见 [守村和补给](../../../examples/unitys/rpg3x/migration/modules/home-supply/README.md)。

首次出征接在补给和铁匠铺之间。Expedition 只在实际战斗胜利后结算，禁止在抵达或点击时直接完成。按英雄实例选队员，验证撤退、失败、重复结算和重登。见 [首次出征](../../../examples/unitys/rpg3x/migration/modules/expedition/README.md)。

按需查阅 [task-system](../../../examples/unitys/rpg3x/migration/modules/task-system)、[facility-tasks](../../../examples/unitys/rpg3x/migration/modules/facility-tasks/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)。
