# UI生成与集成：先验证真实入口，再扩充页面

2026-12-04。用户要求将本次多人部署页返工经验用于当前任务并沉淀复用。本文补充现有原作还原、Oathx绑定和适配规则，不替代原作方法研究、正式UnityCLI或独立验收，也不要求重建已完成的页面。

## 已确认的问题与证据

|问题|本次证据|后续提前检查|
|生成输入不符合CLI schema|部署页referenceResolution半像素值在dry-run被拒绝；主任务保留输入与失败日志|先核对目标版本输入schema，参考分辨率采用其接受的整数；内容矩形可保留原作半像素几何，不混为一项|
|组件装配顺序触发OnValidate|`client/Library/GameCLI/MultiPartyBattle/deployment-native-v6-onvalidate-console.json`记录Scroller.ViewportSize空引用；添加Grid/Apply属性时触发|复用已工作页面的初始化路径；先使Scroller及Viewport等被读取依赖有效，再创建/绑定Grid；实际顺序以当前组件源码和成功调用方为准|
|生成成功后真实页面仍打不开|`development/20261204-144614-party/failure.json`记录等待deploymentPages超时；后续主任务检查FancyGrid绑定注册并重编译|把运行时Sync注册、Metadata绑定、Cell预制和真实入口一并验证；编译或prefab生成成功不代表UISystem能够打开|
|校验错把原始模板当业务实例|本批D060-passage-consumer-v11说明BattlePassageView实际位于UIFight消费实例，原始模板不承担该组件|从实际消费者的序列化引用定位绑定，不凭资源文件名猜测组件归属，也不在模板上盲补组件|

上表是具体已发生的问题，不表示所有UI都需要FancyGrid，也不授权修改框架以绕过业务配置。原始日志为本机忽略证据，未取得时可读取本批实现/修复说明，不凭不存在的文件声称验证通过。

## 后续页面的执行顺序

1. **先查原作和成功调用方。** 明确原作页面结构、控制器状态、真实入口与业务提交；从目标工程找已工作的相同列表/绑定机制，读实际创建、注册和清理方法，不整页复制无关业务。
2. **最早完成一条真实交互链。** 先用一个实际列表项、一个目标槽及必要返回控件，通过正式生成/绑定工具完成开发切片；在游戏中执行入口打开→真实点击→业务变化→返回→重开。保持原作结构，切片只是开发中间结果，不能交付成自创简化页面。
3. **输入和依赖集中预检。** schema、必需资源/GUID、Viewport/Scroller/Cell、Widget/VM/Metadata/Sync注册与实际初始化顺序一起检查。只增加本次已暴露且能确定判定的检查；优先复用已有工具，不另造通用页面生成框架。
4. **真实链通过后扩充。** 接入剩余成员、槽位和状态。布局、素材和绑定分别按差异更新，避免一次局部修复覆盖整页、重置已有GUID或重复导入已核实素材。
5. **集中做当前候选验收。** 主要状态、生命周期和代表尺寸在统一候选验证；未变部分依据差异复用。尺寸及切换后真实交互按[适配规则](../../../research/ui-adaptation/ACCEPTANCE-RULES.md)执行，列表补一次短屏/长屏往返后点击与关开，不每轮每尺寸重复完整业务。

真实入口检查同时断言实体已实际加载输入档、拥有者及资格，尤其是现有被动探索与新集结/部署之间的交接。换档后仍读到旧库存或页面不走帧时，按[通用流程第6节](../../../tools/development-tasks/DEVELOPMENT-WORKFLOW.md)先区分工具、环境及产品问题，恢复有效输入后重跑。比较状态时明确部署等业务不变量，被动探索和计时的正常变化按实际机制逐字段核对。发现资格冲突应核对原作和现有接管流程，不能为让测试通过而清除英雄状态、虚构成员或放宽资格。

## 当前部署任务如何应用

