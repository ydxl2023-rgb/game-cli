# MW-066 实施来源与公共契约

## Candidate18: global Stop resource destruction order

R035757's genuine same-callback Executing Stop exposed D18: ExploreEventDetailView.OnDestroy dereferenced sceneCamera.targetTexture after global Stop had already destroyed that independent Camera. Normal page-close cleanup had passed, but it did not establish global object-destruction order. The real exception and failed Play-only restoration attempt are preserved; R's explicit latest-only recovery restored the unique original namespace exactly before implementation resumed.

Re-read original UIExploreEventCom.Clear (SHA256 a4a63775a204c82ce8e9940402ec4c7e72191627441de60d4b6f6a96ca4f3e5e): it stops its timer/cancellation owner, destroys the native hero only while Unity reports it alive, detaches wrapped effects and disposes owned components. Re-read target ExploreEventDetailView.LoadScene/ClearHero/OnDestroy/ResizeTarget, ExploreBigMapView.Show/OnDestroy/ResizeTarget, UIWidget.ReleaseBinding and actual UISystem.FinalizeCloseWidget. Target detail rendering deliberately detaches its private Camera from the UI parent; the BigMap likewise owns a separate world root. Unlike the original managed FGUI disposal sequence, global Unity Stop can destroy these native objects before the owning MonoBehaviour's OnDestroy.

The two related map views now use the existing UnityEngine.Object validity semantics only at destruction: detach live cameras and RawImages, destroy a surviving private camera/world root, and independently Release/Destroy any surviving RenderTexture. Detail ClearHero/scene cleanup already used the same semantics and remains unchanged. No lifecycle flag, extra generation, retry, replacement resource manager, binding fallback or catch is introduced. Normal rendering, animation, inputs, save state, configuration, prefab/Metadata and asset identities remain unchanged; only OnDestroy changes.

The original UIExploreEventCom source is added to the freeze as provenance. Independent acceptance must repeat actual pending-execution Stop/Play with Console evidence, verify ordinary close/reopen and global Stop with the companion BigMap visible, and preserve raw before/Stopped/first-Home state and original restoration. Prior functional/level/hint/world-service scopes require exact source-impact mapping rather than blanket invalidation. Fresh drift, before/after source, compilation and original protection checks are retained in map-stop-cleanup18-development01; the stale global source baseline is not refreshed.

## Candidate17: opening repair prompt handoff

D17 was independently identified from R030407's stable two-frame observation: main125 was actually Healing, its exact visit-owned OriginalHospitalChat label was inactive/blank, but the separate legacy UIHomeBuildingEntries PatientBubble remained active. Its old condition used only initial recruitment and partial health, so the opening repair request could reappear after hospital construction. This is separate from the correctly retired visit caption; prior hospital payment/recovery evidence remains valid.

Re-read original `Zombie/BuildingHeroStateHealingQueue.OnEnter` lines25–63, `OnBreak`66–69 and `OnExit`72–75 (SHA256 fa8675aabce2e69a96ff7eaabf0fb47fa2df1a548ec8d1090afb127dbf2acf57): the same request is said only for an unavailable hospital; successful queue departure and exit/break disable the chat. Formal HomeOpening row1 PatientBubbleTextID30044 resolves through CommonText to language1565044777, the exact observed sentence. Re-read target `UIHomeBuildingEntries.Invalidate/LateUpdate`, `HospitalEntity.Advance/Request/IsServing`, `HomeVillageEntity.CaptureHospitalVisits/TryGetHospitalVisitTiming`, `HomeHospitalWorldView.Present` and the stable actual label-owner report. Existing automatic Request already begins only after a built, available hospital; formal visit-owned waiting captions independently select Locked/Full/Stock/PersonalFunds and stop outside Waiting.

The opening-only PatientBubble now also requires the existing `!built` projection. Before construction, the original wounded opening hero prompt remains; after construction, formal hospital visits own their own captions and phase transitions. This is one display condition and a corrected comment, with no new visit query, state, VM field, configuration, prefab binding, stock, wallet, deadline, receipt or treatment eligibility change. The <=80% automatic threshold and first60104 exception remain untouched. No state is written by this Widget.

Fresh source-drift/raw protection evidence is under `client/Library/GameCLI/ExploreSystem/opening-patient-repair17-development01`; stale baseline is not refreshed. Independent candidate17 impact acceptance must verify the post-construction prompt is inactive during real treatment and the original unbuilt opening prompt still works, with same-frame ledgers/typed unchanged. Unchanged functional, configuration, route-instance and service scopes require exact dependency reuse; no prior failed video is relabelled as passed.

## Candidate16: retired route arrival boundary

