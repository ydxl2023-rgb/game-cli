# 动态招募页面与演出接入

本文件记录 MW-070 开发依据和实际实现；独立整批运行及原片签字另记。复用正式 `UIRecruitCall.prefab` 和069已导入的57人原图、8套展示骨骼，不重建新手招募、归属或村落账本。

|原方法/资源|实际产品消费者|行为与边界|
|---|---|---|
|`UIHeroCallMainView.Refresh/RefreshFirstCallBtn/RefreshAgainCallBtn/OnSecond/OnClickMultiplyBtn`|`UIRecruitCall.Invalidate/RefreshClock`、`ReqRecruitCallMultiply`→`RecruitSystem.OnCallMultiply`|实际三候选、已抽状态、1/3倍、续招原价及80%实价、招募等级经验和到期倒计时均读同一村落快照。倍率与付费判断不在VM计算；Entity重查。|
|`OnClickFirstCallBtn/OnClickAgainCallBtn/OnCallInvalid`|`ReqRecruitCall`→`ExecuteRecruitCall`；`RecruitSystem.CallClock`→`PrepareRecruitPool`|成功事务之后才播放；唯一session协程每秒处理真实UTC时间的日界/到期，关闭页面不改期限；停用清协程。未展示已付结果由实体阻止覆盖。|
|`UIHeroCallRefreshView.OnShow/OnClickFreeBtn/OnClickDiamondBtn`|原刷新popup、两种意图→`RefreshRecruitPool`|免费、付费入口分别传枚举来源；不预扣，失败不关闭popup，成功后正常门动画。|
|`UIHeroCallMainView.OnClickChangeBtn`、`Common/CommonCheckBox`、`HeroCallBanTip`|原放弃确认及checkbox；`callAbandonWarningDay`|剩余候选有Star质量时才警告；已勾选当日不再提醒则直接放弃。勾选只为待确认UI状态，取消不保存；成功Abandon在原刷新事务中记录当日UTC+8日期，不改经济与次数。|
|`UIHeroCallLevelView.OnShow/OnRenderListItem`|`LevelPopupVisible`及4个`VMRecruitLevelRow`|100是招募业务等级数量，弹窗不是100行等级列表；原每行Drop固定4池，比较当前及下一等级的实际Num/10000概率，满级不造下一行。沿现有SyncGroup，固定4个真实子Widget，只绑定一次并刷新同一VM。|
|`UIHeroCallResultView.OnShow/OnHide`、`UIHeroCallLvUpView`|通用结果→原等级提升popup|结果读HeroGrowth原BodyIcon、ChipIcon、当前HeroStar成本、BlacksmithHero原TradeIcon；不再查只有3人的RecruitResult。原pending恢复不重抽或重扣；正常确认先清对应paid receipt，再展示该次冻结的招募等级变化。|
|`UICallHeroSpine.Load`、原CallHeroSpine组件|实际匹配的候选骨骼、原BodyIcon与品质名色/职业/3倍标|有自己的原骨骼才idle播放；未装骨骼显示该英雄自己的原BodyIcon，不能借模型。原quality控制器只改nameTxt颜色，没换品质框。0..4原色为fff5e4、4fec18、01d0ff、fe4ef1、ffa627；实际职业来自正式BlacksmithHero。|
|`UIHeroCallingView.OnShow/DoLooping/OnHide`|`RecruitCallingView`|沿已交付2秒起光、6轮加速、1轮减速、结果光等待和跳过清理，改为实际available数组（1/2/3张），不再序列化固定三英雄ID当资格。关闭保留paid pending；重开显示冻结结果。|
|同方法中的`e_zhaomu_beiguang_{quality}`与`e_zhaomu_chouzhongguang_{quality}`|品质0..4的实际原效果数组；主卡及Calling原透明UI相机|不同品质使用实际原特效预制，旧只有品质2的数组不再冒充全部品质。灯、轮转、爆开和底环仍复用原通用1号效果。调用按实际HeroGrowth.Quality选资源，不加入英雄ID分支。|
|`UIHeroCallMainView.FlyExp`|原5个`zhaomu_icon_1`、`RecruitCallingView.FlyExperience`|从实际首/续招按钮散开0.3秒再飞等级标0.5秒，等级标0.08×2秒脉冲到1.2倍；与业务经验已提交分开，跳过和关闭停止并复原。表现随机不消费业务持久随机流。|

