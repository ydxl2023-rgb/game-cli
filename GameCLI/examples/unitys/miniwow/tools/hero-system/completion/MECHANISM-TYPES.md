# MW-070 全英雄机制类型矩阵

2026-12-13；基线 HEAD `5c5f169683c589ac7d577e80be03ddfeaff31ad4`。这是原代码/原表与目标消费者核查及本轮实现准备更新，**不是独立验收通过记录**。旧 MW-069 三轮及其报告保持原样。补齐第1轮/英雄总第4轮已由主Agent整批结束failed，目前集中修复；失败及受影响范围只在补齐第2轮/总第5轮复验，复用未变证据，具体签字以独立记录为准。不得重编号或借资源工单增加机制轮次。

## 可复现闭包和证据边界

在产品根运行 `python tools/hero-system/completion/study_mechanism_types.py`。脚本只读取原解码表及正式 `propFight.xlsx`，输出 [原类型与代表](TYPE-INVENTORY.md) 和 [机器清单](mechanism-types.json)；未写 Unity、源表、生成代码、旧报告或存档。原表 SHA256 随机器清单记录。

57 人 × 24 星得到 1368 套映射、570 个直接技能、582 个含委托技能、729 个技能效果、575 个递归 Buff。委托只沿 `Target.Type=20` 的 `Ids` 展开；技能效果顺序及重复引用不消除，集合计数仅用于闭包。再加全部英雄原普攻/复活引用，共105项 `SkillPlay`、10项 `BuffPlay`。不是只查初始推荐技能，也不是运行了582个技能。

静态闭包有11种直接效果、23种Buff效果、9种目标、2种技能触发、23种Buff触发、8种Buff条件、7种结束类型、2种叠加类型，以及5种非空状态分类。每种数量、ID全集、代表英雄/最早星级均在自动清单。`Execute=25` 不在此闭包，不能凭外部3条效果把它写成英雄必需机制；外部类型保持既有明确拒绝与范围记录。

[逐消费者原代表](consumer-representatives.json)补充23触发/8条件/7结束/2叠加/18修正属性的原Buff完整字段、全部原ID和实际消费方法，58行只读索引。旧R23中记录过同组Buff ID的case单独列为“状态操作相交”，不将其升级为每个触发/条件/结束谓词或负边界已运行；18种原修正属性含速度，共358条，基础值消费者另计。可用 `prepare_consumer_representatives.py` 复算，无Excel/Unity操作。

已实际读取原 `BaseEffect.DeserializeBaseEffect`、`BattleCharacterEntity.GetSkillPlayCfg/Attack/FireBullets/PlayParticle`、`ChainLightningBullet.Fire/LoadParticle`、`BattleUtility` 的round/action转换及 `GroupBattleController` 的队列消费；目标 `FightRuleSnapshot`、`FightResolver/Mechanics/Hunting`、`FightSkillEffectType`、`BattleLaneView`、`BattleLaneEffects`、`BattleProjectilePath`。原客户端消费服务端有序结果，不能把播放代码称作原服结算算法。

框架学习入口/相关章节、development-rules、产品Skill、计划/资源边界及069交付/机制/战斗/轮次/独立记录已读。漂移检查为 `stale`（559索引文件），未执行 `--write`。本研究只核已列方法，不将全量索引当作逐行审计。目标继续使用现有深复制快照、单一解算器和lane时钟；不另建配置加载、随机流或播放器框架。

## 原字段 → 消费者 → 已有证据 → 缺口 → 代表验收

“已有”只说明可复用范围。旧069证据为 [BATTLE](../BATTLE.md)、[独立REVIEW](../acceptance/REVIEW.md)；旧068为 [81项](../../battle-system/acceptance/whole-81-readback-r03/MW068-81.md)、[冻结契约](../../battle-system/FROZEN-CONTRACTS.md)。旧068 C02/R范围是初始推荐技能与主线怪物闭包，不能自动签本次全部星级/全部播放类型。

