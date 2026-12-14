# MW-074 挂机产出与离线领取契约

## 原始依据与落点

|原方法、字段与提交节点|正式配置|实体与交互|核验入口|
|---|---|---|---|
|LevelProxy.HandleNotification、RequestIdleInitData、SetIdleBeginTime。IdleProductionInitRequest 无参数，响应 id、idleTime、items，IdleProductionUpdateNotice.idleTime|tbfeatureunlock 1048、tbtask 60212、tbchaptertask 第 2 章、tbglobal → propVillage.IdleSetting|TaxSystem 在 HomeReady 与实际 TaskClaimed 后经 TaskCollectionEntity.IsClaimed 判断。旧档没有 idle 时默认空窗口。达成任务且有档位才从当前 UTC 毫秒起算。页面在税功能 60101 已领时可进，挂机另判。|independent/functional/r1-matrix.json，实际 first、opened|
|tbidleproduction.ID、Production、UpTxt 对应 tbbattle.ID、Sequence、MainLevels、tbitem.Id|propVillage.IdleProduction 的 ID、SourceOrder、ItemID、Hourly、UpTxt。文字由 e2cs 转为语言键，展示时 propLanguageById 还原。|HomeVillageEntity.SettleFight 在固定首胜写 passedStages 时结清旧档并升级。随机战斗分流，重复 attempt 拒绝，失败和播放不改档。选最高 SourceOrder，跨档保留余数、累计时长和待领。|independent/functional/r1-catalog.json，promotion-start、promotion-end|
|LevelProxy.AfterRequestData 的 107009 及 tbreddot 父 107001，UIMainTabsCom 的 ExploreBtn|原 MaxTime，原 Common 图标见 widgets.json|HomeVillageRuntime.Tick 经 IdleTimeChanged 通知，UIHome 的探索页签显示满仓。恢复与经济提交也同步。|dot-before、dot-after、sizes 原片|
|UITaxMainView.Init、Refresh、OnSecond、OnMinute、OnHide，TaxMainPage、TaxReportPage|propCommonText 的 TEXT_IDLE_UP、MAX、INFO、TITLE 与原 tblanguage，INFO_LAYOUT 只在分句处换行，数量复用 ExploreNumberText。widgets.json 保留原图片来源与 SHA。|UIHomeTax 通过 VM 绑定累计时长、金币、下一档或上限、领取状态。按秒刷新时间，跨分钟、门槛、交易和重新展示更新数量。说明覆盖层和原日报各自返回。无独立页面定时器。非缓存页销毁时框架释放绑定，关闭取消异步加载，停用解除订阅。|independent/media/SOURCE.md，income、combined、sizes 原片|
|TaxProxy.RequestInitData、RequestReceiveTax、RequestDailyReport、RequestSubmitItem，IdleProductionReceiveRequest 无参数，响应 code、idleTime、items，LevelProxy.ReceiveIdleReward 成功重开窗口。UITaxMainView.OnClickReceiveBtn 合并反馈，UIUtils.ShowRewards 打开 Common/RewardPage|原税率和货币来自 HomeSettlement、VillageSetting，金币 70001 复用 TaskRewardDisplay。|按钮请求带页面身份和已展示税额。TaxSystem 校验当前页，HomeVillageEntity.ReceiveIncome 取一次截止，ActivityCandidate 深拷贝经济状态，TaxEntity.ReceiveTax 与 IdleProduction.Receive 同批，Commit 之后才通知 HomeVillageChanged 和共用原奖励弹窗。UIHomeTaxReward 复用原奖励布局与基类，独立预制、类型、意图和关闭数组，不发章节领奖事件。|before、after、restarted、combined-before、combined-after 及隔离矩阵|
|UIIdleView.OnShow、OnHide、每秒计时、120 秒请求；Main/IdlePage|HotUpdate 检索仅有 ViewDefines 声明与工厂、页面类|未见调用，独立入口不启用。真实入口为 BuildingInteractiveModule 的 Tax 建筑。|independent/media/SOURCE.md|

## 用户批准的本地计算

原协议只提供服务端结果。下列是本地规则。每小时产量乘有效毫秒加旧余数，整除 3600000 得整份，取模持久化。throughMs 只增，elapsedMs 只计有效时段，57600 秒后丢弃超额时间。成功领取时通过截止时间重开窗口，保留 remainder。至少 10 秒且 pending 大于零才领挂机。回拨期间不会重复计算，关页、失焦和跨日不更换窗口。旧档首次满足资格加载才建立起点。在线投影不逐帧加钱，正常失焦、封顶、退出及村庄事务持久化。

税与挂机收据分别保留在 tax.collectionReceipts 和 idle.receipts。任一来源处理过该请求即拒绝重放。税可单领，未达门槛的挂机不清零。只有挂机时不增加税领取次数。双空、无效金额与溢出候选不提交。超过显示税额的后来存入部分保留，截止后新时间属于新窗口。旧 ReceiveTax 双参数接口继续只处理税。英雄材料仍由实际交付入库，日报仅看 submitted 条目。挂机只更新村庄 items 内的金币，Home HUD 读取同一账本。原 tbitem 的金币 Display=false，不增加背包格。医院、旅店、英雄钱包及税率均不从挂机收益派生。

## 供 MW-078 使用

当前 90 条原固定战斗引用逐行有效。对应正式 BattleEntry 现有 101001、101005、101010。其他条目在真实固定战斗按既有契约交付并写入 passedStages 后自动参与，不据章号、选区或最大整数推算。相同单金币机制按原固定战斗数字键、唯一顺序、原货币、正整数时产和本档下一提示维护，末档提示为空。没有多物品、额外经验或其他离线玩法。没有打开 11～14 章。

重建时在产品目录运行 prepare.py，沿用 tools/hero-system/completion/apply_source_plan.py 对 client/Library/GameCLI/IdleProduction/source.json 先预演再 --apply，DOTNET_ROLL_FORWARD=Major 下运行 tools/town/export-scene-config.ps1。图片、固定标签和原坐标维护在 config/IdleProductionUI.xlsx 的 Images、TaxMainPage 两张数字 ID 制作表。widgets.py --import-source 从解码结果和原图创建表，后续 widgets.py 正常运行只读表生成 widgets.json。停止模式执行 author.ps1 再加 -Apply，后者顺序执行官方 widget-metadata 预演、生成和引用验证。author.ps1 -Inspect 复用 MiniwowExploreLevelSetup.InspectMetadata，用实际 Inspector 绘制并比较引用，输出 client/Library/GameCLI/IdleProduction/inspector.json。开发源码漂移与实际重载见 independent/standards/SOURCES.md。保留共享索引。

## 证据边界

原始动态比较依据是恢复的方法、协议、配置、FairyGUI 包及图片，未提供原作实跑视频。原片是当前产品 Unity Game View。历史输入仅说明本工单的起点，长时边界是隔离时间输入，均不属于新档主线自然通关。