D16 was reproduced by explicitly replaying metadata captured from a real route after Explore unload/reinstall, while its actor remained Moving 22.489 units from the new endpoint. This is a declared rejection fixture, not a naturally observed asynchronous callback. The owner object survives a scheduler reattachment; owner equality and durable dispatch identity alone therefore did not authenticate the route that produced an arrival.

Re-read original `BuildingHeroStateExplore.OnEnter/OnExit/OnBreak` (transfer then exit MoveTo callbacks, StopMove on exit/break), `BuildingHeroStateGotoTransfer.OnEnter/OnBreak`, and `BuildingGameMode.GetTransferHeroPos`; also the target `ActorEntity.FollowRoute/WarpTo`, `HomeVillageRuntime.Tick/ReleaseExploreRoutes/AttachExploreRoutes`, `HomeExploreDispatchRuntime.Tick/Clear`, `ExploreSystem.OnDispatchArrived`, and the actual generic `XPluginUtility.FireEvent<T>` immediate-dispatch overload. Formal setting row 1 retains exit (-41.97,35.3,6.18), transfer (-30.78,35.3,7.68), return speed 3 and original hero speed 3.2. No configuration or path changes are needed.

The existing private WorldRoute instance is now carried opaquely in the transient arrival event; it is never serialized or replaced by a new token. Before the aggregate's original ArriveDispatch transaction, the existing owner verifies reference equality with its current routes entry, matching frozen dispatch/phase, and the actor's actual endpoint completion. Producer and consumer share the original Waiting plus squared-distance < .04 condition. Clear already removes these entries, so a retired instance cannot authorize a rebuilt route even when durable metadata matches. Existing offset counters and owner lifetime remain intact; no generation counter, deadline, new dispatch truth, or resource framework is introduced. This is the necessary adaptation of the original movement callback cancellation to the target event boundary.

Fresh source-drift evidence remains stale; the relevant actual methods were reviewed without refreshing the global baseline. Repair source snapshots, original namespace audit, real compilation, failed tooling attempts and successful full-project code/architecture checks are retained under `client/Library/GameCLI/ExploreSystem/retired-route-repair16-development01`. Candidate15 and D16 raw evidence remain immutable. Independent acceptance must capture the actual old route reference in its new helper, reject its replay atomically, and verify natural departure/return arrivals on candidate16; a payload missing the new reference is not sufficient proof of this fix.

本页是候选冻结前的实施记录，不是独立验收签字；最终状态以本目录交付页和 R 同候选报告为准。用户完整请求为本轮附件，范围及批准规则引用 [完整计划](../development-tasks/NEXT-EXPLORE-SYSTEM-PLAN.md)，不据历史候选签新健康精度。

开工 HEAD `40fee36d6a7340090c87e73131bb65eb3369f5b2`。保留六项既有探索规划/定义工作区改动。数据库定义 check 66 项 missing/changed/dangling 均空，MW-066 开工查询为 planned。源码漂移实跑 stale，559 索引/196 changed，未刷新基线；此前错误 cwd 的无效漂移调用不算有效检查。相关当前源逐方法核查如下；不声称全项目逐行审阅。

|原方法与配置|输入、所有者、提交点|目标既有机制与本轮处理|验收要求|
|---|---|---|---|
|HeroData.GetAttribute/UpdateHp/Dead/Rebirth；tbherolevel/totalattribute；当前 BlacksmithEntity.CaptureAttributes|原实际 long HP 与属性 Health 分开，UpdateHp 按时间接收值；死亡显式状态通知；原属性含万分加成|目标已有 BlacksmithAttributes 基础+实际已装备值；抽出同一快照重载供 Hero 使用，不增第二属性算法。唯一 healthPoints 逐身份迁移，旧百分比只作缺项迁移输入，展示百分比不反写|非100上限/细伤/0、旧档一次迁移、装备上限变化及旧钱包/收据保持|
|ConsumableProxy.OnStartUseConsumable/OnFinishUseConsumable/批量完成；原医院Goods|开始确认冻结状态/截止；结束更新实际HP/Stamina及本人反馈|保留 HospitalEntity.Arrive/Advance 与村庄 Snapshot/Commit；药效按本轮批准 ceil(maxHP×percent/100) 封顶，资格比较实际HP。已付服务效果/截止/本人币/收入不重算|主非主真实治疗/取整/零/重复/已付旧档与用餐互斥|
|FightResolver.Resolve/CreateAlly/CreateEnemy/TakeTurn；FightRuleSnapshot 全部构造及 Capture|既有批准v3冻结真实身份、装备、模型/动作和缩放；可重排时复用旧冻结输入|新战斗从实际HP在边界缩放，0保持0。旧战报仍读原冻结值；固定/副本不随本轮持久扣HP。狩猎复用同解算并冻结原/缩放单位和一次提交结果|真实胜负/伤害/死亡、单位凭据、旧报告往返不重算|
|BuildingHeroStateGotoRebirth/StateRebirth；GraveyardProxy 全方法；BuildingHero 的 EnterGraveyard/HeroReviveStart/Finish|死亡真实行至 GraveyardPoint；进入队列后到原 RebirthPoints；名额/截止持久，完成回点并重选行动；Dispose/Deploy 清队列和钟|本轮显式灵魂圣所子交付，沿既有Hero/Building/Home路线与村庄事务。10秒/满HP/免费、81玩家金币加速为批准本地规则；原临时Group不等于部署槽|建造/1～10级/容量/等待/到达/泡/截止/加速竞态/重启/释放及出场反馈|
|UISystem.LoadAsyncWidget/CloseWidget 的实际 loadingMap 所有权；XEventModule 当前 void 订阅|关闭移除加载所有权，迟到回调不新建页面；事件无返回值聚合|沿既有 RuntimeSystem、成对安装/卸载、强类型Invalidate、Widget持VM；不新增页面代次或第二加载器|关开/迟到/卸载及资源清理，规范+架构+真实编译|

