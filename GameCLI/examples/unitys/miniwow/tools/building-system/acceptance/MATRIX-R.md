# MW-067 独立验收矩阵 R

Reviewer：`/root/building_reviewer`，未参与产品实现。2026-12-11。此矩阵覆盖共同计划第3/5节完整范围；准备、历史通过或原方法阅读均不计本轮产品通过。所有原资料从主仓库只读，产品候选以主工程实际共存版本为准。

状态：**未验**为初始状态；之后只使用已验、失败、未验、有据不适用。功能、原过程/UI动态、代码规范分别签字。本轮最终候选尚未交接，三签均未签；不以早期101004或066报告代签067。

## 独占、输入与证据前置

| ID | 判据与保留证据 | 当前状态 |
| --- | --- | --- |
| P01 | 根/产品AGENTS、miniwow-project、完整NEXT-BUILDING及NEXT-PARALLEL、DEVELOPMENT-WORKFLOW、development-rules/README/CONFIGURATION/SYSTEMS/FRAMEWORK/AUTHOR-STYLE及A新增building两技能实际阅读 | 已验：阅读前置；不计产品通过 |
| P02 | 源码漂移检查保留原始输出；559文件/196变化stale不刷新；按实际调用方法检查变化 | 已验：stale已复现；逐调用审查继续 |
| P03 | 原方法/实际表→当前目标/框架重载→批准差异→状态/提交点→用例逐项对应 | 未验：正在独立核对，不能以清单代替 |
| P04 | 最终共存候选源码/配置/资源/身份全量清单与SHA，前后无漂移；A明确移交R独占直到归还 | 未验：早期8412文件候选仅限定运行，已归还；最终共存候选另验 |
| P05 | 开跑时最新typed及完整native双镜像/hash，当前注册表逐名称/类型/值相同；历史066保护不得覆盖当前档 | 已验：本次033513Z最新7值及三组双镜像运行前后精确核对；最终开跑仍重核 |
| P06 | 每次换档/重启核输入实际加载、配置身份、走帧/视口、页面就绪、top-raycast；失败工具记录不算业务通过 | 未验 |
| P07 | 合法自然输入保留来源与未修改字节；高阶夹具逐字段声明；不补钱/物/通关/任务/种子 | 未验 |
| P08 | 结束先正常停用/持久化，再恢复本轮保护，typed及完整namespace逐值精确一致、无activeBackup、Stopped/unpaused/无transition | 未验 |

## 功能签：村落

| ID | 输入、真实操作与预期 | 当前状态 |
| --- | --- | --- |
| V01 | 全39行原tbguildlevel与正式Excel/export逐字段核对，键唯一/连续性/next/max正确 | 未验 |
| V02 | 当前N级显示并读取N+1的条件/NeedItem；不把当前级成本用于下一次升级 | 未验 |
| V03 | ChapterTask未领与已领分别判定；PassedBoss读唯一通关集合，未知配置拒绝 | 未验 |
| V04 | 缺料/条件不足真实入口拒绝，整次调用成本/等级/收据/观察不变 | 未验 |
| V05 | 一条合法完整自然链：前置→村落入口→不足→真实补足→原价升级→真实效果→任务观察→返回重开→完整重启 | 未验 |
| V06 | expectedLevel旧确认、连续相同意图最多一次；不跨两级、不二次扣发 | 未验 |
| V07 | 1级/跨徽章档/38→39/39最高级及缺配置边界；夹具不冒称自然39级 | 未验 |
| V08 | 实际DeployHero变化到部署页/有效上阵/集结资格；满容量与扩容正确，无复制常量 | 未验 |
| V09 | Tax实际原参数到逐英雄钱包/税单/真实提交收取，税率变化不只显示 | 未验 |
| V10 | HeroInitLevel/HeroMaxLevel/SupplyMax/AdventureTeamNum/Goods等稳定输出逐字段可读；未接后继消费者准确标注 | 未验 |
| V11 | 等级、徽章、村名、解锁说明使用当前真实参数；原静态描述冲突有据记录且UI不误导 | 未验 |
| V12 | 38个GuildLevelTo原主线引用全参数核对，经通用观察读真实状态，无任务ID完成分支 | 未验 |

## 功能签：建筑与效果

