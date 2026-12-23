# 第三批第三步 · MW-044、MW-045 圣印装配与强化

将下方完整代码块复制到新的 Miniwow 开发会话。

```text
继续 Miniwow 工程开发。执行第三批第三步，MW-044 圣印获得、装配与属性，MW-045 圣印强化，两单按一个完整系统开发、集成和独立整体验收。同步接通第 15 章第 5 项 61505，保证玩家能从圣印塔领奖，经正常府邸入口装配、强化圣印，属性真实进入战斗，主线可手领并完整重启恢复。直接完成开发、正式配表、原生资源、独立验收、集中修复及工单回读，不只交方案。常规技术决策自主处理。完成后停止，不开启第 16 章或执行 MW-055 集中配表。

一、工程与前置

根目录 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，唯一 Unity 工程为产品下 client。使用最新 pwsh.exe。先读根与产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、根 skills/oathx/development-rules/SKILL.md、skills/oathx/references/development/README.md 及实际相关 CONFIGURATION、SYSTEMS、FRAMEWORK 章节和模块技能。Unity 实现前运行源码漂移检查，实读参考方法、目标框架重载、成功调用与失败取消、清理路径。先核变化再更新过期结论，禁止直接刷新基线。

实读 tools/development-tasks 下 DEVELOPMENT-WORKFLOW.md 全文，特别是 2026-12-16 基础系统与章节入口同步交付规则，以及 README.md、SYSTEM-DEVELOPMENT-ROADMAP.md、CHAPTER-CAPABILITY-PLAN.md 和 chapter-task-capabilities.csv。用 tasks-db.mjs --check、--ready、--get 核 MW-044、045、043、047、063、068、070、076、077、055 的状态、定义、依赖、验收条款和历史轮次。045 依赖 044，按路线图先建立实例与装配契约，再接强化，两单统一交付、分别按证据结案。核 HEAD、用户修改、当前 Unity 操作者与已批准差异。保护已有成果。

读 tools/tower-system/README.md、ROUNDS.md、config/README.md、chapter、ui、independent 原始基线及两轮结论，tools/arena-system/ACCESS.md、tools/continuous-01-14/INPUT.md、tools/task-dialogue-guide-foundation/ 下 DELIVERY、DEFERRED、GUIDE、SAVE 及 matrix，核最新战斗、英雄、装备、经济、任务、存档、活动和适配实现。圣印塔两单已通过，复用有效证据，不重置其验收轮次。全量检查已有历史问题先核基线，新增问题与遗留分列。

二、实际核查原版依据

开发者与独立验收者分别实读 research/code-study/managed/decompiled/HotUpdate/Zombie 下 StatueProxy.cs、UILordMainView.cs、UIStatueMainCom.cs、UIStatueEquipAndRuneCom.cs、UIStatueChangeView.cs、UIStatueStrengthenCom.cs、UIStatueUpgradeCom.cs、UIStatueDetailCom.cs、UIStatueDetailView.cs、UIStatuePreviewView.cs、UIDecomposeStatueView.cs、UICommonStatue.cs 及真实调用方。核 UIMainView、TaskProxy、GuideManager、PlayerProxy、DungeonProxy、物品、背包、英雄属性与战斗消费者，实读对应 zfoocs 请求、响应、Meta、事件和错误清理。核府邸、Lord、Main、奖励、背包和属性相关原 FairyGUI 布局、图片、图集、字体、转场、特效和动态资料。缺原件先用项目资源索引和现有拉包解码工具检索，保留版本依据。原实拍缺失时明确原组件与方法可证明的范围。

实读 research/config-study/tables 下 tbtotem、tbstatuepart、tbtotemattributelib、tbtotemrune、tbtotemenergyattribute、tbitem、tbattribute、tbfeatureunlock、tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbglobal、tblanguage 及实际引用表。重新核 1600 条圣印定义、20 阶、5 部位、每部位每阶 16 个品质级别，2000 条部位配置、300 条属性库。核 Part、Tier、Quality、MaxQuality、NextId、Slot、PromotionCost、Disassembly、Attribute、AddNum、AttrRandom、Lv、Cost 的实际含义。区分装备部位、实例、强化等级、品质晋升、符文槽和能量。检查符文表及共用组件的真实开放与调用。本次只做圣印系统及其必要接口，独立符文合成、能量等未获授权的新玩法不自动扩做，不展示虚假可用入口。

对原服务端独有的随机词条、属性公式、快速强化分配与计数、晋升材料、分解返还、装配限制、旧实例迁移等，先查原方法、协议、表和既有批准。若仍有影响产品结果的缺口，集中给出原依据、可选方案、建议及影响并询问，继续其他可执行工作。不得仅按字段名或任务文字猜算法，不重复确认已批准规则。

三、接续第 15 章和既有圣印库存

1. 当前原序前四项为 61501、61502、61506、61507。正式追加第 5 项 61505，完整顺序为 61501 → 61502 → 61506 → 61507 → 61505，NextChapterID 保持 0。同步正式 Excel、导出物、相关章节校验器和运行时检查，后续章节保留原定义。核第 15 章旧四项全领、61507 待领、进行中及新进入该章时的承接，缺项只创建一次，保留已领、进度、激活基线、历史收据和经济状态。回归 61506 开塔与 61507 首层胜利。
2. 功能开放查 tbfeatureunlock 1021 Statue、原任务 61507、Function_22 及弹窗调用。核真实开放节点和府邸入口。区分 1040 RunesTower 与圣印功能，不能只按章号开放。61505 目标为装配 1 个绿色圣印，核 HaveStatueNumber 的两个参数均为 1、目标值 1、引导 1031001 和原奖励，按真实条件达成后手领，末章全领重启不派 16 章。
3. 复用 HomeVillageSave.totems、lastTotemId、HomeVillageEntity.ReadTotems、Grant、GiveTotems 和现有经济候选及提交机制。保留每个实例的 id、defId、receipt 和历史状态。旧 heroId=0 代表旧版本未装配，不能仅凭这个字段推断原版圣印绑定某名英雄。按 StatueProxy.equipedStatues、parts、协议和属性消费者定义村庄归属、部位与生效对象，不能建立第二套库存。
4. 保留圣印塔已批准的首通、扫荡、抽取权重与固定奖励分账。首层首通奖励和随机掉落独立于 task:61507。核 61507→610102→10102、62001→620102→20102、62201→630102→30102 三条 GiveTotemEffect 链。验证奖励整批原子到账、AutoUse、实例唯一、重复领取、中断恢复、错误引用拒绝；不能只往普通背包加数量。前两层及扫荡历史验证中的 6 枚仅为当时样本，不假定当前用户档库存相同。
5. 10102 的物品显示品质 1、定义品质 2、Slot=5、AddNum=0。核 GetQualityByQualityLevel、基础品质及 +1 变体映射，明确 HaveStatueNumber 是指定品质还是至少该品质、部位与阶级参数如何消费。不要直接比较错误枚举。新旧实例的随机属性按证据生成并稳定保存，重开、换装、重启不得重复抽取、重复赋值或丢失。

四、完整开发范围

1. 府邸入口、页签与主界面。核真实主城点击、开放与锁定、页签顺序、首次和再次进入、列表复用、筛选排序、空状态、品质边框、等级、部位、详情、属性总览、红点、按钮状态、动画、关闭返回、重入、资源释放及迟到回调。按原版组件和实际调用还原，不自创面板或交互。
2. 获得与装配。核 RequestStatueInit、RequestTotemReplace、实际卸下或替换路径、确认弹窗、背包和当前部位同步。覆盖空位首次装配、相同定义不同实例、同部位替换、重复点击、跨部位不合法请求、取消、旧实例回包、卸下与重新装备。原版没有独立卸下按钮时按实际调用实现并记录依据。防止单实例重复占位或同一部位并存多件。
3. 部位强化。核 UIStatueStrengthenCom、RequestStatuePartUpGrade、RequestStatuePartQuick、StrengthenStatuePartFinish。按当前部位 defId 查 tbstatuepart 的 Cost、等级、属性及后继，校验所有资源和等级上限。实现单次和快速强化、可强化提示、无可强化部位、资源不足、快速操作多项结果、增量反馈、刷新及持久化。核强化是否保留在部位、换装后如何生效。至少两部位、两个有效等级和两种余额边界由配置驱动。
4. 区分单枚升级与部位强化。核 UIStatueUpgradeCom、RequestTotemUpGrade、RequestTotemDecompose 和相关真实开放路径。按本版实际启用范围实现晋升、材料选择与扣除、预览、上限、分解与返还、已装配保护、批量操作、取消及恢复。逐项说明是否参与 CumulativeStatueUpGrade，不把换装、晋升或动画回调自动当强化。禁止吞材料、重复消耗、重复返还。
5. 属性与战斗。查 RequestStatueTotalAttribute、RequestStatueTotemRuneAttribute 及真正的角色、编队、战斗数据入口。核基础属性、强化属性、随机词条、百分比与固定值、适用职业或对象、强化和替换时的叠加顺序、取整及溢出。实际接入现有英雄属性、战力及受影响的固定战斗、圣印塔、竞技场等真实消费者。用同一英雄或阵容的前后值、战前输入和真实战报验证。卸下、替换、重复刷新及重启不能重复叠加，已冻结战报不追溯修改。不得仅修改 UI 数值。
6. 任务与引导。按原表核五个位置。61505、62002、62202 为真实装配绿色圣印 1、2、3 个，61802、62402 为累计强化 1、2 次。核当前值、已完成待领取、历史累计及重复收据，快速强化按原业务口径计数。持有、预览、取消、失败、单纯开页不误计。所有 ID 仅用于定位，禁止任务专用代码。
7. 核 1031001～1031005，主城 Tabs/1 → MansionFuncBtnsPanel/MansionFuncBtnList/0 → LordMainPage/pageList/0 → StatueMainCom/StatueEquipAndRuneCom/Bags/0 → StatueChangePage/NextStatueCom/ChangeBtn。核 1027001～1027005 从府邸到 ComponentTabs/1 和 StatueStrengthenCom/FastStrengthenBtn。验证原始条件、动态列表重排、实际射线、正确目标、等待重试、手指定位、遮罩、取消替换、返回和输入恢复。特别核塔随机奖励与固定绿色圣印同时入包时首项和引导是否正确，不能按 ID 强制选中。
8. 原任务 62202 的 1026001 引导通往宠物十抽，与圣印条件存在冲突。复核同版本原表、原方法、开放及调用路径，保留原始证据。未获明确依据或批准前不自行改绑、不增加宠物系统、不用抽宠事件代替装配成功。后续章节保留定义和联验条件，不为本次验证提前派发。

五、正式配置及存档

正式配置统一数字 ID、Excel 源表、官方导表及生成加载流程，复用塔已有圣印配置，明确单一数据来源。原生工具制作资源、预制及绑定，不手写生成代码、bytes 或 Unity YAML。核本次实际引用的原图、图标、字体、特效和 Shader。全表静态核查、隔离检查与实跑范围分列。必要代码归本基础系统，不留 MW-055 内容批首次开发。

复用现有持久化、经济事务和收据机制。完整保存实例、部位、等级、属性、材料、来源、强化累计与已消费状态。验证旧档迁移幂等、重入、失败拒绝、重复提交、跨键中断与恢复。不得清档、修改用户进度、伪造奖励、使用 GM 或调时冒充真实链。竞技场曾获本机改档授权仅限当次。合法历史档接续、自然新档与隔离检查分开记录。

六、独立整体验收

主 Agent 统一集成，安排与实施者分离的独立验收者分别核业务账本、原 UI 及动态、代码规范架构、存档迁移和恢复。Unity 始终由唯一操作者控制。正式验收前集中验证所有实际工具链，读取 tools/continuous-01-14/INPUT.md，登录换档或重启后先处理真实顶层自动弹窗，再等待主城输入。核页面就绪、真实射线、DTO、Int64、实例 ID、经济收据、完整重启、录制、封片及异常清理。复用 start_capture/finish_capture MP4，以原片 PTS 对齐业务节点，慢取证移出短窗口。禁止边正式验边修工具或扩展无关通用框架。

至少跑通合法存档 → 圣印塔首层胜利 → 61507 手领固定 10102 → 圣印开放 → 61505 前往 → 府邸 → 真实装配 → 属性及任务更新 → 手领 → 完整重启。另验已领旧档接续、两种以上实例、换装与恢复、单次和快速强化、材料不足、战斗真实属性、再次获得、失败取消及防重。核挑战与扫荡奖励不会覆盖已装配实例。第 18 章未开放时从正常府邸入口验证强化，不能把未来主线自然计数签为已验。当前无合法输入的用例列明缺少条件，继续其他可执行项。

跑正式代码、架构、Unity 编译、Console 和人工审查。1080×1920、1080×2400 及安全区代表性实点，2160、2340 快速核几何。重点检查全屏背景与遮罩完整覆盖、长屏安全区、弹窗透叠、列表复用、强化反馈及切页返回，保留实际操作与数据证据。

MW-044、045 共用一份唯一轮次台账，先核已用次数，最多 3 轮含首轮。每个冻结候选只整批交接一次。跑完全部可执行项，普通问题继续无关用例，已确认阻断不空跑。产品失败、工具失败、业务未验、缺证分列。整批结束集中修复，仅复验失败、未验及受影响项，已通过未变证据直接复用。通过立即停止，达到上限安全收尾，不换号追加。

每次实跑保护当时最新用户全档和完整原生命名空间双镜像。取消或异常也必须封片、停用、逐值及哈希精确恢复。最终 Unity 停止且未暂停，无活动测试备份和录制进程。

七、交付

统一交付至产品 tools/statue-system/。包含正式实现、源表导出与原生资源、原方法字段及批准差异、圣印实例和属性计算契约、五项任务和引导矩阵、交易及存档迁移、战斗前后对照、每轮候选耗时与集中修复、独立结论、CLI/MP4/恢复证据索引、未验和外部阻断项。敏感存档和大体积原片留本地忽略目录。

按证据分别更新 MW-044、045 并回读，给 MW-055 留下第 15 章全领后的衔接、条件参数与后续联验要求。必要真实消费者、独立验收或全档恢复未通过时不得签整单 done。不代签其他系统，不自动 Git 提交、推送或发布。本次完成圣印系统和 15-5 后停止。
```
