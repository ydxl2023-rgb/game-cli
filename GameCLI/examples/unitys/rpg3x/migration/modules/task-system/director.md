# 小镇任务调度

## 英雄发起建设与首领掉落

优先使用现有 CollectMail、Expedition、RepairFacility。发信人填 senderRecruitId，配合 HasCompleted(senderRecruitId) 和 !IsHeroFallen(senderRecruitId)。不填营业设施和 requiresNpc。复用英雄送信逻辑，途中遇到村长当面交付。伊芙 64012 由规则 52 派发。加伦 64030 由规则 61 派发，核对工具远征 64019、首领远征 64023、Stock(78210) 和设施状态。发信仍受空闲规则限制，已生成的修复记录仍受 openAfter 限制。

任务 64023 给首领配置 cargoFromBoss、monsterCargo、cargoIcon、materialId、buildFor 和对应物品奖励。每个章节区域只设一个首领来源，地图使用关卡原有的首领标记。普通出征如 64019 保留最后一名敌人的掉落位置。两关均可配置 hideBuildCosts 隐藏未揭晓的开店成本。切换章节任务的前置时，同步修改 TaskChapter、Order、openAfter、followUps、skipIf 与导演条件，检查后续防守目标已经建成。

沿用 development 的 GamePlugin.ReadConfigFiles 与 IConfigData。产品通过 GamePlugin.LoadConfigFiles 加载 e2cs 导出表。业务定义由 TaskParameters 解析。LevelVirtualWorld 保存首领死亡位置，LevelWorld 在逻辑帧提交后选可行走落点。LevelRoute.BossContract 从有效章节读取目标。DataBaseService.ResolveExpedition 校验关卡、队伍及拾取回执，沿用 construction_cargo 和现有事务。试炼不结算。

## 派发时机

所有导演规则共用空闲判断。当前有可执行任务或待领取奖励时，不派新任务。任务栏为空或仅有 Idle 占位时，一次只选一条任务链。原任务完结后再按当前条件计算。夜间停业、阵亡导致无法对话时，保留原任务进度。过期提醒和失败条件仍然正常结算。

旅店缺货时老板照常投信，顾客送达的订单也照常入箱。未派发的实际请求由 task_pending 保存，重登后继续等待空闲。派发时保留已投递的邮件。

## 英雄雇佣地点

[狮鹫驿站名册](../talent/gryphon-specialists.md)中，非剧情英雄在首次出征后由玩家自由雇佣。freeHire 为 true 的条目只在驿站展示，不再放入 TaskIDs 或 followUps。

玩家可见的任务、邮件和按钮统一使用“雇佣”。英雄和工人沿用原有任务类型和存档字段。

从牧师开始，新增英雄统一在狮鹫驿站入队。propTask 的 ReceiveFreeHero 配置 facilityId 和 requiredFacilityId 为 4，requiresNpc 为 true。救援、治疗、审批和采集可以在别处进行。配置 visitorTaskId 时，访客和村长的站位都要落在驿站交互范围内的不同可行走格。工人按各自生产设施雇佣。

加伦在救援点入队，保持 59005 → 59006 → 59031 的顺序。复活对话 62027 后才解锁驿站 62004。

## 玩家能看到什么

玩家完成首次点火后，健康的火堆在夜间未点燃或烧尽时，任务栏提示重新点燃。燃料降到预警值时改为添柴。库存不足时「前往」使用 shortageGuide，当前引导玩家在大门旁拾取木材。点火、添柴仍然走原来的交互和库存校验。首次点火主线不重置，重复守夜没有额外奖励。天亮、建筑损毁或条件解除时撤回未完成的临时提醒。

点火伏击期间优先引导村长清场，村长也倒下时可直接求助。首次阵亡引导优先于守夜。加伦复活后触发的雇佣申请保留完整后续委托。高优先级任务结束后回到先前进度。普通任务仍然遵循章节和 TaskIDs 的顺序。

## 前置修复和任务优先级

在 propTask.Parameters 中填写整数 priority 可调整没有导演规则的章节任务优先级，默认 0。仍然只比较各章已经开放的任务，分数相同按章节顺序。如果任务有 propTaskDirector 行，沿用该行的 Interrupt 和 Priority。旅店补给 59012 使用 46，优先于夜间备木 63002 的 45，低于紧急点火的 100。

当前任务需要的建筑战损时，任务栏临时引导补木材、回建筑门口和确认修复，重建完成后恢复原目标。优先使用 requiredFacilityId，其次使用本地活动或出征的 facilityId。采花按地面点位执行，远程求助不依赖建筑。火堆使用 Hearth 引导及 Board 缺料引导。商店采购 59010 与旅店补给 59012 共用此规则。

只要有已解锁且尚未支付修复费的受损建筑或火堆，库存低于 BoardSupply.Target 时可以靠近拾取木板。木板用尽后按缺口补刷。不会把拾取计作砍树、补给或其他无关任务。初次建设仍由原有解锁任务负责。

## 配置

编辑 config/propTaskDirector.xlsx 和 config/propTask.xlsx，使用 e2cs 导出。规则引用的目标必须已在 TaskChapter 中，且不得兼作无条件主线。重复任务用独立编号，避免重置剧情或重复发放剧情奖励。

| 字段 | 约定 |
| --- | --- |
| ID | 规则的持久化编号，已有编号不要复用 |
| TaskId | 任务入口，每个任务只挂一条规则 |
| Condition | Oathx.Expression 布尔查询，无写操作 |
| Mode | Once 为一次性剧情，可带 followUps。While 为单步提醒，条件不成立自动撤销，条件再次满足可再派发 |
| Priority | 空闲时按优先级选择候选任务，同分保持配置顺序 |
| Interrupt | 影响已有任务的前台排序，不能绕过空闲条件 |
| CooldownMinutes | 两次派发间隔的游戏分钟数，0 不限制 |
| DailyLimit | 以黎明换日，0 不限次数 |

| 入口 | 优先级 | 条件 |
| --- | ---: | --- |
| 62011 唤醒灵魂医者 | 110 | deadHeroes > 0 |
| 63001 重新点火 | 100 | night && fireReady && !lit |
| 59023 添柴 | 85 | night && fireReady && lit && fuel <= warning |
| 62021 雇佣申请 | 70 | HasHeroDied(senderRecruitId) && HasHeroRevived(senderRecruitId) && !HasCompleted(completionTaskId) |

时间量为 day、hour、season、night。day 从开局的 1 开始，已扣除秋季起始偏移。火堆量为 fireReady、lit、fuel、warning。角色和经营量为 level、heroes、deadHeroes、enemies、damagedBuildings、facilities、completedTasks、customerStage、wood、gold、diamonds。heroes 只计解锁的雇佣角色，damagedBuildings 只计已被摧毁的建筑。复活申请使用本条任务的 senderRecruitId 和 completionTaskId。HasHeroDied 与 HasHeroRevived 以雇佣任务编号为参数，查询 Home 记录的历史事实。版本 29 开始由 hero_history 保存，未记录的旧战斗不会根据游戏天数推断。完成申请和后续雇佣使用不同的任务编号。

