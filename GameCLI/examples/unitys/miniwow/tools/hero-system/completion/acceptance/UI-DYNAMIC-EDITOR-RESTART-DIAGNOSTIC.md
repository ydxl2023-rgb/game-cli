# 用户追加：正常重启 Editor 后的有界显示诊断

**诊断结果：仍未看到战斗。** 9.429秒原MP4全程是Login／Loading原插画，末端显示“进入游戏”；没有132／155本尊、战斗HUD、多动画或粒子。正常重启Editor没有在这一次同报告短诊断中消除可见问题；根因仍未确定，不据此判为具体产品或工具故障。

这是用户在总第5轮结束后明确要求“重启看下又没损失”授权的一次诊断，非新增整批验收，不重置轮次，不改原第4／5轮failed／incomplete结论。root正常关闭原Editor PID75308并以相同client启动PID66688，只用同一B08冻结report（attemptId `c2235226a3054d58ab02253dc9e9c84e`）以1x播放约6秒，未Resolve、未改产品或工具、未补跑其他业务。本人仅只读原片和记录，没有操作Unity或采集。

原始诊断目录为原144432输出下`user-requested-editor-restart/`。`scope.json`明确`formalRoundStarted=false`、`onlySameFrozenIsolatedReport=true`、`productChanged=false`、`acceptancePassClaimed=false`。原片`same-report-window-video/capture.mp4` SHA256 `10ef98c7ecf06cd9e91ba42c3875843b6b9a0795be0deaee852c31429ed977d1`，实算等于`same-report-manifest.json`；window-video、closed、exit0、decodeExit0，实际GameView442×786、逻辑1080×1920，未最小化。

按analyze-video先scan，全片timeline17格及同名时间索引全部阅读；再inspect3.2–9.3秒，16格及时间索引全部阅读，仍仅插画。未提取完整帧、未新录制。原生opened到six-seconds-state记录frame185→549、rooms3、speed1；这些标量不能替代实际可见播放，不能签动画／特效机制通过。

仅只读登记安全收尾：`restoration-summary.json`确认fresh `20261213-071653Z-current-user-protected/protection.json`为唯一恢复源、完整7值namespace exact、无活动backup；`final-editor.json`在2026-12-13T07:19:57.2809823Z为Stopped／unpaused。`candidate-after-editor-restart.json`仍为68751ecf、changed=[]。最终候选完整性和typed双镜像、Console由root独立证据主签，不以本诊断原片替代。

原第5轮媒体报告与机器签字保持原样：[原终稿](UI-DYNAMIC-TOTAL05.md)、[原签字](UI-DYNAMIC-TOTAL05.json)。本附录及原片／聚合图／索引哈希见 [诊断小索引](UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.json)。不请求追加录制或第6轮。
