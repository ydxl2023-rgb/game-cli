# 主线英雄成长机制与产品差异

以 b115e9a5 的村落事务、招募和战斗为基础。配置和页面来源为产品目录下已有的 HotUpdate 反编译代码、表和资源。服务端未包含在本地资料中。运行结果和未验项见[整批台账](ROUNDS.md)。

## 配置与装配

- 2026-12-13 在 GameCLI 根运行 python skills/oathx/references/development/index_sources.py，得到 stale、559 个文件。变化包括 CharacterSystem、CommonText、HomeEvents、Shop 及 Editor 工具，未刷新全局基线。复核 development 的 CharacterSystem.OnActive、GamePlugin 配置装配和目标 XEntityManager.QueryEntity、UISystem.OpenWidget、TryGetWidget、CloseWidget(Type[])。沿用配置自动发现、具名订阅、会话清理和 Widget 生存期。旧参考中重复检查激活状态和订阅匿名回调的写法按现行约定调整。
- 沿用目标 HomeSystem 的 HomeEntryRequested 与 HomeFacilityPresentationChanged，HomeSystem.Hero 负责页面编排，HeroCard 读取快照，UIHero 绑定 VM，ReqHeroDeploy 交由现有 BattleSystem，装备导航交给 BlacksmithOpenRequested。Home 关闭时取消未完成的打开并释放页面。未创建第二份英雄集合或村落存档。
- 源表按原数字 ID。运行 python tools/hero-system/build_growth.py 生成 propHero.xlsx，并为缺少投影的英雄补 RecruitHero 非招募行。ActorID 和 TaskID 为零，不生成场景居民、不参加任务池；初始钱包为零，首次拥有时使用与原奖励英雄相同的 100% 初始生命。既有行保持不变。build_battle_growth.py --apply 补 propFight.xlsx。UI 文案和资源生成见[页面说明](UI.md)。
- 正式导出运行 tools/town/export-scene-config.ps1，使用产品 e2cs，原有招募校验保留历史行、原池顺序与权重校验并增加新行约束。导出过程生成 LanguageConfig 和 propLanguage.xlsx。只在未安装 .NET 8 的本机导出进程使用 DOTNET_ROLL_FORWARD=Major。

## 原方法到产品提交点

|原方法与输入|产品处理与提交点|差异与证据入口|
|---|---|---|
|HeroData.SetData、UpdateExp、UpdateLv、GetLevelExp，LevelCfgId 和 StarCfgId|HeroEntity.InitializeGrowth 在旧档恢复、Commit 前补缺失归属。旧人沿用 BaseLevel 和 InitStar，新人读取村落 HeroInitLevel 并受 HeroMaxLevel、MaxLevel 约束。HeroCard 以当前累计阈值减前一行展示区间|没有额外发经验或手动购买等级。新人高起始等级记录前一级累计下界。旧档已有实际生命仅封顶，零生命保持死亡。参见 natural、paid、pending|
|HeroProxy.CanCompose、Compose，UIHeroDetailFragCom.Refresh，tbhero.ChipID、UnlockChip|HomeVillageEntity.ComposeHero 检查未拥有及专属片，在同一次 Commit 写归属、成长、成本及 id:0 收据。可合成卡直接操作，详情也可操作|沿用 recruit.heroes 唯一归属集合，合成不计普通招募，不改变旧 pending。参见 boundary|
|HeroProxy.CanUpStar、UpStar，UIHeroDetailStarCom.RefreshFragmentBar、OnClickStarUpBtn，tbherostar.CostValue|UIHero 比较当前与下一星技能。HomeVillageEntity.UpgradeHero 检查归属、预期星级、上限、配置、余额和收据。先专属，明确勾选后对应 GeneralFragment 按 1 比 1 补差。一次性提交后才按 HomeVillageChanged 刷新和展示结果|扣减顺序为用户批准规则。取消只清预览。收据键为英雄与原星级，保存目标星级及两种实扣量。参见 natural、boundary、replace|
|HeroData.GetAttribute、HeroProxy.GetSkillUnlockStar、GetHeroStarAndTier|等级、星级、装备及技能在捕获时合并。新战斗冻结实际版本，旧报告沿冻结输入|见[战斗机制](BATTLE.md)与 [UI 投影](UI.md)|
|HeroProxy.RequestCallHero、UpdateCallPool，tbherocallpool、tbherocalllevel、tbglobal、tbitem|RecruitEntity.Call 维持六人缺员优先、三人池、原权重与随机流。已有激活奖励继续 RecruitEntity.ActivateReward。任务奖励中的 30138 为激活物，31127 为碎片|不把预览池当随机池，不推断动态抽卡、刷新、折扣、保底或新掉落。免费领取沿原村落与 recruit.completed，普通招募仅成功后递增。参见 natural、pending、tasks|
|tbtask 的 ReceiveFreeHero、TotalHeroRecruitmentCount、HeroRecruitmentCount、AssembleHeroUpStar|免费领取按原 Param1 与领取收据，累计读 regularCount。相对次数只在该任务 Active 时随 Call 写 taskCalls，重登不回放旧次数。升星条件观察当前部署英雄超出 InitStar 的星数，原主线目标为 1。VillageTaskObservations 发绝对值，TaskEntity.Apply 校验参数和状态|实际 HotUpdate 找不到计划所指 IsTaskCompleted；PlayerProxy.IsMeetCondition 只覆盖解锁条件。此处按用户确认和任务表实现本地观察，未伪称恢复服务器逻辑。15 行参数和行为见 hero_audit.py、tasks|

