# 原表闭包分类（自动生成）

本文件只证明静态分类，不是运行通过。

重算：`python tools/hero-system/completion/study_mechanism_types.py`。

## skillType

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:Active|240|1250101|125/1|
|2:Passive|342|1250102|125/2|

## skillTrigger

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:OnCast|240|1250101|125/1|
|2:OnStageStart|342|1250102|125/2|

## target

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:RandomEnemy|116|1250101|125/1|
|3:Self|358|1250102|125/2|
|7:AllEnemy|12|1400101|140/1|
|9:LowestHPEnemyPer|36|1310101|131/1|
|12:Ejection|4|1530101|153/1|
|13:LowestHpAllyPerNotFullHp|44|1410101|141/1|
|20:TargetOtherSkill|4|1570101|157/1|
|21:Scattered|4|1600101|160/1|
|22:EjectionNotFullHpAlly|4|1610101|161/1|

## effect

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:ImmediateDamageBase|90|125010102|125/1|
|2:ImmediateHealBase|46|141010101|141/1|
|3:ApplyState|440|125010201|125/2|
|12:SelfApplyState|45|125010101|125/1|
|16:SelfAttrHpDamage|4|126010101|126/1|
|19:SelfAttrDamageProbBuff|52|128010101|128/1|
|24:SelfAttrShield|12|144010102|144/1|
|27:SelfAttrDamageToShield|8|155010101|155/1|
|28:RemoveSelfBuffIdStack|24|157010403|157/1|
|29:ShieldDmg|4|163010101|163/1|
|30:DamageByTargetCount|4|152010102|152/1|

## buffEffect

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|2:Freeze|2|10005|157/1|
|4:DmageOverTimeBase|1|10003|137/1|
|7:AttributeChange|333|10006|125/1|
|19:BeAttackedByBuffOwnerAttrChange|3|128010201|128/2|
|20:AttackBuffOwnerAttrChange|9|130010201|130/2|
|22:DmgTargetProbApplyBuff|71|135010201|135/2|
|23:StackToNewBuff|1|139010101|139/1|
|24:SelfApplySpecBuff|96|125010201|125/2|
|25:SelfAttrHealBuff|12|10014|142/1|
|26:AllyCountBuff|3|147010201|147/2|
|30:AttrAuras|6|164010201|164/2|
|31:Rebirth|3|151010201|151/2|
|32:Shield|1|10002|144/1|
|34:ExtraTurn|1|10009|132/2|
|36:None|2|10008|130/1|
|37:TargetOtherBuff|1|154010202|154/2|
|41:GainShield|10|163010201|163/2|
|43:AddBuffToRandomEnemy|3|157010201|157/2|
|44:DamageCurrentTarget|3|150010203|150/2|
|48:DmgSourceBuff|3|168010202|168/2|
|50:StackDmgOnTarget|1|10017|159/1|
|51:DynamicStackBonus|7|125010101|125/1|
|52:RebirthAllyBuff|3|150010201|150/2|

## buffTrigger

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:OnAction|11|10002|144/1|
|2:OnBeDamage|9|125010201|125/2|
|4:OnBeforeDmgTrigger|2|10015|150/1|
|5:OnBeforeNormalDmgTrigger|9|140010201|140/2|
|7:OnNonCritTrigger|3|152010201|152/2|
|8:OnCritTrigger|7|147010101|147/1|
|9:OnKill|7|132010201|132/2|
|10:OnCombo|3|129010201|129/2|
|12:OnSelfHpDown|6|126010201|126/2|
|13:OnTakeDamageTimes|3|168010202|168/2|
|14:OnCritical|3|135010201|135/2|
|15:OnNormalAttack|7|157010601|157/1|
|16:OnCauseDamageTimes|3|134010201|134/2|
|17:OnAfterSkillCast|30|141010201|141/2|
|18:OnWhenDead|3|151010201|151/2|
|20:OnCounter|3|127010201|127/2|
|21:OnAdd|361|10006|125/1|
|22:OnSelfOtherBuffAdd|15|145010201|145/2|
|23:OnCauseNotBuffDamageTimes|13|170010201|170/2|
|24:OnEveryXTurns|3|157010201|157/2|
|28:OnDamageWithBuff|18|158010202|158/2|
|31:OnBeforeNotBuffDamageTimes|53|130010201|130/2|
|32:OnActionEnd|3|173010201|173/2|

## buffCondition

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:None|491|10002|144/1|
|3:TargetHpLowEver|7|171010201|171/2|
|5:TargetHpHighEver|3|131010201|131/2|
|6:Count|32|10015|150/1|
|8:SelfHpLowEver|6|126010201|126/2|
|11:SelfHasShield|3|163010201|163/2|
|12:BuffId|15|145010201|145/2|
|13:State|18|158010202|158/2|

## buffFinish

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|3:OnBattleEnd|506|10002|144/1|
|4:OnTakeDamage|7|164010102|164/1|
|5:OnCauseDamage|32|131010202|131/2|
|7:OnSelfHPUp|6|126010202|126/2|
|8:OnBuffTriggerSuccess|11|10017|159/1|
|9:OnSelfOtherBuffRemove|12|145010202|145/2|
|10:OnCauseCrit|1|10010|134/2|

## buffAdd

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|1:Round|558|10002|144/1|
|3:RoundStack|17|10003|137/1|

## buffState

|原类型|记录数|代表ID|原英雄/最早星级|
|---|---:|---:|---|
|0:null|570|10002|144/1|
|1:Burn|1|10003|137/1|
|2:Poison|1|10016|159/1|
|4:Dizzy|1|10005|157/1|
|5:Sunder|1|10007|128/1|
|6:Frozen|1|10012|139/1|
