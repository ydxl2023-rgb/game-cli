# 首章视频阻塞诊断

2026-12-03。产品仍为candidate04，诊断没有修改影片、产品C#或任务完成条件。

- 原heroDrawVideo.mp4完整音视频解码成功，FFmpeg exit0、无错误；SHA256 35dfe233271b9b7d85c54d48e56d505485f76b5835136c16f0bb435858d9d761。原始命令与结果位于client/Library/GameCLI/ChapterTwo/video-diagnosis/clip-validation.json。
- 后台多轮prepare成功但frame0；GameView的Application.isFocused=true不等于原生编辑器isApplicationActive=true。后台设置、重启Editor、clip/url与输出方式、重新编码、编辑器pause/resume及原生消息队列实验均未解决后台启动。
- 用户实际把Unity置于前台后，原生isApplicationActive=true；同一candidate04、同一原片、同一受保护自然付费检查点，帧18→46→75→103→131→159后原生播放自然结束，进入60113，pendingHorn清0、83010仍0、regularCount仍0。证据runs/20261203-193034-paid-video-foreground，目录位于client/Library/GameCLI/ChapterTwo。
- 该对照证明文件和现有链路可工作，并定位到本次Editor后台启动条件；不外推所有平台的后台播放规则。未用假结束、Seek或任务注入替代原生结束。
- 开发检查点恢复只证明视频对照，不替代B01新档验收。独立验收者随后在candidate04上执行无from-fixture的同一真正新档首章与第二章；fresh-final-01已自然完成18+5任务至60321，付费原片播放、Stop/Play付费恢复后自然结束、两章经济核账和重启均通过。最终SUMMARY为29/29 passed=true，B01已关闭；实际证据见tools/chapter-two/acceptance/candidate04。
