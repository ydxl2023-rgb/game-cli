# MW-026 第二章实施记录

最终状态：candidate04独立29/29通过。此前B01视频阻塞在用户保持Unity前台后恢复；同一真正新档自然完成首章18+第二章5到60321，含付费原片、中断恢复及两章经济核账。产品与影片未作替代性改动，原用户存档恢复、5691文件无漂移、Console0、Unity Stop。最新交付与独立证据见DELIVERY.md及acceptance/candidate04，以下过程与当时未完成状态保留为历史。

## 参考视频补证后的修复候选（尚未签收）

2026-12-03 用户提供原视频5:10–7:00。原候选01冻结保留；H01已按新增证据撤回，不能沿用其历史通过。

- 已复核`UIHeroCallingView.OnShow/DoLooping/OnHide`、`HeroProxy.RequestCallHero`、`UIHeroCallMainView.OnShow/Refresh`、`UIUtils.ShowUIEffect`。沿用先保存结果、再纯表现揭示；18步五次方加速、含落点的二次方减速、1/1/3秒结果光效。点击背景仅揭示既存结果，不确认、不再扣费。
- 沿用目标`UISystem.NotifyOpenWidget`先Active后完成回调、`UIWidget.Ref/Unref`及已有`RecruitWhistleView` isolated Camera/RenderTexture。新`RecruitCallingView`仅拥有原特效实例和播放时序，关闭释放资源；Invalidate不启动动画。阶段入口由成功事务后的显式PlayCalling调用，重进pending直接结果。
- 原StageCamera size5、UIUtils 1560高换算得到156PPU，产品1.5设计比例得到234PPU；证据为`tools/first-battle/fidelity/acceptance/independent-final19-native-presentation/original-stage-camera-objects-reproduced.json`。六特效同版manifest及下载校验见`research/chapter-two-original/calling/bundle-downloads.json`。
- 首次special隐藏倍数/刷新；现有HomeFacilityPresentationChanged增加可选hideMainUI（默认false，旧调用不变），仅常规招募主页面请求隐藏HUD和60004镜头，复用Home.ShowFacility/FocusFacility；关闭恢复。取消用于遮挡HUD的实色背景。任务栏复用既有任务实体、TEXT_OPENING_TASK格式与FGUI TaskCom原图。
- 已重新执行development源码漂移检查，仍stale；本轮相关Widget/UISystem与当前实际源码一致，无刷新共享哈希基线。
- 正常重启Unity后付费视频仍停帧。隔离新建播放器的clip/url×APIOnly/RenderTexture、开场片和Library重编码副本均Prepare成功但未started；排除已测播放方式作为直接修复。未替换产品视频，未伪造完成。B01仍未通过。

最终Calling原atlas裁剪通过独立补证补透明边，仅用于Calling新资产；Fill=None保留原画布尺寸、0.7以loader中心缩放及原center/bottom偏移。两独立透明层分别绘制品质背光与前方移动灯；结束、跳过及中断均释放相机/纹理/原粒子。主页面任务复用实际TaskEntity与源TaskCom完成底图/原勾选，未新增任务业务。最终三路径自测均通过（`173426-calling-normal`/`173453-calling-skip`/`173507-calling-interrupt`），对应当前5682文件候选02交独立复验；当前SHA及边界见HANDOFF。

独立验收对02确认R02（同名不同PathID原网格覆盖），先退回开发再修复。collector增加opt-in的mesh身份路径，既有调用默认不变；本六特效按两个原PathID独立导出并原生保存引用，实际kuosan绑定负PathID，SHA与原研究OBJ相同。`verify_mesh_identity.py`及final03保留准确源字节、两个独立目标及实际prefab字段证据；`175123-calling-normal`真实完整表现通过。候选03为5691文件，当前SHA见HANDOFF，未改变C#业务或配置。

独立03适配检查退回R03/R04：返回箭头跨出底边、长屏固定高度背景与底栏断开。04仅修改布局输入与原生制作端：返回箭头保留原比例和底距，footer贴底；`StretchVertical`用RectTransform上下锚点保持1920基准，背景顶部随内容、底部随footer伸展。未增加按分辨率分支或实色遮挡。04冻结SHA为`38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653`。

