# Home功能归属补充复核

结论修正：共享存档由HomeVillageEntity统一持有，不代表英雄、建筑、开场、税金和医院业务代码都应留Home。之前只提重命名、Common迁移和同类partial，功能边界判断偏保守。本页为当前建议，覆盖初盘中的广泛“保留”结论；尚未实施迁移。

独立子Agent已完成 [迁移合理性评审](INDEPENDENT-REVIEW.md)：方向部分合理，以下约束为最终建议的一部分。16份只能称候选来源，不能直接视为16份可完整搬移文件；OpeningSystem可选，TaxSystem需先补全会话生命周期。本文和清单没有授权实施。

|目标功能目录|应迁入的实际职责|Home继续负责|
|---|---|---|
|Hero|HeroEntity、HeroCollectionEntity的身份、生命/个人金币投影、英雄集合/归属能力|村庄聚合持有这些实体，统一保存成员身份和个人金币；真实Actor与场景显隐|
|Building|BuildingEntity的等级、开放/升级条件、构建规则及服务参数；HomeHospitalService提取并通用化为BuildingService|场景模型、建筑入口和导航；建筑/库存/金币变更的单次事务提交|
|Opening|HomeOpening的剧情/救援阶段及持久规则，UIHomeOpening五份partial和VM；HomeSystem的开场专属编排抽成OpeningSystem|HomeOpeningRuntime、HomeOpeningScene等实际路线、取水/救援动作和世界对象执行；与Opening按现有动作完成契约衔接|
|Tax|六份税金UI/VM、税金数据定义/资格/领取规则；HomeSystem.Tax真正抽成TaxSystem|HomeTaxRuntime真实走税点和到达通知；个人收入、扣税、收据与村庄余额的同一Commit|
|Hospital|HeroEntity.RequestTreatment/BeginTreatment/CompleteTreatment中的治疗资格、扣药/本人付款、deadline与恢复规则；HomeVillageEntity.Execute中的医院制作/治疗规则|原Actor走医院、到达通知、建筑入口和世界反馈；HomeVillageSave保留已有字段，薄适配负责Snapshot/Commit|
|Recruit|HeroEntity.Recruit及HomeVillageAction.Recruit的首次授予规则，与已有Recruit规则统一管理；招募专属获得英雄表现与现有Recruit展示核对后归口|HomeRecruitRuntime/HomeRecruitScene的真实角色路线；世界跟随气泡可继续由Home投影，不把剧情和世界执行整个搬给Recruit|

这里Hero/Building是已有实体职责的文件归类，不要求新建HeroSystem、BuildingSystem，不新增玩法、钱包或库存。Opening、Tax目前没有独立System；迁出其编排需要建立实际所有者、事件订阅/清理和配置装配，属于职责重构，不能把HomeSystem的partial挪入新目录就宣称完成。

## 文件与方法边界

建议进一步划清职责的候选源码来源为16份：Hero 2、Building 1、Opening 7、Tax UI/VM 6。部分文件须先抽出混合业务，不能认定它们可完整搬移。医院与首次招募涉及混合文件中的方法；HomeSystem.Tax涉及System所有权转换，另列在逐文件清单中。

### 独立评审后的必要修订

- **Opening通用奖励先分离**：UIHomeOpening.Rewards消费所有TaskClaimed和HomeRewardsGranted，包含后续任务、随机事件和税金世界奖励，不是开场专属。此表现继续归Home或实际奖励表现所有者，只展示已提交结果；Opening结束不能将它一并卸载。Story的首次获得英雄表现与开场叙事顺序也不能机械整搬给Recruit。
- **Tax生命周期覆盖Home会话**：独立TaxSystem如被采用，应在Home会话就绪时接入、结束时退出；普通关页继续处理真实交税到达。同步原guide身份、失败/迟到处理、设施显隐和Master装配。当前提议不是完整可执行的配置设计，不能仅新增ClassType便宣称完成。
- **招募规则包含ActivateReward**：除HeroEntity.Recruit外，HeroCollectionEntity.ActivateReward也计算激活、重复转片和待展示收据，应与Recruit归口。任务奖励与英雄激活保持同一候选/Commit。Building迁移还需明确村庄UpgradeBuilding中的领域规则和薄事务适配，不把搬动BuildingEntity等同全部归口。
- **OpeningSystem不是强制项**：可以迁出规则与专属页面而沿用明确的Home编排；若采用独立System，须先定义HomeReady、页面/世界绑定、输入解锁和退出的完整契约。HomeOpeningRuntime当前在CollectWater/CompleteOperation真实完成点直接触发规则；可以保留该适配，或沿已有完成事件认证提交，不能另造阶段或提前提交。
- **世界文件也可能含混合方法**：HomeRecruitRuntime/Scene的路线保留Home，但跟随UI中的Recruit资格应由业务供给；HomeVillageRuntime.ReportProgress中的任务观察和首招自动领奖应单列归口，不将整文件留Home误当所有方法都纯世界表现。

具体证据：

- HeroCollectionEntity.Find/GetHeroIds/Contains/Restore是跨功能英雄集合；HeroEntity还有医院专属RequestTreatment/BeginTreatment/CompleteTreatment，不能因为整个文件叫HeroEntity就把治疗规则一并归Hero。
- BuildingEntity.GetServices已经计算药品/食物的等级价格、减时、恢复值，医院与旅店共用；这是Building领域服务配置，不能只因为共用就丢入无业务归属的Common。
- HomeOpening.Continue/SetPhase及独立存档阶段是开场业务。UIHomeOpening.Story还有首次招募后叙事/获得表现，需区分Opening叙事顺序与Recruit结果表现，保留原过程和提交时点。
- HomeSystem.OnOpeningContinue/OnOpeningClaim/OnVillageAction包含开场操作与任务衔接；专属编排应归Opening。通用TaskSystem继续负责条件/领奖，不把开场剧情塞入TaskSystem。
- HomeSystem.Tax.OpenTax/OnTaxReceive/OnTaxReport是独立税金页面与业务编排。UIHomeTax冻结领取金额和收据，和HomeScene相机/导航职责不同。
- Hospital目录当前没有HospitalEntity。HospitalSystem已有治疗调度，但真正治疗规则仍落HeroEntity，药品制作仍在HomeVillageEntity.Execute中；这正是需要迁出的规则，不能只依据已有HospitalSystem便认定医院职责已全部归口。

Home保留的是场景会话、主HUD/通用入口、世界导航/表现，以及现有统一存档事务边界。Common保留的是无功能业务依赖的可复用技术组件；英雄、建筑、医院或税金规则不能借“公用”之名迁Common。

## 迁移限制

保留 `home.homeentity.village` / `home.homeentity.opening`、存档字段和旧deadline/收据。逻辑转移可以让领域Entity校验和修改同一事务候选，由村庄一次Commit；不能按功能另存库存或个人钱包。HeroCollectionEntity仍可由HomeVillageEntity聚合持有，源码目录变化不要求改变实体实例所有权。

Opening/Tax的System拆出需同步装配、就绪、关页/卸载与事件清理；Home仍在真实世界动作完成时通知对应业务，不能改成打开页面即完成。原医院/旅店/招募过程和已批准数值均不因整理改变。

本文只补齐统计建议，不启动上述功能重构。完整行数、源码哈希及GUID维持初盘基线；FILE-MAPPING.csv与INVENTORY.json的建议字段已经同步修正。
