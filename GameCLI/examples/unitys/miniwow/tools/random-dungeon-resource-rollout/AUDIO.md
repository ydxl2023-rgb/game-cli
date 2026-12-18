# 共用战斗受击音效

2026-12-18 用户授权本次扩展共享播放机制。工作区 main / c06fd7bd，保留前两轮全部产品和工单记录。R3 证据位于 client/Library/GameCLI/MW073 和 Continuous/MW073R3。前两轮材料中关于尚未派发受击声的结论只适用于历史候选。

## 原版与产品

原代码相对 research/code-study/managed/decompiled/HotUpdate/Battle。BattleUtility.HitMetaToData 读取服务端 hitBefore.miss 等结果。BattleCharacterEntity.BeHit 处理伤害时依次选择格挡、闪避、未命中、受伤。BattleHeroEntity 和 BattleMonsterEntity 都只在暴击受伤时调用暴击声。BattleGroupBossEntity 继承怪物分支。PlayRandomSound 使用 Random.Range 选择列表索引，并按配置音量播放。普通命中、治疗和无标记的零伤害不额外发声。AttackSound、DieSound 不属于本次四个分支。

[reactions.py](reactions.py) 从 tbhero、tbmonster 实际引用回查 tbherosound、tbmonstersound。57 个英雄、15017 条怪物定义引用 5 组英雄、2 组怪物声音。四个分支的配置在这七组中完全一致。构建脚本逐项比较，若以后出现不同配置会拒绝沿用共用映射。

|战报结果|实际声音|音量|
|---|---|---|
|blocked|shield_block_01、02 随机选一|0.5|
|evaded|sfx_miss_01～03 随机选一|0.5|
|missed|与闪避同一组|0.5|
|critical|criticalHit_1|0.5|

FightResolver.Mechanics 的 MechanicsDamage 保留已算出的暴击结果，旧 FightResolver.Damage 同步记录实际格挡。FightTarget 新增可空的 critical、missed，缺失值不序列化。未改伤害、命中、掉落、结算或业务随机数。现有本地规则将命中与闪避合并判定为 evaded，没有原服单独的 miss 结果。显式 missed 有消费和隔离验证，未凭零伤害推断，也未添加第二次随机判定。

BattleLaneView.Apply 在处理伤害与兼容旧战报时调用 BattleLaneEffects.PlayReaction。与现有 PlaySound 共用房间的 battleAudio.PlayOneShot 和 Close → Stop。各房间直接引用同一批 AudioClip，沿用原生预制与现有资源生命周期，未新建音源、独立缓存或加载器。场景卸载沿用 FightRuntime、BattleLaneView.OnDestroy。development 漂移检查仍为 stale，196 项变化未涉及 XRes、XBundleManager 或音频代码，未改共享基线。

## 原生装配及独立复核

原生 Editor 的 InstallReactionAudio 复用 PrefabUtility、SerializedObject 和 finally 卸载，41 个房间保留原 GUID 和既有时间轴，含 39 张地图、竞技场及塔。复核命令为在产品根执行 python -B tools/random-dungeon-resource-rollout/reactions.py。输入和原生计划、结果是 MW073/reactions.json、before-audio.json、audio-plan.json、audio-apply.json。当前版本已经完成装配，无需重写预制。

[ReactionProbe.cs](ReactionProbe.cs) 只进入本机外部观察程序集。独立实例只调用反馈和弹道组件，不提交业务。每个房间检查旧数据、零伤害、四类结果、两个冲突优先级、音量与停止。Play Mode 的 AudioSource.isPlaying 是播放状态证据，不能证明扬声器实际响度。弹道从房间两侧队伍坐标采样位移和队列回收，不能替代战斗中每种挂点和遮挡的画面验证。真实业务另用 R2 的第 17 个合法检查点，选择不同的未消费事件，不改存档、不重新提交已付战斗。

[冻结文件](R3.json) · [独立复验](REVIEW-R3.md) · [音效用例](audio-cases.csv) · [弹道采样](audio-bullets.csv) · [会话](audio-sessions.csv) · [原片区间](audio-pts.csv)。运行 [audio_evidence.py](audio_evidence.py) 复核 R3 输入及本机记录。R2 旧报表在 MW073/R2-before-audio，旧客户端候选摘要保留在 R2.json。

## R3 运行记录

- 41 个房间各 8 个用例，共 246 次播放、82 次静默。6 个原始声音全部命中。音源音量 1、未静音、单次增益 0.5，Close 后停止，临时房间残留 0。40 种弹道各自发生位移，队列回到 0。
- 1080×2400 模拟安全区，实际未消费的 206003 集结，号角 27→26，三路胜。战报保留 5 个暴击结果，第二路 1 次、第三路 4 次。观察器 9143 次采样中有 3 个不同房间音源处于播放状态。音源也用于技能时间轴，不能将三者直接解释为 3 次暴击。格挡、闪避及独立未命中在本场未出现。
- 税 2260，76059 +16、76089 +2、76090 +7、76088 +1。手领普通奖励 70008 +60、70001 +2000，重启后收据仍唯一。原片 clip-000003，战斗 PTS 0.716～66.003 秒，返回及交付 64.297～79.586 秒。clip-000005 重启 PTS 0.710～13.963 秒。五片全部封片。两次保护会话 typed 与完整 namespace 均精确恢复，未遗留备份或录制进程，Unity 停止且未暂停。
- 静态复算仍为 223/223 已启用、23 房间、1561 模型引用无差异。Unity 编译及终态 Console 错误 0。正式 style 无错误、24 条 review，naming 无错误，原始 architecture 仍报 9 个条件编译项。三组符号复核均无问题。
