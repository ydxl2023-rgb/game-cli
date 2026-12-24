---
name: rpg3x-tasks
description: RPG3X 项目中开发 TaskSystem、任务链、导航、交互、学习、灭火和领奖解锁。
---

# 任务与引导

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 新任务先评估配置

涉及派发、抢占或空闲补位时执行 [任务导演](../rpg3x-director/SKILL.md)。涉及玩家表现、耗时或弱项分析时执行 [玩家统计](../rpg3x-statistics/SKILL.md)。统计分析不得改变主线剧情。

1. 先把需求拆成触发、前置条件、目标、执行过程、结算和后续任务。对照有效章节、propTask、propTaskDirector、现有表达式和执行代码，找到可复用的配置实例。先尝试用现有任务组合、参数或表达式完成需求。
2. 开工时简短说明哪些环节可以直接配表。能完整配置时，只修改配置及必要导出物，禁止为了新剧情新增 C# 分支、任务类型或接口。
3. 配置无法覆盖时，先指出具体缺口和现有机制的限制。优先扩展已有参数或条件查询，只为确实缺失的行为补充可复用的任务类型、条件接口或执行步骤。不得按具体剧情、人物、建筑或任务编号特判。补齐后回到表中组装本次任务。
4. 每次扩展都在[任务能力与配置说明](../../../examples/unitys/rpg3x/migration/modules/task-system/director.md)登记用途、参数、约束和可复制实例。用另一组配置验证复用，并回归原流程。只记录已实际支持的能力。

## 定位

从 propTask、TaskParameters、MasterEntity 和 TaskSystem 追踪激活、完成、领取与后继。按条件类型解析参数，避免按任务编号写分支。

## 实施

导航只负责抵达。LearnSkill 查持久等级，ExtinguishFire 验证已学、火源、位置与完整引导。修复由点击触发。服务器事务校验并保存，界面按已提交数据刷新。

首次修复优先使用任务的 repairWood。未指定时和战损重建一样使用 BoardSupply 绑定的默认木材数量。新增修复沿用服务端扣费，禁止只在表现层消耗。交付物品或货币沿用收信飞行动画。

新增剧情必须复用任务条件与配置，禁止按角色名、具体任务编号或固定诊费编写分支。入院、治疗、付款、对话、招募与可选袭击见 [医院救援配置](../../../examples/unitys/rpg3x/migration/modules/rescue-production/clinic.md)。用隔离配置更换奖励和台词验证。

区分地面拾取与主动采集。木板、掉落树种等物品进入有效范围后自动逐件拾取，不显示按钮，保留任务开放条件。采集、砍伐、打水、收割使用资源上方的圆形按钮，复用 canHarvest 与 ShowHarvest，保留连续砍伐。商品和金币交付沿用拾取的 ItemFlight 轨迹、时长和缩放，不叠加屏幕横移。验证自动拾取不重复、主动采集不误触、导航互不干扰。

## 验收

验证缺条件、重复点击、自动领取、重登和旧档已解锁跳过。灭火按当前任务的 useBucket 选择打水或技能流程。按章节 TaskIDs 排序，不能按任务编号排序。验收要核对招募去重、移动取消、提前提交与实际库存变化。见 [救援和生产](../../../examples/unitys/rpg3x/migration/modules/rescue-production/README.md)。

从 taskChapter 的 TaskIDs 获取有效招募配置，旧表未引用的同名条件可能没有角色编号。救援招募与健康招募按 rescueTaskId 区分。交易和制作复用已领奖配方，验证主线资源预留、重复请求、订单离线恢复和守卫与入侵存档隔离。见 [守村和补给](../../../examples/unitys/rpg3x/migration/modules/home-supply/README.md)。

首次出征接在补给和铁匠铺之间。Expedition 只在实际战斗胜利后结算，禁止在抵达或点击时直接完成。按英雄实例选队员，验证撤退、失败、重复结算和重登。见 [首次出征](../../../examples/unitys/rpg3x/migration/modules/expedition/README.md)。

按需查阅 [task-system](../../../examples/unitys/rpg3x/migration/modules/task-system)、[facility-tasks](../../../examples/unitys/rpg3x/migration/modules/facility-tasks/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)。

- 需要点击后再对话的招募、救援等活动，复用 propTask 的 dialogue 数组和通用活动回调。自动剧情使用 FinishTalk。验证最后一句前不发奖、不入队、不刷怪。
- 地点型任务统一从 HomeWorld.TryTaskPoint 取目标和半径，默认只显示终点光圈。点击任务条的描述或「前往」后才显示绿色虚线，任务变更清除授权，邮件和剧情自动导航不显示虚线。按下摇杆、键盘移动或手动选点时立即隐藏虚线，保留终点光圈。松开后保持隐藏，直到再次点击任务条。调试网格独立。前往按钮与标记共用可达落点。RepairFacility 到达后，任务条「修复」和屋顶按钮共用 RepairFacility 方法，前往不消耗木材。检查被阻挡的目标格、缺材引导、到达隐藏和任务切换。GatherHerb 使用 duration 计时并复用包扎动作，移动打断不发奖。村长点击一次砍伐后持续挥斧，按 Logging 配置的 swings 和 secondsPerSwing 结算。首次交付目标更新时保持砍伐。按下摇杆立即停止，未完成的一轮不结算，松开后等玩家再次点击砍伐才从第一斧重新开始。

- 事件任务参考墓地引导。用 propTaskDirector 的 Condition、Priority 和 Interrupt 控制派发和插队，未触发不占主线。验证阵亡快照、重登、全员倒下时求助、复活去重和原目标恢复。
