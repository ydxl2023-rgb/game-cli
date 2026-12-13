# MW-070 整批执行

准备默认离线：

```text
python tools/hero-system/completion/acceptance/run_batch.py --prepare tools/hero-system/completion/acceptance/PREPARATION.json
```

M移交冻结候选、最新保护和唯一Unity lease后，在产品根执行完整第4轮：

```text
python tools/hero-system/completion/acceptance/run_batch.py --execute --lease-received --round 4 --manifest <冻结候选.json> --protection <当时最新protection.json> --observer <当前CompletionReview.dll> --delivery-index <正式导出绑定编译索引.json>
```

`--delivery-index`只链接真实已有输出，至少有`compile`项，其他导出/绑定/dry-run/apply按原文件路径及sha256记录。不编造日志。运行缺失该索引仍继续其他组，Q01/Q02保持证据缺口。Q04人工规范与Q06媒体结论可通过`--conventions-review`和`--media-review`读取，文件含`passed`与本候选`candidateSha256`；原MP4尚未复核时维持incomplete，后续只读签字不另起业务轮次。

第5轮只选失败及受影响项，其余引用第4轮有效结果和确切检查点：

```text
python tools/hero-system/completion/acceptance/run_batch.py --execute --lease-received --round 5 --manifest <最终候选.json> --protection <新的最新protection.json> --observer <当前CompletionReview.dll> --cases <失败或受影响ID...> --reuse-results <第4轮case-results.json> --reuse-checkpoints <第4轮suite-checkpoints.json> --impact-note <实际修改与复验范围依据> --delivery-index <最终已有输出索引.json>
```

第4轮拒绝`--cases`；第5轮拒绝重跑全部55项，所有失败/incomplete须进入影响范围，Q07每次真实执行。复用前核第4轮候选原清单hash与检查点candidateSha256；未变案例保留原路径/hash/结论，不换编号。自然链复用保留实际取得/升级后的检查点，禁止再次重抽或改随机流。

所有原始证据仍由原Session落`client/Library/GameCLI/MultiPartyBattle/acceptance/<timestamp>-party-hero-completion-batch`。每例前后/真实pointer、trace及结果集中收齐；原`start_capture/finish_capture`产生window-video MP4。自然狩猎按120秒节点分段，制作补给和旅行不改系统时间或seed。`case-results.json`分别标产品/断言失败、工具失败、证据缺口；普通失败不结束无关组。

录制工具若中断，只能保留同候选/同轮已执行与未执行区间后继续，产品修复须等整批收齐再进入下一轮。本文没有授权改产品后借工具续跑逐点验收。Q07实际结束结果在保护run的finally正常Return/Stop/精确恢复之后填写，最终Console保留现场错误旁证。
