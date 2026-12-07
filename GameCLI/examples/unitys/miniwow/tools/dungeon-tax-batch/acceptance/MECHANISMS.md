# R 本轮机制复核

2026-12-06，离线只读。读取适用AGENTS、共享development-rules、development README/SYSTEMS/FRAMEWORK/CONFIGURATION、Oathx索引、battle/Home/Shop/Reward验收及相关development、miniwow产品skill/group-battle/runtime-conventions。执行development源码漂移检查：559文件、196变化、stale；没有只刷新hash或宣称全源审阅。

| 实际方法与输入/状态/提交 | 目标已有机制 | 验收沿用及本批必要差异 |
|---|---|---|
| 原LevelProxy.RequestAdventureInit按事件id重建randomEvents；CreateNotice去重id；RemoveNotice按id删除；RequestAdventureRandomEventReceive(areaId,eventId)手领奖 | Explore现有旅程与HomeVillage持久聚合 | eventId/defId不得混用；同def不同event独立。本地发现由已领60432后真实探索完成触发，无自动到期，属于用户新批准差异，非原服务端算法 |
| 原UIBossEntranceView按eventID、battleConfig.ID及rate调用GroupMatchRequest；MonsterShow仅预览 | BattleEntryEntity/System与部署页、FightRuntime.Prepare | 预览90001不入第六波。成功集结一次号角并冻结场次；取消/失败不退为批准差异；不足/提交前故障与提交后中断分开 |
| 原DungeonProxy.EnterGroupBattle读取fixBoss、逐路battleIdx、原beforeAttackers；FinishGroupBattle移除idx直到全结束；FinishGroupBattles更新heroGold、heroReward.tax/items，只有fixBoss&&win写passedFixBoss | FightRuleSnapshot/Resolver/Report/Runtime、BattleEntrySystem.OnFinished→HomeVillage.SettleFight | 复用实际Runtime完成身份、场次收据和单次持久提交。新随机Gold/tax计算按批准五项；不得把固定首通过滤套201001，不因总败抹去有效终局胜利路收入 |
| 原BuildingHeroStateGotoTax.Check以taxGold/税包判断；OnEnter择TaxPoint真实MoveTo，到达TaxProcess后0.5秒RequestSubmitItem(heroId)；OnBreak StopMove/Stop timer，OnExit Stop timer | HomeScene序列化原TaxPoint引用、HomeVillageRuntime真实移动、ActorEntity状态投影、HomeVillage唯一经济聚合 | 场景查找改原生序列化引用，不能复制GameObject.Find。断路/Return不丢持久pending，实际到点才提交balance；不能照抄网络表现无条件清税或重复加net |
| 原TaxProxy.RequestInitData/ReceiveTax/DailyReport/SubmitItem；TaxUpdateNotice更新可领余额；UITaxMainView.Init同时请求税和Idle，Refresh当前GuildLevel.Tax，OnHide清ack/stop signal，Receive合并奖励 | 既有Home入口、Widget/VM/UISystem、HomeVillage事务及奖励流 | 本轮仅真实税源，挂机不造收入；税余额与玩家钱/英雄钱分账，实际领取才TaxTime。UI/Report展示本批真实结果，不把原并行Idle请求当必需业务 |
| 目标UISystem.LoadAsyncWidget<T>和Type重载均loadingMap[widgetName]=request，回调ReferenceEquals核所有权；空prefab/parent回调null；CloseWidget(Type)/Clearup先移除loadingMap | 已有UI加载取消所有权 | 单资源null/延迟故障用外部适配器验证。无必要新增业务generation或第二loader。CloseWidget(Type[])重载逐项关闭；系统先局部类型数组再关闭 |
| 目标UISystem.OpenWidget<T>(Action<T>,Transform)可同步缓存或异步加载，返回true表示接受；原UILoader泛型和Type两个LoadAsync返回Coroutine，UIDefaultLoader均等Resources请求后回调 | 产品GameUILoader、UIResourceManager、系统IsActive和OnDetive关闭 | 打开前检查激活，在显式回调内处理widget正向有效逻辑；不以bool作ready。新税页的迟到加载仍沿loadingMap清理，不抄额外取消代次 |
| 现有EarlyReview.restore_latest先EndRecording/正常Return→Login，再恢复引擎session缓存Save，继承finish完成typed恢复和Stop，最后namespace逐值比较 | protect_current_user.py及chapter-one-closeout保护/Session | 本轮fresh目录唯一恢复源，Play时typed/runtime/native双备份。不能复用上批1321/0857，不以旧7值/旧SHA替代完整新namespace |

