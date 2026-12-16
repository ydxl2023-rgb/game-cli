# 外部指针观察器

## 首充页挡住主城输入

适用于目标是进入主城的验证。首充展示、购买、取消或引导本身是待验内容时，保留原页面并按对应用例验收。

1. **先判顶层，再等输入**。完成最新全档双镜像保护、启动录制后，在每次加载观察器后调用 MiniwowProgressProbe.Read，读 top、input、chapter、buttons。也在解锁提示或签到关闭后复查。不要等到 enter 返回才开始判断。旧的 Timed.enter 和 DirectLogin.enter 内部都可能先等待 input，遇到遮挡就会超时。
2. **确认是自动弹窗**。核对本次没有主动打开首充，top 为 UIFirstRecharge、可见 ChargeClick，等待页面稳定。只用只读等待重试查询。复用 [History.close_first](../mainline-chapters-11-14/history.py)，在有效录制内由 GrowthReviewObserver.Click 命中 UIFirstRecharge 的 CloseClick，使用背景归一化坐标 (0.04, 0.04)。只点一次并核 accepted、页面释放。ChargeClick 是识别线索，点击会触发业务。出现其他页面先辨认，不向未知遮罩发送通用关闭。
3. **再确认主城**。重新读取顶层、input、当前目标身份和首射线，确认任务栏或下一目标确实可点。未派发、派发结果不明和已派发未关闭分别记录，保留截图、原片 PTS 和完整快照，不重发不明操作。每次重启、换档重新判定，不能把之前关闭过的布尔值当成本次证据。
4. **核账与恢复**。允许出现真实的 firstRechargePopupDay 展示回执。单纯自动展示与关闭不应增加礼包、手动打开任务进度或付费权益。检查原输入与实际收据，异常也走既有封片、停用、全档及原生命名空间逐值和哈希恢复。禁止改档、调时、删除日标记、点击领取或屏蔽产品弹窗。

[FirstRechargeSystem](../../client/Assets/Scripts/Systems/FirstRecharge/FirstRechargeSystem.cs) 在 HomeReady、解锁关闭和 SevenDaySignClosed 后检查 ShowPopup，签到有优先权。资格由 FirstRechargeSetting 的 FeatureID 1043 对应 61194 领取决定。当前 [CanShowFirstRecharge](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.FirstRecharge.cs) 比较本地日期的日号，开发版礼包全领时另有判断。同一旧档在不同日期重新载入会重复触发，不能只判断章节、运行次数或沿用昨天的结果。

MW-042 于 2026-12-16 验证。原片与恢复记录在本机 client/Library/GameCLI/Continuous/arena-preflight。074236-8b6c2b17 等待 45 秒失败，原片显示首充页。074506-ee439b3c 走 [Locked.enter](../arena-system/check.py) 识别并复用真实关闭按钮，完成 61201 手领、完整重启与试炼锁定点击，两次均精确恢复。

使用同目录 `build.py` 把 [MiniwowPointerProbe.cs](MiniwowPointerProbe.cs) 与旧观察器一起编译到隔离目录。原始 SHA256 为 `4321972edca126c30802c056d28fa95a6eb9d1c296996da02e93424fdfb51bea`。不向 Assets 或 Player 写入探针。操作者必须先完成当次全档保护和录制准备，重启后重新装载对应的 DLL。

## 调用与解释

通过 UnityCLI 的 `call` 调用类型 `MiniwowPointerProbe`，所有方法均接收一个字符串并返回 JSON 字符串。`Begin` 的参数是序列化请求。下例只在测试档章节页进行滚轮定位和就绪检查。

```python
request = dict(id=uuid.uuid4().hex, name="JumpClick", task=61201,
               recorderPid=review.media.active[0].process.pid,
               owner="UIChapterTask", click=False, scroll=True, timeout=20)
state = json.loads(review.call("MiniwowPointerProbe", "Begin", json.dumps(request)))
while not state["done"]:
    time.sleep(.2)
    state = json.loads(review.call("MiniwowPointerProbe", "Poll", request["id"]))
```

- 每次动作使用全局唯一字符串 id。同一域内相同请求重发只返回当前结果，旧 id 禁止复用。外部还须记录动作和账本，不能跨域依赖内存去重。调用中断时先 `Cancel(id)` 并读回结果。取消不会撤销已发生的滚动或点击。响应未知、重载后查不到、出现 down 或异常均先对账，禁止自动补点。
- 指定名称精确匹配。路径形式用 `TaskGuideTarget.TryResolve` 及实际可见手指判定，附加 `guide` 时同时约束普通按钮名。普通 `MapClick` 不转成指引的 `OpenClick`。有多个可命中按钮时等待唯一目标。可传 `top` 约束 UISystem 栈顶类名、`owner` 约束实际祖先 Widget、`identity` 约束该 Widget 的当前 VM 数字 ID。名称留空时必须提供 owner。商品卡可用 owner 为 UIShopOffer、identity 为实际 offerId。任务行可用 task，兼容原 MaterialClick 的 itemId、HeroRestClick 的 heroId。复杂商品观测仍需保留 ShopPointer 的业务事件和账本。
- `u,v` 为按钮内部归一化位置，默认中心，PreviewClose 沿用旧背景角点。跨帧采集矩形两角与首射线，同一表面相对首样本位移不超过 0.5 逻辑像素并持续至少 80 ms 后才允许派发。时限为实际秒数，取值大于 0 且不超过 120。等待和派发在 Editor 更新中完成，不会阻塞等待业务结果。暂停、退出或取消均停止挂起请求。
- `click=false` 默认纯读，显式 `scroll=true` 会移动真实竖向列表。`click=true` 默认允许滚动。仅单一绑定目标能触发滚动，要求首射线的 IScrollHandler 就是该列表。最多十次，位置不变不重发。任务行须上下边缘均在视口内，保留 1 个本地单位容差。每次重新取绑定与射线。查看 events 的 scroll、owners、row、clip、sampleFrame 核对，不能只看最终可点状态。
- `done` 仅表示请求结束。`accepted` 表示按要求观察到 ready 或派发 clicked。`dispatched` 从尝试按下开始置真，滚轮另看 wheelCount 与 events。按下、释放、点击都走 EventSystem。点击阶段的 UTC ticks 存在 stamp，事件另有 Stopwatch ticks 及 frequency。elapsedMs 是含等待的总时长，workMs 是回调执行耗时。调用方另核页面、对白、业务事务和到账，UGUI 派发成功不证明业务受理。ChargeClick 禁止派发。

