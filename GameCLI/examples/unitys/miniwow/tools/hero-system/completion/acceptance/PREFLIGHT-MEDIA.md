# MW-070 工具最短真实链：独立媒体预检

审查日期：2026-12-13。审查者：独立媒体审查 Agent `preflight_media`，未参与产品实现；本批仅只读既有证据并编写本报告，没有操作 Unity、修改产品或补录。

**结论：工具预检媒体链通过。** 已有视频与同次日志共同覆盖登录启动点击响应、进入动态 Home、正常返回登录；采集包含完整 Game View 主体。此结论只属于 `20261213-105015-party-hero-preflight`，不计作 MW-070 新增机制或正式候选通过。

## 证据身份与方法

原始目录（相对 miniwow）：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-105015-party-hero-preflight/`。

|证据|本次核对值|
|---|---|
|`preflight-window-video/capture.mp4` SHA-256|`85b86936d99a1a339715c8972297b045203a4ad3afe973650320581a3453545e`，与交接及 manifest 一致|
|`preflight-manifest.json` SHA-256|`c77f4514de2fa0db4b0e54a64f91687c9ced18222b98afde1ddbd8adeedc6d75`|
|`unity.jsonl` SHA-256|`560fb4312f8f59b1aea1269ac3e6ecf2a0908d0c9bbd7302dd85bb4300e012bd`|
|视频|H.264，438×780，约 6.841 秒；manifest 记 164 帧、完整解码退出码 0|
|采集身份|Unity PID 75308，窗口 `client - App - Android - Unity 2022.3.61f1 <DX11>`；失焦但未最小化|
|几何|逻辑 1080×1920；实采区域 `(741,72,438,779)`，编码补齐至偶数高度 780；`resolutionChanges=false`，无几何异常事件|

遵循项目 Skill、开发流程第 6 节与 analyze-video Skill：本次先执行 `scan -Depth quick -Mode ui-motion`，阅读全片聚合图及索引；随后仅 inspect 2.450–3.350 秒与 4.350–6.050 秒，共阅读 3 张聚合图，未提取完整帧、未导出全帧。视频时间按采集 VFR PTS；日志时间偏移以 `clock.json.inputStartUnix=1797130227.810106` 为参照，近似对应，不伪称逐帧同步。

## 已验项

|检查项|状态与证据|
|---|---|
|登录启动点击及响应|通过。`unity.jsonl` 记录 `ClickStart` 于 UTC 02:50:30.649 返回，距视频起点约 2.839 秒；`entry.json` 为 Login/Entering、startVisible=false。区间图 A 的 #07（2.793 秒）仍显示橙色“进入游戏”，#08（2.851 秒）起变为等待登录文字，证明本次调用有实际可见响应。补充源码核对确认该方法先核真实 Unity 射线最上层点击目标，再派发 pointerClickHandler，详见下文。|
|Home 实际出现且画面更新|通过。区间图 B #03（4.571 秒）仍是登录等待，#04（4.682 秒）已出现 Home；#05–#14（4.792–5.787 秒）显示 Home 场景、HUD、摇杆及底栏，右侧引导提示出现、角色/提示细节有变化，并非全片冻结的旧画面。`IsOpeningReady` 在 UTC 02:50:32.442 返回 true；`home.json` 记录 AwaitRecruit、input=true。|
|正常返回登录|通过。`Return` 于 UTC 02:50:33.686 返回 true，约视频 5.877 秒；区间图 B #14（5.787 秒）仍在 Home，#15（5.898 秒）已恢复“进入游戏”，#16（6.008 秒）及全片图 #16（6.757 秒）保持登录。随后 `IsLoginReady=true`，`Snapshot={registered:0,instances:[]}` 作为同次工具旁证。|
|目标内容与裁剪|通过。全片图 #01–#16 均是竖屏游戏内容；片头登录顶部标志与底部文案、Home 顶部资源栏与底部导航、片尾登录均包含在采集内。未见桌面、Editor 面板遮挡、两侧 Game View 灰边或主体被裁断；聚合图版式周围黑色为空白排版，不能当成原视频黑边。|
|退出与错误旁证|已有日志符合预检收尾：`preflight-live-errors.json` 与 `final-console.json` 的 error 返回数均为 0；`final-editor.json` 为 isPlaying=false。恢复记录声明 exactNamespaceRestored=true、activeBackup=false，native-cache-match passed=true。这里只核对记录内容，未另行重跑或独立重算整个存档恢复。|

主要可见机制为：启动点击后先锁定开始入口并显示等待状态，随后切到 Home；返回请求后恢复登录入口。录像与日志能证明这些时序，不能单凭画面推断业务内部实现。

## 同批补充：启动点击源码核对

未重新扫描或分析媒体。阅读共享 development-rules 后，仅核对 `client/Assets/Editor/MiniwowSessionProbe.cs:210` 的实际方法及紧邻的 Return；`git diff HEAD -- <该文件>` 为空，文件 SHA-256 为 `481e0e60a469a717bcf1a360b7d91bbec2b2759011e6986f77fdc9e8241b3b4b`。此处是工具路径核源，不是产品代码规范或机制验收。

`ClickStart` 在 215–220 行取得当前 UILogin 的 `EnterClick` Button，以其 RectTransform 中心建立左键 PointerEventData；222 行调用 `EventSystem.current.RaycastAll`；223–224 行要求首个 hit 的 `ExecuteEvents.GetEventHandler<IPointerClickHandler>` 等于该 Button，否则抛异常。226 行才通过 `ExecuteEvents.Execute(..., ExecuteEvents.pointerClickHandler)` 派发点击。227–228 行另外检查重复 EnterGame 请求被拒绝；本报告不将其扩展为完整重复请求边界验收。

结合本次 `unity.jsonl` 中 `ClickStart` 正常返回 Snapshot，代码与日志支持该次执行经过真实 Unity 射线目标校验并派发到登录按钮；它仍是程序生成 PointerEventData，不证明物理鼠标输入。`Return`（235–240 行）直接派发 ReturnToLogin 合约，因此返回项仍只认定“合约调用后正常回到登录”，不认定返回控件点击通过。

## 聚合图索引

本机 quick 缓存目录：`D:/sv_client/game-cli/.ai-debug/video-analysis/capture/quick/`。每图同名 `.txt` 为时间索引；该目录是 helper 可替换缓存，后续其他同名 capture 分析可能覆盖，复查前应核对下列哈希或从原片重建。

|别名 / 文件|关键编号|SHA-256|
|---|---|---|
|全片：`timeline-atlas-01.jpg`|#01–#16；#10–#13 为 Home，#14–#16 已回登录|`3d5b75b2b066f7d4ff6447564d509094bbc9f3f619f30823dd0a2d1f32fbaa79`|
|A：`event-atlas-0002450-0003350ms.jpg`|#07 2.793 / #08 2.851，登录按钮状态切换|`821b520d438ff83a383f99617a9191e70dea58185eb02b04bfd6bc2d5d45d55b`|
|B：`event-atlas-0004350-0006050ms.jpg`|#03–#04 登录→Home；#04–#14 Home；#14–#15 Home→登录|`0c91215e2d4787347dc0bf425bbf2cdb8f162b8e4e0819ccc620fd9584f28b26`|

## 未验项与边界

- 未验 MW-070 英雄新增机制、成长、升阶、装备、账本事务、存档兼容、跨会话持久化或任何正式验收矩阵条目；本片 Home 仅约 1.2 秒，不支持扩大为完整玩法过程通过。
- 未绑定本录像到之后新增/修改的产品源码、配置或资源哈希；原 manifest 的 `acceptanceStatus=not-evaluated`，没有正式 MW-070 候选清单，不能将本报告迁移为后续候选验收。
- 已核对启动点击探针调用、可见响应及实际源码的最上层 Unity 射线目标校验和按钮事件派发；视频采集关闭鼠标绘制，未验证物理鼠标轨迹/输入。返回仍依据 Return 合约调用与可见恢复，不声称验证了玩家点选某个返回控件。
- quick 是代表性抽样与必要区间细查，未做逐帧穷尽；没有观察到黑屏/过期/桌面证据，不宣称排除了所有未采样的瞬时帧。
- 未验其他分辨率、安全区、最小化采集、动态尺寸切换或持续后台性能。现有日志仅能支持本次失焦且未最小化窗口的短链。

本批没有发现需要退回实现者的可见阻塞缺陷。工具短链通过不替代产品机制验收。