用户随后明确适配以锚点/伸缩/主要位置及交互正确为准，不逐分辨率对像素细调。已写入产品Skill、`research/ui-adaptation/ACCEPTANCE-RULES.md`、制作流程与确认台账P14。04独立复验按差异复用03的Calling时序/恢复/边界，端点含safe作代表性实图/真实点击，中间高度快速几何；当前完整自然第二章至60321、首章普通对话、免费英雄及设施关开均由独立验收者回报通过。全部原始证据保留，终检5691文件无漂移、Console0、typed/native原档恢复。总体B01仍incomplete，未将MW-026标done。

2026-12-03。用户已授权依照PLAN完成第二章并持续推进至独立验收；禁止实施MW-027、提交、推送及发布。本文记录进行中的实施，不是完成声明。

## 工程与机制

- UI Studio绑定已verified：projectId `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`，unityProjectId `83c29c9f-21c1-4597-9691-6707ca146fa7`，返回工程为`examples/unitys/miniwow/client`。写入前已核对GameCLIProject.json两项一致。
- 原用户当前原生存档已重新捕获，保护记录位于`client/Library/GameCLI/ChapterTwo/active-protection.json`。不沿用首章历史账号备份覆盖当前用户。
- 已读共享规范、Miniwow规范及运行时约定、development配置/系统/框架研究与相关Entity/Widget/Extension/Battle开发Skill。UnityCLI操作采用目标包自带`LocalPackages/com.oathx.unitycli/unity-cli/SKILL.md`。
- 本轮漂移结果仍stale，保存在`source-drift-development.json`。没有刷新共享基线，不声称全量源码审计。当前所用development配置/系统职责结论与目标实际调用核对一致；不会复制历史医院Home职责或直接System引用。
- 目标XEntityManager.QueryEntity抛出缺失实体异常；使用时先接收局部变量。UISystem.OpenWidget完成回调才代表加载结果，TryGetWidget查询打开栈，CloseWidget(Type[])负责已有取消路径；不另建页面加载器或第二套取消代次。UIWidget.Bind/VM/Metadata沿用既有机制。

## 参考方法 → 沿用机制 → 产品差异

|参考与目标|沿用机制|必要差异或证据边界|
|---|---|---|
|BuildingGameMode.TriggerEnterBuilding、BuildingProxy.RequestReceiveBuildingGold/OnReceiveBuildingGoldNotice → HomeVillageRuntime/HospitalSystem/HomeVillageEntity|实际进入建筑范围后收取待收收入；先提交业务，再通知任务|没有原服响应；用现有村庄候选快照/Commit原子保存金币、收入与领取次数；不新增每秒产金|
|ConsumableProxy.OnStartUseConsumable/GetGoodPrice → 既有HeroEntity.BeginTreatment|英雄付服务费进入医院账本|沿用首章已有实际本地服务，不重复收费，不把既有50用例当固定领取奖励|
|StoryManager.Story4、UIHornAnimationView.PlayStage2/3|60218使用3029对话，type2哨子idle→sui，无首章视频|原素材e_ui_shaozi_1此前未提取。用户要求继续获取原作资源，未批准静态图替代。首章已耗83010的本地差异需明确兼容，不再次假扣|
|StoryManager.Story5、UIHeroCallMainView.OnClickFirstCallBtn、HeroProxy.RequestCallHero|3033对话后进入原三候选招募页面，业务结果先于表现|原表HeroCallFirst.Pool=[143,127,139]、DrawHero=139；HeroCallBase.NeedItem=81001/NeedNum=1。仅据此实施首次常规招募，缺失服务端抽取实现不冒称已恢复通用概率/保底|
|HeroProxy.GroupMatchRequest、UIBossListView集结请求 → BattleEntry既有机制|按所选battleId提交有效集结，真实英雄集合与路由贯穿|101002只到有效集结，不执行其通关、战斗奖励或MW-027玩法|
|TaskCollectionEntity.OpenChapter/AdvanceCompletedChapter、TaskSystem.OnClaim|领奖收据与章节验证由既有实体管理|产品Excel显式增加2→3章界；3的后继仍为0|

## 当前验证

已取得原作哨子、sui动画、招募门与全部直接依赖；同版manifest和7个分包校验见独立补证报告`acceptance/resource-recovery-summary.json`。两张新页面及旧山道入口已完成正式UGUI/原生引用/Metadata绑定，实际字段覆盖以原始Metadata报告为准。

