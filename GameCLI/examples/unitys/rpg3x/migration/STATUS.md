# RPG3X 迁移状态

## Bake 自动保存（2026-12-04）

Grid Baker点击Bake成功后立即保存已绑定网格及Scan Profile；首次无网格选择一次位置，未绑定Profile时自动创建。Save Grid As...作为网格另存为。Unity实测自动保存、重复更新、失败保持原文件通过，见runs/20261204-bake-autosave。


## 障碍包围盒规则（2026-12-03）

普通物体按世界包围盒高于地面阈值阻挡，新增 Minimum Obstacle Height、Ignore Obstacle Layers、Precise Obstacle Layers；拱门保留精确碰撞，移除名称排除。Home已重烘焙3037阻挡格（新增211），木板184次格检查、门洞、完整登录摇杆及退出重进通过。见modules/obstacle-bounds/README.md与runs/20261203-obstacle-bounds。以下旧导航计数为当时记录。


## Home 全地图分区导航（2026-12-03）

用户确认1024×1204为笔误，最终1024×1024、1单位格。已烘焙1048576格（1045750可走/2826阻挡），旧中央65536格世界坐标数据完全不变。新增Partitioned算法：32格分区、区域A*、8区域批次细搜、合法直达快路径与完整A*回退；Home已使用。1806独立路径比较、27040墙距断言、动态门重算及既有回归通过。实际Home角色经2416加速固定帧抵达旧范围外(160.5,150.5)，登录/摇杆零寻路/退出重进通过。Unity实际地图100查询平均0.860ms/P951.578ms；合成跨墙Release平均4.415ms（Standard112.804ms）、成本+0.39%。编辑器远景1轮廓Mesh，近景限128块/每重绘生成4块。当前全图驻留、同步搜索，非流式或异步帧预算；最坏动态回退仍全图搜，Player/手机未验。见modules/partitioned-navigation/README.md及runs/20261203-partitioned-navigation/。

## Home 网格绘制对齐修正（2026-12-03）

实际Grid Baker残留另一地图配置：中心(500,500)、1000范围、2单位格、无障碍层。已切到HomeGrid/HomeBakeProfile/HomeTerrain，新增Rpg3x/Home/Inspect Navigation入口。加载网格时恢复自身XZ范围与格尺寸，关闭整地形跟随，避免旧扫描框与已加载网格错位。66049绘制顶点验证X[-158,98]、Z[-122,134]、Y0.04，中心与1024地形一致；原256网格资产未改。见runs/20261203-home-grid-alignment/。

## Home 地形扩展（2026-12-03）

按最新要求仅将正式HomeTerrain扩大至1024×1024，中心仍为(-30,6)、原点(-542,0,-506)，高度图保留129平地。219个几何层级变换核对未变，中央256×256寻路网格与1单位格保持原样；外围暂不可导航。用户新建的对比Terrain对象/资产保留，对象停用以避免地面重叠。Unity尺寸回读和Console零错误通过，证据runs/20261203-home-terrain-expand/resize.json。

## Home Unity Terrain 平地（2026-12-03）

按最新约定统一采用 Unity 世界单位：256×256 平地 Terrain、1 单位/格，共65536格。202个建筑/植被/道具保留原X/Z、旋转及比例，统一Y平移-0.1613922，布局位于地形中央略偏北；旧3个地表实例移除、原模型保留。导航由新Terrain和障碍物重烘焙，62710可走/2826阻挡。登录、门洞、建筑阻挡、摇杆零寻路直移、转弯、松手、退出重进通过；100次路径查询全成功，Editor平均0.348ms/P95 0.634ms。桥与亭子内部暂作为阻挡，不代表原导航全部可达性；未做Player/手机验证。见 modules/home-terrain/README.md 与 runs/20261203-home-terrain/。

## 手动方向直移（2026-12-03）

按用户修正，摇杆/键盘不再转换短距离目的地，不调用A*。AIMaster新增持久方向模式，与目的地/停止互斥；Home每定点tick通过MoveAgent计算方向位移，仅做网格扫掠阻挡与墙滑，StopAgentImmediately保留当前自由位置。点击地面仍寻路。15项直移/碰撞、16项独立输入测试及Home集成PASS ALL；手动连转寻路计数零增量，97观测逻辑更新零停帧，松手坐标完全不补走，切换/重进通过。见runs/20261203-home-direct。此前“手动必须走完格边”的历史方案已替代；多人精确几何碰撞、真机/Player不在本轮验收。


