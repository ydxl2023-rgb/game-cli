# MW-074 独立规范审查依据

2026-12-14，准备阶段，工作区 HEAD 3c3ecb43。本文只记录独立核对的参考机制和检查边界，尚未对正式候选作出结论。

## 源码漂移与目标重载

在 GameCLI 根目录用 PowerShell 7.6.9 执行 `python skills/oathx/references/development/index_sources.py`，返回 stale，559 份中 196 份 SHA256 不同。逐个计算 LF 归一后的 SHA256 可解释其中 140 份，余下 56 份无法单以统一换行解释。对比原清单，路径、行数、编码和声明位置一致。559 项均存在于索引首次提交 87a16eb7，`git diff --name-status 87a16eb7 -- examples/unitys/development` 无输出。未刷新共享基线。检查范围限于以下具体方法，清单本身不能证明已审核所有源文件。

- development 与 miniwow 的 GamePlugin.ReadConfigFiles 均通过资源名、IConfigData.GetName/GetData 匹配 Excel 静态字段。目标在加载系统前拒绝缺少或不兼容的数据。正式 Excel、导出的类和 bytes、语言表及实际装载须一致。
- development 的 Systems/Function 实际类名为 FunctionManagerSystem 与 FunctionManagerEntity。CheckTime 使用非缩放秒及实体规则，OnDetive 取消订阅和协程。RedDotSystem 合并信号到帧末，HomeSystem.Refresh 按打开页投影，UIHome.Bind 绑定、Invalidate 刷新。当前产品应使用既有入口及强类型事件，遵守具名 Subscribe 回调约定。
- 对比两项目 LocalPackages，XEventDispatcher.DispatchEvent、XEntity、XCoroutine.Run/StopCoroutine 和 UIWidget.Ref/Unref 无实质差异。目标 XPluginUtility.FireEvent 去除了编辑器日志。XEventModule.Subscribe 接受 void GenericCallback，按类型短名派发。XEntityManager.QueryEntity 缺实体时抛异常。UISystem.OpenWidget 缺 prefab 或 parent 时目标向完成回调传 null，loadingMap 管理请求取消，TryGetWidget 查询打开栈，CloseWidget(Type[]) 逐一发出关闭操作。取消句柄与页面生命周期应在实际持有者清理。
- 原有 HomeVillageEntity 通过 StorageKey.For、ActivityCandidate 或 Snapshot 和 Commit 维护村庄唯一存档，固定战斗首胜更新 passedStages。TaskCollectionEntity.IsClaimed 核 TaskStatus.Claimed，TaskSystem 持久化后 PostEvent(TaskClaimed)。TaxEntity.SubmitHeroTax 处理真正的材料交付和已缴税额，ReceiveTax 独立记录领取，UIHomeTaxReport 沿真实缴款按北京时间分日。

## 原作与产品差异依据

- Zombie/LevelProxy.AfterRequestData 登记 107009，tbreddot 的父节点 107001 由 UIMainTabsCom 第 127 行绑定 exploreBtn.RedDot。HandleNotification、RequestIdleInitData、ReceiveIdleReward、SetIdleBeginTime 处理开放、时间起点与成功刷新。zfoocs 初始化含 id、long idleTime、Dictionary<int,long> items，领取含 code、idleTime 和奖励，更新通知仅含 idleTime。TaxProxy 的初始化、领取、日报和英雄提交是另一来源。
- UITaxMainView.Init、Refresh、OnClickReceiveBtn、OnSecond、OnMinute、OnHide 对应两来源、合并奖励、累计时间、数量重读与清理。UIExtensions.FormatNum(long) 调用 UIUtils.FormatNum，满万截断一位小数，FormatTime(ms,3) 显示 HH:mm:ss。查看 TaxMainPage、TaxReportPage、Main/IdlePage 原始资源元数据。UIIdleView 存在独立说明、领取和 120 秒刷新，在恢复的 HotUpdate 代码中 Main/IdlePage 仅查到 ViewDefines 常量及工厂注册，未发现实际打开调用。
- 用 Python 逐行比较 tbidleproduction 与 idle-production-source-catalog.csv 的顺序、战斗 ID、Production、UpTxt，90 行均匹配 tbbattle.ID、tbitem.Id。tbfeatureunlock 的 1048 要求 ChapterTask 60212，tbchaptertask 第二章首项，tbtask 为 ReceiveBuildingGold(60018) 一次。tbglobal 10 与 57600，tblanguage Tax_Info 明示 16 小时。金币 70001 的 Display 为 false。原客户端不含服务端公式。时产、最短门槛、整数余数、迁移、升档、回拨与封顶按用户批准的本地规则核验。
