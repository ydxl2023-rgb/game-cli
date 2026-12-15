---
name: miniwow-project
description: 在 GameCLI 的 miniwow 项目中开展玩法系统开发、资源台账维护、系统设计和获授权的 Unity 开发。维护本项目的证据、目录、参考一致性和产品适配约定，不替代 Oathx 共享框架规范。
---

# Miniwow 项目规范

## 原作流程完整性（2026-12-07用户确认）

不得简化参考流程。实现时必须保留参考中的实际操作顺序、角色移动、到达后的等待/表现、业务提交时点、反馈以及取消/中断和清理路径；不能用点击后直接改存档、数字达标或补一句提示替代这些步骤。参考流程已有机制时先核实际方法并沿用目标已有能力。仅用户明确批准的差异可偏离参考流程，差异须逐项留据，不能从“离线首版”“先跑通”或历史文档推断授权。最终功能、界面、素材和动态效果须与提供的参考一致；精简背景叙述不授权重新设计或降低验收标准。

验收分别核对流程、可见表现和账本；结果正确不能替代过程完整。发现历史实现被简化时记录为缺口并补回，不以旧通过报告继续豁免。本次明确补回铁匠：选英雄/装备→交易预约→按实际前置返程/交税→英雄真实走原柜台→到达起飞币、0.5秒后成交与装备/任务更新→2秒动作等待及独立成功反馈→完成/中断清理。不能等全部飞币完成才当作成交时点。尚未交付的原作高级系统不因此自动扩展范围。

**新手六人招募纠正（2026-12-07）**：用户指出5-2需要六名英雄，要求修正新手名单被重复随机阻断的问题。初始125/129/133与原新手池139/143/127构成固定六人；首招139，池内尚有未取得英雄时只在未取得者中按现有权重招募，集齐后才沿用重复转片。后两人的原服固定先后尚无证据，不自行声称还原了服务端顺序。旧档按实际归属补齐，不以普通招募累计次数跳过；已提交英雄、碎片、消费和收据保留，缺少者仍通过正常哨子消费和原招募表现取得。不得沿用旧计划中“有限哨子不保证新手六人”的结论阻断本次纠正；不扩大到后续池、保底、商店补给或全英雄自动上阵。

## 屏幕与布局约定

### 原作 UI 还原约束

用户要求还原原作页面时，原作运行截图、对应页面代码和已提取 FGUI 组件是唯一视觉依据，禁止自行设计替代布局。不能用横向列表替代原作三列商品牌，不能把图标导航换成文字大按钮，也不能以“功能先通”为由交付自创界面。复用原始独立素材与可交互控件，记录组件来源、布局换算及运行截图对照；禁止用整屏截图覆盖页面。配置、等级、库存造成的状态差异应明确区分，不能篡改存档或硬编码参考截图数字来伪造一致。未接入功能不得伪造业务结果。

Miniwow 的竖屏支持范围为 **1080×1920～1080×2400**，并覆盖相同比例的其他像素尺寸。按用户最新澄清，统一采用 **1080×1920、Scale With Screen Size、Match Width Or Height、Match=0（Width）**。全屏根随实际画布伸展，内部 UI 根据顶部、底部、中心锚点及可伸缩区域调整位置，字体和图标保持比例；不把固定 2400 高页面作为全局布局。原作 720×1560 的关系与相机投影是参考机制，先前建议的 1080×2340 + Expand 已被本方案替代。依据和产品差异见[原作适配研究与统一方案](../../research/ui-adaptation/README.md)。2026-12-02 工作区已落实统一布局，32 个正式预制纳入审查，18 个需要修改；四档高度及模拟安全区完成 Editor 布局检查，详见[实施与验证记录](../../tools/ui-adaptation/README.md)。真实 Play Mode 覆盖登录/开场及分辨率切换，不能扩大成战斗通关或 Android 验收。

Studio 项目画布、Unity CanvasScaler、启动页和后续系统页面采用同一已实施方案。1920×1080 标准模板仅作结构参考，不能非等比拉伸整页。背景按比例铺满并检查裁切，关键文字和交互适配安全区域。Launch 是普通启动组件，不为它新增 System/Entity。

