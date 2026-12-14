# 第 1～10 章配置与消费者核查

[63 行矩阵](tasks.csv) 逐章读取 tbchaptertask.TaskId。位置从 1 起，原始依据列的数组下标从 0 起。章内前项、后继位置表示原始顺序，不能用作隐式领取门槛。关联功能列列出 tbfeatureunlock 对当前任务的原始引用，不代表非主线玩法已实现。章链可达只表示表中连边连续。矩阵内运行及重启是静态核查时的状态，正式结果和证据以本批独立台账为准。

## 核查方式

在产品根目录用 PowerShell 7 执行以下两个命令。只写本目录派生文件，不操作 Unity、数据库或玩家存档。

```pwsh
python -X utf8 tools/mainline-chapters-01-10/matrix/build_matrix.py
python -X utf8 tools/mainline-chapters-01-10/matrix/check_economy.py
```

- [build_matrix.py](build_matrix.py) 比对原表、任务规划 CSV、propTask.xlsx 和实际生成的 Task、TaskChapter、TaskGuide、TaskRewardDisplay、Language 等配置。核对 63 处顺序、源条件枚举值、参数、目标、奖励、NPC、建筑类型、引导根、时延、分支和第 10 章停止。tbtaskunlock 没有以这 63 项为派发目标的行，tbguidetrigger.Param 未直接引用这 63 个任务 ID。逐行业务判断来自 [inputs.csv](inputs.csv) 以及 MW-076 的 [消费者表](../../task-dialogue-guide-foundation/matrix/consumers.tsv)，不继承旧验收状态。文件哈希见 [sources.json](sources.json)。
- [guides.csv](guides.csv) 按主线直接入口展开成功及失败边，记录原动作参数、正式表达式、等待和保存，既有目标类别沿用 MW-076 的 targets.csv 索引。矩阵动作按遍历顺序列示，发生失败时只走对应分支。点击可用性、优先遮罩、不同分辨率和中断恢复须用实测判定。[dialogues.csv](dialogues.csv) 覆盖招募、主线 NPC 和任务完成引导直达对话。开场另看 propOpening.HomeOpening、OpeningRescue、OpeningDialogue。原 Guide 包及附图缺口见 [MW-076 原件核查](../../task-dialogue-guide-foundation/supplement/README.md)。3031001 的 hub_bg_28 为已有原图，3030001 和 3033001 的 hub_bg_29/30 是本批用户批准生成的差异，来源及哈希见 [附图记录](../illustrations/assets.json)。不把生成图标成恢复原件。
- [rewards.csv](rewards.csv) 记录本批 14 种物品的接收方式、图标和边框。脚本核文件存在、原 AutoUse 与 TaskSetting、英雄参数与 RecruitResult。空奖励只推进任务状态。任务物品由 HomeVillageEntity.Grant 在副本上应用，已有任务经济收据立即成功。30138 交给 RecruitEntity.ActivateReward，未拥有时激活 138，重复时按配置转片，结果展示独立确认。31127 是 127 的专属碎片，直接进库存。未验证真实收据前不宣称到账。
- [check_economy.py](check_economy.py) 读取原 tbbuilding、tbbuildinglevel、tbguildlevel、tbheroequip、tbhero、tbherostar、tbherocallpool、tbherocalllevel、tbbattlearea、tbbattle、tbadventurerandomevent、tbadventurerandomeventlevel 和导出结果，汇总 [economy.json](economy.json)。settlements 依次为等级、前置任务、前置首胜、费用、容量。formulas 依次为店、店级、阶、品质、槽、职业、英雄购买价、成本。battles 依次为关名、原场景名、显式房间路径、波数、波次引用且 FightModel 存在的怪物、原首奖。早期版本没有显式房间路径。readyHeroes 对照双就绪标记、战斗和装备表、入驻骨骼文件。文件存在不证明模型、动作、材质及特效实际正常。

## 派发、领取与旧档

