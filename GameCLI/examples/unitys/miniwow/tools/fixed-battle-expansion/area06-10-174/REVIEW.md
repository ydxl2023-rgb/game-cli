# D-FIX 第二批独立验收

本批唯一目标为 examples/unitys/miniwow/client。开发和 Unity 操作由主控负责，独立验收只读候选、原版、原始 CLI、隔离运行证据并自行复算。下文 F 指 client/Library/GameCLI/Fixed174，C 指 client/Library/GameCLI/Continuous。没有操作用户存档、调用 Unity 或调整正式数据。

## R1 候选与范围

2026-12-18，main a2c0e8ac4 上的 174 关统一 [R1 候选](R1.json)，SHA256 为 2f5cc59868dd16d7de9e5f8ff42903e8f0b6e09019bbc4e16238458d367b6732。

**工具冻结完整性 failed。** 14:02:11 的候选共 374 项。独立读取时 373 项相符。校验脚本 verify_assets.py 在 14:02:20 变为 9795fe61a635c97b924878df804c4743804c270e6f94001d6c9fe8ac71639025，冻结值为 b0c5f87b11526dd7fc31b6ee50aa98ad55b2db902f23d5b25b8e2938f1a966cb。见 F/review/ind.log。开发方说明增加了死亡反馈只读断言。本轮不采纳变更后脚本的通过标志。原始工作簿、导出、产品代码与原生资产哈希未见漂移。独立脚本均在 F/review 内，不属于交付候选。

## 原始机制与正式内容

- **passed，配置 174/174。** F/review/ind.py、ind.log、R1-config.json。独立读取 research/config-study/tables 的 tbbattlearea.Boss，按原顺序和全部正式固定入口比较。原表 804 个，入口前 304 个顺序吻合，差集 500 个。第 40 章 NextChapterID 仍为 0。地区 6～10 增量为 14、40、40、40、40。地区 6～11 的 PassedBoss、ServerDay 与 ExploreArea 的 RequiredBossIDs、RequiredServerDay 一致。检查了前置次序、场景、名称与地区说明、推荐战力、奖励、胜路数和结算表终关。
- **passed，敌方配置与装配。** 同脚本独立展开 348 组、1,392 个身份、42 种模型、7 个技能、49 种表现、10 个投射物参数。对照 tbmonster、tbmonstergroup、tbheroskill、tbheroskilleffect、tbskillplay，检查三路、三波身份与血量、怪物数值、技能及效果顺序、动画名和时间、命中时刻、施法粒子、子弹发射时刻与移动时间。实际使用既有本地战斗规则，普通组前三人、普通首人加两名精英、首领三波，对应原表波次范围的本地投影。原客户端不能证明服务器抽取和随机掉落。逐关首通仅取 Reward，70047 共 348、70008 共 17,400、83101～83105 分别 3、10、10、10、10。余额签收仅按后文真实回执。
- **passed，工作簿与原件核对。** F/review/excel.py、excel.log、excel.json。读取 F/before 备份和正式工作簿，原行内容保持，语言表原 9,370 行含表头全部保留，导出后 9,498 行。入口和规则各加 174，路与波各加 522，怪物及其技能关系各加 1,392，播放加 12，结算加 130，固定文本加 134。逐行比正式 bytes，14 份相关导出也与 e2cs 暂存核对。另从 [资源矩阵](resources.csv) 逐项独立复算 525 个目标文件、525 个 GUID 及 90 个缓存源包的 SHA256 和关联。Excel 只读库提示历史工作簿缺默认样式，此项只核数据，没有逐格签收视觉样式。
- **passed，10 图隔离基础加载。** F/fixed-expansion-plan.json、fixed-expansion-apply.json、fixed-expansion-sample.json。Editor 通过 CreateScenery 使用原始网格、材质、层级及队伍位置，BindPage 加入 UIFight。SampleRandomRooms 在独立预制场景每图两次装载和释放，采样 42 个骨架。独立解析原生 prefab 并核对每个身份的骨架、原生模型及文字挂点键和所需施法、命中与弹道引用。与 F/before 对比，7 张旧图原怪物绑定和效果映射保留，3 张新增图为 map_29、map_33、map_36。此处不签全部画面的遮挡、GPU 特效、混音或自然入场。
- **passed，声音身份。** 原 BattleMonsterEntity 的 Block、Miss、Evade、Injured 与 tbmonstersound[30002] 对应两种格挡、三种未命中、一个暴击声。10 图都有 0.5 的受击音量、非空声源引用及对应数量的片段。57 名 HeroResource 均有 BattleReady 与原生挂点。tbhero 137、138、139、140、146、153、154 属 tbherosound[4]，DieSound 和 FleeSound 为空，扣除后其余 50 个身份与 voicedHeroIds 精确吻合。BattleLaneEffects 在该数组内查找才派发死亡或撤退片段。未据静态绑定认定耳听通过。
- **规范 passed，架构 incomplete。** F/check.log 与 check-1797573669786-{all,architecture}.json。架构原报 9 条 OXA_CONDITIONAL。F/symbols.log 及 symbols.json 三组符号补查未报违规，保留原状态。F/compile.json、console.json 显示编译等待结束且错误 0。源码漂移 stale 仍存在。对照 development 和产品 GamePlugin.ReadConfigFiles、TryGetExcelFields 及 XPluginManager 的 Type 与泛型装卸，沿用 Excel 生成表与既有事件装配，未引入新系统或刷新基线。

