# MW-024 首次关卡与返回主城

接手本地战斗改造时先读[战斗接入交接](HANDOFF.md)。本页保存原交付及其运行证据。

在主城进入探索，选择霍尔山 1.山脚并点击集结。三个独立相机同时显示森林中的队伍、敌人、生命条和伤害。右下角控制战报倍速。每路结束显示原包胜负标记，全部结束进入三队结算页。回城后点击任务栏领取 400 金币。

## 原包与本地实现

以用户录像 04:20、05:06 的战斗与结算帧为对照。原客户端 Dungeon/GroupBattleController.PreLoad 为每路实例化配置指定房间，装配双方；ToNextRound 推进队列与房间。Miniwow 由 FightRuntime 使用 GameRuntime 生命周期管理加载和关闭，FightRuntime 创建独立 Unity Scene、推进三路播放并等待场景卸载，UIFight 显示相机画面、进度与结算，各路相机和角色随场景卸载释放。Home 保持已加载。

- map_0 的 MeshFilter 路径 ID 指向 rm5.fbx 的 Object002、005、003、004，MeshRenderer 指向 battle-4.mat，BaseMap 指向 battle-4.png。保留四片网格位置与循环 UV，使用内置透明材质。[网格与 UV](map_0.json)
- 英雄使用现有三份 Town Spine 骨骼。怪物使用原包野猪、草原狼、豺狼弓箭手、豺狼人霍尔的 atlas、骨骼和纹理。独立跑入、普攻、受击、退场由各路战报推进。
- 从 GroupBattleMainPage、GroupBattleCom、OverviewTeamCom、GroupBattleOverviewPage、SpeedBtn 读取基础组件数据，并用正式 UGUI 导入和 Metadata 绑定生成产品页面。[布局记录](original-layouts.json) · [界面资源](UIFight.materials.json)
- 产品规则 v2 按两波各三只、随后 Boss 的固定阵容执行。血量、反击伤害、选敌和回合节奏见 propFight.xlsx。原服技能、掉落计算、完整技能特效与音轨未还原。历史 MW-023 v1 契约仍保留用于说明来源。结算页展示真实本地伤害与剩余生命。
- 参考工程整体漂移检查返回 stale。本次核对了相关源码和目标框架方法，未刷新整库基线。

## Unity Play Mode 验收

2026-11-30，Unity 2022.3.61f1，使用编辑器隔离存档准备任务 60111 与三名英雄。测试通过入口事件打开选关页，随后以 UGUI 射线检查并点击关卡、集结、倍速、返回与任务栏。重复领取用任务请求验证收据。验收结束恢复原 PlayerPrefs 并退出 Play Mode。

|场景|观察|
|---|---|
|失败|三路赢 1 路，显示战败。返回后 FightRuntime 已释放，Home 就绪，场景中有 9 个角色。任务 Active，金币 19000。|
|首次胜利|赢 3 路，三路完成后显示胜利。回城时任务 Completed，金币 19000，尚无领奖收据。|
|手动领奖|点击主城任务栏，状态 Claimed，金币 19400。再次提交同一领取请求，余额仍为 19400。|
|重新登录|通关记录、收据和 19400 金币均已读回。重复请求后余额相同。最终回归及重进检查均为 0 条 Unity Console error。|

[战斗画面](lane.png) · [胜利画面](victory.png) · [本次 UnityCLI 记录](scene-evidence.jsonl) · [Unity 实录](first-battle.mp4) · [代码检查](code-report.json) · [架构检查](architecture-report.json)
