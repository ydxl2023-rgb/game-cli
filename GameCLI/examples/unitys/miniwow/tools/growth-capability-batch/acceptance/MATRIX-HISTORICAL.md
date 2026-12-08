# Historical acceptance chronology; current conclusions are in MATRIX.md and ACCEPTANCE-SUMMARY.json

# MW-032 / MW-033 独立验收状态（未完成）

2026-12-07，R，C04独立实跑后退回M修复。用户最新明确不用Computer Use，R已恢复仅UnityCLI/真实射线/原生截图/录屏验收；三个C04 run均已封闭、当前无活动run，完整恢复本次2025用户保护后释放租约。总体仍incomplete，明确产品缺陷见CANDIDATE04-DEFECTS.json，不得标done。

依据：本轮用户完整定义、`tools/development-tasks/NEXT-GROWTH-CAPABILITY-PLAN.md`、`DEVELOPMENT-WORKFLOW.md` 第 3～6 节、项目技能、共享 development-rules、Home/Actor/Battle acceptance 技能。未变的既有购买、战报与税规则按实际哈希和依赖引用旧证据；不能把历史通过拼成当前候选全链通过。源码漂移仍 stale，559 个文件 / 196 处变化；未刷新基线。

## 冻结与开跑门槛

- M 提供冻结 manifest（源码、Excel、导出配置、资源）、哈希、逐项机制与批准差异、正常入口和当前合法检查点来源；配置与实际运行身份一致。
- 取得唯一 Unity 租约。任何导入、生成、编译、Play 与其他 Agent 串行；R 不修改产品交付。
- 使用 `tools/next-capability-batch/acceptance/protect_current_user.py` 的现有捕获流程保护测试开始时的完整 namespace；已停时不为捕获而启动 Play。若当前 Playing，先捕获 live/typed/native，再正常 Return、等 Runtime 0 和 Login、Stop、完整 native 和双备份。
- 每次换档 / 重启前后核候选、实际实体输入、页面和动画走帧、视口与后台渲染、正常入口和最上层射线。
- 当前只读持久档摘要见 `PREPARATION-NATIVE-SUMMARY.json`。它不是保护备份，不是活动 Play 的真实状态。旧历史保护目录绝不作为本轮恢复源。

## 功能与提交点

