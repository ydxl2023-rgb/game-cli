# MW-040 R1 独立媒体审查

**只通过共用界面可见流程与试炼锁定抽检。成长试炼开放后未验证。** 历史第十章存档只覆盖共用链。没有从新档自然推进到 61422 的证据，无法签收试炼入口、页面、奖励手领、切页、关闭重开、动效及适配，也无法据此判定与原作开放画面一致。录像不能证明结算、持久化或资源释放。

产品下 `client/Library/GameCLI/MW040/` 的 `candidate01.json`（含配置）SHA256 为 `b4b4311cf7569a65d2a8362654026aa3e89ea4e270b75d1748e6af4c8c5f87bc`。A 为同候选预检 `20261215-024032-preflight`，B 为 `20261215-024344-R1`。三段产品实录均可解码，视频哈希与各自 manifest 相符。只读复查，未操作 Unity 或存档。

## 核对结果

- A unlock 时间轴 #01–12。主城约 1.94 秒点章节，2.97 秒见领取按钮，3.19 秒手领 61194，3.70–4.95 秒见蒙层、两项奖励和金色标题展开。5.42 秒关闭后卷轴展开，5.94–6.93 秒见功能解锁。feature.png 明示“首充入口”。
- A unlock #13–22。7.30 秒关闭解锁提示后自动出现首充，奖励栏、角色、价格依次出现，锤上有闪电。细查 8.850–9.850 秒 #03–04、#14–15，约 9.03 秒关闭回章节，9.73 秒返回主城，无持续遮挡。
- A manual #01–20。主城重开首充，细查 1.700–2.750 秒 #04–16，先压暗并显出奖品，再出现人物、按钮和电光。automatic.png 和 manual.png 首日奖励一致。3.48 秒关闭，3.79–4.17 秒主城恢复。入口 104 对照 017、018 和 unity.jsonl，manual-pts 仅收录关闭，打开时间按画面估计。
- B shared #01–10。已领取历史档，开片首充已显示，1.92 秒关闭，2.00–2.54 秒主城，约 2.70 秒重开，3.40 秒见完整面板。对应 005–007。
- B shared #11–24。宽 1080，高由 1920 经 2160、2340 至 2400，约 5.08、6.35、7.62 秒对照同名截图。7.86 秒点第 5 天，奖品变为 10、80、200。018 的模拟安全区下沿留 64、上沿留 96 逻辑像素。细查 9.900–11.300 秒 #02–03、#11–12，10.02 秒点第 4 天后变为 400、5、5，约 10.90 秒回到 1920 保持选择。12.20 秒点第 5 天恢复相应奖品，13.11 秒关闭回主城。三次点击均命中对应页签。短屏锤顶超出画面，标题、页签、奖品和价格完整，未见持续裁切关键内容、明显拉伸、遮挡或残留。录段内重开发生在尺寸往返前，末次关闭后未再重开。
- 试炼锁定抽检通过。主城采样未见成长试炼入口。A 的 003、016、024 和 B 的 004、010、013、016、020、024、029（*-trial.json）均为 gate 61422，claimed、visible、open 均为 false，count 为 0，route 为 None。

## 本地索引

按 analyze-video quick ui-motion 先 scan 再 inspect，聚合图及同名 txt 在 Git 根 `.ai-debug/video-analysis/MW040-{unlock,manual,shared}/quick/`，编号按各自 timeline-atlas-01 或上述细查区间。三片约 24 fps，按各自 *-pts.json 的秒数与编号日志对齐。*-selection.json 初始游戏矩形 437.625×778，窗口采集 (794,72) 438×778，初始缩放约 0.405。B 动态段保留两侧余量，按高 778 折算其余三档约 0.360、0.332、0.324。未逐帧审查。

|目录|文件|SHA256|
|---|---|---|
| A | automatic.png | 0d6e91d620490bbbdc9019afb4826fdede2af2cb5dc9473378fbb1f5ac759081 |
| A | feature.png | 86c5d59369fffb47c15214d9dfcf76131dd7652ffb29bb2017ea8e25f9062283 |
| A | manual-pts.json | 4d1562fc81bf0fa58b447bdddfbb423e7de8056382bfc93909c2b6129b725bb6 |
| A | manual.png | f244687e1b217f7d0587d0457949eb3ab90a94c2b5bf5ec9388cbf38b3394d1a |
| A | unlock-pts.json | 5e61f1459b9a25462a8d18726a1d87ec4a2024ef24733c7aceda1079b6673a7a |
| A | manual-window-video/capture.mp4 | 9fe8c819b7c74f07af09ab1fbe6ac98935dfc2a7e0860d35732b89757442f59a |
| A | unlock-window-video/capture.mp4 | 68412bfa389c2b7119be9502aceae6d1a07cfa37dc5171614827493228fad048 |
| B | 1920False.png | 19536a33c44f99803755beec19dfd3b6a9473f0245780542c078306b52cc9914 |
| B | 2160False.png | e6048577f515652323f6afd7cd6001f00e9a552d1b784e32e16cad674ffcf4df |
| B | 2340False.png | 4bab41a2946be0beddf86a61713af79e9ee5892c3040f4c4471b2caebecfea64 |
| B | 2400False.png | b539830bdca9551bccf2713933004d5fcd5dffd898f2d66ec65a2c263dcebe22 |
| B | 2400True.png | 0b8611f2da1bb0312fb2abb9ac094ecdb5dae5f33f863f4371a9e72d1dc88a50 |
| B | selected1920False.png | a83dcf5aff95d252aa32523bb79a3b8973546724ae95e741a57473468fff50de |
| B | selected2400False.png | 6c2139e65dc0e7d1e5f771dd4d3bb2a877e9a7cccc8edf44a0ec75eb2ab1559b |
| B | selected2400True.png | acf7aba69505a98ed1b5bba1ba9a5d96966f3ed1f9346c14fe4aedbac50b5827 |
| B | shared-pts.json | c47fd52f9841e890f902a1e5497da1009dcd76bd3370bce724a51e8301ef7ce4 |
| B | shared-window-video/capture.mp4 | 7455eb95d9e89c4852389692668cb561cacf4f52a5d80413cba26522ed2193df |
