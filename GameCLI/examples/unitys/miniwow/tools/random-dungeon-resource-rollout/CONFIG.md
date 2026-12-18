# 随机副本配置与复算

## 基线与修改范围

基线 c06fd7bd 已包含 106009～106016。按 tbadventurerandomevent.TypeEffect.BattleId 展开 223 个事件，正式 ExploreRandomEvent 25 个启用，198 个未启用。对应 BattleEntry、FightRule、FightSettlement 原已各有 223 行。按两个 MonsterGroup 保序展开，1561 个怪物各已有 FightModel 和 FightModelSkill，175 个高度为正，1386 个为零。旧配置不需要重复建行。

本批 [configure.py](configure.py) 调用既有工作簿更新工具，只对新增范围写 propFight.xlsx 的 FightModel.DisplayHeight 和 propExplore.xlsx 的 ExploreRandomEvent.ConsumerAvailable。先导出测量高度，再由 [audit.py](audit.py) 核对 198 个目标及既有消费者。启用后必须再次正式导表、复算。消费标记、运行验证与独立签收分别见 [events.csv](events.csv)、[ACCEPTANCE.md](ACCEPTANCE.md) 和 [REVIEW.md](REVIEW.md)。

## 复算

在产品根目录执行下列命令。需要原表、源工作簿、导出、正式 Assets 及 meta 和本机准备阶段生成的 client/Library/GameCLI/MW073/bounds.json。先用 resource_audit.py 重建原包与比例清单。复算只写本目录报告，不修改工作簿、bytes、Unity 预制或存档。

```powershell
python tools/random-dungeon-resource-rollout/resource_audit.py
python tools/random-dungeon-resource-rollout/audit.py
```

返回 0 表示脚本所核静态项无差异且全部启用，2 表示无已启用缺陷但仍有未启用事件，1 表示检查异常或差异。完整计数、差异及本轮输入 SHA-256 见 [validation.json](validation.json)。去重键分别为事件 ID、战斗 ID、组 ID、怪物配置 ID、原 Model 路径、实际骨架 GUID、AttackPlayId。事件 ID 无须连续。

|检查|对照关系|
|---|---|
|工作簿与导出|逐行核 Explore 的地区、等级、搜索和随机事件，ExploreDispatch 三张表，Recruit 的 BattleEntry，Actor，Fight 的规则、线路、波次、模型、技能、效果、Buff、弹道、结算及 Language 中文列。数值按导出浮点精度比较，空白单元格允许对应默认值。入口和结算文本追到 CommonText.Context 与 Language。|
|原始配置|193 条等级权重、地区 Boss 顺序、事件成本与普通奖励、战斗推荐值、DropID 和正权重材料、669 条线路身份、1115 波 Normal / Elite 分组 ID 与权重数组、波次规则和人数上下限。按 AttributeID 保留 4100 攻击、4101 生命、4107 护甲及属性类型 8 速度。|
|房间与模型|UIFight.roomPaths 对 stageRooms GUID，UIBattleEntry.previewStageIds 对 qualityPreviews 的子物体名称和实际 skeletonDataAsset。monsterIds、textModelIds、nativeModelIds 分别按自身顺序解索引，核等长、唯一性、骨架与实际挂点字段。原比例来自清单 sourceScale，在同模型目录核 Skeleton 或 MysticSkeleton 的二进制、Atlas、贴图、材质引用。|
|高度|新增范围的 100 种模型按原比例读取 Spine bounds 第四项乘序列化 nativeMeshScales.y，与导出高度比较。既有 25 场保持原值，未列入本次 bounds 的历史模型只核高度为正。|
|表现|126 个攻击表现均核动画、命中时间、粒子、声音数组和弹道标记，40 个发射表现逐字段核 FightProjectile。按历史章节制作规则，命中特效可来自同原名 FirstBattle/Effects 或 RecoveredSkills，实际引用见 monsters.csv.actualFxReferences。模型 Skill 为空，未推导额外主动技能或 Buff。|

脚本复算不启动 Unity。CSV 的 runtime 字段仅说明脚本取证范围，动态结论以运行记录为准。原版怪物音效组、头像及未消费资源另见 [resources.csv](resources.csv)。GUID、配置可解析不证明原生加载、时序、听感或清理通过。

## 关联检查

复算另核原 tbglobal 的搜索、刷新与号角参数，tbfeatureunlock 的 1014 和 1029，正式 ExploreHornSetting，材料图标与 GUID，BlacksmithMaterial[76043] 及 1000017，TaskChapter[40] 的 63825 及 NextChapterID，固定战尾部 106009～106016，以及原任务 63827、63830、64221 的参数。validation.json.contextSourceRows 列出关联原表行数，包含空表 tbbattletask。没有直接依赖的关联表仅保留输入哈希及行数，不将其计作本批技能或任务的运行覆盖。

## 实施记录

正式源表原生 ExcelService 先写入 1386 个高度，再由 tools/town/export-scene-config.ps1 正式导表。在 223 项引用无缺口、1561 高度均正且原表核算无差异后，第二步写入 198 个启用位。旧 tools/explore-system/configuration/verify_export.py 按历史地区硬编码 25 项，第二次导表因此拒绝安装。现已按 223 项逐行检查 Mode、AreaID、Scene、完整七个不同身份、高度和攻击表现。第三次正式导表成功。最终导出相对 Git 仅上述两个字段变化，propLanguage.xlsx 经官方流程重存，ZIP 内仅 docProps/core.xml 不同，无词条改动。

制作输入位于 client/Library/GameCLI/MW073。prepare.py 生成解包输入，原生 BattleSystem/assets.request.json 执行 random-rollout-plan 和 random-rollout-apply。resource_audit.py --scales 输出比例映射，ratios.py 生成真实比例与字符串时间轴输入，auxiliary.py 准备头像与音频。后续操作为 random-rollout-scales、random-rollout-dependencies、random-rollout-sample，结果另存 native-scales.json、dependencies.json、sample.json。configure.py --heights 与 --events 之间须按上文完成正式导表和静态核查。仅复核时无需重写源表或预制。