可使用 HasCompleted(59018) 和 IsFacilityUnlocked(1) 查询已领取任务和已开放设施。第二天旅店申请的候选条件为 day >= 2 && HasCompleted(59018) && !IsFacilityUnlocked(1)。当前未启用该规则，既有章节顺序不变。

## 新任务的复用判断

先在有效章节中找相近任务，核对触发条件、执行步骤和结算能否组合。能配表就只改表并导出。无法组合时，先记录缺少的能力和现有配置的限制，再补最小的通用机制。每次新增能力，都在本页补充配置方法、适用范围和验证过的例子。

| 需求 | 可参考的现有配置 | 更换内容 |
| --- | --- | --- |
| 某位英雄复活后发起申请 | 62021 与调度规则 2 | 发信人、完成记录、信件编号和后续任务 |
| 开垦并播种多块田 | 62026 | Target、countGrowing、reservePlots |
| 邀请英雄协助修复建筑 | 62001 | 设施、帮手雇佣记录、木材用量和奖励 |
| 新增一笔木材交付订单 | 62012、62016、62013 | 买家、订单信、交付资源和收款任务 |

## 新增同类任务

任务内容、人物、数量、解锁时机和后续步骤由表维护。禁止在 Systems 按剧情任务编号分支、用同类型的第一条记录推断用途，或用某个角色的名字选择发信人。

1. 在 propTask.xlsx 复制同类记录，使用新编号，编辑 Parameters、Target、Rewards、AutoReceive，将任务放入 TaskChapter.TaskIDs。复制普通任务时不复制 binding 或 workerRole。
2. 条件派发的入口另在 propTaskDirector.xlsx 配置。将支线的后续编号写入入口的 followUps，顺序仍由章节决定。新邮件使用未占用的 letterId。
3. 用 e2cs 导出并同步到 Unity，运行 python migration/modules/task-system/verify.py 检查表、运行时副本、重复绑定和编号引用。
4. 在隔离存档验证派发、操作、结算、重登和重复操作。检查器不执行 C#，无法代替运行测试。

| 配置项 | 用途 |
| --- | --- |
| guide | Mailbox、Pickup、Board、Tree、Hearth、Field 为导航目标。Approach 只走近，Description、Caption、Raid、Skill 交给提示或技能界面。留空沿用设施位置 |
| shortageGuide / guideRadius | 缺料时改走其他目标。邮箱交互距离使用 guideRadius |
| activity / facilityAction | activity 走交互校验，facilityAction 结算 unlockFacilities。解锁动作可以同时开启两项 |
| actionLabel / readyLabel / hideProgress | 任务栏操作文案、可领取时的按钮和进度可见性 |
| waterHint / wetHint / pourHint | 缺水、已浇水和准备浇灌的提示 |
| senderRecruitId / completionTaskId | 复活申请的发信人雇佣记录和支线完成记录。沿用相同的调度表达式即可更换英雄。deathTaskId 仅用于旧档死亡引导关联 |
| helperRecruitId / peaceful | 指定伐木帮手和雇佣英雄的非战斗收武器状态。两者独立配置 |
| allowLogging / countStock | 当前任务开放手动伐木。countStock 使用已有库存累计目标 |
| countGrowing / Target / reservePlots | countGrowing 开启时按已播种地块计数，关闭时只计新播种动作。reservePlots 指定优先使用木材的田地数量。地块目标不可超过场景容量 |
| customerId / paymentTaskId | 顾客模型和收款任务。按信件编号选择当前访客，村口的木材交付台一次接待一位 |
| orderLetterId / resource | StockOrder 绑定订单信和 costs 中的交付资源。结算沿用木材业务的定价 |
| busy / idle | 提供给调度表达式的当前任务状态。进入 Idle 分类任务时，Home 会在下一次逻辑步提交存档，让导演立即检查派发条件。相同任务刷新不会重复提交。 |
| binding | BoardSupply、FuelSupply、Logging、Hearth、Refill、TimberMarket、SpiritGuide 各指定一份共享场景配置。多条剧情可使用相同动作 |
| workerRole | 指定持续生产岗位，独立于普通雇佣任务。同岗位只有一条生产入口 |

C# 负责执行已经支持的动作、校验消耗和记录进度。新的动作类型、场景交互或表达式函数需要实现对应执行代码。

## 运行与验收

Home 使用已有逻辑存档点进行评估，包括游戏整点、事件变更和燃料阈值跨越。首次实际点火及添柴成功后也刷新。避免以渲染帧频率读库。LocalServer 在同一个 SaveWorld 事务内计算、更新存档并在有变化时下发任务快照。SQLite 版本 25 的 task_dispatch 记录派发日、分钟和次数。客户端和服务端共用 DirectorSystem.Current。引导、移动、消耗与领取仍由原有系统执行。

隔离档回归覆盖首日教学、提前点火、低燃料、耗尽、重复提交、跨日撤销、死亡优先、牧师申请、重开数据库和拒绝更高版本。另在 Play Mode 从木材订单进入夜间，点击前往、点火，核对扣木材一次并恢复订单。验收记录在 runs/20261218-director。

## 入夜补木材

propTaskDirector.xlsx 规则 41 使用 `nightfall && Stock(materialId) < target`。nightfall 只在世界时段进入夜晚的那次调度为真。夜间读档和半夜消耗木材不会触发新任务。Repeat 配合 DailyLimit 为 1，每晚最多派发一次，未完成的任务保留。

propTask.xlsx 任务 63002 的 Target 同时决定触发门槛和补足数量，默认 3。materialId 指定木材，countStock 按现有库存计算，guide 设为 Tree，allowLogging 在当前任务期间开放砍伐。库存达标自动完成，不扣木材。更高优先级任务仍先处理。

## 伐木区与树木存量

沿用 propTask.xlsx 中 binding 为 Logging 的配置。新增砍伐点时，在 Home 场景给树添加 ChopPoint，加入 HomeSceneBindings.harvestPoints，并在 sites 内填写对应条目。id 是跨存档的稳定标识，不随数组排序变化，不回收旧编号。x、z 是村长、帮手或伐木工的站位，trunkX、trunkZ 是树干中心，供树根旋转、动态阻挡和泥坑定位使用。保持站位在树干阻挡之外，避开栅栏与其他静态障碍。

wood 是每棵树初始可采木材量。村长和帮手按 swings 与 secondsPerSwing 完成一轮，各消耗自己占用的树的一份余量。伐木工在采完时扣一份，送至堆场才增加木材。shakeDegrees 控制挥斧时的摇动角度。砍完释放阻挡，种子掉到站位。seedId 引用 propItem，seedCount 为每棵树掉落数量，seedReach 为自动拾取距离。背包无空位且无法堆叠时留在原地，腾出空间后离开拾取范围再靠近。

SQLite 版本 30 的 timber_tree 按树编号记录累计采伐数、其中的伐木工采伐数和种子拾取标记。跨日和读档均不刷新树木。当前只保留泥坑及种子，未开放播种。

## 入侵波次的进攻目标

