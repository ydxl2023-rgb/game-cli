# 连续验证工具

## 进入主城前先处理自动首充页

登录、换档、Stop → Play、解锁弹窗关闭、签到退出后，先按[首充页处理步骤](INPUT.md#首充页挡住主城输入)检查顶层页面。旧入口在 enter 内直接等 input，遮挡时会先超时，后面的 home 即使有关闭逻辑也执行不到。复用 History.close_first，禁止靠重启、改日期、领开发礼包或延长超时绕过。

工作目录为本目录。使用最新 pwsh.exe 和 python -X utf8 -B，保留断言。上批交付目录只读。外部观察器通过既有 UnityCLI 反射端点加载，不安装到 Assets。原片、完整快照、CLI 及本地候选均在 client/Library/GameCLI/Continuous。每次实跑由同一操作者独占，原始证据不上传。

## 入口

|命令|用途|
|---|---|
|python -X utf8 -B reconcile.py|离线重算原表、导出、经济和完整父链，原矩阵脚本的报告重定向至临时目录并逐份比较|
|python -X utf8 -B checkpoint.py|离线核实最新输入。拒绝活动备份、父链断开、较早指针和未核清事务|
|python -X utf8 -B build.py LABEL|使用既有 prepare_route 和实际编译引用，生成独占 LABELNew-route 观察器|
|python -X utf8 -B verified_session.py freeze NAME LABELNew|对基线 b6e7261d 的工具阶段冻结。复算旧清单及新增工具源码。不用于产品修改后的候选|
|python -X utf8 -B verified_session.py validate NAME --execute|仅按本次台账运行的隔离历史代表链，输入为 042511-late/0020，明确授权的交接才执行|
|python -X utf8 -B report.py|复核各运行的三组镜像、恢复、指针生命周期、快照链及有效 MP4，生成脱敏 runs.csv|

[输入](INPUT.md)使用原生 UGUI 控件和实际行身份。传入有指引路径时需指引手指可见。普通地图通过 UIHomeEntry 的 401 号入口，发送 OpenClick。UIHome.OnHomeEntry 的实际消费在 HomeSystem.OnHomeEntry，经 MapPreview 打开战斗地图。左上角 1×1 MapClick 不作为可见玩家入口。原第六关拖动越界后改用 UIBattleStage 绑定的 stageId 和现有 ScrollRect 的滚轮，等待 Selected。定位可点击、派发、任务进度与交易到账分开核实。

MiniwowProgressProbe.Read 合并读取现有 TaskCollectionEntity.GetTrackedTask、GetTasks、HomeSceneInput.AcceptsInput、UISystem.GetTopWidget、引导手指和当前按钮。ReadEconomy 复用 HomeVillageEntity.CaptureActivity 和其 activitySettings，不含历史战报和 assembly。完整 CapturePreferences 永远独立采集。Login 时在业务实例为空后调用原 RestoreUser，立即逐值核对，走 ClickStart。MasterSystem.OnLoginSucceed 安装业务系统后比较任务和回执。领取后仍做完整 Stop → Play 并重新加载观察器。

[录制与区间复核](MEDIA.md)保持原 MP4。派发和业务记录分别见 actions.jsonl、transactions.jsonl，轻量观察见 progress.jsonl，CLI 原文和计时见 unity.jsonl、timing.jsonl 和 waits.jsonl。域切换引起的只读取消和令牌轮换保留原记录。时间段相互重叠，不能累加为墙钟。恢复核查见 protection.json、typed-backup.json、typed-restored.json、restoration.json、final-editor.json 和 final-console.json。异常退出与取消的非零进程退出码保留。恢复失败禁止再次安装输入。

## 复用边界

- 原 R3 的 60114 通过 resume.history 逐项核 066～069，入口已导航、对白显字，不再点旧气泡。60108 旧 032628 的 008～014 和 60111 旧 035405 仅作入场、引导行为依据。新输入探针采用持续可见和射线稳定判定。旧片没有新探针记录。
- 60330、60431、60437 低变化见 media_replay。60757 复算 041259/330，按 ExploreEntity.ReadLevel 取区域最低 Level 和 NextID，检查 83003 和 70008。60980 只核文件，原有战报和冻结集结不能靠轻量投影重建。
- 61201 的 042511/009 为第三行，待领后上移至首行。隔离取消使用 033558/0069 的真实第五行，滚动后到位但未派发前往。101006 验至选中，不签集结或战斗。任何历史专项不累计到自然档。

## 首交跑时

同机、同历史输入 56446e5e…、1080×1920，均手领 61201 并核重启、完整恢复。各 n=1。以下从开始保护到清理，独立审查时间另计。旧版 159.471 秒，118 条原始 CLI，调用合计 132.645 秒。首次跨片预检仍走旧加载重启，163.492 秒，120 条原始 CLI，调用合计 134.117 秒。T0 直接登录 130.929 秒，116 条原始 CLI，调用合计 105.226 秒。相对旧版减少 28.542 秒（17.9%），含强制滚片。没有证明完整验收降低 40%～60% 或非必要重启降低 70%。

T0 等待 Play 就绪 34.11 秒，Login 4.91 秒，Home 7.01 秒。必要重启后视口桥接 31.49 秒、Login 7.88 秒、Home 5.26 秒。三次热查询 Read 约 0.09～0.10 秒，完整 Observe 六次 0.67～0.89 秒。前者省略存档，不替代后者。三组方案均保留真实入场、奖励、登录和清理。跨片预检和 T0 的 61201 唯一回执各自属于隔离分支，不能追加自然进度。

## 第一次集中修复 T1

T1 的 [动作与快照](continuous.py)要求活动录制，所有轮询复查原 PID，异常取消同一请求。Editor 再核 PID、顶层射线、动态绑定与普通地图指引冲突。DepartClick 校验 FightRuntime 的当前报告、出发视图、实际部署和待续 attemptId/eventId。[恢复入口](recovery.py)对账前后冻结阵容、号角、历史战报、已付身份与结算状态。只有同一已付事务才走地图原事件重开和出发。已结算、不明或不同均不重复集结。异常取证走单独只读入口。专用探针保留原返回值并写 native.jsonl，日志存在不能代替业务确认。

20261215-052436-bbb473e9 与旧版 050426 输入一致。122.646 秒、112 条 CLI、111 段计时共 99.397 秒，比基准少 36.825 秒，降幅 23.09%。完整 Observe 约 0.66～0.72 秒，Read 与 ReadEconomy 约 0.08～0.10 秒。189+226 帧，重叠 1.924999 秒，四次实际点击与原片最近帧相差 9.79、21.63、19.29、14.81 毫秒。完整重启保留 61201 唯一领取和 10 金。

20261215-052638-92113266 用时 66.273 秒。真实选择 101006，集结仅检查就绪。在无任务页时等待 JumpClick 定位，05:27:38.214 UTC 终止本次录制子进程，.216686 已为 recorder-lost，未点击、未发按下。故障片 48 字节，保留缺口 0.904431 秒。加载、故障前、中断档同 SHA 9e7890b6fea4792e599386c6b269027553e65fac8457b94714fa0f4148e31c15。拒绝受影响的连续画面签字。17 项离线用例见 contract_tests.py 和 report_tests.py。已付 60980 的真实恢复仍只允许正式路径首次执行。

## 正式应用

T3 是本次冻结工具。重启期间沿用已绑定的捕获窗口，经过 Login、业务输入和完整重启直到用户恢复，正常滚动时下一段先采集，前段再封片。旧版异常和无覆盖的区间保留在台账。复核用 [运行汇总](runs.csv) 和 [逐项矩阵](results/delivery-96.csv)。[辅助快测](assisted/README.md) 记录用户中途改变投入来源后的分支。历史验证没有自然进度贡献。