## Home 转弯连续性（2026-12-03）

修复GridCrowd网格交接空等帧：同tick按一次速度预算继续跨段，重定向搜索共享预算；保留当tick经过路段预约以防互穿。Home朝向改为每渲染帧限速旋转，稳态方向降低目标刷新频率，急转立即提交，去除每逻辑帧重复A*预检。Home连转/反向测试195渲染帧、98个观测逻辑更新无零位移停帧，位移9.677，松手/待机/切换/重进通过。底层速度预算、停止、双角色避让及既有Crowd/Smoothing回归通过。证据runs/20261203-home-turning；仍是网格路径，未宣称自由全向移动或手机真机手感验收。


## 摇杆居中与原动画控制器（2026-12-03）

用户修正：摇杆改为屏幕底部中央。已按1080×1920的(540,230)重新生成并绑定。完整迁入旧ACHero、NoWeapon覆盖控制器及动画/Avatar依赖，原speed参数驱动Idle/Run；清理旧Lua动画事件依赖。修复网格交接零位移导致的动画反复切换，显示位置对逻辑帧插值，Root Motion关闭。77帧连续Run无相位重启、每帧腿骨姿态变化、松手Idle、输入切换/短触/重进均通过。详见runs/20261203-home-animation；未声明已完成攻击等动画状态的业务接入。


## Home 操作摇杆（2026-12-03）

Home 左下新增固定摇杆，复用旧 UIFightCopy/UIEndless 的 yaogan_03 底盘与 yaogan_10 把手，按 1080×1920 排布。UnityCLI ugui 生成层级，Editor 后处理仅挂组件并序列化引用。HomeWorld 随场景创建/释放控件；摇杆通过现有 AIMaster、定点寻路、Battle 帧与 Render 驱动角色。死区外采用英雄配置速度，不是模拟量变速。过滤重复目标格以避免群体导航每帧重规划导致不移动；按下/释放通知确保短于逻辑帧的手势也能停止旧路线。Home 不使用长距离平滑预约段，松手完成当前相邻格边后停止。

验收证据：runs/20261203-home-joystick。覆盖真实 Login→Home、单摇杆、死区、限幅、多指隔离、边外释放、导航移动、相机输入隔离、Input 替换、失焦/隐藏归零、退出重进。真实鼠标点击命中底盘及释放归零已记录；自动化 drag 被 Unity 合并为终点点击，因此不把该工具动作当作真实持续拖动验收。持续拖动和多指通过 Unity PointerEventData 验证，手机真机未测。


## 分层寻路优化（2026-12-03）

AStar复用workspace/generation/邻接缓存；新增HierarchicalPathfinder连通区域规划与走廊细搜，同一区域直接标准A*。性能示例新增Search Mode并记录构造耗时、查询checksum和路径总成本。同批500x500查询Standard平均10.891ms，Hierarchical最终平均4.134ms/P95 11.443ms，总路径成本+9.82%，200次全部成功；分层不保证最短，也不是逐帧分段执行。原3012/分层3000查询、workspace回绕并发及AI巡游通过；见runs/20261203-hierarchical-pathfinder。


## 寻路性能与 AI 示例（2026-12-03）

已在 com.oathx.pathfinder/Samples/Performance 创建测试场景，Runtime/GridAIAgent 提供定点路径跟随；测试场景统一调度独立基准查询，之后自动巡游。Unity Editor 128x128平均0.715ms/P95 2.683ms，500x500平均14.756ms/P95 56.091ms，各200次成功；为合成障碍地图，不是Level0地图或多线程吞吐量测试。计数器校准表明本机Unity分配统计不可用，报告明确标记。32 Agent巡游与5项移动测试通过；见 runs/20261203-pathfinder-performance。未加入动态避障或接入Battle角色。


## Grid 编辑器升级（2026-12-02）

参考用户指定的 NarDevGH/Unity-AstarPathfindingProject 4.2.17 源码设计，独立增加 GridBakeProfile、额外四邻域腐蚀、Scene 中心/端点操作、Undo 一致性、全量缓存网格线和紧凑地图 Inspector。保持定点运行时、原地形对齐与已保存 Level0 地图数据。Unity 物理/配置/撤销/25万格几何测试通过，运行时3012检查通过；见 runs/20261202-grid-reference。此轮未完成实际鼠标拖动视觉验收（桌面输入拒绝访问），不是原库全部功能移植。