|原字段/机制|目标实际消费者|已有证据|本次缺口/状态|代表验收|
|---|---|---|---|---|
|`SkillType.Active/Passive`、`Trigger.OnCast/OnStageStart`、`CD/InitCD/Order/AddAct`|`PrepareMechanics`初始化开场；`TakeMechanicsTurn`选择到期主动并执行额外普攻、自己回合末扣CD|068数值与069多技能、换版真实集结|消费者存在；需随本次顺序变更复核时点及死亡/冻结分支|125二星开场被动+主动；139三→四换版；一次初始CD/连续轮机会|
|`Target.RandomEnemy(1)`、`Self(3)`、`AllEnemy(7)`、`LowestHPEnemyPer(9)`、`LowestHpAllyPerNotFullHp(13)`|`MechanicsTargets`、`RandomTargets`、`LimitTargets`|068目标数值、069七人运行代表|只复用与本次代码/输入不变的证据；新代表运行待验|125随机不重复、140全敌、131最低比例、141只伤友且满血排除|
|`Target.Ejection(12)`、`Scattered(21)`|`MechanicsTargets`保留有序重复；`ApplyMechanicsEffect`死亡时重选同一selector位置；`FreezeSelectors`保存实际身份|068规则源审/数值夹具；不等于原英雄模型播放|Lightning播放未实现；153伤害弹射必须同时有数值与实际连段证据|153至少多段实际目标；160可重复散射及目标死亡后重选；同输入不可挑seed|
|`Target.EjectionNotFullHpAlly(22)`|`CastMechanicsSkill`以target为外层、效果为内层，配对治疗/状态时点|068 impact-time-02规则复核；其文档明确未装Lightning原生资源|Lightning播放未实现；数值不能代替目标间连接表现|161的1/2/3名受伤友方、满血排除、治疗封顶和配对加Buff|
|`Target.TargetOtherSkill(20).Ids`|`CastMechanicsSkill`沿同attempt流抽委托并保存实际skill/play；`FightRuleSnapshot`深复制|068仅委托源审/字段证据；R23无157委托准则，未找到旧实际委托冻结播放证据；582闭包有12个非直接技能|目标不支持递归委托但本闭包仅一层，无实际递归链；冻结前52 Play缺157委托Play，已补070原157代表，运行签字以本轮独立记录为准，不得移071|157父157x01(Play0)→子157x04/05/06→2005705/3/4；选择→冻结→实际lane播放、精灵替换与返回重放不重抽|
|`ImmediateDamageBase(1).Value`|`MechanicsDamageNumerator`→`MechanicsDamage`|068原归一化/护甲公式与旧12报告；069真实127/139|消费者存在；本次顺序影响的新报待验，旧报不重算|125010102|
|`ImmediateHealBase(2).Value`|`ApplyMechanicsEffect`→`MechanicsHeal`|068治疗数值/时点|同一实际目标与治疗增益、死亡拒绝/满血封顶待代表|141010101、161010101|
|`ApplyState(3)`、`SelfApplyState(12)`的Id/Round/Rate/Statck|`AddMechanicsBuff`；源owner/target身份与独立概率累积|068状态源审，069125/127/139实战|同源刷新/不同源、回合中属性变化待受影响复核|125010101/125010201及139充能链|
|`SelfAttrHpDamage(16)`的DmgFactor/UpFactor/UpFactorCount/HpPctLimit|`MechanicsDamageNumerator`按实际失血区间算系数|068原126数值规则|存在消费者，不能只比名称或表值；待边界代表|126010101失血区间上下边界，死亡不出手|
|`SelfAttrDamageProbBuff(19)`的Id/DmgFactor/Rate/BuffId/Round|`MechanicsDamage`后存活目标才加Buff，chanceKey为效果ID|068原概率/伤害机制|存在消费者；新增代表需真实播放和确定性重放|128010101|
|`SelfAttrShield(24)`的Id/Factor/ShieldId/Round|`AddMechanicsShield`保留source-owned盾、同源取较强剩余|068盾数值/原生盾显示；069未扩145战斗|145资源代表可复用此机制；源/目标依赖和到期待验|144010102及145护盾/护甲依赖|
|`SelfAttrDamageToShield(27)`的Value/Factor/Round|`MechanicsDamageNumerator`→实际HP+盾损失→`AddMechanicsShield`|068明确本地转换规则|消费者存在；155新多动画同时为播放缺口|155010101，实际损失转盾、零伤不造盾|
|`RemoveSelfBuffIdStack(28)`的Id/Statck|`ConsumeMechanicsBuff`按施加顺序消费指定ID层|068充能、委托规则|存在消费者；157委托与层数运行待验|157010403，扣层不足/清零/来源顺序|
|`ShieldDmg(29)`的Factor1/Factor2|`MechanicsDamageNumerator`读当前攻击与剩余盾|068数值夹具|消费者存在，不能把盾当HP；待代表运行|163010101，盾破前后系数|
|`DamageByTargetCount(30).FactorValue`|`MechanicsDamageNumerator`按实际selector数选系数|068数值夹具|存在消费者；152新隐藏模型为播放缺口|152010102的1/多目标及Hide|