地区/等级/发现逐方法与原表行的详细核对由 regions 记录；地图/事件页面/资源映射由 explore_world 记录。其结论须在相应实现前核实际完整分支，不能用本文件的入口摘要代读。

怪物原属性另实核 `tbattribute`：4100→Base_damage、4101→Health、4107→Armor（再对应 `tbtotalattribute` 的1/2/5）。本地 FightModel 沿既有 v3 正式转换，不能因数值观感将原怪物攻击/生命调换。原40002确为1965攻击、113生命、94护甲；它是后区声明前置的原参数，不是为测试制造的怪物。实际143首区连续报告先技能治疗18归一化HP、再受原怪物18伤，故稳定819/922而非继续累积至医院80%门槛；保留真实结果，后区伤亡另验。

真实路线清理沿既有 Home Runtime：Explore 的 Ready/Released 事件与 Graveyard 的 Attach/Release 转发只控制当前世界调度附件。释放先撤销附件再 Clear 本附件路线；Home Tick 不会下一帧按持久意图重装已卸载调度。重挂后才从原持久 dispatch/visit 恢复，未增加健康、钱包、地区或角色AI真值。

日界初始化的目标调用链已核 `GamePlugin.Startup → InstallEntities → InstallSystems → HomeRuntime → HomeEntity.Initialize → HomeVillageEntity`。全部 Startup 实体先装配，故村庄构造可使用现有 ExploreEntity；在读档构造开始捕获一次 UTC，并在建立 Hero/Building 投影前调用同一 `InitializeAreas`，与健康迁移一起提交。原 `HomeReady → StartExplore` 仍负责后续通关/日界刷新，不再把异步页面准备结束当作建档时刻。已有 `createdDayTicks` 不改写。这是本轮批准的北京日界本地规则，不称原服务器建档算法。

## 本轮用户档保护

复用既有 `tools/hospital-system/acceptance/protect_current_user.py`，在共享 Unity 独占下新捕获，Editor 原已停止，没有 Play 或测试输入写入。工具目录名沿历史 HospitalSystem，但此保护是本轮 UTC 2026-12-10 02:56:28 的新用户档，不能混用旧医院保护。

主副本：`client/Library/GameCLI/HospitalSystem/20261210-025628Z-current-user-protected` 与 `HospitalSystem/protection-mirror/20261210-025628Z-current-user-protected`。native 7 项、typed 3 项逐值/双副本一致，canonical SHA256 `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`，live→stopped 变化为空。最终恢复只用本轮保护；发生用户新进度须重新保护。

## 独立候选01退回与采集修正

R 的 `20261210-133242-party-explore-early` 原生窗口、独立GPU PNG和真实Rect几何确认D01：详情被挂到旧整页动画包络顶端，人物在1920视口之外。此项是产品缺陷，修复机制由地图专页记录；候选01不获完整验收签字。