| ID | 输入与操作 | 必须验证的结果 | 当前状态 |
| --- | --- | --- | --- |
| E01 | 合法通关 101004 并领取首通奖励；或验证来源完整的真实检查点 | 83003 实际库存与领取收据相符，不能只查静态表 | 分项已验：337真实六章检查点/首通和60756收据、83003×1；173959与181906实际读取。不是仅据配置推获得 |
| E02 | 正常探索地图 → 等级页 | 当前 / 下级配置 ID、等级、当前行 UpgradeNeed、品质概率与库存正确，英雄经验独立 | C01/C02正常入口/当前下一行、成本与概率已验；C03更改弹窗后真实UI/背景/尺寸仍待补验 |
| E03 | 83003×1 手动升级区域 1 等级 1→2 | 一次扣费、等级提交、配置奖励 70008×50、成功页实际 dropList；任务观察仅业务成功后更新 | 173959及181906手动1→2、83003−1/70008+50、60757观察及领取已验；C03新成功弹窗未签 |
| E04 | 不足、重复点击、关页重开与完整 Stop/Play | 不足不变账本；重复不重复领奖；等级、库存、收据保持 | 分项：真实完整重启与19项声明边界已验；当前不足反馈/重复真实射线与新弹窗清理未完成 |
| E05 | 读取至少两条原等级行；未来级 / 缺行 / 封顶适用边界 | 成本与概率按配置解释；等级 2 不是每次绿色；无 60757 专用逻辑 | 175625的19项detached规则覆盖配置成本/权重/拒绝和号角边界；live/prefs不变；不冒充自然UI操作 |
| E06 | 正常角色持续探索 | 事件选择、实际移动、到达执行、行动力、产出、返回、重复按原输入与批准差异成立 | 184220：61观测/3次/60能量并返回；190742：44观测/新付费用餐后1次/20能量；185832初始断言错误保留；C03业务依赖未变可复用 |
| E07 | 执行前 / 提交前 / 提交后打断，Return / 重进 | 未完成不发奖励 / 计数 / 扣能；已提交不重复；路线、显示、回调按真实 owner 释放 | 193421 C03真实Executing剩6900.9176ms正常Return，无早提交；Stop/Play恢复5次/100能量且旧离场payload拒绝；5项detached规则另列。新弹窗中断资源未验 |
| B01 | 铁匠 1→2，60002002 | 70001−1100，PassedBoss101004 读取权威 passedStages；模型、页面和效果正确 | 175625/181906实际1→2扣1100及新配方；195318真实缺Boss域拒绝无变账本；条件文案投影名正确但截图裁切，UI failed-visible-clipping |
| B02 | 医院 1→2，60018002 | 70001−280，GuildLevel2；真实本级服务效果生效，不只改数字 | 190742实际1→2扣280、真实制药；声明伤患仅改health/recovery/deadline后实际走路/−1药/钱包−52/收入+52/4秒/满血并重启；不称自然受伤 |
| B03 | 条件拒绝、资源不足、重复、关页及重启 | 拒绝不扣费；零耗时只签零耗时代表；同一集合规则适配两建筑 | 分项已验两建筑零耗时成功/完整重启、真实Boss条件拒绝；资源0夹具仅安装未操作，不足/其它条件及重复仍待补证；不签全计时升级 |
| F01 | 真实达标、手领 60860 / 60861 | 原奖励 76005×8 / ×6，任务 / 经济收据一次；不伪造材料，不声称完整后续来源循环 | 175625/181906两条独立合法链真实手领60860得8爪、60861得6爪及收据；不称14爪可同档造两把 |
| F02 | 黑匠 2 读取首级 + 110101～110105 | 原职业、Tier、品质、属性、资格与制造 / 出售任务参数一致；无虚构英雄 10 级门槛 / 词缀 | 两真实制造链和配置解释已验：Tier1显示Lv10、无英雄10级门槛；首级+110101～110105；最终独立源风格/职责审查仍未完成 |
| F03 | 两个独立合法输入 run 分别制造首把不同职业实际绿色武器 | 125/110101 与 139/110104；各自正常领60860得8材料、真实制造/交易，原材料和金币扣费、实例、属性与计数正确；不称同档连续两把或76005后续循环 | 175625实际139/110104、181906实际125/110101，各独立337来源/正常买铜领爪制造；材料/实例/任务/持久已验；C03业务依赖未变可复用 |
| P01 | 实际英雄 / 装备预约；探索召回、适用交税、Point_60002 到达 | 预约不扣费 / 装配 / 加 sold；真实动作、原速度、服务优先级与到达条件保持 | 两实际交易链预约/移动/召回链有证据；新增持续探索召回由193421 detached原payload规则交叉；服务优先级旧C04精确依赖引用最终审计尚待完成 |
| P02 | 到达飞币后 0.5 秒统一提交 | 本人钱包、待收、装备实例、旧装回架与任务一次提交；后续 2 秒动作和 2+4 秒反馈完成 | 175625实际206帧、到达1766提交1776/0.5446763s；181906实际211帧、到达1783提交1791/0.5228778s，185售价/装备/任务一次、后续反馈清理已验 |
| P03 | 普通关页、退出、0.5 秒前取消、已提交后中断 / 重启 | 普通关页保预约；退出取消未成交；已成交保持；旧 A 不成交新 B | 两成功链普通关页/完整重启已验；退出/0.5秒前取消/旧A新B/服务竞争须完成历史C04精确依赖证据复用审计或按影响补验；本批prepared脚本未运行 |
| D01 | 真实事件来源生成绿色 201002 | 生成机会与品质抽取依据明确；非绿色保底；未知 Drop 不猜 | 184220真实完成普通事件后付费用餐生成绿色def2→201002；当前等级20/80权重机会为用户已批准本地差异，无绿保底/未知Drop补全 |
| D02 | 201002 正常地图入口、预览、部署、集结、战斗 | 实际原怪组 / 波次 / 模型；预览不扣号角，成功集结才扣；阵容与配置冻结、战报身份正确 | 184220实际绿色入口/集结/号角/冻结阵容/三路五波胜利、原怪组身份审计通过；C03业务依赖未变可复用 |
| D03 | 胜 / 负 / 取消 / 重复完成、回城、税和事件手领 | 已批准本地 Gold / 税规则、实际回城到税点提交；事件原 40 钻 / 1000 金币一次手领；随机不污染固定首通 | 183129普通胜利/184220绿色胜利回城交税/收税/40钻1000金事件手领及60758手领已验；失败/取消/重复的旧证据依赖引用仍待最终核定 |
| D04 | 旧 rule2/3 与 format3/4/5 档、重启恢复 | 旧战报 / 实例 / 收据保留，未变精确复用证据，变更依赖重新测试 | 193421四份旧档ArchiveRoundTrip均保旧字段/Canonical/Playback定义/live不变；真实绿色战报完整重启状态保留；不据此泛称全部旧档全链通过 |
| H01 | 原地图号角入口 → 原号角页 → 100钻买1 | 显示真实库存/20上限/日剩余10、正确扣钻与+1、实际成功奖励页；不足/上限/日限拒绝；重复purchaseId不再加，完整重启保持 | 190742正常地图100钻→1号角/收据/实际奖励页与重启已验；19 detached规则覆盖不足/容量/日限/重复；C03实际负反馈和新奖励页未验 |
| H02 | 声明时间边界 / 旧档迁移 | 用户确认UTC+8 00:00重置、每3600秒回1、旧档初次从now起；边界夹具不称自然等待3600秒，不改真实用户时间 | 175625的19 detached边界覆盖原号角UTC+8午夜/3600秒/旧档首接管，不改用户时钟；未声称自然等待一小时 |

