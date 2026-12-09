# B01 新档主流程阻塞

2026-12-03，冻结候选573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd。

fresh-05-skip-confirm使用实际UIHomeOpening Skip→可见确认→Confirm，之后同一新档自然完成60001至60106，包括修复、购买、制作、实际治疗及探索。医院真实服务收入50已产生，常规招募计数0。没有注入任务、资源或英雄。

60112实际付费后83010由1变0、pendingHorn=60112，任务保持Active。原heroDrawVideo.mp4播放器active/enabled=true、isPrepared=true、isPlaying=false、isPaused=true，frame=0、time=0。影片179帧、24fps、7.458秒。07:11:01、04、08 UTC三次独立只读样本中，Application.isFocused=true、timeScale=1，同一UI和decoder实例不变。VM MovieVisible=true、DialogueVisible=false、RetryVisible=false；真实OnPrepared、OnMovieFinished、OnMovieError委托均已订阅。

主runner按原180秒正常等待后失败，没有调用Play、Seek、完成事件或隐藏的Skip。原始证据：fresh-05-skip-confirm/FAILURE.txt、failure-movies.json、unity.jsonl、chapter-observations.jsonl、录制清单，及paid-video-readonly下的3份样本、独立CLI、capture-response.json和actual-paid-video-zero.png。

该片和UIRecruit C#与首章已签收候选相同；当前现象不能据此确定为本章新增代码缺陷，也不能豁免本轮B01。根因尚未确定，应由开发分析产品播放链路与Editor环境。B01结论为incomplete，不把原片自然播放或完整首章流程标通过。

该轮已typed恢复一致，native-after.json原生SHA f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c；frozen-after.json中5565文件无漂移；failure-console.json为0 error；final-stopped-status-response.json确认Unity两项Play标记均false。已退回根实现者，继续其授权的其余独立专项，验收者不修改交付消缺。
