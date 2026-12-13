# MW-070 机制类型与消费者最终覆盖

独立终审通过。规则类型的实际数值/语义执行，与原生播放消费者的代表验证分别列证；不把数据行数或类型通过等同于57人资产齐全。

57人全部24星形成1368映射；570直接技能、582含委托技能、729效果、575Buff、105项含普攻/复活SkillPlay、10项BuffPlay。111项规则类型与7组播放消费者按当前必需范围闭合。

[机器全集及每类型所有原ID](MECHANISM-COVERAGE-TOTAL06.json) · [独立终审](acceptance/REVIEW-TOTAL06.md) · [验收证据索引](acceptance/EVIDENCE-INDEX-TOTAL06.json)

规则层使用B05的144/144实际生产规则数值/语义准则，以及B06速度边界。原生显示、动作、效果、交互和清理按下表代表及精确未变旧证据覆盖；不是逐英雄、逐星级、逐资源播放验收。

|原字段/类型|消费者|已有运行证据|当前机制缺口|原代表/星级|
|---|---|---|---|---|
|skillType / 1:Active|PrepareMechanics / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250101；[125, 1]|
|skillType / 2:Passive|PrepareMechanics / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250102；[125, 2]|
|skillTrigger / 1:OnCast|PrepareMechanics / CastMechanicsSkill|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250101；[125, 1]|
|skillTrigger / 2:OnStageStart|PrepareMechanics / CastMechanicsSkill|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250102；[125, 2]|
|target / 1:RandomEnemy|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250101；[125, 1]|
|target / 3:Self|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1250102；[125, 2]|
|target / 7:AllEnemy|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1400101；[140, 1]|
|target / 9:LowestHPEnemyPer|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1310101；[131, 1]|
|target / 12:Ejection|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1530101；[153, 1]|
|target / 13:LowestHpAllyPerNotFullHp|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1410101；[141, 1]|
|target / 20:TargetOtherSkill|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1570101；[157, 1]|
|target / 21:Scattered|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1600101；[160, 1]|
|target / 22:EjectionNotFullHpAlly|MechanicsTargets / CastMechanicsSkill / FreezeSelectors|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|1610101；[161, 1]|
|effect / 1:ImmediateDamageBase|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010102；[125, 1]|
|effect / 2:ImmediateHealBase|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|141010101；[141, 1]|
|effect / 3:ApplyState|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010201；[125, 2]|
|effect / 12:SelfApplyState|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010101；[125, 1]|
|effect / 16:SelfAttrHpDamage|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|126010101；[126, 1]|
|effect / 19:SelfAttrDamageProbBuff|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|128010101；[128, 1]|
|effect / 24:SelfAttrShield|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|144010102；[144, 1]|
|effect / 27:SelfAttrDamageToShield|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|155010101；[155, 1]|
|effect / 28:RemoveSelfBuffIdStack|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|157010403；[157, 1]|
|effect / 29:ShieldDmg|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|163010101；[163, 1]|
|effect / 30:DamageByTargetCount|ApplyMechanicsEffect|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|152010102；[152, 1]|
|buffEffect / 2:Freeze|`HasMechanics`禁止本次行动；播放按原BuffPlay.Type而非Buffstate决定暂停Spine|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10005；[157, 1]|
|buffEffect / 4:DmageOverTimeBase|`TriggerOneMechanics`读source属性/当前目标对应层数，`MechanicsDamage(periodic=true)`|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10003；[137, 1]|
|buffEffect / 7:AttributeChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10006；[125, 1]|
|buffEffect / 19:BeAttackedByBuffOwnerAttrChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|128010201；[128, 2]|
|buffEffect / 20:AttackBuffOwnerAttrChange|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|130010201；[130, 2]|
|buffEffect / 22:DmgTargetProbApplyBuff|`TriggerOneMechanics`显式other优先；AfterSkill从同action直接Damage/Heal效果取得实际目标|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|135010201；[135, 2]|
|buffEffect / 23:StackToNewBuff|`TriggerOneMechanics`达到EffectStack消耗TargetBuffId并加AddBuffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|139010101；[139, 1]|
|buffEffect / 24:SelfApplySpecBuff|`TriggerOneMechanics`施加自身，数量为存活友军×EffectStack|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010201；[125, 2]|
|buffEffect / 25:SelfAttrHealBuff|`TriggerOneMechanics`→当前Attribute→`MechanicsHeal`|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10014；[142, 1]|
|buffEffect / 26:AllyCountBuff|`TriggerOneMechanics`施加自身，数量为存活友军×EffectStack|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|147010201；[147, 2]|
|buffEffect / 30:AttrAuras|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|164010201；[164, 2]|
|buffEffect / 31:Rebirth|Death触发时`TriggerOneMechanics`限定0HP→比例复活、消耗状态、记录冻结revival|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|151010201；[151, 2]|
|buffEffect / 32:Shield|`AddMechanicsShield/Shield/MechanicsDamage`；source独立盾与吸收顺序|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffEffect / 34:ExtraTurn|`TriggerOneMechanics`增加extraActions并立即移除本状态，`TakeMechanicsTurn`消费额外普攻|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10009；[132, 2]|
|buffEffect / 36:None|`TriggerOneMechanics`保留标记状态，无伪造数值|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10008；[130, 1]|
|buffEffect / 37:TargetOtherBuff|`TriggerOneMechanics`按BuffIDs触发现有实例，exact-instance重入集合|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|154010202；[154, 2]|
|buffEffect / 41:GainShield|`AddMechanicsShield/Shield/MechanicsDamage`；source独立盾与吸收顺序|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|163010201；[163, 2]|
|buffEffect / 43:AddBuffToRandomEnemy|`TriggerOneMechanics`用attempt流选实际活敌，再按Rate加Buff|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|157010201；[157, 2]|
|buffEffect / 44:DamageCurrentTarget|`TriggerOneMechanics`要求other存活；按AttributeID×DmgFactor伤害|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|150010203；[150, 2]|
|buffEffect / 48:DmgSourceBuff|`TriggerOneMechanics`显式other优先；AfterSkill从同action直接Damage/Heal效果取得实际目标|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|168010202；[168, 2]|
|buffEffect / 50:StackDmgOnTarget|`TriggerOneMechanics`读source属性/当前目标对应层数，`MechanicsDamage(periodic=true)`|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10017；[159, 1]|
|buffEffect / 51:DynamicStackBonus|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010101；[125, 1]|
|buffEffect / 52:RebirthAllyBuff|`TriggerOneMechanics`遍历存活Allies（包含owner），每名施加Buff|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|150010201；[150, 2]|
|buffTrigger / 1:OnAction|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffTrigger / 2:OnBeDamage|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010201；[125, 2]|
|buffTrigger / 4:OnBeforeDmgTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10015；[150, 1]|
|buffTrigger / 5:OnBeforeNormalDmgTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|140010201；[140, 2]|
|buffTrigger / 7:OnNonCritTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|152010201；[152, 2]|
|buffTrigger / 8:OnCritTrigger|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|147010101；[147, 1]|
|buffTrigger / 9:OnKill|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|132010201；[132, 2]|
|buffTrigger / 10:OnCombo|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|129010201；[129, 2]|
|buffTrigger / 12:OnSelfHpDown|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|126010201；[126, 2]|
|buffTrigger / 13:OnTakeDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|168010202；[168, 2]|
|buffTrigger / 14:OnCritical|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|135010201；[135, 2]|
|buffTrigger / 15:OnNormalAttack|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|157010601；[157, 1]|
|buffTrigger / 16:OnCauseDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|134010201；[134, 2]|
|buffTrigger / 17:OnAfterSkillCast|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|141010201；[141, 2]|
|buffTrigger / 18:OnWhenDead|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|151010201；[151, 2]|
|buffTrigger / 20:OnCounter|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|127010201；[127, 2]|
|buffTrigger / 21:OnAdd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10006；[125, 1]|
|buffTrigger / 22:OnSelfOtherBuffAdd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|145010201；[145, 2]|
|buffTrigger / 23:OnCauseNotBuffDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|170010201；[170, 2]|
|buffTrigger / 24:OnEveryXTurns|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|157010201；[157, 2]|
|buffTrigger / 28:OnDamageWithBuff|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|158010202；[158, 2]|
|buffTrigger / 31:OnBeforeNotBuffDamageTimes|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|130010201；[130, 2]|
|buffTrigger / 32:OnActionEnd|TriggerMechanics and its actual event producer -> MechanicsCondition -> TriggerOneMechanics|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|173010201；[173, 2]|
|buffCondition / 1:None|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffCondition / 3:TargetHpLowEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|171010201；[171, 2]|
|buffCondition / 5:TargetHpHighEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|131010201；[131, 2]|
|buffCondition / 6:Count|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10015；[150, 1]|
|buffCondition / 8:SelfHpLowEver|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|126010201；[126, 2]|
|buffCondition / 11:SelfHasShield|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|163010201；[163, 2]|
|buffCondition / 12:BuffId|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|145010201；[145, 2]|
|buffCondition / 13:State|MechanicsCondition using actual state owner/other/opportunities/turns/buffId|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|158010202；[158, 2]|
|buffFinish / 3:OnBattleEnd|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffFinish / 4:OnTakeDamage|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|164010102；[164, 1]|
|buffFinish / 5:OnCauseDamage|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|131010202；[131, 2]|
|buffFinish / 7:OnSelfHPUp|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|126010202；[126, 2]|
|buffFinish / 8:OnBuffTriggerSuccess|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10017；[159, 1]|
|buffFinish / 9:OnSelfOtherBuffRemove|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|145010202；[145, 2]|
|buffFinish / 10:OnCauseCrit|FinishMechanics or RemoveMechanicsBuff dependency or TriggerOneMechanics success; BattleEnd by encounter lifecycle|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10010；[134, 2]|
|buffAdd / 1:Round|AddMechanicsBuff; same owner+source+ID, rounds/max stacks; owner turn RoundReduce|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffAdd / 3:RoundStack|AddMechanicsBuff; same owner+source+ID, rounds/max stacks; owner turn RoundReduce|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10003；[137, 1]|
|buffState / 0:null|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10002；[144, 1]|
|buffState / 1:Burn|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10003；[137, 1]|
|buffState / 2:Poison|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10016；[159, 1]|
|buffState / 4:Dizzy|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10005；[157, 1]|
|buffState / 5:Sunder|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10007；[128, 1]|
|buffState / 6:Frozen|HasMechanics / Stat / MechanicsDamage / MechanicsHeal / TakeMechanicsTurn|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10012；[139, 1]|
|modifierAttribute / 10002|Stat -> MechanicsDamage critical Chance before current hit attributes|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10010；None|
|modifierAttribute / 10003|Stat -> MechanicsDamage block Chance and original BlockDivisor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|127010101；None|
|modifierAttribute / 10004|Stat -> MechanicsDamage critical factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|133010302；None|
|modifierAttribute / 10005|Stat -> Attribute(1) attack scaling|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10011；None|
|modifierAttribute / 10007|Stat -> Attribute(5) armor scaling|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10006；None|
|modifierAttribute / 10009|Stat -> MechanicsDamage incoming critical factor subtraction|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|151010101；None|
|modifierAttribute / 10010|Stat -> MechanicsDamage earned counter Chance|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|127010102；None|
|modifierAttribute / 10014|Stat -> MechanicsBasic combo Chance|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|129010101；None|
|modifierAttribute / 10018|Stat -> MechanicsDamage actual HP-loss lifesteal, not absorbed shield damage|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|126010202；None|
|modifierAttribute / 10019|Stat -> MechanicsHeal outgoing heal factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|141010301；None|
|modifierAttribute / 10020|Stat -> MechanicsHeal received heal factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|153010202；None|
|modifierAttribute / 10021|Stat -> MechanicsDamage outgoing final damage factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|131010202；None|
|modifierAttribute / 10022|Stat -> MechanicsDamage incoming final damage factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|10016；None|
|modifierAttribute / 10023|Stat -> MechanicsDamage nonperiodic basic/combo/counter factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|160010201；None|
|modifierAttribute / 10025|Stat -> MechanicsDamage nonperiodic Skill factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|125010101；None|
|modifierAttribute / 10026|Stat -> MechanicsDamage incoming nonperiodic Skill factor|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|165010202；None|
|modifierAttribute / 10027|Stat -> OrderParticipants new OrderVersion5 next-round effective speed|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|129010302；None|
|modifierAttribute / 10030|Stat -> MechanicsDamage target evasion Chance|B05规则类型代表通过；速度另见B06；关联原生消费者见下表|无必需机制缺口|157010501；None|

