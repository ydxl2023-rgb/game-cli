# 旧工程角色与战斗设计分析

分析日期为 2026-12-01。旧工程位于 `D:/Works/rpg3x/master/v0`，本文件只记录读取到的设计和迁移依据，没有修改旧工程。

## 分析范围

本次读取了以下来源

- `programmer/code/Scripts/Game/Entity/XUnitEntity.lua`
- `programmer/code/Scripts/Game/Entity/XHeroEntity.lua`
- `programmer/code/Scripts/Game/Entity/XMonsterEntity.lua`
- `programmer/code/Scripts/Game/Entity/XSkillEntity.lua`
- `programmer/code/Scripts/Game/Entity/XFightEntity.lua`
- `programmer/code/Scripts/Game/Fight/XFightLogic.lua`
- `programmer/code/Scripts/Game/Fight/XFightCopy.lua`
- `programmer/code/Scripts/Game/Fight/XFightEndless.lua`
- `programmer/code/Scripts/Game/Fight/XFightChallenge.lua`
- `programmer/code/Scripts/Game/Fight/XMoveShape.lua`
- `programmer/code/Scripts/Game/Fight/XUnitShape.lua`
- `programmer/code/Scripts/Game/AI/XAIInput.lua` 和 `XAIActor.lua`
- `programmer/config/client/prop_character.lua`、`prop_attr.lua`、`prop_skill.lua`、`prop_skill_attr.lua`、`prop_buff.lua`、`prop_talent.lua`

配置表当前可见 31 个角色定义、54 个技能定义、293 个技能等级属性定义、13 个 Buff 定义、34 个天赋定义。

## 角色设计

### 角色分类

旧工程使用 `XUnitEntity` 作为战斗单位基类，通过位标志同时表达角色类型和阵营。

| 类型 | 内容 | 代表配置 |
| --- | --- | --- |
| Hero | 可收集、升级、穿戴装备和天赋的五个职业 | Warrior、Magic、Pastor、Robbers、Hunter |
| Monster | 普通敌人，使用职业共享技能和独立属性因子 | Warrior、Magic、Pastor、Robbers、Hunter、monster06 |
| Boss | 独立模型、Boss 血条和更高强度波次 | monster08、CactusBossy、CactusNails |
| Pet | 由技能召唤，归属召唤者的战斗单位 | FlyingGolem |
| Interactive | 场景交互或持续效果实体 | FireRain |

Hero 配置包含基础属性表 ID、装备默认槽、技能组、技能列表、天赋和 Avatar 引用。Hero 运行时还保存 `unlocked`、等级、经验、装备、技能等级和天赋状态。Master 初始化时会把全部 Hero 配置建立为锁定条目，登录同步后再恢复实际解锁状态。

Monster 通过 `AttrFactor` 叠加难度或波次因子，并自动加入 Enemy 类型。Boss 仍然沿用 Monster 的战斗单位实现，但使用 Boss 类型和 Boss 血条。Pet 根据 Owner 的阵营决定 Player 或 Enemy 类型。

### 职业职责

- Warrior 使用近战扇形攻击和 Charge，基础属性偏向 Strength、Stamina、Defense、Block。
- Magic 使用远程目标技能和弹道，技能中包含火球、雷电链和范围效果，属性偏向 Wit、MP 和元素伤害。
- Pastor 提供攻击和 Heal 技能，治疗目标使用 Friend 或 Patient 选择。
- Robbers 使用近战多段攻击和高机动技能，配置了多组扇形攻击。
- Hunter 使用远程攻击和弓箭资源，主要通过目标技能和 Bullet 攻击命中。

职业差异由属性表、技能组、装备职业限制和动画资源共同形成。没有单独的职业脚本类，迁移时应保留数据驱动方式。

## 属性和养成

`XUnitEntity` 根据 `Character.Attr + level` 读取等级属性。若配置有 `AttrFactor`，则使用 `AttrFactor + factor` 读取因子表，再对 Strength、Agility、Wit、Stamina、Spirit、HP、MP、Attack、Defense 进行乘算。

基础派生关系如下

- Strength 影响 Attack，常数为 3
- Agility 影响 Defense，常数为 2
- Stamina 影响 MaxHP，常数为 10
- Wit 影响 MaxMP，常数为 5
- Spirit 影响 HPRecover 和 MPRecover，常数为 0.3
- 四种元素伤害汇总为 Damage
- HP、MP、Shield 受到上限约束
- 战斗中每 5 秒执行一次 HP 和 MP 恢复

战斗属性还包括 HitRate、DodgeRate、BlockRate、CriticalRate、CriticalStrikeRate、IncreaseDmg、MitigationDmg、Damage2Mp、SuckHP、SuckMP、Thorns 和四种元素抗性。装备、天赋和 Buff 通过统一属性修改入口影响这些值。

## 技能设计

技能分成 `propSkill` 的功能定义和 `propSkillAttr` 的等级属性。一个技能组通常有 9 个等级，技能等级通过 `GroupId` 和 Level 关联。属性包含冷却时间、目标类型、最小和最大施法距离、几何检测类型、角度、目标数量、伤害倍率、消耗和效果列表。

来源中出现的命中检测包括 Target、Fanshaped、Circle、Triangle、Rectangle、Sector 和 Ring。目标选择包括 Self、Closer、Target、Enemy、Friend、Furthest、Boss、Npc、Patient 和 All。

