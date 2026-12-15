# MW-036 首充礼包查看

本单产品为 examples/unitys/miniwow/client，图形、配置、存档及验收均限此工程。工作区保留第一批全部改动。范围为离线未购买状态的首充礼包查看，不包含连续充值、支付下单、凭据、付费解锁或发奖。原始实现见 research/code-study/managed/decompiled/HotUpdate，原表见 research/config-study/tables。 [独立原始依据与七日奖励逐项表](review/PREPARATION.md) 、[入口](entry/README.md)、[原件与动效](visual/README.md)、[资源 GUID 与哈希](visual/resources.csv)、[轮次与证据](ROUNDS.md)。

## 开放和消费者

|原件、字段与实际调用|接入位置|范围与验收条件|
|---|---|---|
|tbfeatureunlock 1043，ChapterTask 61194，ShowPopup=true|propHomeBuilding.xlsx 的 HomeFeature，HomeSystem.OnTaskClaimed、OnChapterRewardDismissed、UIFeatureUnlock|用户批准领取才开放。单纯完成无效。既有弹层处理奖励与功能通知，图标按身份注册，1043 与 1028 共用 Function_1。|
|ActivityProxy.RequestInitData 及 OnActivityStatusUpdate，tbactivity 2、tbactivitybase 1001、tbmainactivity 2|FirstRechargeSystem.OnHomeReady、OnTaskClaimed、RefreshEntry，Home.xlsx Entries 104|原服区分 show、open。按批准的本地条件恢复，HomeEntryRoute.FirstPurchase 的活动在商城之后。仅使用 5 个当前入口，不接入其余推包、榜单和超过 8 个时的抽屉。连续充值的 ContinueRecharge 不会触发首充观察。|
|UIMainView.OnShow、UIPopupQueueManager.PopupFirstCharge，ActivityStart 与 TriggerPopup|OnHomeReady、OnFeatureClosed、ShowPopup|当前无其他原服排队活动。首充开放当次等功能解锁确认，重进主城按原 DateTime.Now.Day 检查。按当前玩家村庄隔离。同日不再自动弹，手动可重开。无服务器启动跳转或未参与的原剧情模式。|
|UIFirstChargeView.OnShow、FirstRechargeInitResponse 和 PayItemMeta|FirstRechargeSetting，UIFirstRecharge.Invalidate、SelectDay、ShowPending|原 code、day、goodsId、price 为 int，unlock 为 bool，expirationTime 为 long。用户批准未购固定资格日 1，所有 7 天均能查看，1001 商品 600 分，不到期。原表“三日活动”不作计时规则。未解锁付费状态下不消费 nextPayItem、dailyStatus 中的已购领取标记或 ExtReward，不显示付费页签、倒计时、领取按钮和可领红点。仅展示未接入反馈。|
|SetCharge6、UICommonItem.Show，tbfirstrecharge.Reward|propTask.xlsx 的 FirstRecharge 1～7 与 TaskRewardDisplay，tbitem 和 tblanguage|22 个顺序奖励位、12 个不同物品。每行源 Id 和 Num 映射 int 和 long。四个槽复用，扫光取 tbglobal 列表。角色、技能、道具、圣印、宠物蛋预览见资源说明。|
|TaskProxy.GotoTaskGuide、1055005、GuideManager.GuideFinger|原表 TaskGuide，TaskGuideTarget 挂在 104 的真实按钮|Weak 组 1055，NeedSave=false。位置键末尾 0 在商城可见时会指向商城，保留原键并绑定实际业务对象。注册与真实引导动作分开验。|
|UIMainActivitiesCom.OpenActivity、TaskProxy.RequestOpenSystem、Zombie.Table.Common.OpenSystem.FirstRecharge|FirstRechargeSystem.OnEntry、Open、Observe，TaskSystem.OnProgress、TaskEntity.Apply 和 Matches|原手动请求先于 ShowView。按用户要求后移到初始化、背景、角色、当前奖励图标、价格和 0.5 秒入场均就绪的实际帧末。只从手动或引导按钮发绝对值 1，参数 4，taskId 不指定。自动只记弹窗。正式任务按已派、激活和 OneParamCondition 匹配，重复报告不累加，不追补未派时的查看。|

## 配表和旧档

