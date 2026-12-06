# 固定关卡与随机目标增量

2026-12-06，A隔离开发交接。未操作共享Unity、用户档、数据库状态、Git提交或推送。独立验收归R，以下离线开发验证不构成Unity通关或自然章节通过。

## 原方法与目标沿用

已读本批计划/流程/能力清单/并行计划、适用AGENTS、Miniwow项目/集结约定、development-rules及AUTHOR-STYLE、development README/CONFIGURATION/SYSTEMS/FRAMEWORK、battle和actor开发与独立验收要求。漂移原始输出在`development-drift.json`，结果stale，未刷新基线。此次涉及的旧说明修正：不能把现有BattleEntry描述为只有首关，不能继续引用“开战即通关”的历史缺陷当当前机制；实际当前源码已按最终完成身份确认后提交。已读实际方法的哈希在`reviewed-source-hashes.json`，不是全源码审计声明。

|原作实际方法、输入/状态/提交|目标已有机制|本次沿用与差异|
|---|---|---|
|DungeonProxy.EnterGroupBattle读取服务端多路BattleMeta和fixBoss；RecordProgress独立记录；FinishGroupBattle移除真实battleIdx，全部结束才FinishGroupBattles；成功且fixBoss/win才写passedFixBoss|BattleEntryEntity.Check/Select/Gather，FightRuleSnapshot配置/属性冻结，FightRuntime所有路结束→FightFinished，BattleEntrySystem确认实际Runtime完成身份，HomeVillage单次结算提交|只增101003/4的Excel参数。固定与随机模式不混写。已知首通奖励分别83008/83003×1和70008×100。未知Drop1003/1004未恢复，复用已批准固定关policy0，不把它推广为材料副本经济规则。|
|BattleUtility.BattleMetaToData逐fight/round/action转换；ActionMetaToData保留服务器selectCharacter及每effect有序actors|FightReport/FightAction/FightEffect冻结逐目标结果，CapturePlayback旧格式显式补play；新格式必须自带play|既有旧报告格式与播放保持。新增RandomEnemy只在本地解算阶段选择，选择结果冻结入原effects；回放不重抽。|
|GroupBattleController.CreateHero/Monster按cfgId选模型、idx关联战斗对象；ToNextAction/ToNextRound/ToNextFight逐项推进；BattleUtility.Init/Dispose持有并取消原CT|BattleLaneView按instanceId表现；FightRuntime.OpenRooms/OnUnloadEnter/OnUnloadUpdate清房间、HUD、scene并至Stopped；UISystem.OpenWidget泛型→Type LoadAsyncWidget使用loadingMap所有权，关闭取消请求|不新增加载器、取消代次或战斗生命周期。原模型路径相同者引用已安装SkeletonDataAsset、原mesh变换和Text/hit_1/hit_2，保留预制GUID。|
|BattleCharacterEntity.GetSkillPlayCfg按技能PlayId/普通攻击选play；原tbmonster50003/4均Skill8000001；其原effects为三次伤害后吸血buff|当前FightResolver.TakeTurn已支持Boss三次6300bps群体、两回合10000bps吸血；原8000001播放的三个HitTimes已安装|101003/4无新Boss效果，不复制101002结果。14个已安装皮肤别名配置，另完整原池monster4的30018/30025独立原资源准备。|
|tbhero138 InitStar1；tbherostarmaptoskilllist138的一星仅1380101；tbheroskill1380101 RandomEnemy Num3，65%单击；客户端只消费服务端目标，没有原PRNG算法|现FightResolver已有先活目标顺序取首N，缺随机选敌；Recruit.Draw提供现有本地LCG1664525/1013904223和拒绝取样算法|通用SkillRandomTargets bool；新attempt仍用原Guid身份，Swap向Resolve传原attemptId；局部uint经稳定FNV1a从该身份派生，复用LCG无放回选择至多N活敌，每cast一次，按有序effects冻结。无额外存档seed，不读写招募状态。该PRNG为必要本地差异，不冒称原服算法。旧字段默认false，旧关结果不变。|

## 配置和资源交接

`source-request-fixed-stages.json`通过既有`tools/multi-party-battle/configure.py`正式合并产品Excel后导表。101003最小阵列为30015/16/17，30015/20/21，50003；101004为30022/23/24，30022/27/28，50004。此为已批准固定v3最小确定编队机制的参数扩展，不声称原服务器的随机波次分配。两关均map_0、胜2路；真实101003胜利独立于60543集结任务，升级3仍必须有胜利记录。

`source-evidence-fixed-stages.json`保留原battle/完整池/别名/奖励FGUI身份和哈希。新生之证原big_cert_1恢复原padding至隔离PNG，目标`Assets/Data/Widgets/Common/Icons/big_cert_1.png`；号角复用原`BattleEntry/Images/big_horn.png`及GUID。未移动旧资源。完整池中尚未安装的moster_4_chailangren按同版DefaultPackage_106.202611191278清单/CDN取回48291字节，核对MD5/CRC；`monster4-source.json`保留bundle SHA、CAB/根GameObject PathID、8个真实Transform、3个payload及原clips；`monster4-bounds.json`用目标实际Spine源码离线读骨架测量。原meshScale0.9，DisplayHeight1.0751365515186073。几何编译仅有Spine既有Stream.Read三条CA2022警告。