## UI / 动态 / 规范分别判定

| 类别 | 验收方式 | 当前状态 |
| --- | --- | --- |
| 页面来源 | 原页面代码、FGUI 组件 / 素材到正式 Unity 路径与 GUID；相同业务状态对照主要分区和素材 | 原机制/资源记录已读，C03条件名UI failed-visible-clipping；五弹窗新截图背景及原入场的实际比对未完成 |
| 实际 Inspector | 用现有 WidgetInspectorReviewObserver.Select 选择当前正式 prefab 的页面及相关子Widget，再实际查看 Inspector 的 Metadata/目标组件与 Console；只读 Snapshot 不代替实际检查 | incomplete：用户已改为不用CU；真正Metadata CustomEditor的原生Layout/Repaint、前后字段及Selection/EditorPrefs稳定测试工具已外部编译，未执行；只读结构不替代GUI副作用 |
| 1080×1920 / 2400 | MatchWidth=0，完整页面和代表安全区真实射线点击、返回 / 重开；不裁关键内容 | incomplete：C04原用户条件行六视口原生PNG/真实射线/字号28/单行已通过；五Popup全端点/安全区仍待C05 |
| 2160 / 2340 | 快速几何核对锚点、伸缩、主要分区与背景；不重复全业务链 | incomplete：C04原条件行2160/2340有真实几何与原生图且通过；五Popup其它区域仍未完成 |
| 动态 | 实际操作同步分段录屏；可解码 / 完整画面 / 当前帧；analyze-video quick + ui-motion 先 scan、聚合图与时间索引，再 inspect 具体疑点 | 独立媒体已通过C04条件行六视口，MEDIA03解除；MEDIA04确认等级/号角Tips宽0竖排，无横向原背景，MEDIA02不通过；五Popup MEDIA01待复验；实际交易/绿色/持续探索/治疗分项已阅；C03五弹窗动态仍缺 |
| 时点与账本 | 视频与真实 actor / owner 时钟、库存 / 装备 / 任务 / 战报 / 收据相互印证，不从缩略图推精确 0.5 秒 | 两交易0.5秒实体trace、绿色税/奖励审计、193421中断/重启计数产出交叉已验；媒体仅支持片段内动作，不代签精确时点或片段外重启 |
| 代码 | 当前 verify code 整项目含 GamePlugin / RuntimeSystem、规则版本 / 哈希、人工 review 项；职责和原作简洁风格另审 | M提交C04当前code200份静态通过；R已独立审职责/原风格与9项review并留源哈希；C05变更及实际绑定/Inspector清理未签，不以实现者审查代独立 |
| 架构与编译 | verify architecture；Unity 编译、Console；生成绑定、资源和回调释放按实际差异审查 | M的C04 architecture251份/11系统0问题、最终编译/Console0有原始证据；C04新Tips实跑发现真实布局/Canvas问题，五Popup/RT/挂起取消仍待C05 |
| 用户档恢复 | 正常 Return → Runtime 0 / Login → 停写回和缓存恢复 → Stop → 本次完整 native 逐值与哈希一致；无活动 backup | 已验：各封闭run本次保护恢复；195318取消后escape-safety/r01确认当前精确等于已安装资源夹具/Runtime0/Login，恢复1930全namespace7/原始dual，无activebackup，Stopped/unpaused。未继续业务 |