## 业务与界面证据

原始组件取 extracted-resources/fairygui/Level/BossListPage.json 和 tools/next-capability-batch/a/ui/original-stage-list.json。原页 720×1560，List 位于 (73,464)，569×559，BossListCom 为 511×120，下有 DropItems、CombatPower、GatherBtn。原始 HotUpdate/Zombie/UIBossListView.OnRenderBoss、SelectLatestBattle、RefreshBattleData 消费 Boss 前置、passedFixBoss、特殊物品与按品质排列的 Reward。UIExploreMapView 按当前地区取固定首项，LevelProxy 接收 AdventureInit。产品 UIBattleEntry.InvalidateStages 切区清列表，BattleEntryEntity.Check 按固定入口前驱校验。ExploreEntity.RefreshAreaUnlocks 要求服务器日与前区首通同时满足。BattleSystem.OnFinished 经 HomeVillageEntity.SettleFight 提交后 ReportPassed。重复尝试由场次收据和 passedStages 分别防重。原版服务端战报与项目本地规则有边界，沿用已批准差异。

- R1 运行目录 C/DFIX174-R1/20261218-060235-87daa75c。采用合法 R3 旧档检查点，15 人起始，历史辅助养成，不能证明纯自然养成。F/review/ledger.py 独立按 transactions.jsonl 父哈希与检查点校验。出发前、首次结算可见、回城后三处分别读取。核对版本 4/5/6、阵容身份及槽位、各路敌人顺序和技能、胜负、场次唯一性、首通集合及 7 种奖励的精确余额。Pre1 单列，不重复计入正式首通。
- 独立审片用 analyze-video quick / ui-motion，PTS 单位为秒，各片从零开始。F/review/R1-000001 下 timeline-atlas-01～04 与 event-atlas-0018200-0019700ms。片 1 在 9.400 见地图，9.826～12.282 见第 17 关高亮及列表滚动。18.200～18.297 预览两项。18.394～18.589 下方集结底板先入场，18.686 起队卡、战力与头像逐项出现，19.658 三队可见，空板是过渡帧。26.200～28.800 传送遮罩收合再进入三路，39.100～42.200 首领提示与火焰首领分路出现。56.500 胜利页，59.200 回城，61.700 再开列表定位第 18 关，102.400 第二场胜利页。
- F/review/R1-000002 片 2 的第 3～4 张聚合图。51.000、52.379 见第 20 关特殊标记及三项预览，66.000 三路展开，93.800 结算三项，96.600 回城。材料数量以独立账本为准。聚合图无法逐字确认全部行文和细字号，422×752 录像尺寸不能证实全部目标分辨率。


