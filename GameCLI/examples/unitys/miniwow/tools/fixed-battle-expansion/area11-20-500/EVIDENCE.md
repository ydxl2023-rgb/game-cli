# 原始证据索引

以下路径均相对 examples/unitys/miniwow。个人信息、镜像和 MP4 只保存在本机忽略目录。表格链接可离线打开。

- client/Library/GameCLI/Fixed500 内的 check.json、ready.json、list.json、MW-*.json、drift.json、methods.txt 记录基线。before 保存源簿，apply.log、export.log、precision-export.log、precision-diff.json、stage.log、readback.log 记录官方导表和复核。资源证据为 fixed-late-*.json、assets.log 与同级 DFIX500Assets。
- Fixed500 内 compile-d.json、console-d.json、check.log、check-*.json、symbols.json 保存编译、代码与条件分支检查。logic/logic.jsonl、logic-check.json、samples.jsonl、samples/、edge/ 保存实际 DLL 结果。独立复算脚本及原报在 Fixed500/review，入口见 REVIEW.md。
- client/Library/GameCLI/Continuous 下按 [会话表](quick-sessions.csv) 的 run/session 定位。protection.json 索引全档、类型化快照和完整命名空间的原件、镜像路径与哈希。source.json、transactions.jsonl、checkpoints/ 记录同链输入输出。unity.jsonl、actions.jsonl、progress.jsonl 记录原始 CLI 和业务过程，restoration.json、final-console.json、duration.json 记录恢复和结束。
- [录像索引](quick-clips.csv) 以 recordings-000001/片号/window-video/capture.mp4 和 video-timestamps.tsv 保存原片与 PTS，sealed.json 保存哈希。定位时间见 [共用回归](quick-fights.csv) 与 [隔离样本](samples.csv)，格式为片号/零基帧/秒。R1 共 31 片 51204 帧，独立解码时间戳最大误差 0。另有预检 5 片。
- R1 会话 DFIX500-R1/20261218-070402-394e7b8c。00008 到 00009 间 16 项差异见 Fixed500/preview-fields.json。医院两名英雄进入等待、领地时间和刷新、自动招募池 44 到 45、挂机时间推进。无预览输入，首通、结算、任务与钱包未改变。
- 恢复后 typedHash 为 165f1dec23c18c1e508ee310f5a9acc6eabd1371ca70c1b905a5b8a40229709b，namespaceHash 为 2148bac48b1b949cb9e4a6067215738a025169663ee3777b3a961f5fec3a629e。5 个会话均精确恢复，最终无活动测试备份与录制进程。