## 当前封闭证据与复用边界

`RUN-INDEX.json`现列14个封闭run，无activeRun。编号以下指`client/Library/GameCLI/MultiPartyBattle/acceptance/`下完整时间前缀；原始失败、收据、夹具来源和恢复结果均保留，不能删失败后拼成整体通过。

- 173959 C01：真实探索升级/60757，铁匠按钮不可点产品缺陷；175625 C02修复后从真实checkpoint续接139首把；181906另一个独立337来源完成125首把。180538/181126为业务前观察工具启动失败。
- 183129 C02：普通副本真实胜利后外部工具错用碰撞中心导航；184220保留成果续接绿色201002全链及3次持续产出。其末尾通用关页工具没关UIInn导致MapClick不可用，媒体已排除产品“关不掉Inn”的指控，后于190742真实特定CloseClick通过。
- 185832 C02：重启已结算上次真正付费的60能量，工具却断言初始化后energy>0，属于错误测试前提；完整失败/真实结果保留，不作为该run总体通过。
- 190742 C02：号角/重复探索/医院与本级服务分项完成；伤患边界明确仅health25/recovery1/deadline0，未赠币药/所有权/任务/次数，不能称自然受伤。
- 193421 C03：真实执行前提交窗口正常Return和完整重启、实际计数产出能量相关性、旧payload拒绝及旧战报兼容分项通过。封闭录屏仅到登录，不含Stop/Play后恢复；后者仅由原始实体/存档/trace证明。
- 195318 C03：仅完成原用户条件展示和实际域拒绝；投影名已替换成“霍尔山4.林间岔路通关”，但003文本/004原生截图交叉显示红字条件未呈现，`failed-visible-clipping`，裁切原因仍待开发核实。资源0夹具安装后重启中，用户Esc停止Computer Use，M终止runner；资源不足、结果重放、尺寸、Inspector、RT/父Canvas清理都没有完成，不能引用准备代码声称已执行。
- `client/Library/GameCLI/GrowthCapability/escape-safety/r01`：只做取消后安全恢复。原当前缓存与已安装测试夹具精确一致，无用户新进度差异；activebackup等于本轮用户保护。恢复目标为1930全namespace7，SHA `65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1`；dual原档SHA `e650ab8e16e27afad4d3d3369c6187b640bfe88970ba884e2027ef56374ffee8`；最终Stopped/unpaused、无activebackup、候选03的6764文件无改动。

当前候选03 SHA `9ac53835bf6a51fc55ac00fd9539c00f1cdfb9150e740ab96bd9b31ff0a86b4c`。`candidate03/delta-from02.json`记录C02→C03的条件文案、五Popup背景/入场/关闭及原生制作变化；经济/BuildingEntity/ExploreEntity/战斗/装备交易真值依赖未变，因此保留C02相应功能分项证据，**变过的UI绝不复用成通过**。旧C04购买取消/服务优先级和旧战报证据仅允许在最终精确依赖引用审计完成后签相应子项。

用户已明确不用Computer Use继续。R在C04实跑后发现产品缺陷，已恢复原档并把Unity租约交回M修C05；本阶段R仅离线整理及编译外部验收工具。余项是C05提示条宽度/顶层Canvas、五Popup/RT/父页/待捕获取消、实际医院/绿制造拒绝、真正CustomEditor GUI、最终媒体/职责规范分项收口。有效经济链/条件六视口不重复重跑。


## C04现行独立结论与最新保护

