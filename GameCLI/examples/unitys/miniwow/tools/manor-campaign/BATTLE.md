# MW-049 战役战斗与回放

2026-12-17，产品基线 `0d62b467`。以下路径从 Miniwow 根目录起算。此记录只签开发侧静态核对、脱离场景的实算和归档往返。Unity 点击、画面、重启和正式轮次另据独立验收记录。

## 来源及产品差异

原版代码位置为 `research/code-study/managed/decompiled/HotUpdate/Zombie/`，属于本机热更新反编译证据。尚无原服务端计算、投放怪物及随机流实现。

|原方法|实际机制与本地接入|
|---|---|
|ManorWarProxy.OnManorBattleChallengeFinishNotice / ManorBattleStart / ManorBattleChallengeVideoRequest|挑战结束通知和视频响应都带 stageId、win、按队索引的 BattleMeta 与玩家结果。挑战成功应答不提供胜利。本地由确认时的 ResolveCampaign 只算一次，保存 FightReport，回放读取同一战报。|
|ManorWarBattleController.PreLoad / WalkInMap / ToNextRound / ToNextFight / MoveToNextRoom / OnMonsterDied|首波双方移动 5 单位，2 秒入场后停 1 秒。后续波只移动敌人 1.5 秒再停 0.5 秒，英雄驻留。每轮跨波累计，敌人死亡增加所属队击杀，胜波停 0.2 秒，末波队伍结束延迟 0.4 秒再等 1 秒。BattleLaneView 仅绑定战役时走此分支，无副本跳跃、金币或离场奔跑。|
|UIManorWarBattleView.OnShow / HandleNotification / OnClickSpeedBtn / OnClickJumpBtn，ManorWarBattleGameMode.Preload / HandleNotification / OnDispose|按原 3 个位置显示队伍，缺席成员没有房间。当地单队只创建第一个摄影机及其角色。原版使用统一战场场景，当前用 UIFight 的原生单位目录、独立 RenderTexture 和 BattleNumberPresenter。倍速为 1 或 1.5，跳过交给页面走同一结束流程。关闭撤销回调，停止 DOTween、Spine 和投影，销毁房间与相机目标。|
|ManorWarProxy.FinishManorWarBattleTeam / FinishManorWarBattle / QuitManorWarBattle，UIManorWarBattleEndView.OnShow|最后一个实际参战队结束才展示总结果。原作使用已下发胜负并加总 killNum。本地首次结束由领地账本核对待结算编号，回放使用独立页面路径，播放组件不写进度。|
|UIManorWarLevelAdjustView，UIManorWarLevelPartyView|个人英雄上限 5，发起前检查主城有上阵者。玩家席位数与英雄数量分离。实体负责资格和确认，战斗入口另外拒绝空、重复、超限、死亡、资源缺失或属性身份不一致的阵容。|

开发参考的 GamePlugin.ReadConfigFiles 根据资源名解析类型、以 GetName / GetData 写入 Excel，产品保留此机制，由已有导表链提供 [正式配置](tables/)。漂移检查返回 stale，未更新参考基线。核过目标 XEntity 的构造和隐式有效性、UIFight.GetRoom / FindModel、BattleLaneView.Open 两个重载以及 Close / OnDestroy，沿用当前秘境多成员投影方式。战役只有本地队长的一个房间，沿用 ArenaBattlePlayback 的实例所有权，不进入集结、秘境、塔或竞技场的结算。

## 本地计算规则