## 实际原UI读取

原FUI为 `extracted-resources/assets/data/ui/atlas/hero/hero_fui.bytes`，SHA256 `59b8019f98083562b67d299f2fbca6a8e47a0d27351223631031cf4eb456b182`。`recruit-popups-source.json`保存实际原组件/孩子/引用；`prepare_recruit_ui.py`复用既有`audit_original_ui.package`与`decode_ui`读取原Hero/Common包，选择本次popup/续招/弃池/概率行及经验图，不修改旧生成器。`recruit-ui-layout.json`保存原图哈希、trim padding、9slice与本次导入路径。30张原独立图准备到正式 `Recruit/Completion/Images` 及 `Common/Icons`，没有整屏截图遮盖。

Refresh原720×1560，主面板(44,583,632,394)；Level主面板(21,437,677,680)、列表(117,630,487,276)，CallProbItem487×64、行距5；LvUp列表(10,659,700,256)，原行700×54、行距7。CommonInfoPage和CommonCheckBox也来自原Common包。产品沿既有1.5倍宽度换算与中心关系，保留长短屏伸缩；新层不重设旧SafeAreaLayout。

原CallingHero的count控制器实读GearXY：3人时hero_0=(131,899)、hero_1=(360,899)、hero_2=(587,899)；非3人时前两槽为(210,785)、(510,785)，第三槽由GearDisplay隐藏。该2页设计也用于仅剩1人，不擅改成自制居中布局。作者把实读差值写入序列化shortPoolOffsets；Runtime只执行该映射。

## 正式原生作者

`MiniwowRecruitCompletionSetup`仅增量扩展既有formal prefab，保留其GUID、旧对话和新手流程。源资产先由prepare_recruit_ui.py预览/准备，作者通过现有AssetDatabase/PrefabUtility和`WidgetMetadataPrefabGenerator.GenerateAt`逐组件先dry再写。入口为`Library/GameCLI/HeroSystem/completion/recruit-page.request`，内容`preview`或`apply`，结果为同目录`recruit-page.response`。主Agent独占Unity执行。

概率行使用4个固定子Widget，未替换成手造运行时列表。目标框架SyncGroup按直接子节点顺序Ref；UIWidget.Ref相同VM直接返回，Unref清理监听。目标metadata生成器FindTarget要求候选名精确匹配数量等于1；本作者先将明确共用组的伙伴节点赋予稳定__序号后缀，保留唯一主名供原生生成器完整dryrun/apply，再将本页PopupCloseClick、原图及3倍标的实际伙伴目标加进同一MetadataField，不新造同步器。系统不缓存VM、不写业务状态。

开发静态检查为当前oathx-code/13；Editor中的原生资产Find仅在显式编辑态作者执行，Runtime新增固定引用均为序列化字段。正式编译、原生绑定、真实操作/动画/取消恢复、日界及独立整批证据由统一候选完成。本文不是独立验收结论，未修改旧069报告或轮次。


## 通用获得页与独立展示收据

原 `UINewHeroView.Refresh` 读取实际 HeroData 当前星级、已学技能与后续推荐技能、品质和 Limit 控制器；本次 `UIHeroReward` 原先仍直接消费只有3人的 `RecruitResult` 并用3人 skeleton 数组下标，145会失败。现改为单一村落的 `HeroCard`、正式 `HeroGrowth` 与 `BlacksmithHero`，技能锁定与星级跟随实际成长，品质0..4/星级档精确使用069已导入的原图。作者从已有8套实际模型建立资源表，无自己模型则显示自己的原 `BodyPortrait`，不改业务资格。没有借用其他英雄身份或模型。