**适配验收粒度（2026-12-03用户确认）**：以锚点、伸缩关系、主要位置和可交互性正确为准，不逐个分辨率对像素细调。1920/2400及安全区做代表性运行和真实点击检查，2160/2340快速核对几何关系；不为各高度重复整条业务流程。局部改动按差异复验，未变部分明确依据后复用已通过证据。按钮越界、关键内容遮挡、背景断带或明显非等比变形仍须修复；轻微像素差异不单独阻塞。具体人工检查与通过条件见[适配开发与验收规则](../../research/ui-adaptation/ACCEPTANCE-RULES.md)。

现有声明式布局数据为 `tools/ui-adaptation/layout-rules.json`，由冻结的原始审查数据和 `build_rules.py` 生成，通过 `MiniwowUiAdaptationSetup` 的 `dry-run` / `apply` 原生预制操作保存。旧页面生成器不都自动执行该后处理；重新生成页面后必须按实施记录重应用并复核，不能只运行历史生成器就视为保留了统一布局。动画坐标层保持原动画路径，按底边关系调整锚点和 pivot；不要重新引入 `bottomInset` 或整页缩小补丁。

## 定位与修改范围

项目根目录是本 Skill 向上两级的 `miniwow/`。目标是依据项目提供的参考代码、配置表和界面资料，以 GameCLI/Oathx 交付功能、界面和动态过程一致的完整可玩系统；明确批准的本地差异分别记录，可复用机制按实际实现提炼。真实来源、技术路径和历史验收记录保留。

`client/` 从干净 Unity 基线建立，现已按用户授权接入 Launch 与 Home；从 `App.unity` 启动后显示本地 Login，点击开始后由 Master 协调加法加载 `Home.unity`。研究、资源恢复、文档和规范任务仍只操作相应研究目录。明确的客户端开发任务授权其指定范围，不要求用户重复确认。未明确的产品规则记录为待定；先推进不依赖这些规则的工作。

Home 当前环境来自 `Building_sdc` 静态场景和 6 个初始建筑模型；查阅 [主场景还原记录](../../tools/main-scene/DELIVERY.md)与[资源用途索引](../../tools/main-scene/RESOURCE-INDEX.md)。`HomeEnvironmentCanvas` 为已禁用的历史背景，不要重新启用遮住 3D 场景。初始模型不代表建筑业务已解锁；NPC Spine 与原导航已接入，具体范围见后文；完整粒子和原 UberShader 还原以实际资源验收为准。更新场景采用 `MiniwowMainSceneSetup` 原生资产流程，UI 继续走正式 UGUI CLI。

MainPage 主界面现使用 `client/Assets/Data/Widgets/Home/UIHome.prefab`（旧 Home.prefab 已保留 GUID 改名）。开发入口为 [MainPage 实现记录](../../tools/home-ui/IMPLEMENTATION.md)：配置源 `config/Home.xlsx`，制作脚本 `tools/home-ui/build_uihome.py`，正式 UGUI 导入后执行 `bind-uihome.ps1`；旧 `tools/home/bind-home.ps1` 已停用。HomeEntity 管理本地状态，HomeSystem 编排 HomeRuntime 生命周期与类型化入口事件；未接入业务必须保留明确反馈，不能将入口事件当作系统已实现。

Town 第一阶段已接入，见 [Town 开发与验收记录](../../tools/town/README.md)。**场景与主 UI 统一归 HomeSystem，状态机组件 HomeRuntime 负责场景运行，不注册为玩法系统**，HomeScene 持有序列化场景引用；HomeEntity 管理 ActorEntity 集合并统一推进逻辑；ActorEntity 保存身份、位置、路线与阶段，ActorShape 继承 XActionStateMachine，每个角色拥有独立表现状态机，单向读取实体并驱动 Transform 和 Spine，隐藏或重建显示不得重置实体。旅店与铁匠恢复 idle 表现；访客使用 hero_20025。首版点击旅店店员走向入口，点击到达的访客返回；不代表建筑已业务解锁或消费成功。该首版旅店往返点击现已停用，Actor 1 由后续加伦招募和真实医院治疗流程接管，见五任务实现。Spine Runtime 属第三方代码，不纳入自有代码格式化。