1. `HomeVillageEntity.Campaign` 传入确认时实际英雄与 `BlacksmithEntity.CaptureAttributes`。后者包含等级、星级、技能、实际穿戴、词缀、圣印和领地祝福。沿用 FightRuleSnapshot 的属性深拷贝和 FightResolver.CreateAlly 的当前血量折算，战斗损耗只发生在对局对象中。按英雄实例读取已学技能，避免写入共享模型技能列表。
2. 本地选择 `propFight.xlsx` 的 FightRule 201001，计算版本 4、行动序版本 5。战役源表单列 TeamSize、WaveMonsters、ActionGap。前两项怪物模板来自已有 30005 和 30001，顺序为 30005、30001、30001、30005、30001，复用已安装的模型、挂点和普攻。原战役表 Attribute 的 200016、200017、200004、200006 为领地收益，不能用作怪物攻防。RecommendPower 保留表值，原版及本地列表均显示 CombatPower。
3. 每波容量 N 取配置的怪物行数，末波按剩余目标截短。在本地归一化单位内，每只普通怪 HP 取 `max(1, ceil(sqrt(CombatPower / Kill) × N))`，攻击取 `max(1, floor(HP / N))`，普通模板护甲 0。用平方根将跨数量级的原战力折算到可计算的攻血量级，实际伤害仍由技能、护甲、状态与反应决定。第 1 关战力 12413，目标 50，容量 5，每只 79 血、15 攻。该离线平衡公式与波表属于产品实现，未经原服对照。
4. 同一 attemptId 经战斗底座的 FNV 初始值派生本场随机流，波间保留英雄血量、冷却、增益、轮次和随机状态。沿用 PrepareMechanics → OrderParticipants → TakeTurn → 最终 ClearMechanics。仅在本轮两方均有存活者时继续。20 回合预算覆盖所有波次。负实例号全场唯一，按实际致死伤害去重累计，含失败末波部分击杀。达标即胜，团灭或回合耗尽且未达标为负。无时间、次数、主城血量或经济写入。
5. 战报格式 7，原有枚举后追加 ManorCampaign。冻结地图键、关卡、目标、回合上限、角色、装备、属性、技能、动作、目标、效果、播放参数与胜负。CampaignRecord.Freeze / Read 使用压缩归档，每次解码分离实例。ManorCampaignPlayback 读取冻结信息，不再查表重新计算。场景使用 `Assets/Data/Widgets/Explore/Scenes/explore_map_{0,1,3,4,5,7}.prefab`，按原 Map 字段映射，替换默认房间的背景。原始布局和特效由现有 BattleLaneView 与素材目录提供。站位轻微随机只属既有镜头表现，帧级画面一致性未签。

## 隔离证据

本机目录 `client/Library/GameCLI/ManorCampaign/battle/`。工具 `full.ps1` 用本机 Unity 2022.3.61f1 的 Roslyn 与 Bee 响应文件，另设输出和离线入口 Full.cs，产出 full.rsp、Full.exe 和 fullbuild.log。Mono 在编辑器外只读官方 bytes 和既有检查点，未进 Play，未操作用户原档。初次在开发中的全工程缺少其他系统新增文件且夹具误用无参构造，改用 HeroEntity(saved,id)，先按 HEAD 隔离非 Battle 代码跑通，再对当前完整客户端脚本及新增文件复跑并增加逐波身份、压缩回读。后一跑为下表依据。

- 输入为 `client/Library/GameCLI/Continuous/Mystic-R3Entry/20261217-034552-cef66e36/checkpoints/00012.json`，SHA256 `6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e`。沿用历史辅助链，直接选取实际部署顺序中前五名存活者 127、125、139、129、133。未给资源，未写部署。每关独立调用解析器，绕过解锁仅用于隔离逻辑测试。
- `Full.cs` SHA256 `870ba7b2c019b01e8de387c664e2a2d85418341fc559a2f69d5ff8b1b18a9720`，`fullresult.log` SHA256 `7f359109e12ef0852232b88196a40235c33a98c375aeafa64388384fca3fa9a6`。500 行均实算并验证每波行动者和受击者归属、冻结播放参数、回合上限、目标与结果、地图、压缩到 JSON 再解码全报告等值。首尾关同身份重复计算等值。输入存档及共享模型技能表序列化前后相同。

|隔离用例|实际结果|
|---|---|
|空队、重复、6 人、未知关卡|拒绝|
|1～6 关，覆盖六个 Map|各 50 杀、10 回合、75 动作，胜|
|第 50 关|47 杀，20 回合，负|
|第 100 关|5 杀，9 回合，负|
|第 500 关|0 杀，1 回合，负|
|13 位已部署英雄各自单人首关|均负，127 为 20 杀，139 为 34 杀|

代码检查调用现有 `tools/manor-resource-system/verify.mjs Battle`。本机仅有 .NET 10，进程内启用 DOTNET_ROLL_FORWARD=Major。修正一次 OX018 后 `client/Library/GameCLI/ManorResource/check-1797481315969-Battle.json` passed。脱离场景编译有两个已有 CS0108 警告，分别位于 UIGrowthTrial 与 RecruitCallingView。以上不替代真实战斗过程、UI 审片、章节领取、存档恢复或自然经济验证。
