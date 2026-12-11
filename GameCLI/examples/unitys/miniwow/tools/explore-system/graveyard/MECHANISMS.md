# 灵魂圣所 60005：原机制到显式依赖

## D15：世界行为泡投影坐标

R215001在真实125死亡后phase2观察到灵魂位于画内、行为泡Back/Progress/Icon全部在右屏外。原 `UIHeroBehaviorBubble.SetStatus/SetTime/OnUpdate` 仅投影真实状态与原截止；父 `UIMountCom.OnUpdate` 取真实root+offset，经 `UIUtils.GetUIPos` 的WorldToScreenPoint及GRoot.GlobalToLocal统一坐标，再写xy。不能把原根坐标机械当作UGUI anchoredPosition。

当前原生作者 `MiniwowExploreLevelSetup.Full/Rect` 保留父pivot(0,1)，`MiniwowGraveyardSetup` 的原泡anchor/pivot(.5,.5)。`HomeGraveyardWorldView.Present` 原先把ScreenPointToLocalPointInRectangle相对父pivot的结果直接写anchoredPosition，相差半父尺寸；1080×1920固定多出(540,-960)，R真实frame602泡Back为x1081.61377..1170.11377。D15窄修使用目标Unity2022.3.61f1同RectTransformUtility的ScreenPointToWorldPointInRectangle(RectTransform,Vector2,Camera,out Vector3)，保实际父Rect平面及overlay/null或canvas.worldCamera选择，将结果写bubble.transform.position。原泡锚点、原艺术、父pivot与场景资源不改，不添加钳位、每帧额外状态或框架。

该重载实际本地UnityEngine.UIModule.xml及development的TMP_TextSelector_A.LateUpdate已经核对；重新执行559源漂移检查仍stale，未刷新基线。参考工程该示例亦在漂移清单内，本次只核该投影调用及真实签名，不据此宣称全工程已审。产品差异仅FGUI到UGUI的坐标转换，死亡/到达/phase/deadline/10秒/81金币/存档与收据均不变；R14原失败录像/GPU/几何保留。新候选须实际同帧核投影点与泡pivot重合，并独立复验正常10秒动态、代表尺寸及清理；编译不代可见签收。

本轮 MW-066 的明确死亡恢复子交付；当前为开发输入，尚未独立签收。遵循 [完整探索计划](../../development-tasks/NEXT-EXPLORE-SYSTEM-PLAN.md)、共享 development-rules、development 源码学习及原作风格基准。已实际执行漂移检查，559 索引仍 stale；没有刷新基线。以下结论核自本轮实际方法与行，不冒称全项目逐行审阅。

