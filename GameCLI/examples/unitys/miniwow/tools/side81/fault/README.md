# 支线 SQL 故障与每日、试炼回归

2026-12-30 开发自测。仅使用独立 Mono 进程和新隔离目录。没有控制 Unity、改动产品、重写历史证据、调时或修改任务与业务字段。该结果覆盖实体和库，窗口、真实编辑器重启、开放中的试炼及正式独立验收需另看对应证据。

## 输入和复现

从 Miniwow 产品目录执行。第 1 行新编译并跑四阶段完整事务，后两行的目录 ID 换成当次输出路径的末段。第 3 行还要求原本机保留的隔离装备准备场次存在且摘要吻合。

```powershell
pwsh.exe -NoProfile -File tools/side81/mono/Run.ps1
python -B tools/side81/mono/verify.py f2e55a3480154838b8124a4685074a5b
pwsh.exe -NoProfile -File tools/side81/fault/Run.ps1 -Build f2e55a3480154838b8124a4685074a5b
```

以下目录均位于 `client/Library/GameCLI/Side81/mono/`。新编译 `f2e55a3480154838b8124a4685074a5b` 的离线 Assembly-CSharp.dll 为 SHA-256 `ee00be2a2330e3426c3c98f07d7a085e0b0fa0c0b9c22f7a180b949d92f21514`、MVID `46710754-3952-4cf5-a5f2-f2ba8fc11215`。复跑[全链事务](../mono/README.md)和只读 SQL 复核均通过，数据库 SHA-256 `933564b9fb128afa865f97bb47c3cc2f287ac7d013df7d4a820123bf04032346`。

[Run.ps1](Run.ps1) 新建本轮 `fault-7b41913504c94860887bcbd1b50b1393`，21:46:11–21:46:27 约 16 秒。hashes.csv 保留脚本和程序集哈希，drift.csv 检查该次编译清单内的源码无变化。四个进程 old、old-reopen、gear、gear-reopen 的同名日志共 **44 条 PASS**，进程全部返回 0。

- old 来自 DFIX500-R1/20261218-070402-394e7b8c/checkpoints/00009.json，经项目 stage 工具验证历史恢复标记、输入哈希与三键。SHA-256 为 `827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa`，未补给。见 provenance.json。
- gear 来自 `a9bb73b8790e41168969bddaa1f88dc9/checkpoint`，真实制造及购买履历见[装备准备记录](../mono/README.md)。确认无进程持有 owner 文件、无库副文件和原始哈希匹配后仅复制至新子目录。输入库 SHA-256 为 `d0afc3fb8e70bc4249da1132fb9fa03e3e390033673bac08b3de803b271c2690`，见 gear.csv。没有触碰窗口使用中的副本。

## 事务故障

[Checks.cs](Checks.cs) 沿用 [FoundationChecks.cs](../../joint83030/foundation/FoundationChecks.cs) 的 SQLite ABORT 与延迟外键提交失败手法。仅设置会话临时触发器及两张临时故障表，业务变更全部来自实际产品入口。每轮清除临时对象并核查 sqlite_temp_master。每一笔分别注入触发器失败 1811 和实际 COMMIT 失败 787，共 14 次故障。比较失败前后内存村庄快照、任务 ID/状态/进度、committedTasks、SQL 全村和完整任务归档哈希，以及当前追踪目标、队列内支线通知数。

|入口|失败时保持|移除故障后|
|---|---|---|
|IssueEligible，第三条 INSERT 后|没有部分派发、没有触发奖|连调两次，76110 仅到账 6，首追踪 150006|
|TryDrawRelic，真实池 1 十抽|没有扣票、结果、每日观察、试炼封存或进度发布|190004 31→21，累计十抽，支线 10，重复拒绝|
|ChangeEquipment，英雄 153 实例 167|未升级、未扣材料|0→1，76101 20→0，76110 6→4，旧等级请求拒绝|
|ShopEntity.Confirm，金币商店 425|库存、选择、资产与任务仍可重试|正式确认扣款和到账一次，库存 0，重复确认拒绝|
|TaskEntity.Claim，150002、150005、150006 分别检查|原任务仍可领、无新收据或资产|按配置到账一次，重复领取和重启后领取均拒绝|

首次调试 `fault-6f8ba5ca6bb94c2482122ebfec36e283` 原始记录保留。[SqlDatabase.Execute](../../../client/LocalPackages/com.oathx.sql/Runtime/SqlDatabase.cs) 第 101–118 行返回含触发器的总变化数。将延迟外键触发器设在业务 UPDATE task 上时，额外临时行导致变化数大于 1，被 [MiniwowStore.SaveVillage](../../../client/Assets/Scripts/Systems/Home/Storage/MiniwowStore.Ledger.cs) 的精确行数校验提前拒绝。修正测试触发位置至同事务的付款写入后，保持任务行数校验有效，并确实走到 COMMIT 返回 787。

## 每日与试炼

本机真实日期下旧档试炼已自然过期，未封存。十抽失败两次后仍保持原状。成功后封存 90002、90003、90004、90065–90069 共八项，历史计数、已领任务不变。过期视图、任务和阶段领奖均被拒绝，商店购买、支线领奖及重开后仍保持封存。未构造开放期。

本次 PrepareDaily(true) 记录登录，十抽后 80001 与 80010 各计 1，150002 独立计 10。错误日期拒绝，领取每日两项实际得到 70008×40 和 20005×20，未达到 30 分阶段条件。重复领取、阶段领取和重开后重领均拒绝，支线仍可单独领取。见 old-results.json、old.log、old-reopen.log。

两档重开均逐字节哈希比对完整 SQL 村庄和任务导出，原始摘要保留在对应 *-village.sha 和 *-tasks.sha。关闭后的 old 与 gear 库 SHA-256 分别为 `170c8bedabe669129272e950d59a5b8ad41a0936dd02b4923998d6d406438f02` 和 `e1f0a143de0ac52a097c1b79c7dadab0420d251c4442ec51964c734c41fe1a2c`。