## 定点 A* 包（2026-12-02）

已安装 com.oathx.pathfinder（纯运行时、Unity资产适配、Editor烘焙窗口），标准四/八向 A*、禁止穿角、定点高度约束，按地形/Collider生成单层网格。原 Battle 数学代码提取到 com.oathx.maths 共享包，命名空间保持兼容。菜单 Tools/Oathx/Pathfinder/Grid Baker。3012 项运行时检查、Unity烘焙/资产验证和Battle回归通过；证据见 runs/20261202-pathfinder，使用说明见 client/LocalPackages/com.oathx.pathfinder/README.md。尚未给Home制作导航资产，也未接角色移动与动态避让。

## Battle 数学统一（2026-12-02）

删除自建 Fix.cs，FightInput/RenderCommand 坐标统一 f64，Render 使用 f64.Float 转换到 Unity Vector3。位移累加保留 checked 溢出检查；30 项逻辑检查、Unity 编译及原有运行时回归通过。证据见 runs/20261202-f64-migration/。这不包含伤害、公式库接入或视觉战斗验收。

## Actor 框架结构（2026-12-02）

已建立无 Set 的 IActor/XActor、Property、技能/Buff/AI 接口与单文件 ActorUtility；Runtime 统一定点更新并维护 friends/enemies。属性动态添加、修正、深拷贝/应用和基础冷却/Buff 到期处理可运行。范围不含伤害、完整施放、AI 决策或场景战斗接入，不推进 M2 完整闭环。结构说明见 modules/actor-structure/README.md，编译、规则测试与独立静态审查证据见 runs/20261202-actor-structure/。

更新日期：2026-12-01。

用户目标：把 `D:/Works/rpg3x/master/v0` 的 Lua DEMO 产品化，保留 UI 和业务逻辑，用 C# 和本工程当前 Oathx 框架重写。用户已明确选择 **先完成本地可运行版本，服务端后续接入**。

开发入口：[迁移 Agent Skill](../../../../skills/oathx/rpg3x-migration/SKILL.md)。其来源导航和流程定义任务合同、代码职责、UI迁移、存档与独立验收。此文件记录实际进度，不重复维护规则。

## 实际完成

- 新项目已有 Launch/Login 基础，本地运行已验证；原始报告在 `runs/20261201-launch-login/acceptance/`。这不是旧 DEMO 业务迁移的完成证据，当前仍没有真实本地玩家档案/战斗流程。
- 已定位旧 Unity 2021.3.43f1 工程、Lua入口/系统/UI/实体/战斗目录、旧 `.xls` 配置、原生 prefab 和 Junction 指向。
- [初始来源清单](source-inventory-20261201.json)：120 个 Lua、82 个旧 C# 源文件、30 张配置表、Resources/Widgets 下45个 prefab、7个场景，均记录SHA256；这是指定目录内的文件统计，不是完整美术依赖统计或已完成迁移数量。
- 已抽样阅读 Application、XControllerSystem、XLoginSystem、XMasterEntity、UIConfigure；证实登录成功进入 Fight，以及远端补丁/登录/玩家数据依赖。尚未完成全部源码研究、旧工程运行或界面逐项对照。
- 已完成角色与战斗设计的第一轮源码研究，记录于 `modules/role-combat-analysis/README.md`。确认五类 Hero 职业、Monster/Boss/Pet/Interactive 分类，属性派生、技能等级与几何命中、AI 状态机、GameCopy/Endless/Challenge 三类战斗流程，以及伤害判定顺序。尚未在旧 Unity 运行时验证动画帧、NavMesh、Prefab 绑定和最终数值。
- 建立专用迁移 Agent 工作流、只读盘点脚本及状态入口。本轮没有修改产品 C#、Unity场景、prefab或旧工程，也没有启动全量迁移。

## 迁移队列

