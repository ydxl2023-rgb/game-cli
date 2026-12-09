# 世界时间事件

状态：self-tested。用户批准基于世界日历的通用事件机制，刷怪为第一个事件动作。

## 配置

源表 `config/propWorldEvent.xlsx`，生成 `Excel.worldEventConfig`。

- ID / WorldId：稳定事件编号及所属世界；Home对应fightId=1。
- Year / Month / Day：指定日期，0不限。Month为1–12，Day受CONST_HOME_RUNTIME.daysPerMonth约束。
- Season：0不限，1春、2夏、3秋、4冬；与年月日同时填写时取交集。
- Hour / Minute：0–23、0–59，始终表示精确时刻，不使用0表示不限。
- Repeat：0一次，1每日，2每月，3每年。每日Day必须0；每月必须指定Day且Month=0；每年必须指定Month/Day。日期与季节冲突拒绝。
- Condition：现有定点表达式库的纯查询，可空；可使用year/month/day/hour/minute/season以及GetEnemyCount()。
- Action / Args：显式注册的方法名及参数表达式；当前实现SpawnGroup，示例Action=SpawnGroup、Args=1。纯条件禁止调用修改状态的方法。

源表 `config/propWorldSpawn.xlsx`，生成 `Excel.worldSpawnConfig`：ID、CharacterIds（角色候选列表）、Count、CampId、X、Z、Spacing。当前位置沿X轴按Spacing排列，导航不可行走时整组拒绝，不把角色塞入建筑中。当前组1从原作21001战士、22001法师、23001牧师、24001盗贼、25001猎人中抽取3人，阵营2，(-16,10)、间距2。此敌方角色的原模型、装备和动作资源已在Data目录；没有新增美术替代。

当前每日06:30且GetEnemyCount()<6时生成组1（用户要求加快测试，已从20:00调整）。新世界06:00起步、8现实分钟/天时，首次约10现实秒触发；已有存档保留时间，等待下一次匹配06:30，不重置玩家进度。条件为存活敌方数量检查，不是通用人口硬上限。怪物目前可受现有效果器影响；本次未实现主动追击/攻击行为树或完整入侵胜负。

导表前运行 `runs/20261209-world-events/config/validate.py` 检查源表，再通过现有e2cs导出；不能手改生成C#或bytes。新增动作需在WorldEventUtility注册固定签名，并扩展配置校验目录，不允许配置任意反射调用。

## 调度与分层

WorldEventScheduler属于Battle，无Unity引用。按下次触发分钟和ID排序；每次推进仅检查到期项，寻找下一日期最多检查13个月候选，远期年份直接跳转。相同分钟按ID执行，条件失败也消费这次发生；一次性事件条件失败不会再试。构造时排除当前分钟，恢复后不会重放已处理事件。跨越多分钟按发生顺序处理全部到期项。暂停不推进，无离线时间补算。

HomeVirtualWorld在固定逻辑帧推进日历后执行事件，注册工厂并创建实际XActor。条件/动作运行在同一逻辑层，表达式参数使用定点数。配置表解析、Entity属性初始化只在世界装配边界进行。

Spawn帧命令携带actorType。HomeDisplayWorld在进入Ready前预载敌方外观模板，收到Spawn才克隆ActorShape；模型/动画加载完成时间不参与逻辑决策。克隆拥有自己的动画控制器和去事件动画副本；关闭释放实例、模板和原有Home资源。没有让Battle反向查询Unity模型。

## 存档

同一快照包含世界ID、elapsedSeconds.Raw、刷怪随机状态spawnRandomState、各事件lastMinute/completed、存活怪物身份/角色/阵营/位置Raw/HP Raw。SQL schema5新增world_clock、world_events、world_monsters，在单事务内写入，登录全量MasterData返回。通过生成Rpc.SaveWorld→XLocalSession→LocalServer→DataBaseService保存；常驻MasterSystem仅在成功回复后更新MasterEntity，复制嵌套数据避免协议对象别名。

每个游戏整点、事件消费后的完整逻辑帧、正常离开Home时保存，避免每帧SQL。当前8分钟/天对应约20现实秒自动保存一次；异常终止可能回退到最后快照。未保存战斗中的Buff、弹道、技能执行或随机数状态，因此不是完整中途战斗恢复。后续接入远端时必须由权威逻辑验证世界进度，不能信任客户端提交的快照。

## 沿用依据与差异

- WorldClock / HomeVirtualWorld.PublishTime：沿用固定步长与帧快照，新增排序事件调度，不另起Unity时间。
- UnitEntity.CreateProperties、HeroEntity.GetAvatar：复用单位属性规则和装备外观解析；怪物不能使用HeroEntity构造（原Type128被英雄校验拒绝），使用轻量UnitEntity子类初始化属性。
- VirtualWorld.CreateActor / ActorShapeFactory.LoadAsync：沿用Actor注册、关系和资源加载，增加动态Spawn类型及预载克隆。
- LocalServer.StudySkill / DataBaseService事务：沿用生成RPC入口和提交后回复；世界快照作为一个事务保存，不绕过LocalServer访问SQL。

证据目录：runs/20261209-world-events。核心调度及存储规则测试已通过；Unity真实登录验证：20:00实际创建3个可见Actor、次日重复至6人、数量条件跳过并消费记录、关闭并重开数据库后时间/事件/6人恢复且不重复，全部PASS ALL。截图已检查。正式verify code与verify architecture均passed；变更代码0 error，CopyWorld的null表示新玩家尚无快照，为明确可选输入。架构检查为无Unity程序集的源码符号分析，反射/生成代码等限制保留在报告。独立审查修复初始化失败期间保存、准备协程异常传播及inactive模板子Animator查找问题。临时Unity测试脚本已归档移除。未做Player构建或远端联机验收。


## 多职业随机刷怪

WorldSpawnRandom为Battle内独立xorshift32序列，与效果器使用相同整数算法但不共享随机状态。首次种子取稳定world/fight ID（0归一为1），后续严格恢复checkpoint.spawnRandomState；相同种子和输入可复现，不依赖Unity.Random或系统时间。每批采用部分Fisher-Yates无放回抽取，不重复职业；当数量超过候选池大小时耗尽池后再开始一轮。所有点的导航校验通过且世界Running时才抽取，条件跳过/阻挡拒绝不消耗随机数。

propWorldSpawn.CharacterIds为List<int>，校验非空、正整数、无重复和角色引用；每种候选分别从原UnitEntity规则解析属性并注册工厂。显示层预载完整候选池，各职业仍使用自己的装备覆盖控制器和持武器状态。已有存活怪物保留原characterId，不因候选池随机化被改职业。

SQL schema6在world_clock增加spawn_random_state，旧schema5保留时间/事件/角色并以0表示尚无随机状态；随机状态与同帧怪物列表一起提交。新状态经过uint→SQL Int64保存，读取检查范围。相同种子的新世界首批可相同，后续每批继续序列；这是帧同步所需的可复现随机，不是轮流安排固定职业。

本次只随机职业，出生点、数量、06:30时间以及存活敌人数条件保持。配置可增减候选角色（需对应资源和属性）；不提供权重或等级随机。


随机刷怪验收：核心抽样/恢复测试与14项SQL升级/回滚检查通过，Unity自然推进06:30首批为25001/23001/22001，跨日与重新登录继续序列一致，8批实际覆盖五职业装备表现PASS ALL。正式verify code/architecture passed，架构工具静态限制仍适用。证据runs/20261209-random-spawn；临时Unity探针已移除，未做Player构建。
