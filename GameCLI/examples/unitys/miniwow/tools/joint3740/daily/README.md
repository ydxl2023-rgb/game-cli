# MW-037 联合收尾开发自测

2026-12-30。历史单项 [R1～R3](../../daily-tasks/ROUNDS.md) 和前次 [联合轮次](../../mainline-final-prerequisites/ROUNDS.md) 保留。本记录是开发自测，正式独立结论和本批窗口证据由联合验收另记。数据库原条款取 tasks-db.mjs --get MW-037，依赖 025、079、080，读取时 blocked。

## 原作与产品实现

原版 [UIDailyTaskType2View](../../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIDailyTaskType2View.cs) 的 OnInit、RefreshTasks、SetBoxes、RemoveBoxEffects、SetTimer、OnHide 分别控制开页、按可领→进行中→已领稳定排序、阶段、效果和倒计时。[TaskProxy](../../../research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs) 的 GotoTaskGuide 仅对非零 JumpType 调 StartGuide，TaskReceiveRequest 发送所有完成行，RequestDailyTaskProgressReceive 不携带阶段 ID。产品取[两池和阶段原表](../../../research/config-study/tables/tbdailytask.json)，复核对应原 tbtask、tbfeatureunlock、tbprogresstask、Excel 工作簿与实际导出，入口 202、功能 2、Feature 1019。

- [DailyTaskSystem](../../../client/Assets/Scripts/Systems/DailyTask/DailyTaskSystem.cs) 只在 61316 收据后开放。授权的集市排序窗口保留。1055006 指向每日首位，61431 实领后集市恢复首位。[历史实点](../../continuous-01-14/results/TICKETS.md)与[原片复核](../../mainline-final-prerequisites/REVIEW.md)见 064517、065918，奖 81001×3。原客户端有 OpenSystem 协议，本地依 MW-076 的成功定义，Observe 在当前同一实例呈现、行绑定、背景就绪和帧末复核后报告 OpenSystem(1)。取消关闭会停观察，错误页与加载失败不可报。
- development 参考索引返回 stale，未刷新。实读 SevenDayLoginSystem.OnSevenDayLoginEvent、OnDetive，保留激活/关闭时序。产品 UISystem.OpenWidget 的完成回调、TryGetWidget<T> 存活查询、CloseWidget(Type[],...,immediate) 及单类型移除 loadingMap 沿用，发奖走本地村庄事务。现有战令及其付费页签未在本工单新增或签收。
- [每日账本](../../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.Daily.cs) 以北京时间零点切换，保留建号日、普通库存和永久任务。未领取任务/箱过期，20005 清零。无创建锚点时以首次合法开放日作为首日。已授权首次开放当次不回填历史登录。复用 VillageWrite.Daily 隔离候选、TaskEntity.Restore/Apply 和同一 Commit。按产品 RelicAttributes 既有 ConditionalWeakTable 机制，首次按所选池建条件索引，保持同条件多任务顺序，已领和达标先剔除，未触发时不建立其他行。轮询比较小账本，无变化不克隆进度和两组收据。前往及领奖只取点击行，保留当天和资格二次校验。未改变配置、存档格式、公共接口和章节后继。
- 历史宝箱原件现已在本地 cache106 找到。与 [12 月 14 日](../../daily-tasks/DELIVERY.md) 记录的 106 清单逐个核 MD5 的结果为 7682a4d9223bcf952900ab51f7d27e4e 和 9685defc63840733471d671d78219f34。[导入索引](effects-imports.json) 对应 5 包 SHA256 和两张源图。仅用项目的 collect-effects.py 读取本地包，导出 [原发射器](effects-source.json)。参照 SevenDaySignSetup.Effect 与 GrowthTrialSetup.Import，用 MiniwowOpeningEffectsSetup.CreateEffect 创建原生预制及 1AB_mat、ef_mat_ui_start_1。复用 BuildingUpgradeEffect 及项目的 RecoveredOpeningParticle，原图集粒子由 textureSheetAnimation 供图，星点用主纹理。采用 UGUI 前后层次表达原 Effect0 的 Z 偏移及 Effect1 覆盖，锚点按原 [DailyRewardBox](../../daily-tasks/layout.json) 的 77、78 对齐大小箱中心，随当前箱位置变化。可领时启用，两层 RawImage 均不拦截射线，已领、换池和 Deactive 时禁用并通过 OnDisable 归还相机舞台及 RenderTexture。编辑器 effects-preview、effects-apply、effects-verify 回读通过，见 client/Library/GameCLI/MW037 同名 JSON，3 箱 6 层 9 个可见发射器绑定。真实动态、分包图按本批统一检查。没有原服同场录像，无法宣称像素完全相同。

## 逐行矩阵

