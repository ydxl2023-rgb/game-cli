# C0 联合功能与恢复独立核查

首次交接，候选 `ce3f4e98c115ee02100fc3ed8bda84d04515e8e625a5f92c752447828c69cbfd`。本报告按同一候选运行分段，路径相对产品 `client/Library/GameCLI/MW078`。独立验收只读已有原始证据，没有操作 Unity、触碰活动档或更改候选。静态结论见 [C0 静态验收](c0-static.md)。媒体可读性另审。

**C0 整体未通过。** 三次保护运行后自然同档连续 14/96 已领，手领 9、自动 5。前十章剩余 49 项，后四章 33 项仍缺自然链。历史档确认 10→11 迁移及自动首充未计进度，未确认重启与手动观察。工具失败集中见两次自然运行和一次历史档入口。MW-034 负向、成交及招募表现复验、活动联验均缺本轮有效证据，人工规范问题 C0-S1 另见静态报告。首次交接未使用三次追加修复。

## 第二段自然链 20261215-032133

目录 `natural/20261215-032133`，92.21 秒。lineage 的输入、候选、脚本和观察器均与上一自然段相接。输入 SHA256 为 `b8fcb0000d13d4e271b27e1d254f272aca833002a0bc90c18dd9c75d9095c3ca`，005 村庄逐值同上一断点，60107 待领，余额 18680。

- 008～015 两句旅店对白依次展开，四次 ContinueClick 均命中，016 仍是待领。017 唯一 TaskClick 命中，最近 PTS 6.209620 秒。018 跟踪 60108，村金 18690，新增 60107 唯一收据。持久任务仅 60107 变成状态 2，待播对白清空，没有再次扣建造费。村庄仅 items 与 receipts 变更，共 10 张经济收据。
- **工具断言中断，60108 购买未验。** 021 前往命中，录像最近 PTS 2.251097 秒。runner.py 第 116～121 行先等只读 ShopPointer，再发送一次，022 发送结果为 null，断言失败。023 已见 UIShop 与三个 SelectClick，但没有 6006 受理结果或确认输入。该商品为 10 金购 77011×1，实际无库存、余额或购买次数变化。不能据此判定商品不可买。60107 已领和中断两个存档 SHA256 均为 `125f94bd1e1c2884f265e8c68c51e0af52641673f0b5f4af2eb6cd384179c9fa`，与 origin 相符，任务和村庄逐值一致，可从 60108 Active 继续。
- 两份 manifest 的 20 个文件大小和 SHA256 匹配。与第一自然段共 7 段、70 个文件。保护 archive 为 `78b30b3d92293f27b8773e1664467bb33e0477fe804bd758108a3fb84eef4309`，三对镜像逐字节一致并各自匹配登记哈希，typed 指纹逐项匹配，规范化哈希均等于前两次。restoration 确认 exactNamespace、exactTyped，无活动备份、录制 PID 和清理错误，03:23:05 UTC 停止且未暂停，Console 错误 0。

## 第一段自然链 20261215-031331

目录 `natural/20261215-031331`，321.13 秒。该段结束时自然链 **13/96 已领，手领 8、自动 5**。60107 已修复旅店、任务待领。本段没有认定产品失败。

