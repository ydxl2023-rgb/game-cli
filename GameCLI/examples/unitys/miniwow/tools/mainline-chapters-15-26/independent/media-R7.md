# MW-046 / 055 独立媒体审查 R7

[候选](../candidates/R7.json) SHA256 69DB091C17C021BE8A40DBCB0BD7CC9200B4A989E83B4B3331D0A981C618D8E6。**录像恢复更新，确实显示了待确认的招募结果。未见点击关闭、回城或后续补英雄操作。**

原片 client/Library/GameCLI/Continuous/MW055-R7/20261216-131718-678bf123/recordings-000001/clip-000001/window-video/capture.mp4，SHA256 F5B7FFDAEC4358DDD692371772B1FB4C4D35736259C258C9C0F1731C7F148D6F。446×794，263 帧，validation.json 解码成功，末 PTS 10.932389 秒。analyze-video ui-motion deep 图集、精查及完整帧位于 Git 根 .ai-debug/video-analysis/capture/deep/20261216-211803。以下为图集近似秒数。

- 0～3.960 加载，4.600 主城，4.700 已出现「招募成功」。精查 4.400～7.100，4.754～6.881 持续显示结果。约 7 秒切回加载画面，7.058～10.891 未再见主城或任务列表。
- 图集无法辨认英雄名与数量，复查 5.200 秒目标帧 full-frame-000005200ms.png，原片相邻 PTS 5.174226、5.220919。暗底中央金色标题下，左侧蓝发持杖角色，右侧绿字「烈焰艾拉」、一颗星、金条 20/20 和绿色 +10。底部「点击任意处关闭界面」清晰，内容与位置符合 tools/hero-system/completion/recruit-ui-layout.json 的 n6 及 recruit-popups-source.json 所录 Hero 包。进度条左侧头像为绿色，与左侧角色外观不同，单帧不足以判断该图标是否按角色变化。
- failure.json 记录恢复招募确认时工具写页面记录遇到 current_case 属性缺失。片中没有从点击招募到发放的过程，不能据恢复页推断新发英雄、重复发放或确认完成。未补签 [R6](media-R6.md) 冻结时段。