技能执行顺序为

1. AI 或玩家输入选择技能和目标。
2. 检查目标集合和施法距离。
3. `XUnitShape` 驱动动画，攻击动画事件携带攻击帧数据。
4. 普通攻击帧按几何范围生成 DamageEvent，Bullet 攻击生成弹道并在命中回调生成 DamageEvent。
5. `XFightLogic` 在 FixedUpdate 中合并和处理同一攻击者的命中事件。
6. 目标收到命中后执行 AddDamage，再执行技能 Effects、受击动画、Buff 和战斗事件。

效果系统支持 Attr、AddBuff、RemoveBuff、AddStatus、RemoveStatus、Timer、AOE、Bullet、Path、Play、PlaySfx、Skin、Summon、Hostility、UseSkill、Teleport、Sound，以及条件分支 Cond。技能数据因此同时描述数值、目标、动画帧和表现效果。

## 伤害规则

`XUnitEntity.AddDamage` 的顺序为命中判定、闪避判定、基础伤害、暴击、格挡、技能倍率、外部伤害、护盾和生命变化。

基础伤害可表达为

```text
ceil(max(attacker.Attack - receiver.Defense,
         attacker.Attack * 0.05)
     * (1 + attacker.IncreaseDmg * 0.01
          - receiver.MitigationDmg * 0.01))
```

- HitRate 和 DodgeRate 使用 0 到 10000 的随机判定。
- CriticalRate 将伤害乘 2。
- CriticalStrikeRate 将伤害乘 4。
- BlockRate 在允许格挡时将伤害乘 0.9，最低为 1。
- 技能 DamageRate 以百分比附加到基础伤害。
- Heal 技能走同一个入口，但结果写入 HP，并叠加 Heal 属性的外部治疗。
- 伤害优先扣 Shield，再扣 HP。
- Damage2Mp 会按受到的伤害恢复 MP。
- 单位死亡时记录 Murderer，清理 Buff，并触发 Dead 事件。

这里有一个需要迁移时单独复核的来源问题。`AddDamage` 调用 `XAttrCalculator.CalcAttrValue` 时传入了未在该函数局部定义的 `caster`，因此带动态 Value 的技能需要用旧运行结果或设计表重新确认。

## 战斗状态和玩法

通用战斗状态为 Load、Ready、Fight、Dead、Reset、Over。加载阶段读取关卡、场景生成器和角色 Avatar，Ready 阶段完成倒计时，Fight 阶段启动 AI、输入和事件，Dead 阶段处理复活或结算，Over 阶段提交结果并离开战斗。

### GameCopy

玩家通过场景 Generator 触发敌人波次。触发后按 Generator 中的单位配置创建 Monster，全部敌人清除后继续触发下一个 Generator。没有可触发 Generator 且敌人已清空时进入 Dead。

### Endless

无尽模式按层生成波次。普通层从 1 到 5 个怪物的权重表中抽取，Elite 层使用更高因子，Boss 层使用 Boss 波次。层数还会改变属性因子。胜利后英雄复活，提交章节进度和资源，然后继续下一层。

### Challenge

挑战模式从双方玩家档案复制 Hero。玩家方加入 Player 类型，对手方加入 Enemy 类型。双方出生点按场景标记分配，任意一方没有存活角色时结束并打开挑战结果界面。

## AI 和玩家控制

玩家通过 UIEndless 的虚拟摇杆向 `XInput` 投递 Move、Stay 和方向拖动事件。当前 InputActor 的角色由 FightEntity 保存，其他己方角色仍由 AI 控制。

AI 状态包括 Think、Idle、Pursuing、Attack、Dead、Home、Follow、Detection。AI 会根据可施放技能的优先级、目标类型和距离决定追击或攻击。GameCopy 的敌人从 Detection 开始，其他模式通常从 Think 开始。AI 使用 NavMesh 移动，命中或死亡时停止移动并重置当前目标。

## 迁移结论

首个本地战斗切片需要保留以下闭环

1. 本地玩家档案创建一名 Warrior，包含等级、属性、默认技能和最小装备状态。
2. 从 Home 进入一张 GameCopy 关卡并加载场景 Generator。
3. 玩家通过虚拟摇杆移动，角色自动选择近战目标并执行普通攻击。
4. 敌人使用 Detection、Pursuing、Attack 状态追击和攻击。
5. 命中、闪避、暴击、格挡、死亡和伤害数字产生可验证结果。
6. 清除波次后进入结算，保存关卡进度和玩家 HP、经验、资源，再次启动可以恢复。

M1 只需要先实现本地档案和可靠存档。M2 再实现上述最小战斗闭环，技能效果、装备、天赋、无尽和挑战模式按实际依赖扩展。旧 Lua 运行时、远端 RPC 和服务端登录不应被带入新 C# 产品。

## 当前未验证项

- 本次分析读取了旧源码和生成配置，没有启动旧 Unity 工程，因此动画帧、NavMesh、Prefab 绑定和实际运行数值仍需隔离副本验证。
- 配置文件是 Lua 生成结果，迁移前需要确认 `design/config` 的 xls 原表、公式和导出字段。
- 角色模型、武器、技能特效和受击动画依赖旧 Resources 路径，尚未完成资源闭包和 GUID 核对。
- 远端 `XWebRpc` 负责登录、玩家同步、战斗开始和战斗结算，本次只记录边界，没有将其作为本地实现依据。