截至本次经验记录，页面和战斗资源已装配；后续接续以最新数据库及候选为准，不返回步骤2重建已完成页面。从剩余缺陷继续，先核实完整链所需材料来源、开放及英雄资格，再完成真实交互与101002实际战斗；来源未查实不能写成可购买，也不能用能力专项夹具证明自然流程。共享Unity继续由主集成者操作；独立验收者保持角色分离。

每轮修复先保存触发错误、最小补丁及受影响范围；交接列明复验项和旧证据有效依据。完成针对性检查后继续业务链，出现新变化或失败才扩大回归。未触及的素材按版本及身份映射复用，不重跑全量提取或逐个重复比对。关键失败保留，成功不能改写此前失败。

本次耗时不能全部归因于Unity编译：已观测单次相关编译约十几秒，主要返工来自输入、创建顺序和运行绑定问题依次暴露。优先减少这种失败轮次，不承诺未经测量的固定提速比例。

依据：[当前运行时约定](runtime-conventions.md)、[项目规范](../SKILL.md)、[多人任务执行流程](../../../tools/development-tasks/NEXT-BATTLE-WORKFLOW.md)、[原作资源与UI门槛](../../../tools/development-tasks/NEXT-BATTLE-RESOURCE-UI.md)。

## 探索配置接续：旧工作表维度（2026-12-10）

正式 Excel CLI 可以保留旧 `dimension` 元数据。当前 CommonText 的元数据为 `A1:C714`，实际已有更多行；openpyxl `read_only=True` 会据此截断读取。为新增稳定 NumID、查既有别名或证明翻译保留时，使用普通完整工作表读取，或先按库的实际接口重置维度并验证末行；不得用截断后的最大 ID 分配新编号。写后核全表别名和数字 ID 唯一、基线所有旧行逐值相同，再正式导出。

MW-066 初轮因此产生101个新增文案的 NumID 碰撞，导表被拦且生成物未安装。修复仅重分配本轮新增别名并通过 CLI 同步地区/物品/建筑引用，保留773条原文案及翻译工作簿，原失败与修复收据在 `client/Library/GameCLI/ExploreSystem/configuration`。医院历史机制记录已记过该问题；后续不能只把它留在报告而不应用到共用读取 helper。

## 探索动态与原生检查（2026-12-10）

- Unity `Destroy` 延迟至帧末，跨事件分支前必须清空已退役引用。early03从狩猎切钓鱼时，旧怪物仍可见于本帧，误被要求播放采集模型的 `idle`，异常中断了发送村庄事件的探索协程。按原 `LoadEventModelInMoveState` 先置空再分支新建，不能用“缺动画则忽略”掩盖归属问题；原件见 `ExploreSystem/development/early03-run01.txt` 与对应 Console。
- 秒以下动作不能先做整数秒除法；当前 Spine `SkeletonGraphic` 还会自动乘 Canvas `referencePixelsPerUnit`。读取实际源挂点、目标网格缩放和已有156像素换算，避免把人物、烟幕和云层重复放大100倍。源几何在 `tools/explore-system/world-ui/MECHANISMS.md`。
- Stopped Editor 中 `Config.Excel` 尚未必初始化。原生计划读正式导出的 bytes/JSON并核资产，不为制作进入Play，也不把Runtime空字典当作配置缺失。
- 当前正式 `widget-metadata --validate-existing` 仅校验Prefab根，忽略 `--path`；生成分支才支持子路径。嵌入列表项须另留原生 Inspector、实际Ref/VM和顶层点击证据，不能把父页面通过借给子项。不要因此手写Metadata或另造绑定器。
- 运行时 Python 工具源也要冻结。执行中改同路径文件会令 traceback 的行号与新读文本错位；按已归档的实际执行脚本解释原件。周期Console门禁或显式停止请求均应先留当前证据，再走原有正常停用和完整用户档恢复。

## 旅店接续发现（2026-12-08）

以下为MW-064实际发现，系统仍在独立验收，记录事实与下轮预检，不代签交付。

