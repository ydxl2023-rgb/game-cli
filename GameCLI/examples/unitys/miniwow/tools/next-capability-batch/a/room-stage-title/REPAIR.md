# A06：房间标题沿冻结战报关卡身份

交付 `../room-stage-title.patch`，只供 M 集中合入。没有改正式 `client/`、配置、Metadata、资产或运行 Unity。补丁只修改 `UIFight.ShowLane` 的签名、参数说明和标题赋值，以及 `FightRuntime.OpenRooms` 的唯一调用；禁止使用隔离源码整文件覆盖正式文件。

## 原方法 → 现有机制 → 必要差异

- 原 `research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleCom.cs:76` 的 `Init(lane)`：输入 lane，取 `dungeonProxy.GroupBattlesData[lane]`，由 `battleData.battleId` 查 `TbBattle.Data`，以 `UIUtils.Language(battleCfg.BattleName)` 赋 sceneName。后续 `ToNextFight` 只推进进度，不将标题改成某个固定第一关名。该方法不拥有通关、领奖或存档提交。
- 目标 `FightRuntime.Prepare` 已用 `battle.CapturePlayback()` 保存独立报告，`report.stageId` 是本场身份；部署调整沿同一冻结关卡构造战报。`OpenRooms` 按冻结 formation 排序创建房间，是 `ShowLane` 唯一生产调用点。复用此参数链，调用 `ShowLane(report.stageId, ...)`。
- 目标 `UIFight.ShowLane` 原先固定 `TEXT_FIGHT_STAGE=319021`，因此不同关卡都显示 1.山脚。改为 `CommonText.Get(Config.Excel.battleEntryConfig[stageId].NameTextID)`，与已有入口的关卡名称来源一致。只传关卡 ID，不读取当前选择、不存额外字段、不加关卡分支、不复制配置或加载器。
- 原 FairyGUI 文本控件在目标对应现有序列化 `Text[] stages`，不改变 VM/Metadata。目标 `CommonText.Get(int)` 是实际单参数重载，经 propCommonText→propLanguage 解析。development 的当前 `CommonText.Get(int, params object[])` 是可变参数版本；此次目标调用不需要复制其不同失败/格式化逻辑。development 源码漂移仍 stale，原始检查输出保留 `source-drift.json`，未刷新源基线。
- 原生命周期保持：`OnUnloadEnter` 对 lane.Close、StopBossHealth、UISystem.CloseWidget(immediate:true)、清空报告与房间引用、卸载场景；不新增取消代次或镜像状态。原 widget 序列化引用及 Bind/Unref 所有权不变。

## 旧报告身份与离线检查

`archive-check/results.json` 使用当前正式 `FightReport.cs`/`FightResolver.cs`、真实原报告与正式 model/play/text 数据执行 `CapturePlayback`，5/5。配置 facade、英雄/属性基础设施沿用既有 resolver-check 桩；这是开发离线检查，不是 Unity UI、完整重启或独立验收。每条原报告均先检查 JSON 里实际存在 `stageId`，没有补默认身份或制造旧报；源报告未被改写。

| 真实原报告 | rule / format | 原与 CapturePlayback 后 stageId | NameTextID | 当前原名称 |
|---|---|---:|---:|---|
| candidate02-boundary-inputs/actual-legacy3-report.json | 2 / 3 | 101001 | 308002 | 1.山脚 |
| candidate02-boundary-inputs/actual-legacy4-report.json | 2 / 4 | 101001 | 308002 | 1.山脚 |
| 20261204-182944-party-battle/actual-committed-report.json | 3 / 5 | 101002 | 308020 | 2.旧山道 |
| 20261206-110334-party-natural-fixed-battle/actual-committed-report.json | 3 / 5 | 101003 | 16074004 | 3.碎石坡 |
| 20261206-111052-party-natural-fixed-battle/actual-committed-report.json | 3 / 5 | 101004 | 16074005 | 4.林间岔路 |

format3 的 56 个动作在原档缺播放定义，经现有显式旧格式导入边界补定义；format4 的 56 个动作保留已有定义；三份 format5 的动作数为 52/62/62，均保留本场身份。`CapturePlayback` 不修改 stageId，也不从当前选择补充它。缺失身份反序列化为 int 默认 0 的畸形报告不被当作合法旧报告；既有 Prepare/部署路径已读取该 ID 配置，本修复不更改其失败语义。更早的 flat `mw024/acceptance/legacy-report.json` 虽有明确 101001，但无 formation/format 字段，未纳入本次运行通过范围。

`archive-source-summary.json`、`archive-check/input-hashes.json` 保留实际原输入与哈希。当前 R 入口 `run_early.fixed_boundaries` 原本对 format3/4/5 做 ArchiveRoundTrip；原 R 的 `GatherArchivedReportBoundary` 还明确校验真实选定关卡与旧报告 stageId 一致。此次扫描当前 NextCapabilityBatch/MultiPartyBattle 验收 runner/observer、first-battle 源工具及正式 Editor：没有 ShowLane 旧签名调用或反射引用。历史 before/freeze/patch 内的旧签名属于只读快照，不修改它们。

## 差异与证据复用边界

`input-manifest.json` 锁定这两份正式输入及隔离候选哈希。`unchanged-methods.json` 比较原 CRLF 字节，断言整文件只有上述精确替换，并记录 22 个未变方法哈希，其中包含 Prepare、加载、动作推进、CaptureFinishedReport、PresentSettlement、卸载、回调、Begin、UpdateLane、ShowResult、Bind。报告类型、动作解析、规则、收益和存档没有修改；这里没有声称 Runtime/UIFight 整文件与旧候选相等。M 合入其他补丁后应按新候选差异再次核对。

当前 Roslyn oathx-code/12、policy SHA `b10a561f263ea04626872d863e123a62b394218ac9812cbd0c1803405dff6902`，两文件 0 issues，原始输入/输出见 `roslyn-*.json`。311 个当前正式自有源码替换这两份隔离文件，使用已安装 Unity 引用/实际 WidgetGenerator 离线编译 0 errors；引用版本冲突及 RecruitCallingView.light 既有警告保留于 `compile.log`。这不能替代 M 的正式 code/architecture、Unity 编译和 Console，也不证明所有框架方法或预处理路径均被静态覆盖。

M 冻结 05 后交 R 的影响复验为：101003/101004 实际三路标题各对应冻结 ID，在交战推进/路段切换后保持原名称；旧 format3/4 的 101001 重播仍为 1.山脚，真实旧 101002 仍解析 2.旧山道。核实 UI 的真实房间标题，不以入口或总结果代替。原通关、账本、收据、动作与旧报告证据可按未变方法/依赖哈希由 R 判断复用；不撤销它们，也不将离线 5/5 宣称为该 UI 缺陷已独立通过。
