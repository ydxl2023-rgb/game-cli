---
name: oathx
description: 整理和使用 com.oathx.* Unity 框架的开发规范，按框架模块或业务系统选择独立 skill；用于框架接入、系统开发和框架维护。
---

# Oathx 框架

先读取 [开发规范](development-rules/SKILL.md)，再按任务读取相关 skill。本文只负责定位与职责划分，不替代各系统规范。

## 目录与职责

| 目录 | 适用任务 |
| --- | --- |
| [system-development](system-development/SKILL.md) | 独立 agent 将标准模板适配为具体产品系统的共享开发流程 |
| [rpg3x-migration](rpg3x-migration/SKILL.md) | rpg3x 旧 Lua DEMO 的 UI/玩法迁移到当前 C# 框架，先本地运行再接服务端 |
| [framework](framework/SKILL.md) | 一次性建立开发环境：包安装、CLI、生成器、最小启动与验收 |
| [practice](practice/SKILL.md) | 从 development 初始化无业务系统的干净工程，用于 GameCLI 实践与测试 |
| [core](core/SKILL.md) | XApp、插件、系统生命周期与事件 |
| [widget](widget/SKILL.md) | UIWidget、VM、Binding 与 Metadata |
| [widget-extension](widget-extension/SKILL.md) | UISystem、页面打开关闭与 Fancy 列表 |
| [sql](sql/SKILL.md) | SQLite 参数绑定、迁移、同步事务及原生平台适配 |
| [entity](entity/SKILL.md) | XEntity、实体管理与数据刷新 |
| [rpc](rpc/SKILL.md) | 网络会话、协议与业务通信接入 |
| [rpc-protocol](rpc-protocol/SKILL.md) | 通信消息命名、Req 前缀与发送/接收协议契约 |
| [bundle](bundle/SKILL.md) | 资源加载、AssetBundle 与热更新 |
| [avatar](avatar/SKILL.md) | 角色、特效与子弹组件 |
| system/launch | Launch：[开发](system/launch/development/SKILL.md) / [验收](system/launch/acceptance/SKILL.md) |
| system/sv-login | Login：[开发](system/sv-login/development/SKILL.md) / [验收](system/sv-login/acceptance/SKILL.md) |
| system/loading | Loading：[开发](system/loading/development/SKILL.md) / [验收](system/loading/acceptance/SKILL.md) |
| system/master | Master：[开发](system/master/development/SKILL.md) / [验收](system/master/acceptance/SKILL.md) |
| system/actor | Actor 角色基础：[开发](system/actor/development/SKILL.md) / [验收](system/actor/acceptance/SKILL.md) |
| system/battle | 战报驱动的战斗：[开发](system/battle/development/SKILL.md) / [验收](system/battle/acceptance/SKILL.md) |
| system/home | Home：[开发](system/home/development/SKILL.md) / [验收](system/home/acceptance/SKILL.md) |
| system/building | Village / Building：[开发](system/building/development/SKILL.md) / [验收](system/building/acceptance/SKILL.md) |
| system/function | Function：[开发](system/function/development/SKILL.md) / [验收](system/function/acceptance/SKILL.md) |
| system/red-dot | RedDot：[开发](system/red-dot/development/SKILL.md) / [验收](system/red-dot/acceptance/SKILL.md) |
| system/shop | Shop：[开发](system/shop/development/SKILL.md) / [验收](system/shop/acceptance/SKILL.md) |
| system/inn | Inn：[开发](system/inn/development/SKILL.md) / [验收](system/inn/acceptance/SKILL.md) |
| system/hospital | Hospital：[开发](system/hospital/development/SKILL.md) / [验收](system/hospital/acceptance/SKILL.md) |
| system/explore | Exploration：[开发](system/explore/development/SKILL.md) / [验收](system/explore/acceptance/SKILL.md) |
| system/graveyard | Soul sanctuary：[开发](system/graveyard/development/SKILL.md) / [验收](system/graveyard/acceptance/SKILL.md) |
| system/tax | Tax：[开发](system/tax/development/SKILL.md) / [验收](system/tax/acceptance/SKILL.md) |
| system/notice | Notice：[开发](system/notice/development/SKILL.md) / [验收](system/notice/acceptance/SKILL.md) |
| system/mail | Mail：[开发](system/mail/development/SKILL.md) / [验收](system/mail/acceptance/SKILL.md) |
| system/settings | Settings：[开发](system/settings/development/SKILL.md) / [验收](system/settings/acceptance/SKILL.md) |
| system/reward | Reward 公共展示：[开发](system/reward/development/SKILL.md) / [验收](system/reward/acceptance/SKILL.md) |
| system/item-slot | ItemSlot 基础控件：[开发](system/item-slot/development/SKILL.md) / [验收](system/item-slot/acceptance/SKILL.md) |

## 组织规则