`source-request-unselected-pool.json`补30018/30025和原play30004。30004与已安装30026的cast/hit资源名称相同，保留其原cast offsetY=-0.2，不复制原play参数。`MiniwowFixedBattleSetup.InstallPool`复用既有ImportModel制作Skeleton/Atlas/Material并追加原生数组；没有改已选择波次，因此资源就绪与实际被选中参战分别验收。

M安装工具到Assets/Editor后，通过`Library/GameCLI/NextCapabilityBatch/fixed-setup.request`显式请求`{operation,dryRun}`，operation为`import-rewards`、`install`或`install-pool`。只在edit idle处理，输出`fixed-setup.result.json`。每操作先dry-run再apply。ImportRewards只导入带prepared的新证书；旧号角不改Importer。Install只扩map_0模型/挂点与UIFight奖励图标目录，保留原两张奖励卡。InstallPool需先合并其独立Excel请求，导表后验证配置与原资源。

`random-targets.patch`仅改FightResolver和BattleDeploymentEntity，M应用最小patch；`source-request-random-targets.json`必须在B的完整138行后合并，避免先插入残缺行。源表加bool后正式生成，不手改Config生成代码。

## 开发验证和待验

`resolver-check/results.json`、`run.log`为修正后实际候选C#离线78/78。早期72项未断言Boss技能，配置模板误取旧50001使SkillID等v3字段缺失；M的正式制作dry-run阻断此缺陷。已改取现50002完整技能模板，增加每关真实报告三击后buff、完整字段和逐target 63%实际伤害断言；旧72项结果不作为该技能通过证据。两关6名英雄真实属性裸装2/2/2输入均解算3路胜，5%HP输入失败，配置stage/Boss/首奖独立；同attempt Capture结果不变。101001/2在100%/45%输入逐动作JSON与本轮修改前实际代码相同（仅排除随机attemptId）。随机参数1/3对5活敌分别24个身份验证基数、不同子集和无重复，另覆盖不足3活敌的选择及同attempt重算。此处真实属性为能力夹具输入，未注入任何用户档，不是自然获得6名英雄的证据。

R仍须在M冻结候选上独立验证：原生真实点击101003/4、真实播放胜/败与首次持久变更、奖励到账/重复、A→B→迟到A、完整重启、旧format2/3/4报告兼容、取消/加载失败/迟到回调及Stopped/scene/camera/input清理；138通过合法30138事务取得后，真实部署/战斗随机选择与播放；代码/架构/Unity编译/Console以及录屏scan→相关疑点inspect。连续章节、061/028/029/031判据不由本能力夹具替代。

## 参数化原Boss列表补充

R静态发现原UI仅两个固定按钮，不能作为101003/4真实入口。`ui/`现交VList+SyncScrollRect的原BossListCom单模板增量及最小patch，原5行视口/负行距、最新/锁/通关/选中/特殊物品状态均来自实际原UI与方法。独立新row写UI/VM，其余页面VM保留未变字段相对顺序；源表DropTipItemID移走原第四行坐标特判。仅2张缺失原图新增，6张现图以源像素和现字节SHA核对复用，不重写Importer。此UI/制作增量通过308源文件的目标程序集离线编译，0错误及2既有warning，仍待M正式生成、Unity制作和R真实射线/录屏验收。

列表制作dry-run现预检原页GUID、UIWidget/VM MonoScript类型与Metadata源GUID、未改序列化引用、原待迁移节点/组件和原字体/物品框GUID；已安装时使用框架Generate(true)核验page/row Metadata并验证恰一非激活IWidget模板及原预制来源。6张复用Sprite在预检核对GUID，新图目标不同字节在写资产前拒绝。fixed-worker-stage-list.patch单独提供worker分支，当前隔离worker已有该入口。变更后Roslyn仍9文件0 issues，离线编译0错误/2既有warning；实际dry-run仍由M独占执行。

### 列表标题冲突退修

M实际stage-list dry-run通过但正式制作保存后，原Metadata generator全树唯一名字匹配把页面Title与嵌套行模板Title视为两个候选，page.title仅23/24字段成功。A预检未推演新模板的命名冲突，属于制作工具缺陷；原始异常与失败前源码/资产哈希保留defects/title-collision/，不覆盖为通过。stage-title-collision.patch把行字段/节点改StageTitle，并增stage-list-title原生修复操作：沿旧Metadata的精确Text引用和VM源GUID计划/改名，保留原页Title身份，然后正式重生成row/page全部Metadata并核原页GlobalObjectId不变。离线Roslyn0 issues、311源0编译错误；正式修复/页面验证由M/R继续，未冒称该缺陷已独立关闭。
