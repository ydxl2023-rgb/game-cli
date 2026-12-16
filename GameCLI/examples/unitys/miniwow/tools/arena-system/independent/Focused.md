# MW-042 授权定向复验

**两项显示修复通过，所测内页安全区已补证。冻结候选新增一处代码格式错误。** 范围限本次授权，沿用 R3 其余实测结果和未覆盖项。独立审核只读候选、日志、界面原图和账本，未操作 Unity、修改产品或另跑测试。

冻结文件 candidates/Focused.json 的 SHA256 为 133D904297961267D62B5AEC42EF59BAE9B4CCF86717336ACD57CB88353F9AE4，基于 8bd92d64，交接时七项文件哈希逐一复算相符。以下运行目录相对 client/Library/GameCLI/Continuous。两组输入均核对 source.json 的本地原件及哈希。

|目录|输入与操作|证据|
|---|---|---|
|arena-focused-account/20261216-085445-3b765250|R3 用户档副本的败局。1080×2400，20次实际派发，无不稳定命中|36.31秒。两片263、449帧，末 PTS 10.93、18.68秒|
|arena-focused-victory/20261216-085522-c064a9bf|R3 章节辅助档的胜局。14次实际派发，无不稳定命中|29.35秒。单片572帧，末 PTS 23.80秒|

## 缺陷复核

1. **胜负显示 passed。** 原 UIPvPArenaStatisticView:129、158～159 按结果切换 winCtrl 和双方颜色。MiniwowArenaSetup.Stats 绑定资源，UIArena.Statistics 与 Tab 按战报切换左右徽标、三组双方条色和背景。解压两份 snapshot-before 的持久战报核 won，账户为负、章节为胜。复看 history.png、settlement.png 及 view-history、view-returned、view-settlement。败局左侧我方战力817、−2、失败，右侧胜利，左右徽标 jjc_bg_9/8，进度条 jjc_bg_11/12。胜局左侧2638、+30、胜利，右侧失败，徽标和条色均反向。两组详情切至敌方治疗时总览背景均隐藏，切回总览状态正确。两条入口分别为战报统计和回放结果统计，未另开新战斗。
2. **缺票遮挡 passed。** UIArena.Purchase 打开购买框前隐藏 notice。账户组 short.png 有“挑战次数不足”，buy-prompt.png 及 buy-stable.png 可读价格和剩余次数，view-short 与 view-prompt 的 notice 从 true 到 false。取消时竞技场和全部物品与 shortage 快照相同。重新确认扣50钻并增加1票。
3. **内页安全区补证。** focused_review.py 在 rank() 之后查找已创建的 UIArena，ArenaObservation.Presentation 对实际 ViewportSafeArea 应用边距并读取锚点。账户组 view-rank、history、detail、returned、settlement、short、prompt、insets 共八次 1080×2400，底64、顶约96。原图及 actions.jsonl 对应流程可操作。不扩展到未打开页面或真机刘海屏。

## 规范、账本与恢复

- client/Library/GameCLI/ArenaSystem 的 extra-compile 等待完成、extra-errors 错误0。extra-ui-dry-run 和 extra-ui-apply 均成功，244图15页，两组 native 扫描无错误。
- 冻结时 extra-code.json 为 failed。与 R3 比对，新增 UIArena.cs:1117 OX010，隐藏 notice 后与 return 间缺空行。原 ViewportSafeArea OX007、FirstRechargeSystem OX007 与 OX013、HomeRewardView OX034 仍在。extra-architecture 为 incomplete，与 R3 同九个 OXA_CONDITIONAL。冻结后格式整理及静态复查由主验收记录另列，本结论不将其视为重新实跑。
- 两组 snapshot-before 与 snapshot-after 的 arena 和 items 均逐值一致，重看未产生交易或再次结算。三份原片及 video-timestamps.tsv 与各自 video-index.json 哈希匹配，索引无错。两组 protection.json 的类型化档及完整原生命名空间规范化哈希与最新保护基线匹配。各自原档、类型化档、完整命名空间及三份镜像均复算通过。两份 restoration.json 的 exactNamespace、exactTyped 均 true，规范化哈希一致，errors 为空，无活动备份或录制进程。final-editor 均停止且未暂停，final-console 错误0。