- 数据库中的 Launch、Login、Loading、Master、Notice 是产品开发范式，不要求原样安装或组成固定业务。负责其中一个模块的独立 agent 先读 system-development，再读对应 SKILL；产品特有需求优先于示例业务，共享编码规范仍必须遵守。
- 新建系统的开发和验收 SKILL 均应接入[模板提取与复验](system-development/references/template-fidelity.md)，具体场景、数据和通过条件由本系统维护。
- 各系统 development/references/gamecli-example.md 保存旧 GameCLI 实现与历史同步资料，按需读取，不作为产品默认需求或当前数据库版本依据。开发与验收由不同 agent 负责，分别使用该系统的 development/SKILL.md 与 acceptance/SKILL.md；验收范围、用例与判定由各系统独立维护，不再使用统一系统验收入口。
- 所有使用该框架的 skill 放在 `skills/oathx`，一个系统一个目录；新增系统采用 `skills/oathx/system/<system-name>/development/SKILL.md` 与 `acceptance/SKILL.md` 成对组织。Launch、Loading 也采用该目录结构，但不因此新增 RuntimeSystem。
- 共享编码规范只维护一份；框架模块记录通用契约，业务目录记录该系统的数据、页面、配置和验收要求。不要将某个业务的限制扩展为整个框架限制。
- 新系统 skill 必须引用开发规范及实际使用的模块 skill，并补充到此索引。不要为尚未实现的系统创建空目录。
- 独立 agent 可直接读取目标系统 skill；skill 不自动创建 agent，也不自动授权提交、推送或数据库发布。

## 源码与项目定位

本目录向上两级为 GameCLI 根目录。当前参考工程为 `examples/unitys/development/client`，包在其 `LocalPackages/com.oathx.*`，业务在 `Assets/Scripts`。其他工程使用本规范时，先定位该工程实际包与业务目录，不硬编码本机绝对路径。

使用前检查目标版本源码和调用方；包内模板化 README 不能作为 API 依据。历史代码与最新用户规则冲突时，以最新规则为准，不批量改造无关旧代码。

这些包在多个工程复用，修改业务应优先落在业务目录。确需修改包时检查兼容性和该包自己的版本控制状态，不把外层 Git 状态当作包已提交。`com.unity.ai.navigation` 不属于 Oathx 框架。

Currency 可复用展示组件：[开发](system/currency/development/SKILL.md) / [验收](system/currency/acceptance/SKILL.md)。

Profile 公共组件：[开发](system/profile/development/SKILL.md) / [验收](system/profile/acceptance/SKILL.md)。


## RPG3X 专项开发

按任务选取专项。旧 Lua 来源和迁移流程见 [迁移入口](rpg3x-migration/SKILL.md)，通信标签与生成边界见 [协议规范](rpc-protocol/SKILL.md)。

| Skill | 适用范围 |
| --- | --- |
| [rpg3x-modeling](rpg3x-modeling/SKILL.md) | Blender 建模与 FBX |
| [rpg3x-scene](rpg3x-scene/SKILL.md) | Home 场景与地形 |
| [rpg3x-systems](rpg3x-systems/SKILL.md) | 业务系统与 C# 规范 |
| [rpg3x-ui](rpg3x-ui/SKILL.md) | UIStudio 与 Unity UI |
| [rpg3x-entities](rpg3x-entities/SKILL.md) | 战斗外实体 |
| [rpg3x-local-server](rpg3x-local-server/SKILL.md) | 本地服务器与登录 |
| [rpg3x-sql](rpg3x-sql/SKILL.md) | SQLite 存储库 |
| [rpg3x-world](rpg3x-world/SKILL.md) | 世界与帧通信 |
| [rpg3x-battle](rpg3x-battle/SKILL.md) | Battle 角色与属性 |
| [rpg3x-damage](rpg3x-damage/SKILL.md) | 伤害与战斗效果器 |
| [rpg3x-skills](rpg3x-skills/SKILL.md) | 技能学习与施法 |
| [rpg3x-avatar](rpg3x-avatar/SKILL.md) | 角色装配与动画 |
| [rpg3x-vfx](rpg3x-vfx/SKILL.md) | 三维特效与光照 |
| [rpg3x-pathfinder](rpg3x-pathfinder/SKILL.md) | 定点 A* 运行时 |
| [rpg3x-grid-bake](rpg3x-grid-bake/SKILL.md) | 导航烘焙编辑器 |
| [rpg3x-behavior](rpg3x-behavior/SKILL.md) | 行为树库与编辑器 |
| [rpg3x-ai](rpg3x-ai/SKILL.md) | 怪物与主角 AI |
| [rpg3x-maths](rpg3x-maths/SKILL.md) | 定点数学库 |
| [rpg3x-expression](rpg3x-expression/SKILL.md) | 表达式计算库 |
| [rpg3x-packages](rpg3x-packages/SKILL.md) | Oathx 依赖库集成 |
| [rpg3x-excel](rpg3x-excel/SKILL.md) | Excel 配置与导出 |
| [rpg3x-tasks](rpg3x-tasks/SKILL.md) | 任务与引导 |
| [rpg3x-director](rpg3x-director/SKILL.md) | 任务派发、空闲补位、抢占恢复与主线确定性 |
| [rpg3x-statistics](rpg3x-statistics/SKILL.md) | 玩家战斗、任务耗时、资源统计与弱项诊断 |
| [rpg3x-facilities](rpg3x-facilities/SKILL.md) | 建筑交互与修复 |
| [rpg3x-timeline](rpg3x-timeline/SKILL.md) | 世界时间与事件 |
| [rpg3x-verification](rpg3x-verification/SKILL.md) | Unity 运行验收 |
