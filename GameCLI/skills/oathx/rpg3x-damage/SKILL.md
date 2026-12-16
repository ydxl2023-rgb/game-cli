---
name: rpg3x-damage
description: RPG3X 项目中迁移旧属性、伤害公式与 BattleEffect，处理技能、BUFF、天赋、弹道命中和治疗。
---

# 伤害与战斗效果器

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

从旧 XUnitEntity.AddDamage、CaclShield、XHeroEntity.Wear 和当前 BattleDamage.Apply 核对属性来源、AttrFactor、判定顺序、取整与随机边界。不要以临时职业倍率代替旧公式。

## 实施

配置解析放在 BattleEffectConfiguration，逻辑接收类型化命令。技能、BUFF、天赋走 BattleEffect.Execute。每个世界独立维护随机、计时与叠层。撤销沿用相同施法者和 sourceId。区分发射与命中，近战、弹道与范围伤害共用结算。

## 验收

用相同种子对比闪避、最低伤害、暴击、护盾、治疗上限与死亡。验证刷新、驱散、叠层撤销和重复命中，检查逻辑结果独立于帧率。

按需查阅 [damage](../../../examples/unitys/rpg3x/migration/modules/damage/README.md)、[battle-effects](../../../examples/unitys/rpg3x/migration/modules/battle-effects/README.md)、[projectiles](../../../examples/unitys/rpg3x/migration/modules/projectiles/README.md)。