1. `lineage.json` 指回 R2 新档根 20261214-104119 和 R3 的 20261214-105502，输入 SHA256 复算为 `8f1c205b54ac96dfc8fc4211b80a1261b50daf6c84170e3f35fcb9d664e1be9a`。候选与 resume.py 哈希分别匹配冻结清单及其对应行。005/006 显示 60114 Active，余额 18860，已有 125、129。时间推进和新版字段使村庄与旧档不完全同值，号角 83008 已在 005 恢复至 16，未计入任务奖励。
2. 007 命中 TaskClick，008 对白 3030001「急召我收到了」，009 命中 ContinueClick。两次接受时间戳分别为 639329012860978352、639329012924485094，录像最近 PTS 为 2.297686、8.627718 秒。未再发 HornClick。010/011 已转跟踪 60107，新增 133 和对应体力、成长、钱包。006 至 010 只有物品 70001 变化，18860→18960。持久任务仅 60114 变为进度 1、状态 2，村庄新增唯一 60114 收据，无手领输入。核 `claims.jsonl` 和 `60114-claimed-natural-preferences.json`，后者 SHA256 为 `177e229615bfcae6fb5124cab53ac6fba2399c5685ac6c6c56497e732fb4476b`。
3. **工具等待失败。** 014 RepairClick 已命中，015 等待 Completed 150 秒超时。016 仍见 OriginalBuildingPanel 的 Close 与 RepairVisible 的 Repair，楼级、余额未变化。018 真实关闭，022 前往，025 出现 ConfirmClick，026 只有名称，未计受理。029 唯一确认命中，030 旅店 60017 到一级，村金 18960→18680，新增建造收据 60017001，其他物品不变。相对 60114 已领存档，村庄只变更 items、buildings、buildingUpgradeReceipts，任务侧 60107 进度 1、状态 1，pendingDialogues 为 [60107]，没有领取收据。032/033 显示旅店开火对白。
4. **工具封片目录重名。** `failure.json` 显示 route.py 第 619 行对相同任务再次开片，window_recording.py 第 175 行为已有 task-60107-window-video 抛出 FileExistsError。5 段既有 manifest 的 50 个文件大小和 SHA256 全部通过，第二次未开片。首个 60107 片含 RepairClick，控制片 0016、0020、0027 各含 Close、TaskClick、ConfirmClick。未见重复有效确认。`operator-0031-natural-preferences.json` 和 `interrupted-natural-preferences.json` 同哈希 `b8fcb0000d13d4e271b27e1d254f272aca833002a0bc90c18dd9c75d9095c3ca`，origin 无合成字段，末次 033 村庄逐值相等。可从该点接续对白和领取。

## 第一段历史档 20261215-031914-late

目录 `history/20261215-031914-late`，124.92 秒。首次加载 10→11 的派发和既有收据保留通过。**未验证完整重启、手动首充、两店负向与后续章节。**

- `source.json` 输入指向 MW054/20261214-105718-late/0975-terminal-natural-preferences.json，SHA256 重算为 `9f539c30778cb496936e23d2e4ad54b134128c2fe7eef98ea21346ea72f8f697`。源记录 driver 对应冻结的共用 late.py，未单独记载 history.py 或候选哈希，归属同时依赖本次交接和运行目录。不得据文件名中的 natural 纳入自然链。
- 005 及 0006 中既有 64 份任务逐 ID 对比无变化，含 63 项主线和 10010。新增 61195、61197、61198、61100、61201 顺序和进度为 8、0、8、0、0，状态均为 0。跟踪 61195，HUD 显示 11-1、8/9。60 份村庄收据逐项未变，常规招募 8 次、英雄、装备账本和村金 35918 均保持。物品仅 83008 由 7 恢复至 20。旧档附带挂机、招募池刷新、探索和日期状态变化，不能声称整档字节不变。
- **工具入口超时。** `failure.json` 在 random-dungeon-system/batch.py 第 37 行等待 Home input 45 秒停止，尚未进入 history.py 的专项操作。005 中 input 为 false，ChargeClick、Day1～7、InfoClick、CloseClick 可交互，firstRechargePopupDay 已写 15。与 FirstRechargeSystem.Observe 的自动展示分支一致，61201 仍为 0，未见支付或奖励。没有封片，不能认定弹窗外观、关闭命中和后续返回。007 与 continuation 一致，0006 持久输入哈希为 `14d67a62ed462240d2daf998c4f1aa1e8147faf798d9c6f107af16f517be9e33`。

## 前两次保护与清理

两次分别在 UTC 03:13:31、03:19:14 捕获。逐次重算 protection.json 的 archive、completeNamespace、typed 三组镜像，三对文件各自逐字节一致并匹配登记哈希。两次 archive 分别为 `64395b94c1a0c86608277956201455ea6d0368a21263f7a8a8fc873aad7cc81a`、`c65aded7e9d2a43482ff6bb6e54358ad0590b12c931827c4eb3d55ec6675ad69`。native-before 与 native-cache-match 均指向当次 archive。

两次 typed-backup.fingerprint 解码均与 typed-restored 的 3 项逐值相同。对备份规范化复算，7 项命名空间 SHA256 为 `dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee`，3 项类型化 SHA256 为 `1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93`，与各次 restoration 记录一致。恢复工具逐值比较结果 exactNamespace 和 exactTyped 均为真，无活动备份、录制 PID 或恢复错误。两次 final-editor 均停止、未暂停、未切换，final-console 错误 0。这些结论仅对应上述两次退出时点。
