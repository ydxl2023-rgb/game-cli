# 领地秘境配置、战斗与原生资源

2026-12-17，基线 4af4663d。下列路径相对 Miniwow。原始表在 research/config-study/tables，原客户端在 research/code-study/managed/decompiled/HotUpdate/Zombie。源码漂移检查 stale，未改共享基线。复核 development 与本工程 GamePlugin.ReadConfigFiles、TryGetExcelFields，保留按 TextAsset 名、Config.IConfigData 和 Excel 只读静态字段加载，使用本工程 e2cs 数字键和同序 List<int>。未改生成代码或 bytes。

## 配置回读

[秘境生成器](tables.py) 复用 manor-resource-system/tables.py 的工作簿及 statue-system/config/Provider.cs 的离线 UnityCLI Excel 服务。正式 [propMysticRealm.xlsx](../../config/propMysticRealm.xlsx) SHA256 为 350EC3575BB18AC6DF92CC167BD3BFA03FFA0CA0FBEB2E072A2B2BEF312BE420。原始逐行 dry-run/apply 在 client/Library/GameCLI/ManorTablesc9mjjiji，摘要 MysticRealm/tables.log。11 表 4135 行的字段、语言解析、生成字段和安装文件均已回读。八张原秘境表投影共 3703 行。

|目标表|行数|原始字段与核查|
|---|---:|---|
|MysticRealmGlobal|1|tbfeatureunlock 1074 要求 ChapterTask 62701，ShowPopup=false。tbmanorfunction 4 Hunt 在右侧，Feature=0。tbglobal 初始 300 AP，每步 3，每日 2 次，卷轴 70069，徽记 70063，扫荡有效期 604800。UIManorDungeonWorkerEventView.RefreshCost 的 AP 显示项 70070。|
|MysticRealmMain / Scene|100 / 1000|MainId、Level 每难度 1～10 各一行。Type=1 的 300 行取 LayoutEffect.Id，单选权重 1。Type=2 的 700 行各有 140 个 Ids 条目，每项 Weight=100。98000 条模板引用去重 829 项，全部命中固定布局，另有固定直接引用 300 项。ResourceId 全覆盖。900 个无战斗场景的空 BattleNeedPower 投影 0，100 个第十层为 10。首层无战斗，第十层首次 2000004。|
|MysticRealmFixLayout / RandomLayout|1129 / 143|固定布局 Node 各 25 格，一个 Begin 和一个 End。原 UIManorDungeonMainView.GetGridByCoord 为 y×5+x，CheckValidMovableGrid 限四向一步和足额 AP。随机布局保留 NodeNum、Nodes.NodeId 和权重，只有 203004、203006、203009 与当前场景模板候选同号，无单独 Random 场景类型。|
|MysticRealmResource|1000|NodeData 依序为随机、宝箱、陷阱、泉水、佣兵、空地。随机事件权重和 10000。陷阱和泉水保留上下界。宝箱保留逐项道具、数量、权重，800 行权重和 7000000，200 行为 800。空地物品 70062，范围跨表为 3～16。佣兵事件按 Workers 与 BattleId 实际关联。|
|MysticRealmChoice|300|保留标题、说明、三项名称、结果描述和按位置对应的节点枚举。900 个结果含陷阱 300、宝箱 300、佣兵 210、泉水 90。|
|MysticRealmWorker / WorkerPreview|21 / 10|ID 与 tbmanorworkers 完全对应，Ap 为 10、20、30、40、50。每个场景实际佣兵池与对应难度段预览按 ID 对齐后权重一致。UIManorDungeonStartView.RefreshState 按 maxMainId 展示万分比及 tbmanorlv.TalentLimit。WorkerPreviewView.OnRenderPreview 展示新增和概率提高。实际抽取使用资源表。|
|MysticRealmItem / Battle|31 / 400|tbitem 与 tblanguage 解析物品名、图标、品质。tbbattle 提供 BattleName 及 RecommendPower，区分 300 场解救和 100 场守卫。|

原 tblanguage.MysticRealm_Info 写有 12 难度、每步 1 点，和现表及移动检查冲突，数值按现表。说明及 MysticRealm_Tips 明确 0 点刷新、保留进行中探索、失败不返还消耗且佣兵留下。UIManorDungeonSweepView.RefreshTime 比较过期时间和 Utility.CurrentTime 毫秒时间戳，本地把有效期按秒换算为 7 天。场景布局、节点概率、宝箱及选择的本地抽取办法、特殊道具是否记入扫荡和记录重用次数，不能凭这些表宣称恢复原服算法。

