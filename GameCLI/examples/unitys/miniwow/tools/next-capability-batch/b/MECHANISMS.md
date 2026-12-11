# 英雄输入与真实人数：开发 B 交接

2026-12-06。实现候选均在本目录隔离准备；B 未操作 Unity、正式源表/生成物/Assets 或用户存档，未提交、推送、发布。不把以下静态/离线结果写成独立能力或自然章节通过。

## 原机制与复用

已读取适用 AGENTS、用户列出的批次/能力/并行/开发流程入口、Miniwow 项目规范、development-rules、development README/AUTHOR-STYLE/CONFIGURATION/SYSTEMS/FRAMEWORK，以及 Home/Reward 开发与独立验收、Core/Entity/Widget/Widget Extension。源码漂移检查为 stale/559，保存 development-drift.json，不刷新基线。实际阅读的当前源文件及哈希见 reviewed-source-hashes.json。相关过期结论在本节更新；没有将源码索引称为全文审计。

|原方法/输入/状态/提交|目标已有机制|本候选沿用与差异|
|---|---|---|
|Zombie/TaskProxy.TaskReceiveRequest：成功 ack 的 itemList；Scene 分出 HeroActiveEffect，普通奖世界展示、英雄奖 ShowRewards|TaskEntity.Claim→ITaskRewardReceiver.Grant；HomeVillage Snapshot→Commit、既有 task receipts|Grant 在同一候选内处理 AutoUse→归属/重复碎片、pending presentation，再与普通金币及任务收据一起 Commit。无网络协议移植；不把库存30138当英雄138，不增加普通招募次数或自动部署|
|HeroProxy.UpdateHeroData：新 ID 才 AddHero、进入 NewHeroPopQueue；已存在 SetData；UINewHeroView.Refresh/CloseView/OnHide：真实模型、3技能、逐个关闭、释放Spine|HeroCollection.Restore、RecruitResult、UISystem OpenWidget/CloseWidget、UIWidget/Metadata、现已还原的原 NewHero 展示子树|只增 RecruitResult.AutoUseItemID，复用原 InitialStar/ChipID/DuplicateFragments，无新物品真值表。newHero=false 不播放模型/星/品质/召唤特效，只复用原 Call 结果的真实碎片图标和既有转换文案。独立页脱离125救援/牧师剧情|
|HeroData.SetData：从 HeroMeta.skills 读已解锁技能；HeroProxy.GetSkillUnlockStar 从 star map 查解锁星|现 FightModel 参数、FightRuleSnapshot、FightResolver/Report/Runtime|138 初星1仅1380101，推荐的1380102/03分别2/3星锁定。1380101 RandomEnemy×3/6500/1次由 A 的通用 SkillRandomTargets 增量补齐，不为138写ID分支|
|HeroProxy.RequestDeployHero/RequestFastDeployHero：ack.deployedList 是当前入驻；GetMaxDeployCount 读 GuildLevel.DeployHero|BattleDeployment.Capture/Validate/Execute/FastDeploy，HomeSettlement.DeployHero，HeroCollection|人数观察直接读合法当前部署 slots.Count，村庄2/3级容量6/7沿旧实现。60754目标7不改成1，不用归属数、装备数或反复切换次数替代。原任务权威计数服务器算法未恢复；采用本批明确允许的当前真实入驻口径，后续60975文案“雇佣8个英雄入驻村庄”目标8可交叉支持|
|原任务60540/60755 HeroEquipmentLevel(1,0,1)目标6/7；后续61709(2,0,1)为20级武器、60980(1,1,1)绿品、60859/60869 Param3为0防具/2饰品|Blacksmith.equipped 唯一实例归属、CountEquippedHeroes、BlacksmithSystem原观察发布|只接当前已支持普通初级武器 tuple(1,0,1)真实装备人数；不把Param3误作件数、不声称高等级/多部位/品质扩展已支持。现五配方均初级普通武器，数量6/7由真实不同拥有者决定|

原 TaskMeta 更新由服务器提供，静态客户端不能证明其累计算法。HeroProxy.Compose 仅证明碎片激活请求/ack更新，不被误用为 AutoUse 发放的服务端源码。重复转换使用原 tbhero.TranslateChip；同批多个单位首个新归属，其余按该原值转片。上述离线事务沿目标现有成功提交机制，未新增经济分账方案。

## 身份、页面与恢复契约