原 TaskProxy.UpdateTask 接收服务器状态，UIMainView.OnClickTaskBtn 根据状态前往或按 Scene 领奖，UIChapterTaskView 查询章节任务并以 Popup 领取。产品采用同章整批派发，TaskEntity.Apply 只观察活跃任务，完成后保持待领。仅当前穿戴和上阵人数允许进行中回落。TradeEquipmentTimes 按 ConditionItems 的配方 ID 去重查询历史实售。ForgeAnyEquipment 的激活基线不套给累计制造或累计售出，本批没有该条件。60758、60979 同 60330、60437 为条件 91，原表无区域品质参数，按 [MW-072 已批准口径](../../development-tasks/NEXT-RANDOM-DUNGEON-SYSTEM-PLAN.md) 读取历史随机副本胜场。60758 导航确实指向 201002，另需真实绿场取证。60974 和 60753 同为历史常规招募累计 6 次，免费招募和任务奖励不递增。

原 GuideStoryController.Story3_2、NewHeroPageClose，StoryManager.Story1～4、CreateCallBubble，UIHornAnimationView.PlayStage1/3 可追溯 60003、60004、60112、60113、60114、60218 的自动领取。其余 57 项要求手领，空奖励也要检查状态。原 StoryManager.GetCurrentUnfinishedMainTaskID 在有待领任务时不返回未完任务，再按原数组选首个进行中。BuildingInteractiveModule.SetByBuildingData、TriggerSetEntranceBubble、TriggerEnterBuilding 先处理未修的操作气泡，修复后按建筑类型与当前任务启动对话，末行回调 RequestTaskFinishTalk。产品两店应在 60972 开放后修复，RecruitEntity.FindStep 核首项、配置前置与等级，Execute 核活动任务、完成收据和建筑等级，RecruitSystem.ReportProgress 回放业务结果。关闭、退回和未完成对话不得新增完成收据。60329→60432 的铁匠同属本次回归面。

TaskCollectionEntity.OpenChapter 检查当前章全领及原数组去重。保留 TaskSetting 中 60756 和五个代表 ID 供迁移识别，DispatchCapabilities 在有正式后继时拒绝再派。读档的 RestoreSnapshot 按原 ID 恢复状态、进度、基线、carry，OpenChapter 沿正式后继原位保留合法的既有代表实例。TaskSystem 启动和领奖都调用 AdvanceCompletedChapter。已真实到账但状态未确认时按村庄收据 ReconcileRewards。60972 是数组第一项，已完成待领奖项按原机制优先展示。第 10 章 NextChapterID 为 0 且不含 60756，不派发下一章及旧代表。以上是代码路径，不能代替同一真实档的重启和迁移测试。

## 自然经济与风险

