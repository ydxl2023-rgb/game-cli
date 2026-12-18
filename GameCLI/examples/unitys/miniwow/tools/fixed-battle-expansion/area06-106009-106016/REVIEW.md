# 独立核验

范围为 Miniwow client 的 106009～106016。审查人未参与产品实施，不控制 Unity。实跑由唯一操作者生成，独立审查读取原始 CLI、检查点、录像审查结论和提交候选，另在隔离 Mono 进程调用正式程序集。轮次以 [唯一台账](ROUNDS.md) 为准。

## R1 总判 incomplete

候选 [R1.json](R1.json) SHA256 为 `2bcc4661f7ea7333e8b1bb7a2511ace316295cba34e3b758f809e954b2c9b098`，交接时 147 项逐文件匹配。业务原件在 `client/Library/GameCLI/Continuous/DFIX-R1/20261218-021412-bfa9f893`，下文的 DFIX 指 `client/Library/GameCLI/DFIX`。输入是 MW056-R3B 的 00061，保留历史辅助性质。

|核验项|结论|证据、边界及复验要求|
|---|---|---|
|8 关配置|passed（地区说明另列）|独立联接 tbbattle、tbbattlearea、tbmonstergroup、tbmonster、tbskillplay、tbheroskill、tbheroskilleffect 与正式表。入口和规则各 +8，三路和波次各 +24，模型和技能关系各 +64，表现 +2，结算 +6。106012/106016 已有结算定义。默认原服数据缺失，沿用 v4、顺序 5、格式 6，投影每关 3 普通、1 普通加 2 精英、1 首领，非每场打满全部候选身份。旧记录逐行与 01f4490d 比较未变。|
|地区说明|failed|BattleEntry 8 个新增行的 DescriptionTextID 18510002 是黑铁矿脉文案。UIBattleEntry.Invalidate 直接读取该字段。原 UIBossListView.OnShow 用地区 6 AreaDesc，开头为“越过那道门后的第一段路”。需改表、导出及重新看列表。|
|模型与表现静态链|passed|直接读 cache106 九个模型包，原骨架字节、缩放、Unity room GUID、按身份定位的骨架、Atlas、材质、贴图、四个挂点、网格变换、11 个动作键与特效引用。初次脚本仅认 Skeleton.asset，8 关首个普通怪判错。交接后只读核对 BindMysticMonsters 的实际绑定，87/90/91/62 分别用 0.013/0.012/0.012/0.008 的 MysticSkeleton，共 31 个身份。旧数组保留。独立核验脚本在 R1 结束后修正这一判据。|
|50130 原件|passed（静态）|原攻击 80028 命中 0.15 秒，技能 8000028 两次 800002801，系数 8500，命中 0.8/1.3 秒。均无弹道。DFIX/animation-events.json 骨架 4.2.43，攻击、技能、出生、受击、死亡、待机的 Spine 事件为空，命中由表和 BattleLaneView.ImpactTime 推进。原 scale 0.01，网格比例 0.078638412，测得高度约 2.417858。速度、可见动作和释放需看实际战斗。|
|106009、106010、106011|passed（业务）|transactions.jsonl 的 00002→03→04、05→06→07、08→09→10 对应出发、结算可见、回城。原始战报核对 15 人的三路身份与槽位，逐波怪物与房间吻合，均 3 胜。70047 从 174 到 176、178、180，70008 从 20030 到 20130、20230、20330，83101 保持 0。结算可见即到账，返回后收据和奖励不变。三关敌人均未出手。见 DFIX/review-run-R1.txt。|
|106012～106016 及重启|incomplete|见 DFIX/R1.log。106012 出发后 clip-000003 的采集时戳不递增，中断后收档，整批断言无法通过。00011 与 00012 同哈希，较 00010 多 106012 的集结记录及医院、旅店变化，最近战报仍 106011，通关、战斗收据、道具未变。未把未提交场次判败。|
|独立资格、收据及消费|passed（已覆盖部分）|见 DFIX/review-consumers-R1.txt。[隔离脚本](review_consumers.ps1) 以 [ReviewConsumers.cs](ReviewConsumers.cs) 在 Mono 读取真实归档，未装配 PlayerPrefs。MW056-R3B 的 00054 未过 106008，8 关均 Locked。R1 的 00001 仅 106009 开放，00003、06、09 各多放一关，已过关仍通过 Check。CanUpgradeSettlement 在 106010 前为 false、后为 true，未支付村庄升级。106011 后 UpgradeLevel 53 因 83101 为 0 返回 Insufficient。重复提交当前战报、迟到的前一场战报均返回 false，序列化村庄不变。|
|存档保护及停机|passed|独立核对 protection.json 所列三组镜像逐字节相等和 SHA256，typed-backup 与 typed-restored 指纹逐值、完整命名空间规范哈希相等。restoration.json 无活动备份、无录制 PID，Editor 停止且未暂停。终态 Console error 0。|
|代码与架构|passed / incomplete|DFIX/check-1797559817666-all.json 无 error，10 条 OX017 和 14 条 OX020 位于未改源码。architecture 原报 9 个 OXA_CONDITIONAL，状态 incomplete。DFIX/symbols.json 对无符号、UNITY_EDITOR、DEVELOPMENT_BUILD 三种条件分别分析 661 文件、22 系统，未见违规。Unity compile2.json 编译完成、console2.json 错误 0。人工核查 Editor 请求配对、InstallFixedBattles、BindRandomArea、BindMysticMonsters、BindMineTimeline 及 finally 卸载，无新增关卡专属运行分支。|

