# MW-081 离线事务开发自测

2026-12-30。范围为正式业务程序集的离线编译、实体事务及 SQL 持久化。未控制 Editor、窗口、录制或用户正式档。本记录不计正式验收轮次。窗口交互、射线、引导动画、实际派发监听器、自然跨门槛及完整编辑器重启由正式工程另验。

## 复跑

在产品目录中执行，第二条命令的目录名取第一条输出末段。

```powershell
pwsh.exe -NoProfile -File tools/side81/mono/Run.ps1
python -B tools/side81/mono/verify.py da9dc0c888d34449b0ca5f4afebf5b0f
```

[Run.ps1](Run.ps1) 先核对 DFIX500-R1/20261218-070402-394e7b8c/restoration.json 的 exactNamespace、exactTyped 和 backupActive。由 [save_db.py](../../save-db/save_db.py) 把同目录 checkpoints/00009.json 按 SHA-256 `827faa6a75c55b1f48a2453ad8e4d1631ed8b465f4b9ba910f4e8624d6bf80fa` 放入全新隔离路径。只对尚未导入的隔离副本使用 [supply.py](supply.py)，只增加制造图纸及材料缺口，原始存档与任务文件未写。开服日取真实本地时钟。执行前须在未跨日、没有其他操作者使用同一副本时运行。

沿用 [历史 Mono 测试](../../relic-system/closeout/gates/Run.ps1)、[离线编译方式](../../sqlite-save/compile.ps1) 和正式 MiniwowStore。Unity Editor 版 MiniwowStore.Open 包含原生 Application.persistentDataPath 和重载回调。复制 ScriptAssemblies 下 DLL，并将原版 Assembly-CSharp.dll 另存核对。在独立目录从同一 Unity 响应文件和 709 个实时脚本增加 MINIWOW_OFFLINE 编译，保持业务逻辑原样，未改程序集方法。使用 Unity 2022.3.61f1 x64 嵌入式 Mono、原编译 Oathx.Sql、原 SQLite 插件。每阶段启动独立进程，测试按产品方式绑定表和实体。检查 PostEvent 队列原始事件，没有派发伪造成功事件。四个进程调用的生产入口见 [SideChecks.cs](SideChecks.cs)。

本轮证据根目录为 `client/Library/GameCLI/Side81/mono/`，以下均相对于此路径。保留原始场次，禁止用其他场次的随机产物替代当次结果。

|目录|结论和证据|
|---|---|
|`09f3a3e1930b45aeb92f2c5051cf0622`|编译及未补给原件派发复验。sources.csv、assembly.csv、runtime.rsp、compile.log。原 Editor DLL 哈希 b633a20a2b72fe4a120cd427f103415ec0918ef9370c76a3e808c30d6116a824。离线 Assembly-CSharp 哈希 445cdd876e4dfbb7aa71449286183a3767936ac8a1675f5fadd3c7290290c56d，MVID cdcb2b1c-4f13-48e8-8915-d6ed69baf487。|
|`54472cfa70e64a22ba3144b1c724428d`|初测未等已成交柜台订单释放，强化正确拒绝 92130116。探针补齐 HomeEquipmentPurchaseRuntime 的结束等待和 CancelPurchase，保留占用拒绝断言。|
|`7818442db50b4775951feedcf877b7a2`|首次完整通过，四个进程。|
|`da9dc0c888d34449b0ca5f4afebf5b0f`|最终自测通过，增加队列检查和成交等待。21:32:13–21:32:24，约 11 秒，复用上列离线编译。provenance.json、resource-delta.json、issue、business、claim、reopen 的日志和前后快照、sql-verify.log。|
|`d9e2e3fc61b249c7b1eeadee8c8cde2c`|窗口档准备初测。仅更换第 2 位武器后战力下降，原第 3 位变为第 2 位，仍穿 +9，未交付该副本。|
|`a9bb73b8790e41168969bddaa1f88dc9`|窗口副本准备通过，见下。|

## 四进程业务收据

