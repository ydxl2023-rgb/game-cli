# MW-073 独立整体验收

验收方为未参与实现的独立审查代理。唯一 Unity 操作者提供原始录制和逐次业务快照，审查方复算冻结内容、原表、工作簿、导出、原生序列化数据、运行快照并独立审片。工单轮次以 [ROUNDS.md](ROUNDS.md) 为准。下列本机证据均相对 client/Library/GameCLI。

## R1 · incomplete

[R1.json](R1.json) 的 SHA-256 为 2d72dc3822172770b54c58ec78ddb305bc20fc28cab1013161d6f93c9a7e3502。独立逐项复算 487 个文件，差异 0。参考检查为 stale，保留基线。此次复核没有更改产品或操作存档。

|验收方面|判定及原始依据|
|---|---|
|事件及正式配置|passed。独立按 tbadventurerandomevent.TypeEffect.BattleId 查 tbbattle，按 Normal、Elite 及 tbmonstergroup.Monster 原顺序展开。223 事件、20 地区、5 品质、223 战斗、23 地图、446 组、1561 独立数值身份。直接核对 propExplore 和 propFight 的启用及高度、导出事件地区与品质、号角成本、奖励、三路、五波组权重与数量、怪物、播放和房间路径。223 项启用，地区 20 有 14 项。206003 使用 10169、20169 两组，206005 使用 10171、20171，旧 MW-072 CSV 中的相同怪物列表不可沿用。|
|装配与表现|静态 passed，动态 incomplete。核 UIFight 的路径与房间 GUID、UIBattleEntry 的预览对象和真实 SkeletonDataAsset，逐怪核 monsterIds、nativeModelIds、textModelIds 与播放键，另核 AdvanceCastTimeline 实际消费的 sourceParticleKeys 和 sourceParticlePrefabs。126 种攻击中 60 种有施放粒子、40 种有弹道、26 种均无。原 Skill 为空，未发现额外主动技能或 Buff。MW073/sample.json 每房两次 PrefabUtility 加载，场景总数恢复。126 套 Spine 经 clip.Apply 采样，均含 attack、battle_idle、run、hit、evade，4 套有 death，未采到 Spine 事件。命中按原表 HitTimes，不能把采样替代战斗时序、弹道、掉血、道路遮挡和退出清理。|
|原生资产、规范与架构|原生引用检查 passed。119 头像与 8 声音中 125 个与导入文件哈希相同，另两张既有 monster_head_1、5 与原 FGUI 裁剪图逐像素相同。原 BattleMonsterEntity.Block、Evade、Miss、Injured 的随机声与 FightPlay 时间轴分开。仅导入 30002 音频不能证明实际派发，该项 incomplete，退基础战斗。Editor 通过 AssetDatabase、PrefabUtility、finally 卸载，未引入运行时机制。MW073/compile4、console4 与终态 Console 无错误。style 有 24 条 review，naming 无问题。architecture 原报 9 条 OXA_CONDITIONAL，symbols 在空符号、UNITY_EDITOR、DEVELOPMENT_BUILD 分别为 0，保留原报，未作全平台通过结论。|
|真实业务及 UI|地图通过，升级工具 failed，相关业务 incomplete。对照原 UIExploreMapView.CreateRandomBossCom、UIBossEntranceView.InitBoss、UIBattleSearchView.RefreshBattles 与 FGUI 原组件 MapCell 158×248、BossEntrancePage 720×1560、RandomBattleCom 93×191。Continuous/MW073R1/20261218-032850-c3364f4c 内四档及 2400 模拟安全区 5 份 events 截图、009/013/017/021/025 cells，每份 3 个事件中心首射线均归属自身。片 3 本地 PTS 17.700 仍在主城，17.932 地图进入，18.318 标题与按钮呈现，18.55 左右稳定，之后未打开等级页。failure.json 指出引导定位器 guide-absent，升级未派发，不能判定产品拒绝升级。后续搜索、战斗、三路掉落、税点及重启未验。|
|存档安全|本轮恢复 passed。保护档 typed 和 completeNamespace 分别与独立镜像及登记 SHA-256 一致。restoration.json 的 exactTyped、exactNamespace 为真，无活动备份、录制进程或恢复错误，Unity 已停止且未暂停。3 片封片各为 189、114、1403 帧，均无低变化告警。|