HomeVillage 是唯一归属/库存/钱包/收据持久所有者；HeroCollection 是持久状态投影。队列 `RecruitSave.pendingRewards` 只记录尚未确认的已提交结果（taskId/itemId/heroId/newHero/fragments），不是第二份归属或钱包。扫描原1397项任务，单个任务奖励物品 ID 没有重复，60753只有70001×10/30138×1，见 receipt-identity-proof.json；taskId+itemId沿原任务唯一收据识别该结果，无新UUID。若后续源表允许同任务同item重复行，应先规范为一个合并数量，不能直接复用本前提。

重试已存在 task receipt 返回 true，不再次激活/转片/入队；确认只删除当前队首匹配结果，不撤销归属/经济。失败/溢出只修改隔离候选；原 Commit 完整保存后才发布 HomeVillageChanged。旧存档缺新增队列字段使用类初值，不迁移旧库存30138假造拥有；本批从真正60753领取输入产生结果。

已有 paid pendingHorn/pendingCall、openingStep 和当前 Recruit/Call/Whistle 实例优先，确认并关闭它们后才展示奖励队列。关闭 Call/对话会尝试恢复奖励；重新登录先沿现 pending 机制恢复，再尝试奖励。新页使用现 HomeFacilityPresentationChanged 覆盖主界面/输入；最终确认或加载失败解除覆盖。Uninstall 关闭页面、取消框架加载所有权，pending 数据保留。没有另增 requested/loading/generation/timeout 字段。

实际核对目标 `UISystem.OpenWidget<T>(callback,parent=null)`、`LoadAsyncWidget` 的 loadingMap、`CloseWidget(Type[],Action=null,immediate)`：close 使迟到创建失效；`UIWidget.Ref/Bind/Unref` 管 Metadata 和监听；SkeletonGraphic.Initialize(true)负责重建模型，页面销毁和原 HomeOperationArrow.OnDisable 负责 Mesh/粒子stage/RenderTexture清理。模型切换用实际 `Spine.Skeleton.Physics.None` 重算源边界；不是虚构 Spine.Physics API。旧 development FRAMEWORK 关于“业务必须新增取消代次”的旧推断不可沿用。

## 原资源与时序

source-evidence.json保留tbhero/skill/skillplay/star map/level/item/task/shop源行与SHA。138原HeroLevel138001提供100攻击/600生命/50护甲，BlacksmithHero138已经存在此数据；仅补实际头像。初始星1、Mage3、Column2、hero_20038，原mesh局部位置(0,-.045,0)、scale1，Text(0,1.4,0)、hit_1(0,0,0)、hit_2(0,.5,0)。源Spine4.2.43/scale.01离线实际量得setup高度1.146225，见hero138-bounds.json；不按图片猜高度。

Play30014原attack duration.267、hit.433、AdditionalTime.3；2003801原skill duration.567、hit.533、AdditionalTime.3。BattleLaneView按HitTimes派伤害，直到Duration+AdditionalTime且已处理动作才结束；30014的.433晚于.267但早于.567，不能修改原字段凑时序。原SourceCastDelay分别.1/.2、发射点、弹道起终点、MoveTime.333全部进源表；A只负责随机目标，B补原火系发射/命中/弹体和2003801普通法术命中。

原4个effect bundle按同版DefaultPackage_106.202611191278.bytes核MD5/CRC/size下载到B/recovery；复用既有recover-assets/collect-effects和MiniwowOpeningEffectsSetup.CreateEffect。16个材质节点的关键字组合都命中现有已移植SourceBattleParticle程序，不新造Shader；9个纹理依赖保留原CAB/PathID/采样设置。详见hero138-effect-proof.json。静态关键字匹配不能代替R动态粒子/材质/清理检查。

16个原UI图片派生保留来源ID、offset/original_size和SHA；138头像沿已签相同mask/loader裁切机制，Body/Half是对应原138资源。旧多数组append只增加138，不重置房间/其他英雄：BattleLane mesh/mount；UIFight skeleton；BattlePassage head/body/size/gatheringScale；Deployment appearance paths。页面已有15槽，运行时owned列表按真实IDs构建，未发现固定6人上限；6/7仍须R实际点击与复验。

原125新英雄展示子树已含源字体/材质/粒子；本工具克隆到独立Widget，清空125姓名/职业/技能图和文案，模型在实际138投影前保持禁用。原静态CloseHint和通用图层保留；未克隆救援对话、牧师叙事或初始领取事务。大背景原图没有“获得英雄”文字；重复结果隐藏整个新英雄信息/特效，只显示真实转片结果。多人兼容资源按原质量2复用127的同一质量框，138原头像/Body/Half不与127混用。