propWorldSpawn.xlsx 的 TargetBuildingId 填 propBuilding.ID。0 沿用村庄默认目标，优先生命之泉，再选泉边存活建筑。非零时该组的时间轴、任务或其他刷怪入口均继承该建筑。目标建筑必须存在于当前世界并与怪物敌对。

DefendVillage 在 propTask.xlsx 的 Parameters 中可用 raidBuildingId 覆盖组目标。抢粮任务 62019 使用 {"raidGroupId":3,"raidBuildingId":100001} 指向旅店，伐木区任务 65011 使用 {"raidGroupId":3,"raidBuildingId":99992} 指向伐木场。其他参数保持原义。未填或为 0 时继承组目标。新增同类任务只需配置。

每只怪在出生时记录命令，存入 world_monsters.target_building_id。旧存档的守卫波次按 defense_task 和 defense_member 恢复任务指令。嘲讽与伤害仇恨可临时改变目标，失去仇恨后继续进攻。建筑被毁时回到村庄默认目标，修好后恢复命令。共用流场只用于其对应的建筑，其他建筑走各自攻击范围内的可达站位。

## 伐木引导与狭窄通道

当任务的 guide 或缺料时的 shortageGuide 为 Tree，点击任务条后由 Home 在已完成的逻辑步从空闲砍伐位中选出可达路径代价最低的位置。引导与自动行走共用这一位置。helperRecruitId 指定的同行英雄会同时出发，使用另一棵树。手动操作取消引导。附近出现砍伐按钮的判断仍使用 logging.reach。

遇到拥堵时先使用 TryApproach 绕开占用格。单出口被同组空闲角色挡住时，村长可通过 PathfinderService.TryYieldPassage 请求让路，优先使用前方通道的侧边格。建筑、医师站位和敌方不参与让路。回归时检查医院门侧袋形区域、木材不足时点击前往、采够后再次点击返回旅店。使用独立测试档，跨夜前注意添柴任务的优先级。

## 任务栏自动前往时的临时 BUFF

在 propTask.xlsx 的 Parameters 中配置 `"onNavigate":[{"action":"AddBuff","buffId":30001}]`。该数组只接受战斗效果器的 AddBuff 指令。BUFF 编号必须存在于 propBuff.xlsx。没有配置时保持原来的移动方式。普通地面点击、摇杆移动和仅显示任务指引不会触发。

紧急赶路 BUFF_URGENT_TRAVEL 的 Effects 为 `[["Attr",[["MUL",502,60]]]]`。502 是 Speed，60 表示增加 60%。Duration 为 0，由本次导航管理生命周期，使用独立互斥组并限制为一层。到达、改道、取消任务指引、手动接管或进入战斗时，仅回收本次导航添加的实例。不要复用会叠加或替换战斗 BUFF 的分组。

例如救援 59005 和浇灭医院大火 59004 复用同一配置。修改速度只改 BUFF 的 Effects。任务仅引用编号，新增任务无须按任务 ID 修改移动逻辑。

## 秋季开局与第一章（2026-12-22）

按 migration/modules/prebattle-reference/chapter-task-order.csv 的第一章节奏安排救火、雇佣、医治、召集、补给和出征。保留本项目的任务信、绷带、医院防守和篝火，主线不再按日期等候经营订单。

1. 商店灭火后取得两份木材，立即修复商店。收取旅店来信，带绷带到大门处救治并雇佣加伦。
2. 拾取两份木材，扑灭医院大火并修复医院。医院返还两份木材。加伦入院后帐篷灯光缓慢明暗变化。医师开方，村长到商店买宁神花并交付制药。加伦出院时门口播放治疗特效，随后付费并参加防守。TreatGuest 任务开启 walkOut 后，可用 speech 配置出院气泡。气泡跟随 rescueTaskId 对应的角色，留空则不显示。例如 59009 配置“我终于康复了”。
3. 保卫医院，扑灭旅店大火并修复旅店。老板主动请村长买鱼，村长去商店花 5 金币买小鱼，回旅店制作 6 秒得到 5 份炸鱼。加伦到店买一份，交付炸鱼和收款动画结束后，村长与加伦守卫水井。清场后加伦提醒天黑前生火。规则 38 在首日白天提供巡视任务 59025。任务进入前台后，规则 40 在无敌人且无人阵亡时派发第二波水井防守 59050。守卫按第 10 组生成 4 名劫匪，生命 245%、攻击 12%、体型 112%。规则 40 的优先级为 49，高于巡视提示的 10，低于备柴的 50。规则 37 自首日下午 16 点起一次性派发拾柴、点火和后续主线。前面的救援任务尚未完成时仍按章节顺序推进。已有木材计入拾柴进度。
4. 点火后守卫火堆、复活加伦、到医院买药治疗、解锁狮鹫、吹哨并审批牧师申请，接到伊芙的来信后采药雇佣。伊芙入队后在水井和火堆之间进行四波防守。清场后用预留的炸鱼补给。接受商人求援后，加伦和伊芙即可前往暮色森林。首次出征胜利后再雇佣影刃凯、托比、莉娜。首夜守火仍由夜间条件触发。

TimberMarket 绑定的 openAfter 同时控制顾客、店铺营业和经营信件。Farming 绑定指向开田任务，只有该任务已激活或完成，才允许操作田地，救火取水独立可用。旧档已发任务保留进度，已获得的设施、资源和英雄不重置。

2026-12-22 在独立存档加速试玩，关闭常规定时刷怪，实测从三处救火到四人出征编队。模拟第四天未通关和已领取第十关奖励两种状态，核对开田、经营与邮件派发。记录见 runs/20261222-intro/verified.txt。

- Home 配置 travelSpeed 为 5，按村长基础速度换算非战斗移动倍率，紧急引导叠加 60% 后基准速度为 8。装备和其他属性修正仍参与计算。战斗和自动索敌沿用战斗速度。

首夜守火优先级为 90，高于添柴预警 85，低于实际熄火 100 和英雄阵亡 110。首夜中途进入预警区时，先让防守结算，之后再提醒添柴。

2026-12-21 使用临时独立存档进行 Play Mode 回归。测试自动点击并加速运行，关闭常规定时刷怪，保留任务调度和实际战斗。收信至点火、首夜防守走实机流程。第二、第三天在另一测试库设置天数和前置完成状态，核验派发与拦截。记录见 runs/20261221-first-day/verified.txt。

## 任务木材与水井

FuelSupply 的 points 定义地面木材点位，slots 决定每批最多展示多少份，amount 为单份数量，pickupRadius 为自动拾取距离。当前在救援点周围布置五份。物体在接到任务前已可见，只有当前任务允许时才响应点击和接近。每份独立扣除，拾取间隔沿用物品飞行时长。地面剩余点位沿用 village_fire.boards 保存。

