# 原始证据索引

所有路径相对 Miniwow。原片、原始业务档、备份和 CLI 在本机忽略目录，不随报告分发。下列目录相对 client/Library/GameCLI/Continuous。

|阶段|目录|原片数|关键节点|
|---|---|---:|---|
|预检|HeroCheckA/20261218-042736-1eaba118|3|片 3 的 4.8 部署、25.688 三路战、78.1 结算、95.9 重启后回城|
|R1|HeroBatch1/20261218-043231-ef4ba57a|2|片 2 的 10.404 切换缺图，145 路径误判|
|R1|HeroBatch1Draw/20261218-043310-ea708049|1|19.1 招募、34.7 转片、61.2 重启后主城|
|R2|HeroBatch2/20261218-043719-8e7e1149|3|片 2 的 5.5 至 38.2 连续详情，片 3 三档尺寸与安全区|
|R2|HeroBatch2Arena/20261218-043845-1dcd7ed2|1|20.766 双人阵、22.357 入场、28.3 胜利，退出未提交|
|R3|HeroBatch3/20261218-044139-88b96c4f|1|7.5 自动回放、24.507 排名、26.473 回城、39.1 重启后主城|

各目录下 unity.jsonl、actions.jsonl、transactions.jsonl、checkpoints、restoration.json、final-console.json 和 visible-editor-before-play.png 记录实际操作与恢复。详情分支另有 details.jsonl。recordings-000001/video-index.json 用本地 PTS 关联事件，clip-00000N/manifest.json 和 window-video/capture.mp4、video-timestamps.tsv、capture-timestamps.tsv 保留封片与时间戳。使用原 start_capture、finish_capture 链。截图为运行前检查，画面帧证据以原片和独立采样为准。

[时间索引](media.csv) 的详情时间按观测时钟折算，精确帧以原片 PTS 为准。[战报](battle.csv) 按英雄、波次、回合和播放键给出技能候选，关联片段而非逐击 PTS，精确触发点仍未签。每段 MP4 和 PTS 摘要见 [校验结果](validation.json)。[独立原片复核](REVIEW.md) 列出画面与账本的分别结论。

同级 HeroRollout 目录保留 ping.json、compile2/3.json、console2/3.json、preview.json、apply.json、media.log、code-final.json、architecture-final.json、code-r2.json、architecture-r2.json、freeze.json、freeze2.json、freeze3.json、Independent、build.log、export.log 及数据库前后回读。所有 HeroBatch 仅用于本单测试，R3 仅使用 R2 已扣款结果副本。