## 战斗底座与原生制作

[战斗表投影](fight_config.py) 复用随机副本 201002 的归一化及五波机制，保留原战斗的波次范围、类型、普通和精英怪物组及权重。原 PassedNeedWinTeamNum=0，UIManorDungeonDeployView.OnClickBattleBtn 要求三队各至少一人，UIManorDungeonBattleEndView.OnShow 见任一败队即整体失败，因此本地 WinsNeeded=3。未新增普通副本入口或普通奖励。400 场涉及 800 组、2800 个怪物，均无主动技能，攻击使用已有的 126 个 FightPlay。正式 [propFight.xlsx](../../config/propFight.xlsx) 本次追加时 SHA256 为 A26716AE68F36A129CE3A67F6736981DF6EA20DF2090E2051B1E152A90B61317。FightRule 400、FightLane 1200、FightWave 2000、FightModel 和 FightModelSkill 各 2800，合计 9200 行。离线 UnityCLI 服务每行先 dry-run 后 apply，原始输出 MysticBattle/FightTablesiw40vojr。保留所有旧行，追加后全量回读，安装结果逐字段核验通过。

以下证据目录均在 client/Library/GameCLI。[战斗资源工具](fight.py) 从 Continuous/cache106 按 MD5 校验原包，复用 NativeGeometry、prepare_area2.model_row、collect-effects.py 和 audit_shaders.py。120 个原型骨骼经原 Spine 数据实测，moster_91_yezhu 原图集和纹理短名 moster_91_yezh 按 ImportModel 文件前缀对齐，未改骨骼和像素。31 个效果、59 个材质，原 shader 选中程序 1、4、7、20、23、27、50、95、102、108、145、146、152、158、159，另有原生 Particles/Standard Unlit。Default-ParticleSystem 在两个原包的材质及 shader 原始字节一致。程序证据 MysticBattle/shader-audit.json 和 shader-source。现有共享材质、纹理、Sprite 复用，新增材质使用 MiniwowBattleProjectileShaderSetup.Route。不同的骨骼缩放单独保留 MysticSkeleton.asset。

Unity 独占者执行 MiniwowBattleFoundationAssetsSetup 的 mystic-battle-plan 和 mystic-battle-apply，回执 MysticRealm/mystic-battle-{plan,apply}.json 均 ok，新增 327 个输入。[原生回读](verify_fight.py) 已核 438 个输入哈希、2800 个怪物对应的骨骼 GUID、缩放、列、品质、引用数组长度、126 个表现的释放、命中、弹道和具名释放引用。MysticBattle/native-readback.json 记录 map_11.prefab 的 GUID 3613d61cb7bc72d49b6c86dcba52ae43，SHA256 02d83a043dcc5e8329fa18fa3d9c12a3f21e6d27ad5887fa2e84c1817b4a66fd。与 HEAD 对比，原 124 个怪物、131 个挂点及网格身份、48 个效果键顺序及所查并行引用保留。该项只证明静态引用，不代表全部效果运行画面已验。

## 合成隔离战斗

[battle_probe.py](battle_probe.py) 在 MysticBattle/probe 链接产品 HomeVillageEntity.MysticBattle、MysticRealm、MysticMap、FightRuleSnapshot、FightResolver、HeroProgress、HeroResources、正式配置和战报类型。使用已有隔离村庄 fixture 及合成英雄归属、满血、无装备属性入口、内存提交和 JSON 重载。星级、等级和技能按正式成长配置计算。寻路读取生成后的隐藏节点以降低消耗，全程调用产品移动、选择、过层接口，未指定战斗结果。没有操作个人存档或测试检查点。这组证据不覆盖真实穿戴、圣印与祝福叠加、自然经济、Unity 点击、原片、进程重启或独立整体验收。

首跑 first.log 531 项断言。扩展后 result.log 772 项断言通过，战报在同目录以 attemptId 命名。每次随机地图、参战敌人和动作数均可不同。

|战报前缀|场景与输入|实际结果|
|---|---|---|
|525afde5|2000001，三个初始英雄分三队|0/3，7 动作，AP 288→248，保留可再战佣兵|
|1b4f49d4|2000004，前两队高成长，第三队单个初始英雄|2/3，95 动作，AP 88→78，仍为难度 1 第十层，已过 9 层|
|2fa4aed4|2000001，13 名满级满星合成英雄|3/3，150 动作，AP 288→278，转为可招募|
|e19d98b5|同一高成长局沿实际地图推进到 2000004|3/3，每队 5 波，148 动作，AP 98→88，进入难度 2 第一层|

