# MW-026 candidate01 独立验收报告

当前候选未签收：**27 passed、1 failed（H01）、1 incomplete（B01）**。不建议将MW-026标done。恢复验收者未参与产品实现，没有修改交付、更新数据库、提交、推送或发布。

工程为Studio项目p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3 / Unity项目83c29c9f-21c1-4597-9691-6707ca146fa7，verified路径为examples/unitys/miniwow/client。范围止于第二章5任务、101002有效集结和60321入口，不执行MW-027或101002战斗通关。

## 当前缺陷与缺口

B01：[同一新档阻塞](B01-ISSUE.md)。fresh-05实际Skip→可见确认→Confirm后，自然完成60001至60106；60112扣83010后原heroDrawVideo停在frame0/time0。独立3次样本证明播放器active/enabled/prepared，isPlaying=false、isPaused=true；VM电影页可见，原OnPrepared/OnMovieFinished/OnMovieError均已订阅。Application.isFocused=true仅为Unity报告，不推定原生OS前台状态。按原180秒等待失败，未伪发完成、Seek或跳过付费影片。完整首章18项、真实首战及同档第二章因此未完成，不能由旧档续玩替代。

H01：[新参考视频补证与视觉缺陷](VIDEO-ADDENDUM.md)。新提供视频约5:40～5:53有完整候选聚光轮转→落139；首次引导无倍数/刷新，主HUD隐藏而3D世界透出。candidate01直接显示结果，另有3倍/刷新及实色上部背景。此新证据在Unity移交后独立核对，故更正原H01结论。移交时尚未核对新参考的28/29快照保留于[SUMMARY-at-unity-handoff.json](SUMMARY-at-unity-handoff.json)。视频不用于编造概率或服务器事务。

## 已执行的主要证据

[SUMMARY.json](SUMMARY.json)逐项保存29项状态、实际发现、权威证据路径及SHA。legacy-02为真实首章尾档续玩；boundaries-01为6组隔离边界；supplemental系列补取消、并发服务、重复请求、资源/模型故障和迟到回调。失败目录、原始CLI及每轮runner源码保留，成功重跑不覆盖旧失败。

legacy-02自然完成60212→60217→60218→60219→60220→60321。医院实际待收50到账、任务金币2040独立，19110+50+2040=21200；任务81001+1和首抽-1相抵。139只获得一次、常规计数1；首章英雄/收据/101001通关保持。101002只有集结收据，未通关、lastFight未改变、战斗输入null、房间0；真实Member0→HeroSwap同attempt且行动3→2。

supplemental-reward-02真实重复五项领奖各2次，前后完整村庄快照相等。supplemental-lifecycle-01在真实对话Skip发起的UIRecruitCall加载中返回登录：loadingMap先有请求、页面实例0，返回后请求清除，迟到加载未重开；随后两次关开均单实例。未付费页完整Stop→Play不扣费，已提交结果返回登录再开也不重复扣费/发139。

H02 [viewports-02](viewports-02/matrix-results.json) 8/8真实组通过：[视觉复核](viewports-02/visual-review.json)包含64张原始PNG的SHA与8张组合图。1080×1920/2160/2340/2400各全屏及模拟顶96/底64，覆盖收入入口、医院、原哨、三候选、139结果、旧山道、集结与编辑。每组只导入一次真实第二章起点，再自然推进并执行实际指针；原生几何、EventSystem射线、Spine/图片及完整截图分别保存。没有静态预览替代运行，也没有把缺失Calling页算作已验。此前viewports-01因同Play替换偏好但常驻实体不重载而失败，是夹具编排错误，原证据保留。

## Console、制作与审查边界

正常路径与各轮结束Console为0。两组声明故障各出现且仅出现1条预期Error：stage-load-fail为Unable to load UI resource: ...uifight.prefab；stage-model-fail为显式无效模型导致BattlePassageView.Assemble的IndexOutOfRangeException。原始错误分别保存在supplemental-03对应injected-failure-console.json，核对后才清除并做正常重试，未隐藏意外Error。

A03使用冻结版本正式编译、Metadata、全项目oathx-code/10及架构原始报告；既有7项人工review与静态分析覆盖限制保留。H04独立核对191条原生制作CLI、UGUI/Metadata dry-run/write、4份预制引用和14个原GUID。没有在验收期间重写冻结资产，也不将此表述成独立全量重建。源码漂移检查仍stale，未刷新共享基线，不声称库存等于全源码审阅。

## 移交时完整性

[final-integrity.json](final-integrity.json)及[原始CLI](final-integrity-unity.jsonl)记录Unity移交前的最后核验：两项Play旗false、Console0、无活动MW024-player-backup；原生用户值名称/类型/字节恢复一致，archive SHA f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c。唯一保护入口为ChapterTwo/active-protection.json，没有使用旧ChapterOne active记录。

候选起止SHA均573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd，5565份冻结文件changed=[]。这些为**明确交还Unity时**的事实；实现者之后接手受保护复现与新候选修复，验收者不再操作Editor或产品。

## 逐项结果

