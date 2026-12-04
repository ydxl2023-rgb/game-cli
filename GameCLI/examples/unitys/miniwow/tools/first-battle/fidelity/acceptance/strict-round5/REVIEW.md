# MW-024 首关 101001 独立验收

**最终结果 passed。** 第五轮候选通过首关全流程、手领金币及第四轮剩余三项严格视觉复验。采用 9∶20 Unity Game View，原始证据为 66.906 秒、1337 张 540×1200 JPEG 与实际时间索引。归档已通过 ZIP 完整性校验。 [候选快照](../../strict/CANDIDATE.json) · [全流程录像](unity-playthrough.mp4) · [原始 CLI](unity.jsonl) · [原始帧 ZIP](raw-capture.zip) · [SHA-256](raw-capture.sha256)

| 第五轮实测 | 结果 | 证据 |
| --- | --- | --- |
| 任务指引、地图、选关、集结、三路战斗、分路判定、总结果、回城 | passed | 从隔离存档逐步真实点击。第一、二队出现成功覆盖时第三队仍在战斗；三队结束后才汇总。 [全流程画面](overview.jpg) |
| 选关署名和推荐战力 | passed | 4.992 秒。正文右下可读署名，推荐战力旁出现金色双剑与 370。指引手、新关标记、首通章与奖励框同时可见。 [本轮](detail.jpg) · [原片](../strict-round4/refdetail.jpg) |
| 怒火连斩末击 | passed | 43.208–43.258 秒。金弧落下时白金亮心扩展至英雄和 Boss 之间，与飞石同步可见；43.358 秒后留地面金环并收散。 [连续帧](boss.jpg) · [原片](../strict-round4/refboss.jpg) |
| 三队结果卡 | passed | 61.489 秒。三人全身肖像与成功带相接，卡内为当前队伍的职业计数，第一、二队的「1输出」和第三队的「1坦克」有明暗区分。 [本轮](result.jpg) · [原片](../strict-round4/refresult.jpg) |
| 金币及退出 | passed | 回城余额 19000，点击任务后为 19400。Console 错误计数 0；Restore 后指纹与备份前完全一致，随后停止 Play Mode，录制进程退出码 0。 [原始 CLI](unity.jsonl) |

第五轮集中变更详情绑定与战斗显示。本轮重新记录完整胜利、回城与手领，其余功能采用第四轮独立复验。满血按模型 125、129、133 余血 65、58、44；弱队 0、0、44 允许重试。重复领取及重登后余额维持 19400；历史存档保留通关及领取状态；快速重进后新场继续播放，迟到旧场提交被拒。 [第四轮逐项报告](../strict-round4/REVIEW.md) · [强队原始日志](../strict-round4/healthy.jsonl) · [弱队原始日志](../strict-round4/weak.jsonl) · [旧档原始日志](../strict-round4/legacy.jsonl)