| ID | 输入、真实操作与预期 | 当前状态 |
| --- | --- | --- |
| B01 | 60002/60003/60016各18级、60017/60018各200级的全部454行，连同60005历史行及全489行台账核原表 | 未验 |
| B02 | 五建筑原Feature及0级建造/修复入口、开放/未开放、已建重入、缺配置和最高级 | 未验 |
| B03 | ChapterTask条件：未完成/完成未领取/已领取；按原FinishedChapterTasks及当前权威收据契约 | 未验 |
| B04 | GuildLevel条件：阈值前/等于/大于，当前村落权威状态 | 未验 |
| B05 | MapId条件：实际unlockedAreas集合判定，不由场景可见、等级或猜测推导 | 未验 |
| B06 | PassedBoss条件：未通/已通/其他关通，不伪造区域或通关集合 | 未验 |
| B07 | 多条件AND全部满足；显示首个未达条件且完整可见；未知类型不默许 | 未验 |
| B08 | 首级/中间跨档/最高级代表，全等级每行next、原BuildingUpCost及BuildSeconds=0精确匹配 | 未验 |
| B09 | 多项成本/同物品重复成本先聚合、边界刚好/差1/缺键/溢出正确；拒绝整档无部分提交 | 未验 |
| B10 | 过期expectedLevel/连点重复/取消确认/关闭重开，成功仅一次且不跳级 | 未验 |
| B11 | 成本、建筑级别、村落聚合、业务收据及通用观察同一提交点；同次调用整状态证据 | 未验 |
| B12 | 一条合法建筑自然完整链：前置→世界真实入口→不足→真实购买/产出补足→扣费→级别/效果→观察→重开/完整重启 | 未验 |
| B13 | ForgeEffect正常配方集合按新旧级NormalFormula差集；首级previous为空；新增0/1/多项及顺序核原 | 未验 |
| B14 | 配方真正进入既有制造解锁消费者/稳定契约；未实现完整装备系统不冒称已做 | 未验 |
| B15 | CostEffect PricePercent实际影响旅店/医院原服务价格及取整；真实钱包扣款/收入守恒 | 未验 |
| B16 | CostEffect CutSeconds真实影响新服务耗时；升级时已付在途服务截止与所有权保留 | 未验 |
| B17 | CostEffect容量实际影响入场/等待/队列，满容量拒绝且不会重置已服务角色 | 未验 |
| B18 | 84个BuildingUpLevelTo原主线引用全部走参数化规则；实际建筑ID与level区分，不特判任务 | 未验 |
| B19 | 旧存档兼容、缺新增字段迁移不增送；已有建筑/物品/收据/HP/通关/区域值保留 | 未验 |
| B20 | 跨返回Login/重进/完整Stop Play，升级及配方保留、业务系统与场景清理无泄漏 | 未验 |

## 原过程与UI动态签

| ID | 原依据与真实可见判据 | 当前状态 |
| --- | --- | --- |
| U01 | 原UIBuildingPanel.Refresh：当前/下级、max、首个条件、成本、缺料；内容实体一致，不显示裸未知ID/裁切条件 | 未验 |
| U02 | 原BuildingProxy Upgrade/Construct→完成通知→ShowUpgradeView；真实确认、成功独立反馈及返回顺序 | 未验 |
| U03 | 原BaseBuildingController.PlayConstructEffect：5类各自smoke、3秒倒计时/进度、随后ConstructFinish/解锁tips；业务0秒不能省表现 | 未验 |
| U04 | 原SwitchModel新资源加载后替换旧模型；正确模型/Shader/依赖/挂点、世界图标和交互位置 | 未验 |
| U05 | 原UIShopUpgradeView.OnShow的NormalFormula.Except差集图标/旧新等级与入场；非全量配方伪替代 | 未验 |
| U06 | 原UIGuildUpgradeView等级图标/上一等级Icons/新UnlockDesc；当前参数差异有记录 | 未验 |
| U07 | 升级effect、音效、世界反馈与账本提交相符；不能截图/纯数字替代动态 | 未验 |
| U08 | 所有入口、关闭、取消、确认真实pointer/top-raycast；弹窗遮挡和返回HUD/摇杆恢复，无穿透 | 未验 |
| U09 | 同状态连续Invalidate无二次业务/入场/订阅；关开只响应一次 | 未验 |
| U10 | 1080×1920及2400代表安全区真实操作；2160/2340几何；长条件/多项成本/配方列表不遮挡或变形 | 未验 |
| U11 | 每段实操复用begin/end_recording，实际Game矩形无灰边；源视频/PTS/哈希/候选/输入/日志偏移闭合 | 未验 |
| U12 | 每独立媒体批次新无完整历史Agent，读analyze-video，先scan聚合/索引再inspect疑点；失败与未验明确，未变证据有据复用 | 未验 |
| U13 | 取消/返回/系统停用中清理模型、effect、弹窗、订阅和迟到资源；无旧页面重开 | 未验 |

