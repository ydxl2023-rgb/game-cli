# 未派发教程任务的结算展示退修

2026-12-06，R在候选02的自然6人档真实手动部署后运行101003：4/1/1是合法部署，真实负局1/3；没有通关或奖励。`BattleEntrySystem.OnFinished`已接受并结算该场，但随即`GetTask(60543)`查询尚未派发的未来任务，抛KeyNotFoundException，阻止总结果展示。原Play Console1、failure.png和actual-final-settlement原始证据在`client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-103947-party-natural-fixed-battle/`。此失败不改写为通关，也不由A调整随机或队伍输入。

已核对`TaskCollectionEntity.GetTask`是已派发字典的严格索引；`GetTasks`返回实际已派发实例的只读列表。`TaskSystem.OnProgress`只遍历该集合，不因未来任务配置存在而派发。原`DungeonProxy.FinishGroupBattles`的最终结算/结果页独立于教程任务；目标`UIFight.ShowResult`→`BattlePassageView.ShowOutcome`已明确支持task=null（无任务完成条，仍显示真实胜负和已发奖励）。本系统`RefreshEntry`也已使用同一实际集合查询可选教程任务。

`../settlement-issued-task.patch`仅将OnFinished的严格GetTask改为`GetTasks().FirstOrDefault`；不加Dispatch、不临时OpenChapter、不假完成60543，不修改Runtime身份确认、SettleFight提交、胜负上报或重复收据。已派发任务仍传原实例；未派发任务传null，沿已有展示契约完成结果页。

离线实际修复候选、正式修改前/候选SHA、原方法SHA和补丁SHA见`manifest.json`。当前Roslyn9候选0 issues，311源离线编译0错误/2个既有引用或历史warning，日志`build.log`。它们不替代R动态复验；修复尚待M集中合入下一冻结候选。复验至少覆盖未派发60543/60756时真实结果展示、已有教程任务原完成条、胜/负/重复结束通知及回城完整重启；不通过夹具派发未来任务来隐藏本缺陷。
