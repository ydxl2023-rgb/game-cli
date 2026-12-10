# MW-065 独立代码/配置审阅 R3

2026-12-09。审阅者 `/root/hospital_code_r3` 未参与产品实现。本轮只读产品、原作、框架和源表，只在本目录写验收工具和报告；没有操作 Unity、Play、用户存档、Excel、资源或 Git 提交。

当前结论：candidate01 的列举文件及政策依赖完全一致，运行时规范/架构和完整配置静态核验通过；新增世界 Editor 作者有一个 OX018 error（H-R3-01），R2另发现关闭路径未显式释放子绑定（H-R2-12），R3已独立核实，均已退开发，最终代码规范签字等待修复候选。本文不签功能或原过程/UI动态，不将 R/R2 的实际操作当作自己的操作。

## 候选身份检查

`client/Library/GameCLI/HospitalSystem/candidate01/manifest.json` SHA256 `cd9bd3062cec9c1cbdbdaf03c088451ad39b270076d04c18c7e53330d1fafafa`。独立读取每项实际字节，6819 项产品/交付文件与6项绝对路径 policyDependencies 均满足哈希及字节数，差异0。原件 `candidate01-manifest-check.json`，重放 `python -X utf8 check_candidate.py candidate01`。

该检查证明 manifest 列举输入当前一致；不把哈希验证宣称为未列举文件的完备性、运行装配或业务正确性。

## 当前代码检查

