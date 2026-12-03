# RPG3X 迁移状态

更新日期：2026-12-01。

用户目标：把 `D:/Works/rpg3x/master/v0` 的 Lua DEMO 产品化，保留 UI 和业务逻辑，用 C# 和本工程当前 Oathx 框架重写。用户已明确选择 **先完成本地可运行版本，服务端后续接入**。

开发入口：[迁移 Agent Skill](../../../../skills/oathx/rpg3x-migration/SKILL.md)。其来源导航和流程定义任务合同、代码职责、UI迁移、存档与独立验收。此文件记录实际进度，不重复维护规则。

## 实际完成

- 新项目已有 Launch/Login 基础，本地运行已验证；原始报告在 `runs/20261201-launch-login/acceptance/`。这不是旧 DEMO 业务迁移的完成证据，当前仍没有真实本地玩家档案/战斗流程。
- 已定位旧 Unity 2021.3.43f1 工程、Lua入口/系统/UI/实体/战斗目录、旧 `.xls` 配置、原生 prefab 和 Junction 指向。
- [初始来源清单](source-inventory-20261201.json)：120 个 Lua、82 个旧 C# 源文件、30 张配置表、Resources/Widgets 下45个 prefab、7个场景，均记录SHA256；这是指定目录内的文件统计，不是完整美术依赖统计或已完成迁移数量。
- 已抽样阅读 Application、XControllerSystem、XLoginSystem、XMasterEntity、UIConfigure；证实登录成功进入 Fight，以及远端补丁/登录/玩家数据依赖。尚未完成全部源码研究、旧工程运行或界面逐项对照。
- 建立专用迁移 Agent 工作流、只读盘点脚本及状态入口。本轮没有修改产品 C#、Unity场景、prefab或旧工程，也没有启动全量迁移。

## 迁移队列

| 阶段 | 状态 | 下一步 |
| --- | --- | --- |
| M0 来源与行为基线 | researching | 补齐启动→档案→战斗调用链、旧 UI/资源引用和初始玩家/配置来源；在隔离副本获取运行证据 |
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