- 配置 guide 为 Board，用于医院修复前的两份木材、点火前的三份木材、首次木材订单一份。countStock 开启时按库存计算，否则计本任务实际拾取量。
- 配置 shortageGuide 为 Board 时，木材不足才引导拾取。修复、点火、添柴及耕地按各自需求校验。当前批次拾完仍有缺口时，仅补足缺口，单批不超过 slots。
- Logging 绑定仍提供工人用的林区、树木和斧头配置。allowLogging 关闭时，只有当前任务显式配置 allowLogging 为 true 才允许村长手动砍伐，不影响雇佣的伐木工。订单对应的收集任务改用 CollectResource。
- 暂停生命之泉时，保留停用的场景绑定，移出章节并撤掉派发规则。水井取水点使用 CONST_HOME_FARM 的 wellX、wellZ。序章宁神花改为商店购买。调整水井后要重新烘焙 HomeGrid。


## 篝火伏击与牧师雇佣

- 任务 59022 完成后进入 59036。沿用 DefendVillage 的事件组 9 和火堆目标，不再等到夜晚，也不在每次添柴时刷新。已完成 62027 的旧档跳过本次伏击。
- raidCasualtyRecruitId 是可选的雇佣任务编号。配置后，整波首名敌人倒地时让指定守军一同阵亡，走现有的阵亡、寻路移除、动画、存档和复活流程。读取未清完的残阵不会重演这次牺牲。其余防守战不设置该字段。
- IsHeroFallen 检查当前阵亡名单。HasHeroDied、HasHeroRevived 记录历史。defenseEnemies 只统计当前防守任务的存活敌人。chiefFallen 表示村长也已倒下。
- 调度规则 30 在加伦倒下且本波有余敌时临时显示 59037。counterWeapon 指定切换的武器，当前是 SwordShield。村长靠近余敌松开摇杆正常攻击，清场后自动撤销引导。若同时清场则直接引导灵魂医者。
- 规则 1 解锁灵魂医者并首次复活。规则 34 在复活点已解锁但加伦仍倒地时引导复活。规则 36 在复活后的医院治疗期间显示 59042。治疗结束再进入对话 62027。
- 吹哨 59013 后，规则 2 发出 62021，村长批准后依次完成 62022、62023 和 59019。任务信按各自的 openAfter 判断，经营信仍受市场开放条件限制。

## 复活后购买药水

医院沿用物资库存和既有的制药配方。生命之泉停用或损毁时，复活的守军前往医院，村长仍由玩家操控。医院损毁期间需要先修复。医师的缺货信独立于后期经营开关。

| 配置位置 | 行为 |
| --- | --- |
| propTask 的 ClinicSupply 绑定 | materialId 为药水资源，currencyId 为收入货币，medicineFee 为每瓶收入。caption 是伤员气泡，speech 是医师出发前的气泡。duration 控制出发前等待秒数。医师出发前和途中都检查 deliveryRadius。村长在 2.6 单位内时当面交信，否则前往邮箱。需要强制投箱的信件可设 mailboxOnly。 |
| propTaskDirector 规则 35 | waitingPatients 只计到院等药的守军。无药且医院、商店已解锁时，重复使用 Restock 派发 59039。多名伤员共用同一采购单。 |
| 59039 → 59040 → 59041 | 当面或到邮箱收信，接受采购，商店花 5 金币购买 1 株宁神花，回到医师旁在药房点击交付材料。制药数量取自任务奖励，目前制成 2 瓶。 |
| 规则 36 | clinicPatients 包含在途中、等药和治疗中的伤员。缺货采购单优先于等待提示。 |
| Home 配置中的 heroSurgerySeconds | 收款后才开始治疗计时。完成恢复后继续巡逻。 |

原存档表 world_recovery 继续保存位置、当前生命和治疗进度。ticks 为 0 表示在路上，1 表示已到院等药，大于 1 表示已付费。SaveWorld 在同一事务内检查上次进度、扣除库存、增加金币和保存治疗进度。相同的等待快照重发不会重复出售药水。客户端收到确认才播放付费、点亮医院并推进治疗。

2026-12-22 使用隔离存档在 Unity Play Mode 验证。临时关闭定时入侵并加速测试，实际执行复活、角色寻路、交易和投信。缺货记录见 runs/20261222-clinic/shortage.txt，有库存及关闭重开 SQLite 后重复请求的记录见 runs/20261222-clinic/stock.txt。

## 装备武器后连续守卫建筑

旅店修复任务 62001 位于邀请牧师之前。任务 59043 通过 openAfter 等待 59019 已雇佣伊芙，59044 至 59046 逐项等待上一波结算。已有首次出征胜利记录的存档通过 skipIf 跳过此段。

- 每波配置一个 DefendVillage，raidGroupId 指向 propWorldSpawn，raidBuildingId 指定攻击目标。四组 10 至 13 分别派出 4、4、5、5 名敌人。第 1、3 波攻击水井（99998），第 2、4 波攻击火堆（99993）。重登时保留怪物位置和剩余血量，若任务明确指定了目标，以当前任务配置为准。血量和攻击倍率分别取自 raidHealthPercent 和 raidAttackPercent。
- 可选 counterWeapon 控制开波条件。任务条调用既有武器切换，装备生效后才会生成这一波。村长固定使用 SwordShield，四波均保持剑盾。未配置时仍自动开波。已有存活怪物的波次沿用存档，不会因为切换武器再刷一遍。
- 村长装备好剑盾后可再点任务条前往防守区域。水井使用 guide=Approach 与 facilityId=6，火堆使用 guide=Hearth，取点随场景对应配置变化。主城村长按 propAI.DetectionRadius 判断附近是否有存活敌人。空手时自动使用任务指定的 counterWeapon，普通遭遇使用本人的装备。按住摇杆时只调整站位，保持武器，松开恢复索敌攻击。主动离开敌人范围后收起武器，再靠近时重新装备。连续防守清波时保留任务武器，方便下一波衔接。角色分工由技能和 AI 决定。
- 首次出征 59016 的 minPartySize 为 2。后续雇佣 59014、59015、59020 的 openAfter 指向 59016，后续关卡保留原队伍要求。

## 村长与加伦的职业

村长使用初始模板 10001，武器收起时仍使用怒气。战斗中使用剑盾，Q、E 和数字 0 不再切换职业或施放冰雨。propConst 的 CONST_INITIAL_HERO_SKILLS 授予嘲讽 11021，propCharacter 的 SkillList 第九格对应数字 9。近战伤害沿用持有嘲讽的双倍仇恨，主动嘲讽使用既有 Hostility 效果和冷却。优先选择正在攻击其他单位的近敌，范围内没有这样的敌人则选择最近的敌人。玩家可以在移动中点击嘲讽。

救援、雇佣、治疗任务 59005、59006、59009 的 heroConfigId 使用盗贼 10004。雇佣记录仍使用 59006。旧档升级到 33 时按雇佣任务更换职业模板，保留身份、等级、经验、伤病与任务状态。原职业技能和天赋换为新职业初始配置，非默认装备退回背包。

## 雇佣后的分区巡逻

在 propTask.xlsx 的 ReceiveFreeHero 行设置 Parameters。peaceful 为 true 时复用无武器的待机和步行动作，支持剑盾和单手挂载的法杖。进入战斗播放 EquipChange，从背部还原到原手部挂点。