|实际原方法/配置|原输入、所有者、提交点与清理|当前机制和实现|独立验收|
|---|---|---|---|
|BuildingHeroAI.SelectAction/ForceGather/GotoBuyEquipment；BuildingHeroStateGotoRebirth.Check/OnEnter、Rebirth.Check/OnEnter|IsDead 优先；普通倍率1，集结3/购装3.5各自有真实调用。真实到GraveyardPoint后才EnterGraveyard；登录恢复已在复活者不重复请求|GraveyardEntity发GoingToGraveyard意图，HomeGraveyardRuntime用原ActorEntity/CalculateActorRoute/FollowRoute；到最后角且Waiting才发带attachment/visit/hero/phase的到达，System核Ready实际附件，再Snapshot/Commit进入Waiting。未以Moving或按钮认定到达|真正原点/实际位移/失败/迟到拒绝；死亡不能治疗或用餐；竞争动作不得抢Leaving|
|GraveyardProxy.EnterGraveyard/RequestStartRevive/OnStartReviveResponse/OnReviveFinished/AfterRequestData/OnDispose/OnDeployHero/OnGatherHero|重复等待/复活拒绝；原容量占用、队列、start/end、消息驱动；关闭Proxy停止Timer，重新进入读status.nextTime；原临时Group可越容量，部署移除未部署者|显式GraveyardSave嵌村庄唯一事务；原形队列顺序与本级容量，真实到达后才能开始Reviving；UTC deadline跨关页/停用/重启。当前产品没有原临时Group，不能把固定battle部署槽当该例外；没有另外造AI/Timer框架|10..19名额、等待与释放、关页/重启原deadline；原Group和当前部署边界分别声明，容量夹具不称自然阵容|
|tbbuilding60005、feature1041、tbbuildinglevel60005001..10、tbglobal.CoinsId/ReviveSpeedUpCost、UIGraveyardItem.OnClickSpeedUpBtn|60101手领开放，建造金币1100；十级CdSec10/PeopleNum10..19/HP100，原Target级费用/条件；加速实际ItemProxy.GoldId即70001×81|BuildingEntity沿原费用/条件；HomeGraveyardSetting由Excel正式导出。普通10秒免费、100%当前实际最大HP；加速扣玩家金币/完成/永久visit receipt同事务，截止已到免费完成，重复不扣。HP100解释为满实际HP属于本轮用户明确批准本地规则，不称恢复了原服务器算法|建造/十级链/不足/陈旧/满级；10秒免费/81玩家金币/不足/重复/截止竞态；本人币/钻不变|
|BuildingHero EnterGraveyard/HeroReviveStart/HeroReviveFinish；UIHeroBehaviorBubble.SetStatus/SetTime/SetProgress|入队即到原RebirthPoints随机子点+半径1.5偏移；复活status controller索引2，结束回GraveyardPoint+原building entrance偏移、FinishState、SelectAction、DisposeBehaviorBubble|HomeGraveyardWorldView序列化原点和原HeroBehaviorBubble页；World只读真实visit时钟，满血提交后Leaving出场确认Complete才让下一动作接管；视图卸载只释放实例。原controller索引2实际pageId1：progress hub_bg_17_0、前景hub_bg_17_3，不凭资源后缀推断|原泡/位置/结束反馈与HP收据互证，0不被Math.Max(1)复活；出场恢复后再探索|
|BuildingHero.RefreshHeroDeadEffect|原Renderer MaterialPropertyBlock _Ghost按IsDead设置；不是death动画|目标原Spine Shader无_Ghost，已从同版Spine/Skeleton compiled shader的Normal m_BlobIndex=1解出完整GLSL；精确灰度/颜色/alpha/Glitter运算在SourceSanctuarySkeleton重现。HomeGraveyardGhost Awake创建native block，按实际HP设置_Ghost，Spine.CustomMaterialOverride只持有本hero临时克隆，Clear/OnDisable逐项移除/Destroy，不改共享Material或全局Shader|原material GhostColor=(1,1,1,1)是灰度且不降alpha；需R在真实死亡/复活前后核像素、原阴影及override/临时Material清理，不以Shader编译或绑定通过替代可见验证|
|UIGraveyardMainView/Item/UpgradeView，原Graveyard FUI；BuildingGameMode.rebirthCameraFocus|Main页真实列表、进度/免费队列、金币不足灰态、返回/Info；升级后原时间与容量增量；原camera=(14.07018,68.82918,64.13335,120)，verticalRange(0,100)，关页FocusPlayer|UIWidget/私有VM/强类型Invalidate，Entity绝不由UI复活。原列表padding循环动态读取numItems，空表实际10占位，不擅称固定20活槽。主HomeSceneCamera沿原Focus转换绑定。原静态截图/0.8shade复用GrowthPopupBackdrop，Close/OnDisable配对释放|原页面/实际点击/动态列表/Info/升级结果/关开，1080端点安全区与中间几何；相机和原泡分别签|

完整原十级行、方法SHA与原FUI见 [source-evidence.json](source-evidence.json)；原布局/68个精确原Sprite及padding/scale9、碰撞体来源见 [ui-source.json](ui-source.json)。Collider源601/2190的中心(-1.02,0,-.45)、尺寸(6,2.29,6)，复用现HomeNpcSelection胶囊/有向框机制，不自行设半径。