- F/review/R1-000003 片 3 第 1～2 张聚合图。3.500 见第 21 关高亮，14.300～16.600 传送遮罩，18.341～25.219 三路在 map_30 背景交战，27.000～30.900 出现分路首领警示，46.500 见结算，49.200 回城。与前两片的 map_31 有地形差异，未见明显缺材质色。
- F/review/geometry.py、geometry.json 从 UIFight 的 roomPaths、stageRooms 回查全部 41 项 GUID，并逐关核对 1,392 个身份的 text、center、foot、up、网格位置、缩放和旋转。原生测量高度乘原网格 Y 比例与 FightModel.DisplayHeight 一致。42 份骨架二进制哈希、224 个动作与原生采样的名称和时长相符。原骨架没有 Spine 时间轴事件，命中采用技能表时点。攻击与施放动作在相应骨架中存在。
- 旧关失败与重试依据 [前批 R3](../area06-106009-106016/REVIEW.md)。实际 106016 复战由三人 2/3 负转为 15 人 3/3 胜，复战无首通增量。原有工作簿行、房间绑定和共用运行时代码无相关改动，仅复用这些未受影响的业务结论。本批不借其签收新增关卡、跨区、末关和新增地图。
- F/review/R1-000007 片 7 第 4 张聚合图。95.500～96.081，106030 结算仅有回城按钮。98.300 回城，100.100～109.771 重新进入登录画面，112.200 回到主城，115.900 末关定位 30。检查点 43～45 记录重启前后同一战报与首通，地区 7 已解锁。
- F/review/R1-000008 片 8 第 1、2 张聚合图。5.220 区域选择，7.830 云层过渡，8.000 换为风暴海岸，11.900 可见列表 1～5，13.049 见 36～40 及锁，17.200 重新进入第 1 关，34.011 map_32 三路，41.841～45.700 各路依次出现首领提示。检查点 47 有真实地区选择增量。中段滚动定位无独立签收。

## 正式程序集批量计算

按 14:16 的范围更新，独立计算全部 174 关，同时单列实际挑战。F/review/logic.ps1、FixedReportReview.cs、logic.jsonl、check_logic.py、logic-check.json。以实际 Assembly-CSharp.dll（SHA256 070297566ac821aea3f78bbc648546b8fd88605fce061cbee734ed1c3975262d）执行，沿用前批 ReviewConsumers 的 Mono 与配置加载路径及 ExploreRulesReview 的正式计算重载。每关从 C/DFIX-R3 的 00010 检查点（SHA256 d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd）重新读相同 15 名实有英雄，保留原上阵、生命、属性、装备和技能。未修改源文件。按 BattleEntryEntity.Gather 采用的顺序构造三路输入，调用 BlacksmithEntity.CaptureAttributes(HomeVillageSave,int) 和 FightResolver.Resolve(int,HeroEntity[][],BlacksmithAttributes[])。计算前后逐关核对内存存档序列化内容相同，不进入结算和存档接收方。

**passed，174 关独立计算，异常 0。** 原始逐关输出 logic.jsonl 的 SHA256 为 3f930b80b5c293d8011ccc66360e646d1ee2de5da2e89e7b7c69df9dec850b40。174 场计算结果均达成胜利条件，522 路均胜，1,566 波、2,014 回合、21,658 次动作，出现 19 个敌方播放 ID。每关核对原始顺序、关卡身份、版本、阵容、场景、胜路数、敌人、波次、首通定义与零实发。本项不经过解锁或渲染，不写任何通关、奖励、任务、地区数据，不能据此认定自然推进、实际首通或 UI 通过。

## 代表性实战、恢复与结论

- **passed，20 场真实首通。** F/review/DFIX174-R1-receipts.json 对 65 个检查点独立复核。106017～106030 及 107001～107006 共 60 路全胜。逐笔核对得到 70047 增 40、70008 增 2,000，106020、106024、106028 的 83101 各一份，107004 的 83102 一份。胜利时已见唯一收据和余额，回城后保持。实际敌人出手含 8000028 和 8000016。不能从出手记录推定所有特效或音频已播完。
- F/review/R1-000009 片 9 第 3、4 张聚合图。51.500～52.354 可见 107004 的三项首通预览，65.968 三路出场，93.900 三项结算，96.700 回城。绿色材料图标与地区 6 的不同。
- F/review/R1-000010 片 10 第 1、2 张聚合图。3.300 见 107005，21.789 海岸营地，46.400 胜利，49.200 回城。51.700 选 107006，62.200～62.500 传送遮罩收起，65.450 新 map_33 的三路背景出现，与上关帐篷地形不同，74.900～78.500 见分路首领，94.300 见两项奖励及下一关按钮，97.300 回到主城。业务事件定位在 56.5224、65.3382、94.7232、98.7397。未将该片后续等待或片 11 当作新增战斗。
- **工具中断，恢复 passed。** 107006 已回城，检查点 00065 SHA256 dc1a3a740042dcb87c867f1740ba406d1b935eb47d8484e1345f265b50b7fd12。按更新后的代表范围停止，控制台取消同时终止驱动。原录制 9 片自动封片，片 10 和 11 保留原片并按 recovered.json 恢复，分别 5,760 和 16 帧。片 10 源采样 5,761，未把片尾多出的一次采样当编码帧。F/review/media.py、DFIX174-R1-media.json 对 11 片共 28,578 帧核原片和时间戳 SHA256、PTS 单调性、逐场 4 个事件定位，未缺事件。自动封片故障与恢复证据分列。
- F/recovery.log 及原运行目录 recovery、restoration.json、final-console.json。复用原保护工具 cleanup 收尾。独立核对 Pre1 和 R1 各自双镜像逐文件哈希、原生命名空间和完整 typed 内容规范哈希，exactNamespace 和 exactTyped 均真，backupActive 为假，退出时无录制进程、无清理错误，Unity 停止未暂停，Console 错误 0。已另核进程列表无残留 ffmpeg。R1 会话含恢复共约 1,181 秒。
- **incomplete，剩余范围。** 更新后的 20 关代表性业务证据通过，未发现该范围实际产品失败。其余 154 关未实际挑战，其中地区 7 后 34 关和地区 8 共 74 关留待连续联验，地区 9～10 共 80 关另有日期门槛。未验 39 份探索材料实际到账，未签后续地区切换、升级消费、主线派发、六张未实战地图的 GPU 与音效表现、四档尺寸和安全区、40 关列表中段、全部异常和独立复战。前批 R3 仅复用已列失败重试与防重证据。以上留给后续获授权联验。工具漂移和架构 incomplete 仍保留，不能标整批无条件通过。本轮未改候选产品，未启动追加轮次。

