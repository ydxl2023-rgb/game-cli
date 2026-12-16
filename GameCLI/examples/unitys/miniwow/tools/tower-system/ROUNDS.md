# MW-043、MW-047 共用整体验收

上限三轮含首轮，按同一候选整批判定，已通过的独立证据按影响复用。根路径为 client/Library/GameCLI。唯一操作方串行运行 Unity，独立代码与账本复核、分组媒体审查另列。每次实际进入前保护当时的本机存档。历史起点为竞技场 R3 的已调整分支末档 Continuous/arena-R3-chapter/20261216-084230-c0185392/snapshot-chapter-end.json，SHA-256 fc444221efea92a8364c471a2600d94672316525be4b449118a4cde2458cbdcc。此前曾使用辅助资源，不能代表从新号自然打到 15 章。本次没有修改存档内容、时钟或强开条件。

## 开发期定位

- Continuous/tower-access/20261216-092550-46513c05 暴露矿井原生施法名绑定遗漏。补齐 map_1 并对照整个播放表。详见 chapter/README.md。
- Continuous/tower-preflight/20261216-093711-064c3fa0 真实打完矿井并进入首层。发现解锁图标数组缺 1040，探针等待超过 120 秒上限。复用既有 BindUnlocks 整批重绑，调为 115 秒。后续 094200-8422927e 从矿井胜利待领原件恢复，实际领取、弹窗、引导、首胜和手领后重启。
- 同目录 094437-64b486fe 第二层败局。调整测试按实际战报分支，保留真实未结算档。094532-ed0194dc 重试获胜、购买、单扫、批扫和零余额拒绝、完整重启、适配、竞技场往返。补解原包 DungeonResultPage.n11 的 GearSize 与下沿关系，败局高度 595、胜利 412。094839-e59322f0 复播真实败局并验证按钮不再重叠。
- 每次运行各自有 restoration.json，核 exactNamespace、exactTyped、backupActive、recordingPids、editor 状态。开发期探针联调不作独立签收。

## R1

[candidates/R1.json](candidates/R1.json) 以 HEAD 和 1340 个工作区文件 SHA-256 冻结。清单 SHA-256 3e60a8c4ad07f4b9a51cfea248f7162b0d764d8352906a4ccdb502ee819c5017。用 python tools/tower-system/freeze.py R1 再次逐项核验。预制 dry-run 和 apply、compile6.json、errors6.json、final-*.json、export.log 在 TowerSystem。Tower、Home、Task、Battle、Arena、Master 代码检查 passed。HomeVillageEntity.Tower.cs 的 OX020 是空队伍输入拒绝。architecture 对九处条件编译报 OXA_CONDITIONAL，状态 incomplete。源码漂移检查保留 stale，未重置基线。

主流程命令为 python -X utf8 tools/tower-system/journey.py --observer TowerFrozen1New --case tower-R1 --full。主目录 Continuous/tower-R1/20261216-094919-8042ff8a。原始命令日志 unity.jsonl、动作与射线 actions.jsonl、账本 transactions.jsonl、每笔前后文档 checkpoints、录制 recordings-000001/video-index.json 与 timeline.jsonl、最终错误 final-console.json 和恢复 restoration.json 同目录。恢复路径另从真实战斗尚未结算的 checkpoints 原样加载，命令增加 --resume pending --source 和 --sha256。停止后逐份比对哈希。媒体和全档留在忽略目录。

主流程 259.059 秒，主片 1 至 4 的 SHA-256 前缀依次为 dca6d3205582e346、9e352d24521d48b0、7697b4e2db6081e7、c6b985e28c668887。原片长度 180.132、44.460、19.717、10.385 秒。完整哈希和 PTS 在 video-index.json。恢复分支使用本轮 00016.json，SHA-256 e79179b29791950c03f14b247c80898158ce67c0e31b09bd88cd7f378410a5c9。Continuous/tower-R1-loss/20261216-095339-235b8b57 耗时 23.193 秒，原片 a2b0203f9ff6399f。两次 Console 错误均为 0，restoration.json 哈希前缀 68e2073fd032、41b6ff1036ee，双恢复均精确，停机未暂停、无活动备份和录制。已逐项复核全部交易父哈希和视频 SHA-256，候选再核相同。