## 合法来源与未定边界

第三章自然档只有125/129/133/139/143共5人、5哨。第6名127只能真实常规抽取，B没有挑seed/扩池/保底。405是Material/集市Feature1013，500钻购5哨、日限30；现拍卖行60019不是该商城，不能把405塞进去冒充原入口。12004是TimeLimitShop、411需村庄5级，均不作为当前可达常驻来源。让R自然使用已有5哨；抽不到时保留自然阻塞。

138的初始个人金币原服证据缺失。旧recruit/configuration-source adaptation写“New recruits use the existing local normalized health and starting hero currency model”，README具体覆盖当时两个免费英雄，CONTRACTS按每行InitialGold一次初始化；未找到明确覆盖以后奖励激活英雄的新经济授权。因此候选138 InitialGold=0，不能凭此声明自然七人装备资金来源已就绪。C未批准的英雄收益分账/税金仍待定，无本地赠款/税率/随机事件方案落地。

## M集成顺序

1. 先核patch-manifest基线与未提交首抽修复，逐个最小hunk集成8patch；新UI/VM按所属Recruit/UI和VM目录复制，Editor工具按职责名复制。不要用candidate整文件覆盖M的D改动。
2. source-table-request-b.json用既有multi-party-battle/configure.py正式Excel合并→统一导表；维护现源manifest/验证镜像。A提供SkillRandomTargets列及138=true，本请求不覆盖此列。禁止手改生成配置代码。
3. M导入hero138-resource-request三Spine源、reward-asset-imports16图、hero138-effect-proof.imports9纹理；保持既有.meta。Unity原生AssetDatabase导入并设图标Sprite；源Spine图按原已有导入方式。逐项核hash/同名复用。
4. 新Editor worker显式请求位于client/Library/GameCLI/NextCapabilityBatch/hero-reward-setup.request，结果为hero-reward-setup-result.json。仅edit idle处理。依次models-dry-run→models-install、effects-dry-run→effects-install、dry-run→install；每次保存原结果。dry-run实际核源/目标hash、Sprite/模型/原挂点/原UI节点、字体/材质和配置3技能列，不只返回路径。
5. WidgetMetadataPrefabGenerator先dry-run后正式生成，沿目标框架；统一编译/Console/代码架构检查，冻结候选再交R。工具不启动Play，不占R当前独占Unity。

候选离线Roslyn（仓库当前Program/规则，dotnet --roll-forward Major）：12文件0 issue；架构检查0 issue（12文件局部静态覆盖，不替代全工程）。308源/151已安装Unity与框架引用的离线编译0 error；已知警告为System.IO.Compression引用版本冲突及既有RecruitCallingView.light隐藏Component.light。保留roslyn-input/output、architecture-output、compile-check/build.log；这不是Unity编译、Play或独立验收。

## R代表参数与必需复验

|范围|代表输入与必须结果|
|---|---|
|真实合法输入|自然仅5哨，不挑seed；实际得到127才记6人，否则真实卡点；原用户档保护/恢复由M/R，B未写档|
|AutoUse两参数|30127→127、30138→138，分别未拥有/已拥有；同task重试不重复、不同task合法新奖可转片；普通招募次数/随机流/已部署均不受奖品激活改变|
|完整事务|金币+激活同批，overflow/错误配置全拒；不库存残留AutoUse物；HeroCollection/个人钱包/任务收据/pending队列同步；未确认完整重启恢复|
|页面与生命周期|新英雄真实模型/姓名/职业/初星1/技能0可用、1/2锁；重复只转片不播放新获得；真实射线关闭、迟到旧确认不能确认不同队首；加载失败/关页/注销/paidCall并存后恢复；模型/effect资源自然清理后原Play采Console|
|人数6/7|声明专项夹具仅用于代表参数：分别真实拥有6/7、各自唯一武器实例6/7、部署6/7及容量6/7；缺1件/缺归属/未部署不混算，反复移除再上阵不能刷7；TaskChanged/完整重启重放观察|
|模型与实际参战|138真实入阵/集结/换位/真实战报/三目标技能及原粒子、角色身份/装备属性对应；固定关卡ID隔离，旧报告不因加138被重算|
|适配与审片|1920/2400及安全区真实点击，2160/2340快速几何；同步分段录像，R按analyze-video先scan聚合图/索引再inspect疑点；不得把本离线研究签为这些已通过|

