# R2 防守与助威独立审片

2026-12-17。两组 1080×1920 受测路径的可见操作通过。R1 抢夺底框问题在本次列表已消失，头部遮挡在本次两条路线未复现。未签收全部路线、经济或最终构建。

## 证据定位

候选 candidates/R2.json SHA256 a336f383ad8e3f8d639c0084673422d1b520bcdb2f456a07c819fbeed6fbe371。原片无法独立证明编译输入。产品 client/Library/GameCLI/Continuous 下两任务均已封片，restoration.json 的 exactNamespace、exactTyped 均为 true。各任务 recordings-000001/clip-000001/window-video 下 capture.mp4 和 video-timestamps.tsv 实算 SHA256 与 video-index.json 相符，窗口 422×752。

|任务|帧数、PTS 秒、日志 unix 原点|原片和时间表 SHA256|
|---|---|---|
|Plunder-R2Defense/20261217-063314-805c8a60|2473，0～103.098592，1797489212.158142|b395df5af1044ba5cd7ccda7e05b0bf264030d09b149215cfd50804a1bacd6ce / 1f003c984a2c8cd23e5100e5fe988c809bf665a5619b9eed0a9acc157b346964|
|Plunder-R2Cheer/20261217-063518-f7dac83d|3136，0～130.678238，1797489339.84237|6648937b08afc800548aa0516b6b34171ddb80380fd7bb6eb6b3caf439221b70 / b87f116f4d86730585025bd749d46d60e37cfda371f3fca5b314fef947706475|

按 actions.jsonl 的 dispatched 操作核顺序，回执可能晚于画面。analyze-video quick ui-motion 每组全片 T1～4 和四段 E1～4 聚合图、同名索引在 Git 根 .ai-debug/video-analysis/Plunder-R2Defense 或 Plunder-R2Cheer 的 quick 下。以下秒数为本地采样附近 PTS，关键点按时间表查采样时刻及之后最近一帧，不主张精确首现。原件取 tools/manor-resource-system/ui/source.json 和本目录上级 ui/source.json 的解码实例，未取得相同进度的原作动态。

## 防守

- T1 登录、主城，15.80 已入本人领地。E1 19.30～21.25。locations[0] 后约 19.710 出现暗底卷轴，counter.png 可读本地领主39、73、打飞卡、1级枫叶、采集。DefendClick 后 20.344 派工上下双方、中间资源与计时、木台一人，下方六格及左右按钮。QuickClick 后 20.716 台上两人。DispatchClick 后 21.102 回图。
- E2 21.70～23.25。21.920 重新打开同点，调整阵容左、右分别有助威详情与求助战。plunderButtons[5] 后 #10 约 22.631 左侧“已发送本地助威邀请”跨遮罩与浅色卷轴边界，尾字反差较低，仍可辨，无按钮遮挡。dismiss[0] 后 23.046 已返图。与 ManorResDetailPage 上方 attackPlayerCom、kickBtn 和下方 defendHelpBtn、defendBtn、defendAskBtn 的相对顺序一致。仅证实本地反馈。
- guards.png 左路 73 黄条在上方工人头顶之外，141 黑条在下方工人脚下，资源倒计时在两者间。T2 至 E3 58.00～63.50，左路队伍向上接近平台。E4 63.30～66.20，63.30 尚在图中，约 63.464 出现暗底奖励和左上采集完成条。#04 约 63.878 可辨 1级枫叶采集完成、恭喜获得、枫叶×10。提示先退，奖励仍在。actions[14] 后 65.807 返图，原点清空，LeaveClick 后约 66.02 主城。68.10 起又见登录，94.60 附近主城，片尾登录背景。未见结算层残留。

## 受邀助威

- T1 登录、主城，12.50 本人领地。E1 13.60～16.40。plunderButtons[0] 后 13.784 抢夺。#05 约 14.339 三邻居一仇人，倒计时、刷新、置顶 0/3。金色区约止于 y633，下方外框完整，关闭钮独立。与 ManorLootPage 的 scrollCom 内嵌、closeBtn 下置一致。第二行领主39本地邀请与前往分开。
- InviteClick 39 后约 14.929 提示淡入上移，取消红、确定橙。槽11 后 16.218 回原列表，行序未变。E2 16.95～19.35。第二次同 UID 后 17.266 重新入场，confirmation-True.png 为“是否助威本地领主39?”。与 ManorCollectHelpPage 的 title、content、左 cancelBtn 右 confirmBtn 相符。槽12 后约 19.003 派工。help-team.png 可见攻26、守39，70 对 166，首人59有勾，1/1，闲5总6。符合 ManorResWorkerPage 上下双方、中间计时和资源、下方 workerList 与 helpNameTxt 的布局。
- E3 21.90～24.95。ChooseClick 身份3再1，约 21.926 台空，23.136 台上重现一人。DispatchClick 后 24.932 到访39。E4 24.96～26.38，#06 约 25.426 右路紫箭头，黄条70和上工人头顶留空，下工人脚下黑条156，左端头像贴近邻路木材底座右下边缘，数字未被挡。此处使用另一批工人和资源位置，未重现 R1 同一左路组合。ManorMainPage 左上 viewHead、左下 backBtn、底部 lvCom 可见。两次 LeaveClick 后约 25.887 回本人图，26.169 主城，访客标识收起。
- 后续 T1～4 约 28.3 登录，55.1 主城，97.8 登录，123.7 主城，126.1 后再见登录背景。未见独立助威终局、胜负或奖励画面。不能从返回或重启推断结算。

本次未逐帧核完待机、瞬时按压、全部点击边缘、字体描边、九宫格和动画曲线。未覆盖其余高度、安全区、滚动、全部攻守组合和外部分享。派工预览与换人后战力、奖励入账、重启去重及存档恢复的事务结论由独立账本核查给出。