Buff23种效果的参数不是统一 `Value/10000`；字段类型与实际消费者如下。具体代表ID/英雄星级见自动清单，所有本次运行状态初始均“待验”，不是额外验收轮。

|原Buff效果（数字保留原身份）|实际消费者|已有证据|缺口/代表验收|
|---|---|---|---|
|2 Freeze|`HasMechanics`禁止本次行动；播放按原BuffPlay.Type而非Buffstate决定暂停Spine|068眩晕/冻结区分及原生清理|10005 Dizzy与10012 Frozen，数值禁行动和动画暂停分别断言|
|4 DmageOverTimeBase、50 StackDmgOnTarget|`TriggerOneMechanics`读source属性/当前目标对应层数，`MechanicsDamage(periodic=true)`|068周期/来源死亡及独立层规则|10003、10017；source死亡仍保留已施加周期，不能继承父Skill专属倍率|
|7 AttributeChange、19 BeAttackedByBuffOwnerAttrChange、20 AttackBuffOwnerAttrChange、30 AttrAuras、51 DynamicStackBonus|`Stat`按owner/实际对方/当前层数聚合；`Attribute`和伤害/治疗消费者读取|068源审/数值及069动态坚固/换版|575 Buff闭包内这五类共有358条、18种原修正属性（含速度10027），逐消费者核查；非修正的攻击/当前HP/护甲/最大HP/盾等基础值另核，不把源外属性计成自然第19项|
|22 DmgTargetProbApplyBuff、48 DmgSourceBuff|`TriggerOneMechanics`显式other优先；AfterSkill从同action直接Damage/Heal效果取得实际目标|068 RULE-R09/R10的受疗友方与AfterSkill-before-counter修正|135010201、168010202；治疗目标可受Buff、吸血/嵌套效果不冒充直接目标|
|23 StackToNewBuff|`TriggerOneMechanics`达到EffectStack消耗TargetBuffId并加AddBuffId|068139充能；069技能换版真实报告|139010101，阈值、消费/替换顺序及重复刷新|
|24 SelfApplySpecBuff、26 AllyCountBuff|`TriggerOneMechanics`施加自身，数量为存活友军×EffectStack|068独立规则|125010201/147010201，死亡友军不计|
|25 SelfAttrHealBuff|`TriggerOneMechanics`→当前Attribute→`MechanicsHeal`|068触发治疗、阈值结束|10014按MaxHealth、142等按自身属性；死亡不复活、只按实际HP增量触发|
|31 Rebirth|Death触发时`TriggerOneMechanics`限定0HP→比例复活、消耗状态、记录冻结revival|068原151复活声明夹具和原生时点/清理|151010201，原RebirthPlay2005103、原.3命中/.5尾段、倍速/中断；不能借用模型冒充151拥有|
|32 Shield、41 GainShield|`AddMechanicsShield/Shield/MechanicsDamage`；source独立盾与吸收顺序|068多来源盾、Finish9独立审查|10002、163010201；破盾、第二来源仍在、最后来源移除才结束依赖|
|34 ExtraTurn|`TriggerOneMechanics`增加extraActions并立即移除本状态，`TakeMechanicsTurn`消费额外普攻|068规则|10009，存活及有目标时执行，不生无限递归|
|36 None|`TriggerOneMechanics`保留标记状态，无伪造数值|068标记机制|10008/10013的身份/期限/显示，按原消费者使用|
|37 TargetOtherBuff|`TriggerOneMechanics`按BuffIDs触发现有实例，exact-instance重入集合|068规则|154010202，实际10003触发，不新增状态或把同ID不同来源合并|
|43 AddBuffToRandomEnemy|`TriggerOneMechanics`用attempt流选实际活敌，再按Rate加Buff|068规则|157010201，概率、实际来源/目标、无目标拒绝|
|44 DamageCurrentTarget|`TriggerOneMechanics`要求other存活；按AttributeID×DmgFactor伤害|068 type52-owner原150链复核|150010203，原150→全队检测含owner→生机→额伤链，Finish9最后来源依赖|
|52 RebirthAllyBuff|`TriggerOneMechanics`遍历存活Allies（包含owner），每名施加Buff|068 type52-owner-01明确不是复活算法，原名称仅身份|150010201/202/203实际全队与owner链；不凭英文名另发复活|

