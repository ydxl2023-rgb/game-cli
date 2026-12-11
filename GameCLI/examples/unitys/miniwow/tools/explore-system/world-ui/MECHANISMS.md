# 区域地图与事件表现来源、接口及制作

2026-12-10，MW-066 开发记录。此页记录实际定点源码/原表阅读及当前实现，不是独立验收签字；原始失败轮、原生结果与候选由主 Agent 和 R 分别留据。

## 已实际阅读的机制

|原来源/配置|输入、状态所有者和原提交/清理|目标机制及差异|核验项|
|---|---|---|---|
|`UIExploreBigMapView.InitStageMap/RefreshStageInfo/GetVisibleStages/SetMapDragRange/FocusCurrentArea/BuildFocusAnchors/BuildLockAreaRoot/UpdateClouds/OnHide`；`BigMapTouchController` 全部方法；`tbbattlestage` 4组、`tbbattlearea` 20行|LevelProxy拥有解锁/选区；UI只挂载WorldMap与areaCom。已解锁stage+当前stage+最高可见的下一stage；原WorldMap SpriteRenderer、uiTarget、bg.bounds、第三地区焦点、4单位边缘余量、0.015拖动、0.2×60平滑及云层-0.100000024视差。OnHide停止timer、取消加载、关闭挂载组件并释放相机与实例。|`ExploreEntity.ReadAreas/ReadStages`提供detach状态；`ExploreBigMapView`消费原83个节点/47张精灵及实际源UI挂点。UGUI使用本页私有RenderTexture/Camera与真实EventSystem拖动，关闭销毁自己的投影/世界实例，不切换Home相机。|4组/20地区、可见与锁定区分、焦点/拖动/云层、关开/切尺寸、原生GUID与实际点击。|
|`UIExploreBigMapAreaCom.ConstructFromXML/SetData/RefreshUnlockTime/OnClickArea`；原`BigMapAreaCom` State/ShowTips/ShowUnlockTime控制器|未解锁拒绝先显示时间后显示第一项通关前置；解锁地区区分当前、已通和其他。当前点击只返回小地图，不算新选择。|`ExploreBigMapAreaView`只投影；选择由typed UIRequest交`HomeVillageEntity.SelectExploreArea`事务。当前/重复无累计；通过`TaskProgressReported(CumulativeAdventureSelectArea,areaId)`报告绝对值。存档起点/北京时间日界属于2026-12-09本地批准规则，未冒称openServerZeroTime是本机原服值。|双门槛/重复/日界、当前与解锁集合不混同、原始状态装饰。|
|`UICloudView.OnShow/CreateEffect/Next`；原`e_tansuo_yun_1`|原`in_out`动画；1秒完全盖住时换地图，之后1.667秒关闭。|`UIExploreCloud`独立topmost Widget同一时序；业务选区先事务，再播放源云层。关闭/卸载由现UISystem loadingMap取消旧页面，不加页面代次。|实际源动画、盖住时旧页释放/新页打开、卸载及迟到不重开。|
|`UIExploreMapView.SelectedMap/InitLevelMap/InitHeroes/CreateHeroCom/CreateFixedBossCom/CreateRandomBossCom/RefreshDispatchList/SelectHero/OnHide`；原20区AreaBattleMap/AreaDetailScene/RewardPreview/FixedBossLocation及随机实例x/y|地图当前区与固定战斗ID分离；原RewardPreview前三项与完整预览入口不发奖励；原英雄列表按真实exploreSystem身份投影。固定及随机单独实例/来源定义；随机领取只在原status2。|既有`BattleSystem/UIBattleEntry/BattleMapRosterView`保留原小地图资源/动画路径，新增独立displayedArea；没有后继固定/品质消费者时明确不可操作，不借区1消费者冒充。地图按areaId过滤持久发现。原等级、号角继续现页。|跨区往返真实背景/英雄、预览材料Tier原表、后继边界及不误领奖。|
|原`ExploreSystem.ExploreHeroMovingState/ExecuteState/LeaveState`、`ExploreHero.DelayModify`和`CreateMovingPath`完整相关分支；`tbglobal.AdventureEventExecuteTime`/80条`tbadventureevent`|移动沿原曲线，地图速度15；详情卷动120px/s、三层0.2/0.6/1视差；完成执行后ApplyHP/Stamina/Exp/Lv/Report，再RequestHeroArrive。离开按当前点到mapOrigin距离/100，真实RemoveHero后通知Return/下一英雄。|派遣/曲线/截止/实际世界出入口由现ExploreEntity与Home承担。本UI只读phase/startedTicks/endTicks、真实英雄身份和冻结结果；不触发结算、不发奖励。不新增原无消费证据的ExploreProgress领奖或经验。|Moving不得替代Home到达、四类时间、单次结算、召回/换区/集结/退出。|
|`UIExploreEventCom.Show/Clear/LoadScene/LoadHero/InitEvent/RefreshEvent/TurnToMove/FinishEvent/LoadEventModelInMoveState/LoadEventModelInEventState/OnUpdate/RemoveLastEventObj`；`ModelObjCom`图形挂点(65,160)|Show先Clear，清timer/cts/图形和临时模型，再加载当前区Scene；不同进页时点通过剩余时间恢复。原hero FightModel，怪物由HuntingEffect.MonsterId→tbmonster.Model；草/矿hit→death，钓鱼fishing_1→0.867s fishing_2→6.067s fishing_3。狩猎hero jump，.06s后.4s靠近，烟团1.933s隐藏双方，再按冻结胜负显示HP、胜利dead effect+jump回位或失败death。|`ExploreEventDetailView`在原EventCom目标`MapMotion_EventCom`安装live私有场景+源SkeletonGraphic；不用三路副本。`ExploreHuntingSave.report/healthBefore/maxHealth/healthAfter/receiptId`由事务owner提供。原图形60/模型75的坐标换算与当前Canvas×1.5由原生作者落实，动态画面须R核证。|胜负/死亡/细伤归属、执行中重开、对象结束/重复同def/反馈释放及原动态。|
|`UIExploreMapView.InitLevelMap`725～743；`UIExploreRewardPreviewView`全部方法；`UICommonItem.Init/Show(int)/OnClick`、`UICommonItemBubble.Refresh`、`UIArrowsBubble.Show/RefreshPosition`|原缩略表min(3,配置数)，任意一项打开完整配置列表；CommonItem.Show(id)不显示数量，材料点击普通箭头泡显示原名称/说明/实际拥有数量，jump=false且operate=false。20区原配置均3项、Num均1。|`UIBattleEntry.ShowPreview/BattleMapRewardView`安全投影0～3缩略项和真实quality frame；`UIExploreRewardPreview`完整VList、`UIExplorePreviewItem`沿原154×157模板/.75列表缩放/32列间距/27行间距。泡由现村庄Count只读，typed request核该区配置与真实子Button。普通关闭、地图关闭、Home卸载均由现Widget所有权清理；不写奖励/库存/收据。|三图入口、完整顺序、0/1/2/3项配置显隐、Tier与quality独立、普通材料泡/库存、关闭与加载取消。|

