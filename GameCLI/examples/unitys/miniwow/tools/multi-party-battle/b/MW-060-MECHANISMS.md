# MW-060 / 多人播放：原作方法、机制与明确本地差异

2026-12-04，B开发候选。原客户端 HotUpdate.dll SHA256 `744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415`；资源manifest `DefaultPackage_106.202611191278.bytes` SHA256 `eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`。本文件是实施对照，**不代表R签收或Unity/UI通过**。共享development源码漂移保留既有stale/559，不刷新基线掩盖差异。

## 实际方法与提交边界

| 原作文件/实际方法 | 实际输入、校验、状态与提交时点 | 本产品既有机制与本批沿用 | 必要差异、失败/取消/清理 |
|---|---|---|---|
| `Zombie/BuildingGameMode.OnGatherHeroes` 内 `GatherMove`；`BuildingHeroStateGotoGather.OnEnter/OnBreak`；`BuildingHeroStateGather.OnEnter` | `BattleGroupMeta.heros`按组/成员顺序查询真实BuildingHero；每个目标为gatherPoint＋单位圆(index/count×360°)×1.5；等待所有实际成员到达；Break停止移动 | BattlePassageView从冻结FightLane.GetMembers展平，身份/路线/真实Skeleton/血条一人一份，保留三路卡片与原NavMeshQueryFilter/CalculatePath | 不导入反编译AI。已有本地借用Home导航与Detached聚集点保留；任何模型或路径缺失明确抛错，由FightRuntime原关闭事件卸载；取消只放弃未结算attempt，不发奖励；OnDestroy释放所有集结对象，未用超时伪造到达 |
| `Zombie/UIGatherTeam.Init/Refresh/OnClickTradeList`、`UIGatherHead.Init/RefreshHead/OnClick`、`UIHeroHead.SetHero` | 原5个头位；逐位HeroId取英雄，空位Init(-1)；各职业计数/战力求和；Tank=0/Captain,Ranger,Mage=1/Healer=2；点击真实头位身份；quality控制器按CfgHero.HeroQuality | 原GatherTeam/OverviewTeamCom五头像位置与框/等级盾复制，完整冻结roster投影；操作传ownedHeroId，统计所有实际成员，职业过滤只改展示 | 原Rare=1用common_bg_4_0，Epic=2用common_bg_4_1；127/139/143不得借125头像或普通品质框。共享部署与即时提交归A/M；本文件不建立第二份拥有集合 |
| `Dungeon/GroupBattleController`、`GroupBattleGameMode`、`Battle/CharacterTeam.Enter/SortCharacter` | 队伍成员各有战斗idx，按原column进行队列布局；战报对象按idx关联模型、技能、目标和HP | 原BattleLaneView三房间与列布局、UI独立时钟保留；新增alliedActors/Health/Bars/Positions按instanceId，实际每个角色渲染/进退场/死亡都按其自身记录 | 旧.hero只供显式旧报告fallback，新format5只有members；ownedHeroId、modelId、instanceId、slot各自作用明确。每波清敌保留所有我方当前HP；第一人死亡不会删第二人。清理沿用Close停callback/tween、释放各血条、Runtime卸载scene |
| `Battle/BattleCharacterEntity` 技能效果消费、`FireBullets`、`GetHitPoint`、`PlayParticle`；`NormalBullet.OnAwake/Fire/OnDestroy` | 冻结play的Animations/HitTimes/DamageTimes控制表现；按每个目标发bullet；StartOffset.x×施法者dir、EndOffset.x×目标dir；使用实际hit_1(Down)/hit_2(Center)；FireTime与MoveTime/Ease2；每个有序effect到时应用targets；循环once粒子5秒释放；bullet销毁释放粒子 | FightAction.playback在解算时独立拷贝；sourceEffectKeys精确映射18个实际play；source粒子走既有MiniwowOpeningEffectsSetup.CreateEffect；hitIndex允许吸血heal共享其伤害原始impact；速度只改动画/tween/粒子时钟 | 新play不能复用通用Bullet/HitSpark。旧101001已验收play映射保留。实际粒子/依赖缺失阻止native安装。当前客户端不调用原服，报告先算完再播；每次结算仍等所有房间播放完成，动画不能生成二次奖励 |
| `Dungeon/UIGroupBattleCom`、`Zombie/DungeonProxy` 战报/领奖消费，`Zombie/HeroData.SetData/UpdateEquipment/GetAttribute` | 原服务端回包提供权威属性、结果和掉落；客户端不能证明服务端伤害/概率/RNG或DropID1002的内容 | Oathx既有FightRuntime完成notice身份验证→HomeVillage单次复制/Commit(stage progress+attempt receipt+granted rewards+report)→通知；M单写共享事务 | 不发明服务器公式，见下文已批准v3。不新增持久战斗伤害、EXP或英雄金币掉落；最后HP保留每成员报告。失败、旧attempt/跨关迟到结果不奖励，重复结算不再写；A/B/A与退出重开由R实际运行 |
| `OverviewTeamCom/OverviewHeroHead/GroupBattleOverviewPage.Rewards`；原CommonItem消费 | 每组5头位及等级；Rewards采用原CommonItem模板，scale0.6、columnGap24、左margin10；展示真正收到物品 | 结算使用`grantedRewards`实际清单，两张原CommonItem卡；旧报告字段缺失时仅按旧firstClearReward+rewardCount兼容；统计由实际caster与effect.targets计算 | `firstClearRewards`和`regularRewards`是冻结输入，不当成已发放结果。repeat/failed清单空。M必须返回/保存独立granted副本。框/图标/数量沿用原资源和几何，无自创文本奖励列表 |