|原生命周期字段|实际消费者|已有证据|缺口/代表验收|
|---|---|---|---|
|23种`Trigger.Type`，8种Condition、Value/State|`TriggerMechanics`统计当前实例机会→`MechanicsCondition`；伤害前/后、暴击判定前/后、Action/End、Add/OtherAdd、Kill/Death等调用点|068 trigger-phase-review、686行原字段比对及R23独立27项语义准则（只在各自精确源码/断言范围复用，见[历史证据边界](HISTORICAL-RULE-EVIDENCE.md)）|顺序变更后核一次回合、同一命中/完整施法时点；高星记录的同类型字段也需实际消费输入|
|Finish3/4/5/7/8/9/10；Round/MaxStack/AddType/CanAddStack/RoundReduce|`FinishMechanics`、`RemoveMechanicsBuff`、`TakeMechanicsTurn`、`AddMechanicsBuff`|068HP阈值修正、Finish9最后同cfg实例移除、盾/叠层/到期|139叠层上限、RoundStack刷新、10013递减、125防御消费、145多来源依赖、低HP治愈阈值及终场清理|
|Mutex/MutexGroup/MutexPriority|`AddMechanicsBuff`检查优先级、移除冲突|068通用机制数值测试|本57人闭包575条全部Mutex=false/Group0/Priority0，无原英雄自然互斥正例；要验证通用分支须明确隔离字段夹具，不能称原英雄自然互斥|
|CanDispel|`TriggerOneMechanics` RandomRemoveDebuff/RandomPurifyDebuff分支只删可驱散Debuff|068通用分支代码存在|本闭包没有40/46效果的调用者；CanDispel声明不等于已发生驱散。隔离分支验证需标注，不能伪造自然驱散技能|
|BuffPlay.Type/Delay/Point/Offset、ShowId/ShowSort/ShowStack|`RecordMechanicsBuff`冻结表现；`BattleLaneEffects.ChangeBuff`与血条/详情逐来源消费|068生命周期、真实详情点击/滚动和死亡/清理|本闭包只有Normal/Freeze，10个Play的Delay全0；无新Sprite/正延迟类型。重复资源接入归071，不扩Shader像素矩阵|

## 播放缺口和原方法时间语义