## 当前框架与实际目标重载

- 已读目标 `UISystem.OpenWidget<T>(Action<T>,Transform)`、Type[]/Type/泛型CloseWidget及loadingMap移除路径。System用局部`System.Type[] widgets`数组重载关闭；调用前核激活/玩法归属，成功回调初始化Widget，Widget内部检查VM。System不持VM。
- 已读目标`UIResourceManager.BeginLoad/CompleteLoad/Unload`和`MetadataSyncFactory.SyncSprite`：路径会归一并合并等待者，cache命中会Ref；SyncSprite没有供业务订阅的成功事件。因此没有为“已查看”再额外Load一份资源。小地图只在实际序列化Image已显示配置路径对应原sprite、并且实际详情场景与target已创建时发一次typed `ReqExploreAreaViewed`，由System核当前区并交已有事务桥接。
- 目标 `CommonText.Get`实际只有`Get(int)`；动态句式采用`string.Format(CommonText.Get(id), args)`。首编译错误轮将误用多参数重载暴露，已按实际方法修正；不扩框架API。
- 正式Metadata生成器按Binding字段名查唯一目标。追加字段使用`regionLabelClick`与`mapBackground`匹配当前`RegionLabel`/`MapBackground`；保留原动画路径，不把节点重命名成按个人偏好的字段名。
- 当前VM属性由`Assets/WidgetGenerator.dll`的RoslynAnalyzer随正式编译生成；已核`WidgetGenerator~`中`[Generator] FileOutputBindingGenerator.Initialize/Execute`，没有单独CLI `vm`步骤。随后执行正式`widget-metadata`，不手写生成成员。新增原生标签`HeroLevelCaption/AreaHintCaption`避开父页VM `Title`的唯一节点匹配。
- 已核目标`SkeletonGraphic.cs`943的网格缩放：自动乘Canvas.referencePixelsPerUnit=100。因此原模型75×Canvas1.5须用1.125，烟团60对应.9；`UIUtils.ShowSpine`用原StageCamera.size=5得到156，再×1.5÷100，Cloud为2.34。既有`MiniwowChapterSetup`324也落实同一156换算；不使用近似尺寸。
- 锁区反馈沿`PlayerProxy.GetConditionDesc(PassedBoss)`的原SceneName+BattleName+“通关”，由正式`RequiredBossTextIDs`与同一FirstUnmet索引映射；模板只补“解锁”，不显示实现ID。`ExploreAreaTimeText`直接移植`UIUtils.FormatTime3`最高单位阈值和向上取整；点击时间门槛显示原“未到解锁时间”。日期业务仍只由Entity判断。
- 原SceneBG与ScenePanel同在(24,73)，BG模型另偏移Y=-130并乘60；私有相机top=203含73+130。死亡效果原Panel(493,220)投影到BG场景为(493/60,-90/60)，水面ModelObj挂点为(approach+65,200)，投影为((approach+65)/60,-70/60)，模型倍率75/60。水面/草矿完成后保留至下一walk移出，再立即销毁并清引用。
- 完整预览使用已核`SyncScrollRect`实际契约：prototype是Viewport直接子级IWidget，克隆进入独立content并Ref真实VM；不借另一列表框架。原地图是Screen，预览是Popup，故`GrowthPopupBackdrop.Capture(null)`一次截取背景，不借小地图Canvas；二次Invalidate不重拍，首次Capture拒绝则System关闭该预览。同类Popup父子借用仍沿Level/Tips及Horn/Reward既有机制。原始icon/frame路径是正式Excel完整Assets路径，编辑态作者直接读已导出bytes，不读运行时Config.Excel静态值。
- 普通材料泡沿同一rootCanvas视口换算，先拟合实际全屏dismiss层再求按钮上下沿/左右clamp，兼容现Widget布局父0尺寸。缩略图icon/frame引用已原生绑定3/3，`BattleMapRewardView`直接消费必需引用，不用null/长度兜底掩盖Inspector缺项。0/1/2项配置只显隐真实空位，不向不支持空地址的SyncSprite发送伪资源请求；非空项使用原配置quality frame，与Tier标签分开。
- development源码漂移check为stale（559文件、变化清单原件由主维护）；本次核对涉及的实际Widget/UIResource/UISystem契约并记录以上结论，没有直接刷新全局哈希基线，未声称全源码审阅。