## T1 集中修复

源码 SHA256 为 `e79a05d6c94f34487a228d37749bd54d579826de25e5b7dd1228c31d70120a6b`。本次仅变更外部观察器，T0 操作记录保留，无法追溯证明以下新检查曾执行。

- 所有请求均需传当前录制进程的正整数 `recorderPid`。运行器确认录像可用后取当前分片 PID。观察器在等待期间持有同一进程对象，每次更新及发滚轮、按下和点击前检查存活。检测到退出返回 `recorder-lost`。按下后无论能否继续，均在 finally 尝试向按下的处理器释放指针。已派发动作仍需对账。进程存活不能证明画面可解码，也不能排除检查与实际派发之间的系统调度，仍以封片和时间索引核定覆盖。
- 普通导航请求使用 `name="OpenClick", owner="UIHomeEntry", identity=401`。等待期间及派发前检测到任意可见指引手指或 TaskGuideMask 就以 `guide-conflict` 结束。引导用 `name="Main/MainPage/ExploreBtn"` 并核同一 owner、identity，不在普通动作失败后自动改走引导。实际绑定依据为 Home.json 中 401 的 MapPreview、UIHomeEntry.Bind 与 HomeSystem.OnHomeEntry。UIHome.prefab 内旧 MapClick 为 1×1 占位控件，InvalidateOpening 可能激活它，不能代替可见入口。
- 出发请求使用 `name="DepartClick", attemptId=state["attemptId"], eventId=state["eventId"] or ""`，其中 state 取当前 Route 观测，独立核对最近存档收据。固定关 eventId 为空，随机副本必须指定原 eventId。依据 RouteObserver.Route 与 RuntimeManager.QueryRuntime，在当前帧核 FightRuntime.report、gathered、assemblyOnly 和实际 screen → passage → gathering → depart 引用，并核 deployedReport、ready、departing。按下与点击前均检查，未知或不符时以 `departure-mismatch` 结束。结果含实际 attemptId、eventId、stageId 与 attemptFrame。出发后的房间、结算、收据另核。
- 开发期用原 observer-preparation-r02 引用离线编译通过，检查源码无裸 return。组合构建和独立复验另记。

## 实读依据与边界

- 参考 development 的 `Assets/Editor/GameCLI/HomePresentationProbe.Click` 检查唯一按钮、屏幕投影、RaycastAll 首命中及点击处理器。实读同目录 `SystemScenarioProbe.LoginReady/EnterGame`，这里只借鉴检查当前绑定，禁止直接调用 VM 委托替代指针。源码漂移检查显示 559 份文件中 196 份原字节有变化，其中 140 份仅按换行转换即可匹配。SystemScenarioProbe 属其余差异，HomePresentationProbe 哈希一致。未更新共享基线。
- Miniwow 的 `UIWidget.GetVM/Ref`、`UISystem.GetTopWidget()` 与 `SyncClick.Sync` 分别提供当前绑定、页面信息和按钮回调。业务监听由产品自己安装。实读 `UIChapterTask.RefreshTasks`、`UIChapterTaskRow.OnJump/OnReceive`、`UIShopOffer.Bind`、`TaskGuideTarget.TryResolve`、`TaskGuideMask.IsRaycastLocationValid`。行可能因领任务而重建或重排，不能用索引标识。
- 旧 `Chapter076Observer.Pointer/Scroll`、`EquipmentRows.RevealEquipmentRow` 和 Miniwow 的 ChapterProbe、HomeProbe 提供射线和滚动范式。实际 UGUI 1.0.0 的 `StandaloneInputModule.ProcessMousePress/ReleaseMouse` 及 `ScrollRect.OnScroll` 提供按下、释放、点击与滚轮位移依据。本工具同帧发送 UGUI 事件，不合成操作系统鼠标状态，不能验证仅监听 Input.GetMouseButton 的逻辑。
- 历史 `client/Library/GameCLI/MW078/history` 下 033558-late 的 065 原件显示 61201 在第五行，y 为 499.5～685.5，视口为 874.5～1489.5。042511-late 的 009 已排第三行，027 待领排首行。后两项均无法证明第五行滚动成功。旧 MapClick 曾在分离的 IsButtonReady 与 ClickButton 两次调用间失去命中，原因未知。
- 开发期单文件以旧 observer-preparation-r02 的编译引用做离线 Roslyn 编译通过。组合构建、真实运行、视频和独立结论以本目录台账及实际原件为准。