## 证据边界

完整检查点只用于独立验收输入。隔离构造的高星、通用材料、任务激活和出战阵容不代表自然解锁。正式用户档以每轮启动时最新 typed 和完整原生 namespace 双镜像为准。媒体、备份、开发编译和运行原始输出留在 client/Library；不随代码归档。代码静态检查不能识别反射、所有条件编译路径或实际 UI 绑定。

## 首轮后的集中修复依据

- 原 UIHeroAttrDetailView.OnShow、RefreshAttrs 和 AttrToStr 依次读取 tbglobal 的 HeroBaseAttrArray、HeroAdditiveAttrArray、HeroSpecialAttrArray。HeroStat 表保留原 TotalAttribute ID、原组序和组内顺序，14 + 8 + 26 项。显示名、说明经语言表读取，图标只使用实际存在的四个引用。HeroStat.Capture 读取等级属性及本星行的攻击、生命、护甲加成，核心三项沿用同一已计装备的结果。没有对应输入的项按原 HeroData.GetAttribute 返回 0。百分比值以 100 为单位，整百分比无小数，非整百分比一位小数。没有新增属性来源或改变战斗算法。
- 原 UIHeroMainView.OnClickPage 在 DeployHeroPage 实际打开后关闭原列表。BattleSystem.OnDeploymentOpened 成功后发送 ReqHeroClose，HomeSystem 负责关闭列表和解除覆盖，加载尚未成功时继续保留原页面。
- 品质 3 原引用为 Background/hero_bg_3。本地 wxecf0e106809a477d/resources.csv、提取目录及 miniwow_resources.resource_search 只有品质 1、2、4 的同类背景。用户于 2026-12-13 指定自行生成，使用已有 2 与 4 背景作为构图参考，生成暮色露台、金色站台和城堡远景，原图直接保存为 Assets/Data/Widgets/Hero/Images/hero_bg_3.png，哈希与生成来源见 ui/hero-assets.json。导入时保留画面比例。该图是项目新增美术。
- 138 复用已导入 FirstBattle 骨骼。145 使用原 hero_20045.atlas.txt、PNG 和 skel.bytes，由 MiniwowTownSetup.ImportSkeleton 创建 Unity 资源；未因此新增战斗模型、扩展普通池或开放新渠道。128 的原骨骼不在本地包中，沿用其原 BodyIcon 作静态角色展示。英雄页资源范围和动作差异见 UI.md。
