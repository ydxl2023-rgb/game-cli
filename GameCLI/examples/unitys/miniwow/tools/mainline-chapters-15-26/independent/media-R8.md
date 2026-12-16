# MW-046 / 055 独立媒体审查 R8

[候选](../candidates/R8.json) SHA256 888817D0BA4860A9A7FDC5300EFBEFAFF8B9F1528F7D4147018B6EE883BA0670，承接 [R7](media-R7.md) 的 00001。**招募结果确认、招募等级弹层关闭和返回主城均有图像及点击证据。主城右侧可见墓碑和人物，未见打开墓地。升级弹层百分比断行。**

原片 client/Library/GameCLI/Continuous/MW055-R8/20261216-131831-befe1d97/recordings-000001/clip-000001/window-video/capture.mp4，SHA256 73D4BB6483BEA04ED06CACFA29D3B678E57EB2B92367DDBB073D552F13CEC89D。446×794，498 帧，validation.json 解码成功，末 PTS 20.712270 秒。analyze-video ui-motion deep 图集和完整帧在 Git 根 .ai-debug/video-analysis/capture/deep/20261216-211915。以下为片内近似秒数。

- 4.500 主城，4.600～6.532 招募成功。精查 5.500～10.700，6.876～8.595 显示「招募等级提升至 3」，8.939～10.314 回到招募页面，10.658 回城。0002～0004 的 ResultCloseClick、PopupCloseClick__3、CloseClick 均为 accepted、ownsRaycast，顶层命中与对应按钮一致。画面证明确认路径，不能据此推断新招募或发放数量。
- 7.500 原帧可见绿、蓝、紫、橙四行概率，第一行「57.0」与「0%」分行，第四行「5.00」与「%」分行，右侧增量也被拆开。原版 tools/hero-system/completion/recruit-popups-source.json 的 HeroCallLvUpPage 使用 HeroCallLvUpItem，行高 54，title 和 prob 文本框分别为 55×32、52×32，字号 22。需核对运行时文本自适应和换行方式，静态原件未证明原版也断行。
- 精查 11.000～16.400。13.500 与 15.000 原帧中，主角约在画面 (222,425)，右侧围墙内有墓碑，约 (337,382) 可见蓝灰发人物，右上约 (405,340) 是灰色形象，左下有围墙开口。坐标以视频左上角为原点。右侧标牌超出画幅，仅见「建」等局部内容，无法确认入口按钮、可达区域或人物身份。底部 21-10「安排11名英雄入驻村庄 (8/11)」可读，左上活动图标与场景文字相叠。16.358 已转到加载。
- 006 回执为第21章 62113。工具尝试 sanctuary-walk-60005，failure.json 报原居民没有可达原生地面。片中未见进墓地、英雄补入或任务刷新，无法据工具报错判定手动路径也不可达。未覆盖后续章节。