### 复用及局限

- 复核原 UIBossListView.OnRenderBoss / SelectLatestBattle、UIExploreMapView 固定位置、HeroProxy.GroupMatchRequest、GroupBattleController.CreateMonster / ToNextAction、BattleGroupBossEntity.Birth / Die、DungeonProxy.FinishGroupBattles。Level/BossListPage 的 List、DropItems、CombatPower、GatherBtn 以及 GroupBattleOverviewPage 的三队、奖励与返回按钮是对照依据。静态资源和账本不能替代动态验收。
- 未改流程参考 [MW-068 的逐项记录](../../battle-system/acceptance/whole-81-readback-r03/MW068-81.md) D01、D04、D09、V10、O05、S03～05、S09。历史加载失败、取消、迟到回调及随机战覆盖范围只限旧机制。当前新关卡若未实际触发相同异常，不计新增实跑。R1 缺少 106016 动作、胜负、失败重试与材料消费证明。
- 只读工具 [review_config.py](review_config.py) 对照源表与原件，按实际缩放识别变体。[review_run.py](review_run.py) 对单次连续链检查 SHA256、阵位、每路身份、首通、返回、重启与恢复。R1 仅到第三关，末尾完整链断言按预期未过。`DFIX/review-between-R1-R2.txt` 采样于修改工作簿、正式重新导出之间，不能用于签收任一候选。

## R2 业务与恢复 passed，预览 failed

[R2.json](R2.json) SHA256 为 `ce0dc39f2c52cd409afea878ae28a772d0978e9108bee83ab26342cbea01f1a2`。151 项在交接和运行后逐一匹配。实跑原件位于 `client/Library/GameCLI/Continuous/DFIX-R2/20261218-022305-3140aa53`。532.805 秒。仍从真实 MW056-R3B/00061 开始，R1 的未结算出发没有用作新输入。

|核验项|结论|证据|
|---|---|---|
|配置与资产|passed|DFIX/review-config-R2.txt。逐一比对 106008 和新增 8 关。说明已改用 18510006，原表地区 6 文案匹配。两张地图与 R1 哈希相同。既有 130 个固定入口中 126 个 v4 奖励数组与原件的 ID、数量、顺序相同。|
|代码、预制与框架|passed / incomplete|复查 UIBattleEntry.Invalidate / ShowFirstClear、VMBattleEntry.dropItems、SyncScrollRect.Add / Remove、MiniwowBattleStageListSetup.InstallRewards。使用原始 DropItems、Viewport 模板及独立 Content，加载内容后按实例解绑回收。DFIX/boss-items-apply.json 的 Metadata 38/38。ui-compile、ui-console 完成且错误 0。check-1797560553963-all 通过，24 条原复核项不涉及新代码。架构 9 条条件分支仍 incomplete，symbols2 对三种符号均无违规。|
|实际战斗|passed|DFIX/review-run-R2.txt 及 [逐关表](results.csv)、[三路表](lanes.csv)。逐关比对 gather、playing、fixed-settlement 的场次与归档，出发中心射线、起始未结束及最后完成均吻合。106009/012/016 为 1 倍，其他为 2 倍。每关各 3 份匹配的房间实例，24 路全胜。106009～015 每路 5 英雄，未见敌方出手。106016 通过手工撤阵留 149、153、152 各一路。|
|50130 双动作|passed（业务）|00025，逻辑第 2、3 路按显示序为上、中路。第 5 回合 8000028 各按 0.8 和 1.3 秒的索引 0、1 消费 800002801 两次，153 生命 329463→329456，152 生命 505→499。第 6 回合 80028 的 0.15 秒命中分别减 8、7，最终为 329448、492。第一路未见 50130 出手。画面以 [独立媒体记录](MEDIA.md) 为准。|
|奖励、顺序与重启|passed|29 个检查点逐一核 SHA256 及父哈希。00003、06、09、12、15、18、21、25 已分别提交且关闭结算后保持。每次 70047 +2、70008 +100，106012 及 106016 另有 83101 +1。00001→00029 余额 174/20030/0→190/20830/2。战斗收据 100→108，通关 122→130，任务收据始终 326。00027→00028 完整重启，00029 返回地图后战报、通关、收据、目标余额相同。|
|真实消费者|passed（离线隔离）|DFIX/review-consumers-R2.txt，正式 Assembly-CSharp MVID ccf4c73e-70c1-4ea6-91ca-4fbbfd48149e。直接读 00001 与结算、重启原档，逐关调用 BattleEntryEntity.Check 核前置，106010 使村庄 17 资格由 false 变 true。106011 后探索升级 Insufficient。106012 后在分离的内存对象调用 ExploreEntity.UpgradeLevel，53→54、83101 从 1 到 0、70008 从 20430 到 20480。106016 后同法 53→54→55，83101 从 2 到 0，70008 从 20830 到 20930。逐档重送当前战报和上一战报均拒绝，村庄序列化结果不变。没有发起在线调用、改写存档或用辅助余额证明自然经济。实跑仍为村庄 16、探索行 53。|
|用户档与收尾|passed|三组双镜像逐字节和 SHA256 匹配，typed 指纹与完整 namespace 规范哈希在恢复后相等。无活动备份、录制 PID 或恢复错误，Editor 停止且未暂停，final-console 错误 0。|
|首通预览|failed|媒体片 4 的 51.400 秒可见三格无数字、下沿压推荐战力。另查 101001～101004，规则 v2/v3 用标量 RewardItemID、ExtraRewardItemID，R2 新预览只枚举空数组并停用旧样例，导致四个前序入口无奖励预览。81001 有哨子图标、品质 3，原 QualityFramePath 空。需按 FightResolver 当前版本分支复核旧关和新增关卡的数量、图标和布局。|
|未发生的异常|incomplete|缩编后 106016 仍三路胜，未产生本批真实败场，不能签收新增关卡实际战败再试。未把 R1 工具中断当作主动退出。未改机制的历史覆盖见上节，战斗中断、加载异常、主动退出和连点等须单列证据适用范围。|

