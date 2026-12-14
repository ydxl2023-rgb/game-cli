# MW-075 验收运行工具

只在产品根目录执行。只允许持有本项目唯一 Unity 调度权的操作者传入 `--execute`。缺少该参数时仅核模块、编译引用、观察器哈希、CLI 与 FFmpeg 可用性和 033 检查点。没有启动编辑器、换档或录制的隐式入口。

```powershell
python -X utf8 tools/shop-market-system/acceptance/prepare.py preview01
python -X utf8 tools/shop-market-system/acceptance/runner.py preview01 preflight
python -X utf8 tools/shop-market-system/acceptance/runner.py preview01 preflight --execute
```

`prepare.py` 借用 070 的编译流程，保留旧的 PartyReviewObserver 顶层射线和摇杆手势，以及 072 的 CompletionObserver.Navigation 对真实 NPC 位置的计算。新标签对应全新的 Library 目录。源文件或 Unity 程序集变更后重新编译，保留以前的失败记录。不要覆盖既有目录。

预检仅跑一笔真实交易，60019 入口、6001 两份、同帧提交、飞物释放、返回、完整重启和账本核对。另查 Int64 时钟、入口、切页、刷新取消的字段及射线。完成后仍须查看当前原片及恢复证明。开发自检、资源复核、隔离账本和这条预检均无权签署 MW-075。

## 整体交接

完整预检通过后才冻结统一候选。由主 Agent 按上一级唯一 ROUNDS 记录实际轮次和缺陷。首轮将命令中的 `preflight` 替换为 `round1`，一次执行全部组。若有失败，再按统一修复后的影响选 `round2` 或 `round3`，通过 `--groups` 明列受影响、失败和未验组。不得由本脚本另开批次、自动重试交易或替代独立签字。正常通过即结束。

| 组 | 证据与边界 |
|---|---|
| material | 自然购买与日报、快捷调整、取消、重复提交、实际医院生产和重启 |
| gold | 真实村庄配置、说明、到账、售罄。自然条件满足时用 413 后接搜索 |
| bazaar | 原资格检查，隔离门槛下的刷新取消、401、只剩 402 免费的二次确认、刷新、402、405，2400 安全区点击与 2160/2340 几何 |
| clock | 过期确认、三次自动刷新、24 小时额度、离线、回拨和重启 |
| levels | 声明村庄 6、地区 1 至 6 和金币输入。核 413 锁定、分档与批量 |
| ticket | 声明村庄 7，真实 413 交易和搜索扣券及重启。不能当作自然达级 |
| whistle | 声明集市资格，实际购买 405、招募和结果确认 |
| real-window | 先真实消耗一次额度，再声明迁移相位。关页后经过约 30 秒真实窗口，核 Home 时钟。没有调整操作系统时间 |

当前用户档与 033 检查点分开。检查点核原文件大小及 SHA256。当前档已具备 413 代表链条件时优先用当次受保护的 typed 输入。第 14 章门槛先核实未解锁，另在隔离分支暂时把资格输入换成该档已领的 60101，finally 还原 61431，未把 61431 标为已领。高档和时间用例也不伪造任务或商品收据。

## 证据与收尾

输出在 `client/Library/GameCLI/ShopMarket/runs`。每次使用 protect_current_user 和 verify_original，保存当次 typed 及完整 namespace 双镜像。保留原始 unity.jsonl、groups.json、每个带时间的指针、原 start_capture/finish_capture 的 window-video MP4 及其源帧和展示 PTS。解码只度量画面变化，不改写原片。原片 PTS 对照点击使用同帧 UTC ticks 和 gdigrab 的 inputStartUnix。控件观测不代替人工观看。

工具故障导致的漏测和产品问题要分别判定。批内不改脚本。异常和可捕获中断离开上下文时关闭录制，返回 Login，检查场景释放，再恢复、持久化、停止和检查暂停状态，核双镜像、活动备份和录制进程。以 restoration.json、final-editor.json、final-console.json 及原始 CLI 为准。若出现不可捕获的进程终止或校验失败，保留当次所有备份，先核当时原档，禁止按历史检查点恢复。

代码基线仍有 stale。该工具不写入源码索引。实体确认机制参考 development ShopEntity.ConfirmPurchase。实际点击使用目标 UIWidget.GetVM、Send 的立即分派及 TaskSystem.Subscribe/Unsubscribe 调用，按绑定业务 ID 和顶层射线选择控件。只在 Library 里编译观察器，不把验收代码加入运行产品。