- **开局和建筑。** 医院、旅店各 280 金，60101 后交易行 6001 宁神花 30 金、6006 小鱼 10 金、6011 铜锭 10 金。治疗和用餐收入要先发生真实服务与领取。村庄 2 需 60220 已领及 1100 金，村庄 3 需 101003 通关及 3000 金，村庄 4 需 101004 通关及 3000 金，对应容量 6、7、9。60543 集结未通关不满足 60651，60756 手领给 3000 金足够支付 60972。101004 首胜的 83003 用于区域 1 升级，60756 领取才满足探索升级门槛。三店每次修复或升 2 各扣 1100 金，升 2 均需 101004。第 7 章开始只计铁匠升级、两侧店修复和升级共 5500 金，尚未计制造、采购和经营。
- **武器、防具、首饰。** 14 个低阶配方均不需图纸。白装每件 12 铜锭、对应专材 5 和 67 金，英雄交易价 113。绿装每件 18 铜锭、对应专材 8 和 67 金，交易价 185。每槽 5 件绿装合计 270 铜锭、专材各 40 和 1005 金。60980 要 3 件绿武，共 24 兽爪，60860 和 60861 共给 14，至少 10 须另取。61082 再给 8，五件合计差 18。61088 给 16 冰刺剑饰，60979 给 16 熔火护甲片，各差 24。白防具与白饰品各需 5 轻羽毛和 5 蛛魔之眼。计数按阶和品质下限、对应槽位去重，因此更高品质可满足白品人数，实际白装仍须覆盖。反复分解只能收回部分材料，不能把回收算作无限补给。武器限职业，需买家本人有钱包余额，不能用玩家金币代付。历史 138 以两次战斗净收入 51+71 支付 113 的依据见 [MW-031 旧报告](../../dungeon-tax-batch/acceptance/REPORT.md)，本批须重新对账。
- **材料与持续收入。** 201001、201002 为区域 1 当前可用的普通和绿色事件，探索等级 1/2 的品质权重为 100:0 和 20:80。每次消耗 83008×1，容量 20，未满每 3600 秒恢复 1，100 钻可购 1，日限 10。60432 后真实探索补位，另有日历自动补位，付券搜索不是唯一来源。FightMaterialDrops.Freeze/Assign 按实际胜路精英击杀及通关附加抽取发到英雄，普通给 76001～76004，绿色给 76001、76005～76007，权重分别均为 10000、3333、3333、3333。胜利额外抽取普通 3、绿色 1，按单件计。先等英雄回城实际交税，再在 60020 手领物资。事件本身另手领 20 钻+500 金或 40 钻+1000 金。需核同一场次的两套收据。未假定固定出货率或能即时刷够。随机、恢复和真实推进耗时未验。
- **哨子与招募。** 60975 前正常流程可得 23 个 81001。101001/101002 首胜各 3，60218/60325 各 1，60540/60543/60651/60644/60869 各 3。未把 60981 和 61194 的后置奖励用于解本题。前三次新手各 1 哨得到 139、143、127，与 125、129、133 合计 6 人。动态招募可用 1 倍同池首抽 1 哨，再各 80 钻续抽两次，60325 给 300 钻。每次操作只记 1 次，至 60753 共 6 次累计，领 30138，60974 可沿用该次数。60974 给 31127×20，HomeVillageEntity.CommitHero 按原星 1 的 HeroStar 2001 扣 15，未预先升星时可升 127 至 2 星。HeroProgressFor 看当前部署英雄相对初始星级之和，未部署者升星后须上阵再核。
- **第八人。** 开工时双就绪的八人中，前述七人之外只有 145，初始招募等级池 4 权重为零，需动态经验 10 后池 4 才有 300/10000，且九人均分。137、141 属初始权重 7800/10000 的池 1，另外三位已归属。导出 5 已核对两人双就绪标记、资源路径和配置，合计 10 人，运行资格仍待实测。正常操作可先查看候选，保留至少 1 哨和 160 钻，等候选中出现可上阵的新英雄后在有效期内按 1 倍抽完同组。候选不重复，第一抽结果仍随机。免费主动刷新每日 3 次，自动刷新 1800 秒且每日最多 10 次，付费刷新 50 钻，原规则没有有限次必出承诺。双就绪情况以本次 economy.json 为准。
- **耗尽风险。** 号角 83008、狮鹫哨 81001、急召哨 83010 分属不同入口。集市商品 405 受 61431 限制，金币店 411 在村庄 4 的 Goods 内但 ShopEntity.IsUnlocked 仍要等级 5，升 5 需 102002，超出本批。抽完、放弃或过期换池后，首抽不能仅用钻石。没有发现本批可反复补发 81001 的合法途径。如果所有哨子耗尽、新池待首抽且还没有第八名可上阵英雄，就有卡死风险。刷新不产生哨子，不能以幸运候选、挂机或改概率消除此风险。该项属于 MW-070/071 招募及资源、MW-075 商品门槛和 MW-054 自然经济的联合验证。未据此改动正式规则。

## 第 11～14 章前置，未实施

按原数组为 5、5、9、14 项。第 11 章需累计招募 9/15、101006/101007 集结与顺序前置胜利、首充真实页面 61201。第 12 章需 9 人三槽分别达标、101008 首胜供 83003、区域 1 探索等级 3。第 13 章需确认 201003 蓝色副本的怪物、材料和消费者，三店均以 101008 为 3 级门槛，各扣 1100，蓝品真实成交、101009 集结及税金。第 14 章需每日任务页面 61431 和其后集市免费商品 401、累计招募 18、蓝品三槽各 3 人、七日签到与成长试炼真实领奖、101010～101012、切换区域 2 及 61428 后旅店医院 11 级。未把后续独立系统视为当前 63 项必需功能。