| 阶段 | 状态 | 下一步 |
| --- | --- | --- |
| M0 来源与行为基线 | researching | 补齐启动→档案→战斗调用链、旧 UI/资源引用和初始玩家/配置来源；在隔离副本获取运行证据。角色与战斗第一轮分析已完成，下一步核对初始档案、GameCopy 第一关和场景 Generator |
| M1 本地启动与存档 | pending | 定义版本存档、初始数据、本地档案入口及失败恢复；替换远端登录依赖，不伪造认证 |
| M2 首条战斗闭环 | pending | 依赖最小玩家/角色/资源数据，进入场景、战斗、结算、保存与再次进入 |
| M3 角色与养成 | pending | 背包/装备/技能/天赋及其页面与规则 |
| M4 经济和奖励 | pending | 商店、抽取、箱子、奖励、事务与重复操作防护 |
| M5 多玩法与辅助 | pending | 副本/无尽/挑战、引导/提醒/设置；在线匹配另列待接 |
| M6 本地产品候选 | pending | 完成Player资源/配置加载与离线核心循环、保存重启及整体回归 |
| M7 服务端 | deferred | 用户已决定后续接入；不作为当前本地开发阻塞项 |

队列顺序允许按真实依赖调整，不代表承诺每个阶段是单个类/单个系统。各模块开工时填写具体任务合同及验收用例，不批量生成空模块。

## 下一次开发 Agent 的首个任务

继续 M0 中服务于 M1/M2 的必要研究：追踪 XRootContext 的注册和 XMasterEntity 的初始化/数据同步，以及 XFightSystem 进入战斗前所需状态；定位真实初始配置和 UI/场景引用，形成首个可玩切片任务合同。然后按合同实施本地档案→战斗→结算→存档的最小闭环，按实际依赖拆分交付，持续更新本文件。

当前没有新的运行产品代码可验收。后续不得把旧 Login 的演示区服和待接提示当作该闭环已完成。

Agent 配置已安装到 `C:/Users/Administrator/.codex/skills/rpg3x-migration`，正文仍以仓库 Skill 为唯一来源。Skill 校验通过；盘点脚本已实际执行；development 漂移检查559文件无变化。Windows 上校验脚本需 `python -X utf8`，避免系统 GBK 默认编码误读中文文档。

## 续做指令

“使用 $rpg3x-migration，读取 migration/STATUS.md，从当前未完成切片继续；保留旧 DEMO UI与玩法，以本地可运行版本为第一目标，完成实现、自测、独立验收并更新状态。”

若本次只要求分析/计划，则只更新研究与任务合同，不自行把所有阶段作为当轮实施范围。若用户明确要求持续完成多个阶段，按阶段推进，不每个步骤重复申请已授予的授权。

## 登录 UI 横版切片（2026-12-01）

用户追加要求：按旧登录UI修改新登录页，新工程保持横版，删除旧工程没有的按钮。当前已实现旧素材和Logo动画复用、横版重排、仅登录Button与服务器Dropdown，删除其他入口及独立选区弹窗；本轮不扩展到本地档案/战斗/真实认证。交付记录为 `../runs/20261201-login-legacy-ui/README.md`，独立验收以同目录acceptance报告为准。M1/M2业务闭环仍未完成，不因UI完成而推进其状态。

登录UI切片验收：本轮横版UI运行功能 accepted，设计同步Studio revision7；只完成登录UI范围，未将M1/M2标记完成。验证及工具限制见 `../runs/20261201-login-legacy-ui/acceptance/report.md`。最终处于Edit模式，临时探针已清理。

## 最新方向修正（2026-12-01）

用户明确要求登录UI优化为 **1080×1920竖屏**，覆盖此前横版要求。当前预制布局、完整背景、CanvasScaler、Game View、Player默认方向及UIStudio revision9已同步。交付与复验见 `../runs/20261201-login-portrait/`；不要回退运行历史横版生成脚本。
竖屏切片独立验收已通过，截图为 runs/20261201-login-portrait/acceptance/closed.png；当前1080×1920为已验证UI基准，Unity已退出Play，Console零错误。

## Miniwow 实模主场景（2026-12-01）

用户单独授权将已制作的 Blender 实模拆分为 FBX，导入 rpg3x 并建立游戏主场景。已在 `client/Assets/Models/Miniwow/` 按 Buildings、Vegetation、Props、Terrain 分类导出 205 个 FBX（204 个可见实体加地形），附布局清单、18 个共享材质及地表纹理。

