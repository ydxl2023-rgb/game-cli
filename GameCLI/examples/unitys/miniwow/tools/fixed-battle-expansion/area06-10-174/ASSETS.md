# D-FIX 174 关资源制作与回读

以 a2c0e8ac4 为增量基线，所有输入取自本地提供的 Miniwow 文件。运行目录为产品根目录。脚本只在 Library 准备原生输入，正式写入由唯一 Unity 操作者完成。

|步骤|入口|范围|
|---|---|---|
|离线准备|python -X utf8 tools/fixed-battle-expansion/area06-10-174/assets.py|client/Library/GameCLI/DFIX174Assets|
|原生检查、安装|MiniwowBattleFoundationAssetsSetup 的 fixed-expansion-plan 和 fixed-expansion-apply|Unity Editor 停止状态，先检查原始源文件、既有文件哈希和批次，再安装|
|正式回读|python -X utf8 tools/fixed-battle-expansion/area06-10-174/verify_assets.py|[地图](scenes.csv)、[技能](skills.csv)、[资源](resources.csv)、[来源与几何](provenance.json)|

## 取证

tools/find_resource.py 使用的 research/resource-catalog/catalog.sqlite 本机不能只读打开。原始来源改由 DefaultPackage_106.202611191278.bytes 的文件名、大小和 MD5 与 Continuous/cache106 实包核对。按原包容器路径、CAB 和 PathID 解析，资源矩阵包含 90 个包和 525 个 Unity GUID。按基线文件路径比较，359 项复用，166 项新增。此数仅覆盖矩阵内的资产，排除目录、meta、UIFight 等共享消费者。核验范围为正式序列化和原件匹配，实际运行另见 [验收](ACCEPTANCE.md)。

- 原表 Boss 数组筛出 174 关，沿 NormalMonsterGroup、EliteMonsterGroup、BossMonster 展开 1392 个数值身份。42 种模型中 36 种复用，新增 moster_43_goutourenjiangong、moster_65_baixingxing、moster_66_haigui、moster_69_dakalai、moster_179_niutouchuanzhang、moster_183_zhufengzhe。每种均核 skeleton、Atlas、材质、PNG、骨架二进制与图集文本。原 91 野猪页名按历史导入规则补齐末尾 u。
- 复用上一批 UnityPy 与 NativeGeometry 的 Spine 读取路径，按原 SkeletonData.scale 计算初始姿态高度，再乘原网格 y 缩放。BindMysticMonsters 对原比例不等于现有 Skeleton.asset 的身份使用相同二进制的原比例变体。核验 DisplayHeight、旋转、位移、缩放、Text 与 hit_1/2/3。42 个骨架共 224 段动画，EventTimeline 为空。技能命中与弹道时间源于原播放表。
- 10 张地图均从 assets/data/models/room 的原件重新解析。新增 map_29、map_33、map_36。沿 MW-073 的 CreateScenery 原生流程取 map_30 当前通用战斗组件及英雄、声音目录，再以三份原图层级分别替换 rooms、team_0、team_1、up、down，指定原队伍位置及视差。复查 40 份网格、6 份材质、6 份纹理，分别新增 12、1、1。七个旧房间 GUID、已有模型、挂点、播放和声音数组前缀逐项核对。BindPage 在 UIFight 添加路径与预制引用。
- BattleMonsterEntity.GetNormalPlayId 读取 AttackPlayId，主动技经 TbHeroSkill.PlayId。42 种普攻与 7 种主动表现共 49 行，其中 12 行新增。7 种主动技原效果均为百分比值，无新增 Buff。40 个技能特效中新增 18 个，包含牛头船长和逐风者的弹道。核对 72 份相关材质、89 份贴图和 4 份特效网格。原 program-1.glsl 不声明溶解采样器，五个原始材质槽闲置，其中 shandian_04_diss.png 作为源依赖导入，未作有效播放引用统计。其余同类纹理另有真实消费者。
- MiniwowOpeningEffectsSetup.CreateMaterial 在 reuseDependencies 下保留已存在材质。moster_60_smoke_01_zhb 原有 SourceBattleParticle 保持基线材质及 MAINUVCLAMP、_MASKCOUNT_NONE、_RIMLIGHT_NONE。对照 shader-source/program-4.glsl，主纹理 UV 钳制、顶点色、_MaskPower、生成 Alpha 与钳制公式一致。新建材质走 MiniwowBattleProjectileShaderSetup.Route。8 份 Default-ParticleSystem 由相同 PathID 和原始材质字节核对，着色器为 Particles/Standard Unlit。
- 全部身份原 SoundID 为 30002，49 个播放表 Sounds 都为空。沿 BattleMonsterEntity.Block、Evade、Miss、Injured 的随机声分支，核对 6 份原声音、0.5 音量与 battleAudio。未把 AttackSound、DieSound 表值当作播放证据。BattleMonsterEntity.Die、BattleGroupBossEntity.Die 共用 ef_guai_dead，10 个房间的 defeatDebris 均指向既有 GUID d06796f65bde1b547931f37d56cb756f。该通用死亡反馈单列于此，未加入技能矩阵。

## 生命周期

development 与目标 XRes.LoadBundleAsync(string, Action<AssetBundle>) 仍通过 XBundleCoroutine.Run 调度。此次直接沿用 UIFight.GetRoom 由已冻结路径定位 stageRooms，FightRuntime.OpenRooms 依显示顺序在临时场景实例化三路，结束时由 SceneManager.UnloadSceneAsync 释放。原生制作的 PrefabUtility.LoadPrefabContents 与 UnloadPrefabContents 由 finally 配对。新增资产通过现有框架加载，未增加运行时加载器。源码漂移检查为 stale，共享基线未刷新。
