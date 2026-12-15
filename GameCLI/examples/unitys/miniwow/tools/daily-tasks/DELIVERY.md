# MW-037 每日任务

目标工程为 examples/unitys/miniwow/client。仅到第十章，TaskChapterConfig[10].NextChapterID 仍为 0。不能用章节配置里已存在的后续静态行证明可达。未签整单。见 [轮次](ROUNDS.md) 和 [全部目标及导航](CONSUMERS.csv)。

## 原始证据与产品映射

路径基于产品。原方法位于 research/code-study/managed/decompiled/HotUpdate/Zombie，协议位于同级 zfoocs，原表位于 research/config-study/tables。原件位于 extracted-resources。产品业务在 client/Assets/Scripts/Systems/DailyTask、Home/HomeVillageEntity.Daily.cs 及各交易提交点。原表和客户端没有提供服务端实现。

|核对项|原版机制|本地处理和证据边界|
|---|---|---|
|主界面|UIMainView 分别初始化 FunctionBtns 和 ActivityButtonListCom。UIMainActivitiesCom 的活动折叠列表不拥有此按钮。UIMainFunctionBtnsCom 按 tbmainfunctions 表序过滤开放、从池取按钮、绑定 113000，DailyTask 为功能 2，hub_button_20。|复用 Home.xlsx 已有 202 和 Task 路由。HomeEntity.RequestEntry 二次校验。原 WeChatGroup、Market、DailyTask 在开放筛选前依次出现。产品现有 Market 可用性保留。|
|资格|tbfeatureunlock 1019、ChapterTask 61316、ShowPopup 真、UnlockGuideID 0。PlayerProxy.Check 查询 FinishedChapterTasks，TaskProxy.UpdateTask 以已领取状态写入。|DailySetting.RequiredTaskID 和 HomeFeature 同源。首次领取和重进分别核收据。完成未领取不开放。复用现有卷轴、Function_1 和关闭顺序。|
|前往|tbtask 61431 在第 14 章第 1 位。1055006 为不保存的弱 GuideFinger，Main/MainPage/FunctionBtns/0。集市开放后索引变化。|现有集市按钮和每日按钮按 MarketRequiredTaskID 切换引导目标。第十三章第 8 位 61316 要求集结固定 101009。经用户批准，保留既有集市可用性。61316 已领且 61431 未领期间每日任务排第一、集市第二，随后恢复集市第一。尚缺开放后的实点证据。|
|查看|tbtask 的 OneParamCondition Param1=1，FinishValue=1，奖励 81001×3。未找到原版对每日页直接发送 OpenSystem 请求的业务调用。|按 MW-076 明确约定，HomeEntryRequested → UISystem.OpenWidget → OnLoaded → Invalidate → 当前同一页面、绑定非空、背景捕获完成、渲染帧及开放复查 → TaskProgressReported。拒绝、提前关闭、奖励、登录和其他页不代报。TaskEntity.Apply 按类型和参数匹配。|
|页和协议|UIFundTaskMainView.OnShow 请求日常及已开放的 ActivePass。仅战令可领时选战令，日常可领优先，未开战令时日常单页。任务页和战令红点分别为 113001、113002。DailyTaskInitResponse 包含 int code、long nextTime、ProgressMeta progress、List<TaskMeta> tasks。TaskMeta 的 id/value/status/type 为 int，另有 records。|只实现离线无战令日常页。未接战令开放、付费或页签切换。未发现第二条启用中的日常任务页。|
|刷新|TaskProxy.RequestDailyTaskInit 成功发 InitDailyTask，UpdateTask 对 type 10 推 RefreshDailyTask。UIFundTaskMainView.HandleNotification 转发 ItemChange、RefreshDailyTaskProgress，PlayerDailyUpdate 重取。UIDailyTaskType2View.SetTimer 以 nextTime 毫秒减 Utility.CurrentTime，每秒刷新，到零重取，OnHide 停表并移除宝箱效果。|本地 Home 会话计时，跨期和领取复读时间。日常入口可领提示取当前任务和箱子并集。页面关停取消观察，退出会话停止计时。|
|分池|tbdailytask CreateDay 1 为 80001～80007 和阶段 1、2，CreateDay 2 为 80001～80011 和阶段 1～3。tbtaskunlock 没有这些目标的独立行。|取满足的最高档。11 项各一次，均奖励 20005×10 和 70008×20。共用 Task 定义，TaskEntity 单独实例化，未加入主线集合。|
|任务奖|RefreshTasks 对可领、进行中、已领作稳定排序。所有 GetBtn 都提交 receiveIds。TaskReceiveRequest.ids 为 List<int>，默认 Popup，另有 Scene 展示模式。GotoTaskGuide 只在 JumpType 非零时调用 StartGuide。|对应按钮仅收当前完成集合，反馈使用 UIChapterReward。按原 JumpType 交给 ContextGuideRequested，0 不启动。未接目的地不能计完成。|
|阶段奖|ProgressMeta.needId、ids、received 决定进度和已领，ProgressItemID=20005。30/60/90 分分别给 83008×5 与 70047×5、83008×10 与 70047×5、83008×15 与 81001×2。DailyTaskProgressReceiveRequest 无字段，成功展示 dropItems 后刷新 progress。|用户确认点击任一可领箱即领本期全部达标未领阶段，不扣活跃积分。不可领与已领只预览。任务奖与阶段奖各自独立。|

## 存档与差异