参考方法位置：`research/code-study/managed/decompiled/HotUpdate/Zombie/{LevelProxy,DungeonProxy,UIBossEntranceView,BuildingHeroStateGotoTax,TaxProxy,UITaxMainView}.cs`。目标框架：`client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs`的LoadAsyncWidget/OpenWidget/CloseWidget/Clearup，`client/LocalPackages/com.oathx.widget/Runtime/ResourceManager/UILoader.cs`两重载。实际实现冻结后还须按新diff复核变更方法、UIResourceManager及Runtime清理，当前不是本批源码验收结论。

产品group-battle.md准备时仍写C未决，已告M纠正为新批准计划；R不为消差异直接改产品规范。上批C-PREPARATION及资源inventory仍作实际原方法/资源证据，历史未批准措辞不覆盖新计划。

## 新档供应二次复核

R初查tbshop405见商品UnlockCondition为空，仅把它列作需继续查入口/开放的候选，未执行或建议绕门禁购买。B随后指出页面层门禁；R再独立读取 `UIShopMainView.OnShow/OnClickTabList`：先按 `playerProxy.IsFeatureUnlock(data.Feature)`过滤TbShopShow，再按已开放列表选请求的ShopType和创建组件。`tbshopshow[Id1]`的Material→Feature1013→`Shop/MarketShopPage`，`tbfeatureunlock[1013]`要求ChapterTask61431。因此405不能作前六章供给，即使单商品无额外条件。原GoldShop411需GuildLevel5；TimeLimitShop12004页面Feature1061要求61206。均不能移进现有60019店。

另核 `UIHeroCallMainView.OnClickFirstCallBtn/OnClickAgainCallBtn` 和 `HeroProxy.RequestCallHeroInitData/CallHero`：普通哨子不足只提示集市，钻石再次招募价来自响应 `originalDiamond/discountDiamond`；当前静态物品Price100与全局80%不足以恢复基础价格。验收不会按此造补给或单抽；真正新档耗尽合法哨且未获127时记录具体阻塞，不重置或挑seed。

原普通怪30085..30089 Gold5，精英30090/91 Gold15，五波范围3..5/3..5/3..5(混合一精英)/2..4/2..4。单路全杀gross下界115、上界205。22%税逐人取整时，2人路单人net45..81，3人路30..54；武器113，138初钱包0，所以2人路至少2场、3人路至少3场，实际低roll可能还需更多。原3号角及101003首通1号角必须真实保留分配；1人路虽net90..160但不能推定其实际能赢。这些是原输入加批准公式的静态核算，不是实跑通过或自然成功保证。

本轮新外部工具 `run_natural.py` / `DungeonTaxReviewObserver.cs` / `audit_random.py` 均在本验收目录，不属于产品实现。Python已做AST语法检查；新observer已在新Assembly-CSharp后离线预编译，具体结果见下节。尚无产品通过结论。运行器参数接受本次动态保护、来源与SHA，不含历史Protection/NaturalSha常量；真新档按候选SHA一次标记，失败后保留原始状态和证据，不用新档重抽挑成功。

## 绝对历史进度投影

R读取当前 `BattleEntrySystem.ReportProgress`：随机计数取 `CaptureRandomEvents().Sum(item => item.victories)`；`TaskEntity.Apply/GetObservedProgress`接受绝对观察并单调封顶，没有激活基线。原TaskProxy资料仅消费server TaskMeta，无法证明原服务端计数算法。经M按用户保留“同Play新任务历史进度投影”的指令落实：不加激活基线、不做任务ID特判，第五章60437如由既有真实首胜历史立即Completed，允许正常手领，不要求强制第二个新副本。新两组随机参数专项另做，避免自然档为凑测试次数浪费有限号角。本地此沿用差异明确标注，不冒称原服lifetime实现。

外部observer在新产品Assembly-CSharp更新后已用旧成功csc命令预编译成功：`client/Library/GameCLI/DungeonTaxBatch/acceptance/observer-preview-r01/compile.json`，exit0，无Unity操作；DLL SHA `9b716b01ce027774f7713fc35d70d91484d3e0c81ec9bd2554f4291cb9bf4b87`。这是previewOnly，不是最终候选或产品用例通过。独立oracle两组工具自检及net篡改拒绝见 `oracle-selfcheck.json`，明确synthetic tool selfcheck，未进入游戏。