## 原生播放消费者

|原字段|消费者|代表及实际证据|剩余机制缺口|
|---|---|---|---|
|Animations[] / Particles[]|BattleLaneView / BattleLaneEffects|B08: 132/155 original animation order, cumulative time and 0/.467 double cast; 1x/2x, idle and actual cleanup.|无|
|HideModel.Delay/Duration|BattleLaneView renderer ownership|B09: 152/158 exact alive hide windows, actual hidden-close/same-renderer restore, same-owner later reuse, original lowHP152 hide/restore/real-monster death and cleanup.|无|
|LightningBulletParam / EjectTime / offsets|BattleProjectilePath / BattleLaneView / BattleLaneEffects|B10: 153 ordered four-segment roots, 161 original root geometry and actual pending-segment inflight close; original full 1x/2x retained.|无|
|Normal/Curve/Character/Team/FireTimes/HitPoint|Existing frozen projectile consumers|B11: Current Normal plus unchanged frozen Curve2/Scattered6 queues and geometry; original bindings/nextSound/delay/volume, actual PCM RMS/DSP, natural expiry and same-source Stop.|无|
|TargetOtherSkill -> actual child PlayId / BuffPlay|CastMechanicsSkill -> frozen playback -> lane|B12: Original157 child skill/play/selector full frozen-action equality at both speeds, original elementals, active2x cleanup, original result Return pointer and same-frozen terminal reopen.|无|
|Sounds[].Name/Delay/Volume|BattleLaneEffects / native AudioSource|B11: Current Normal plus unchanged frozen Curve2/Scattered6 queues and geometry; original bindings/nextSound/delay/volume, actual PCM RMS/DSP, natural expiry and same-source Stop.|无|
|BuffPlay.Type/Delay/Point/Offset / ShowId/ShowStack|BattleLaneEffects.ChangeBuff / BattleHealthIndicator|B12: Original157 child skill/play/selector full frozen-action equality at both speeds, original elementals, active2x cleanup, original result Return pointer and same-frozen terminal reopen.|无|

