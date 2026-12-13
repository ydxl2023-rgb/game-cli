# MW-070 最终机制类型覆盖与未完成项

**未完成。** 本表是总第5轮及用户追加一次Editor重启诊断后的最终状态；旧矩阵的“未实现”陈述记录初始缺口，当前代码已有新增消费者，但必需原生可见验收未完成，不能称英雄基础收口。保留旧矩阵及全部原哈希证据，不回写旧结论。

57人×24星=1368映射；570直接技能、582含委托、729效果、575Buff、105项含普攻/复活原SkillPlay、10项BuffPlay。数据和类型分类不等于运行通过。B05本轮144/144，精确准则及隔离输入范围见独立终稿。

[机器全集及每类型所有原ID](MECHANISM-COVERAGE-FINAL.json)；[原字段/算法/来源记录](MECHANISM-TYPES.md)；[独立终稿](acceptance/REVIEW-TOTAL05.md)。

## 规则类型逐项映射

|原字段/类型|实际消费者|已有独立证据|缺口/边界|原代表/最早星级|
|---|---|---|---|---|
|skillType / 1:Active|PrepareMechanics / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250101；125/1|
|skillType / 2:Passive|PrepareMechanics / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250102；125/2|
|skillTrigger / 1:OnCast|PrepareMechanics / CastMechanicsSkill|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250101；125/1|
|skillTrigger / 2:OnStageStart|PrepareMechanics / CastMechanicsSkill|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250102；125/2|
|target / 1:RandomEnemy|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250101；125/1|
|target / 3:Self|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1250102；125/2|
|target / 7:AllEnemy|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1400101；140/1|
|target / 9:LowestHPEnemyPer|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1310101；131/1|
|target / 12:Ejection|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|Lightning实际可见未验，B10中断。|1530101；153/1|
|target / 13:LowestHpAllyPerNotFullHp|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1410101；141/1|
|target / 20:TargetOtherSkill|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|委托冻结数据有证；157子播放/精灵实际可见未验。|1570101；157/1|
|target / 21:Scattered|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|1600101；160/1|
|target / 22:EjectionNotFullHpAlly|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05数值/语义/速度准则，按精确范围|Lightning实际可见未验，B10中断。|1610101；161/1|
|effect / 1:ImmediateDamageBase|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010102；125/1|
|effect / 2:ImmediateHealBase|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|141010101；141/1|
|effect / 3:ApplyState|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010201；125/2|
|effect / 12:SelfApplyState|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010101；125/1|
|effect / 16:SelfAttrHpDamage|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|126010101；126/1|
|effect / 19:SelfAttrDamageProbBuff|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|128010101；128/1|
|effect / 24:SelfAttrShield|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|144010102；144/1|
|effect / 27:SelfAttrDamageToShield|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|155010101；155/1|
|effect / 28:RemoveSelfBuffIdStack|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|157010403；157/1|
|effect / 29:ShieldDmg|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|163010101；163/1|
|effect / 30:DamageByTargetCount|ApplyMechanicsEffect|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|152010102；152/1|
|buffEffect / 2:Freeze|`HasMechanics`禁止本次行动；播放按原BuffPlay.Type而非Buffstate决定暂停Spine|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10005；157/1|
|buffEffect / 4:DmageOverTimeBase|`TriggerOneMechanics`读source属性/当前目标对应层数，`MechanicsDamage(periodic=true)`|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10003；137/1|
|buffEffect / 7:AttributeChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10006；125/1|
|buffEffect / 19:BeAttackedByBuffOwnerAttrChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|128010201；128/2|
|buffEffect / 20:AttackBuffOwnerAttrChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|130010201；130/2|
|buffEffect / 22:DmgTargetProbApplyBuff|`TriggerOneMechanics`显式other优先；AfterSkill从同action直接Damage/Heal效果取得实际目标|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|135010201；135/2|
|buffEffect / 23:StackToNewBuff|`TriggerOneMechanics`达到EffectStack消耗TargetBuffId并加AddBuffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|139010101；139/1|
|buffEffect / 24:SelfApplySpecBuff|`TriggerOneMechanics`施加自身，数量为存活友军×EffectStack|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010201；125/2|
|buffEffect / 25:SelfAttrHealBuff|`TriggerOneMechanics`→当前Attribute→`MechanicsHeal`|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10014；142/1|
|buffEffect / 26:AllyCountBuff|`TriggerOneMechanics`施加自身，数量为存活友军×EffectStack|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|147010201；147/2|
|buffEffect / 30:AttrAuras|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|164010201；164/2|
|buffEffect / 31:Rebirth|Death触发时`TriggerOneMechanics`限定0HP→比例复活、消耗状态、记录冻结revival|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|151010201；151/2|
|buffEffect / 32:Shield|`AddMechanicsShield/Shield/MechanicsDamage`；source独立盾与吸收顺序|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffEffect / 34:ExtraTurn|`TriggerOneMechanics`增加extraActions并立即移除本状态，`TakeMechanicsTurn`消费额外普攻|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10009；132/2|
|buffEffect / 36:None|`TriggerOneMechanics`保留标记状态，无伪造数值|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10008；130/1|
|buffEffect / 37:TargetOtherBuff|`TriggerOneMechanics`按BuffIDs触发现有实例，exact-instance重入集合|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|154010202；154/2|
|buffEffect / 41:GainShield|`AddMechanicsShield/Shield/MechanicsDamage`；source独立盾与吸收顺序|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|163010201；163/2|
|buffEffect / 43:AddBuffToRandomEnemy|`TriggerOneMechanics`用attempt流选实际活敌，再按Rate加Buff|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|157010201；157/2|
|buffEffect / 44:DamageCurrentTarget|`TriggerOneMechanics`要求other存活；按AttributeID×DmgFactor伤害|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|150010203；150/2|
|buffEffect / 48:DmgSourceBuff|`TriggerOneMechanics`显式other优先；AfterSkill从同action直接Damage/Heal效果取得实际目标|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|168010202；168/2|
|buffEffect / 50:StackDmgOnTarget|`TriggerOneMechanics`读source属性/当前目标对应层数，`MechanicsDamage(periodic=true)`|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10017；159/1|
|buffEffect / 51:DynamicStackBonus|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010101；125/1|
|buffEffect / 52:RebirthAllyBuff|`TriggerOneMechanics`遍历存活Allies（包含owner），每名施加Buff|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|150010201；150/2|
|buffTrigger / 1:OnAction|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffTrigger / 2:OnBeDamage|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010201；125/2|
|buffTrigger / 4:OnBeforeDmgTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10015；150/1|
|buffTrigger / 5:OnBeforeNormalDmgTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|140010201；140/2|
|buffTrigger / 7:OnNonCritTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|152010201；152/2|
|buffTrigger / 8:OnCritTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|147010101；147/1|
|buffTrigger / 9:OnKill|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|132010201；132/2|
|buffTrigger / 10:OnCombo|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|129010201；129/2|
|buffTrigger / 12:OnSelfHpDown|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|126010201；126/2|
|buffTrigger / 13:OnTakeDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|168010202；168/2|
|buffTrigger / 14:OnCritical|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|135010201；135/2|
|buffTrigger / 15:OnNormalAttack|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|157010601；157/1|
|buffTrigger / 16:OnCauseDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|134010201；134/2|
|buffTrigger / 17:OnAfterSkillCast|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|141010201；141/2|
|buffTrigger / 18:OnWhenDead|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|151010201；151/2|
|buffTrigger / 20:OnCounter|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|127010201；127/2|
|buffTrigger / 21:OnAdd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10006；125/1|
|buffTrigger / 22:OnSelfOtherBuffAdd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|145010201；145/2|
|buffTrigger / 23:OnCauseNotBuffDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|170010201；170/2|
|buffTrigger / 24:OnEveryXTurns|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|157010201；157/2|
|buffTrigger / 28:OnDamageWithBuff|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|158010202；158/2|
|buffTrigger / 31:OnBeforeNotBuffDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|130010201；130/2|
|buffTrigger / 32:OnActionEnd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|173010201；173/2|
|buffCondition / 1:None|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffCondition / 3:TargetHpLowEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|171010201；171/2|
|buffCondition / 5:TargetHpHighEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|131010201；131/2|
|buffCondition / 6:Count|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10015；150/1|
|buffCondition / 8:SelfHpLowEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|126010201；126/2|
|buffCondition / 11:SelfHasShield|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|163010201；163/2|
|buffCondition / 12:BuffId|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|145010201；145/2|
|buffCondition / 13:State|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|158010202；158/2|
|buffFinish / 3:OnBattleEnd|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffFinish / 4:OnTakeDamage|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|164010102；164/1|
|buffFinish / 5:OnCauseDamage|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|131010202；131/2|
|buffFinish / 7:OnSelfHPUp|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|126010202；126/2|
|buffFinish / 8:OnBuffTriggerSuccess|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10017；159/1|
|buffFinish / 9:OnSelfOtherBuffRemove|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|145010202；145/2|
|buffFinish / 10:OnCauseCrit|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10010；134/2|
|buffAdd / 1:Round|AddMechanicsBuff; same owner+source+ID, rounds/max stacks; owner turn RoundReduce|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffAdd / 3:RoundStack|AddMechanicsBuff; same owner+source+ID, rounds/max stacks; owner turn RoundReduce|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10003；137/1|
|buffState / 0:null|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10002；144/1|
|buffState / 1:Burn|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10003；137/1|
|buffState / 2:Poison|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10016；159/1|
|buffState / 4:Dizzy|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10005；157/1|
|buffState / 5:Sunder|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10007；128/1|
|buffState / 6:Frozen|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10012；139/1|
|modifierAttribute / 10002|Stat -> MechanicsDamage critical Chance before current hit attributes|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10010；-|
|modifierAttribute / 10003|Stat -> MechanicsDamage block Chance and original BlockDivisor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|127010101；-|
|modifierAttribute / 10004|Stat -> MechanicsDamage critical factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|133010302；-|
|modifierAttribute / 10005|Stat -> Attribute(1) attack scaling|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10011；-|
|modifierAttribute / 10007|Stat -> Attribute(5) armor scaling|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10006；-|
|modifierAttribute / 10009|Stat -> MechanicsDamage incoming critical factor subtraction|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|151010101；-|
|modifierAttribute / 10010|Stat -> MechanicsDamage earned counter Chance|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|127010102；-|
|modifierAttribute / 10014|Stat -> MechanicsBasic combo Chance|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|129010101；-|
|modifierAttribute / 10018|Stat -> MechanicsDamage actual HP-loss lifesteal, not absorbed shield damage|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|126010202；-|
|modifierAttribute / 10019|Stat -> MechanicsHeal outgoing heal factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|141010301；-|
|modifierAttribute / 10020|Stat -> MechanicsHeal received heal factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|153010202；-|
|modifierAttribute / 10021|Stat -> MechanicsDamage outgoing final damage factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|131010202；-|
|modifierAttribute / 10022|Stat -> MechanicsDamage incoming final damage factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|10016；-|
|modifierAttribute / 10023|Stat -> MechanicsDamage nonperiodic basic/combo/counter factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|160010201；-|
|modifierAttribute / 10025|Stat -> MechanicsDamage nonperiodic Skill factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|125010101；-|
|modifierAttribute / 10026|Stat -> MechanicsDamage incoming nonperiodic Skill factor|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|165010202；-|
|modifierAttribute / 10027|Stat -> OrderParticipants new OrderVersion5 next-round effective speed|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|129010302；-|
|modifierAttribute / 10030|Stat -> MechanicsDamage target evasion Chance|B05数值/语义/速度准则，按精确范围|数值通过不代替全部原生可见消费者。|157010501；-|