## R2 定向复核

冻结 [R2.json](R2.json) SHA256 为 10c460072bae90fcf42390029eb74139172351b9e9e913d7ed3511ec69820992。交接与收尾均独立重读 375 项哈希，全部吻合。相对 R1 变更 verify_assets.py、live.py，新增 list_review.py，产品、工作簿和装配不变。复用 R1 174 关配置及正式计算、10 图基础加载与 20 场首通，不重复开战。

- **工具复核 passed。** verify_assets.py 的现值与 R1 发现漂移的脚本哈希一致，重新冻结后检查 heroDeathSounds、heroFleeSounds 和 voicedHeroIds。F/recheck.log 为 174 关、90 包、525 资产、166 新增。live.py 在代表性首通达 20 后回城即返回，启动入口阻止越限续跑。只移除该上限注释、常量、返回分支、入口检查的内存文本可复算 R1 文件哈希。此为静态复核，没有重跑 20 场。list_review.py 只接续 R1 第 65 点，未调用开战、胜利或结算。
- **地区 7 列表与尺寸 passed。** 运行 C/DFIX174-R2/20261218-062530-5df36e35，约 49.83 秒。独立读取 boss-1920False、2160False、2340False、2400False、2400True 五张 PNG 和 006～010 安全区记录。1080 宽画布 4 种高度均见怒涛海崖标题、风暴海岸说明、通关标记、当前第 7 关、预览数量 2 和 100、战力 954041 及集结按钮。最后一次归一化安全区为 (0, 0.0266666673, 1, 0.933333337)。静态截图底部裁切不完整，另查 F/review/R2-000002/timeline-atlas-01。片 2 的 3.800～5.900、6.200～10.200、11.013～12.600 可见底部关闭按钮和返回、重开，未见操作遮挡。2160、2340 仅签几何，其余尺寸有真实返回和重开。
- **索引与选择 passed。** row-107001、107020、107040、107006、107007 五张 PNG 和 F/review/R2-000003/timeline-atlas-01。片 3 的 5.081 展示 1～5，6.300～6.775 展示 18～22，8.468 展示 36～40。锁与第 20、36、40 关特殊图标可见，滚动未触发开战。9.300～10.162 选已通关的断崖栈道，战力 937690，10.500～11.856 重选潮池石台，战力 954041，与原表一致。12.000 返回地图，12.300 主城。
- **恢复 passed。** F/review/DFIX174-R2-media.json、DFIX174-R2-receipts.json。3 片 MP4 与 PTS 哈希一致。loaded 与 list-return 两个检查点哈希均为 0ccc0a7a6a0b72df7d5d949adf79a9898356d6aae0d8706e60a44f7db60435b3，新增战斗 0。保护副本、完整命名空间和 typed 哈希匹配，原生收尾与 Console 无错，无活动备份或录制，停止未暂停。

**结论** 本次授权的代表性验收和 R2 定向项目通过，共用 2 轮。R1 工具漂移已由 R2 重新冻结和独立复核处理。架构原报仍为 incomplete。前述其余 154 关、材料消费、后续实际联验及未覆盖表现保持未验；本轮只补齐地区 7 列表尺寸、安全区及首中末位置，未扩展为战斗全分辨率或全部实战通过。
