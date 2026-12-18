# MW-073 原始证据与装配依据

R3 按后续授权扩展了共用受击声音和战报标记，参见 [音频源码与原生装配](AUDIO.md)。下文记录 R1、R2 依据。

## 输入版本

产品从 main 的 c06fd7bd 开始。上一批 106009～106016 已包含在该提交中，01f4490d 是其父提交。初始 git diff 为空，未跟踪的全游戏盘点、提示词等仍保留。实时 MW-073 初始 planned，MW-072 已完成，本单无既有轮次。工作区使用独立 client，Unity 项目身份与 MiniwowAndroidBuildSetup.RequireIdentity 一致。

资源只取用户工作区的 DefaultPackage_106.202611191278.bytes 与 Continuous/cache106，主清单 1427 包。按 [包索引](resource-bundles.csv) 回查直接与传递依赖 170 包的长度、MD5、SHA256 和 CAB。按 [资源清单](resources.csv) 追溯容器路径、对象 pathID、FGUI item、目标 GUID 及引用。未调用游戏线上服务。

## 原版到本地

下列原代码相对 research/code-study/managed/decompiled/HotUpdate。原表相对 research/config-study/tables。客户端没有原服抽取、掉落与刷新实现，仍按 [MW-072](../random-dungeon-system/DELIVERY.md) 的本地规则处理。未改随机数、权重、任务或结算逻辑。

- Zombie/LevelProxy.RequestAdventureInit 读回实例，OnAdventureRandomEventCreateNotice 和 RemoveNotice 维护事件集合。UIExploreMapView.CreateRandomBossCom 以 defId 查 tbadventurerandomevent.TypeEffect.BattleId，建立 Level/MapCell 的图标、品质和完成控制器。UIBattleSearchView 调用 RequestAdventureRandomEventRefresh。地区和等级用 tbbattlearea、tbadventurerandomeventlevel，普通派遣的 tbadventureevent 与随机战斗分开。
- UIBossEntranceView.InitBoss 查 tbbattle.MonsterShow 和 tbmonster.Model，显示 battle_idle 并读取 RewardPreview。原 Transform 为空时偏移 0、缩放 1.3，涉及地区 18～20 各前三场。其余按原 Y 和缩放对 201001 做相对换算，沿用原生入口的 1.5 倍坐标。集结按钮先查实例、已集结、费用与队伍，再调用 HeroProxy.GroupMatchRequest 传地区、战斗、实例与税率。LevelProxy.RequestAdventureRandomEventReceive 对应领取，TaxProxy.RequestSubmitItem、RequestReceiveTax 和 RequestDailyReport 分别处理上交、税款和日报。
- Zombie/DungeonProxy.EnterGroupBattle 用 GroupBattleRequest 接收各路 BattleMeta，通过 BattleUtility.BattleMetaToData 建战报。RecordProgress、ReconnectGroupBattle 处理进度与重连，FinishGroupBattle 等全部路完成才发 GroupBattleRecordFinishRequest，QuitGroupBattleScene 返回 Building_sdc。产品用已冻结报告、已付状态、提交收据和异步卸载，详见 [消费者](CONSUMERS.md)。
- Battle/BattleMonsterEntity.Init 从 SoundID 读取 tbmonstersound，GetNormalPlayId 取 AttackPlayId。Block、Evade、Miss 和暴击 Injured 用 PlayRandomSound。126 项 tbskillplay.Sounds 均为空，发声分支与时间轴独立。当前普通攻击的命中由配置时点驱动，不能从 Spine 事件轨推导。tbmonster.Skill 全空，没有本批新增的主动技能、Buff、目标选择或效果执行器。
- tbbattle.NormalMonsterGroup 后接 EliteMonsterGroup，按 tbmonstergroup.Monster 原顺序保留 7 身份。旧 RESOURCE-STATUS.csv 的地区 6 记录不能用作模型映射。206003 为组 10169/20169，怪物 31177～31183。206005 为 10171/20171，怪物 31191～31197。详见 [事件矩阵](events.csv) 与 [怪物矩阵](monsters.csv)。

## 资源制作与回收

development 漂移报告在 client/Library/GameCLI/MW073/drift.json，共 196 个变化条目。XRes、XBundleManager、GamePlugin 与 e2cs 未列为变化项。保留共享基线，未用旧结论覆盖当前目标实现。沿用 GamePlugin 和 XAppConfigure 的正式表装配。战斗房间直接由 UIFight.GetRoom 按 roomPaths 与 stageRooms 同索引解析，FightRuntime.OpenRooms 实例化，退出使用 SceneManager.UnloadSceneAsync，BattleLaneView.OnDestroy 清理。此处无需另建 XRes 缓存。未验 Player 打包热更新。

[prepare.py](prepare.py) 复用 MW-056 的解包和 NativeGeometry，取原 skeletonScale、骨架初始姿态高度与原网格 Y 比例。1386 高度来自 100 种增量模型、96 个不同结果。野猪 91 保留已核实的图集尾字母修正。新地图沿 CreateScenery 使用原网格、UV、材质、贴图、层级、team_0/1 和 rooms，复用现有战斗框架。map_30 只增量绑定。BindRandomArea 与 BindMineTimeline 同时处理整数效果表和字符串粒子表，BindMysticMonsters 仅重绑同一二进制的真实比例变体，涉及 689 个战斗身份和 131 个预览。未改共享骨架。BindAreaPreviews 一次编辑入口，BindPage 追加房间。编辑对象通过 finally 卸载。

[auxiliary.py](auxiliary.py) 依据 FGUI CharacterIcon/MonsterHead 的 item、原尺寸和偏移恢复缺少的头像。复用旧 1、5。原音频容器内为 M4A，按原采样解码为 PCM WAV，导入后核 AudioClip 长度。已有消费者使用图标和 Spine 预览，头像储备与音频文件不等于已在界面展示或完成播放。