| 雇佣任务 | patrolAfter | patrolBuildings | 顺序 |
| --- | --- | --- | --- |
| 59006 加伦 | 59022 | [99993,99998,100001] | 火堆 → 水井 → 旅店 |
| 59019 伊芙 | 59022 | [99994,99995,99998] | 裁缝店 → 珠宝店 → 水井 |

patrolAfter 使用已领奖的任务 ID。留空或 0 表示入队即生效。59022 表示首次点火成功，熄火后仍保留路线。未达条件或未配路线时沿用原编队。patrolBuildings 按巡逻顺序填写 propBuilding.ID，支持重复访问。火堆取 Hearth 的位置，其他地点取 propFacility 的 BuildingId 与坐标，允许经过未修复或无 NPC 的建筑外围。每名英雄独立循环，战斗和救援优先，重登后从路线首站重新开始。

## 定时到店用餐与重复采购

- 在 propTask 中配置一条绑定 HeroMeals 的 CollectMail。当前 65110 的 facilityId 指向旅店，materialId 使用炸鱼 77111。mealBelow 为严格低于才购买的饱食度百分比，当前为 70，首餐也遵守此条件。mealSeconds 为 3 秒，mealRadius 为 2.4 个世界单位。更换建筑时要同时核对该建筑的 NPC 站位和建筑 ID。
- 只有 Home 中在岗的雇佣英雄在空闲时前往，村长、访客、工人和关卡队伍不参与。战斗、救援与治疗优先。解锁且完好的建筑可接待。英雄抵达才登记，重复访问间隔由餐饮配置 retry 控制。无货也会结束本次访问，避免反复跑向柜台。world_meals 保存各英雄最近到店餐次，重复保存和重登不会重复扣除。扣餐成功才显示 caption。
- 旅店修复任务 62001 不赠送炸鱼。59047 通过 guideAfterRepair 等老板出现后发起对话，采购 59010 后到店交鱼 59011，交付即开放守卫 59049，随后是夜袭提醒 59032。首餐 59048 用 background 在后台计数，出锅且有可出售的余量后才邀请加伦。ServeCustomers 指定 senderRecruitId 时，只有该英雄在 facilityId 购买 materialId 且成功结算才计数。HeroMeals 的 openAfter 指向 59048，首餐前暂停其他英雄自主购餐。reserveTaskId 指向 59012，按该任务 costs 预留出征口粮。任务导演中的 mealVisits 是本游戏日实际到店人数，reservedStock 是当前规则指定的未完成任务需保留的数量。规则 39 的缺货条件和库存保护见下文。

### 按库存派发补给和采购

- 在 propTaskDirector.xlsx 中配置 TaskId、Mode、Condition、Priority、Interrupt、CooldownMinutes 和 DailyLimit。在 propTask.xlsx 中配置 Parameters.facilityId、materialId、openAfter、followUps、信件内容和后续任务的 costs、Rewards。任务及其后续必须出现在 propTaskChapter 的可用章节中。
- UseFood 自动补给。按 facilityId 检查已解锁的店铺，materialId 为导演检查的成品，costs 为店内实际扣除的物品与数量，AutoReceive 设为 1。无需到店、点击或等待 duration。登录、导演派发和生产入库时，前置已完成且库存充足即扣除成品并结算，紧急任务仍可占据任务栏。食材和背包中的成品不计入店内库存。
- 复用时，例如旅店补给两份烤面包，materialId 和 costs 指向烤面包成品，数量填 2，条件使用 Stock(materialId) >= 2。沿用 Once 和各自的 openAfter，避免重复扣除。
- 规则 48 使用 Once。防守 59046 完成、旅店解锁且有至少一份炸鱼后，派发 59012。任务只消耗 costs 指定的一份成品。商队信和首次出征等补给完成后再开放。不要把独立派发的任务同时放在其他规则的 followUps 里。
- 规则 39 使用 Restock，要求旅店和商店已解锁、村长存活、当前目标不忙且没有敌人。防守结束前有英雄到店且只剩预留份额时补货。防守结束后若无炸鱼可立即补货。首次补给完成后，库存低于 3 份即可补货。冷却 60 游戏分钟。65110 发信后接 65111 采购、65112 交鱼生产，已有小鱼按原规则跳过采购。规则 47 的空闲备料只在防守结束前参与抽选。
- 规则 24 在商店开放及原有章节条件满足后，白天香料少于 2 份派发 65100，后续 65101 出征取货，每天最多一次。Stock(materialId) 读取资源表，需使用有实际库存的资源编号。商店无限供应的小鱼没有独立库存。
- Restock 的 specificStock 为 true 时只检查指定商品，不让其他菜品或药品替代它。省略时沿用同店其他成品可替代的规则。两种模式都会跳过该成品正在生产、同一任务链未完成或冷却未结束的情况。
- 老板先显示 speech，等待 duration 秒，沿导航路径到邮箱并返回。mailboxOnly 为真时必须投到邮箱，关闭时可沿途直接递交。接受邮件后执行 65111 PurchaseItem 与 65112 ProduceItem，花 5 金币采购小鱼，回旅店交给老板，3 秒后出锅 8 份。
- ProduceItem 和 BrewMedicine 使用 deliveryProductId 关联柜台配方。任务引导只打开对应产品，点击交付材料并确认成功才扣除 costs。关窗后逐项播放交付动画。productionSeconds 控制这批产品的生产时间，例如 59011 每次交付 1 条小鱼，6 秒出 5 份。登录和出锅只结算已提交的订单，不追加消耗背包余料。
- 其他商家仅需给现有 Restock 规则关联的 CollectMail 设置 speech、duration、deliveryRadius、walkSpeed、materialId、followUps 和投递策略。商人 65100、铁匠 65102、裁缝 65104、珠宝商 65106 沿用各自营业时间、章节门槛和出征补货任务。无需给这些商家添加用餐绑定。
- HeroMeals 的 startingGold 是每位雇佣英雄的初始金币，当前 3。个人余额由本地服务器 hero_wallet 保存，首次消费前使用初始值。余额不足一餐时英雄在空闲时走到村长办公室的邮箱申请工资。同一英雄仅保留最近一封工资信，待批期间不会再投递。村长收信后点击“发放工资”，按投递时记录的 salary 数额从小镇转给申请人，当前 5 金币。小镇资金不足时保留待批信。工资不自动发放，不改动主线进度。
- HeroMeals 的 mealFee 为每份餐费，当前为 1，currencyId 为金币 70001。按实际售出的份数在同一事务扣餐及入账，空库存、预留未售和重复存档均不产生收入。UIHome.deliveries 绑定商品和货币图标。收到成交回执后，ShowPurchase 从营业 NPC 向英雄交付商品，再沿反向弧线付费；只有医院业务可以占用雇佣对话的付款等待状态。

## 巡视空档派怪

将等待任务的 TaskType 设为 Idle，在 propTaskDirector 中配置 Patrol 规则。idle 在没有前台任务时也为真，需同时限制章节进度与时间。以规则 40 为例，首日加伦完成夜袭提醒后、16 点前且未完成备柴、场上无敌人、无人倒地时派发。DailyLimit 为 1，lastDefense 排除同一场防守，重登或清场后返回巡视不会连续刷怪。若 16 点仍在打，备柴先显示，已刷出的敌人保留。已有规则 22 和 23 继续按各自的进度、时段、间隔与轮换条件派发。