上表实际源码路径均相对 `research/code-study/managed/decompiled/HotUpdate/`，hash见`MW-060-source-sha256.json`；表与对象证据见`original-config-selection.json`、`native-model-layout.json`、`battle-input/imports.json`、`extra-effects-source/imports.json及extra-effects-02-source/imports.json`。资源消费者实际方法阅读在实现前完成，原方法不是仅通过资源清单推断。

## 用户已批准的独立本地v3

101002：原表normal组10002、elite组20002、Boss50002；原客户端范围3～4及服务端抽取不等于本地确定编队。产品明确选择三路相同的固定最小阵列：30008/30009/30010，30008/30013/30014，50002。2路赢即胜，单波最多100轮，届时仍有敌方则本路失败。此处是已批准本地确定规则，**不宣称原服务器生成方式**。

原属性→本地单位：maxHP=ceil(totalHealth×100/576)，currentHP=max(1,floor(maxHP×healthPercent/100))；资格先要求0＜healthPercent≤100；attack=max(1,floor(totalAttack×20/60))；armor=max(0,floor(totalArmor×100/576))。装备属性从062的唯一归属快照得来，保留装备instance IDs。伤害=max(1,floor(attack×coefficientBps×100/(10000×(100＋targetArmor)×divisor)))，并clamp当前HP；仅敌方沿用本产品v2已有wave divisor3，友方1。所有参数进源表请求而不塞运行时配置后备常数。

例：125裸装原Attack60/Health576/Armor48→HP100/Attack20/Armor8。装备110003 Attack91/Health322→HP156/Attack50/Armor8；对Armor8目标普通伤害46。例：139原Health600/Attack100→HP105/Attack33（其原职业与模型单独绑定）；100%与5%参数分别产生真实胜/败。

行动顺序每轮按活成员slot先我后敌；每次击杀即移除后续选敌资格。单体取第一活目标，139技能90%取首3活敌；143治疗75%取活着且未满血者，按当前HP比例/slot选2。125技能100%、133160%；不伪造125 unavailable fortitude、139初始5层奥能等状态。

129原25%连击以每4次符合条件普攻触发的确定累加器代替原服务器随机；技能自增益后追加一发普攻。127原33%格挡/22%反击以独立确定累加器代替，防御仅本次自己回合至下次自己回合前有效，格挡伤害减半为明确本地选择；反击不递归触发反击/连击。无帧随机数参与解算。

Boss8000001按原effect列表`[800000101,800000101,800000102,800000103]`顺序：三次6300bps群体打击，然后自身10000bps吸血状态。状态覆盖施放自己回合及下一自己回合；新状态不能补吸先前3击；此后每次实际伤害后追加clamp heal。伤害与回血共享原HitTimes末点，不把回血索引错误当新打击；死亡对象不继续出手。

奖励：原已知首通81001×3＋70008×100，逐项入账/展示。原客户端Drop.ResolveRef为空，未找到DropID1002内容表；用户批准local policy0不生成未知常规/重复掉落，保留单独regularRewards与配置，不声称原服重复零掉落。

101001单人每路保留已签收v2原算法：离线与git基线在100%和45%逐JSON比较动作/HP/结算一致（仅新增ownedHeroId/slot标识除外）。101001若实际部署4人，显式进入v2多人扩展，保留旧波HP、lane伤害、divisor和play；按真实成员行动而不Take3。**多人v2扩展不是旧3人算法结果一致的承诺**，R仍须兼容实跑。

## 冻结数据、原生资源与安装交接