- 运行 tools/first-recharge/configure.py 准备源表，tools/home-ui/export_config.py 同步 Home，再用 pwsh.exe -File tools/town/export-scene-config.ps1 走产品 e2cs、配置验证和生成输出。当前机器使用进程级 DOTNET_ROLL_FORWARD=Major。propFunctionSystem.xlsx 数字 10015，Master 登录装载。propCommonText.xlsx 经 propLanguage.xlsx 解析。图标逐项索引 icons.txt。UI 原生制作按 visual 和 entry 说明，主城用 Library/FirstRechargeEntry.request，依次 dry-run 和 apply，查同名 json。不可用历史六行功能配置重建覆盖当前七行。
- 复核 development 七日登录 OnSevenDayLoginEvent、OnDetive，Home 的刷新、配置映射及产品 GamePlugin.ReadConfigFiles。目标 XEventModule 具名 Subscribe / UnsubscribeAll，XPluginUtility.FireEvent 同步，PostEvent 排队。UISystem.OpenWidget<T>(Action<T>, Transform) 的 Active 和回调只代表打开。LoadAsyncWidget 与 CloseWidget(Type) 使用 loadingMap 所有权；按 Type[] 和 immediate 关闭，停止本次观察，解除 HomeFacilityPresentationChanged 输入占用。未复制参考示例的 RPC、销毁标志或样例奖励。源码漂移保留 stale，参考工程事件、实体和编辑器工具的旧结论以实际目标重载为准，没有刷新基线。
- HomeVillageSave 增加 firstRechargePopupDay，原村庄键、Snapshot、Commit。旧档默认 0。自动弹窗完成实际呈现才写入，未完成呈现允许下次重进再展示。日号沿用原版，同日号跨月直接登录仍会抑制。无新购买状态、经济授予或查看累计键。任务完成和领取分别走 TaskCollectionSave 和原经济收据，支付及奖励发放不在本单中。

## MW-078 联验契约

第 11 章第 5 位 61201 原始条件号 97，导出枚举 OpenSystem，OneParamCondition.Param1=4，目标 1，GuideID=1055005，手领 70001×10。既有表与观察接口可直接消费，勿为任务新增分支。61431 的参数 1 归 MW-037。当前第 10 章 NextChapterID=0，MW-054 自然连续链未通过。首充专项使用真实历史完整档，未解锁第 11～14 章。历史档未派 61201，独立观察器仅把页面实发的原事件交给脱离存档的单个 TaskEntity，比较参数和重复结果，不安装章节、不发送合成进度。

待 MW-054 合法自然前置满足并由 MW-078 接通章界，在同一真实档派发 61201 后，通过任务前往核对手指和顶层按钮，取消或错页不计，手动呈现一次、重复进入仍为 1，完整停启保留待领，手领一次再重启核唯一收据。未验条件与消费者签收仍归 MW-036，MW-078 提供可达环境，机制缺陷不得移交给配表。

## 集成和签收边界

业务代码在 client/Assets/Scripts/Systems/FirstRecharge 下，接入点为 MasterSystem、HomeSystem、HomeVillageEntity 及其 FirstRecharge 分部。制作脚本位于 client/Assets/Editor 的 MiniwowFirstRechargeSetup、MiniwowFirstRechargeEntrySetup 和 MiniwowFeatureUnlockSetup。源表均在 config 下。导出清单 tools/task-config/validation.json 中 TaskChapter、Task、TaskGuide 哈希未改变。新增 FirstRecharge 与 FirstRechargeSetting，不依赖手改生成物。

- **可达的专项链**　真实历史整档 0390 从未领奖到领取，解锁、自动展示与关闭、手动开页、七天查看、代表说明、退出、完整停止重启及再次进入。0402 已领奖旧档无弹窗日字段，首次进入自动展示，提前关闭手动页时没有观察，再打开仅在呈现后提交。复验价格反馈层独占输入。详见 [轮次台账](ROUNDS.md) 和 [原件索引](EVIDENCE.csv)。
- **业务阻断**　MW-036 保持 blocked。61201 与 1055005 真实玩家联验依赖前述自然派发。第一批和 MW-076 轮次未动。未以独立对象、旧档或 UI 事件签收主线。
- **证据边界**　无原版运行片，按包内动效和原方法比对。首技能滚动后第 4 级可读但贴近下边线。没有实跑自然跨日、任意资源故障、强制迟到回调、所有物品逐项点按或同帧连点。中途关闭以真实入场中断取证，迟到加载以框架所有权与关闭代码核查。后续若有合法输入或自然故障，在本账剩余额度内仅补缺项。没有下单、支付凭据或付费发奖。