可控玩家首版已接入，见 [玩家实现与验收](../../tools/player/README.md)。玩家实例 4 使用原作 role_01，与访客和店员分离；通过固定摇杆、ActorEntity 与静态 NavMesh 约束移动，ActorShape 状态机播放 idle/run，镜头跟随实体。参数源为 propActor.xlsx，导航已恢复原包 30 瓦片并逐项校验字节/哈希，使用原生 NavMeshAgent.Move；禁止再次以可见模型重烘焙替代原数据；未实现水域、战斗或玩家建筑消费。

建筑业务继续采用用户确认的集合式 BuildingEntity：内部持有实际建筑状态，实例 ID 与配置 ID 分离，对外提供快照和校验操作，不暴露可变集合、不保存场景 GameObject。Home 场景只消费业务结果；医院首级修复与集合实体已接入，见 [五任务实现](../../tools/opening/FIVE-TASKS.md)；其他建筑及通用升级仍未实现。

最近提出的“探索 → 行动力消耗 → 旅店恢复 → 制造补给 → 再探索”是首个闭环建议，不是已经批准的完整功能清单。不要自行扩展为全部养成、商业化或在线服务开发。

60105 的首次本地探索事件链已接入独立 ExploreSystem（10009），见 [探索实现与边界](../../tools/explore/README.md)。propExplore 配置原出口、事件类型与执行时长；Home 仅执行世界路线，ExploreEntity 处理持久阶段和事件计数。完成旅程ID集合防止重放，并允许配置下一条同类旅程。首次固定采药、8秒旅行与回医院是明确本地适配；完整原作探索地图、掉落、体力和多英雄未实现，不能把任务计数成功称为整个探索系统完成。任务数据库MW-020保留in_progress。

|目录|职责|
|---|---|
|`client/`|独立 Unity 客户端；`LocalPackages` 为独立框架快照，并非 SVN 分支或与 development 共用的可写目录|
|`config/`|本产品配置源文件；开发前检查现有内容与导表链路|
|`server/`|服务实现位置；目录存在不代表已有原作服务器或已决定联网方案|
|`wxecf0e106809a477d/`|原始参考包；保留原文件与哈希|
|`extracted-resources/`|按证据恢复目录的资源及 `path-manifest.json`|
|`research/`|机制证据、资源目录、反编译代码和学习文档；不作为 Unity 编译目录|
|`tools/`|提取、索引、台账与验证工具；复用既有脚本，避免重复实现|

## 配置 ID 约定

配置表默认使用数字 ID，禁止自行添加 TASK_10104、TASK_GUIDE_1000001 等字符串 ID/别名常量。语言表可使用字符串 ID；其他配置表仅在用户明确要求时使用。数字 ID 是稳定配置键，不是数组下标；引用与顺序按原数据保留。

## 按任务读取资料

- **屏幕适配与比例问题**：先读[原作适配研究与统一方案](../../research/ui-adaptation/README.md)，区分原作业务/原包证据、公开框架辅助依据和当前产品实现。FGUI 与 UGUI 的同名 MatchWidthOrHeight 模式不可直接等同；战斗布局必须核对原相机适配与投影，不能复用某个截图分辨率的固定行坐标。

- **开发、重构或审查集结战斗**：先读 [Miniwow 集结战斗约定](references/group-battle.md)，按 [战斗开发](../../../../../skills/oathx/system/battle/development/SKILL.md) 实施。独立交付验收使用 [战斗验收](../../../../../skills/oathx/system/battle/acceptance/SKILL.md)，同时核对首关条件、原始画面及领取收据。

- **每次 Unity 实现或重构前必读**：[development 源码学习入口](../../../../../skills/oathx/references/development/README.md) 和对应章节；配置/插件任务必读 CONFIGURATION.md。运行 index_sources.py 检查参考源码漂移，核对实际方法，再记录本次沿用机制与产品差异。不能仅凭记忆、旧源码包或索引类名编写代码。