本地原目录缺Graveyard包；已按同版`DefaultPackage_106.202611191278.bytes`定位并下载`assets_data_ui_atlas_graveyard_71dd2af06c9b5628a88b39c8f652a31f.bundle`，5807bytes，MD5/CRC/size均由既有recover-assets工具核。只恢复公开静态资源，没有调用原作线上业务。隔离recovery缓存不作为Unity资产或独立签字。

原60005 InitialModelPath与十级ModelPath全部空；原BuildingGameMode.CreateBuildingModels读取该路径后调用SwitchModel，后者1055起对空路径直接返回。原场景Graveyard_60005/Model也无渲染子物件。按原场景引用保留，不凭空造墓地模型。原生作者应记录原点/子点/Collider/模型原样与GUID，实际建造消耗/level和原入口状态分别验证。

业务取消/清理边界：普通关页保留复活；系统卸载停止当前clock并经HomeRuntime释放本attachment路线/气泡，已开始deadline和收据不清。重进从原阶段重建表现；World actual arrival须通过当前Ready runtime的attachment校验。当前产品所有实际拥有英雄均有持久世界身份，换固定编队不代表原Hero.Deployed=false，不机械取消合法死亡恢复。


## 原着色证据与恢复边界

[extract_ghost.py](extract_ghost.py)仅读取同版原提取物，LZ4解压后遵循原Normal pass引用的program1；[source-ghost/index.json](source-ghost/index.json)含源Shader/hero_20025 Material SHA、真实外部Shader PPtr、原render state/属性和目标路径，[program-1.glsl](source-ghost/program-1.glsl)保留2634字节原程序，SHA256 `2ca6c2b35e0ea357cf7485bc05b4d93fe4644c008c2ccd710743c83fc12c65e5`。没有把其它Room/Uber unlit或近似透明染色当作Ghost。

Normal原式先`texel * vertexColor`，以`(0.298999995,0.587000012,0.114)`点积求灰度，再两阶段按_Ghost混合原色、_GhostColor及其alpha，末尾按_Glitter混合；目标保留原赋值顺序的half边界和raw顶点色。只使用该真实无keyword Normal变体；既有Spine Caster pass维持原alpha-cutoff阴影机制，不冒称恢复了与本子需求无关的Outline变体。原Material默认GhostColor白且alpha1，_Ghost=1呈灰色，不是半透明蓝色。

原生作者按VillageSetting.ActorID和RecruitHero.ActorID明确映射真实英雄与HomeActorBinding.shape，七个renderer引用显式序列化；没有把场景玩家实例ID4当ActorConfig主键。UI入口由HomeScene.IsPlayerAtGraveyard读取已绑定的player/playerConfig，Widget只映射屏幕锚点与显示资格。

## 原页面与真实持有关系

`prepare_art.py`读取GComponent instance段4（子属性）、GLabel/GButton段6（真实icon/title），补齐Function_13、Function_14、common_button_10等实际原图。68张都按原atlas矩形、upright方向、offset、原始size补回透明边；没有新画资源。已有Sprite字节一致时保留GUID与导入器，不重复重设。

原UIBuildingPanel.Refresh的GoldLabel显示下一级费用，非玩家余额；余额保留在原Main资源栏。足额使用原enough默认`#FFF5E4`，不足使用原`#FD2B2B`；加速不足使用原`#B00000`。Title/英雄identity沿原autoSize Both允许水平扩展。主页面panel按原bottom关系落入1080×1920/width-match安全区；没有整体压扁1560高原页面。结果/说明沿既有GrowthPopupBackdrop静态截图+0.8shade，关闭释放Texture。

列表的prototype是Viewport的直接子级IWidget，content由原SyncScrollRect创建/绑定动态row；ordinary Close走Unref真实解除各row，并由框架Complete/Destroy关闭，不以Deactive冒称清理。VM只有实际投影与输入意图，不保deadline、费用收据、恢复结果。无原服务器CombatPower运行时，用实际姓名/HP/maxHP显示并明确是产品差异；不造战力。

