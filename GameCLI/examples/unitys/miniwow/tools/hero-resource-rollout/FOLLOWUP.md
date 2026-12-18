# MW-071 追加交付 · 2026-12-18

用户明确要求接入声音，并批准为 158 用自己的骨架和锄头制作采矿动作。以下记录晚于 R3。原始模型、技能核查和签收记录保留当时结论。当前汇总见 [资源表](resources.csv)、[英雄矩阵](heroes.csv) 和 [逐人声音绑定](voices-verified.json)。

## 声音

- 按 tbhero.SoundID 关联 tbherosound。实际使用组 2、3、4、5、6，各组保留四条 ClickSound 的原顺序。Zombie/BuildingHero.OnClick 在有效点击随机选一条，以 0.5 播放。主城沿用 HomeSceneInput 的手势、拖动、UI 阻挡和已有目标优先级，用可见角色渲染边界选最近角色。没有改点击页面、移动或招募逻辑。边界与原点击区域的一致性待实机验证。退出时停止场景音源。
- BattleCharacterEntity 先处理复活，再处理死亡和逃跑。BattleHeroEntity.Die/Flee 读取各自声音。BattleLaneView 在死亡首次变化时派发，跳过同一动作后续带复活表现的目标。双方竞技场英雄和其他玩法己方英雄按模型身份筛选，组 4 的 7 人没有死亡或逃跑声。复用 BattleLaneEffects 的房间音源、0.5 音量和停止机制。
- BattleUtility 从 BattleStatusMeta.flee 读取逃跑。当前本地结算没有产生该结果，补充可空 FightTarget.flee，缺省不写入旧格式战报。只有明确逃跑且生命值为正时才走该声音入口。未将战败、退出或跳过映射为逃跑。另 8 个 AttackSound 没有独立播放依据。
- 运行 python -B tools/hero-resource-rollout/voices.py 从原包提取并解码，Unity 停止播放时用 MiniwowHeroResourcesSetup 的 preview-voices、apply-voices 和再次 preview-voices 导入回读。执行同脚本加 --verify 校验 WAV 哈希、主城 57 个不同渲染器的 228 个按序引用、41 房间各 50 个有声身份和两个声音 GUID。回读 townChanged=false，41 房间 changed=false。原始输出在 client/Library/GameCLI/HeroRollout/voices-*.json。

## 158 自制采矿

[动作预览](158-mining.gif) 使用实际 Spine 顶点和原图集离线渲染，背景仅供预览。原件 16 个动作未变。ExploreEventDetailView.SetHeroMotion 仅在 158 采矿且原件没有 mining 时使用 ExploreMiningAnimation.Create 生成的独立一秒循环。利用原骨架的 chutou 插槽，隐藏双刃。通过髋部重心、躯干、头、肩肘腕、另一侧手臂和翅膀的关键帧完成起镐、下砸和回收。动画仅由当前探索视图持有，未改共享骨架或原始资源。原件将来提供 mining 时优先使用。

从 miniwow 目录运行 pwsh.exe -File tools/hero-resource-rollout/mining-check.ps1，使用产品 spine-csharp.dll 与实际 65 骨骼数据，对行走、两个采矿循环、恢复行走采样。121 点均有限，循环对应骨骼变换最大绝对差 0.000288 以内。双刃和镐头显隐切换通过。未在实际矿石场景核对落点。

## 状态

Unity 编译及代码检查通过，控制台错误 0。架构检查 incomplete，原有 9 项条件分支未覆盖。用户存档精确核对通过。本次未进入 Play，未做实际听测或新一轮独立验收。MW-071 保持 blocked，3/3。