- **组件根头也是原始布局数据。** 旧解码列出了ShopHero子节点，漏了GComponent block0的pivot(.5,.89,asAnchor=true)。原AddHero的x/y定位的是该轴点；只读子节点、width/height与文件索引不能证明完整坐标。新组件先核实际ConstructFromResource/Setup调用、根头、pivotAsAnchor、关系与子节点，声明已读范围；不拿缺字段当默认轴点。见[区域复核](../../../tools/inn-system/a/HERO-AREA-REVIEW.md)。
- **布局比例不能凭观感凑两遍。** 旅店容器锚点后再缩小随机范围，使实际范围只有原宽83%；它不是像素微差。原范围可读时从源参数生成，响应式Room的必要映射明确记录，不冒称原FGUI关系等价，也不非等比缩放人物和字体。
- **冷图片与删除身份一起验。** 当前SyncSprite异步返回前，空Image会绘制默认白矩形；目标原列表每次创建新实例，修复保留加载器，仅在真实Sprite就绪且VM仍绑定时显示。原Y视觉排序还会打破SyncScrollRect按child index删除的假设；本产品窄改实际VM身份匹配后，仍须真实多人增删/Clear及现有列表复验。不将本产品补丁推定所有包都已升级，不为不存在的跨VM复用额外建加载框架。
- **换typed不等于换实际实体。** 本次Return后写入typed，HomeEntity仍缓存前一输入；相关scope判无效并恢复，不报产品失败。当前受测路径改回完整Stop/Play，业务前核实际hero/building/dispatch和库存/个人钱包等必要字段。仅typed字节相等不足以继续点击。
- **制作、编译和CLI等待分别留据。** 发布Editor request用临时文件写完再Move，避免Poll读到写入中的文件。当前静态call有Play限制，资产作者用已有Stopped Editor队列；不为制作进入Play。compile等待超时保留原失败，待真实域重载/导入结束后核程序集覆盖、Console和当前代码实际运行，不能把超时报告改成成功。

本轮最终候选的完整链及差异复验以[旅店交付](../../../tools/inn-system/DELIVERY.md)和独立报告为准。修复过程中的源码判断、数学包络及开发自测均不代替当前候选动态签字。


## 旅店最终集成：序列化层级与非FIFO验收（2026-12-08）

本次目标版本的`EditorJsonUtility.ToJson(BattleMapRosterView)`实际返回`MonoBehaviour`包装。只在外层Remove允许字段会一个都没删，导致窄作者把全部六项正常身份变化误报成覆盖。先保留实际before/after、读取具体包装，再在同一层剔原允许字段严格比较；不扩大白名单，也不先猜Import副作用。该JSON把本地对象引用保存成instanceID0，不能靠它证明引用保全。另以保存预制全部1507对象语义和实际fileID逐槽比较确认，原始保护失败保留。见`tools/inn-system/a/MAP-IDENTITY-PRESERVATION-REVIEW.md`。

旅店`GoingToRest`占容量不代表预留某份食物，也没有原严格FIFO保证。final03真实四人试验中，三人先持名额，125先结束后近处138获得释放名额，并在仍走路的133之前到达付费；133到达时再次复核缺货，回等待且未扣。验收不能硬等最初三个身份先吃完再补货，应按实际任意三笔收据和本人身份审账，再真实制作一份唤醒剩余等待者。脚本顺序假设错误与业务缺陷分开记录，不改产品迎合脚本；原失败与有效容量/释放/到达重检证据一起保留。

## 探索独立退回：动画包络与采集方向（2026-12-10）