原UIGraveyardMainView.OnShow使用StayResources并只HideMainUIBubble。UIMainView408..412只隐藏EntranceBubbleLayer，而BuildingHero732..744行为泡挂GetBubbleLayer（509..517），两层不同。HomeSystem统一facilityPages决定输入/主控/世界覆盖；仅灵魂圣所主页面仍许可原复活行为层。入口泡跟随AcceptsInput被覆盖。加载失败和正常关闭均恢复真实旧zoom/player follow。

## 本轮失败与修复追踪

- 原生入口第一次ReadText把LanguageConfig.data[id]标量当对象，失败原件`graveyard-entry-native01.json`；实读正式CommonText对象/Language标量后修正，窄重试成功。
- early01真实启动UI入口把player实例4作ActorConfig主键，Console原件保留；改为场景已绑定playerConfig的IsPlayerAtGraveyard，未加猜测ID或fallback。
- 首次Ghost native author实际出现七次MaterialPropertyBlock构造异常，`console-development09.json`保留；移到Awake，compile10/console10实际无错误，再world-native03实际绑定成功。
- source/code04成员排序失败原件由集成保留，未改规则；Mono私有Awake/OnDisable归private段，源规则检查需在最终冻结重新执行。

以上是开发定位和修复证据，不是独立验收通过。当前原生安装、Metadata或Console零错不证明实际死亡流程、视觉、金币竞态、保存恢复已经独立签收。


## D02：页面根坐标退回与最小修复

独立R对candidate04（8074文件，manifest `6edcb2a1ad6e3ada7d46a4c52f17967745d3b7ddf844fdd55f159599bd090e6a`）正式退回D02：主页面标题/Repair/Info落在1080×1920右上屏外。见`acceptance/CANDIDATE04-SANCTUARY-DEFECT-R.md`。另T03是验收工具把VM字段RepairClick当作原生节点名，原生节点真实名Repair；T03不能抵消独立窗口录像与同帧几何证明的D02。

原FGUI的GraveyardMainPage设计720×1560，BuildingPanel为720×1123，page child panel的Width/Bottom_Bottom关系；BuildingPanel内title(16,90)、upgrade(555,77)、back(1,1003)，Main的info(638,614)、heroList(32,677)见实际`ui-source.json`。原UIManager.SetAdaptiveCom681起明确SetXY(0,0)、SetSize(ceil(Screen/scaleFactor))；设计尺寸不代表页面根可以没有实际视口。

本轮重新读强制规范、graveyard开发/验收技能、source study各相关章，执行漂移检查仍stale，未刷新baseline；实际读UISystem.CreateWidget两个重载、正式UnityCLI UGUI作者BuildPrefab、ViewportSafeArea、HomePopupFit、GrowthPopupBackdrop.FitViewport和原FGUI root/relations。

当前缺陷来自作者给四个页面自建standalone Canvas/Scaler/Raycaster。保存时Canvas驱动页根为anchorMin=anchorMax0/size0；挂入系统layer后该页Canvas变nested，不再替原根恢复视口。UISystem.CreateWidget两重载在SetParent后只重置offset、scale和localPosition，不改anchors。14:35:44保护诊断实际PageRoots确认dialog是全屏rect[-540,-960,1080,1920]/screen[0,0]..[1080,1920]，但UIGraveyard根0×0、原点在(540,960)。据真实父级计算：Repair中心(1467.9,2479.2)、Info(1530,2343.75)、Close(606.75,1086)，与R逐值一致；不是依靠截图猜测偏移，也没有把App.unity保存的layer尺寸0冒称运行层0。