- **理解机制或代码**：先读 [代码研究入口](../../research/code-study/README.md)，再选 [玩法证据](../../research/code-study/GAMEPLAY-STUDY.md) 或 [架构证据](../../research/code-study/ARCHITECTURE-STUDY.md)。需要更早的文本规则时查看 [MECHANICS.md](../../research/MECHANICS.md)。
- **定位资源及用途**：读 [资源提取记录](../../research/RESOURCE-EXTRACTION.md)；使用 `tools/find_resource.py`、资源目录和映射清单。维护数据库时读 [资源数据库说明](../../tools/RESOURCE-DATABASE.md)。
- **分析原作配置或设计战斗/成长配置**：先读 [原作配置专题](../../research/config-study/README.md)，通过全表目录、字段字典及本地 SQLite 查询。研究解码表不等于策划 Excel或服务端规则；CostValue 的累计阈值、条件表与服务器开放状态、规则/表现分离及未解析引用均须核对，再建立产品自己的源表。
- **编写或审查 Unity C#**：必须读取并遵循 [共享开发规范](../../../../../skills/oathx/development-rules/SKILL.md)，再通过 [Oathx 索引](../../../../../skills/oathx/SKILL.md) 选择实际涉及的模块。
- **制作产品系统或模板**：再读 [系统开发流程](../../../../../skills/oathx/system-development/SKILL.md) 和所选系统的开发 Skill；用 GameCLI 读取模板当前版本、源码和配置，不以历史示例代替当前标准。
- **Unity CLI 操作**：读取当前环境的 `unity-cli` Skill 并确认工具可用。直接任务以明确的 miniwow 路径为目标；涉及 UI Studio 项目时必须先验证其 Unity 绑定，不能把 development 当作写入目标。

不要为了文档编辑加载全部代码、启动 Unity 或重新跑资源提取。生成资料通常被 Git 忽略；文件缺失时按已有记录复现或注明缺失，不能假定其他机器也有同样产物。

## 研究证据与产品设计分开记录

结论标明依据属于：包内文本/配置、静态代码、实际运行观察，还是本项目设计建议。引用文件、方法、必要的行号或资源 ID；记录版本/哈希及尚未覆盖的条件。

- `managed/decompiled/` 是反编译 C#，不是原始开发源码；存在外部类型解析提示。有歧义时对照原 DLL、IL 和 PDB，不直接修饰输出后宣称等同原作。
- IL2CPP 元数据名称不是方法实现；WAT 不是原始 C#。当前资料缺服务端实现、部分分包与插件，不能声称获得产品全部代码。
- 已检查的副本战斗链路是服务端战报驱动客户端动作播放；不能从飘字或血条代码推导权威伤害公式，也不能扩大到所有战斗模式。
- 新设计的伤害、掉落、离线结算或本地存档规则必须标明是本项目方案。用户选择离线实现时，通过独立规则计算产生结果，再交给表现层，不伪装成原作服务器返回。
- 阅读原代码时关注输入、状态所有者、变更时机、失败处理、生命周期清理；教学文档解释这些设计取舍，不只是罗列类名。

## 资源与台账

选用资源前核对文件内容、类型、原始路径依据、用途、哈希和依赖。恢复的 JSON/序列化数据不等于可直接导入的 prefab、材质或动画。

`_subassets`、`_unmapped` 表示原始路径证据不足，不为整齐而冒称已恢复原目录。新增提取/转换结果保留源资源 ID、工具与参数、输出位置、校验信息，并维护对应索引。人工用途确认与自动推断分别记录。

数据库使用既有 `miniwow_resources` schema 和连接助手；凭证不复制进项目。自动同步不得覆盖人工 annotations；数据库保存路径与元数据，不默认上传二进制。资源在台账中存在不代表已导入 Unity 或已完成可见效果验证。

## GameCLI 实现边界

以下是项目应用共享规范的要点，详细规则以当前共享 Skill 为准：