`client/Assets/Scenes/Home.unity` 是独立的主场景美术基础，包含模型实例、正交相机、灯光和 PlayerSpawn；构建列表保留 App 为首场景并追加 Home。用户随后要求将 Main 改名为 Home，已通过 Unity 资产移动保留原 GUID，并同步生成工具的输出路径；此前验收报告中的 Main 为历史名称。本次未接入登录后的场景切换、角色控制或战斗，不推进 M1/M2。没有为装饰物生成碰撞体或重新烘焙导航。原 Blender 造型及装饰物与导航重叠的已知限制仍然有效。

沿用 `Rpg3xIntegration.Configure` 的 Unity EditorSceneManager、AssetDatabase、PrefabUtility 原生资产制作方式；本次是 FBX 模型实例与场景制作，不修改 UI prefab，也不改 GamePlugin 的启动装配。`Rpg3xMainSceneBuilder.Build` 提供显式重建菜单；仅存在 `Library/MiniwowScene.request` 时才自动处理一次请求。输出固定场景路径属于编辑器制作目的地，不是业务运行时硬编码加载路径。

导入误差和运行截图见 `runs/20261201-main-scene/`。源码漂移检查559文件无变化。静态检查保留原始结果：新增编辑器代码的 OX027 为场景制作输出路径人工复核项；已有 Login/生成配置代码问题不在本次资产导入中修改。

## Login → Home 与原作相机（2026-12-01）

最新切片状态为 accepted（Unity Editor 本地范围），独立验收结果见 `runs/20261201-home-entry/independent-acceptance.json`。现有登录按钮通过 LoginEntity → LoginSystem → 常驻 Master → HomeSystem 进入本地主城；场景与系统来自 Excel。Home 真正就绪后才关闭 Login/Launch，失败保留重试；连续点击、返回、异步加载中取消及重入均有运行证据。

Home 的历史正交总览已替换为原作透视相机：35°/-135°、FOV25、原145.9焦点投影距离、裁面0.3/200；补偿导入高度偏移，支持有界拖动和缩放。独立复核确认205模型的位置和布局未变。1080×1920截图与完整运行用例在 `runs/20261201-home-entry/`，源码0规范错误、架构0问题，4项人工复核保留原报告。

完整行为映射、复现和边界见 `modules/home-entry/README.md`。这是 Editor Local 主城入口，不是真实在线认证；Player 配置与资源打包、手机触摸实机、角色/导航/战斗仍未完成，不推进M1/M2整体状态。

## 角色与战斗配置（2026-12-01）

21 张角色、战斗及依赖表完成 Excel 迁移、e2cs 导出和 Editor Play Mode 查表验证。范围、旧数据差异、缺省值和共享 ID 的处理见 modules/combat-config/README.md。实测记录在 runs/20261201-combat-config/。

## 多战斗运行句柄（2026-12-02）

状态 self-tested。CreateFight 返回 IFightRuntime，每场独立保存输入和逻辑帧，IFightSystem 管理多个实例及销毁。句柄归属与实例身份校验阻止外部/旧句柄误删。Unity 编译、Console、GameCLI 代码与架构检查以及多场状态隔离/销毁/确定性回放通过。接口和调度示例见 modules/battle-runtime/README.md，证据见 runs/20261202-battle-runtime/。

## 动态导航切片（2026-12-03）

com.oathx.pathfinder 已加入 DynamicGrid 动态阻挡、路径失效保留目标重算、GridCrowd 格子预约/侧让与轮转搜索预算；纯C#回归和Unity32角色两种地图600步验收通过，均零重叠/阻挡违规。500x500平均1.688ms/P95 11.146ms/最大20.238ms，仅调度计时；不是连续RVO或无死锁保证，尚未接入Battle角色。详见 runs/20261203-dynamic-pathfinder/README.md。

## 路径离墙与平滑切片（2026-12-03）

状态accepted（独立规则验收及Editor运行范围）。GridClearance软墙距代价与GridCrowd保守平地直线简化已接入性能场景，保留逐格原始路径及整段动态预约；窄路不硬封，坡面回退逐格。Unity32角色600步，64/500地图均0重叠0阻挡违规，跳过913/895中间点。性能与边界见 runs/20261203-path-smoothing/README.md；不代表Battle业务或Player发布验收。

## 全面导航性能基线（2026-12-03）