## 原资源输入和制作入口

`prepare_sources.py`只读取原manifest/type tree/FGUI包，输出`source-inputs.json`、补回原透明padding的`ui-assets/`；`prepare_scenes.py`用原房间包及真实PPtr依赖输出`scene-inputs.json`和42+原纹理网格输入。它们不写Unity Assets、meta或生成代码。

本地缺的地图3～13及20狩猎怪物、云/草/矿/烟团、水面依原同版`DefaultPackage_106.202611191278.bytes`恢复，复用`tools/prebattle-fidelity/recover-assets.py`。urllib的TLS失败保留；curl成功后仍逐包按原manifest核MD5/CRC/size，再用UnityPy导出。精确来源和hash在`recovery/research/downloaded-bundles/*.provenance.json`，不调用原作业务线上服务。

原生制作集中由主Agent独占Unity执行现`MiniwowBattleSceneSetup`请求队列：

- `explore-map-details-plan/native`：首次导入正式地图/场景/模型并绑定当前小地图。首轮原生资产导入后在错误假设的`EventCom`目标处失败；原件保留，不能当作整轮成功。
- `explore-map-rebind-plan/native`：修正为当前真实`MapMotion_EventCom`后，dry核必需目标和已导入模型；仅重绑小地图，不重导未变依赖。
- `explore-map-geometry-plan/native`：candidate01 D01退回后的窄制作，只将现详情Rect复用同父旧`AreaLandscape`的anchor/pivot/尺寸/位置/尺度；不删详情子树、不改动作/Metadata/预览或重导模型。旧`MapMotion_EventCom`是1080×2400动画包络，统一适配的负pivot保留包络矩形，不是原EventCom内容原点。此前默认将新详情放包络top-left零点，造成heroY=2400−(73+200)×1.5=1990.5；R独立原生截图及screen corners已证其裁出1920视口，不能以scene/RT存在签可见。
- `explore-bigmap-plan/native`：原生重建WorldMap及Cloud两个Widget；之后必须正式VM/Metadata dry/apply/validate。
- `explore-supplement-plan/native`：原图source/padded双SHA校验、保现GUID，仅导缺图并绑定16个准确发现图、7位实际hero外观；首次报告目录缺失失败与后继成功原件由M保留，后已补CreateDirectory。
- `explore-preview-plan/native`：只作者原完整预览Popup/材料泡和既有小地图三按钮/三框；先验证正式Area/Catalog bytes、源包/解码器/9原图SHA、20区全部实际icon/frame与目标节点。Metadata为父页11、列表项4、小地图36。首次dry因误读未初始化的Runtime Config失败，root串行工具未中断又执行native的无效顺序轮亦保留；后续必须dry成功再单独native。
- `explore-map-rebind-plan`现在逐类别验证31个实际模型的必要动作，报告原生路径/GUID/required/available，不重复导入依赖；英雄walk/jump/death/collect/mining/fishing_1～3，20怪battle_idle，草矿idle/hit/death，烟animation，云in_out。`map-animation-preflight01.json`实际通过不等于动态签收。
- `explore-preview-inspect`只读输出真实列表项Metadata className/classGuid/全部4字段与引用。现正式CLI的`--validate-existing`忽略objectPath、只看prefab根，相关无效工具轮由M保留；不能把根验证冒称子项验证，也未为此修改框架。
- `explore-selection-plan/native`只导入原`e_ui_tansuoditu_1`及3纹理/材料，给已存在BigMap的20个原selectEffect图形原点挂载，复用本页已有私有相机；不重建整页/47张精灵或Metadata。原bundle按同版manifest核size/MD5/CRC，4个依赖包及源图按SHA核验。两可见材质同原UberParticleShader PPtr/keywords，已实际读program1的纹理×AddColor×顶点色、MaskPower与alpha公式并复用既有RecoveredOpeningParticle简单分支。技术适配明确记录在`selection-semantics.json`：UI层序移到所有WorldMap sprite之上且保相对序；原单位祖先缩放转为一个私有相机统一倍率；RenderTexture保目标alpha以对应原屏幕覆盖的RGB结果。特效随当前区显示，随本页世界实例销毁，不新增加载器/摄像机/经济或保存状态。