|ID|用例|结论|主要原始证据|
|---|---|---|---|
|A01|工程、候选与存档保护|passed|[final-integrity.json](final-integrity.json)、[native-before.json](legacy-02/native-before.json)|
|A02|配置与导出|passed|[source-review-evidence.json](source-review-evidence.json)、[static-review-sources.json](static-review-sources.json)|
|A03|当前候选工程检查|passed|[compile-final.json](../../../client/Library/GameCLI/ChapterTwo/compile-final.json)、[console-final.json](../../../client/Library/GameCLI/ChapterTwo/console-final.json)|
|B01|同一新档自然流程|incomplete|[unity.jsonl](fresh-05-skip-confirm/unity.jsonl)|
|B02|已签收首章入口档继续|passed|[scoped-result.json](legacy-02/scoped-result.json)、[legacy-fixture-source.json](legacy-02/legacy-fixture-source.json)|
|C01|医院真实收入领取|passed|[hospital-collected-before-task-reward.json](legacy-02/hospital-collected-before-task-reward.json)、[claimed-60212.json](legacy-02/claimed-60212.json)|
|C02|空收与错误建筑|passed|[scoped-result.json](boundaries-01/income-empty/scoped-result.json)、[scoped-result.json](supplemental-05/income-other-building/scoped-result.json)|
|C03|重复收款及并发服务|passed|[scoped-result.json](supplemental-01/income-service/scoped-result.json)、[new-paid-service-preserved.json](supplemental-01/income-service/new-paid-service-preserved.json)|
|C04|收款提交边界重启|passed|[scoped-result.json](supplemental-01/income-cancel/scoped-result.json)、[unity.jsonl](supplemental-01/income-cancel/unity.jsonl)|
|D01|60217对话|passed|[brother-completed-native.json](legacy-02/brother-completed-native.json)、[completed-60217.json](legacy-02/completed-60217.json)|
|D02|60218吹哨|passed|[whistle-original-idle-native.json](legacy-02/whistle-original-idle-native.json)、[whistle-original-sui-native.json](legacy-02/whistle-original-sui-native.json)|
|D03|对话取消/重登/重复领奖|passed|[scoped-result.json](supplemental-03/dialogue-cancel/scoped-result.json)、[second-completed-60217-after-restart.json](legacy-02/second-completed-60217-after-restart.json)|
|E01|首抽入口与显示|passed|[first-call-original-candidates-native.json](legacy-02/first-call-original-candidates-native.json)、[first-call-original-candidates-source-graphics.json](legacy-02/first-call-original-candidates-source-graphics.json)|
|E02|实际招募与累计|passed|[first-call-unpaid.json](legacy-02/first-call-unpaid.json)、[first-call-committed-unacknowledged.json](legacy-02/first-call-committed-unacknowledged.json)|
|E03|资源不足与错物品|passed|[scoped-result.json](boundaries-01/call-insufficient/scoped-result.json)、[unity.jsonl](boundaries-01/call-insufficient/unity.jsonl)|
|E04|重复点击与结果回调|passed|[scoped-result.json](supplemental-01/call-duplicate/scoped-result.json)、[actual-duplicate-call-intention.json](supplemental-01/call-duplicate/actual-duplicate-call-intention.json)|
|E05|招募中断恢复|passed|[first-call-result-unacknowledged-after-restart.json](legacy-02/first-call-result-unacknowledged-after-restart.json)、[unpaid-call-full-interruption-after-restart.json](supplemental-lifecycle-01/unpaid-call-full-interruption-after-restart.json)|
|E06|旧档与异常边界|passed|[scoped-result.json](boundaries-01/legacy-fields/scoped-result.json)、[scoped-result.json](boundaries-01/call-owned/scoped-result.json)|
|F01|101002选择与路由|passed|[old-road-before-gather.json](legacy-02/old-road-before-gather.json)、[scoped-result.json](supplemental-05/stage-wrong-stage/scoped-result.json)|
|F02|有效集结|passed|[old-road-valid-assembly-unclaimed.json](legacy-02/old-road-valid-assembly-unclaimed.json)、[actual-old-road-exchange.json](legacy-02/actual-old-road-exchange.json)|
|F03|失败/取消/迟到回调|passed|[scoped-result.json](boundaries-01/stage-invalid/scoped-result.json)、[scoped-result.json](supplemental-02/stage-cancel/scoped-result.json)|
|F04|集结不通关|passed|[actual-old-road-exchange.json](legacy-02/actual-old-road-exchange.json)、[old-road-valid-assembly-unclaimed.json](legacy-02/old-road-valid-assembly-unclaimed.json)|
|F05|集结成功未领重启|passed|[old-road-assembly-unclaimed-after-restart.json](legacy-02/old-road-assembly-unclaimed-after-restart.json)、[claimed-60220.json](legacy-02/claimed-60220.json)|
|G01|章界2→3|passed|[third-chapter-boundary.json](legacy-02/third-chapter-boundary.json)、[third-chapter-boundary-after-restart.json](legacy-02/third-chapter-boundary-after-restart.json)|
|G02|经济逐步对账|passed|[second-economy-audit.json](legacy-02/second-economy-audit.json)、[actual-second-independent-collection.json](supplemental-01/income-service/actual-second-independent-collection.json)|
|H01|视觉与交互|failed|[resource-recovery-summary.json](resource-recovery-summary.json)、[first-call-star-source.json](first-call-star-source.json)|
|H02|四档高度/安全区|passed|[matrix-results.json](viewports-02/matrix-results.json)、[visual-review.json](viewports-02/visual-review.json)|
|H03|生命周期|passed|[scoped-result.json](supplemental-lifecycle-01/scoped-result.json)、[real-call-loading-then-return.json](supplemental-lifecycle-01/real-call-loading-then-return.json)|
|H04|重建回归|passed|[authoring-rebuild-review.json](authoring-rebuild-review.json)、[unity.jsonl](../../../client/Library/GameCLI/ChapterTwo/installation/unity.jsonl)|

后续候选需独立重验B01，以及Calling正常/跳过/关闭/中断恢复、HUD恢复和新增表现的四高度安全区；受影响H01/H02/E04/E05/H03不得沿用candidate01旧通过。签收、数据库状态和发布由根任务在全部required满足后处理。
