# MW-080 原件查证与导航矩阵

2026-12-30。以下路径相对 Miniwow。原件来自本地授权资料。下文只陈述客户端静态查证、已存在的本地映射和历史运行记录。本批实点、原服动态及产品批准分别取证。

## 版本配对

使用 UnityPy 1.25.3 只读展开 `client/Library/GameCLI/Continuous/cache106` 根目录的 `assets_data_hotupdate_1cb86c0d16c02405f4104f288c48d024.bundle` 和 `assets_data_config_cbf7e81f2800f0aefc8c0ff62e3b54e4.bundle`。以下 TextAsset 的 SHA256 与 [配置来源](../../research/config-study/provenance.json)、研究输入及提取文件一致。

|对象|SHA256|
|---|---|
|HotUpdate.dll|744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415|
|Configs|f486fe024d0426f6a310880e3d888d9fab1ffc5b1ac28ae36e4bf3714e044b69|
|ConfigHead|fd874a3cf472b12ae449549d89c8c59bb8375916e8329de14ae99d3c35ddd2ba|

源表取 `research/config-study/tables` 的解码 JSON，方法取 `research/code-study/managed/decompiled/HotUpdate` 下 ILSpy 9.1.0.7988 反编译结果，业务类默认在 Zombie 子目录。另查同一缓存的 106.202611271075 子目录，DLL 和总配置哈希均不同。按各自 ConfigHead 的偏移和长度切片后逐字节比对，tbtask、tbguidetask、tbfeatureunlock、tbmanorlv、tbdailytask、tbtaskorientedactivity 六表分别为 138570、77887、3986、16720、72、1212 字节，全部相同。调用链仅依据根目录配对的 DLL。未在本地研究目录或提取视频中找到原服同场任务录像，未访问线上服务。

## 入口和业务目标

每日 1019 以 61316 为门槛，tbdailytask 第 1、2 池按 CreateDay 1、2 选择，均含 80007。UIDailyTaskType2View.cs 第 272 行按当行 id 调 TaskProxy.GotoTaskGuide，JumpType 为零即返回。活动 1059 以 61206 为门槛，tbtaskorientedactivity 5 的 TaskField 第 2 组含 90032～90035。UITaskActivityView.OnClickGoBtn 将行 JumpType 交给 GuideManager.StartGuide。前往和发奖分别绑定。功能入口开放、活动日组开放、领地开放是三个条件。

|任务|原目标与条件|原引导|实际操作和验收落点|
|---|---|---|---|
|80007|141 ManorGatherResourceTimes，参数 -1、0，需 1 次|9004001|WorldBtn 进自己领地，资源详情选佣兵，确认派工，等本人采集实收|
|62809、63011、62907|与 80007 相同条件、参数和次数|1071001|WorldBtn 后终止引导，主线按各自激活期计数|
|90032、90033、90034、90035|140 ManorReachLevel，分别 2、3、4、5 级|9004001|自己领地等级控件进升级窗，升级后读取真实领地等级|
|80011|145 ManorCheerOthersWinTimes，助威他人获胜 1 次|0|保留无跳转，实际获胜另计|
|90050|81 HaveStatueNumber，参数 2、1，装配 5 个 2 阶绿色以上圣印|9010001～5|Tabs/1 → MansionFuncBtnList/0 → ComponentTabs/3 → StatueUpgradeCom/UpgradeBtn。升级点击本身不计装配数量|
|90065|68 HeroBreakthrougCount，英雄升星 5 次|9002001～3|Tabs/0 → HeroMainPage/pageList/1。UIHeroMainView.OnShow 已选 1，OnClickPage 只处理 0 部署和 2 宠物，点击已选页结束手指。升星另行操作|
|90081|153 AnyWorkerReachLevel，任意佣兵 5 级|9015001～6|WorldBtn → 等待 1.2 秒 → rightFuncList/2 → ManorWorkerBagPage/list/0 → ManorWorkerInfoPage/upgradeBtn。取实际最高等级|

完整原路径见 [guides.csv](../mainline-dependency-audit/guides.csv)。原 UIStatueMainCom.ChangeTab 仅显式处理 0 装配和 1 强化，构造了 upgradeCom，未见该方法为 3 调用 OnShow。原配置路径与本地可操作性须分开验证。

