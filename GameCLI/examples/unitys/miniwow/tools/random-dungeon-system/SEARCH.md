# MW-072 随机发现与搜索

## 原方法、差异与提交点

|原方法或原表|Miniwow 消费者|本地差异与提交边界|
|---|---|---|
|LevelProxy.RequestAdventureRandomEventView、Refresh、Receive 和 OnAdventureRandomEventCreateNotice、RemoveNotice|ExploreEntity.Search、HomeVillageEntity.Search、BattleSystem.OnRandomEvent|原客户端以服务器的实例 id 建删、读取 nextRefreshTime，收奖后展示实际物品。产品本地使用 eventId 和 defId 分离的持久字典、当前区域与实际收据。打开不抽取，手领另走 ClaimRandomEvent。|
|tbadventurerandomeventlevel.AreaId、Level、Weight，tbadventurerandomevent.AreaId、Quality、TypeEffect.BattleId、Reward，tbbattlearea.RandomEventLocation|ExploreEntity.DrawEvent、DiscoverRandomEvent、ReplaceEvents|读取实际解锁区当前等级和已领 60432。原权重抽品质，同地区同品质等权抽定义，再抽未占原点。允许同定义多实例。普通探索和派遣在事件完成的村庄事务内补一个，未到位资产不改变概率。|
|tbglobal.AdventureRandomEventRefreshStage、ShowNum、RefreshNum、AliveTime、AdventureEventRefreshNeedItem|ExploreSystem.UpdateExplore、ExploreEntity.AdvanceEvents、SearchEvents|用原探索时钟和村庄提交。首个合资格时刻只建立日历，不倒发此前批次。北京时间 0、8、10、12、14、16、18、20、22 点，离线只处理最近边界。每个已解锁地区独立补满 3 个槽位，自动不扣券。手动按显示区域和唯一请求扣 83009 一张，只有成功才与结果、位置、费用、收据一起提交。|
|UIExploreMapView.CreateRandomBossCom、UIBattleSearchView.OnShow、RefreshBattles、RefreshTime、OnHide|UIBattleEntry、BattleSearchView、BattleRandomMapCellView|原地图按钮为独立事件实例入口。搜索页显示当前区域、实际余券和下次刷新，预览不接收点击。原预览坐标以地图上边中点为原点，横向偏移 (x−360)×0.6，纵向 y×0.6，再按 1.5 换成设计单位。复用地图会话时钟，关闭页停止绘制，无新增定时器。|
|TaskProxy.OnTaskUpdateNotice、OnTaskListUpdateNotice、UpdateTask，tbtask 条件 91、112、127|BattleSystem.ReportProgress、ReportSearchProgress、TaskEntity.Apply 和 Matches|原客户端处理服务器 TaskMeta，本地在 HomeReady、TaskChanged、HomeVillageChanged 重放绝对值。91 为随机胜利总数，112 按实例实际地区及定义品质分组，127 只统计 purchases 数量。税任务另走税收据。|

上述生成、支付、保护、离线补算和任务口径均为本地实现。原客户端资料没有提供服务器抽取算法。

## 身份和迁移

时间单位为 UTC DateTime ticks。search.lastRefreshTicks 和 nextRefreshTicks 分别为最近处理边界和下一个边界，automatic 只保留各区最近实际自动批次。purchases 按请求 ID 保存付费历史及结果快照，与后续可变战斗对象分离。付款请求重放、余额不足、已集结、错区、未解锁或全保护槽位均不扣券。

新实例在生成时冻结 expiresTicks，寿命 54000 秒。旧实例缺少该字段按 0 处理，保持无期限。可替换的仅限有期限的 Available。待领取、已付场、旧版无期限实例占槽且受保护。已领取保留历史胜利，不占槽。被替换或过期的已取消或失败场次，原付票收据及末场快照保存在 retired。选择与新付票提交再次检查期限；已付场重开沿原 attempt 和 assembly.Capture 恢复，已付场更新不重复扣票。手动取消与退出会话分别处理。

## 资源与预检

- [原 FGUI 层级、控制器、动效](search-source.json) 由项目既有 decode_ui.py 解读原 Level 和 Common，入口轨迹来自 first-battle/fidelity/exact/source-ui.json。MiniwowBattleSearchSetup.Install 使用原图和原生 Button、Animation、RectMask2D。地图按钮复用原 ExploreMapEntrance，预览复用 MiniwowBattleMapCellSetup.BuildClip 和 MiniwowBattleMapSetup.Ease 采样 RandomBattleCom.in。原 BlurBlackBG 复用 GrowthPopupBackdrop 截取降采样静帧并叠加暗色遮罩，未增加实时模糊渲染。
- 漂移检查返回 stale，未刷新基线。实际核对 development SettingsSystem 的 TryGetWidget、QueryEntity、Invalidate 及目标 UISystem.TryGetWidget<T> 的存活检查，沿用本项目 BattleSystem.OnVillageChanged 和 ExploreSystem.UpdateExplore，地图预制内管理弹窗。
- 配置逐条核对 20 区原坐标并行数组、193 行品质权重和非零候选、223 行事件地区、品质、战斗及 Reward 数组。已保存预制静态检查有 3 个不同地图按钮目标，16 条图标路径覆盖全部定义；图标覆盖不代表战斗资产可用。
- 隔离 .NET 10 预检在 client/Library/GameCLI/RandomDungeonSystem/event-precheck。使用实际两个 ExploreEntity 部分实现、区域时钟方法和生成表，村庄与探索外层容器为夹具。一次执行约 3.4 秒，596 个断言通过，覆盖 193 等级抽取、同区槽位、拒绝、保护、离线边界、付票历史归档和 JSON 往返。初次局部 CodeVerify 因缺 .NET 8 未启动，改用 Major 兼容模式，整理成员顺序和换行后 13 文件无 error。三处 OX020 为旧入口查询缺失或隐藏空槽的明确返回。
- 以上是开发预检。未在此记录中认定自然搜索券来源、实际 Unity 玩家链、画幅、点击、视频或独立验收通过。