- 当前正式 CLI：全项目 `verify code` passed，237份运行时手写源、0 error、9 review；`--system Hospital` passed，16份（含共享入口）；`verify architecture` passed，288份。规则 `oathx-code/13`，policy SHA256 `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。
- 原件 `current-code.json`、`current-hospital-code.json`、`current-architecture.json` 及后两项 stdout。使用本机既有 .NET8 目标检查器、`DOTNET_ROLL_FORWARD=Major`，未安装 SDK。
- 默认 style 范围不含 Editor，因此额外以相同 `analyzeCode` 检查 `MiniwowHospitalSystemSetup.cs`、`MiniwowHospitalWorldSetup.cs`。`editor-author-style.json`：1 error，1 review。H-R3-01 是世界作者第104行：多行 evidence 初始化与后续 if 之间缺空行（OX018）；已退开发。第108行 OX015 是停止 Editor 制作阶段在医院专属父级查已有实例，非运行时固定 UI 引用补找，人工接受。
- 全项目其余9项 review 来自既有入口/通用模块的可选参数、配置资源失败或未激活预处理分支，没有医院新增的错误。`GamePlugin.ReadConfigFiles` 的 null/empty 表示真实配置失败；`HomeScene.Initialize` 的无上下文/必需场景绑定表示初始化失败；`BuildingEntity.GetUpgradeRequirement` 的 unlockedAreas 缺失按已批准未来地区未交付保持锁定。未将其余无关历史模块扩大为全量独立语义签字。

静态边界：Roslyn 源语法/符号检查不载入 Unity 程序集，不证明编译、反射和所有动态分派；默认活动预处理分支、直接基类分析及系统目录边界限制保留在报告中。生成配置、第三方、包源码不作为产品 style 范围。OX031 命名另含自有 Editor/资源。实测 Unity 编译/Console/生命周期、引用非空、点击/多分辨率和录像由 R/R2 独立矩阵签署。

## 方法与职责人工审阅

全文逐方法阅读 HospitalEntity、HospitalSystem、医院各 UI/VM/事件、HeroEntity/HeroCollectionEntity、HomeVillageEntity.Hospital、HomeHospitalRuntime、HomeHospitalWorldView。HomeVillageEntity 阅读构造迁移、Snapshot/Commit、本人钱包、旧手动入口、收入领取和购装提交；HomeVillageRuntime 阅读新增医院附件及完整 Tick/Release/路由顺序。Explore/Inn/Battle/税/购装与 HomeRuntime/HomeSystem/HomeScene 按本次 diff 及实际相关方法/调用方审阅，未声称这些历史文件全部逐行审计。两个 Editor 作者阅读正式制作、导入/保存、序列化绑定、Metadata、请求清理和本次UI增量方法。`preservation-and-sources.json` 保存本次方法审阅相关31份源身份；身份清单不替代上述阅读边界。

|契约|实际方法及静态结论|
|---|---|
|职责与原风格|HospitalEntity 使用普通 bool/Try/out、近处拒绝、直接成功路径；没有新服务框架、第二库存、个人钱包、HP真值或 UI generation。HospitalSystem 只编排实体、事件、协程与 Widget API，不读取 VM；UI 强类型 Invalidate 和本地显示选择/句柄。UI请求集中于 UIHospital 主文件、UIRequestEvent/Send；跨 System 经事件，无具体业务System引用。|
|健康与身份|Hero.ReadHealth 唯一读取主 healthPercent/非主 recruit.health；缺覆盖沿正式 RecruitHero 初值。RecoverHealth 只增加存活英雄的百分比点并封顶100、返回实际值；不用 stamina 的 Ceil。HeroCollection 直接以真实 id 恢复同一聚合，不伪造主档。未来long HP精度边界已明确。|
|资格与容量|Request 拒绝未拥有/未确认/死/满/away/旅店已服务/重复访问；>80 只允许 primary 的首次参数，生产调用方只从 tracked60104给此参数。Waiting不收费；GoingToHealing预留，实际到院以visitId/heroId/phase再核存活、库存、最终个人价格、开放与容量。没有FIFO保证。|
|单次付款与完成|Home wrapper先 Snapshot，Entity在同候选扣本人币、扣实际药、加医院收入、冻结药效/价格/时间并设Healing，再单 Commit。截止只对Healing处理，receipt防二次恢复，实际增量/计数/Leaving同提交。UI飞料只有表现。checked溢出先于发布候选，不把中间快照写回live。|
|旧档|Migrate仅 hospital null；旧主 health/deadline/药币/收入/收据不改。legacy保留原旧实现首service读法，paidGold0不重播付款。旧crafts只映射真实历史首药77101。主旧恢复字段是兼容投影，没有另起PlayerPrefs键。|
|自动生产|一条当前work身份/产物/在线截止；到期重新核开放配方、目标<10、原料，按原Goods顺序一次1:1。手动和消费均通过同聚合；开关/附件边界清未提交工作，关页只清显示。重登先 ResetHospitalOnlineWork，不追离线批次；付费 deadline独立保留。|
|退出和迟到|OnDetive先退订再 UninstallHospital：停协程、清自动未提交工作、ReleaseUnpaid、事件清实际Home路由，付费保留。关闭本系统两个页面用局部Type数组。实际HeroArrived/IncomeEntered先以当前HomeRuntime OwnsHospitalRoute鉴别，患者再核visit/phase；飞币以当前presentation引用+持久receipt防重。|
|仲裁|Home Tick先 Inn/Hospital.RetireRoutes，之后探索/购装召回/dispatch/税/购装/旅店/医院；旧动作先清再安装新动作。医院等待让税购装/away/gathering，预留/付费/出院保护；Inn等待读 Hospital.IsVisiting，Explore Begin/Eligible排未结束治疗；Battle排IsServing，允许未付等待让集结。购装0.5秒/原等待与独立反馈代码保持。|
|世界与UI生命周期|原三点/原NavMesh实际FollowRoute与末角到达，失败通知返回等待释放。Healing进原内点/现Shape隐藏，Leaving用原医院负z+45度偏移并启动独立HP浮字，Complete不截浮字。零秒GoingToHealing→Leaving也触发实际新付款浮字，冷恢复paid不重播。列表保留VM身份；素材路径用现SyncSprite；正常结束每次飞料独立Unref/Destroy。**candidate01关页清理未成立**：清表现仅在Deactive，实际非cache关闭只Unref；H-R2-12已退开发，待candidate02。|
|来源泡与门禁|六药材配置SourceGuideID/文本/阶/品质来自原条目；CanNavigateMaterialSource重核现Shop可用及实际GetOffers.ItemID，未来五档没有offer就禁跳。System重核materialId后发真实ContextGuide，不授料/不购买；泡继承已存在SafeAreaLayout的safeViewport，外点全屏关闭。|
|任务与收入|product crafts按真实产物ID；旧VillageTaskObservations不再把全局crafts/主恢复布尔广播给对应任务。UseCostItem在真实截止完成计数，ReceiveBuildingGold在非空真实收据提交计数。收入领取以先前冻结amount扣医院收入、加玩家金币、计数和receipt单提交，后来收入留院。无特定task强制完成。|

不以静态分析保证真实3+1、所有唤醒竞争、完整重启、动画时点或多尺寸点击。这些是 R/R2 的必需实际用例。

## 原机制与框架检查

已读共享 development-rules/AUTHOR-STYLE、development README/SYSTEMS/FRAMEWORK/CONFIGURATION、Core/Entity/Widget/Extension、医院专属 acceptance、产品运行时约定、完整计划第5节、医院机制/恢复/缺陷及Home/Inn既有职责契约。

独立源码漂移检查为 stale/559，原件 `source-drift.txt`；不刷新来源baseline。实际读取原ConsumableProxy恢复/销毁、Start/Finish、价格/减时/尾对齐/原序选药、BuildingHeroStateGotoHealing/Queue/Healing完整过程及BuildingHero消费/回城/唤醒分支。原检查基础价有缺口，目标在实际付款用最终RoundToInt价复核；批准六档5/5/15/50/80/100、本地自动3秒到10、整数HP百分比/隐藏是明确产品差异，不冒称原服务端实现。

development ShopEntity.SelectProduct/ConfirmPurchase/CancelPurchase实际方法：确认重核库存/余额/溢出，选择一次消费；ShopSystem.Refresh/OnDetive：Widget强类型输入、所属页面清理。保留机制，不复制演示经济或旧lambda订阅。

目标实际读 UISystem.OpenWidget<T>(Action<T>,Transform)、泛型/Type LoadAsyncWidget、CloseWidget(Type[]/Type)、UIWidget.Ref/Bind/Unref/Send、SyncScrollRect/SyncGroup、FancyGrid同步、XCoroutine.Run/Stop、XEventModule.Subscribe/Trigger与XEntityManager.Query/TryGet。Close先撤 loadingMap，迟到回调不创建旧页；Close数组完成只代表逐个发出关闭。Query缺失抛异常，当前已装配必需实体不引入无意义默认兜底；Subscribe目标只有void委托，不套用其他产品bool重载。SyncScrollRect模板为Viewport直接孩子，删除按VM身份，原Y排序不把显示索引当业务ID；医院复用现列表，没有重造。

R2指出关闭清理后，R3另读 `FinalizeCloseWidget`/`IWidget.Close`/`UIWidget.ReleaseBinding`完整实际链：cache=false只调用Unref与Destroy，不调用Deactive；SyncScrollRect.UnSync遍历绑定components且只处理IWidget，实际ScrollRect不触发逐cell解绑。故candidate01不能用Deactive代码证明真实关闭已取消飞料并释放各列表元素。此前R3报告表述据Deactive推断过宽，已纠正保留本说明；等待开发将本页自有清理放Unref、显式倒序移除三VList以触发当前Remove身份解绑，再base.Unref，不改框架或经济。

AUTHOR-STYLE来源表中旧机器 `G:/Oathxs/.../LoginSystem.cs` 本机不存在，未伪称重新读到该原文件；风格约定使用已读的AUTHOR-STYLE基准，具体本轮机制另以上述当前可读development、Miniwow原反编译和目标包实际方法核实。没有据旧路径不可用刷新来源哈希。

## 配置独立检查

阅读完整 `configuration/verify_export.py` 后独立只读执行，原件 `configuration-verification.json`。passed：原200Level/1050Goods、200成本/21条件、所有原字段/原药材及药品ID和顺序；51级后150项已批准恢复修正；150零秒组合；1/2/11/21/31/41/51/200代表计算、原float32 RoundToInt最终价和Time−CutSeconds；正式Excel对已安装bytes逐字段一致；13张原图字节SHA/meta存在；六药材真实原Jump Id1022001/Desc商人、Tier和品质框；3秒/目标10/1:1源配置；10条稳定CommonText均能按实际CommonText.Get契约解析。

candidate02阶段纠正此处“最终价”表述：本Python逐步float32计算是预览，不能当当前Unity/Mono的精确实付期望。R实际Native原表+Mathf原式1050报价0差异，七处半值边界与Python预览存在1金币差，明细和证据归属见 `CANDIDATE02-CODE-SIGNOFF-R3.md`。源/导出原字段一致、产品保持原C#表达式的静态结论仍有效，未改产品/冻结工具；不将Python预览相等误写为所有Native报价相等。

读取本轮源合并脚本、原生Excel复用执行机制、正式导出及UGUI/native/Metadata dry-run→write脚本；没有手改配置生成代码或Unity YAML的交付机制。这里验证源/导出一致和工具职责，实际制作执行和引用有效性由原生报告/编译及R运行证据承担。

另独立从Git HEAD读取旧propLanguage.xlsx字节，以稳定NumID核所有1736旧数据行及全部外语列：精确保留，当前1742行；headers也精确相同。报告 `preservation-and-sources.json`。首次验收工具误用Excel行位置比对，插入新CommonText语言行使1096位置不同；失败原件 `preservation-and-sources-row-position-failure.json` 保留，随后按稳定ID核实。这是验收方法修正，不是产品损失或修复，产品文件未写。数据/源表的原两处空字符串归一化、e2cs新增后续列展开及CommonText旧dimension边界在正式校验中显式记录。

## 必须留待其他签署的部分

本轮无Unity编译、Console、存档保护/恢复、真实指针、真实治疗链、48功能矩阵、录屏scan/inspect或适配执行。未代签R或R2；未以early02替代最终候选。candidate01仍有 H-R3-01及H-R2-12，等待开发集中修复、candidate02逐hash和影响复验后才签规范类别。

本次辅助命令有一次Python打印报告的comprehension语法错误及一次Windows rg显式通配路径无效，均只读且立即改正，不属产品失败。没有因此改变产品或清理原件。