## R3 最终复核

[R3.json](R3.json) 的 SHA256 为 `5efef55d1be699361bf8351a196af4d0d3734c201c6385ee7bf8687b9ab369af`，交接时 152 项均匹配。相对 R2，产品变动仅在 UIBattleEntry、对应预制与 Editor 生成器。战斗配置、解算、结算和两间战场不变，复用 R2 八关的实战、存档、消费者及 [媒体结论](MEDIA.md)。R3 原件在 `client/Library/GameCLI/Continuous/DFIX-R3/20261218-023713-fe99c62d`。

- **奖励预览兼容 passed**。用项目 Mono 读正式 Assembly-CSharp（MVID 5f5839d7-94e2-4559-8170-946ee57fd0ca），对全部固定关逐关反射调用 UIBattleEntry.FirstClearItems、FirstClearFrame。DFIX/ReviewPreview.cs 和 ReviewPreview-R3.txt 记录实测。130 关共 287 个奖励的 ID、数量、同品质次序均与真实 tbbattle.Reward 一致，图标与边框均存在。101001～101004 的旧标量恢复，81001 解析到同品质唯一 common_bg_24，106008、106012、106016 的三项均为 70047×2、83101×1、70008×100。未来同品质有多种框且缺少单独配置时，Single 的唯一性需再验。
- **布局与绑定 passed（抽查）**。原生生成器启用模板 Quantity 节点及 Text，按原组件相对坐标重排推荐战力与集结。DFIX/boss-items-apply.json 的 Metadata 为 38/38。实看 preview-7-106009.png、preview-4-106012.png，二格及三格数量完整，618459、653153 均可辨，物品下边沿与推荐战力已分离。完整画幅与动态另以 MEDIA 记录为准。
- **规范与编译**。ui-compile 和 ui-console 编译完成、错误 0。check-1797561354366-all 为 passed，历史 24 条 review，架构原报仍为 incomplete，同 9 个 OXA_CONDITIONAL。symbols3.log 的三套符号展开均未检出违规。
- **复战失败 passed**。以上轮 00029 为源，sha256 逐项核到本轮 00001。预览切换 00002 未改通关或任务。00003 真实部署 176、153、152 各一路。106016 的 00004→05→06，176 首波第 2 回合败，其余两路胜，总计 2/3，真实判负，rewardCount=0、grantedRewards=[]。场次收据从 108 到 109，通关保持 130，任务收据 326，70047/70008/83101 保持 190/20830/2。战败后已从实际界面重新部署 15 人，00007→08 再次出发。
- **失败后重试、防重与恢复 passed**。00009、00010 重新三路全胜，收据 109→110，首通奖励未重发，通关、任务及三项余额未变。DFIX/review-replay-R3.txt 和 review-consumers-R3.txt 分别核原始链、正式程序集重复提交。保护三组双镜像哈希、typed 指纹、完整命名空间规范哈希相等，活动备份和录制 PID 均空，Unity 停止且未暂停，最终 Console 错误 0。

**结论**：新增八关、修复预览、实际复战和恢复通过。独立媒体逐张核十次预览切换，详见 MEDIA.md。历史共用异常仅沿用已列原证据，保留架构原报 incomplete；未新增证明本批主动退出、重复点击开始、加载失败的独立场景，不扩大为全项签收。第 3 轮停止。