Limit只是原字段的显示：原 `NewHeroPage.n15` 位于(397,272)，gearDisplay绑定limit controller page1，资源 `ui://g1d8o2bxsiqp1geiv11` 为 Common/images/common_title_18.png (98×53)。源品质图原坐标(242,273)、236×112，以其实际相对中心偏移(+86,+30.5向上)适配现有品质节点；原图及哈希见 `recruit-ui-layout.json`，正式图 `Common/Icons/common_title_18.png`。145原Limit为false，不新增活动逻辑。

原 `HeroProxy.UpdateHeroData` 对首次新英雄排入 NewHeroPopQueue；`RequestCallHero` 禁止自动弹出，`UIHeroCallingView.OnHide` 先打开 HeroCallResultPage 再 EnablePopNewHero，因此原新英雄页位于尚未确认的付费结果之上。本次只对新动态规则v3首次获得，在同一个 detached Call 事务中追加仅展示的 `HeroRewardReceipt.callReceipt=transactionId`，不再次发英雄、碎片、经验或货币。Calling完成/跳过后先显示冻结结果再叠获得页；旧v2和旧pending不追补。重启直接恢复两阶段pending，不重播完整抽奖也不消耗随机流。

获得页ACK严格比较队首taskId/itemId/callReceipt，仅移除对应展示；付费结果ACK在其对应展示尚未确认时拒绝。0/0的连续动态获得由稳定callReceipt区分，错误或重放ACK不会吞下一个结果。获得页取消与退出不回滚已付发放。旧任务展示的空callReceipt通过DefaultValueHandling.Ignore省略，保留旧序列化形状；069任务获得页继续按原task/item防重。

新增编辑态入口 `Library/GameCLI/HeroSystem/completion/recruit-reward.request`，内容preview/apply，结果同名response。原生增量作者只更新模型/品质/星图契约及Body/Limit/多星伙伴节点，沿原metadata生成器先dry再apply；不改主集成者的3个SkillDetailClick wrapper。开发静态检查19个Runtime文件零问题；编辑器4个OX015均只发生于显式编辑态原生Prefab查找，已按使用场景复核。Unity编译、原生绑定和动态过程仍属于统一候选，本文件不代签独立验收。


集成编译发现并修正一个开发API错误：目标 `client/LocalPackages/com.oathx.core/Runtime/XCoroutine.cs` 只有 `Run(IEnumerator):Coroutine`、`StopCoroutine(Coroutine):void` 和 StopAll，没有静态StartCoroutine。已实际复核 `ExploreSystem.StartExplore/UninstallExplore`、`GraveyardSystem` 和 `TaskSystem` 成功调用方，招募时钟改为 `XCoroutine.Run(CallClock())`，停用仍用返回句柄StopCoroutine。此为正式验收前集成修复，不计验收轮次。

展示收据开发隔离检查直接链接实际 `RecruitEntity.Rewards.cs`，并逐字抽取实际 `HeroRewardReceipt` 类型，17个断言通过：obtained未ACK时paid拒绝、错误/旧形状/replay不吞队列、两个0/0稳定callReceipt互不影响、先前任务顺序保持、双pending重启及获得ACK后再次重启、旧v2空receipt、旧JSON省略新空字段。临时工程和结果位于忽略目录 `client/Library/GameCLI/HeroSystem/completion-experience/receipt/`。该适配测试不代替真实Call事务与原UI过程验收。


原生首次apply已保存页面但根metadata dryrun失败（76字段71bound），原因是7个PopupCloseClick、每种肖像2个节点及3个3倍标使用重复名，作者此前误读唯一匹配契约。集成修复复核实际 `WidgetMetadataPrefabGenerator.FindTarget` 的 `matches.Length==1`，以及 `UIWidget.Ref/OnPropertyChanaged` 对 MetadataField.components 的逐个同步。增量重跑在既有RecruitCompletionLayout marker之外统一规范5组名称（不增节点），再dryrun/apply，最后只扩这5个字段的伙伴数组；其余字段保持原生生成器的别名匹配结果。离线读取失败候选的实际prefab节点，改名后5组精确主名数量均为1，伙伴总数分别7/2/2/2/3；编辑器静态零error，4个显式编辑态OX015保持已复核。实际原生重跑由主Agent执行，不计正式验收轮次。