### 多点采集

在 propTask 的 GatherHerb 条件下使用 guide 为 Pickup、activity 为 true。pickupPoints 是校验过的可行走坐标数组，pickupCount 是同时出现的采集点数量。客户端和 LocalServer 使用存档创建时间与首项奖励的资源 ID 选出同一组不重复的点。旧单点配置可继续使用 pickupX、pickupZ。任务结算后只移除采到的那株，其余保留在场景中。再次接到同一资源的采集任务时，优先使用本次进入 Home 后剩下的植株。未接采集任务时不会重复发放任务奖励。

- 62023 从旅店后方荒田边的 11 个点抽取 4 个。前往指向最近一株，也可以直接点选或靠近别的植株。采集半径 1.15，持续 2 秒，奖励 1 株宁神花，随后通过 59019 交给伊芙。
- 复用时可调整 pickupCount 为 2，或更换 pickupPoints。候选点间距应大于两倍 pickupRadius，且须验证可从村内到达。任务文案和前置邮件应同步更新。

### 资源交互按钮

村长存活、脱战且空闲时，进入可操作资源的范围，在资源上方显示圆形按钮。离开、死亡、入战、开始工作或资源耗尽时隐藏。任务采集点沿用任务开放条件，点击一次只处理当前点位。地面木板和掉落树种在满足条件时靠近自动拾取，不显示按钮。砍伐沿用连续工作规则。水井和成熟田地也提供就近操作，原有点击水井和田地的入口仍可用。

新增资源先复用现有采集配置。确需扩展操作时，在 HomeDisplayWorld 的 AddHarvestButton 注册图标与名称，使用 ShowHarvest 投影和校验本次点击，目标不可用时传入空点位。HomeWorld 的 canHarvest 统一处理角色状态，各资源独立判断距离、成熟度和解锁条件。不得把资源坐标写入任务导航缓存。

### 野外食物与夜间引导

在 propConst.xlsx 的 CONST_TOWN_PRODUCTS 中配置 forage。sites 是可行走的 XZ 坐标，顺序对应存档中的灌木编号，扩展时应追加坐标。radius 为采集半径，seconds 为采摘秒数，satiety 为即时饱食度收益，regrowMinutes 为每株独立的游戏分钟冷却。采摘保留灌木，不替换正餐效果。示例使用 2 秒、20 点、2880 分钟。

夜间饱食度低于 hungry 时显示采摘捷径。玩家点击才开始导航，摇杆、战斗和切换任务可中断。白天可点选结果的灌木。夜间求生不占用任务槽，不改变当前任务的进度。

## 夜间值班与任务补位

- 在 propTask 的 Parameters 内用 requiresNpc 和 facilityId 标记必须由建筑 NPC 当面办理或发起的步骤。已投递到村长信箱的 CollectMail、已达到目标待领奖的步骤、灭火和修复不受值班限制。旅店、医院、狮鹫、灵魂医者和收银员沿用场景夜班规则。
- LocalServer 在登录、昼夜切换和读取任务时使用 Home 日历，随 TaskData 返回 waitingForNpc。它只表示当前可用性，不写入任务进度。遇到休息的联系人后暂停该段后续步骤，独立派发的其他任务链仍能继续。
- propTaskDirector 中的 waitingForNpc 表达式表示夜里存在等待中的步骤且没有可执行的当前任务。规则 22、23 最后评估，复用 65010 和 65011 的击杀目标、波次和奖励。没有在场敌人、村长和英雄均未倒下时才可在夜间补位。两条规则各自冷却 240 游戏分钟，每条每日最多两次，避免连续派发同一波。
- 回归时在 22 点让商人采购 59029 等待，确认不会跳到 59030。其他章节 64007 或同章独立任务 59021 和 59022 可先执行。没有其他任务时派发一波，重复保存不加派。完成巡逻后在早晨 7 点确认原采购任务继续。

## 已接取的采购邮件与任务栏

- 任务邮件使用 followUps 指定顺序。回执页按顺序查找第一个未领奖的步骤。该步骤为当前目标时可点击“继续任务”，走与主界面相同的任务请求。切换历史邮件只切换阅读内容，整条链已完成时隐藏按钮。
- Restock 补货步骤因 requiresNpc 暂停时，同一 facilityId 的 WaitForCare 不再把玩家引到仍缺材料的服务点。原采购进度保留，任务导演可调度独立任务或按原条件补巡逻。恢复营业后根据进度继续。
- 例如 59039 的后续为 59040、59041。夜间接取时显示休息提示，白天先去商店，在交互范围内再次点击任务栏或点场景按钮可购买。下一步引导至医院，打开药房并点击交付材料。验证另一条有 followUps 的任务邮件时，同样核对切换旧信、重新打开、已完成步骤和不可用的联系人。
- 夜间暂停时，主界面和任务邮件使用设施的 NpcName 与 Home 日历的 dayStartHour 提示恢复时间。无当前目标时点击“详情”可重看提示。巡逻任务保留原操作，利用空闲的进度行显示营业时间。天亮按新快照恢复，不额外保存休息标记。

### TaskAction 表现序列

在 propTask 的 Parameters 中配置动作对象数组。每个对象的 action 决定执行器。同一个数组按顺序执行，异步动作完成后才进入下一项。任务分类、导演派发、完成条件和奖励结算仍由原系统管理。新增内容优先组合已有动作。

| 钩子 | 触发条件 | 支持范围 |
| --- | --- | --- |
| onEnter | 前台任务切换，送信任务等待信箱同步 | 场景动作，在交信和常规任务推进前执行 |
| onNavigate | 任务栏发起移动 | AddBuff，沿用战斗效果表和路程结束清理 |
| onExecute | activity 进入工作或采集阶段 | 场景动作，播放后开始工作计时 |
| onComplete | 离开前台且已确认领取 | 场景动作，排在下一任务进入动作前 |

未领取时切走会取消尚未完成的表现，恢复前台时从入口重播。任务进度仍由服务端保存。已投递的信件跳过入场动作。onComplete 是当前 Home 会话的表现，重登不补播。不要在表现中实现扣款、物品发放或完成判定。

| 场景动作 | 参数与约束 |
| --- | --- |
| SpawnActor | 显示已加载的访客并放到目标点，不注册战斗单位 |
| FlyTo | 访客骑乘，参数见下例，等下鞍结束再继续 |
| MoveTo | 访客按 speed 走向启动时的目标位置，复用网格寻路 |
| PlayAnimation | 访客 animation 状态，seconds 秒后恢复待机 |
| PlayBubble | text 为文案或语言键，优先 facilityId 指定的 NPC，其次访客，默认村长 |
| PlayDialogue | dialogue 为非空的 speaker、text 对象数组，等待玩家关闭 |
| PlayEffect | prefab 为特效预制路径，seconds 秒后归还对象池 |
| DeliverItem | 从访客或 facilityId 飞向目标，itemId 需有对应交付图标，仅表现 |
| Wait | seconds 指定等待时间 |