开发实际续玩已多次完成五项至60321；当前修复候选正在复跑，尚未独立签收。历史开发通过目录为`20261203-115509-development`和`20261203-121314-development`，仅代表当时版本的业务流程，不代表当前视觉验收。

第一轮医院通用resident路线失败保留于`20261203-115057-development`，修复为专用`CalculateHospitalRoute`并保留取消/到达身份；招募Spine错误倍率、锚点转换和观察器反射错误的失败也原样保留。各已结束轮次均核对typed与原生用户存档恢复一致，没有用失败目录冒充通过。

## 招募展示与最小配置补齐

- 原`UICallHeroSpine.Load`实例化FightModel并播放idle；目标`SkeletonGraphic.UpdateMeshSingleCanvasRenderer`已按`canvas.referencePixelsPerUnit`换算，制作端仅乘1080/720的1.5设计比例，移除额外95倍。原英雄无特殊skin，完整原预制参数另存研究记录。
- 原FGUI的display/icon/color gear按实际首抽状态与英雄品质、职业选择，Epic名称为原青色；不显示编辑器66.6%样例概率。原招募门播放原animation的0.5秒起点，结束释放输入；按钮底图、标题和图标保留独立原生层级。
- 原`UIHeroCallResultView.OnShow`以`HeroData.StarCfgId`读取碎片门槛并展示实际库存。新增产品`propRecruitResult.xlsx/RecruitResult`，源值为`tbhero.InitStar/ChipID/StarGroup`和`tbherostar.CostValue`；139为初始1星、31139、15。`UIRecruitCall.Invalidate`读取`village.Count(ChipID)`，同步实际片数与填充值；没有实现升星或碎片获取。
- 新工作簿schema沿用既有artifact-tool建表机制；UnityCLI不提供创建工作簿/字段schema动作，业务行仍由原生CLI先dry-run再写。首次空表insert覆写type行的失败导出保留，未安装其结果；已原生修正类型行并重导。创建器改为占位行，填入真实行后原生删除占位，避免重现。源表改动继续通过现有e2cs/验证/安装链，没有手改生成代码或bytes。
- 倍数、刷新、等级、说明保留可点击反馈，但缺失的服务器规则不实施；未恢复的招募等级进度留空，不显示满条样例。`RecruitEntity.Call`拒绝已拥有139及重复首抽，未发明重复英雄兑换规则。
- 新页面使用原生Stretch/顶、底、中心锚点和既有`SafeAreaLayout`；转换从生成器实际原锚点计算，保留1920基准位置。全屏modal接收底层点击，页面自身持有输入和资源生命周期。

当前完整代码检查`code-verification-final.log`为passed（0 error，既有review保留），架构为passed；原始目录在`client/Library/GameCLI/ChapterTwo`。最后候选仍须重新核对编译、Console、源表、Metadata、真实换位与独立29项required结果，不能仅按静态检查标done。

开发最终业务自测`runs/20261203-124818-development`已通过60212→60217→60218→60219→60220→60321。实际头像点击/换位把三路125/129/133变为125/133/129，同attempt，行动3→2，战斗输入为null、房间数0；101002未通关。用户typed恢复及Stop后原生核验一致。最后另补原FGUI图像tint/alpha还原，消除原黑色半透明底图被错误显示为白亮条的问题；不改变业务事务。候选冻结后由独立验收者复验当前视觉与四档矩阵。

随后Console审计发现上述124818轮存在奖励动画异常，故只保留其业务路径与换位证据，不作为整轮通过：60218奖励81001缺共享物品行及序列化奖励Sprite。修复沿用`HomeBuildingItem`原表字段、公共图标和`MiniwowStoryDetailsSetup.RefreshRewardItems`；建表与奖励检查覆盖首两章，未改奖励事务。

修复后的`runs/20261203-130652-development`完成同一完整路径、实际换位及第三章边界，运行与Stop后Console均0 error，typed恢复与原生archive SHA均一致。最终仅整理公共货币/碎片图标到Common/Icons，原生Move保留GUID；删除了本轮无引用的哨子重复图，正式UGUI/Metadata重建后检查引用。独立验收仍须覆盖当前冻结版本，开发结果不替代签收。