北京时间零点切期、未领取过期、已入账普通物品保留、不跨期补发，均为用户确认规则。20005 为周期积分，换期清零。新档在创建村庄时保存 createdDay。无可靠创建时间的旧档在首次合法开放时定为第一天，不倒推登录、胜场或历史交易，次日起用第二池。登录只在已开放 HomeReady 观察。进度和两种领取集合分别保存于同一村庄快照 daily 的 day、poolId、progress、tasks、stages。重新开页不重发。跨天旧页请求拒绝。无跨键写入，村庄 ActivityCandidate 和 Add 在候选内完成，Commit 同时保存物品、进度和收据。系统崩溃、磁盘错误或提交后展示中断未实测。

随机集结取 RecordRandomAssembly 首次验阵扣费，重排及累计胜场回放不计。普通招募按两条 regularCount 成功提交观察。旅店和医院在非零收入的首次收据落账时按实际建筑匹配 -1 通配，拒绝和重复在观察前返回。没有把不同玩法的累计计数作为日常增量。现有来源理论最高每日 40 分，首次开放会话不补登录。缺失消费者详见 CSV，60、90 档不可自然验收。

## 复现和检查

- configure.py 从原表校验现有 propTask 并投影 config/propDaily.xlsx、Home、propHomeBuilding、propFunctionSystem、propTask、propCommonText。导表使用 tools/home-ui/export_config.py 和 tools/town/export-scene-config.ps1。当前机器缺 .NET 8，进程内 DOTNET_ROLL_FORWARD=Major。新增集市门槛后又用相同 e2cs 单独导出 DailySetting。禁止直接替换生成类型和字节。TaskConfig 中 70003 的名称语言键随导表去重改变，原键 300290736 和新键 1825565475 均已核为“日常任务”。
- layout.py 读取实际 Fund、Common、CommonIcon 包，输出 layout.json、两份 UnityCLI 输入和原件清单，R1 为 20 项，R2 为 21 项，导入文件哈希已核。UnityCLI ugui 先 dry-run 后执行，MiniwowDailyTaskSetup 通过原生 PrefabUtility 接入列表、遮罩、Home 指向和 WidgetMetadataPrefabGenerator。重新制作应从两份干净 UGUI 输入开始，保留已有 Home 变更，不能在已绑定的 Home 上重复追加。
- development 的 SevenDayLoginSystem.OnActive/OnDetive 与 OnSevenDayLoginEvent 提供事件和页面模式，不接样例服务器。当前包 UISystem.LoadAsyncWidget 的 loadingMap 已拒绝迟到请求，TryGetWidget 查询实时栈，CloseWidget(Type[], immediate) 负责清理。XEntityManager.QueryEntity、UIWidget.Ref/Unref、SyncScrollRect 和现有任务奖励条目复用。源码漂移 196 项见 drift.json，实际包优先。未刷新共享基线，未完成全量漂移审阅。
- 候选预检用 mw037_preflight.py，受保护的共享页验证用 locked.py。只读观察编译在 Library，使用已有录制及完整恢复工具。历史输入只检查接口。不得重新执行已有轮次。

## MW-078 恢复条件

MW-037 未通过前不得把机制缺口移交配表。需要本系统先完成缺失消费者和 UI 动态核对，再在获准开放的内容链自然领取 61316，核第 14 章 61431 已派、引导实际命中当前任务入口、就绪提交且仅一次、领取后集市插入、跨期和重启持久化。后续内容仅配置已验的 Task、TaskGuide、HomeFeature 和 DailySetting 契约。本次没有修改第十章后继。


## 证据边界与未交付项

- [独立结论](INDEPENDENT.md)、[原片盲审](MEDIA.md)、[原始文件索引](EVIDENCE.csv)。原始取证在 client/Library/GameCLI/MW037，本机存档双镜像不入库。历史档只作接口对照，不能签收主线自然推进。受影响接口测试不是 MW-054 或 MW-076 新一轮。
- 两层可领效果 ef_baoxiang_kelingqu_1、ef_baoxiang_kelingqu_2 在 DefaultPackage_106.202611191278.bytes 中分别指向 7682a4d9223bcf952900ab51f7d27e4e、9685defc63840733471d671d78219f34。本地包缓存、已提取文件和 PostgreSQL resource_search 未找到这两个原件。未导入外部副本，未用其他动效代替。取得原件后由 MW-037 恢复双层轨道及隐藏、重建时释放，核材质、Shader 和真机可见性。
- 预制页面取 FundTaskMainPage、DailyTaskType2Page、DailyTaskProgressBar、DailyRewardBox 和 DailyTaskCom。任务区为 573×641，单行原宽 681 适配到 573，行高 188、间隔 3。任务条和奖品用 SyncScrollRect，复用现有 VM 与原生模板，容器删除时解除引用再销毁。不能据此认定存在与 FairyGUI 相同的实例缓存池。R2 调整已领进度隐藏、勾选、状态颜色、条目绑定检查及弹框方向，尚无逐像素、动态和重开清理签收。战令实际开启条件及切换仍未验证。
- 数据层尚缺两种真实成功来源在本期开启后的进度、参数不符、重复、失败、中断、防重、离线及完整重启证据。没有合法前置，不能在测试中临时派发、回填登录、添加假收据或修改系统时间。contracts.json 仅复核原表与时间边界算术，不能代替真实跨期。自然联验前由本单负责机制修复，其他玩法工单提供各自真实业务提交点。

## 封账

R3 的 OnGoto 在关闭前核实当前具备导航消费者的随机集结、英雄招募、建筑收款三类。其余目的地尚无业务接入，不能视为可前往。OnClose 和卸载沿用 UISystem 的数组重载按层关闭。独立复验到 3/3，状态 blocked，当前证据不外推为开放后页面签字。共用接口、模板和关闭路径的检查范围见 ROUNDS.md。
