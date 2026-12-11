# Home迁移建议独立评审

结论：**方向部分合理，当前清单需修订后才能作为实施边界**。不同意“全部留Home”，也不接受“16份文件整体搬走即可完成”。Hero/Building的目录归类、Hospital/Recruit规则归口有依据；Opening与Tax拆出System属于生命周期重构，现稿还缺少关键契约。以下问题是规划缺口，不是本轮运行缺陷。

评审者：`home_boundary_review`，未参与原统计和方案编写。基线HEAD为`331c4d73`；原统计的58文件/11345行、58份源码哈希全部复核一致。检查时仅`tools/home-structure/`未跟踪。本轮只创建本报告，没有改产品、原方案、配置或存档，没有调用Unity/原服务，没有提交Git。

## 需要修订的主要问题

### P1：不能把整套UIHomeOpening判为开场专属

`UI/UIHomeOpening.Rewards.cs:44`的`PlayTaskRewards`和`:53`的`PlayRewards`分别播放任务奖励与已提交事件/税金奖励；`:66`的`CoverTaskRewards`随设施页面遮挡暂停/隐藏，`:74`的`PlayRewardQueue`使用Home玩家世界位置和场景投影。`HomeSystem.cs:550`对所有成功`TaskClaimed`调用这套表现，`:566`对`HomeRewardsGranted`同样调用它，并非仅开场三任务。Tax领取就在`HomeSystem.Tax.cs:63`发布该通知。

因此，建议把7份Opening来源文件直接整体迁为Opening页面并给它开场结束即卸载的生命周期，会丢失后续任务、随机事件和税金反馈。当前方案没有承诺结束即卸载，但也没有说明为什么一个名为Opening的系统要在开场完成后常驻承担全村奖励；不能将这段混合职责直接签为“开场专属”。

**修订**：开场规则和剧情可以归Opening；先将通用Home世界奖励表现从该partial及其预制挂点/资源中划清，继续归Home或已有合适的奖励表现所有者。它只消费已提交结果，不另发奖励。UIHomeOpening.Story的首次招募展示与叙事顺序也须明确边界，不能简单把整个Story搬给Recruit。7份是候选来源，未满足完整文件迁移条件。

### P1：TaxSystem若只在打开税页时激活，会中断真实税金投递

`HomeTaxRuntime.cs:59`逐帧处理待交税英雄，`:145`保留到达后0.5秒等待，`:154`发布真实到达事件。现由常驻本次Home会话的`HomeSystem.Tax.cs:48`接收并调用`SubmitHeroTax`。这与税页是否打开无关。若拆出TaxSystem，不能照商店入口仅打开时安装，也不能普通关页就注销投递接收。

此外，`HomeSystem.cs:709`的任务导航在税所到达后调用`OpenTax(residentGuide)`，`HomeSystem.Tax.cs:29`负责带原guide回报`HomeFacilityOpened`；设施可见性目前携带Home系统ID10003。`MasterSystem.cs:83`登录激活列表尚无Tax，`:66`退出按配置顺序卸载。仅新增目录或ClassType，不能覆盖这些交接。

**修订**：若采用独立TaxSystem，应随Home会话就绪激活并在会话结束清理；关页与停用分离，保留导航原action身份、失败/迟到结果与设施显隐所有权，税到达处理保持运行。不得另建税金余额、英雄钱包或存档。Tax有真实业务和页面编排，拆出不是空System，但不是目录改名的必需前置条件。

### P2：Hero目录迁移漏掉已有的招募奖励规则，不能称两文件已纯化

`HeroCollectionEntity.cs:72`的`ActivateReward`并非成员集合查询：它检查`RecruitResult`，计算重复转片，写入`next.recruit.heroes/pendingRewards`和库存。`HomeVillageEntity.cs:1011`的任务奖励事务在`:1022`调用它，与任务收据同一Commit。现稿只明确提取`HeroEntity.cs:50`的首次`Recruit`，遗漏这条更完整的招募/激活规则。