每项要求 1 次，均给 20005×10、70008×20，当前期未达标、完成、已领三态以实际进度和 tasks 收据为准。所有非零前往按原 GuideID 发起，点击前往不计进度。表中历史证据缩写对应 [联合前置](../../mainline-final-prerequisites/REVIEW.md)、[079](../../relic-system/closeout/ACCEPTANCE-C1.md)、[080](../../mw080/ACCEPTANCE-R1.md)。新证据为本目录程序输出。静态导航和实点分开列证，未将原 guide 的每个末端都算作新实点。

|ID|池|原条件与参数|GuideID|实际来源|收据和证据|
|---|---|---|---|---|---|
|80001|1、2|Login|0|开放后 HomeReady 登录|second、midnight 连续登录只记一次|
|80002|1、2|AssembleRandomBossTimes|1000017|Dungeon 首次验阵扣费，重排不触发|R2combat 206001，last 批领|
|80003|1、2|ChallengeDungeonTimes|9006001|Tower 完成有效挑战结算|dev 塔 176→177，draw 批领|
|80004|1、2|PVPTimes|9005001|Arena 结算并扣券|dev 竞技，draw 批领|
|80005|1、2|HeroRecruitmentCount|9003001|Recruit 普通招募两条成功提交点|dev 扣 81001、发 31141，first 与 draw|
|80006|1、2|ReceiveBuildingGold(-1)|9012001|客栈、医院、铁匠实收，通配建筑|screen-cover 旧档首日，first 实领|
|80007|1、2|ManorGatherResourceTimes(-1,0)|9004001|本人领地采集到期实收|080 160545～160705 派工、在途、实收。gather 重复结算仅一次|
|80008|2|ManorPlunderResourceTimes|9014001|本人抢夺胜利结算|R3end 83038 从 28 到 44，last 批领|
|80009|2|MysticRealmSweepTimes|9016001|秘境实扫记录生效|R1land、R1reward，later 实领|
|80010|2|RelicDrawTimes|9009001|成功抽取按实际次数，封顶 1|079 152140、153340，draw 免费一抽，重复拒绝|
|80011|2|ManorCheerOthersWinTimes|0|受援方获胜且本人实际参援|R3end，cheer 实结算、重复结算和重启，无跳转|

80007 沿用 [080 批准差异](../../mw080/SOURCE.md)，WorldBtn 进入本人领地，缺失 TurfWar 控件按原机制超时，后续手动采集。80011 维持无跳转。主线 113 的 NextChapterID 为 0。

## 独立进程开发自测

最终运行目录为 client/Library/GameCLI/Joint3740Daily/e16f1ec36333411d84693af616e89232。16:37:01～16:37:59 为首末日志时间，约 58 秒。逐字段差异见各 *-source.json，业务原账、SQLite、日志、脚本指纹均在该目录。[只读复算](verify.py) 比对输入哈希、日期以外全部字段、物品、收据、重启、SQL 完整性及三档原表。结果见 [verified.txt](verified.txt)。8 份副本共 16 个 Mono 进程、200 项断言通过。原历史输入各自有恢复凭证。没有更改系统时钟或写正式用户档，未合成进度或发奖。

|用例|实测|
|---|---|
|first|第一池 7 行，批领 80001/5/6，30 分、60 钻。箱 1 发 83008×5、70047×5|
|later|第二池 11 行，50→60 分，80009 入账。箱 2 发 83008×10、70047×5|
|last|60→90 分，80002/8/11 批领。箱 3 发 83008×15、81001×2|
|draw|实际免费抽到 180001×1，80010 新完成，重复旧 revision 拒绝。批领六项后 60 分，点箱 2 同领两档，83008 +15、70047 +10。90 未达拒绝|
|gather、cheer|分别复用真实在途存档，不改时间，重复结算仅计对应一项。每档 10 分、20 钻|
|second、midnight|首日→次日、后续日→次日。旧请求拒绝，未领过期，原 60 分清零，普通库存保留，无登录补记，登录重复只进 1 次|

每例另起进程重读并重试，物品、收据不变。正式编辑器程序集首次离线尝试因 Unity 原生路径依赖失败，未打开任何 DB，保留 baece489a9cb4e3084769495ecea6c4a 日志。改用项目 MINIWOW_OFFLINE 编译。a2cba7d42a25404a95dc8e90aee6f05d 为前 5 档预跑，已在最终 8 档全部复验。原始测试材料按 48 小时规则保留。复验命令从产品目录执行，工具按每次新 UUID 建副本。临时编译输出在 client/Library/MW-DB-20261222/Joint3740Daily_20261230_1636，核验后清理。

```powershell
pwsh.exe -NoProfile -File tools/sqlite-save/compile.ps1 -Variant Joint3740Daily_20261230_1636
pwsh.exe -NoProfile -File tools/joint3740/daily/Run.ps1
python -B tools/joint3740/daily/verify.py e16f1ec36333411d84693af616e89232
```

最后一条指定本次证据，若新跑请改为新目录 ID。离线进程重启仅证明存档持久化，编辑器完整重启、渲染、手指及动态请对照联合实测和历史原片。
