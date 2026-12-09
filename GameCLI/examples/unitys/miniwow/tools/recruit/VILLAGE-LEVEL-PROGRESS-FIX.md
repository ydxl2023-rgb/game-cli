# 村庄已晋升但3-2进度未同步

2026-12-05。实际用户状态为村庄`settlementLevel=2`、金币20910、任务60325 Active/progress0；不是1升2交易未提交。用户再点晋升时查看的已是3级条件。本修复处理真实已达等级未回报任务的漏接，不修改晋升条件或把3级解锁。

## 原机制与必要适配

原`PlayerProxy.OnLogin`读取服务器guildLevel；`RequestGuildLevelUpgrade`仅成功ack后令guildLevel=ack.level并发RefreshGuildData。原任务60325为GuildLevelTo目标2，奖励70008×300、81001×1；客户端配置不能证明服务端内部的任务更新调用，未将本地观察机制冒称原服务器实现。

目标`HomeVillageEntity.UpgradeSettlement`已按实际前置、余额验证，克隆候选扣1100并Commit等级2，成功后HomeSystem发HomeVillageChanged。当前`HomeVillageRuntime.ReportProgress`在该通知和Home对话层加载完成时回放已持久业务，但仅遍历旧villageTask表，漏报村庄等级。

修复只在该现有入口发`TaskProgressReported{condition=GuildLevelTo,value=village.settlementLevel}`。沿目标实际`XPluginUtility.FireEvent<T>`同步派发，`TaskSystem.OnProgress`交`TaskEntity.Apply`匹配配置条件、取min(value,target)且单调递增，变更后保存；没有任务ID特判、直接改任务status/进度或发奖。正常1级回放1/2，真实晋升后回放2/2；旧2级档重进自动补Completed；未满足或不足拒绝不提交升级、不误完成。

任务奖励继续原HUD手领事务；重复观察对已完成/已领奖项无变化，旧档原经济/英雄/装备/奖励收据保持。同步不执行新升级，不新增UI/源表/资源/字段，不绕过升3条件，也不因此声称MW-058或第三章完整交付。

## 保护和验证

保护本次最新2级用户档，双副本SHA256 `96aef6039fe7d3502fdf9fabd8291b4c3382d1ee13743c9691dc04f81134263f`，路径`client/Library/GameCLI/VillageLevelProgressFix/20261205-111416/protection.json`。此前Task31档只可作为声明来源的合法1级测试输入，禁止拿其覆盖用户新进度。

候选`village-level-progress-candidate-01`共6095文件，SHA `4e53723d2f4d06d488898b81c95c94b25d3a952b0e90a6ed6a512a4393a579ff`。编译、代码和架构检查通过，静态覆盖限制保留原报告；源码学习漂移仍stale559未刷新。独立R按4组验证，结论及原始路径见`tools/multi-party-battle/acceptance/village-level-progress-review.md`，不以旧33项代替本次复验。

R于11:28归还Unity：4组实跑通过，Console0、候选无漂移，最新原档按上述哈希精确恢复；离线录屏审阅及正式结论由R记录。原始运行分别为`20261205-112149-village-level-live`和`20261205-112523-village-level-live`，首次切换检查点时的工具取消保留，不作为产品失败，也未重跑已通过的旧档/奖励组。

R正式签收4/4 passed、failed0、incomplete0，4段quick/ui-motion审阅无新增确认缺陷。`acceptance/village-level/SUMMARY.json` SHA `923a21a877ca2e7d0c4635493a4afe24e121871726f3dae257a0377fc73a29fa`，独立账本及视频索引在同目录。此结论仅覆盖本修复，不包含MW-058整体或升3能力。

12:24后续用户实测发现60325领奖动画缺70008显示依赖，原4/4中的V04奖励UI结论撤回：领奖到Stop约1.19秒且当次未采Console，不足以证明表现成功。R已将当前摘要纠正为3passed/1failed，保留原签收文件与经济、防重子结果；上段SHA仅指原历史签收，不代表最新结论。继续修复和独立复验见`TASK-REWARD-DISPLAY-FIX.md`及`acceptance/task-reward-error/REVIEW.md`；用户实际已领奖的最新档另备份为73da5658…，禁止以原未领奖档96aef…覆盖。

11:30 M从恢复后的最新原档正常启动并通过真实开始按钮进入Home，HUD已显示3-2 `(2/2)`，60325为Completed且未领奖，村庄2级、金币20910。全部物品、收据、装备、招募、英雄金币和阵容与本次原档相同；没有再晋升或替用户领奖。此时任务进度由正常产品观察更新，属于保留的用户修复结果，不再用原Active0快照覆盖。证据在`client/Library/GameCLI/ChapterOneCloseout/20261205-112944-village-level-user-resume/`的`user-home-after-natural-task-sync.json`、`user-business-preserved.json`及当前画面；Console0，Play保持在Home供用户继续。