|检查点|实际结果|钥匙|钻石|圣印|扫荡累计|
|---|---|---:|---:|---:|---:|
|10|首层胜利，首通钻石与随机实例|2|2808|1|0|
|12 至 14|61507 手领额外固定 10102，重启|2|2808|2|0|
|17|第二层失利，仍可扫第一层。待结算恢复分支复播后也停在此状态|2|2808|2|0|
|20|第二层免费重试成功，下一目标第三层|2|2818|3|0|
|21 至 22|取消扫荡，再买一把|3|2718|3|0|
|24|第二层单扫|2|2718|4|1|
|26 至 30|第二层双扫、零余额拒绝、再次重启|0|2718|6|3|

独立媒体 A 复核主片 1。片内 13.862 至 54.500 秒为矿井出发、三队战斗至回城。57.501 至 61.894 手领并显示符文之塔解锁。67.388、69.341、71.181、72.889、74.420 依次命中五步引导。75.958 入战，90.087 至 146.600 可见技能、受击、治疗、血条与减员。147.488 胜利奖励，149.707 至 151.483 入门升层，155.677 至 158.908 手领并恢复主城。部分 EditorWindow PNG 上下截边，完整录制中控件可见。几何核对全部 bounds、safe、dialog 原始记录，安全区上下各留 96、64 像素，四种高度的塔页按钮均在内侧，1920、2400 购买遮罩覆盖物理画面。

媒体 B 复核主片 2 的 0 至 18.14 秒失败重试和胜利、18.4 至 21.63 秒取消与购买、22.09 至 31.56 秒单扫双扫和不足提示、33.6 至 42.8 秒重启。主片 3 的 3.58 至 19.3 秒复核四档布局和遮罩，主片 4 的 3.2 至 4.7 秒复核竞技场往返。败局片 5.1 至 12.43 秒复核恢复和返回。片间约 0.34 秒停录，无目标操作落在缺口。

[独立结论 R1](independent/R1.md) 为未通过。集中修复如下。

- 原 BossBattleScene.room 的 bossBg._BaseMap 指向 -1632178942193081687。战斗改用 Dungeon_map_1_1，与路线图分离。
- 原 DungeonBattleController.ToNextRound、Celebrate 和 BattleHeroEntity.Celebrate 使用胜利音效、并行 jump 回 idle，胜负均等 1 秒。塔模式在原 BattleLaneView.roomSequence 内走同一速度与释放流程，回收前不触发其他模式的金币和跑出。RoomClear.wav 用 FFmpeg 将 extracted-resources/assets/data/audios/sound/chestopen or room clear.0.m4a 解码至 PCM，原件 SHA-256 66a4c72563ed184d6c148dc0d094e3263fcc95f0553d53813644b4888fc9ade1。
- 媒体 A 主片 1 的 73.169 至 74.564 秒及 B 主片 2 的 8.061 秒显示选中卡全黑。塔的嵌套模板按原 HeroMainCom.n39 读出 0.5 透明度，保留 n38 绿勾，不覆盖竞技场卡片原件。
- 媒体 B 主片 1 的 172.133981 秒试炼到二层间闪主城一帧。试炼改为收到塔页可见事件后再关闭。补强输入取证以验证手选、撤换、筛选、详情、滑条射线和减号，取消后核对账本不变。

## R2

[candidates/R2.json](candidates/R2.json) 共 1343 个文件，SHA-256 d36040b340c4ca1a3d531e177a7c7466fcd4fe4531719da14b47aed053739bf5。复用 R1 未变的矿井、610102 自动消费、扫荡提交、两次重启、四档布局、竞技场往返、原表及迁移证据。R2 只补差异。

