# MW-036 候选 2 媒体复验

清单 candidate2.json SHA256 `eada84238116dc8557688bb4cae45fca077d32f706a9bcde07c675a4b2719bbc`。对比候选 1，产品变动为 UIFirstRecharge、VMFirstRecharge、制作脚本与该页预制。入口、配置、原始图与骨骼清单未变。沿用 [R1](media-R1.md) 的 61194 解锁顺序、入口和重启专项证据。R2 取 0402 已领旧档，覆盖本次页面修复及受影响操作。

原片 `client/Library/GameCLI/MW036/20261214-143856-R2/affected-window-video/capture.mp4` SHA256 `8bd9fbd9e5655758ac8107f2df34d2ee049a722d93b2d163bb5a25e5a7211716` 与 manifest 一致，closed、decodeExit 0，438×778 VFR 870 帧，末 PTS 36.214378。按 affected-pts.json 对齐，22 次指针均命中同名控件。Git 根 `.ai-debug/video-analysis/mw036-r2-affected/quick` 保留 analyze-video ui-motion 的两张时间轴与三段 inspect。下述截图和观察编号均在本轮原片上级运行目录。

## 复核结果

- **价格提示透点已修复。** 1920 的 21.096～22.430、2400 的 26.459～27.796、2400 模拟安全区的 30.800～32.129 分别命中 ChargeClick 和 CloseFeedbackClick。提示期间 038～041、052～055、064～067 共 12 次下层 Day5、信息、关闭和价格射线均无命中，关闭后选中日分别保持 1、1、5。inspect 26.38～29.04 #9 仍显示暗罩，#10～14 回到首日，28.808 再点 Day5，#15 才切第 5 天。安全区下 33.128 切第 4 天，返回 1920 后 35.133 关闭。未见错误跳转、遮挡或页面残留。
- **七日遮字已修复。** 14.099～20.085 实点 2→3→4→5→6→7→1。day1～7.png 对照同一行，邻近文字有缩小，首尾字形完整。奖励数量和排列与准备表相符，未购资格仍为首日，价格￥6，无计时、领取或额外奖励。
- **首技能末行可读，边距较小。** 8.919 信息、9.627 绝愈重咒，015 命中 BubbleDescription，term.png 显示会心解释。inspect 11.82～13.60 #1～2 关闭术语，018 滚动返回 True。skill.png 与 bottom.png 对照，末行略上移，可辨 4 级攻击 220%、22 星解锁，字底仍紧贴深色边框。13.549 和 13.846 分层返回。未发现需要再次退回的文字缺失。
- **自动、提前关闭、手动重开和特效切换通过本次观察。** 片头已是自动展示，002 events 空。1.929 关闭，inspect 2.00～4.95 对照 006～007，提前关闭时 ready=false，未产生事件。约 4.8 秒重新打开，角色、名字「毁灭先知」及价格依次出现，执锤角色和闪电持续变化。009 仅一次 rendered 参数 4。010、023、035 的 glow/light/Effect 随首日→第 2 日→首日出现、消失、恢复。076 live=0，只剩 Flame/Sparks。此为可见效果及运行观测，不能证明粒子与原版逐帧相同或全部后台资源释放。

|截图|SHA256|
|---|---|
|price2400False.png|52ca89cbfeec02f1b5e35e8d608839dca0ca6b69d54a853784b37303d211d803|
|back2400False.png|c4e184c3d10c907501cb8ad879f1065ca2348d2b8bf142eea00a770cb86a8e0a|
|day1.png|419f25a0a8f440aaf5d85c8a303195d1e33155fc5fab6c8f5c9d56ced7643dda|
|skill.png|feb6074e84ab3c7042a3db79b45bc2c7731e7d40bc8554f79d78fce9289e3b62|
|bottom.png|f0a66a59634dde285af603ac738b5bd9936ad90dbfa8de85881c25dccca4bdb8|

本次两项媒体缺陷关闭，未发现新增阻塞项。片头未覆盖自动页入场，片中未自然派发 61201，媒体复核不签收弱引导、正式任务计数或存档业务。