actor 指向提供模型的访客任务，默认继承 visitorTaskId。target 取 Master、Facility（facilityId）或 Point（x、z），特效还可取 Visitor。每次只展示一名剧情访客。飞行与移动使用的访客模型来自已配置的 RescueHero 或 ReceiveFreeHero。播放动画、特效前核对控制器和资源。气泡和交付可加 seconds 指定下一动作前的等待时间。

示例取自访客 62022。以 stationId 对应设施的朝向向后偏移 behind 出发。seconds 包含接近和降落，盘旋每圈另计 orbitSeconds。orbitCount 为 0 可直降。下鞍后骑手和坐骑分离，returnToStation 为 false 时坐骑离场。坐骑使用现有鞍座和 WingA、WingB 翼根约定，骑手需兼容当前人形骨骼。

```json
{
  "visitorTaskId": 59019,
  "onEnter": [
    {
      "action": "FlyTo", "target": "Master", "stationId": 4,
      "prefab": "Assets/Data/Prefabs/CourierGryphon.prefab",
      "height": 5.5, "behind": 4, "seconds": 3.8, "approachRatio": 0.68,
      "orbitCount": 1, "orbitSeconds": 3.2, "orbitRadius": 2.4,
      "orbitHeight": 3.135, "bankAngle": 20, "landingRadius": 1.65,
      "dismountDistance": 1.12, "dismountSeconds": 0.48, "jumpHeight": 0.34,
      "wingRate": 11, "wingAngle": 34, "returnToStation": true, "returnSeconds": 2.8
    },
    {"action": "PlayBubble", "text": "村长，我来支援你了！"}
  ]
}
```

采购任务 65110 使用另一组合，先让旅店老板提示，再等待 3 秒出发。信件是否面交仍遵守 deliveryRadius、mailboxOnly 和实际位置。导出后执行 python migration/modules/task-system/verify.py 检查配置。

```json
{"onEnter":[{"action":"PlayBubble","facilityId":1,"text":"没有食物了！得赶快通知村长。"},{"action":"Wait","seconds":3}]}
```

### 巡视空档随机委托

- propTaskDirector 用 Errand 标记候选委托。只有任务栏为空或当前步骤的 TaskType 为 Idle 时才评估。同一次检查已经派了正式任务或固定巡防时不再抽取。先应用 Condition、CooldownMinutes（游戏分钟）、DailyLimit，再从合格项中等概率选一条。有其它选择时避开最近一次委托。没有合适目标时保留原有等待提示。
- 将所有步骤按执行顺序写进 propTask 的 TaskChapter。首步挂导演规则，多步委托用首步 followUps 列出所有后续步骤，每一步 openAfter 都填首步 ID。整条链同一时间只发一次。主线及紧急提醒优先，未完成的委托保留进度，下一次空档恢复。重复发单会重置这条链及其旧信件。不要复用主线的任务 ID 或信件 ID。
- 示例见第 5 组。65301 采宁神花，65302 实砍两份木材，65303 和 65304 分别守水井与旅店，65310 至 65312 为医师采药制药，65320 至 65322 为旅店买鱼并交付。森林剩余可采量不足时不派砍树，厨房正在生产时不派同类备货。首日固定战斗 59050、16 点备柴与夜间值班规则保留。

## 任务分类、打断与恢复

propTask 的 K 列 TaskType 必填，区分 Main 主线、Branch 支线、Daily 日常、Commission 委托、Emergency 紧急和 Idle 空闲。Condition 决定执行行为，propTaskDirector 的 Mode 决定派发方式。优先级由 Priority 和 Interrupt 控制，单独改成 Emergency 不会强制抢占。相同优先级按章节顺序选择。

巡视村庄 59025 保留 WaitForPeriod，接待顾客 65200 保留 ServeCustomers。两者都归 Idle。只有前台为空或分类为 Idle 时，导演表达式 idle 才成立。Parameters 内不再配置 idle。Errand 及其后续步骤仅在空档接管任务栏，紧急任务和主线结束后重新选出可继续的步骤。

TaskEntity.GetStatus 对未开放步骤返回 Locked，对可调度但未选中的步骤返回 Available。前台按目标进度显示 Active 或 Ready，领取后为 Claimed。NPC 休息或已执行的步骤被打断时显示 Suspended。恢复时重新计算前台，保留任务进度、交付材料和领取记录，不恢复之前的自动寻路。存档版本 34 的 task_run 只补充被打断和失败的记录，新一轮派发时清理旧记录。

单步骤 Errand 可以在 Parameters 配置 failCondition，使用导演条件表达式。例如限时采集可用 hour >= 16 并在派发条件中限定 hour < 16。条件为真时不会新发该委托，已发且未达标的任务进入 Failed，不能领奖。条件解除后需重新满足冷却和次数限制才能重发。默认不配置失败条件，不让现有任务因时间到或战斗打断而失败。

## 自由伐木

村长脱战后可在任意有库存、未被占用的采伐树旁点击「砍伐」。Logging 的 sites、reach、swings、secondsPerSwing 继续提供树位、站位半径和每份木材的动作周期。站位与树干两侧均可交互，客户端和本地服务器共用 Point.InReach。任务参数 allowLogging 保留给导演评估伐木任务，日常伐木不依赖该任务或伐木场的解锁状态。

一次点击持续砍伐，耗尽后自动寻找下一处可达空闲树位。入战暂停，脱战继续。摇杆移动或点击任务栏取消连续采伐。普通任务进度刷新不打断。配置 guide 为 Tree 只负责前往树旁，首次开工仍需点击砍伐按钮。

## 熄火夜袭

将可选的 `nightSiege` 放到 propTask 中绑定为 `Hearth` 的任务 Parameters。导演根据 Home 逻辑时钟和已确认的火堆燃料独立判断。它与任务栏的点火提醒并行，不占前台任务，也不依赖首次点火领奖。移除该参数可关闭后续夜袭。

```json
{
  "nightSiege": {
    "raidGroupId": 14,
    "intervalMinutes": 180,
    "maxAlive": 4,
    "raidHealthPercent": 80,
    "raidAttackPercent": 60,
    "recoveryMinutes": 90,
    "retreatOnDefeat": true
  }
}
```

