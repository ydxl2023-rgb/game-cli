# MW-071 模型、动画与原件核对

## 复算与结果

从 miniwow 目录运行 `python tools/hero-resource-rollout/models.py`。需要本地清单、cache106、已编译的 spine-csharp.dll、UnityPy、Pillow、pwsh.exe。脚本不会启动 Unity 或访问存档。先生成表，再对未满足的消费者要求返回非零。当前 158 的采矿动作缺失，详见下文。源漂移检查返回 stale，未写共享基线。脚本只读当前项目的序列化数据和 Spine 库，不动共享框架。

- 依 tbhero.json 原顺序遍历 57 个不同 ID，按各行 Model、FightModel 分别定位两个容器中的 GameObject。沿 Transform 到 MeshRenderer 同级 SkeletonAnimation、SkeletonDataAsset、Atlas、Material 和 Texture2D，验证两个入口使用同一骨架。按 tools/prebattle-fidelity/recover-assets.py 的清单结构读取 DefaultPackage_106.202611191278.bytes，核 57 个模型包及 unityshaders 的长度、MD5 和 CRC32。model-resources.csv 中 sourceSHA256 对应完整包，sha256 对应落地文件。payloadSHA256 对应 .skel 的 TextAsset 原字节、换行统一 LF 的 atlas 或小端宽高加 RGBA 解码像素。Unity 序列化对象和 PNG 文件不用容器哈希替代内容核对。
- 65 套实际绑定的原生资源含 8 套额外路径，合计 390 个 GUID 及一个公用 Shader。195 个图像、骨架与图集文本内容一致。195 个 Skeleton.asset、Atlas.asset、Skeleton.mat 分别按引用链及 .meta 核对。原材质外部引用 CAB-b58404befc9f38f1a4ac4acc500b4281、PathID -905636281508599772，解析为 Spine/Skeleton。正式材质指向同名插件 Shader，编译产物、材质参数和 GPU 动态效果仍需运行对照。
- models.csv 的页面列是对应 Skeleton.asset GUID。UIHero、UIRecruitCall、UIHeroReward、UIBattleEntry 的 ExploreEventDetail、UIFight、UITower 与 UIArena 的展示和回放、Home 共十组，各自按本组件 ID 数组独立取值。修复前竞技场两组只有 125～153，UIArena.RefreshFormation 经 Actor 取不到 154～181 的索引，独立的头像数组有 57 项。修复后两组均 57 项。41 个带 nativeModelIds 的房间各核 57 人，共 2337 组，核 monsterModels、位置、旋转、比例、排序和 Text、hit_1/2/3 到 textPoints、footPoints、buffPoints、upPoints 的映射。
- 动画独立采样在 PowerShell 进程加载目标 spine-csharp.dll，用 Atlas 文本解析区域，纹理加载器不上传 GPU。SkeletonBinary 按正式 scale 读取实际 UIFight 骨架。按 MiniwowHeroResourcesSetup.Build 计算 setup pose 的 GetBounds 高度乘源渲染节点 Y 倍率，与 FightModel.DisplayHeight 误差上限 0.00001。57 人均通过。950 个动作逐个重置初始姿态，在 0、25%、50%、75%、100% 时间点执行 Apply 和 UpdateWorldTransform，检查骨骼世界坐标有限，计 4750 点。动画事件定义和实际采样时间轴事件均为 0。另核对主操作者的 client/Library/GameCLI/HeroRollout/apply.json 所列英雄模型路径、动作名、事件和清理结果，57 人一致。没有据此认定任何真实战斗通过。
- animations.csv 记录源动作时长和正式 FightPlay 的配置时长及命中点。追踪普通攻击、复生、全星级和 Target.Type=20 委托，103 条英雄动作记录关联到 FightPlay，所需战斗片段齐全。BattleLaneView.ImpactTime 取 hitIndex 或效果下标匹配 HitTimes，随后另加 DamageDelay。OnDestroy 调用 Close 并释放 RenderTexture。未定位直接调用的附加片段保留原名，不当成正式必播或缺失。播放时序、倍速和切换中断仍需动态证据。

## 原作到产品

原作路径以 research/code-study/managed/decompiled/HotUpdate/Zombie 为根。UIHeroDetailView 调用 UIUtils.ShowHeroSpine，使用 FightModel[0] 的 idle。现 UIHero.ShowModel 根据 modelIds 复用或重新初始化 SkeletonGraphic，按 setup 高度和容器可用高度（上限 580）缩放。128 当前存在直接骨架引用，历史 BodyIcon 例外不能外推。UIRecruitCall、UIHeroReward 均有直接骨架和 idle。BattleLaneView.Spawn 按原节点变换装配，敌方根绕 Y 轴转 180 度。

BuildingHero.InitModel 使用 Model 和 (30,-135,0) 旋转、1.65 倍模型组；ModelGroup.AddPartModel 归一化部件根，BuildingHero.SetFaceDirection 将导航子级缩放设为 (±1,1,1)。Home 按 VillageSetting 的 125/Actor 1 和其余 RecruitHero.ActorID 找到 shape.animationView，ActorShape.Bind 校验 idle、walk，Refresh 用相机右向点乘驱动 Skeleton.ScaleX。场景 57 个视觉节点均为 1.65。原子级在首次设方向前有 13 个初始倍率不为 1，见 sourceWorld.scale 和 homeBinding，不据此推断首次显示等价。主城血条、脚底遮挡、镜头适配及快速切换的实际效果尚需动态对照。

## 已确认的原件缺口

英雄 158 恶魔之猎的 hero_20058 包内原骨架和正式同源副本都没有 mining。UIExploreEventCom.cs 第 720 行按 FightModel 加载，第 351、585 行调用 SetAnim("mining")。CustomAnimator.SetAnim 的 Spine 分支直接调用 SetAnimation，没有替代动作。当前 ExploreEventDetailView.SetHeroMotion 在 Mining 也直接调用，spine-csharp/AnimationState.cs 第 689 行找不到动作即抛异常。属于静态可确认的调用风险，未在存档里触发。需取得同英雄、同用途的明确原件或由探索基础工单解决缺动作处理。不能借用 150 的 mining22 或将 158 的 collect 冒充采矿。