- 编译和 Console 为 TowerSystem/compile8.json、errors8.json。R2-*.json 的六系统均 passed。R2-all.json 仍有 3 个历史错误，ViewportSafeArea.cs 第 48 行和 FirstRechargeSystem.cs 第 96 行 OX007、第 145 行 OX013。R2-architecture.json 仍有九处条件编译。上述文件均已与 HEAD 比对，无本批差异。未改这些既有系统。初制方法与 UnityCLI 等价性见 [Excel 服务隔离复做](config/PROVIDER.md)，11934 行 dry-run 和 apply，118553 处逐格一致。
- 唯一操作者以 TowerFrozen2New 为观察器，逐次核双恢复后才开始下一份。从 R1 的 00006 已领档按原引导进入塔，Continuous/tower-R2/20261216-100152-b7e19958 用时 140.828 秒，片长 127.890 秒，SHA-256 前缀 8ac711b30d17b3c4，恢复记录 9e0234c0a444。完整播放第一层、自然胜利、手领 61507、完整重启后 2 把钥匙、2808 钻石、2 枚圣印。Console 零错误。
- R1 的 00014 已有阵容档进入 Continuous/tower-R2-controls/20261216-100414-bd124163，35.442 秒。片尾 PTS 29.003，SHA-256 前缀 65a159a111fc5115，恢复 8e87b611dd4e。恢复五人、撤下、清空、单选、筛选、快捷重上、关闭、楼层详情、扫荡。射线命中 grip，从 1 拖至 1.9375 舍入到 2，减至 1 后取消，塔账及实例未变。
- R1 的 00016 待结算档进入 Continuous/tower-R2-loss/20261216-100451-9b69b4ad，24.128 秒。片尾 PTS 17.138，SHA-256 前缀 5dab27a5b6d4ab6c，恢复 6a29cb63eed4。逐项核对冻结战报，跳过后失败，通关仍为 10001，钥匙和圣印各 2。两份补片 Console 均无错误。三次结束都精确恢复，无备份或录制残留，Unity 停止且未暂停，重新核验候选清单一致。
- 媒体 A 通过。主片 12.755、17.259、19.346、20.930、22.633 秒命中五个节点。17.677324 至 17.722347 相邻帧从试炼直接进塔。21.065 至 22.712 选中后可辨卡面和绿勾。23.810 至 24.908 入场可见原双雕像地图。96.958 至 97.346 起跳落地，97.475 已待机，98.462019 进入奖励页。101.202 至 103.964 升层，107.389 领取，109.600 显示 4/4。原音解码及原生引用另核，录屏未核听感。
- 媒体 B 通过。controls 补片相邻帧 6.804302 至 6.835782 直接进塔。8.5 至 17.05 秒已选卡、撤换、手选、筛选、快捷上阵正常。17.4 至 18.63 秒显示五守军与预览。19 至 22.5 秒数量和消耗 1 → 2 → 1，取消回塔。loss 补片 6.217 至 7.771 秒恢复可见蓝色大厅，8 秒失败，10.8 至 11.3 秒回塔再回城。
- 冻结清单覆盖实际源表、Unity 交付、截图观察器和验收脚本。原包解析辅助库 tools/first-battle/fidelity/exact/prepare_map_explorer_assets.py 的可选输入路径未被清单收录，补记工作区 SHA-256 CBE878D69E38A3D1BC6388237AA74058106EC43EAA31FB77AF8ED5EC4274BAD7。两轮均使用已冻结的解析输出 ui/source.json。

## 最终判定

[独立复核 R2](independent/R2.md) 与两组媒体均通过。本次两工单基础范围通过，使用 2/3 轮，到此停止。复用未变的 R1 项。原服缺失部分采用用户明确确认的本地规则，见 README。尚未真实派发的 62001、62201、62601、62602 按矩阵与隔离收据验证，后续主线开放再做端到端联验。未将末层实机、切速对比、连续自然新号、加载瞬间反复关闭、活动排行和圣印装配强化计入已验。055 可沿用正式层表，044 使用既有库存，未代签其他工单。