- 夜间按世界时间配置从 nightStartHour 到次日 dayStartHour。未点火、燃料耗尽或火堆被毁均可触发。首次满足条件即派兵。后续波次按上一次成功派兵的游戏分钟计时。点火或天亮停止增援，存活怪物继续进攻。
- propWorldSpawn 决定每波人数、角色池、阵营、出生点和目标。仅在整波可容纳时派兵，数量不足或出生点暂时不可用时下一个游戏分钟重试。maxAlive 在派兵时统计全场存活怪物。旧档超额夜袭按角色 ID 升序保留至上限，保留剧情怪与普通怪。攻血百分比相对于各自模板，普通怪物及守卫任务不受倍率影响。
- 嘲讽与仇恨优先，随后在存活的守城英雄和侦测范围内的村长之间选择最近的角色，没有目标后进攻建筑。治疗中的角色不作为远距离追击目标。最后一座可攻击建筑被毁后，夜袭幸存者撤场，不产生击杀收益，不清除普通波次。本夜抢修建筑不会立即再刷。
- recoveryMinutes 是清掉最后一只夜袭怪后的最短休整时间。与派兵间隔取较晚时间。retreatOnDefeat 开启时，村长与在场英雄全部阵亡会让夜袭怪无奖励撤离，下一次增援至少等到次日黎明和休整期结束。剧情防守独立结算。
- propWorldEvent 可使用 `GetEnemyCount() == 0 && CanReceiveRaid()`，要求场上无活怪、有存活守军且已过增援冷却。比如将 intervalMinutes 改为 240、recoveryMinutes 改为 120，即可配置每 4 游戏小时至多一波、清场后至少休息 2 游戏小时。
- 存档第 38 版在 world_clock 保存 next_siege_minute，在 world_monsters 保存 night_raider。重登按原角色模板恢复强化和当前血量，不补发离线波次。

## 库存满足采购与当面对话

- PurchaseItem 使用 Rewards 中的物品 ID 和数量作为需求。自动领取的采购步骤进入当前目标时，本地服务端核对 master_resources。所有需求满足才标为完成，不扣金币、不消耗物品、不重复发放采购奖励。旅店和医院的生产库存不计入背包。缺货保留商店流程，后续交付仍需玩家确认。
- 检查范围包括已到达但因商人休息暂时搁置的采购步骤。导演仍负责决定哪些步骤已开放。登录、任务推进、派发或拾取掉落后重新核对。验证 59029、59040 的宁神花和 59010 的小鱼时，分别测试零库存、刚好足够、重复登录以及前置任务未完成。
- FinishTalk 中与队员当面交谈时，将 senderRecruitId 配为雇佣任务 ID，guideRadius 配为交谈半径，单位为 Unity 世界单位。59032、62027 使用 59006 和 3。点击前往按说话人的实时位置引导。队员必须活着、在场、与村长在同一镜头内，且两人之间没有寻路阻挡。离开交谈范围时保留未触发的对话。
- 设施对话配置 facilityId，沿用设施交互半径和 NPC 出勤规则。59035 使用医院 2，59047 使用旅店 1。救援对话优先使用 rescueTaskId 对应的受伤角色。旁白无需配置说话人。

## 建设任务如何配置

1. 先在 Task 确认本关已有正式 Expedition。用 materialId 指定专件，在 Rewards 中列一次。配置 buildFor 指向设施，monsterCargo 写名称，cargoIcon 写 Sprite 的资源路径。保留原有营业物资奖励。序章的 DefendVillage 使用 buildParts 列出同一战可以追回的多件物资，Rewards 给出数量，raidRetry 用于尚无复活服务的首战。
2. 两关连续出征时，第一步的 nextExpedition 指向相邻关的任务。两步应使用同章、同站点和兼容的编队限制。后一步的 openAfter 指向前一步。两步的 cargoProgress 分别描述进度和返村目标。对话可用 focusSeconds 让镜头短暂移到 facilityId 的场景位置。
3. 设施的 UnlockTask 对应首次施工任务。把每个专件和金币写入 costs。RepairFacility 的木材写 repairWood，留空时沿用全局维修数。UnlockFacility 的木材直接写 costs。shortageGuide 为 Tree 时，短缺木材会指向林地。两种建造都要校验来源关领取记录、库存和到场距离。
4. 在 TaskChapter 排好顺序，邮件与 followUps 配成一组。每个材料任务都要用 skipIf 指向本设施的解锁任务。新导演规则取未使用过的编号，接在上一阶段完成后，核对发件人、开业状态和守卫目标。商户补给使用独立任务，不要在其 Rewards 中放首次建设部件。
5. [首单与六处建设任务](../village-orders/README.md)包含实际编号。[配置脚本](../../../tools/building-unlocks/configure.mjs)用于本次迁移与校验。日后调数直接维护工作簿，避免重复覆盖业务人员手改内容。

## 伐木场订单与工人入库

- 参考第 4 章 62012 的一次性 Day 派发、followUps 和各步 openAfter。规则 32 使用首次远征完成、村长存活和无敌人三个条件。规则 51–60、33 按[设施解锁顺序](../village-orders/README.md)检查任务及设施，openAfter 同时约束旧档已派发的后继。该订单使用优先级 10，夜间补给与紧急防御仍可插队。
- 顾客投递型 Day 任务复用 CollectMail 的 customerId 与 letterId。导演条件满足时记录来访并启动 Arriving，task_dispatch 防止重复来访。商人走到邮箱后提交匹配 serial 的 PostOrder，服务器在一笔事务内写入邮件、转入 Waiting、派发任务及 followUps，并回传任务快照。不要把当前收信任务当作顾客出发条件。已到信的旧档继续收信，在途旧档收回未到信的收信提示，保留原来访。普通 NPC 投信与常规木材交易保持原流程。
- 户外交付可配 outdoor=true（62016）。保留建筑点位和距离校验，允许工坊修复前使用堆场。显式 requiredFacilityId 仍然有效。StockOrder 的缺料指引按 costs 中的木材数量计算。businessAfter 单独约束其他商铺的顾客，避免提前开放首单时改变后期营业进度。
- WorkerDelivery 按 facilityId、materialId 匹配工人实际入库的资源，Target 为累计份数。62028 需要伐木场 11 入库木材 70002 一份。沿用已提交检查点的工作周期差额，同步进度和领取状态。当前接入伐木工，每种新增生产来源需在其结算事务中调用 RecordWorkerDelivery。手动采集、购买、库存余额均不计入。
- 62029 复用 DefendVillage 和 raidBuildingId。变更袭击对象时核对 propFacility 的 BuildingId 和 propBuilding。

## 雇佣接送（2026-12-29）

- 所有新雇佣共用狮鹫接送。TaskSystem 仅在服务端确认新合同后发出 hireTaskId。英雄通过 ReceiveFreeHero 的 freeHire 合同进入队列，工人通过 RecruitWorker 首次领取进入队列。读档恢复、重复回包、原地救援和治疗均不触发新雇佣。
- 工人在 propTask 中配置 facilityId 与 workerRole。LumberMill 参考 59018，落在堆场卸货格，沿用 reportSeconds 和 speech。GoldMine 参考 59017，落在采矿位。已有常驻角色的服务岗位使用对应建筑的 NPC 站位。新增独立工作模型时提供对应的工作落点和乘客模型，并在 pendingHires 出队后才启动工作。
- 复用章节内目标为 Master 的 FlyTo 动作和 stationId 配置。现用 62022 的狮鹫预制和航线，orbitCount 为 1。英雄落在村长附近，工人有固定工作地点。接送串行，前一只狮鹫返航后再接下一位。保持驿站航线可供预载。
- [隔离存档验证记录](../../../runs/20261229-migration-hire-flight/)覆盖伐木工、矿工、驿站英雄和重登。收银台任务仍关闭。
