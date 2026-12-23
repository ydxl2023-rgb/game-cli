# B3 独立启动审片

N6 在配置期间继续出帧，画面却基本静止。两组均出现短暂方屏裁切，恢复竖屏后登录页稳定。**本次录制中 N6 从配置开始到按钮可命中多用约 118 ms。** 仅对照这两次录制，性能统计另见 [B3 结果](config/RESULTS.md)。

| 真实采样与事件 | cfgfilmn · N6 | cfgfilms · C6 |
|---|---:|---:|
| 000 首个封面，1080×1920 | 0.653 s，帧 1 | 0.615 s，帧 1 |
| 001 方屏，1080×1080 | 1.145、1.265 s | 1.101、2.970、2.981 s |
| 002 恢复 1080×1920 | 1.295 s，帧 8 | 3.034 s，帧 9 |
| 002 首次录到「进入游戏」 | 3.295 s，帧 124 | 3.034 s，帧 9 |
| 最后一次录到登录页 | 6.962 s | 6.957 s |
| 配置开始 → ready | 1908.28 ms，帧 5 → 115 | 1750.48 ms，帧 5 → 5 |
| 开始 → login 标记 | 1990.62 ms，帧 120 | 1826.33 ms，帧 9 |
| 开始 → clickable | 2001.96 ms，帧 121 | 1883.54 ms，帧 10 |

- 两组从相同封面进入方屏，人物下半部被裁掉，进度条由可见变为消失。[N6 方屏](raw/visual-start/cfgfilmn/game-001-1080x1080/decoded.jpg)与 [C6 方屏](raw/visual-start/cfgfilms/game-001-1080x1080/decoded.jpg)前两次采样相隔约 120 和 1870 ms。录制依据 Unity 的 Screen 尺寸分段，只能确认游戏缓冲区变化，无法界定外部窗口呈现及裁切持续时间。
- [N6 竖屏](raw/visual-start/cfgfilmn/game-002-1080x1920/decoded.jpg)的 0–23 号样本均为封面，无明显进度反馈。第 23 号为 3.212 s、帧 119，第 24 号已出现角标、入口和底部文字，主画构图随之改变。[转场细查](raw/visual-start/cfgfilmn/game-002-1080x1920/event-atlas-0001750-0002180ms.jpg)也显示这一变化。[C6 竖屏](raw/visual-start/cfgfilms/game-002-1080x1920/decoded.jpg)从第 0 号即为登录页。记录中未见黑白闪、反复换页、报错弹窗或按钮消失。首帧以前和两次采样之间的闪烁无法排除。
- 两组 ready 均早于系统安装完成和登录，earlyLogin 为 0。N6 等待 110 帧，C6 的 begin 和 ready 在同帧。按 [探针](config/ConfigProbe.cs)判定 EnterClick 已激活、可交互且中心射线首命中归属该按钮。该时点不等于用户点击成功。短片止于登录，后续进游戏需另查操作证据。

## 证据与复核方法

原始目录为 C:/MWB23w/cfgfilmn 和 C:/MWB23w/cfgfilms。六段 MP4 和两组三份 TSV 均与 [SHA-256 索引](raw/visual-start/references.csv)相符。审阅 [N6 采样](raw/visual-start/cfgfilmn/pts.tsv)、[启动](raw/visual-start/cfgfilmn/startup.tsv)、[命中](raw/visual-start/cfgfilmn/configuration.tsv)及 [C6 采样](raw/visual-start/cfgfilms/pts.tsv)、[启动](raw/visual-start/cfgfilms/startup.tsv)、[命中](raw/visual-start/cfgfilms/configuration.tsv)。表中秒数来自采样时钟，毫秒按事件 tick 差及 10 MHz 频率计算。两种时钟由游戏帧号关联。[录制器](config/RecordGame.cs.inc)在帧尾取样并以固定 12 fps 编码，直接拼接播放会压缩长帧间隔。

先对六段逐一运行 analyze-video 的 deep/ui-motion scan，再细查 N6 第 002 段的编码时间 1.750–2.180 s。N6 第 001 段只有两帧，scan 在第 13 格越界，保留错误记录。另以随附 FFmpeg 按解码顺序直接汇成每段一张 decoded.jpg，配同名 txt 列出零基序号、采样秒、游戏帧、步骤、原片名。自左向右逐行，长段每行十格，尾行空格不计。ffprobe 实际帧数分别为 1+2+69、1+3+48，与 pts 一一相符，合计 124 个记录帧。