能力通过与MW-028/029/031自然章节通过独立，C和自然英雄/资金来源未满足时不改定义、不虚标done。

## 集成中发现的制作与规范修正

以下补充覆盖上文被证据推翻的结论；冻结候选保留原样，不能以旧候选整文件覆盖 M 已合入的局部修复。此处只记录开发和 M 制作结果，不表示 R 动态验收通过。

- **资源导入入口遗漏**：B 补交 `authoring-assets.patch`，M 已合入。`assets-dry-run/assets-install` 先核三索引共 28 个源输入 SHA，再检查目标冲突；允许尚不存在的新目标，相同字节复用并保留 GUID，不同字节拒绝覆盖。16 图使用 Sprite/Single/noMip/alpha，3 个 Spine 依赖沿现有导入方式，9 个特效纹理仍由 effects-install 处理原 sampler。M 实际执行 assets 28 项及 models/effects 的 preview/install 均成功；不以制作成功代替画面验收。
- **品质牌误选同名图**：旧准备脚本按文件名搜索 `card_2_2.png` 取到了 Common/HeroCard 的 96×96 方框，上文“按原质量2复用127的同一质量框”的制作结论撤销。直接解原 Hero 包的 NewHeroPage：quality controller Epic 页 2 的 GearIcon.default 为 `ui://e31fc1kbd23kbk34da`，实际指向 Hero/Imgs/card_3_0，236×112。见 `quality-source-correction.json`、`quality-correction-request.json` 和 `reward-asset-imports.quality-corrected.json`。正确派生图 `assets/hero_quality_epic_native.png` 的 SHA256 为 `edc00e7e00d6688403d17f19eaf97976b0960eff66f68f8dbea24595eb3519d5`。B 另交 `quality-preparation-correction.patch`；M 已使用正确16图索引导入，正式资产没有错误方框。
- **模型路径硬拼错误**：127/139/143 的既有骨骼在 Town/Spine，138 才在 FirstBattle。B 补交 `authoring-configured-skeleton.patch`，M 已合入并 preview 通过。制作工具直接读正式 `RecruitHeroConfig[ID].Model/SkeletonPath` 复用已安装资产和 GUID，不再按目录猜测。补丁的工具基线 SHA256 为 `e5c1d4243b815dfa7d84cafcf863cf801dd6337467f4c31bcb2503e13d50569e`，候选为 `a04f1f98291bc3a0b2deacf1aa35554235b8095ae96618e91d2fda4bdfbfba60`。
- **原 Spine 子节点重名**：UI Install 对整个 UIRecruitCall 树 `ToDictionary(name)` 因多份 Spine 的 `pivots` 重名失败，在创建独立 prefab 前中止。M 直接局部修正式 Setup：保留 Transform 数组，只对 preview 已证明唯一的 `ResultPieceIcon`、`ResultFragmentText` 各自 Single。B 没有用旧 Setup 覆盖此修复。原失败结果留在 client/Library/GameCLI/NextCapabilityBatch/hero-reward-setup-result.json，由 M 保管后续制作证据。
- **UI 请求类型归属**：新增 `ReqHeroRewardClose` 原放在侧页 UIHeroReward.cs，违反共享规范“本系统所有由 UI 发起的业务请求事件类型统一定义在主 UI 源文件”。B 的 `ui-request-location.patch` 只把完整声明移动到 UIRecruit.cs 的 `ReqRecruitMovieFinished` 后；保持全局命名空间、类型名、注释、属性和签名，Acknowledge 的 Send 及 RecruitSystem 的 Subscribe/OnHeroRewardClose 均不改。既有 UIRecruitCall 请求属于历史范围，本修复不借机批迁移。

本次声明迁移证据在 `ui-request-location/`：2 文件当前 Roslyn 0 issue、局部 architecture 0 issue；基于当时正式 Scripts/Editor 311 文件替换这两份隔离候选，离线编译 0 error，2 个既有/引用 warning（System.IO.Compression 版本冲突、RecruitCallingView.light 隐藏 Component.light）。`manifest.json` 保存正式基线、隔离候选及补丁 SHA256；`git apply --check --ignore-space-change` 通过。候选文本使用 LF；合入时按正式文件既有换行保留，不整文件复制。development 漂移再次为 stale/559，原始输出保存，不刷新基线。声明移动未改变原 UIRequestEvent→Send→RecruitSystem→队首确认机制或框架重载与清理路径；没有新增产品差异。这里只做静态与离线编译，不运行 Unity，也不替代 M 全工程检查或 R 验收。