审片缓存位于 MW073/review-MW073R1-2。原版 GroupBattleController.CreateMonster 取角色原 Model 和阵位，GroupBattleController.OnMonsterDropItems 与 DungeonProxy.FinishGroupBattle、UIRandomGroupBattleOverviewView.SetTeamItem 分开逐路物资和整场结束。产品按 ExploreEntity.DrawEvent、BattleSystem.OnRandomEvent、HomeVillageEntity.RecordRandomAssembly、FightRuntime.OpenRooms、FightMaterialDrops.Assign、ClaimRandomEvent 与税点交付复核。任务 64221 原条件是地区 20、参数 0，产品 ReportSearchProgress 另报分区胜次，未开放任务或裁决计数口径。下一轮只补失败与未验项。

## R2 · 独立复验签署

[R2.json](R2.json) SHA-256 为 a61932c84462fbf0217f4a0381a0396083e503505a03f0e272901f1a4e45595d，487 文件逐项复算相符。仅 candidate.py 改动，已核 MW073/R1-candidate.py 与 R1 冻结值相同。R2 使用真实绑定的 ExploreLevelClick 和 UpgradeClick，复用 R1 已通过的四档检查。产品和资源沿用 R1。独立读取原 4 个地图包并校验 MD5，23 张地图共 274 个子节点名称、层级及局部变换与正式预制一致。相对 Git 索引，两张导出数据表仅 1386 个高度与 198 个启用位改变，固定战止于 106016。

**真实业务代表 passed。** 本机 Continuous/MW073R2/20261218-033115-5e50794e 的检查点 1 至 17 来自 D-FIX 历史隔离输入。地区 6 等级行 53→54→55，83101 数量 2→1→0。8 次实际搜索，83009 从 127 到 119。首搜得到事件 25，stage-206003 的 preview、paid、settled 三个快照表明 83008 从 28 到 27，扣费时未写胜利收据，结算后新增一笔，重启后仍为一笔。三路各五波，三胜。逐项汇总当次 15 条税点记录，税额 1985，全部提交。76088、76059、76090、76089 分别增加 3、9、7、3，手领普通奖励 70008 增 60、70001 增 2000。核对归档快照和第 8 个检查点增量一致。预检 Continuous/MW073Pre/20261218-031924-93f08cb6 的既有 206001 同样一次扣费，战斗收据总数 110→111，重启成功。预检只支持既有路线回归。

**动态代表部分通过。** 独立审片缓存 MW073/review-MW073R2-0，片 1 时长 177.169 秒，4252 帧。片内 10.2 和 17.9 秒可见两次升级，25.3 秒搜索页，32.152 秒蜘蛛预览，40.19 秒集结入口传送，44.209 秒起三路 map_30。47.500 至 49.458 秒细查可见敌我相对站位、血条、闪光、受击变白、伤害数字及倍速切换。83.8 至 84.482 秒从战斗过渡到按队展示的战利品，86.4 秒已回城，100 秒可见领取反馈，158.9 至 170.4 秒可见重启及回城。战报第一路第一波有 31177/30054 和 31178/30055，第三波有 31178/30055，均为 0.25 秒命中点的无弹道攻击。画面未逐帧匹配每个攻击 ID，不能证明全部表现和音效。第二次运行已封片，无低变化告警。独立核对本轮 typed 和 completeNamespace 两份镜像及哈希均相符，恢复回执两项 exact 为真，无活动备份、录制进程或恢复错误，Unity 停止且未暂停，终态 Console 错误 0。

**整体 incomplete，不签 done。** 206005 已具品质 4 权重，8 次合规搜索未发现事件 27，未实战。地区 7～20 无自然通过证明。地图与骨架独立加载不覆盖全部实战入场、道路遮挡、战斗中释放或 40 种弹道。随机受击声派发缺口仍在基础系统。本轮未新增失败、取消、重复提交、已付待处理恢复及异常中断实跑证据。未发现可凭反复抽取或重做同一配置解决的新增资源错误。保留未验范围和旧单历史，不建议为已知缺口耗用额外轮次。
