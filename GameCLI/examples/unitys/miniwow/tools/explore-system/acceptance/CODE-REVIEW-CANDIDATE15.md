# Candidate15 独立静态代码与职责审阅

结论：candidate15 的 C01、C03、C04、C05 静态增量通过。此结论与 candidate14 已签且逐 SHA 保持的范围合并使用，不签 C02 实际 CLR、功能、像素、完整动态流程或最终用户档恢复。D15 原运行失败必须保留，新候选的可见性与生命周期仍由独立 R 验收。

审阅者 `/root/code_review15`，2026-12-10，独立于实现者和 Unity 操作者。本次未调用 Unity/CLI/Play、窗口、录屏或注册表；未改产品、冻结源、检查规则、历史证据。仅写本报告、配置报告和新 Library 审计。

## 候选、源码与既签范围

- manifest：`client/Library/GameCLI/ExploreSystem/candidate15/manifest.json`，8099 项，SHA256 `1a9d3030f117417d768f1db3277a97f1418698f367330a30b03cac7a6c3e4711`。本人独立重算每项文件长度与 SHA，零漂移。34 份政策快照与其当前原源、candidate14 的 logicalSource 均同 SHA。
- 相对 candidate14 恰 6 项逻辑差：唯一运行时源 `HomeGraveyardWorldView.cs`；新增显式冻结原 `UIHeroBehaviorBubble.cs`、`UIMountCom.cs`、`UIUtils.cs`；`graveyard/MECHANISMS.md` 与 `freeze_candidate.py`。没有移除。政策快照物理目录迁移未当成业务修改。
- candidate14 正式代码报告 SHA `ab4a6f1ad1fbee348b6f5ddab90a983f189aa592f9f2bd28b4f82156555af4d2`。其 93 份实际手写范围（含 15 个 Editor）逐项复核，仅上述 WorldView 改变；其余 92 份和既签相关来源按 SHA 复用。不声称本轮全文重读 93 源或完整项目。
- 本人读完整当前 WorldView、HomeGraveyardRuntime、HomeGraveyardBubble，实读原泡完整源、原挂点完整源、UIUtils.GetUIPos，作者 Full/Rect 与创建/序列化片段及正式 Home.unity 的实际两个 Rect。没有新增字段、方法、判断、catch、框架、VM 或业务事件。
- 当前 WorldView SHA `fa9f80ba99d63f04de104365e639ff8618ff4e7a65580241e496a796bf892dc5`。独立逆替换两个坐标调用/输出后 SHA 精确回到14的 `b74caf5557de09d1528afd878b77855b31322077c9d50d447b2953fdbfe432b7`；当前短25字节，CRLF保持。因此除这段投影外的职责、成员顺序与清理逻辑均按既签字节复用。

## C01：当前检查与原始边界

|原件（bubble-projection-repair15-development01）|独立核对|
|---|---|
|code.json|passed；273 源、44744 行、5292 成员均有文档。逐源 SHA 同当前和冻结。10 条 reviewRequired 与14通过原件完全相同，沿既签人工判断，不声称零提示。|
|architecture.json|passed；327 源、13 系统，逐源 SHA 同当前和冻结。保留反射、接口、动态调用与预处理分支等静态覆盖限制。|
|compile.json|completed，waited=true，isCompiling=false，UTC 14:04:24.8207304。仅核原件，不替实际 CLR/DLL 装载签字。|
|console-error-r02.json|UTC 14:04:55.2975315，error 0；仅该时刻原记录。|
|editor-after-compile.json|UTC 14:04:55.3977230，Stopped、unpaused；不推定后续独占验收状态。|

code/architecture 报告 SHA 分别为 `4e058e434da8452dd41e077aeea3897f60031e8ff7dd2692b15be61a1fe9ad09`、`4952122123b7a393f02e27f5309ec9d3b8c0f9f5bea5e3ce44a3845abe35b4c0`。首轮 Console 的 `--limit` 无效，stderr 明示 `Unexpected argument: --limit`；该失败原件保留，不能拿它当零错报告。273 运行时源扫描不冒称全部 Editor 自动规则覆盖。

