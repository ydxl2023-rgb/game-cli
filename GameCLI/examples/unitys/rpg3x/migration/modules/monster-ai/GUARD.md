# 战士救援与仇恨

Home 和 Level 共用 PartyVirtualWorld。修改 Excel 后按项目原有导表流程更新客户端，重新进入世界生效。模拟线程读取启动时复制的配置。

## 调整救援顺序

在 propAI.xlsx 中找到角色引用的 AI 行。村长目前使用 10001。GuardPolicy 的 skills 数组按先后顺序保存技能 ID，默认是 11021 单体嘲讽、11008 冲锋、11022 挑战怒吼。只调换数组顺序即可调整优先级，移除其中一项即可禁止该技能参与救援。使用空数组关闭主动救援，保留仇恨加成与普通自动战斗。

propSkill.xlsx 的 RescueCast 是第二道开关。只有已学、已启用且允许救援的技能才会进入这条队列。AutoCast 独立控制普通轮转。群嘲保留手动按钮并共用冷却。盾墙仅手动。OpenerOnly 为 1 时限制为开战技，冲锋当前为 0。射程和冷却沿用 propSkillAttr.xlsx 各等级的 MinCastDistance、MaxCastDistance、cd。冲锋需要有效路径，接触目标才结算。

## 选择目标

只处理已在攻击存活队友的可交战普通怪。玩家摇杆、任务移动、主动施法优先。怪物换到队友时唤醒救援检查，其余时间以 intervalMs 的逻辑时间间隔检查，范围为 radius。先为最紧急的目标依次尝试各技能，全部不可用才检查下一个目标。一次决策最多成功一次。

| 配置 | 作用 |
| --- | --- |
| propAI.ProtectPriority | 受保护者基础分。牧师 100、法师 90、猎人 70、盗贼 60 |
| criticalHp / criticalBonus | 低于 30% 加 100 分 |
| woundedHp / woundedBonus | 低于 50% 加 50 分，和重伤互斥 |
| extraAttacker | 每多一只攻击同一队友的怪加 20 分 |
| propAI.EliteThreat / eliteBonus | 标记为精英的攻击者加 30 分 |
| castingBonus | 攻击者正在执行技能加 20 分 |

同分优先距离近的怪，再按角色 ID 升序。首领排除在主动救援之外。

## 稳定仇恨

- propConst.xlsx 的 CONST_THREAT_SWITCH 控制近战 meleePercent 和远程 rangedPercent。按挑战者的 propAI.RangedThreat 选择阈值。当前目标存活且在感知内时，其他人必须严格超过当前仇恨的 110% 或 130% 才会抢走目标。强制嘲讽优先。
- propSkillAttr.GuardThreat 是伤害转仇恨百分比。LeadAttack 是追平最高有效仇恨后额外增加的攻击力倍数。单嘲、冲锋和群嘲分别为 6、5 和 3。群嘲持续时间由 shoutSeconds 控制。
- 横扫、顺劈和雷霆优先选正在打队友的怪，其次是其他人仇恨达到战士仇恨 warningPercent 的怪，然后才按距离选。sweepRadius、sweepTargets 控制横扫半径和额外目标数。sweepThreat、revengeThreat、slamThreat、clapThreat 分别是横扫、复仇、盾牌猛击、雷霆的仇恨百分比，复仇另有原天赋等级加成。
- 更新数值时一起核对 propTalentAttr.xlsx 对应等级的中文说明。

## 回归检查

用隔离存档验证同时保护牧师和盗贼，单嘲冷却时在合法距离冲锋，过近时群嘲，全技能不可用时保留普通攻击。检查群嘲后手动按钮冷却、冲锋命中后眩晕及目标切换。固定战士仇恨为 100，近战 110 和远程 130 保持原目标，分别提升至 111 和 131 后应转火。