- 旧`MapMotion_EventCom`是整页动画包络，其非标准pivot维护动画挂点及底边关系，不是原EventCom的局部内容框。新子级不能默认top-left零偏移；先核旧实际内容Rect和原可见overflow，再保原动画路径建立同一局部投影。候选01的真实heroY=1990.5超出1920视口，由R独立窗口/PNG/Rect共同确认，资产和RT存在不能代替主体可见。
- 连续录像图文倒置先与同页独立GPU PNG和原生窗口交叉核对。候选01的JPEG局部倒置亦发生在医院，而实际窗口方向正常，故不修改产品图文/Shader掩盖采集问题。现有采集器沿本工程已有`CaptureScreenshotAsTexture`的帧末取样/释放路径保存完整Game View；修后必须重新对照真实帧与录屏，再签动态过程。异常原件保留，后处理不能只翻整张图冒充产品修复。
- 原94×15的血条不能把已设sizeDelta的Image直接交给Slider后就当尺寸保真。目标Slider将fillRect的锚点驱动到父框范围；本次实际从141×22.5扩成282×78。沿原bar矩形建立FillArea，保原Fill对象但重挂后offset归零，再通过fillRect setter刷新缓存；原脚下位置不动，不缩整个模型。新运行几何应核FillArea和Fill实际尺寸，静态prefab的sizeDelta不代表Slider运行后Rect。
- 继承的验收工具也是当次证据来源。另行工作的共享录屏工具在本轮两次短跑之间新增window默认后端；不覆盖他人实现，不用环境默认假定仍是旧路径。实际选择既有jpg后端，登记环境、实际源和完整transitive工具SHA；新窗口后端的时长门禁失败原件保留，不放宽门禁借其签UI。
- **页面根不能沿用独立Canvas制作结果。** 圣所四页自身Canvas在独立保存/实例化时驱动根锚归零；进入已有系统layer成为nested后，根实际为0×0，子面板整体偏到右上。先取真实layer/root/祖先Rect，不能拿App.unity保存的0尺寸冒称运行layer也为0。沿正式UGUI作者使用普通Stretch Rect根，继承系统层Canvas/缩放/拾取；本轮保全部子对象、GUID和Metadata，实际建造与按钮坐标再验证。Root的Metadata通过不证明页面根或按钮可见。
- **静态截图也要响应持页尺寸变化。** 原BlurBG及黑遮罩按Width/Height关系铺满；只在Capture时Fit一次，会在1920→2400留下各240的上下露带。沿既有尺寸通知重映实际rootCanvas边界，保持同一surface，采用目标背景保比例居中裁切，不重拍或重复业务。原fill数值4在固定公开参考中是ScaleFree，不能误称ScaleNoBorder；目标crop属于明确技术适配。运行同时核截图/遮罩全边界、texture实例、UV、返原尺寸和关闭释放，不能以中心关闭按钮可点代铺满。
- **组件实例尺寸覆盖仍须消费内部关系。** 圣所Info的CommonPopup实例高812、模板高730；背景n0声明Height关系，应随实例变为1218目标像素，不能只把父Rect改812而留背景1095。只改对应背景Rect，保九宫格和其他子控件原位置，记录实例与模板的输入差异。

- **新Button必须有真实射线Graphic。** 在旧不可交互Image上加Button，不会自动把raycastTarget从false改true。地区入口虽然active/interactable且Metadata绑定齐全，实际中心仍打到MapBackground。保原对象/图形，明确同一Image承担targetGraphic与raycastTarget，沿正式原生作者保存，再核真实顶层射线与业务结果；不能用VM回调名称、直接请求或增加整页透明面绕过。

- **同类页面根修复先核借用消费者。** 普通探索页可继承系统层Canvas；Level/Tips与Horn/Reward的静态截图协议却借用父页自身Canvas和Raycaster。只修普通根，两个父页在已挂层的PrepareBackdrop恢复stretch，保持借用/关闭恢复协议；不能机械删除所有Canvas。用逐fileID文本与完整host字节证明原生修改范围。
- **原切区复用页面，不能等同销毁重建。** 同帧Close(immediate)+Open仍可能在Destroy末帧前触发相同TaskGuideTarget key注册。先读原SelectedMap，复用现页刷新区域/场景/预览和真实ready ACK；不放宽注册字典、不复制页面代次或重放业务请求。实际原始Console与正常恢复先保留，再补完整切区验证。
