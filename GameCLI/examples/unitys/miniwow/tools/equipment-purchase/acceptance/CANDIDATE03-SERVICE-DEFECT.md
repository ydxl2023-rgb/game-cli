# 候选03：实际休息没有抢占税提交

R独立实跑2026-12-07；candidate03 SHA256 `5a631dc36eda708466980263a288d8097ffb02cd6dc92a40b4f66a7c2866428a`，6373文件前后逐文件无变化。本缺陷已退M，R未修正式交付。

声明边界取本次最新protected当前档副本，保留全部既有本人钱包/资源与随机seed；新增具名`declared-rest-attempt:125`待交税收据，仅用于服务优先级测试，其90/72/18参数复制实际已观测收据，**不作为自然收入、合法英雄资金或章节来源证明**。将125既有返程输入设成有限LeavingMap阶段后，由真实框架走完Returning/Transfer/Tax；玩家自己经原指针走到60017，打开原旅店页。

在真实Tax arrival时钟0.111997604秒（frame1487）一次暂停Editor观察。原UIInn.RestClick经顶层raycast实际受理，本人金币499916→499899，消耗原食物并创建真实休息截止；没有改业务时钟、Actor位置或税timer。正常恢复真实Play后，frame1537/gameTime+1.09177仍有休息截止，TownVisitor Shape active=false，但税已提交：balance0→18，具名receipt.submitted从false变true。原Tax路线自然退役，说明低优先Tax未被已开始Rest打断。原作Rest3高于Tax20，不能在隐身休息中续交税。

原始目录：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-114156-party-equipment-purchase-boundary-rest-tax`。主要证据：

- `rest-tax-before-actual-rest-pointer.json`及真实pointer before/after。
- `rest-tax-real-paid-service-before-resume`、`rest-tax-one-real-second-after-resume`，完整对象归`rest-tax-priority-verdict.json`。
- `rest-tax-real-frames.jsonl`、`actual-rest-priority-over-tax-raw-manifest.json`、原Play Console0。
- `failure.json`保留预期业务断言失败，未覆盖。
- `restoration-summary.json`完整native7逐值恢复true、activeBackup=false；`final-editor-status.json`在03:44:57Z为Stopped。

工具证据限制：该进程执行期间R曾向同一外部Python文件增补后续case，运行中已加载代码没有改变，但Python linecache在打印异常时读取新文件，使main的行文本显示为相邻后续case代码。Rest函数及实际断言、所有原native请求、帧与完整verdict一致，不应根据那条main行文本误判执行了caption/viewport case。原异常不修写。之后每次执行前都归档全部外部工具源码与SHA；运行期间不再改同一文件。该工具问题不替代或掩盖上面实际收据提交的产品证据。

必要复验：实际Rest开始后退掉/暂停该Hero Tax路线且不提交；服务完成后从实际位置恢复同一receipt真实税点路线并重新等待0.5秒。结合原未付费GotoHealing970、实际Healing2、Rest3和Tax20/Buy99顺序，复验医院原路线不会覆盖高优先工作或把税点Waiting误当医院到达。保留既有价格/材料/本人钱包/医院和税点原绑定，不新增状态框架。
