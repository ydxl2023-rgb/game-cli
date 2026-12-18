# 证据索引

产品目录为相对根。原始媒体、受保护存档和 CLI 日志留在忽略目录，交付只保留轻量摘要、脚本及非个人数据。禁止把原档、镜像或检查点作为产品资源分发。

## 制作与静态证据

- client/Library/GameCLI/Fixed174 下 list、ready、数字工单文件、drift.json、before、apply.log、export.log、compile.json、console.json、fixed-expansion-plan.json、fixed-expansion-apply.json、fixed-expansion-sample.json、recheck.log。早期 assets.log 记录旧材质名字判定过严，其来源核对见 [原生制作](ASSETS.md)。
- 同目录 check.log、check-1797573669786-all.json、check-1797573669786-architecture.json、symbols.log、symbols.json 分别记录检查原报与三组条件复算。review 子目录含独立来源读取、资产回读、审片图集、ledger.py 和 media.py。轻量结果见 [配置](report/R1-config.json)、[Excel](report/excel.json)、[几何](report/geometry.json)。
- client/Library/GameCLI/DFIX174Assets 下 bindings.json、room-source.json、bounds.json、effects-source.json、shader-audit.json、chapter-plan.json。正式资产在 client/Assets。模型、技能、弹道、地图和哈希分别见 [怪物](monsters.csv)、[表现](skills.csv)、[房间](scenes.csv)、[资源](resources.csv)。
- [正式重载调用](report/logic/FixedReportReview.cs)、[Mono 调用环境](report/logic/logic.ps1)、[逐关输入结果](report/logic/logic.jsonl)、[独立校验](report/logic/check_logic.py)、[计算摘要](report/logic/logic-check.json)。原脚本运行目录为产品根，脚本来源及临时编译目录为 Fixed174/review。归档版每行保留隔离输入哈希、15 名英雄投影、各路各波、动作数、敌方播放 ID、奖励定义与空实发。未保存原始用户档。

## 运行证据

[会话](quick-sessions.csv) 的 run/session 拼接到 client/Library/GameCLI/Continuous。会话根查 transactions.jsonl、checkpoints、actions.jsonl、unity.jsonl、restoration.json、final-editor.json、final-console.json。每个检查点取原文件 SHA256，按父哈希接续。正式实战见 [逐场](fights.csv)、[录像](clips.csv)、[结果](results.csv)。预检 mode 为 preflight，正式为 formal。时间定位为片号/零基帧/秒，媒体路径为 recordings-000001/片号/window-video 下 capture.mp4、video-timestamps.tsv。R2 另见 boss-*.png、row-*.png。

R1 原始 quick-clips.csv 中 10、11 两片 sealed=False。Fixed174/safe-stop.log、recovery.log、recover-media.py 及 R1/recovery、逐片 recovered.json 记录取消后处理。第 10 片 5760 帧，5761 个源样本，尾端多一个源采样。第 11 片 16 帧，仅收尾。保留原 MP4，完整解码，逐帧 PTS 对齐误差 0。未声称两片自动关闭或全程无间隙。第 10 片包含 107005、107006。原始 quick-fights.csv 仅索引自动封片，补全后以 fights.csv 为准。

在产品根运行 python -B -X utf8 加本目录下 quick_index.py、report/media_index.py、report/build.py，按此顺序重算自动记录、恢复片索引、统计与离线总览。前两步需本机忽略目录。已有轻量归档时只需最后一步。