## 播放消费者

|原字段|实际消费者|当前证据|必需缺口|代表验收|
|---|---|---|---|---|
|Animations[] / Particles[]|BattleLaneView / BattleLaneEffects|B08内部完成；原MP4仅Login|132/155多动画/多cast可见未完成|B08|
|HideModel.Delay/Duration|BattleLaneView renderer ownership|B09内部时段/清理；原片仅Login|152/158隐藏/恢复可见未完成|B09|
|LightningBulletParam / EjectTime / offsets|BattleProjectilePath / BattleLaneView / BattleLaneEffects|冻结目标/数值有证；B10中断|153/161链连接、倍速/清理可见未完成|B10|
|Normal/Curve/Character/Team/FireTimes/HitPoint|Existing frozen projectile consumers|E09/B02业务战斗可见；精确旧证据复用|B11受影响新/旧弹道独立播放未执行|B11|
|TargetOtherSkill -> actual child PlayId / BuffPlay|CastMechanicsSkill -> frozen playback -> lane|原4轮157选择/冻结数据保留；B05数值|157子播放/精灵/重放原生可见未完成|B12|
|Sounds[].Name/Delay/Volume|BattleLaneEffects / native AudioSource|原A_Sfx_Tree_Impact_01哈希导入绑定|调度/推进/清理必需验收未完成，静音MP4不证听感|B11|
|BuffPlay.Type/Delay/Point/Offset / ShowId/ShowStack|BattleLaneEffects.ChangeBuff / BattleHealthIndicator|B05生命周期与精确旧原生证据范围|157精灵关联可见未完成；闭包Normal/Freeze，不另造Sprite类型|B12|