|原字段|原方法/时间语义|目标现状|MW-070代表与完成条件|
|---|---|---|---|
|`Animations[]`|`BattleCharacterEntity.Attack`为每项AppendCallback(SetAnim)，再AppendInterval(Time)，整个子序列完成设battle_idle；与命中、粒子、隐藏并行Join|`FightPlay.Clip/Duration`和`BattleLaneView.BeginAction`仅单段；不能用总时长或第二动作替代|132的2003201 attack(.467)→attack(.667)；155的2005501 skill(.667)→attack(.533)。原数组顺序、累计起点、末尾idle、倍速/取消清理|
|`Particles[]`|每项按自身Delay插入原粒子；根为角色，ParticlePoint非空才定位挂点（本105项全部为空）|FightPlay仅一项SourceCastDelay/XYZ，sourceCastEffects单prefab/播放索引|2003201同一cast在0及.467各一次；其他需不同原粒子的契约可配置，资源重复铺量归071；不新增hero/playID专用分支|
|`HideModel.Delay/Duration`|Attack并行序列在Delay禁renderer，Duration后恢复；自身不改权威HP或目标资格|目标没有Hide字段/恢复消费者|152:2005201在0隐藏至1.8；158:2005801在.8隐藏至1.7。关闭/死亡/重用必须恢复正确renderer所有权，不误关HP/UI或整角色根|
|`LightningBulletParam`的FireTime/EjectTime/StartOffset/EndOffset|`FireBullets`按FireTime数且不超过effect数创建；Team一次传selectors；`ChainLightningBullet.Fire`先等FireTime[index]，每个目标从前一点连下一点，LoadParticle后等EjectTime|`BattleProjectileKind`和QueueProjectiles只Normal/Curve/Scattered；无EjectTime/链连接消费者|153:2005301、161:2006101；实际有序目标链、distance/3×dir横向缩放、atan2((end-start)×dir)旋转、原粒子独立期限、倍速/中断。不能用直飞弹冒充|
|Normal/Curve及Character/Team、HitPoint、FireTimes|原NormalBullet/CurveBullet与Attack/FireBullets；原命中点末项fallback，DamageTimes后改账|已有FightProjectile/QueueFrozenProjectiles与有序效果消费，069已修混合旧线路目标冻结|原105项中46 Normal、2 Curve、2 Lightning；无新Scattered原英雄行，但旧主线怪物Scattered继续有效。仅针对实际受影响资源/消费者复验|
|Sounds[]|Attack按每项Delay调用音频Name/Volume|目标现有资源引用须逐ID实际核，不从原表有Name推断已可播放|本105项只有空或单一A_Sfx_Tree_Impact_01(.5,0)，无新多声序列类型；代表实际音频接入仍须有证据|

本次前置静态快照约90项原Play尚无正式FightPlay行、50人无FightModelSkill行；准确ID见JSON。其缺行不等于源资产缺失；只有类型契约完备后，同类型逐人配置/资产才归071。上述四类播放缺口及速度消费者仍归070，不能写成“剩余资源未铺”。本文件没有查其全部原包/CDN文件，不作原资源缺失结论。

## 速度规则：本次批准取代旧差异

旧068本机归档 `D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow/tools/battle-system/rules/MECHANISMS.md` 明确记录“批准本地顺序保持slot先我后敌，不以Speed_Bonus更改顺序”。本次用户在主会话新批准速度规则，覆盖这条旧差异；不能把新增排序伪称原服算法。

原证据：`AttributeType.Speed=8/Speed_Bonus=10027`；`tbtotalattribute`中Speed的Addition=10027，Desc说明影响战斗出手先后；`tbherolevel.AttributeID=4110`为原基础速度（125一级50、129一级55）。闭包14条速度Buff原来被`Stat`保存但没有行动消费者。全HotUpdate未找到速度排序算法；原`BattleUtility`292–303按服务端`BattleRoundMeta.actions`原顺序入队，`GroupBattleController`128/173逐队列消费，`BattleActionMeta`提供有序idx/目标/效果而非排序实现。