C04 SHA bce0e99bbfaf1ef2f77c0e61ce88645231da32aaabf091b80a6905e017ebd0af，6786文件，C03→04仅18变/22增/0删的条件fit和原Tips表现，经济规则未变。204310因独立工具GetWidget误用于noncached页退出；205126完成条件六视口与等级/号角真实拒绝，但旧90帧隐藏断言恰在下次Mono.Update前退出；210209按真实owner关闭续接，确认铁匠原两秒完成，却发现实际active Canvas overrideSorting=false/order2而非503，属产品层级缺陷。更重要的独立媒体与原生PNG/组件证据证实等级/号角提示宽0、竖排7/8行，无原全宽背景。两项真实产品缺陷与两次工具错误分别记录，不混同。

C04条件名完整可见及1920/2400 full/safe、2160/2340几何已独立通过；CONDITION-C04-SAFE-POINTERS.json保存实际模拟安全区值、命中校验入口与文件SHA。该跨尺寸条件视频只证操作顺序，不据固定初始RT推长屏几何；几何由每档原生PNG和组件数据承载。

最新210209原档恢复以**本次2025保护**为唯一源，全namespace7 SHA65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1，双归档SHA2d1b468b66b2d9790aed6b576ab3b1161dab8415f8b0685e3e16f3d572ad92b1；Stopped/unpaused、无activebackup、6786文件无漂移。1930/e650归档仍只属于此前历史恢复，不能覆盖本次更晚保护。

医院作用域独立补证HOSPITAL-SERVICE-SCOPE.json：原60018001/2的PeopleNum均3、CutCdSec均1，本次唯一服务升级增量PricePct0→3；实际52/4秒已在190742验证。Capacity3只有表值/显示，不称三患者并发已实现；完整医院多英雄AI/队列仍为既有范围限制，不是本次1→2丢失的增量效果。

ACCEPTANCE-SUMMARY.json当前所有交付分项及整体为false；恢复/候选无漂移只描述已封闭R运行。M修复候选后必须重新冻结并交R，不按准备工具、静态代码或部分成功自动done。

## 已定位的工具与证据入口

- CLI：`client/Library/UnityCLI/UnityCLI.exe --project <本产品 client> --format json ...`；可用 `run status`、`call`、`screenshot`、`console`。现有记录流程在 `tools/dungeon-tax-batch/acceptance/run_natural.py`、`tools/equipment-purchase/acceptance/run_current_chain.py`。
- 存档：`tools/next-capability-batch/acceptance/protect_current_user.py` 枚举实际 `Software\Unity\UnityEditor\GameCLI\Miniwow` 全 namespace；历史 `tools/chapter-one-closeout/protect.py` 双备份仅核固定三业务键，必须配合完整 namespace。恢复沿 `DungeonReview.restore_latest` → `EarlyReview.restore_latest` / `finish` 原停用路径，不在活动场景直接替换注册表。
- 原始数据和视频放当前候选的 `client/Library/GameCLI/...` 忽略目录，正式报告只留索引。外部观察程序集可读实体 / 送真实射线，不能当产品 API 测试替代真实入口；边界 fixture 明确声明。
- 最新购买基线：`tools/equipment-purchase/acceptance/REPORT.md`、`RUN-INDEX.json`，候选04。旧原用户档 / 未改速度证据不可泛化到当前候选。
- 历史六章合法链：`tools/dungeon-tax-batch/acceptance/REPORT.md` 和 `capture_natural_checkpoints.py`，只作来源线索；当前新候选入口、关键新增前置、完整新链仍需独立操作。

## 新产品取舍风险

`LevelProxy.OnAdventureRandomEventCreateNotice` 仅消费服务端 list，Refresh/View 也是 ACK；客户端配置给出品质权重和事件定义，没有发现原服务端生成机会算法。M已转交用户本轮明确答复：每次真实探索事件完成且没有未处理副本时产生一次机会，按当前等级品质权重抽普通/绿，结果持久化不重抽；采药77001、钓鱼77011、采矿76001各产出1，保留首采适配，不增加76005或未知Drop。旧首次普通触发不外推绿色保底。原 `tbadventurerandomevent` ID2 明确质量 1、战斗 201002、手领奖 70008×40 / 70001×1000；未知 Drop 仍无依据。