同时核拒绝空队、重复英雄、错误徽记、过期版本、战斗中重入和提前结算，核倍速、JSON 重载后原报告与扣费一致、错误 attempt、重复结束、阵容顺序、波次、模型、动作队伍及波次索引。

在产品根目录复核时执行下列只读配置和隔离验证。

~~~powershell
python -B -Xutf8 tools/manor-mystic-realm/tables.py --dry-run
python -B -Xutf8 tools/manor-mystic-realm/tables.py --verify client/Library/SceneConfigExport/output --installed
python -B -Xutf8 tools/manor-mystic-realm/fight_config.py --verify
python -B -Xutf8 tools/manor-mystic-realm/verify_fight.py
python -B -Xutf8 tools/manor-mystic-realm/battle_probe.py
~~~

重建时先运行 fight.py，再运行 fight_config.py --plan 和 --stage，正式追加由集成方执行 --apply。秘境独立源表为 tables.py --build。统一导出使用 tools/town/export-scene-config.ps1，Unity 制作遵循原有 BattleSystem/assets.request.json 的先 plan 后 apply 顺序。

## MW-049 全英雄追加范围

资源准备阶段在 Miniwow 根目录运行 `python -B tools/manor-mystic-realm/hero_media.py --stage`。以原 tbhero、tbherostarmaptoskilllist、tbheroskill、tbskillplay 为入口，按 57 人 1368 个星级映射求并集。逐项比对正式导出的初始技能、速度、职业、列、普攻复活和主动技能、570 技能的触发、目标、效果顺序与重复项、689 效果及其非零 BuffID 引用，复用 prepare_playback_config 的原播放数组和弹道投影。此次查得 102 非零播放、50 弹道、40 按名施法，共 127 特效和 1 音频，检查通过，已有配置无需复制。

`client/Library/GameCLI/MW049Heroes/media.json` 由 roster_all.py 合并。126 项复用 RecoveredSkills，ef_yx_1_attack 使用 FirstBattle/Effects 的原预制体。A_Sfx_Tree_Impact_01 的 M4A 和现有 WAV 均已对照历史代表资源 SHA256。新增绑定依据每条原播放分别指定施法、命中、弹道及按名施法，未额外制作同名素材。

原生挂载前静态回读 13 个战斗房间，Tower 已全。11 张 map 和 Arena 合计缺 825 条播放键、333 条按名施法键，12 个房间均有模型缺口。此为制作前记录。原生 apply-roster 后由集成人保存含 geometry 的 response，运行以下命令。第一条按实际骨架路径及 GUID 校验 57 份测量，只生成 float32 高度有差异的 FightModel 行，输出在 MW049Heroes/fight-plan.json，由集成人合并配表和正式导出。第二条在导出后复核高度和各房间的模型键、特效 GUID、Buff 非空引用和音频 GUID。若 response 已归档，改用保留 geometry 的文件路径。

```pwsh
python -B tools/manor-mystic-realm/hero_media.py --native client/Library/GameCLI/HeroSystem/completion/resources.response
python -B tools/manor-mystic-realm/hero_media.py --native client/Library/GameCLI/HeroSystem/completion/resources.response --verify
```

这些检查属于静态辅助核验，不能代表玩家获得英雄、上阵、实际战斗或独立整体验收通过。

## 最终安装复核

初次追加后的 propFight 哈希仅用于识别当时的批次。全英雄挂载把 44 条身高校准为 Unity 实测值。R2 将 400 场的 1,200 条专用 FightLane.DisplayOrder 改为对应 Lane，匹配原 ManorProxy.StartMysticRealmBattle 按输入次序返回队伍的机制。原普通场景的显示重排不适用于这三队。正式表 SHA256 为 4762F3CBF02FB32C50BD8B8463BFE284EFA8592E9BC578CFF474078815EE5AD6。R3 通过 ui/labels.py 补充 5 项反馈后，48 条秘境 CommonText 均已回读，propCommonText 的 SHA256 为 03197624E9CA2DED22000159C804452B9E53E3EC753185084A4D5C538FB58EF7。

最终运行 tools/town/export-scene-config.ps1、tables.py --verify client/Library/SceneConfigExport/output --installed、fight_config.py --verify、hero_media.py --native client/Library/GameCLI/MysticRealm/apply-roster.json --verify、roster.py --all --verify 及 ui/labels.py。核对 e2cs 生成读表字段及安装内容，英雄 57、星级 1368、技能 570、技能效果 689；13 个房间都能解析所需原件。