同轮T01单独定性为录像采集异常：连续JPEG的局部图文上下倒置，但独立原生窗口和GPU PNG方向正常，医院段亦出现。保留全部异常原件，不改产品Text、图片或Shader迎合录像。现有 `MiniwowBattleVisualCapture` 改用本项目 `MiniwowBattleSessionProbe.CaptureFrame` 已有的 `WaitForEndOfFrame → ScreenCapture.CaptureScreenshotAsTexture → EncodeToJPG → Destroy`，移除该采集器的 `IntoRenderTexture → Blit → ReadPixels` 缩放链；保留Begin/End/Ready、24Hz上限、分段与TSV真实时钟。原帧保存实际Game View完整分辨率，clock.json登记API和起始宽高，后处理按原TSV编码。Unity[官方契约](https://docs.unity3d.com/kr/2022.1/ScriptReference/ScreenCapture.CaptureScreenshotAsTexture.html)与当前目标已有调用一致。仍须新候选实际录屏与独立PNG/原生窗口交叉复核，代码修改本身不算采集或UI通过。

后继M窄段 `20261210-134344-party-explore-early` 的独立视觉辅助scan→inspect确认新录屏方向正常、人物/水面/烟团实际存在；同段发现Slider Fill叠加伸缩错误，按原bar矩形与目标Slider实际驱动机制修正。`20261210-135350-party-explore-early` 取得正确141×22.5实际Fill与mesh数据，但继承工具新window默认后端的墙钟时长门禁失败，保留工具无效轮。显式选择已有jpg后端的 `20261210-135647-party-explore-early` 正常闭段、Console0、候选8073零漂移、native7精确恢复且activeBackup=false、Stopped/unpaused。实际hero网格约125×150、烟团118×114，未凭观感增大原倍率。上述均为M修复诊断，最终仍由R在同一正式新候选完成完整矩阵和三签。

## D03：持页尺寸往返的静态截图与遮罩

M `20261210-145329-party-explore-early` 完成圣所真实1100建造、Main/Info/Upgrade多高度点击、正常原档恢复；其029/037等真实Rect和PNG仍证Upgrade持页1920→2400时`GrowthSnapshot/CloseClick`停留1920高，屏幕y240..2160，上下各露240。调用成功不豁免背景与输入遮罩缺陷。上一144453轮另因继承工具的启动专用LoginReady门禁阻止Home内换尺寸，保留工具失败，不归产品。

已实际读原`UIManager.BlurPage/SetBlurBG/ShowViewAwait/SetAdaptiveCom`、`UIGraveyardUpgradeView.OnInitialize/OnShow`及原`BlurBG/BlurBlackBG`的Width14/Height15关系。原只在开页捕静态帧：720×当前比例临时RT→固定720×1560缓存；`SetBlurBG`指定fill数值4和居中。固定公开参考`FieldTypes.public-798fc47e.cs.txt`的4是ScaleFree、5才是ScaleNoBorder；`GLoader.reference.cs.txt.UpdateLayout`可分别核独立sx/sy和max统一缩放分支。这是公开框架辅助，未冒称恢复原包所有原生方法；此前只读口头把4误释为NoBorder的结论已纠正。

目标沿既有`GrowthPopupBackdrop`一次Capture/Release、借用parent Canvas/输入和实际rootCanvas的`FitViewport`，补同项目`HomePopupFit.OnRectTransformDimensionsChange`已有的尺寸通知机制。持页变化仅重映截图和shade全屏边界；同一个surface按实际宽高比居中裁切铺满，保UV垂直方向，不重拍、不重启动画、不触业务。Crop是本产品“背景按比例铺满、保持比例”的明确技术适配，不称原fill4就是该算法。已核目标UGUI1.0.0 `RawImage.uvRect`实际setter仅标记顶点更新，不另造Loader/资源或截图框架。

影响复验须含圣所两overlay、完整探索预览及既有成长代表的持页尺寸往返、surface身份/UV、背景和dismiss全边界、关开与释放。原五页源样式和业务规则保持；新运行证据与最终独立结论另列。

M修后 `20261210-150754-party-explore-early` 的sanctuary-ui整轮正常完成：真实1100支付/升级结果、Main/Info/结果页的1920/2400/安全区及2160/2340/返1920真实点击/关开；14份overlay实际几何中截图和shade均投屏全边界、UV裁切后宽高比与目标相同。升级结果七档保持同texture实例，1920→2400为x=.1/width=.8的水平居中裁切，返回1920恢复全UV；未重拍。原件`M-backdrop-live-geometry-and-restoration-audit.json`记录M用途，候选与执行源零漂移、Console0、native7精确恢复/activeBackup=false/Stopped，均不替R独立签字。Info背景另按原14/15关系补齐812实例高度，正式Native保持原九宫格/Sprite与子对象/Metadata。

## D04：地区切换入口的原生射线面

R candidate06真实P2 `20261210-152821-party-explore-early` 记录RegionLabel按钮active/interactable，中心(540,119.25)却由MapBackground接走。实际原按钮Image和其Text都不接射线；增加Button组件不会自动修改Graphic.raycastTarget。已重新读取原UIExploreMapView.OnInitialize的SwitchMapBtn.onClick→ShowView(ExploreBigMapPage)完整委托及现目标UIBattleEntry.Bind绑定；原门槛/配置/选区ACK不变。目标实际UGUI1.0.0 GraphicRaycaster.Raycast在depth/rect检验前跳过!graphic.raycastTarget，不能用直接发业务请求代替可点击入口。

沿已有PrefabUtility作者、Stopped request队列，窄修只将既有RegionLabel Image.raycastTarget设true，Button.targetGraphic仍同一原Image；全作者InstallSmallMap同步此设置。没有新透明控件、按钮路由、图层或区域真值。region-entry-layout-plan01/native01记录false→true、原GUID5b233a1270a2bc64e9573a19c93355d8保持，正式Metadata36项/72目标/0缺引用验证通过。实际顶层射线和选区仍由新候选R实跑核定。

同轮独立代码审阅发现新增Editor作者5处超过120列及动画验证散落字符串。仅按原短路/调用链换行，动画验证复用现有ExploreEventAnimationNames/ExploreCloudAnimationNames常量，既有名称值与验证集合不改。不据格式变化重跑无影响业务，最终依据逐文件差分判断。

保护谱系补充：candidate06开跑前R在Stopped发现只有两条Unity引擎会话元数据变化，三个业务typed存档逐字节仍与025628相同；依用户最新完整namespace规则，新捕获072733Z双副本，canonical f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928。旧025628原件与镜像保留。后续最终恢复目标以此最新完整保护及独立谱系差分为准，不能拿旧引擎值覆盖最新捕获。

## D05/D06：真实大地图视口与原页切区交接

R candidate08的153822与154507短诊断实证大地图root、WorldMapSurface、AreaMounts、SafeArea都0×0，而dialog父1080×1920；RT被夹成1×1，十个地区按钮重叠中心，selection投影除零。未用最小分母或直接派发选区请求掩盖。已读UISystem.CreateWidget真实Instantiate→SetParent→offset0分支、原UIManager适配及七页作者/借用调用。五个普通页（BigMap、Cloud、RewardPreview、LevelTips、HornReward）按已验证普通Stretch Rect根继承系统层Canvas/Scaler/Raycaster；原父子关系、所有Metadata/原资源保持。

Level和Horn是各自结果页的真实same-Popup借用父，GrowthPopupBackdrop.Capture(previous)必须取得其自身Canvas/Raycaster。因此保其原三组件与完整预制字节，在既有PrepareBackdrop（OpenWidget完成且已挂dialog后）恢复root的anchor0..1/offset0，再原Capture；不改共享Capture借用协议或其他成长页面。后续父尺寸变化由stretch自然跟随。Preview唯一自身Canvas读取改实际祖先rootCanvas，previous仍是未改的UIBattleEntry。全作者Page增加明确popupParent参数，只Level/Horn为true。

Stopped窄作者page-roots-layout-plan01/native01记录七页；五普通页实际children/Metadata保持。page-roots-native-fileid-preservation-audit逐原生fileID文本核对，仅rootGO/Rect及删3根组件变化，全部子对象文档逐字相同；两host完整prefab逐字相同。七页正式Metadata均validated。所有实际动态/借用与释放仍需当前候选实跑，不据静态签通过。

M155308是observer参数错误工具无效轮：误将compile.json当DLL，尚未安装测试输入；stop后既有startup清理也使用错误路径超时。保失败原件，仅用原DungeonReview.restore_latest unstaged分支和正确DLL恢复最新保护，独立只读审计native7/typed3/双镜像exact、Stopped。没有改执行源或覆盖报告文件。

M155952真实地区入口/Area2点击和云覆盖不再发生D05投影错误，随后暴露D06：旧实现同帧关闭/重建UIBattleEntry，使旧TaskGuideTarget仍在等待Destroy时新目标注册同key。已重新读原UIExploreMapView.SelectedMap、InitLevelMap、InitHeroes完整分支：原刷新当前地图/背景/预览，清旧子展示再初始化，不重建整个页。目标改OnExploreAreaSelected只对实际已有UIBattleEntry调用既有RefreshEntry；已关闭页面不接受迟到重开。继续由InvalidateArea/实际背景sprite与详情ready发资源ACK，不伪造view收据，不改TaskGuideTarget字典、框架关闭或业务选择/迁移规则。M失败原始Console/窗口与正常恢复保留，下一补跑再核。

M `20261210-160353-party-explore-early` 同一修复版真实点RegionLabel和Area2、原云覆盖/揭开、区域2背景及detail资源就绪ACK后持续15秒；exit0、Console0、8074候选与22实际加载Python源零漂移、正常finally最新namespace exact且Stopped/activeBackup=false。此M证据只覆盖1→2，不代最终独立功能/画面签字。之后独立代码审阅补出2→1固定地图格OnDisable已停elapsed、复用页不再Active的遗漏；InvalidateArea现仅原格inactive→fixedAvailable时调用既有Open，同态刷新不重播，原0.5秒转idle保持。该新返回分支须R实际往返验证。

## D07：原云RGBA输入与界面动画时钟

独立visual-r06对M160353原MP4 scan→inspect，10.283秒原帧确认云的白硬块/亮边；并将MapResources同帧UI elapsed2.13095与Spine.time1.0的实际分叉退开发。不是用切区业务ACK证明云画面正常。已读原UICloudView完整CreateEffect/Next、MTimers.InitTimer/Update及Utility.CurrentTime：原骨骼加载完成后启动in_out，按realtime派生毫秒计1秒换图再1.667秒关闭。已读目标SkeletonGraphic.Update的两时钟分支及公开UnscaledTime属性。

原云材质JSON的Shader(file1/path−4353289301882898513)、SrcBlend1/DstBlend10/StraightAlphaInput0已实际读；它是原自定义Shader，不能拿该0推定目标Spine/SkeletonGraphic的相同输入。当前原PNG有alpha0且非0RGB的113064像素，目标工程Gamma。实际目标NormalPass片元只在_STRAIGHT_ALPHA_INPUT时将texColor.rgb乘alpha，而Blend One/OneMinusSrcAlpha要求传出PMA。为目标UI采样适配创建云专用ExploreCloudGraphic材质，沿同Shader/原拷贝属性，只设StraightAlphaInput1并启该keyword；不改原PNG/atlas/skeleton或其他31模型共材质。原素材的透明RGB不是资源文件损坏，不靠涂色或重绘掩盖。

UICloud.Begin沿原Initialize/SetAnimation前设public UnscaledTime=true；现既有elapsed和骨骼都由同一无缩放UI时间推进，不改1秒/1.667秒阈值或地区业务。正式Stopped窄作者只同一SkeletonGraphic材质引用和时钟flag变化，完整作者BuildCloud同步；原prefabGUID、Metadata及全部其他fileID文档逐字同，Cloud Metadata验证通过。cloud-presentation-plan01/native01和cloud-native-fileid-preservation-audit保原件。实际源方法/Shader/PNG等SHA记录cloud-render-source-contract.json，冻结显式纳入原材质JSON与3原计时源码，不将索引当代读证据。

后续M云格式/Unity帧时钟测量明确选择既有jpg原生像素后端；只有该次测量使用此已授权选项。视觉和实际时序仍待实跑，最终独立签字不由本说明提前给出。R09首个主125对原40002实际1300→0的收据/Returning有效，但window段在死亡前已经几何guard失败，不能据该失败片签死亡UI；T05工具/环境未定，原业务与采集失败分别保留。

M162904云原生像素/帧时钟短跑exit0：f85/86/87/88的elapsed与Spine.time分别完全一致.5310583/1.2322998/2.08385825/2.56169176，同一页在覆盖中换至2并资源ACK，f91云已释放；Console0、8081候选零漂移、最新native7精确恢复/Stopped。f86原生图为满屏灰云、f87二区揭开，原白硬块不再出现；但f85图出现青色与左下局部地图，尚未分类产品或采集，完整Cloud视觉仍未通过，保原帧交R与窗口对照。M-cloud-clock-and-source-version-audit.json明确边界。

该M显式jpg后端，外部window_recording.py在启动后16:29:41仅给window-video摘要新增geometryReviewRequired返回字段；实际已加载原字节/差分保留，该window分支非本JPG采样执行路径。execution-sources-after原件继续标source-drift-review-required，不覆盖成零漂移或声称22工具都不变；本次原像素/同帧时钟依据不受该摘要增字段影响。下一独立窗口录制采用其新版本并另留实际源。

最终后续政策采用补充：共享window监视器外部工作已按geometry有效性复核改进，主客户区扩大而原游戏范围仍有效时继续，瞬时异常0.2秒复核，确认失效才停段；记录geometry-events及geometryReviewRequired，不自动续录、不为不确定时段签画面。已读最新workflow/README差分及其16项隔离验证说明，未将它们当MW-066业务通过。M162904结束时的旧加载/磁盘差分原件保留，不按后继变动回写旧证据。下一独立R必须归档实际新版本并审其不确定区间。

## D08：新派遣与在途恢复的随机流所有权

R164248跨多次实际不同dispatchId，143反复同seed−2142415187且1..5事件均8/6/8/6/8，起点/控制点/终点逐值同；125各次7/5后死。原件candidate10-natural-new-dispatch-random-sequence-audit-r01.json，未挑seed。根因是seed只在Hero派遣对象首次创建，返城再出发只换dispatchId却把sequence重置0；所以不是正常概率重复。所有当前在途冻结保持正确，但每新旅程永久重放旧第一轮是缺陷。

已实际重读原ExploreHero.EnterExplore/Moving.OnEnter/CreateMovingPath/Execute.OnEnter和退出、LevelProxy.RequestHeroArrive及四事件Notice完整分支：入图/每次执行结尾请求下一响应，响应更新NextEventData及延后结果，Moving每次重新Random.Range生成原角度/距离/控制点；原客户端未给服务器抽奖实现，不据此声称恢复服务端RNG。目标继续沿本地既有System.Random(seed+sequence)及Guid初始种子机制，只将已有seed生成赋值移到真正接受新dispatchId的同一既有分支。没有添加PRNG/字段、特殊英雄/地区、挑选值或改权重、v3、HP、能量、费用。

此赋值在RequiredTask/paused/away、资格/忙碌/名额、Home阶段与正能量判断之后；继续由HomeVillageEntity.NeedsDispatchUpdate→Snapshot→AdvanceDispatches→Commit原事务提交。同一在途dispatch读档/重挂不改seed、已冻结hunting报告、路径、计时或收据；暂停取消原意图后重新受理新出发旅程，按新旅程生成seed。Suspend/RecallForPurchase取消时更换GUID本身不会生成seed。真正受理的新出发旅程sequence从0配新dispatchId唯一归属。原代码与配置再核，源漂移仍stale，未刷新baseline。新源ExploreSystem/LevelProxy原文纳冻结，不以索引代读。

影响复验包含真正新旅程的自然不同seed/事件路径、当前在途/完整重载不重抽及一次结算、主非主合法循环、四事件规则与迁移；不是只凭seed不同签完整分布。先M实际合法续档验证，再由R同最终候选完整核心与P2及边界复验。R10主125自然死亡/免费复活业务原件继续保留，未把其未执行的非主/81支路算通过。

## D09 / VL11：地图文字、原满级分支与预览背景

重新核对原 UIExploreMapView.CreateFixedBossCom 的 Name 赋值（782、792～800）、场景 TitleTextID，以及 UIExploreUpgradeLevelView 的 OnShow/IsMax/UpgradeBtn/MaxBtn 分支。区域1的101004场景308001解析为“霍尔山”，关卡“4.林间岔路”仍独立展示。目标原 DetailTitle 同时负责关卡详情，不能改名替代地图标题；VMBattleEntry 末尾追加 MapName SyncText，由相同场景值填充，正式Metadata生成器绑定唯一 MapName 节点，保既有字段顺序与引用。

等级页 PanelTitle 来自当前区域 NameTextID；UpgradeVisible/MaxVisible 由原 nextLevelCfg 是否存在决定。沿原按钮资源、几何、Controller和已满级点击提示；满级隐藏材料组与升级按钮，显示原灰色 MaxBtn。独立静态核查发现名为Grayscale的vendor材质实际引用普通shader，故产品自建 ExploreLevelGrayscale.mat，引用实际 Spine-SkeletonGraphic-Grayscale.shader（ENABLE_GRAYSCALE、_GrayPhase=1），启用straight-alpha/CanvasGroup输入；未改贴图、共享材质、升级成本、奖励或品质权重。原生作者 LoadPrefabContents 原位修订，保GUID及所有旧fileID； 最初reparent使用worldPositionStays=true，在隔离Canvas制作时把五控件scale折0，已由独立视频与逐fileID原生数据确认退回；D13改为显式保留Rect局部字段及原scale，正式验证Metadata，不手写YAML。

R180543 的 FirstDrop 实际打开即因借用缺Canvas的小地图抛异常。原 UIExploreMapView 为 Screen，UIExploreRewardPreviewView 为 Popup；UIManager.ShowView 315～391仅隐藏同 UIType 栈，地图保持背景。目标改 Capture(null)，previous 只用于所属地图存活校验；不为地图添加Canvas、不放宽共享借用校验。Level/Tips、Horn/Reward真实Popup父子借用保持。

圣所原 UIGraveyardUpgradeView.OnShow 37 把 CdSec 填入 hpLabel，源图却写“恢复生命值”；目标 Seconds 原已正确绑定10秒。批准本地规则仍为10秒/100%HP，仅把静态标题澄清为“复活耗时（秒）”。新增正式 CommonText TEXT_GRAVEYARD_REVIVE_TIME_CAPTION/92130303，UnityCLI Excel dry-run→insert→正式导表。旧CommonText末行935（906条业务记录）及1857条既有Language记录的所有列和值保持；外语列原为空。Native time-caption只改既有StatCaption，未触数字、药效、容量或复活事务。

实际包 MetadataInspector.OnInspectorGUI 通过原生 EditorWindow 创建真实自定义Editor并完成Repaint；UIBattleEntry、UIExploreLevel、Quality0三者语义绑定逐项相同。仅剔除该Inspector正常刷新、非权威的hash缓存，类型/名字/对象引用仍全比对。无效工具轮（委托类型、旧程序集、header未见body、JSON MonoBehaviour包装）原件保留；旧scope失配在第一项File.Copy即失败，原生资产逐文件审计无额外变化。该Editor验证不代替新候选M/R实际画面与交互签字。

原 MapCell 已通关分支按正式 ExploreArea.BossIDs 全部原Boss判断，复用既有 TEXT_EXPLORE_AREA_CLEARED。首区原/正式列表为12关，现有可打4关只是消费者子集，不能据4关判整区已通关。无额外通关写入或奖励。


## D13 / D14：原生局部坐标与已结算旧战报

R12/M等级独立看片确认普通操作组空白，当前五个原Rect的bounds退化。逐文档原件证明只有重挂时scale归0；其anchors/pivot/size/anchoredPosition仍与C11一致。RepairProjection和BuildLevel复用现有Rect作者SetParent(false)的局部机制，显式保上述字段；四控件恢复原one，CostItem沿原ExploreUpgradeLevelPage.UpgradeCostItem.scale=[.699999988,.699999988]及z1。窄原生保存270文档和全部旧fileID/GUID不变，只有五个localScale变化，不重建对象/Metadata/布局或改数值消费。

M191638的5.843s青色矩形随后正常灰色，当前2022.3.61f1 EditorSettings.asyncShaderCompilation为true；Unity本地UnityEditor.xml及官方AsynchronousShaderCompilation/ShaderUtil.CompilePass契约明确Editor未编译variant会用cyan dummy。这是与现象相符的Editor编译原因推断，不回写旧失败帧。作者只对产品灰度material的pass0调用CompilePass(material,0,true)，native回报IsPassCompiled=true；不关全局异步、不改运行UI或共享shader。后继真实首次显示和稳定灰度仍需录像复验。

R192528使用真实旧format3/rule2已结算lastFight，Prepare本身保持saved/typed不变，但正常GatheringReady使RecordAssembly为该旧attempt补入新assemblies。实际读原DungeonProxy.EnterGroupBattle/RecordProgress/ReconnectGroupBattle/FinishGroupBattles：既有战报恢复消费原battleIdx，不产生新入场响应；本地历史播放同样不能据展示就绪伪增集结计数。目标沿HomeVillageEntity.SettleFight原已存在lastFight/fightReceipts判重语义，提取纯查询HasFightReceipt；RecordAssembly在fixed/random分派前拒绝已结算attempt。BattleSystem.OnAssemblyReady遇已有结算直接结束登记分支，不因随机旧记录拒绝而关闭播放。新场次仍按原真实ready登记/原材料支付；旧战报不补assembly，不改lastFight、tasks、钱包、库存、HP或规则/格式，不重Resolve。原死亡/狩猎解算和普通战斗结算边界保持。需实跑旧四格式组合、fresh固定/随机实际集结/结算及任务/税不回退。


## C13-V01：世界地图原提示泡的横向边界

R202334原生037及独立媒体确认第二/第四大陆的“点击切换到最新地图”泡越过右屏。实际读原UIExploreBigMapAreaCom.SetData/ShowTipsBubble：该原泡仅ShowTips controller，不能假称其已有自动Fit。原UIArrowsBubble.RefreshPosition已有按视口Clamp的机制，目标UIExploreRewardPreview也沿原坐标投影+横向Clamp。此次产品必要边界适配沿这一路径，不重绘或缩字。

ExploreBigMapAreaView.Awake仅保留既有serialized unviewed引用的原anchoredPosition；每次父BigMapView.UpdateMounts完成真实world mount投影后，还原原位置，再用目标2022.3.61f1 RectTransformUtility.CalculateRelativeRectTransformBounds(root,child)的真实双Transform重载包围原泡全部子Rect，纠正仅超出actual overlay左右边界的x。y继续跟随原挂点与拖动，不把离屏地区的泡固定在屏边；每轮先还原避免累计漂移并支持视口变化。原文字/图片/箭头/20组件身份、所有native文件与VM绑定不改，不改区域状态/选择/计数/资源或业务时点。需四大陆连续原生拖拽、边界、宽高/安全区及独立像素复核，代码和编译不代显示签。

独立配置子签曾将tbadventureyield作为外部只读依赖单列，14起显式冻结同SHA原表；111/166/218仍不作为单次掉落，批准各1规则不改。此冻结范围澄清没有新增运行时消费者或奖励。