`FightRuleSnapshot`在创建attempt时拷贝配置、play和BlacksmithAttributes。换位只重排已捕获FightParticipant的绝对health/maxHealth/attack/armor/equipmentIds，既不反推healthPercent也不重新查当前装备。原有attemptId由A的部署实体保留，B resolver回传新report时调用者沿原契约保留身份。

`read_native_layout.py`从原bundle **raw AssetBundle.m_Container** 选择指定path且type=GameObject，并按CAB/PathID走真实Transform与Renderer。UnityPy convenience container与同名prefab.json可能被Mesh覆写，不能使用。新增127/139/143/30009/30014五模型实际根与子网格均保存原position/scale/rotation/order、Text/hit_1/hit_2；30008/30010/30013/50002有tbmonster完全相同Model path的显式alias证据，复用已核对原对象。新NativeGeometry以原Spine源码实际读取bounds×源scale/meshScale生成DisplayHeight，不凭视觉捏高度。

`prepare_battle_inputs.py`只生成离线PNG/输入清单，不写Assets。24项模型/头像/奖励import保存原CAB/PathID或FGUI package/item、SHA→Unity目标；头像与MVP恢复原atlas padding/mask、Epic框。M先按imports校验后复制，保留同字节旧资产/GUID；将extra-effects-imports与extra-effects-02-imports共62依赖从隔离staging复制到其destination。随后仅M通过已有request协议调用`MiniwowBattlePartyPresentationSetup.Install(true/false)`；该安装器用PrefabUtility/SerializedObject/AssetDatabase、既有ImportModel/CreateEffect，追加而不截断原数组，保存map_0/UIBattlePassage/UIFight。不可再运行会重置旧3英雄/8模型数组的旧全量BindHud/Presentation/Number安装器。仅需修改的Metadata/适配按M既有工具执行，不手写YAML。

新增CommonItem数组使用原Rewards的源间距；原作quality控制器读法与新框资源明确对应。最终GUID和实际prefab数组核验由M/R在正式导入后保存，离线imports本身不是“已绑定”证明。

## 当前自检及未替代的实跑

`resolver-check/Program.cs`编译的就是B实际FightReport/FightRuleSnapshot/FightResolver，不是Python仿写；21项含两组真实四人胜利、真实5%失败、实际装备归一化、冻结输入不受后变污染、换位身份、143实际治疗、Boss前三击后buff、零HP拒绝、逐target delta/HP clamp/死者约束；原始run.log/results/report JSON保留。

`compile_offline.py`从主工程只读取实际Unity/Oathx/Spine/WidgetGenerator程序集，以B责任文件与源表新增字段的**诊断副本**编译284源文件，0错误；不写产品生成C#或驱动Unity。已有两个warning单独保留。这些均是开发自检，不是独立验收。

必须由M/R继续：源表正式合并/export、Unity实际编译、Native installation/Metadata、真实射线点击与1920/2400和中间尺寸几何、两倍速同结果、真实招募→部署4人→101002→两奖励→回城→重启；旧档、旧关、迟到结果、退出/取消/清理、首章/MW026兼容及33项/U1～U6原始证据。062需claimed60329才自然开，不能为了装备前置静默解锁；本批不实现058或027/028/029父章整合。

开发冻结版本链：v2基础→target-ratio-v3（143精确HP分数排序）→runtime-grants-v4（内部快照独立复制已发奖）→v5仅新文件按主类型名改为FightResolver.cs。当前同版本由candidate-060-v5-files.json核SHA，不可同时把旧FightResolution.cs与新FightResolver.cs加入产品；尚未导入的新文件无meta迁移。原21项C#验证包含合法44%输入下99/226应先于46/105，不先量化为4380bps造成错误平局。

v6统一冻结替代先前拼接链：MW-060-tracked-v6.patch包含既有7文件全部变更（含runtime独立grant复制和原GatherHead.join每slot .125延迟的头像/盾牌/等级同钟）；按candidate-060-v6-files.json复制两个新文件FightResolver.cs和MiniwowBattlePartyPresentationSetup.cs，前者已含精确治疗比例排序。不要另套旧v2/v3/v4后再套v6。源码只按冻结play.NameTextID取文字，M integrated源表因旧NumID冲突重分16062004/005/006不需改C#。新增battle-root-pivot-evidence确认CommonItem/OverviewTeam/OverviewHeroHead/HeroHead无根pivot；GatherHead/GatherTeam为(.5,.5,false)，最终scale1，native既有居中pivot与slot相对差保持原变换；源reward间距原154+24，经.6和1.5=160.2，无新增root补偿。
