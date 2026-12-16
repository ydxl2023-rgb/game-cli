# MW-046 / 055 独立媒体审查 R6

[候选](../candidates/R6.json) SHA256 C17448A337285EAB072A98252E2779368D2DF1B75E0739A9E42C03F75C9895E1，接 [R5](media-R5.md) 的 00081，补材料快速测试。**动态媒体验收未通过。五段 MP4 均持续显示上轮三路结算，14 笔领取动作在对应画面中均不可见。仅一张静态截图能独立佐证本轮副本结算。**

## 原片与复核

根目录 client/Library/GameCLI/Continuous/MW055-R6/20261216-123023-696c3ad5，原片 recordings-000001/clip-00000N/window-video/capture.mp4。446×794，validation.json 均解码成功。用 clock.json 对齐 actions.jsonl，片内时间为秒，列出各段近似末 PTS 及 analyze-video ui-motion deep 精查区间。图集位于 Git 根 .ai-debug/video-analysis/capture/deep。

|片与图集目录|相对起点|帧数、末 PTS|精查片内范围|SHA256|
|---|---|---|---|---|
|1 · 20261216-203922|0|4380，182.51|25.700～28.658|00836CDDCF5C72C724BDA526F9DAA8FE70DA8BA2E6CDF94D168690EA29FF3444|
|2 · 20261216-203924|180.332|4368，182.00|76.500～79.458|F358AF9E6C2496371BC7DEAA6ABBEF2995F803856E08E9FEE0018E5042000E99|
|3 · 20261216-203952|360.112|4371，182.09|89.500～92.458|9A9CFF39CCCF39387ADB57AE35B0CDEA734C4D72FF1E05FA1B33FF5478065DF6|
|4 · 20261216-204403|540.202|4379，182.43|139.500～142.458|CAC0EF1AC9EC4020982B8026288220F6104B6AA036C857F1B789AB7459729B5E|
|5 · 20261216-204428|720.465|2391，99.58|94.000～96.958|086676A1C7631BDEF4D6BCE349168EE0C003B24962A707629B9A408B86F165FC|

全片图集与上述精查均见「5.鼠人巷道」三路成功、失败、成功。另以 FFmpeg freezedetect=n=-50dB:d=1 全片复核，各片均仅报 freeze_start=0，无 freeze_end。相同阈值下，R5 第三片最后一次冻结起于 114.800063 秒，第四片自零秒持续冻结。该检测只佐证画面缺少变化，不能据此认定客户端逻辑停止。

- 第一至四片分别精查 62002、62006、62102、62112 的 ReceiveClick，另有 62003～62005、62108、62101、62107、62104～62106、62111 的记录。对照 tools/task-dialogue-guide-foundation/ui/layout.json 的 TaskItem 与 tools/growth-capability-batch/a/level-ui-source.json 的 RewardPage，均未见对应列表、领取印记、奖励层或关闭反馈。第五片末仍未显示 462-0461-draw-before.json 的第21章跟踪项 62113。
- 根目录 39 张 PNG 按 SHA256 分三组。compare-7.png 同组 33 张（5611CBA2…），loaded-home.png 同组 5 张（5BAA64CF…），两种裁切均为同一旧战果，包括所有 pending、reward、unlock 及矿井结算截图。无法用这些图补齐时间轴。
- 唯一例外为 0275-encounter-settlement.png，SHA256 A3249200AAC1768FBF93354ACCC3D1BC3979A25ACDC8430EFF6F524BF29180E0。可见「累计完成20级紫色稀有度副本」绿勾及「赤巾矿窟-普通」，全体获得 670，队伍2通关、队伍3死亡，队伍1尚暗，底部提示点击任意位置返回主城。仅支持这一时刻，无法签认动画时序、返回或后续领取。

复核范围限媒体。无法凭此次视频补签 R5 的 61912、62001 或本轮任务，需要先确认采集画面随界面切换而更新。资源自然节奏、第22～26章及存档恢复不在本报告判定范围内。
