---
name: rpg3x-skills
description: RPG3X 项目中开发技能学习、释放条件、AOE 点位、持续引导和逻辑帧事件。
---

# 技能学习与施法

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

核对 propCharacter.SkillList、默认技能、propSkill、propSkillAttr 与 hero_ranks。学习经服务器校验并保存，刷新对应英雄与已装配技能，保留冷却。

## 实施

按 AutoCast、CastCondition、TargetMode、CastMode 判断。手动点位技能排除自动选技。冰雨需法杖，RequestSkillAtPoint 接收固定世界坐标，按 0 传鼠标落点，救火按钮传火源中心。Magic1 循环引导 3 秒，移动中断。Hit 在逻辑时间线结算，声音、预警、特效交给显示。

## 验收

测试未学、错形态、超距、冷却、重复输入、移动取消、暂停和完整命中。同时检查普通技能仍能自动攻击，重登后等级与奖励一致。

按需查阅 [skill-learning](../../../examples/unitys/rpg3x/migration/modules/skill-learning)、[skill-timeline](../../../examples/unitys/rpg3x/migration/modules/skill-timeline/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)。
