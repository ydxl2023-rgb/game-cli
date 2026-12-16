# 圣印塔正式配置

产品目录下运行。先验数据库和工作区状态由系统集成人统一记录。生成和检查命令如下，正式导出和 Unity 操作由唯一操作者串行执行。

```powershell
python -X utf8 tools/tower-system/config/tower.py --dry-run
python -X utf8 tools/tower-system/config/tower.py --build
$env:DOTNET_ROLL_FORWARD = 'Major'
pwsh.exe -File tools/town/export-scene-config.ps1
python -X utf8 tools/tower-system/config/tower.py --verify client/Library/SceneConfigExport/output --installed
```

`--build` 重建 propTower.xlsx，并增量核对 propCommonText、propFunctionSystem。只追加缺少的行，键冲突拒绝写入对应表。本次使用项目竞技场的离线 Python 源表生成方式进行预检和写入，没有用 UnityCLI Excel 接口逐行编辑。章节和战斗表变更另由各自生成器处理。全局脚本在复制到 Assets 前运行 `--verify`，按原表逐行核对 8 张表、语言回查、生成字段、配置激活行和战斗引用。安装后选项再比对客户端中的 8 个 C# 和 8 个 bytes 及 47 个物品图标路径。文本经 e2cs 转成语言键，界面读取 Name 需按项目机制解语言。

## 依据

- 漂移检查 index_sources.py 返回 stale，files 559，未刷新。复核 development 与 Miniwow 的 GamePlugin.ReadConfigFiles、TryGetExcelFields。使用 cfgBundle 的 TextAsset、IConfigData.GetName/GetData 和 public static readonly Excel 字段，Miniwow 拒绝重复表和缺表。工具沿用 e2cs.ExcelInfo.TryParseRowDataInfos 的三行表头和数字首列，LanguageUtils.ConvertLanguageText 生成语言。TowerSystem 沿用 ArenaSystem 同样的非启动、可激活项，数字 ID 10020。未更改框架与加载器。
- 原始数据在 research/config-study/tables。下列客户端方法来自 research/code-study/managed/decompiled/HotUpdate/Zombie，属于反编译静态证据。协议回执不能还原服务端随机源或判定公式。
- 2026-12-16 隔离检验目录为 client/Library/TowerSourceCheck/standalone。仅将 propTower、propFight、propCommonText、propFunctionSystem 送入现有 e2cs，另读已装的 HeroSkillMap、HeroGrowth。初次检验找不到敌人 166 等 24 个模型。战斗计划入表后重新隔离导出，全部引用通过。见 [隔离摘要](isolated.json)。这项检查未启动 Unity，未读取玩家存档。正式安装、实战、资源和手领记录由整体验收另列。

## 结构及差异

|配置|原始消费与本地处理|
|---|---|
|TowerSetting|tbplaymode ID 1 的 Dungeon 对应 tbfeatureunlock 1040，ChapterTask 61506，试炼预览 71064 至 71066。UIPlayModeView 显示当前层和钥匙。tblanguage.Dungeon_Info 明确挑战免费、禁止回打旧层、只能扫荡最新通关层。tbglobal.DungeonBattleNeedItem 每次扫荡 70047×1，DungeonBattleStamina 上限 10，每 3600 秒恢复 1，单次购买 70008×100 换 1，日限 10，DailyResetTime=0。UIDungeonKeyView.OnSecond 读取下一刷新毫秒时间，用 60000 换算分钟，最少显示 1。购买页在满额时仍按购买余次和货币检查。获批本地差异为初始化不补发，购买和奖励允许超额。|
|TowerFloor|1,410 层按 Layer 建立相邻链接，校验原表 ID 10001 至 11410 与原方法相邻 ID 契约。DungeonProxy.FinishDungeonBattle 追踪 ack.dungeonId-1，UIDungeonMainView.RefreshInfo 在待战配置不存在时显示上一层已完成。正式表尾 NextID=0 表示没有下一条配置，运行时另保留实际已通关 ID。UIDungeonDetailView.OnShow 无条件解引用 Reward，但全表该字段均空，展示应按主界面非空判断。全表 Functions 空、Condition 空。NextReward.ItemNum 是距离后续掉落的层数，最后 11 层无该提示。首通 1,372 层给 70008×10，另各 14 层给 50 或 100，末 10 层给 70043×5800。|
|TowerChapter|原 tbdungeonchapter 5 行各列 30 个 ID，仅覆盖 1 至 150 层。Scene 为 map_0/map_1，PointType 为 0、1、2、2、2。全 HotUpdate 搜索只发现表读取、解析定义，没有在 Zombie 业务目录找到 TbDungeonChapter 或 CfgDungeonChapter 消费者。UIDungeonMainView.OnInitialize 绑定固定 bg0 至 bg3，RefreshEnemySpines 使用当前与下一层，OnBattleWin 播放 move 和 hero_out，OnHide 清理模型。UIDungeonSelectHeroView 指定 Dungeon_map_1_1，DungeonBattleController 使用 BossBattleScene。保留配置的真实 150 个引用，不为另外 1,260 层编造布局循环。|
|TowerHero、TowerAttribute|7,050 敌人原序，所有层每队五个不同英雄，引用无重复或遗漏。57 个英雄，562 种英雄星级配对，342 个技能，282,000 对属性。UIDungeonSelectHeroView 按已拥有英雄战力降序取五人，再按 Column 排序。敌方 Power 是显示战力，总和最高 1,516,394,289。FightResolver.Arena.CreateGuard 提供绝对值输入先例。类型映射来自 tbattribute，4100、4101、4107 分别为攻、血、甲，4110 是速度，切勿对已给出的绝对值再叠 4112、4113、4114。战斗视图使用 MaxRound，DungeonBattleController.WalkInMap 进场 0.6 秒、等待 0.2 秒、倍速 1.5。FightRule 201001 v4 和 FightLane 1 的 ActionGap 是本地战斗底座。引用通过不代表每种技能都已实战检查。|
|TowerDrop、TowerItem、Totem|全表 21 种预览向量，每层之和恰为 10000。UIDungeonMainView 显示整数 Num/100 百分比，UIDungeonSweepView.OnShow 只显示图标，DungeonProxy.RequestSweep 按回执物品阶级和品质降序展示。预览物均为 TotemPreview、无自动使用效果。用户批准本地首通与每次扫荡各抽一枚，独立 DropItemIDs、DropWeights 列与原预览权重同源。90 个抽取档位分别映射同阶同显示品质的 5 个非 +1 定义，等概率。各档只引用真实定义。1,600 个 GiveTotemEffect 全为 AutoUse 且 Num=1，逐个验证对应物品、阶级、图标与品质映射。共 20 阶、5 部位、每部位每阶 16 个品质级别，定义品质为物品显示品质的两倍或其 +1。保存基础属性、AddNum 和 AttrRandom 输入，未实现强化与装配。|

10001 的首通 70008×10 与抽取分开。71301 和 71302 分别以 6819、3181 权重映射第 1 阶普通和优秀池。后者有 10102、20102、30102、40102、50102 五个定义。61507 手领物品 610102 固定给 10102，与抽取相互独立。其物品品质 1、定义品质 2、Slot=5、AddNum=0，实际所有权与实例由业务账本保存。