正式产物归`Assets/Data/Widgets/Explore/{Maps,Scenes,Models,WorldMap,Images}`，通用物品/货币图归既有`Common/Icons`。旧小地图GUID、Metadata原字段顺序、MapEntrance既有Transform路径保持。原生脚本全部通过AssetDatabase/PrefabUtility保存；没有手写YAML或meta。

## 尚未独立签收

详情、大地图/Cloud和完整预览已由M原生安装并作正式Metadata/实际编译；最终选择特效与后续同候选仍须R复核。连续同def事件身份重置、采集物与水面结束后移出、原烟团与人物/模型位置比例、层视差连续、胜负HP反馈、死亡反馈跨下一walk保留再移出及原提示泡是动态核验项；开发静态阅读与输入hash不能代替R的实跑、视频scan/inspect或三类签字。首次原生失败/编译失败属于保留开发历史，最终范围由同候选完整验收决定。

early03保留确定产品失败：实际127由狩猎切钓鱼时，旧怪物Destroy仅在帧末销毁，而LoadEvent未先置null，同帧将它当作新非狩猎对象播idle，异常中止同步调度。原UIExploreEventCom新分支先eventObj=null；目标已按此清eventModel/smoke/death/water引用，不加缺动画fallback。elapsed/remaining另修为浮点分母，保留.06/.4/.867等原秒级分支。修复后仍须新候选真实回放，early03不计任何完整闭环通过。