**90081 已有语义映射。** 原 tbmanorfunction 只有 Hunt 4 和 Worker 5 的 Position 为 true。UIManorMainView.SetFunctions 按表序加入 rightFunc，赋 numItems=2，Worker 的零基索引是 1。UIUtils.GetChildCom 对数字 GList 子项使用 ScrollToView、ItemIndexToChildIndex、GetChildAt，原 9015004 的 2 超出该表列表。OnClickFuncBtn 的 Worker 分支明确打开下一步所需的 ManorWorkerBagPage。现有 [MiniwowPageGuideTargetsSetup.ActivityTargets](../../client/Assets/Editor/MiniwowPageGuideTargetsSetup.cs#L96) 将原字符串作为键绑定 bagBtn，已保存于 UIManor.prefab。UIManorWorker 按 firstInRoster 给首项绑定 list/0，详情绑定 upgradeBtn。沿用这一既有映射，不能把本地绑定解释为原服确有第三项。

## 9004 组冲突

|步骤|原动作|调用结果|
|---|---|---|
|9004001 / 1071001|ShowMain|GuideManager.ShowMain → UIManager.BackToMainView → CompleteStep|
|9004002 / 1071002|GuideFinger Main/MainPage/WorldBtn|1071002 的 NextID 为 -1。9004002 的 NextID 为 9004003|
|9004003|TurfWar/TurfWarMainPage/sceneCom/0_rightBtn|TurfWarBox 初始化按 index 创建按钮，UITurfWarAddHeroBtn.OnClickBox 依据 familyMeta 选择个人箱或家族箱。领地页没有此 UI|
|9004004|TurfWar/TurfWarPersonBoxPage/hero_0|UITurfWarPersonBoxView 的个人箱英雄位置|
|9004005|TurfWar/TurfWarPersonHeroPage/heroList/0|UITurfWarPersonHeroView.OnClickHeroList 选择英雄|
|9004006|TurfWar/TurfWarPersonHeroPage/enterBtn|RequestPersonSelectHero → TurfWarSetHeroPersonRequest，写个人箱阵容|

两组均为 Weak、NeedSave=false、FNextID=0。UIGuideFingerView.SetFinger 按锚点或控件中心定位，目标大小的 actionMask 在 0.2 秒后释放触摸，弱引导隐藏四周遮挡。点目标触发 CompleteStep，点外部走 OnClickCloseFinger 中断。GuideManager.GuideFinger 经 UIUtils.GetComByPath 要求对应包页且为同类型最上层。初查失败后按 0.1 秒重查 10 次，仍为空就关闭手指并 FinishCurrentGuideGroup(isBreak: true)。两个任务入口都没有引导结束回调发奖。

[UIMainTabsCom 第 118 行](../../research/code-study/managed/decompiled/HotUpdate/Zombie/UIMainTabsCom.cs#L118) 只检查 Feature.Manor 1058，失败提示，成功调用 EnterManor(-1L)。tbfeatureunlock 要求 ChapterTask 62701。PlayerProxy 第 690 行读取 FinishedChapterTasks，TaskProxy 第 276～278 行在 status=2 时登记。ManorProxy.EnterManor 默认使用自己 uid，发 ManorInitRequest、GoToManor，回调进 Manor 单场景并通知 ManorEnter。SceneDefines 对应 ManorGameMode，后者第 40 行打开 Manor/ManorMainPage。

TurfWar 的枚举值为 1027，本表无该解锁行。TurfWarProxy.EnterTurf(long uid) 经 GoToTurf 发 TurfEnter，另一重载 EnterTurf(long familyId, long boxId, Action callback) 在家族箱响应后发 TurfEnter，外部调用见 UIChatContentPlayerShareBox 和 UIChatContentSystemShareBox。BuildingGameMode 第 599～609 行收到 TurfEnter 才开 TurfWarMainPage、建立控制器。WorldBtn 未调用该分支。按原入口执行时 9004003 缺失，后续三个控件不可达。保留 9004001 原链与缺目标退出语义，不能把据点战操作当采集或升级，也没有依据额外指向某一固定资源位。

## 领地内操作和返回

- 采集沿 UIManorResourceCom → ManorResDetailPage → UIManorResDetailView.OnClickCollect → ManorResWorkerPage。UIManorResWorkerView.OnClickSureBtn 空选提示至少一名佣兵，未改选择时关闭，实派经 ManorProxy.RequestCarryResource 己方分支发 ManorCollectRequest，攻方另发 ManorLootRequest。原服任务结算时点缺少服务端源码。本地 [DeliverManor](../../client/Assets/Scripts/Systems/Home/HomeVillageEntity.ManorPlunder.cs#L658) 在本人获胜且非抢夺时入账，再 RecordManorGather → ObserveDaily。召回或只打开页面不计。
- 升级沿 UIManorMainView.OnClickLvBtn 自己领地 → ManorUpLvPage → UIManorUpLvView.OnClickUpBtn。校验 NeedItem、NeedItem2、IsUnlockUpgrade 和换卡检查。tbmanorlv 当前 1～4 级分别消耗 83031 × 50、120、210、310 和 70001 × 1000、6000、11000、16000，BossLevelLimit 均 0。ManorProxy.RequestUpManorLv 成功更新 Level、ViewLevel，触发反馈与 ManorLvUp。HomeVillageEntity.GrowthTrial.TrialTargetValue 读取 state.manor.level。
- 关闭子页，UIManorMainView.OnClickBackBtn 在他人领地先回本人，自己领地调用 ManorProxy.QuitManor，成功回 Building_sdc 并发 ManorQuit。再从对应任务入口检查进度和领取。历史 [MW-048](../manor-resource-system/DELIVERY.md) 及 [最终章前置复核](../mainline-final-prerequisites/REVIEW.md) 已有派工、到账、手领记录，无法替代本批实点。

## 参考机制

本次运行 index_sources.py 返回 stale，未刷新基线。核对 development HomeSystem.OnActive、OpenEntry、OnDetive 与本地 XPluginUtility.FireEvent、PostEvent、XPluginManager.FireEvent、XEventDispatcher.DispatchEvent、XEntityManager.QueryEntity 和 TryGetEntity。同步派发会遍历监听模块，延迟请求由队列处理，实体查询以注册实体为准。产品沿用 HomeEntity.RequestEntry 的 World 门槛及既有领地实体、目标键和任务观察，不引入原服 Proxy 或第二份进度状态。