最小修复沿正式`UnityCliWebVisualUguiPrefabService.BuildPrefab426..462`：Widget普通RectTransform根Stretch，pivot(.5,.5)、offset0、scale1，继承系统实际layer Canvas/Scaler/GraphicRaycaster。background/dialog/topmost各自有实际raycaster；Entry点击继续由background层拾取。Info/Upgrade均Capture(null)，既有GrowthPopupBackdrop只对非空previous要求自己的Canvas/Raycaster，故不产生该依赖冲突。场景WorldView.canvas是PlayerInputCanvas，与页面移除Canvas无关。

作者新增独立scope `layout`：先dry-run记录五个现有资产根/Guid/Metadata数；正式应用只对Entry/Main/Upgrade/Info移除各自根Canvas/Scaler/Raycaster并规范根Rect，保持全部子Transform实例、Metadata序列化及VM字段。Hero原型root979.5×241.5不改。不重新BuildPages，不逐个移动Repair，不新增每帧位置补丁，不缩放整页。完整初建作者同时改为同一普通根机制，避免以后重制重新引入缺陷。

修后在实际1080×1920全屏layer，原主页面子坐标应仅去掉错误(540,960)父偏移：Repair(927.9,1519.2)、Info(990,1383.75)、Title[24,1476]..[306,1549.5]、Close(66.75,126)。以上为可核目标；真实跨层最上层射线、建造/Info/升级/Close、1080×1920和1080×2400及中间高度/安全区，须由主集成受保护开发运行与新候选独立R重新取得。窄修/Metadata通过本身不签这些运行项。


## 说明背景实例尺寸及静态截图适配边界

重新实读原CommonInfoPage.panel：模板sourceSize677×730，但实际instance size677×812。CommonPopupMiddle.n0在模板内为677×730，带Width14/Height15关系，故原实例化后背景随到677×812；n2/title仅Center_Center3、Top_Top7，实例宽度仍677且顶部不变，不随新增高度乱移。原ContentBacking(112,449,495×617)、content(132,463,466×590)、Close(320,1164,80×85)保持原页面位置。

原生作者漏应用n0的实例Height关系，导致OriginalCommonPopup1015.5×1218而PopupBacking仅1015.5×1095。本次完整BuildInformation直接复用panel.rect.size；scope=layout在现有Info根下仅将该同一PopupBacking.sizeDelta设为父实例rect.size。保原锚点、anchoredPosition、pivot、九宫格Image/Sprite、子Transform、Metadata和所有其它内容位置；Entry/Main/Upgrade/Hero不新增业务变化。窄plan的informationBacking记录sourceRelations14/15、sizeBefore、expectedSize、spritePath、imageType及原锚点/位置；native额外给sizeAfter和anchoredPositionAfter，仍核childrenRetained/metadataRetained。不得用重建整页补这一背景高度。

此前只读消息曾把原`SetBlurBG`的`(FillType)4`误释为NoBorder，现明确更正：本地固定公开参考`research/ui-adaptation/FieldTypes.public-798fc47e.cs.txt:62`中4=ScaleFree，5=ScaleNoBorder；`tools/first-battle/fidelity/exact/GLoader.reference.cs.txt:595..665`也区分独立sx/sy与NoBorder统一max比例。该公开参考属于辅助证据，不冒称已恢复原包定制枚举的全部方法体。原UIManager.SetBlurBG实际明确设置fill4、水平/垂直居中；BlurPage只在开页捕静态帧，未核得持页改尺寸时重拍的业务调用。

主集成145329实际记录：保持Upgrade打开1920→2400，页面根/SafeArea均2400，只有GrowthSnapshot/CloseClick仍1920、上下各留240；该项属于共享GrowthPopupBackdrop只在Capture时Fit一次，与Info n0背景实例高度缺失是两个独立问题。共享helper由主集成修复，墓地作者不改它。将旧surface保持比例center-cover裁切到变化视口、遮罩随真实rootCanvas铺满，是本轮明确授权的目标技术适配差异，不能称为原fill4的NoBorder机制；不重拍、不伸缩旧图、不缩放SourceCanvas、不重结算建造/恢复事务。UV纵向翻转沿现RenderTexture平台处理保留。