当前已核合法六章输入 `337-60756-claimed-natural-preferences.json` SHA256 `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`，有83003×1/固定101001..4通关/60756收据，铜0/76005零、号角1，另有未处理普通事件。升级与制造可使用该真实输入；铜不足经已支持6011正常1铜/10金币购买。60860+60861共14个76005不足同档造两把所需16，因此两职业分别使用两个独立合法输入run，不补2材料。绿色副本则须解决已有普通事件与剩余1号角之间的真实前置，不能删事件或添号角冒充自然链。

原号角额外来源：`tbglobal.AdventureRandomEventStamina` 定义100钻买1、日限10、上限20/每3600秒恢复1；`UIBuyStrengthView` + `LevelProxy` 有完整页面和购买请求。A已发release02实施给M，新增UIExploreHorn / BuyClick / CloseClick与UIExploreHornReward / CloseClick；用户确认UTC+8零点、每3600秒恢复1、旧档初次从now起。实际100钻购买由190742完成，C03新Popup及真实负反馈仍incomplete。原`tbshop`401每日免费1、403为500钻5，12001/12002属于限时店；本批不借这些线索扩商城。

确认产品缺陷退 M；R 不改产品代码。每次修复冻结新候选，仅复验失败和影响范围。必要用例缺证据时总体 incomplete，两项均完整通过后才允许 M 更新 done。


## C05 当前独立增量（覆盖前文对应的待验状态）

C05冻结SHA `1dd534c064a9a129a0e14bb23ee5b8bdffa12b60babe15c0bce799d515b355dc`、6788文件。213331完成四页真实资源不足拒绝、同项重复、原Tips单行/全宽/503层级/两秒关闭、关所属页和正常Return清理；R2独立scan→inspect核相应原生图与闭合录屏，通过这些Tips子项。原生截图发现静态背景上下倒置，`CANDIDATE05-DEFECTS.json` UI05-01仍开放，五Popup视觉不通过。213331的Forge根Canvas断言失败属于验收工具错误：Top根本来继承祖先层而非自带Canvas；修正为读取同一祖先组件id及before/after实际状态，绝不将null写成产品禁用。

214636在正常Login真实执行已注册`Oathx.Widget.Editor.WidgetMetadataInspector.OnInspectorGUI`：9个正式prefab的21个实际Metadata，原值及声明stale-hash预览共42例，1234次Layout/1234次Repaint。类型/GUID/hash/target/component均前后不变；未保存资产，预览全部Unload，Selection与EditorPrefs完全恢复、窗口0，真实用户typed preference未变、Runtime0及Console0。没有Computer Use、没有称人工观看Inspector。该run完全恢复本次212903保护的全namespace7，无activebackup、Stopped/unpaused，6788文件未改。

当前215039独占运行popup-tail，仅续接真实C03结果状态的明确UI投影，补六视口结果/父层/静态RT/同帧取消/Return/正式预制；没有重新赠经济结果或重跑有效制造/副本链。总体仍false，等倒置修复与受影响复验。


215039现已封闭exit0：六档1920full/safe、2400full/safe、2160full、2340full五Popup的实际完整屏幕snapshot/shade覆盖、720宽比例RT、像素静态/重复Capture拒绝、Popup借用原父层并逐项精确恢复、Top继承同一dialog Canvas/Raycaster启用状态，均通过。绿色110104真实6爪不足原Tips完整结束、五页真实OpenWidget回调同帧pending-close及重开、持有RT/借父状态下正常Return/Runtime0/重开、9正式prefab引用/Metadata/素材/曲线及Console，均有当前原始证据。仅UI05-01上下倒置保持视觉失败，不能由这些检查消除。原生图、actual-graphics-api-and-uv与BackdropPixels都可定位该显示链。

215039最终完整恢复212903唯一保护的全namespace7（SHA65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1）及本次dual（SHA348c61e9aeb9b20010b3f3a0fece76918f3b54c214a25f0f7876a9bff795cc25），无activebackup、Stopped/unpaused，6788冻结文件无漂移。R已正式安全交还M作最小方向修复；后续仅按实际差异复验，不重跑有效经济。`REUSE-CANDIDATE05.json`逐文件核定C02→C05的250core条目与97非语言配置字节不变，4个presenter变化单列，LanguageConfig变化另用真实UI证据，避免把配置总数或索引声称为全源码审计。