- **Entity** 拥有业务状态、校验、规则、条件计算与事务；**System** 编排流程和通知；**UIWidget** 接收用户意图及刷新、维护 **VM** 的展示绑定。System 不读取或缓存 VM。
- 产品业务系统统一继承 `Assets/Scripts/Systems/RuntimeSystem.cs`，由它继承 XEventModule；HomeSystem 已采用此结构，HomeRuntime 不继承系统基类。基类沿用 development 的 LoadSystem/UnloadSystem 调度接口，帧末回调不代表场景或 UI 异步就绪，HomeSystem 查询 RuntimeManager 中 HomeRuntime 的真实就绪状态。GamePlugin 仍负责初始装配，不为使用基类而重复加载系统。
- 手写系统代码按 `<System>/<System>System.cs`、`<System>Entity.cs`、其他逻辑、`VM/`、`UI/` 组织。按用户约定，Home专用技术组件（HomeSceneCamera、HomePopupFit）放在 `Home/Common/`；跨功能复用的ViewportSafeArea和OperationArrowRenderer放全局`Scripts/Common/`。GamePlugin 只承担插件生命周期与依赖装配，UISender 使用独立 GameUISender 类实现，不由 GamePlugin 直接实现；GameUISender 与 GameUILoader 均放在 GamePlugin.cs 中，独立职责不要求拆分文件。不要照搬原作 Proxy 单例或 FairyGUI 结构。
- 数值、配方、开放条件、奖励和可配置展示先建立本产品 Excel 源表与稳定 ID，再导表并接入。固定文案遵循共享多语言规则；不要直接修改 development 的业务数据作为本产品实现，也不以运行时硬编码掩盖缺表。
- 复杂构造与对象初始化器使用多行排版，每个成员赋值独占一行。配置对象先用有意义的局部变量构造，再传给 Startup 等方法；不要把嵌套构造、多项初始化与方法调用挤在同一行。
- 优先复用现有框架的生命周期、事件、资源加载、Widget/VM 和列表能力。业务需求先在本产品实现；框架包修改须有具体缺口与影响范围，不顺手改其他项目。
- UI、prefab、Metadata 和资产变更使用正式 UnityCLI/AssetDatabase 流程，不手写 Unity YAML。导入只覆盖已选资源及依赖，不能把研究目录或完整反编译工程放入 Assets。
- 明确每个系统的输入、输出事件、配置、状态/存档所有权、依赖与失败结果。模板和产品实例分别管理；仅在用户要求发布时执行模板发布流程。

本项目 Skill 放在项目内，是用户指定的独立产品规范。可跨产品复用的框架/系统 Skill 仍维护在 GameCLI 的 `skills/oathx/`，不在这里复制另一套共享规范。