## 业务契约与资源资格

|机制|已证实|剩余边界/缺口|
|---|---|---|
|动态招募|本轮倍率/续招/刷新/到期/pending代表；原UI比例、单行按钮、白块修复已审；R02实际字段只读核账通过|R11仅detached拒绝；实际skip/重启旁证按原范围保留，不冒称R11关闭片|
|真实经验|129合法第14胜，780→840，1→2，实际HP480保留/max490；本人属性、新战斗、结算返回及重启有效|Q05独立组合href/重启handler未执行，不冒称该新增原片|
|说明链接|原13 href身份、实字形/滚动遮挡/尺寸/返回/获得等未变有效代表精确复用|非57人逐词穷举，不将Buff_9当战斗实例|
|新增145|真实合成拥有、本尊20045、部署集结/三路战斗/技能/结算返回/探索有效；34目录267项原生保存读回通过|医院可指认恢复反馈、旅店同visit完整恢复、铁匠实际消费者未验|
|其余7本次代表|原模型及最小配置/资产已接；业务资格仍仅原7+145；无英雄ID专用业务分支或借模型|隔离显示共同前置未解决，内部visible=true不能签原片|

其他74原Hero SkillPlay和42英雄ModelSkill尚未正式接入，并非声称这些类型缺代码；完整57星级技能/效果/Buff类型闭包已计算。当前必需消费者未完成，**不能转MW071配表**。同类型英雄后续设计上走既有配置/资产/目录，须验证后才置资源资格；任何新增随机/结算/升级/效果/目标/触发/交互/播放代码仍归基础机制。

用户追加Editor重启仅用同一冻结B08报告短播，原片仍Login/Loading；不改原4/5轮结论。根因未定，不认定源资源缺失或新产品缺陷。见[独立重启附录](acceptance/UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.md)。