## 资格、规则差异与后续接入

145以自己的原20045资源，完成真实合成拥有、部署/集结/技能/结算返回、探索及医院/旅店/铁匠适用消费者。其他7名新增模型仅为明确隔离的机制代表；所有权、业务资格、资源就绪独立判断。

合法129链有14次真实胜利/840经验/2级、属性及新战斗、说明词段和完整重启证据。低HP152、材料/体力/高星输入单独标注；死亡报只解算一次，原曲线/散射控制点直接复用，未挑seed或伪称自然来源。

音频依据实际原clip绑定、调度、原生PCM输出、DSP时钟、到期与Stop签字；静音窗口MP4不被声称证明听感。

原招募服务端算法不可取得，经济/随机规则按用户批准本地契约；零Exp狩猎取HeroExpAddValue1=60，60023 Lv1映射村庄门槛，新OrderVersion5回合起点速度排序，均记录为本地差异，旧冻结报告不重算。

[基础契约](CONTRACTS.md) · [招募与原作依据](RECRUIT.md) · [经验及门槛](EXPERIENCE.md) · [独立轮次台账](rounds.json)

原总5矩阵及原069三轮、第4/5轮失败原文和哈希全部保留。本次用户追加授权、各工具失败/安全停止及唯一技术验证、最终收尾分别列账，不重置次数。

42名其余英雄ModelSkill与74项其余原Hero SkillPlay尚未正式逐项接入；这表示内容绑定范围，不表示原资源缺失。MW-071未启动。已实现类型的新英雄以后通过配置、自己的资产和各原生目录装配并验证即可接入；任何新随机、结算、升级、效果、目标、触发、播放或交互机制仍需代码及独立验收，不能移交配表。