**修订**：Hero目录可承接身份、属性投影和集合，并继续由村庄聚合持有；若目标是领域清晰，还需将`ActivateReward`的规则与现有RecruitEntity归口，保留`Grant`的一次提交和待展示收据，不把任务奖励拆成先领任务再发英雄两次提交。若本次仅文件归类，则明确这是现存依赖暂存，不宣称搬后Hero完全独立。

### P2：Opening业务与Home世界执行的提交接口尚未说清

`HomeOpeningRuntime.cs:175`直接调用`opening.CollectWater`，`:201`直接调用`opening.CompleteOperation`；后者最终经`HomeOpening.cs:280 SetPhase`持久化。现方案把HomeOpening迁Opening、世界Runtime留Home是可行的目录分工，但目前世界Runtime实际仍触发业务提交，不能只挪Continue/Claim订阅就宣称所有开场业务提交已归OpeningSystem。

**修订**：二选一写清最终契约：保留Home世界适配在真实完成点调用Opening规则对象，OpeningSystem负责页面/意图；或由世界完成事件携带原动作身份和到达/操作结果，由Opening接收后复核提交。沿用已有事件/完成机制，不增加第二套阶段、超时或动作队列。无论哪种，不能将取水/救援经济完成点提前到点击或资源表现开始。

## 修订后的归属决策

|对象|独立评审意见|实施边界|
|---|---|---|
|HeroEntity、HeroCollectionEntity→Hero|**合理但非必需修复**。它们是实际跨Battle/Recruit/Inn消费者使用的领域实体，单独功能目录有语义依据；没有证据要求新增HeroSystem|目录变化不改变HomeVillage持有的实例、Restore时机、个人钱包或保存键；先明确医院/招募混合方法处理|
|BuildingEntity→Building；服务DTO通用化|**合理**。GetServices(:168)确实同时供药品/食物，HomeHospitalService(:31)名窄；已有BuildingEntity而非空模块|无需新增BuildingSystem。Construct(:201)可修改同一候选，Commit仍归村庄。HomeVillageEntity.UpgradeBuilding(:469)仍有建筑资格/成本规则，需标明保留薄适配或一并归口，不能只搬229行就声称建筑规则已集中|
|HomeOpening规则→Opening|**合理，页面迁移有条件**|保留HomeEntity.opening(:112)的原对象持有，或明确等价生命周期；`home.homeentity.opening`及阶段数值不变。先解决上述通用奖励表现|
|新增OpeningSystem|**可选的真实职责重构，不是目录存在就必须创建**|如果要独立拥有开场页面/订阅，先给出与HomeReady、世界绑定、原档恢复、输入解锁、结束/返回登录的完整交接；不能为了整齐先建System再找职责|
|Tax六份UI/VM、税金规则→Tax|**合理，有独立功能依据**|同步预制/资源、事件归属及收据类型；HomeTaxRuntime仍负责真实路线。随机副本毛收入/个人净收入/税收据由同一候选计算提交|
|HomeSystem.Tax→TaxSystem|**建议采用，但须补P1生命周期约束**|这是当前已有业务编排转移，不是把HomeSystem partial放Tax目录；Master配置与Home就绪/退出均应接入，普通关页继续收真实到达|
|医院制作/治疗规则→Hospital|**合理，优先于泛化英雄框架**|HeroEntity.RequestTreatment(:66)/BeginTreatment(:84)/CompleteTreatment(:104)和村庄Execute(:519)的制作/治疗分支可归已有Hospital功能规则对象；HospitalSystem继续调度，村庄BeginHealing(:968)/CompleteHealing保持一次事务适配。健康/个人金币投影仍属实际英雄|
|首次授予及激活/转片规则→Recruit|**合理，需覆盖两条来源**|同时审HeroEntity.Recruit与HeroCollectionEntity.ActivateReward；Opening负责叙事时序，Recruit负责结果，不重复扣/发|
|HomeInnRuntime、HomeExploreDispatchRuntime、HomeEquipmentPurchaseRuntime、HomeTaxRuntime及场景View|**保留Home**|真实Home角色、NavMesh、柜台/进出店/显隐与统一世界动作仲裁属于现已批准的Home世界所有权；读取业务状态不等于复制业务状态。名称含Inn/Tax不构成整文件迁走依据|
|HomeRecruitRuntime/HomeRecruitScene、世界跟随UIHomeRecruitEntry|**世界部分保留Home，资格投影可由Recruit供给**|UIHomeRecruitEntry.LateUpdate(:44)同时解释RecruitStep/收据/到达条件(:66)，不能笼统称它纯投影。若整理这块，Recruit提供可见/可交互结果，Home保留坐标和实际输入；不必将整个跟随UI搬离Home|
|HomeVillageRuntime.ReportProgress|**应单列规则边界复核，非纯世界Tick**|:230遍历任务观察，:254还自动请求首招任务领奖；世界Runtime整文件保留不代表该静态任务衔接也应长期归世界。可归Opening/Recruit/现有任务观察适配，须防止重复报告与领奖|
|UIHomeHospitalEntry/VM改名|**合理，保留Home**|实际多建筑入口；医院专用事件不机械替换。VM字段/顺序与Meta契约保持|
|HomeSafeArea、HomeOperationArrow→全局Common|**合理但低优先级**|实际跨功能资源引用成立；保持GUID/算法/释放。现有SafeAreaLayout机制不同，不强行合并。HomePopupFit和HomeSceneCamera保持Home/Common也合理|
|HomeVillageEntity/Save与Commit|**保留唯一聚合/事务所有者**|业务目录可定义规则并修改同一候选；不能把存档类型/字段改名作为目录整理附赠，更不能分出另一套库存或个人钱包|

