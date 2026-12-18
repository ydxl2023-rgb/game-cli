# 地区 11～20 的资源装配

## 复算与写入顺序

在 miniwow 目录运行。离线输入放在 client/Library/GameCLI/DFIX500Assets。原生安装及加载检查由唯一 Unity 操作者按顺序执行。正式回读需等待导表结束。

1. 运行 `python -X utf8 tools/fixed-battle-expansion/area11-20-500/assets.py`，再运行同目录的 `repair_materials.py`。原料、几何、原始材质程序以及本批专用的材质绑定分别保存在 bindings.json、bounds.json、shader-audit.json、repair-effects.json。
2. 在 Editor 停止状态，依次用同目录 `native.ps1 plan`、`native.ps1 apply` 进行原生检查和安装。13 份预制及 UIFight 映射均已存在，沿用 BindRandomArea、BindMysticMonsters 和 BindMineTimeline 追加相应身份与播放引用。
3. 用 `native.ps1 material-plan`、`native.ps1 material-apply` 校正 5 个本批特效的贴图通道。用 `native.ps1 sample` 核运行依赖。对应 Editor 输出在 client/Library/GameCLI/Fixed500/fixed-late-*.json。
4. 运行 `python -X utf8 tools/fixed-battle-expansion/area11-20-500/verify_assets.py`。以 9421c12bc 判断新增或复用，按实际 GUID 去重。地图复用的含义是使用原有预制及地形，本批追加了原本缺少的战斗引用。

## 原始依据

原表 tbbattlearea.Boss 经 tbbattle、tbmonstergroup、tbmonster 展开，共 500 关、4000 个数值身份。map_35 承载地区 11、15、16、17 的 200 关，其余 map_37～48 各 25 关。原始模型和效果取自 Continuous/cache106 实包。按 DefaultPackage_106.202611191278.bytes 的文件名、长度、MD5 及包内路径比对。地图回读从原包重解析地形节点、网格、材质、纹理和双方队伍锚点。旧预制核 GUID 和既有数组前缀。

模型 81 种，其中新增的 14 种均为首领。NativeGeometry 从原始骨架读取 434 段动画，新增 95 段，已有 339 段。EventTimeline 中没有事件。moster_45_shirenmoshouling 的 MeshRenderer 在预制根节点，离线工具按组件 PathID 解析根节点及子节点，原变换为零位移、单位旋转和单位缩放，SkeletonData.scale 为 0.008。其余模型沿用原网格及 Text、hit_1、hit_2、hit_3 挂点。moster_91_yezhu 的原图集页名按前批约定补齐末尾字母。

BattleMonsterEntity.GetNormalPlayId 经 AttackPlayId、主动技能经 tbheroskill.PlayId，合计 95 项播放。共有 72 种去重施放、命中、弹道特效，其中新增 48 种。29 项播放引用 12 种弹道特效。30038 的命中走 FirstBattle/Effects 中的既有引用。死亡由 BattleMonsterEntity.Die 与 BattleGroupBossEntity.Die 使用 ef_guai_dead，单独核对 defeatDebris。95 项播放 Sounds 为空。原声表 30002 的 Block、Evade、Miss、Crit 对应六份音频，音量 0.5。Evade 和 Miss 共用，未把攻击和死亡表值当作实际调用。

## 材质和释放

48 个新增特效解析出 225 份材质和 41 个源程序编号。Default-ParticleSystem 的 26 个来源按原始材质字节、PathID 和原 Shader 身份核对。旧材质 moster_61_trail_01_zhb 的 program 146 与旧 SourceBattleParticle 一样滚动主纹理并做 UI 裁切，program 4 组使用相同的 UV 钳制、色值倍率和生成 Alpha。

原 program 36、163 使用遮罩红通道，旧 SourceBattleParticle 取 Alpha。program 66 采样溶解图，旧实现缺少该分支。旧消费者含英雄及旧关卡，保持其文件不变。按原材质身份取出 moster_67_glow_04、hero_20058_dg_04、moster_60_bao_07_zhb、hero_20063_09 的原始粒子节点，由 MiniwowOpeningEffectsSetup.CreateEffect → CreateMaterial → MiniwowBattleProjectileShaderSetup.Route 生成独立材质，只替换本批新增的 5 个特效中的引用。临时节点创建后销毁。依 development 中 ShopVisualRepair 的做法，PrefabUtility.LoadPrefabContents 打开目标，SaveAsPrefabAsset 保存，finally 中 UnloadPrefabContents 释放。源码漂移检查为 stale，未刷新共享基线。

运行时 UIFight.GetRoom 按报告中的 roomPath 查 roomPaths 与 stageRooms。FightRuntime.OpenRooms 按显示顺序在临时场景实例化各路。退出时逐路 Close，关闭战斗界面并调用 SceneManager.UnloadSceneAsync。没有新增运行时资源入口。实际运行记录见 [验收](ACCEPTANCE.md)。

## 正式回读结果

500 关逐项验证通过。[场景](scenes.csv)、[技能](skills.csv)、[资源](resources.csv)、[来源与测量](provenance.json) 覆盖 161 个包和 1096 项去重资源。414 项新增，682 项沿用既有路径。新增计数不包含目录、meta 和附加引用的旧房间。

|类别|新增|复用|
|---|---:|---:|
|房间预制、地形网格、材质、贴图|0|13、49、7、7|
|Skeleton 与图集、材质、骨架、PNG、图集文本|14、70|67、335|
|施放、命中、弹道预制|48|24|
|特效材质|171|54|
|特效网格|13|9|
|特效贴图|98|111|
|反应声音|0|6|

mask_08.png 与 diss_03.png 是 program 1 的原序列化依赖。原片段程序没有声明 _DissolveSrc 采样器，单独标注为非活动槽，未计作可见表现。修复命中的 5 个预制共 6 个槽，4 个原有共享材质与 HEAD 内容一致，未覆盖历史消费者。

Editor 以 PrefabUtility 对 13 个房间各加载和释放两次。核查模型比例、原始锚点、网格及场景数恢复。81 个骨架全部逐动画以 60 步采样，共 434 段，时长与原读数最大绝对差低于 0.0000001 秒。以上只说明原生引用、加载及动画采样，战斗过程和可见性另见实际运行证据。