本次已批准本地契约：仅新规则版本的新战斗，在每个完整回合开始，以原基础Speed乘`(10000+当前Speed_Bonus)`的整数分子稳定降序；同速保留旧allies→enemies及各队slot顺序；回合中加速/减速从下一回合生效；每存活者每回合最多一个正常行动，额外普攻/反击/连击仍用既有机制。开场被动先于首回合顺序计算，使实际开场速度加成有消费者。新规则身份与动作结果冻结进新报；旧冻结战报不重排/不重算，不以当前表补缺失历史速度。

实施采用独立 `FightRule.OrderVersion=5` 与报告可空 `orderVersion`，保留数值 `FightRule.Version=2/3/4`，避免单纯改成数值Version5意外切换v3技能/奖励/房间分支。原v2固定首关OrderVersion=0。57人全部60级的原4110数值逐级确认恒定，因此本版 `FightModel.Speed` 用该真实值；原怪物Speed取原BaseAttributeRange下界，原未声明该属性的40001等为0，沿原属性缺项返回0，不擅自补50。当前速度分子下界0，同速稳定排序，不消费随机流。

待实现和整批验收：原基础Speed/Bonus进入实际冻结输入、正/负/同速、开场/回合中变化、死亡/复活、跨波次、狩猎两方顺序以及旧v2/v3/v4报告兼容。不得只增加enum或在页面显示速度后签通过。

## 状态和后续界限

本轮研究没有运行Unity，没有修改用户档，没有消耗新增整批轮次。类型矩阵的功能/动态/规范签字均待主Agent整体候选与不同实现者的独立验收；本研究者不冒充验收签字。

研究者随后按主Agent明确派工实施上述排序与播放通用消费者；其角色是实现者。`FightResolver.OrderParticipants`在回合开始返回独立数组，普通/随机及狩猎均调用；`BattleLaneView`沿既有actionTime消费原动画、cast、隐藏和声音数组；`BattleLaneEffects`沿既有liveEffects粒子所有权及独立弹道时钟支持Lightning。新增cast按原Name查正式序列化资源映射，声音按正式键查AudioClip并通过场景AudioSource.PlayOneShot播放，Close停止声音。原声音依据为 `AudioManager.PlayAudio/PlayAudioAsync`→`AudioItem.PlayAudio`，目标重载成功调用方为 `HomeBuildingWorldView.Upgrade`；倍速缩调度间隔，不更改原音频采样pitch。

新 `FightSnapshotConverter`只用在报告/狩猎嵌入配置属性边界，省略本次新列的默认空值，不改全局Json设置或e2cs，不从新表补旧报；新增经验3个旧缺省字段也显式IgnoreDefault。正式新Config尚待主Agent顺序CLI写入/导出，原生资源与Unity编译/运行亦待验证；静态语法规范通过不能填作这些运行签字。可复现开发检查为 `verify_battle_contracts.py`，明确标注世界适配桩、原始旧样本和实际源码边界。

开发集成补核：新cast数组只在已有原source映射路径接管；没有source映射的旧v2继续scalar `PlayCast`，保留其同方法中的旧generic projectile创建。旧冻结报告数组缺省null也继续scalar。原Particles为空的正式sourceCast映射必须明确null，不能保留旧数组clone末项；非空原名字才复用已验证旧prefab加入string catalog。当前52项计划Play共16个非空cast名字与作者新资源/旧alias映射的静态求差为空，这只证明作者输入名称齐，不证明各prefab实际绑定已通过。

原Attack在加入实际hit+DamageTimes回调后才追加AdditionalTime。新source数组路径的动作末点因此取动画、Hide、cast、sound和**本次实际使用效果**的最大命中伤害时点，再加tail；不能仅用完整配置HitTimes末项（受伤友方不足时会多等未发生的命中）。145普攻2004502与153/161 Lightning属于晚于动画的代表。旧数组缺省和v2 scalar继续历史时序，正式整批运行仍需按原时钟与声明夹具核对。