## 数量、授权与推荐边界

16的算术和源文件存在性正确：Hero2 + Building1 + Opening7 + Tax UI/VM6。它不含HomeSystem.Tax的所有权转换、不含Hospital/Recruit方法提取、新增服务DTO文件、所有资源/生成物和装配变更；Opening/Hero又含混合职责。因此只能称“16份候选来源”，不宜写成“已确定16份完整迁移”。统计文件中的初始说明与补充建议应以该限制统一。

新Hero/Building目录无需新System，没有破坏统一存档的必然风险，也没有必须立即建立独立功能系统的依据。Opening/Tax可以按实际功能分离，但尚不能凭当前建议声称新系统生命周期已被批准或设计完整。用户当前授权的是统计与独立评审；不构成执行迁移、提交Git、安装全部新系统或开发这些系统未实现玩法的授权。

建议主会话先修正文档上述四项，明确候选、实际规则提取和System所有权转移各自的边界；之后如进入实施，可一次完整完成用户选定的Home职责重构，不需要人为拆成“先搬一半”的交付，但需要在同一候选下完成依赖与受影响回归。

## 审阅依据与限制

已读取根/产品/client AGENTS、共享开发规范、Oathx索引、Home/Core/Entity技能、development README/SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE、产品技能及runtime-conventions。独立执行源码漂移检查：stale，559参考文件/196变化，未刷新基线。对照development HomeSystem.OnActive/OnDetive/Refresh与目标MasterSystem装配、XEventDispatcher.Load(Type)/Unload(Type)、RuntimeManager.DestroyRuntime/等待Stopped以及UISystem loadingMap取消契约；没有以参考旧lambda订阅或索引代替当前规范。

本报告针对上述方法、调用方、资源引用和统计清单审阅，未声称58文件全方法/全部预制深审，也未做任何功能运行验收。源码与资源尚未改变，不能用本报告替代未来代码/架构检查、编译、原档保护与真实运行回归。