实施前由主Agent按[开发流程第5节](../../tools/development-tasks/DEVELOPMENT-WORKFLOW.md#5-主agent定接口分工尽早验证真实操作)自主完成“列目标 → 拆工作包 → 判断并行关系 → 分配Agent → 集成与验收”。小改动简述即可，复杂任务复用现有计划；不按文件数或固定人数派工，不扩大用户授权，也不逐次请求常规拆分审批。

## 验证与交付

UI和动态验收采用[通用开发流程第6节](../../tools/development-tasks/DEVELOPMENT-WORKFLOW.md)的同步录屏、分段analyze-video审查、批量修复及差异复验；保留必要业务数据验证，优先复用已有有效录像，不为补录重跑已通过流程。具体采样与缓存遵循视频分析技能，不自行扩大为逐帧全片审查。

视频与截图的媒体审查按该流程的SubAgent分批规则执行：每个独立验证批次新开媒体审查SubAgent，只交接必要规范、范围与约束、候选身份、验证条件和媒体索引，不继承完整开发/媒体历史。同批缺陷连续复验可复用原Agent，核对新候选；完成后不追加下一批。媒体审查只读已有证据，Unity操作与采集仍由当前独占者串行执行。主Agent接收已验/未验项、缺陷和精确证据引用并更新现有覆盖记录，关键项或有争议时按需抽查原始证据。

新录制统一复用[游戏区直录工具](../../tools/editor-background/README.md#专项与分命令入口统一)的共享或专项入口，默认不落JPG序列、不打整批原帧ZIP，不从历史冻结验收脚本复制旧管线。原帧研究需求须显式声明；历史证据与冻结脚本保持原样。不自动/定时删除，不做容量检测或提示，存量查看和清理只按用户明确请求执行。

固定分辨率录制按Unity实际游戏显示矩形贴边，两侧不留Game View灰色区域，不靠画面颜色判定边界。单段内明确覆盖动态尺寸切换时可留边以保持完整画面，调用共享入口的 `resolution_changes=True`；不要求为逻辑分辨率变化拆段。具体方式见[统一裁剪规则](../../tools/editor-background/README.md#固定尺寸无灰边与动态尺寸切换)。

研究任务校验提取覆盖、文件哈希及证据引用；声明未改客户端时核对实际变更范围。文档任务检查链接与约定一致性即可，不启动 Unity。

获授权的开发任务按改动执行 Unity 编译、必要运行交互和状态验证。探索重点检查退出后计时器清理；恢复/制造检查容量、库存和重复请求；战报播放检查播放速度或跳过表现后最终状态一致。具体用例随已实现范围确定，不将这些建议当作已经通过的测试。

交付说明实际改动、验证结果及缺口，区分“导出成功”“编译成功”“运行验证”“模板验收”。原有基线文档里的历史通过记录不能代替本次验证。

沿用 `.gitignore`：Unity Library/Temp/Logs/Obj、构建产物、局部工具及大体积研究输出不提交；保留正式 Assets/.meta、Packages、ProjectSettings、产品配置源文件、研究文档和复现脚本。Git 提交/推送、数据库模板发布以用户当次授权为准。

玩家摇杆按用户确认固定于主界面底部；只在按下时检查 UI 阻挡，已捕获手势经过其他 UI 不取消，松手归中。页面主动关闭输入、失焦及暂停仍取消。

## 当前架构与规则追踪

本次整理的内容、实际验证及尚存人工检查项见 [规范整理验收记录](references/conventions-audit-2026-11-25.md)。

修改 Login/Master/Home、Runtime、Actor、路由、语言表或场景输入前，必读 [当前运行时约定](references/runtime-conventions.md)。该文档集中维护启动顺序、资源所有权、退出清理、目录、事件时序及废止方案，避免在本 Skill 末尾累积互相冲突的历史补丁。

全部用户要求的落点、自动检查编号与人工边界见 [已确认约定台账](../../../../../skills/oathx/references/development/CONFIRMED-CONVENTIONS.md)。其中 P/A/R 项包含本产品决定，不机械推广为其他项目的模板规则。

Home 后续实现必须遵循：OnActive 订阅后 return InstallHome()；OnDetive 取消订阅后 UninstallHome()。其他有安装事务的系统使用各自业务名称的私有方法；纯订阅系统不强加空安装方法。业务安装/卸载使用带业务名称的私有方法，不隐藏父类 Install/Uninstall。应用事件统一 XPluginUtility，具体 FireEvent/PostEvent 依据时序选择。固定快捷入口与配置入口分别使用 HomeShortcut/HomeEntryRoute；反馈使用公共语言表生成 ID。

## 任务系统首版

TaskSystem按已确认的TaskCollectionEntity/TaskEntity/ITaskAction职责实现，详见 [开发记录](../../tools/task-system/README.md)。新增数字系统ID10004和TaskSetting.InitialChapterID配置。TaskEntity没有ITaskCommand；引导完成不等于任务完成。后续已接入开场首段、Home任务栏及本地任务收据存档，见 [开场实现](../../tools/opening/README.md)。Home 村庄本地经济已接入奖励接收方和持久收据；完整任务页和通用引导表现仍待接入，不能把测试回调当作产品玩法。后续五项 60004→60101→60102→60103→60104 的结构、原作证据、本地规则和验收见 [五任务实现](../../tools/opening/FIVE-TASKS.md)。

## 商店与医院业务归属

ShopSystem 与 HospitalSystem 是独立 RuntimeSystem，Home 只承担 NPC 入口、导航及场景表现。禁止把购买确认、医院页面或治疗时钟重新塞回 HomeSystem。共享库存与原子消费暂由既有 HomeVillageEntity 保存；后续拆分须保留原子提交与旧存档兼容。实现范围、原作证据、资源台账及重建流程见 [商店与医院记录](../../tools/shop-ui/README.md)。

## 旅店业务归属

InnSystem（10007）与 Shop/Hospital 同为独立 RuntimeSystem；Home 只负责 NPC 入口、导航和建筑模型表现。InnEntity 校验修复、食物制作及用餐；共享库存、英雄金币、行动力、截止时间和观察计数仍在 HomeVillageEntity 的单次持久事务中提交，禁止拆为不一致的多个存档写入。Master 每次登录安装 Inn，使已支付的用餐在重进时能结算，不要求玩家再打开旅店。

旅店读取原作 60017 配置；配方批量与旧档行动力初始化等明确本地适配单独放 HomeInnSetting。医院与旅店恢复互斥，满行动力不可用餐，不为演示伪造探索扣能。原作三层 Spine、资源台账、配置重建、任务事件和验收边界见 [旅店实现记录](../../tools/inn-ui/README.md)。已导入配置不等于高等级升级、自动生产、多英雄队列或探索系统已经实现；交付以本轮实际运行证据为准。