## C03/C04：投影与所有权

原先 ScreenPointToLocalPointInRectangle 返回相对父 pivot 的局部点，却被直接写入子泡 anchoredPosition。正式场景与作者一致：父 GraveyardWorldPresentation 为 Full、pivot(0,1)，泡 anchor/pivot(.5,.5)。1080×1920 时子锚点相对父原点为(540,-960)，直接写 AP 会重复引入这个位移。此结论来自实际序列化值与坐标契约，不把静态几何当成运行画面。

当前仍先把实际 actor.position + 原2.5高度投影到 screen；改用同父 Rect 平面的 ScreenPointToWorldPointInRectangle，保持 overlay 用 null、其他模式用 canvas.worldCamera，再赋 bubble.transform.position。世界位置表达泡 pivot 的位置，不再把父 pivot 局部点混入 anchor 偏移。保持现有 Canvas 平面与原泡艺术/锚点，不增加 clamp、硬编码半屏偏移、重建资源或额外 Update 状态。

Runtime 仍只读村庄访次快照和实际 Actor，原真实到达/内点/离场路径不变。WorldView 只在 Reviving 展示并把访次交给 Bubble 投影 fillAmount；该改动不改 phase、start/end、HP、容量、支付、收据、持久化或下一动作。Remove/Retain/Clear/OnDisable 均按既签源保持。字段均在方法前，public 方法在 private OnDisable 前；新增局部 world 符合命名、英文注释与现有参数分组，没有新增成员顺序问题。

## C05 静态：原方法与目标重载

原 UIHeroBehaviorBubble.SetStatus/SetTime/OnUpdate/SetProgress 只切 Rebirthing 页及原截止进度；UIMountCom.OnUpdate 取真实 root.position 或 rootPos，加 offsetPos，再经 UIUtils.GetUIPos 转换后写 FGUI xy。GetUIPos 使用真实 camera.WorldToScreenPoint、翻转屏幕 y、GRoot.GlobalToLocal。沿用的是实际世界挂点→正确 UI 坐标→展示的机制，产品必要差异是 FGUI→UGUI 的坐标表达；不能机械复制 FGUI xy 为 UGUI AP。

实读目标 Unity2022.3.61f1 的 `UnityEngine.UIModule.xml:556`，签名是 `(RectTransform, Vector2, Camera, out Vector3)`，返回值表示是否命中矩形平面，与点是否在矩形内无关。目标版本来自 ProjectVersion.txt。实读 development 的 TMP_TextSelector_A.LateUpdate 同一调用及 B.LateUpdate 的世界点赋 Transform.position 用法；A 的弹窗赋值被注释，不能谎称 A 已执行了该赋值。SDK XML SHA `44042fdf692dc20b635d2663df7459f99eb3cfb82587ff044fe5a42f11deca68`。

本次未新增返回值过滤；当前绑定平面/相机是既有实际契约，不扩大声称任意旋转、无效相机或视锥外也正确。独立执行源码漂移只读检查仍 stale：559 项、196 changed；未刷新 baseline。阅读范围只限具体调用，不能由 inventory 推出全工程已审。三份新显式原来源的 SHA 与既有反编译 code-index 独立吻合，原字节未改。

## 证据与未签范围

本次原始证据：`client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate15-r01/` 下 `audit.json`、`summary.json`、`HomeGraveyardWorldView.cs.diff`、`actual-reads.json`、`cross-check.json`、源码漂移 stdout/stderr。审计保存每项 SHA、配置复用组与当前检查源身份，可逐项追溯。

原 R215001 的真实125死亡 phase2泡出屏及 `visual-grv14-r01/review.json` failed 不被本报告覆盖成通过。新候选须独立核同帧 actor投影点/泡pivot、Back/Progress/Icon可见、10秒动态、代表尺寸/安全区和清理；Ghost像素、实际CLR、合法完整循环、用户保护与最终精确恢复、MW-066/MW-041整体完成均不由本报告签署。690文件/24884972bytes 的产品代码和Widget来源索引不是全资产或 standalone安装验收。