主Agent确认后，动画数组/Hide/Sound/动作末点同cast统一只在 `useSourceEffects=true` 消费；false完整保留scalar Clip完成回调与 `Duration+AdditionalTime`，避免新生成的v2首关因正式Play新增字段而隐式切换。旧冻结缺字段同样沿旧路。门禁后九文件实际CodeVerify为0 issues（`oathx-code/13`），仅语法/规范开发检查，不代表Unity编译或运行验收。

正式Config导出后，`verify_battle_contracts.py` 用实际resolver/report/converter/Hunting、生成Config及Unity安装Newtonsoft在.NET10隔离编译，18项开发合同通过（显式world适配，不是独立/原生验收）。七项速度、三个旧样本字段/存储值及新播放/经验字段冻结输入哈希见 `client/Library/GameCLI/HeroSystem/completion-dev/battle-contracts/result.json`，运行中输入变化为空。**旧069三个样本raw JSON均非完全相同**：065/227/048分别有5/4/2处 `displayHeight/DisplayHeight` 的.NET10十进制写法变化，IEEE754 Single位完全相同，其他JSON字段严格一致且没有补新增缺省字段；每处原/新值在同目录 `.comparison.json`、完整当前输出在 `.actual.json`。未改生产浮点类型或旧fixtures；原Unity环境序列化及存档恢复仍须独立验收，不能用存储值相同宣称原JSON文本相同。

## 157委托桥的必要代表边界

原 `BattleCharacterEntity.GetSkillPlayCfg(Skill,value)` 用实际skillId查 `TbHeroSkill.PlayId`，缺配置才退普攻。目标 `CastMechanicsSkill` 在Target20分支先用同attempt流选子技能、更新action.skillId/playId并深复制实际playback，再 `FreezeSelectors`；`BattleLaneView`从冻结action.playback消费，不重抽。四级父157x01的PlayId均0、各有三个非递归子技能；三分支如下，数值以原字段为准，不用描述替代字段：

|原子技能后缀|实际Play|先移除另外两系Buff|新增自身Buff/原精灵|实际伤害|
|---|---:|---|---|---|
|157x04|2005705|157x501/601，各1000层上限消费请求|157x401，精灵 `skill/e_skill_fbjx_buff_3`|157x701，一级16000bps|
|157x05|2005703|157x401/601|157x501，精灵 `skill/e_skill_fbjx_buff_1`|同上|
|157x06|2005704|157x401/501|157x601，精灵 `skill/e_skill_fbjx_buff_2`|同上|

三个技能Play均原单 `skill` 动画1秒、cast Delay0/OffsetX=.24、hit .7秒/OffsetZ=1、tail .3秒，无Hide/弹道；普攻2005702为 `attack` .4秒、cast X=.443、hit .15秒。它们没有新的动画/粒子机制类型，但实际委托到正确Play的桥尚无native证据，不能用其他英雄模型或仅B05私有方法夹具替代。现正式BuffPlay157010401/501/601、三原精灵prefab和场景非空绑定已存在，复用这些资源。

主Agent确认157归070必需代表后，`prepare_delegate_config.py`仅生成Library下4 Play+Model157+ModelSkill157计划；Model原 `hero_20057/hero_20057` 的DisplayHeight由原生作者量，不复制145几何。`prepare_delegate_resources.py`只恢复该1原模型+7原cast/hit特效（复用三精灵、旧普攻hit与原声音），实际8 bundle均经现有recover-assets的manifest尺寸/MD5/CRC检查，原native节点/renderer、3骨骼输入、25特效依赖、bundle/source/import SHA256见 `client/Library/GameCLI/HeroSystem/completion/delegate/resources-delta.json`。未写Assets/Unity/Excel或覆盖共享资源报告；主Agent集成及独立验收仍待执行，不因资源恢复成功签运行。

只有本矩阵必需代码消费者和代表运行通过，才可把同类型其余英雄的模型、骨骼、动画、材质、音效、粒子、弹道资源逐项绑定留给071。新随机/排序/结算/升级/目标/触发/交互/播放类型始终回070。未知规则或未验消费者保持未完成，不因已导入582/729/575数据而标done。