1. issue 通过原有第 40 章、63213 已领取、地图 7 已开放条件。支线 150002、150005、150006 以 0 进度派发。190004 从 21 到 31，76101、76104、76107 各 0 到 20，76110 从 0 到 6，70001 从 1118466 到 1122466。连续调用 IssueEligible 两次只产生三条派发通知，重开不重发。初始追踪 150006，未完成领取被拒绝。其余三条没有生产方，未发放。
2. business 装备。仅补 520401 一张、76081×30、76094×12、76097×4。制造扣完这些材料并扣 6700 金币，得到实例 167。英雄 125 通过柜台订单 `d2935a4dd2d148278ac1af5a7d2d4ae2` 支付 23103，个人钱包 482326 → 459223。货架、订单占用时强化与重复成交均被拒绝。释放后强化 0 → 1，词条为 757、475。76101 从 20 到 0，76110 从 6 到 4，任务 0 → 1。过期等级请求和下一级材料不足均被拒绝，进度与消耗不再增加。
3. business 藏品。池 1 错版本拒绝，真实十抽扣 190004 从 31 到 21，任务 0 → 10。新藏品 30001、20001、30004、30005，190009×2、180004、160003、180001、170012 各 1。详见 business-drawn.json。旧版本与未确认结果时再次请求均拒绝。重开结果一致，只确认一次。先完成的强化仍优先于藏品。
4. business 商店。当日实际在售 425，取消后确认无选择。拍卖行 6016 每包 900，12 笔各 100 包，实际增加 77006×1200，未推动金币商店任务。余额为 1118466 + 4000 − 6700 − 12 × 100 × 900 = 35766。购买 425 提示余额不足，库存与到账不变。GM 仅补 4234，正式确认扣 40000，70008 从 22930 到 23030，库存 1 → 0，任务 0 → 1。重复确认及售罄后重选拒绝。三条完成通知依次是 150005、150002、150006。
5. claim 重开，三条已完成。按列表优先级依次领取 150006、150005、150002，70008 从 23030 到 23330、23630、24130。逐项重复领取拒绝，追踪清空。
6. reopen 再开，三条状态为已领取，重复领奖均拒绝。只读 [verify.py](verify.py) 验证数据库完整性、隔离身份 2、原有 330 行进度和状态未变、333 行 SQL 与实体投影、实际库存、收据、抽取结果、商店两类流水与事件顺序。最终数据库 SHA-256 `36ce3ce15071612151b9521af4d36898f9cd5040aad756b58b7d3a5149e5c224`。该项未覆盖每日与试炼全部 UI 或第 114 章专项。

## 窗口独立副本

对应 [UIHero.RefreshRoster](../../../client/Assets/Scripts/Systems/Hero/UI/UIHero.cs) 的 deployed、战力降序和空位规则。原有 15 名已部署均穿 +9 武器。换装后新武器 +0 会导致排序下降。为使第二行可正式强化，保留首位 149，另 14 位依次各制造、购买一件本职业武器。未改部署、英雄、等级、战果、计数、激活基线或收据。仅补 520404×5、520403×4、520402×5、76081×420、76094×168、76097×56，14 次制造实扣 93800 金币。装备成交分别由各英雄付款。未请求强化、藏品、商店购买或领奖。

```powershell
pwsh.exe -NoProfile -File tools/side81/mono/Run.ps1 -Gear 153,147,170,171,160,166,165,154,158,146,152,159,163,169
```

两进程复核 gear.log 和 placement.log。重开第二行 153，武器 520404 实例 167，等级 0，有 76101×20、76110×6。所有三条支线均 Active 0。由 [StageGear.ps1](StageGear.ps1) 仅在源库已关闭且目标目录不存在时复制到 `client/Library/GameCLI/Side81/isolated-closeout-gear`。初始库 SHA-256 `d0afc3fb8e70bc4249da1132fb9fa03e3e390033673bac08b3de803b271c2690`，见 window-copy.json。正式窗口使用后的库存或哈希另记。该路径由主操作者管理。

## 余额不足窗口副本

`Run.ps1 -Poor` 按同一检查点原件建立全新隔离库，未使用 supply.py。场次 `b5fdaaa9a1ed43b79dfc6e5e979e8ed0` 的 provenance.json、issue.log、poor.log、balance.log、window-copy.json 记录派发、13 笔真实拍卖行购买、重开与窗口副本。商品 6016 每包 900，先买 12 笔各 100 包，再买 3 包。余额 1118466 + 4000 − 900 × 1203 = 39766，距金币商店商品 425 的 40000 差 234。已核库存 1，三条支线 Active 0，无制造、强化、抽取、金币商店确认或领奖。使用 `StageGear.ps1 -Poor -Run b5fdaaa9a1ed43b79dfc6e5e979e8ed0` 复制到 `client/Library/GameCLI/Side81/isolated-closeout-poor`，开始时数据库 SHA-256 为 `1ce2d6f29b086cc666dd71184a45252d867373c05f2583bf38e4d77b3eb6604c`。后续由主操作者控制。

R2 复用 a9bb73b8790e41168969bddaa1f88dc9 的原始检查点，源库哈希与上列一致。首次运行 -Retry 时隔离目录正确，复制清单仍写入该场次旧文件 window-copy.json，覆盖其原目标路径。保留现状并另存 window-retry.json，脚本已改为分开输出。R1 的目标路径以本文、当轮窗口 sandbox、源哈希及业务原片为准，不把当前清单当作 R1 原件。两份隔离库、检查点和两轮交易原件均独立。