candidate01 D01原件见`tools/explore-system/acceptance/CANDIDATE01-DEFECTS-R.md`及`20261210-133242-party-explore-early/actual-detail-geometry.json`。原EventCom在720×1560的y922，Bottom_Bottom使可见下沿高度恒为638（428设计高允许overflow Visible）；现有`MiniwowBattleMapSetup.PreviewSourceLandscape`及`map-source-projection.json`早已完整使用此机制。修复复用旧AreaLandscape的1080×957内容框，1920/2160/2340/2400均按原底边关系落在bottom0..top957，英雄足点预期547.5。RT以实际Rect高宽按同一720源倍率求高638；相机沿旧公式X=(360−24)/60=5.6、Y=(73−(−130)−638/2)/60=−1.933333、半高638/120=5.316667，保持源top203与横向60像素/世界单位，尺寸变化时释放旧RT并重建。静态算术核对不是新候选可见性签字，须R重核四事件、选人及四档/安全区/尺寸往返。T01独立截图已证明是旧录像采集链异常，不修改产品文字、PNG或Shader掩盖它。

M窄跑`20261210-134344-party-explore-early`与独立visual-r02继续确认：主体/水面/怪物/烟团实际在不同时间可见，不能凭一张狩猎遮挡帧判整片缺模型，也不据此猜倍率。确定的血条错误是Slider把已有Fill改为stretch anchors但保留其原sizeDelta：HpBar94×37与内bar94×15经1.5后，Fill错误扩大到(94+94)×1.5=282、(37+15)×1.5=78。`RepairHealthBarFill`在原bar位置建141×22.5 FillArea，原Fill对象原地改挂并清offset/sizeDelta，再重设slider.fillRect刷新其容器缓存；根/Backing/脚下位置(151,202)、模型1.125倍率和原Sprite不变。窄geometry入口和完整InstallSmallMap均应用该机制，并把既有ExploreResting排到SceneBG之后，保原SceneBG/ScenePanel先、回城板/文字后的层序；不重建列表Metadata或业务对象。新候选仍须实际网格/Renderer、screen rect及动态复验，未用本段自签。

D07原云输入与时钟按总MECHANISMS及cloud-render-source-contract.json单列：原自定义材质的0并非目标同Shader输入证明；目标UI Shader的Straight Alpha分支只在云专用材质启用，源RGBA/图集/骨骼及其GUID保持。窄作者explore-cloud-presentation-plan/native只同SkeletonGraphic的材质与UnscaledTime；原1秒覆盖换图及1.667秒揭开阈值不变，需原像素与同帧时钟及独立scan→inspect复验。

C13-V01后续：原TipsBubble仍随各uiTarget挂点显示，仅在UpdateMounts后按实际overlay包围框横向Fit，恢复原AP后算本轮纠偏，纵向不锁屏、文字图片不缩放。原泡无自带Fit，参照原UIArrowsBubble及现RewardPreview视口Clamp做产品边界适配；source references与目标双Transform重载已实际读，待新片独立签。