完成64组19200查询、19组13800多角色tick、6组Unity动态测试及保存的Level0资产查询，通行/重叠违规均0。512密集拥堵明显超预算（Unity128图P95约51ms），平滑增加分配和预约成本；开阔图Standard快于分层。Level0保存资产仍是全平全通行，不代表隆起地形。未改算法，完整数据与边界见 runs/20261203-pathfinder-full-performance/README.md。

## 寻路统一入口（2026-12-03）

PathfinderService为唯一公开运行操作入口，底层搜索/阻挡/角色/平滑类全部internal，业务仅获取只读角色状态。Sample和Editor调用已迁移；独立程序集封装测试、停止/恢复/移除/安全阻挡测试及Unity避让600步、独立32角色运行通过。见 runs/20261203-pathfinder-facade/README.md。

## 寻路坐标便捷重载（2026-12-03）

PathfinderService新增GridCell/定点世界坐标与TryFindPath、TryAddAgent、TrySetDestination等重载，Unity适配提供Vector3与float速度。外部入口保持统一，失败保留状态、越界不夹取，角色仍取格中心。外部程序集回归、Unity真实Vector3测试、独立审查、规范检查通过，见 runs/20261203-pathfinder-overloads/README.md。

## 编队轮廓采样（2026-12-03）

PathfinderService.GetFormationContour支持圆/凹五角星/梯形/三角形，固定点几何、保角点与有序槽位，标记阻挡/越界/同格并区分精确轮廓和格中心。纯C#、独立验收及Unity Vector3到达槽位测试通过。当前仅轮廓节点，不负责填充或角色匹配；见 runs/20261203-formation-contour/README.md。


## Home 战斗运行时与手动角色（2026-12-03）

状态 accepted（本地 Home 移动切片）。登录进入后按 CONST_HOME_RUNTIME 创建独立 IFightRuntime，加载/创建默认 HeroEntity、注册 Actor 并设置 AIMaster；原 Boy01 模型及 Idle/Walk 动画、原导航栅格化的定点 A*、点击移动/WASD与原角度相机跟随已接入。真实登录、移动、输入替换、离开重进和初始化失败恢复通过。IActor.SetInput 统一输入生命周期，旧 aiAgent 兼容映射 AIInput。完整英雄属性/技能/装备效果转换、自动战斗、屏幕摇杆及 Player/真机验收尚未完成。见 runs/20261203-home-runtime/README.md。

## 战斗外 HeroEntity（2026-12-03）

状态 accepted（数据实体与 Editor 范围）。新增 Systems/Hero/HeroEntity.cs 与 HeroStore.cs：按真实角色配置初始化英雄、技能、装备与天赋；独立快照/原子恢复、经验升级及版本化文件存档/备份恢复完成。五个角色配置均通过，独立验收 37 项断言及 Unity 编辑模式/Play Mode 实际 XEntity 验证通过；生产文件规范和架构 0 issues。尚未接账号英雄集合、UI、装备/天赋效果或 Actor 转换，GetBaseAttributes 仅为等级模板。见 modules/hero-entity/README.md 与 runs/20261203-hero-entity/。

## 行为树表达式与方法调用（2026-12-03）

已接入 rpg3x 独立定点表达式包 0.2.0；条件/动作表达式、黑板读写、Query/Command 白名单和 Actor 方法绑定完成。编辑器提供表达式配置与签名目录，静态校验不执行战斗回调。外部程序集 36 项断言、Unity 编辑模式与 Play Mode 实际 Actor 调用通过。同步表达式不替代跨帧施法/移动，未实现伤害与技能施放；见 runs/20261203-behavior-expression/README.md。

## 定点行为树与可视化编辑器（2026-12-03）

com.oathx.behavior v0.1 已加入项目：纯 C# 定点执行器、七类节点、typed 黑板、JSON/schema/能力目录、节点校验与 GraphView 编辑观察。BehaviorAIAgent 适配现有 Actor.Update(f64)，移除角色/销毁战斗清理 AI。Runtime 外部程序集独立验收及 Unity 编辑器操作、Play Mode Actor 生命周期自测通过；不是 Player 发布验收。群体树发布命令/单体消费/成员移除在测试绑定中通过，正式 Battle 群体管理与 Pathfinder 移动节点尚未接入。用法见 client/LocalPackages/com.oathx.behavior/README.md；证据见 runs/20261203-behavior/。