## 代码规范签

| ID | 判据 | 当前状态 |
| --- | --- | --- |
| C01 | 当前全Assets/Scripts code verify及architecture，规则版本/SHA、排除项/静态覆盖边界原始输出 | 未验 |
| C02 | 参考development实际方法和目标Entity/UIWidget/UISystem/列表/资源重载成功调用逐项核对，不新造重复框架 | 未验 |
| C03 | Entity封装规则/私有集合/快照复制；System仅流程事件，Widget持VM；业务系统无直接具体互引 | 未验 |
| C04 | UI请求定义主UI文件、Req命名、每次新建、UIWidget.Send/Post时序、具名订阅/成对取消 | 未验 |
| C05 | 无多余generation/ready/防御镜像；OpenWidget显式回调与活动判断、CloseWidget局部Type数组 | 未验 |
| C06 | 成员顺序、camelCase/私有字段、Binding独行、英文XML、120列、OX032/033/034与空行人工复核 | 未验 |
| C07 | 正式源Excel先dry-run后写/导出，稳定数字ID/语言NumID，生成物不手写、既有翻译及GUID保留 | 未验 |
| C08 | prefab/Metadata/序列化引用及Inspector实际选择检查，组件非空且正确；正式工具记录，禁止YAML拼接 | 未验 |
| C09 | Unity实际编译/Console0错，Assets/Editor与共享GamePlugin依赖纳入，不能仅离线DLL证明 | 未验 |
| C10 | 所有新增层次/字段/catch有真实需求，原作直接Try/bool/out结构人工审阅；无任务ID特判/补值作弊 | 未验 |

## 共存及保护回归

| ID | 判据 | 当前状态 |
| --- | --- | --- |
| J01 | 最终实际A+B共存候选，部署上限/税率→固定及现随机副本真实资格/结算；唯一Snapshot/Commit | 未验 |
| J02 | 早期自然101004入口→六成员集结→冻结战报→实际播放→获胜/首奖/收据→回城→完整重启 | 已验功能：102552早期基线；UI动态媒体未签，最终共存需按差异复核 |
| J03 | 旅店与医院各升级后真实价格/减时/容量、已付服务/排队/实际HP保留 | 未验 |
| J04 | 60005墓地原066建造/死亡/免费及付费复活回归，实际HP与所有权不被副本结果覆盖 | 未验 |
| J05 | 066探索门槛、唯一unlockedAreas、日期/通关、整数HP及恢复；复用未变证据须注明最终差异依据 | 未验 |
| J06 | 最终哈希、原始CLI/账本/视频索引、缺陷及影响复验、三签、原档恢复、后继接口完整 | 未验 |

## 已独立核的原方法事实（非产品签收）

- BuildingData：`LevelId=Id*1000+Level`、Next为+1、IsMax看next缺失、IsUnlock看Level>0；UpdateUpgrade与FinishUpgrade不代表服务端扣费实现。
- BuildingProxy：Construct/Upgrade请求成功仅更新date line并通知Start，Finish notice更新等级后通知；Forge类完成ShowUpgradeView；其AchieveUpgradeCost遍历所有原成本。
- PlayerProxy：RequestGuildLevelUpgrade由ack.level提交并RefreshGuildData；红点读next级NeedItem及UpgradeCondition；MapId读实际area集合、ChapterTask读FinishedChapterTasks、GuildLevel阈值、PassedBoss读passedFixBoss。
- UIBuildingPanel：最高级/条件/成本三态；原UI只展示第一个成本，目标仍须完整显示实际多项成本并记录必要适配。
- UIShopUpgradeView：`current.NormalFormula.Except(previous.NormalFormula)`，0级旧集合为空。
- BaseBuildingController：SwitchModel先加载新模型再销毁旧；OnDispose关闭挂件/销毁模型；PlayConstructEffect原3秒与表内升级0秒属不同阶段。
- BuildingInteractiveModule追加调用链核对：OpenBuilding唯一调用为CreateBuildingEntranceBubble.OnEnter；TriggerEnter在opBubble.visible时隐藏entrance。未建自然修复验opbubble/移动/飞币；type3仅保留原OpenBuilding分支契约，不把分支存在推成已证实的自然第二入口。此前“两入口”的摘要推论已在OFFLINE-REVIEW-R01明确纠正。
- UIGuildUpgradeView：当前级徽章/level图、上一等级Icons、新级UnlockDesc；不能把所有旧描述当作当前实际DeployHero等参数。