## 第4轮结束后的集中修复：主候选及透明面生命周期

本段是原实现者开发修复记录，不签独立验收。第4轮候选和原片／原报告保留，不在收证中途改动；本次仅改本页Runtime与本作者，未操作Unity、Excel、其他作者、Framework、Shader或录制后端。原字段／方法及当前文件SHA256见 `recruit-presentation-repair.json`；漂移检查仍为stale559，未刷新过期基线。

UI04-01的实际原因包含两层：069在每个heroGraph上已挂固定SkeletonGraphic，新增CandidateActor没有移除旧渲染器；Graph沿原StageCamera转换已有2.34，新子模型又按450父高fit，再继承2.34，将450放大到1053设计像素。集中修复在既有marker之外幂等执行UpgradeCandidatePresentation：原脚底anchoredPosition保留，移除旧父Graphic，父仅作位置挂点、scale1/size0；唯一动态Actor用 `1560/(2×5)×1.5/100=2.34` 一次。Stage Camera size5的原对象证据、原UIUtils.unitsPerPixel和既有InstallCall成功机制一致；当前Spine SkeletonGraphic实际meshScale取Canvas.referencePixelsPerUnit，产品App场景为100。删除每英雄归一化，不把所有人强拉成同高，保留原模型相对比例。

原CallHeroSpine为223×360，heroGraph脚点(109,273)、size0。自身BodyPortrait作为本地资源未就绪展示，移到不继承Spine缩放的普通UI容器，使用原槽宽223与顶至脚点273范围，底对齐、保留比例；这不是声称原客户端曾使用该fallback。倍率标同样移到普通UI，以原图(151,212)、74×71对脚点定位。模型业务资格、资源就绪及所属身份不变，不借旧固定英雄参战或展示。作者preview/apply新增8套实际SkeletonDataAsset→Skeleton setup pose→GetBounds及234PPU投影读回，供主集成者核实际bounds，不用猜缩放系数；setup读回不能代替idle动态验收。

UI04-03原片9.414秒白矩形与被2.34放大的主Portrait矩形边界吻合，9.572秒已消失；没有对象级当帧读回，不能声称已经唯一证明白块来源。实际Prefab三主Portrait均enabled1/sprite0，且Widget的Image.enabled与SyncSprite异步回调争用；本次将主Portrait初始GO设为inactive，Widget仅按实际自身模型是否就绪控制其GO，SyncSprite独占Image.enabled与异步sprite加载。Calling时隐藏主Portrait GO，Calling自己原图仍由既有绑定消费。不新增框架同步器或改已交付SyncSprite。

另外三张RawImage原为enabled1/texture0。作者统一初始disabled；现有隔离相机沿SolidColor/Color.clear，在目标安装后用当前目标Unity的无参数Camera.Render先完成透明初始化，之后才将对应UI层enable。此重载已核本机2022.3.61f1 CoreModule.xml及现有MiniwowBattleGatheringGeometry成功调用；不调用截图／编码。释放时先disable RawImage与清texture，随后停用该页自建相机、解除targetTexture、停用并销毁自建stage，再Release/Destroy各自RenderTexture，避免延迟Destroy的一帧继续向已释放目标写入。MainQuality和Calling前后层同样遵守，未扩成通用框架。

当前三文件静态oathx-code/13零error；两个Runtime零issue，Editor四个OX015仅为显式编辑态原生Prefab查找，已复核场景；git diff --check通过。实际Unity编译、幂等preview/apply、原脚底／模型身份／尺寸与fallback／首次打开和关闭重开／刷新／Calling跳过、相机清理、第二轮失败及受影响动态复验由主Agent统一执行。本文不提前标passed。UI04-02原“换一批”源表及导表由主集成者负责，本子任务未改文案源表。
