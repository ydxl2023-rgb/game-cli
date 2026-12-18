# 地区 6 固定战斗原生资源

## 来源与制作

从产品目录执行 `python -X utf8 tools/fixed-battle-expansion/area06-106009-106016/assets.py`。读取项目提供的原表、`client/Library/GameCLI/Continuous/cache106` 和本地 `research/downloaded-bundles`。仅在 `client/Library/GameCLI/FixedBattles` 准备输入。沿用上一批 `mainline-chapters-27-40/battle/assets.py` 的 UnityPy、`prepare_area2.model_row`、`NativeGeometry`、`collect-effects.py` 和 `audit_shaders`。保留原始 moster 拼写。原始野猪 atlas 文件和 PNG 页名缺尾字母 u，按前批规范化导入名。真实骨架、时间及姿态见 [provenance.json](provenance.json)。

主控 Editor 在非运行状态通过 `Library/GameCLI/BattleSystem/assets.request.json` 的 operation 依次执行 `fixed-battles-plan` 和 `fixed-battles-apply`。两份回读在 `Library/GameCLI/DFIX/fixed-battles-{plan,apply}.json`，均 ok。原生入口为 MiniwowBattleFoundationAssetsSetup.InstallFixedBattles。ImportInputs 校验依赖并仅安装缺少项。CreateEffects 复用 MiniwowOpeningEffectsSetup.CreateEffect 和 ApplyOriginalStreams，校验材质及着色器。BindRandomArea 通过 BindModel 和 Key 追加怪物、挂点与播放键。BindMysticMonsters 只处理本批身份，BindMineTimeline 写入命名粒子表。PrefabUtility 加载并保存，两间地图均沿用旧 GUID，finally 卸载预制编辑对象。未重建地形、房间相机、随机预览或 UIFight。

复现时 `client/Library/GameCLI/DFIX/reproduce-assets.py` 输出至同级 FixedBattlesReproduce。对比初次制作输入，房间、播放、测量、材质、粒子和依赖清单逐值一致，见 reproduce-assets.log。初次 imports 仅列 27 个骨架源文件与 23 个缺少的特效依赖。脚本现将另 15 个已存在特效依赖也交给原生哈希检查，总计 65 条，原 50 条逐值相同。NativeGeometry 构建报告来自项目 Spine 读取器的 CA2022 警告，9 个二进制均能解析，并核实哈希。

## 来源比例与时间

9 个骨架对应 64 个身份。原始 87、90、91、62 的 SkeletonData.scale 分别为 0.013、0.012、0.012、0.008，历史 Skeleton.asset 均为 0.01。BattleLaneView.Spawn 只装配原网格变换，无比例补偿。制作期发现后沿用现有 BindMysticMonsters 变体机制，复用前三份 MysticSkeleton.asset，新增 62 同源变体。旧身份及随机战仍使用原引用，未改共享 Skeleton.asset。其余五个均取 0.01。

106016 的 50130 指向 `assets/data/spines/moster_178_huoyanlingzhu/moster_178_huoyanlingzhu.prefab`。Spine 4.2.43，骨架比例 0.01，初始姿态高 30.746529，原网格等比 0.078638412，局部位置为零，旋转为单位四元数，实际高度 2.4178582。敌人根节点绕 Y 轴 180°，模型与文本、命中挂点分属不同层级。Text、hit_1、hit_2、hit_3 的本地 y 依次为 1.3、0、0.495、0.926。原动作 birth 1 秒、battle_idle 2.6667 秒、attack 0.5667 秒、skill 1 秒、hit 0.1667 秒、death 0.6667 秒。原骨架缺 run 和 evade。BattleGroupBossEntity.Birth 隐藏 1 秒后出生，切换待机混合 0.1 秒，Die 的动作后另等 0.2 秒。产品沿用 StartWave、BeginEntrance 和 Apply，Play 在不存在对应动画时跳过，未替换缺失动作。

另用项目 Spine 读取器逐动作枚举 EventTimeline.Events，原 9 个骨架均为空，见 DFIX/MeasureEvents/NativeGeometry.cs 和 DFIX/animation-events.json。命中时间由技能播放表控制。原 BattleMonsterEntity.GetNormalPlayId → BattleCharacterEntity.GetSkillPlayCfg，技能经 TbHeroSkill.PlayId。Attack 按 HitTimes 和 DamageTimes 插入命中及伤害回调，超出时取最后一项。BattleLaneView.ImpactTime、BattleLaneEffects 读取同一时间和角色挂点。80028 使用 attack 0.567 秒，0.15 秒命中，8000028 使用 skill 1 秒，0.8 和 1.3 秒命中。两者各自从动作开始挂施放粒子，共用 hit，目标 Center、z 偏移 1，伤害附加延迟 0，AdditionalTime 0.3 秒。两项 FireBullet 均为 false，Sounds 均为空。原粒子路径、GUID 与绑定见 [resources.csv](resources.csv)。3 个新增预制含 34 个粒子系统，其中 14 个自定义顶点流。着色器程序 1、43、48、55、57、59、181、182 均命中已有路由，3 个包的同名 Default-ParticleSystem 以路径 ID 及原始数据一致性消重，使用 Particles/Standard Unlit。

所有怪物 SoundID 30002。原件 BattleMonsterEntity 的 Block、Evade、Miss、Injured 在对应分支播放 shield_block_01/02、sfx_miss_01/02/03、criticalHit_1。原表另列 sharp impact、wolf die，仅有表值不能证明发生播放。8 个音频原件均在 `assets_data_audios_sound_ee16930505b6d6d6de5ea84fc4046f02.bundle` 的 assets/data/audios/sound。现有 AdvanceSoundTimeline 只消费技能时间轴声音，Apply 未见通用怪物受击随机音效派发，未把原表音名计作已播放。此共用差异单列，未修改其他模式。

## 回读边界

执行 `python -X utf8 tools/fixed-battle-expansion/area06-106009-106016/verify_assets.py`。按 DefaultPackage_106.202611191278.bytes 重查 26 个图形资源包的长度与 MD5。131 项 Unity 资源中，59 项为相对 01f4490d 的新增文件，72 项复用，包含追加了身份的两个旧房间。核对 UIFight.roomPaths 与 stageRooms，两个房间既有绑定数组前缀、64 个身份的真实骨架及比例、实测高度、网格变换与四个挂点，以及播放键、施放与命中预制、着色器和依赖。未将资源存在和静态检查认定为实战启动或帧级表现通过。

development 与目标 com.oathx.widget.extension 的 UISystem.OpenWidget 和加载回调按 loadingMap 取消迟到结果。产品 UIFight.GetRoom 依冻结路径取预制，FightRuntime.OpenRooms 按阵型创建场景与各路，停止时等待 SceneManager.UnloadSceneAsync。此次没有新增运行端加载器。漂移结果见 DFIX/drift.json，保留共享基线。运行状态以 [ACCEPTANCE.md](ACCEPTANCE.md) 和 [REVIEW.md](REVIEW.md) 的战斗观察为准。