最终实现、实际配置及目标框架对应继续逐项补证；以上不声称原服务端源码存在、原动态实测或所有参考文件全文审核。

独立原表证据位于主产品 `client/Library/GameCLI/BuildingSystem/acceptance/baseline101004-r01/original-configuration-read-r01.json` 与 `mainline-reference-read-r01.json`：tbbuilding21、tbbuildinglevel489、tbguildlevel39、tbtask1397；五建筑54条ForgeEffect/400条CostEffect，实际四类条件与全表0升级时间已核。主线通过tbchaptertask的114章/754任务位置过滤后才得84/38；全tbtask的129/43不能误作为本轮主线数。

目标基线机制已实际读取：HomeVillageEntity.Snapshot深复制，UpgradeBuilding在副本调用BuildingEntity.Upgrade后唯一Commit持久化并Restore集合；现村落升级缺expectedLevel，成本未聚合及0级建造等缺口留待开发候选，未给旧实现豁免。目标UIWidget.Ref完成Metadata/VM初始化后Bind；Unref只释放同一VM。目标UISystem.OpenWidget<T>异步回调并非即时完成，LoadAsyncWidget以loadingMap请求身份拦迟到；CloseWidget(Type[])逐个Type关闭后立即complete，不表示关闭动画完成。新产品不可再镜像这些取消/完成状态。

development ShopEntity.SelectProduct/ConfirmPurchase及ShopSystem.OnDetive实际核到重校验、消费pending及数组关闭的机制；参考旧ShopSystem仍有lambda订阅/重复IsActive等与最新规范冲突，仅复用机制，不复制过期写法。源码漂移原始输出 `baseline101004-r01/development-source-drift.json`，stale未刷新。

早期完整自然101004功能及原档恢复见 [EARLY-BASELINE-R.md](EARLY-BASELINE-R.md)。它不能签V/B/U/C最终交付；本轮baseline独占已于02:30Z后明确归还A，未再调用Unity。

03:11Z后新增只读证据：外部27源针对当前主Assembly-CSharp预编译exit0，仍为preview、不含冻结候选签收；独立已安装export审计39/464行的6778项通过，并明确旅店/医院两项历史页面ConversationID列与原building引导字段非同语义，固定共同基线保留。具体源/新值/哈希、前轮工具失配和未验边界见TOOLS-R02。源Excel、native资产、Mono夹具、自然链新UI与最终共存仍未签。


## 早期候选限定运行 03:57Z

见 `EARLY-GROWTH-R.md` 和其原始Library报告。8412文件manifest903180…；lease已归还。B09/B10/B11/B12/B18及V12有对应的独立早期规则/自然事务子证据，不能覆盖这些完整条目最终签。实际链为旧收入17领取后19927→真实购物1097不足拒绝→真实新餐17收入1114→1100升级剩14→原结果/重开/完整重启；不是预设1090/7。五组isolated规则全部passed，临时Config引用finally exact恢复、同帧live/typed/native不变。122参数真实Apply通过，旧字段仅JSON默认值边界，不签实际服务迁移。

U08在本候选有厨房关闭后HUD/底导航未恢复的媒体失败，root已源定位并退UI开发；世界原shader语义也有已知失败，均须新候选复验。其余最终三签继续未签。原档033513Z完整7值恢复，Stopped/unpaused/no transition/无activeBackup，8412文件零漂移；R归还后无Unity调用。


## 剩余机制子批04:33Z

见REMAINING-COVERAGE-R01.md。8814文件manifest9551b5…，042722Z最新保护7值已精确恢复且lease已归还。39实际只读投影/前置、实际DeployHero与Tax纯消费者、2100实际服务报价、HP纯边界共551原始行全部通过；每组同帧live/typed/full-native及原配置引用/值exact。不得把551行说成551自然场景，也不覆盖实际村落支付/税路/在途服务/完整迁移。V02/V03/V07/V08/V09/V10、B15/B16及HP子判据有该限定机制证据，最终完整条目仍未签。HUD/新shader动态/首建取消/安全区等本子批未跑。旧210规则+自然15按冻结source-impact逐文件未变部分复用；HomeSystem/InnWorldView变化部分另验。
