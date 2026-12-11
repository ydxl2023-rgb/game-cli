# 职责命名整理

2026-12-02，目标为 miniwow/client。用户要求补充命名规范，并整理所有以工单编号命名的文件和类型，包含 Editor；随后补查运行时代码。

## 规范与检测

- 共享约定：[职责命名](../../../../../../skills/oathx/development-rules/SKILL.md)，台账 C21。
- `oathx-code/10` 新增 OX031；`verify code` 独立扫描整项目自有 Assets 文件名及 C# 类型声明，包含 Editor、长期探针和 Shader 文件，指定 `--system` 仍执行。其他风格规则维持原有检查范围。
- 检测已知 MW/TASK/ISSUE/BUG/TICKET 前缀及全大写字母加连字符的编号；不把 `battle-4.png`、`hero_20075_01.png` 等来源命名误判为工单。其他编号格式、职责准确性及 Shader 内部标识仍需人工复核。第三方、生成代码及原始证据的排除见规则说明。

## 文件和类型迁移

|旧名称|当前名称|
|---|---|
|MW024BattleNumberProbe|MiniwowBattleNumberProbe|
|MW024ExactProbe|MiniwowBattleDeploymentProbe|
|MW024ExploreDispatchProbe|MiniwowExploreDispatchProbe|
|MW024GatherGeometry|MiniwowBattleGatheringGeometry|
|MW024HitReactionProbe|MiniwowBattleHitReactionProbe|
|MW024IndependentProbe|MiniwowBattleSessionProbe|
|MW024RoomFlowProbe|MiniwowBattleRoomFlowProbe|
|MW024SpeedProbe|MiniwowBattleSpeedProbe|
|MW024VisualCapture|MiniwowBattleVisualCapture|
|MW024WorldProgress.shader|WorldHealthProgress.shader|

前九项均在 `Assets/Editor`，同步修改文件名、类型、构造函数及调用引用。最后一项在 `Assets/Shaders`，内部稳定 Shader 名仍为 `Miniwow/WorldProgress`。现有制作、采集、回归脚本中的当前引用同步更新；原始日志、JSON、哈希记录、历史报告和源码快照保留原样，通过本表对照旧名。

运行时人工复核另发现 `BattlePassageView.Anim`，现改为同文件、使用类之前的 `BattlePassageAnimationNames`。动画字符串、序列化字段和播放逻辑保持原值。其他 `Fight*`、`Battle*` 等职责名称不因本次清理被任意替换。

## 参考机制与验证

- development `Assets/Editor/GameCLI/CurrencyProbe` 按检查职责命名；沿用 Editor 工具职责命名和运行时隔离方式。产品差异是保留现有 miniwow 专项工具，用具体职责替代历史工单号。
- 核对目标 UnityCLI `UnityCliAssetService.DoMove`：`ValidateMoveAsset` → `AssetDatabase.MoveAsset` → 读取目标 GUID。10 项资产均通过该正式入口移动；全部 `.meta` SHA256 和 GUID 与迁移前一致。
- development 源码漂移检查为 stale（559 文件，196 项变化），本次未刷新共享基线。
- 检查器正反例和架构测试共 17 项通过；包含 Editor 条件分支、文件/类型独立违规、--system 不能绕过、第三方/生成代码排除及来源资源误报回归。
- 命名检查覆盖 1785 项自有资产，当前 OX001/OX031 无错误；运行时文件清单为 129 项，只作为命名审查索引，不代表全量业务源码审计。
- BattleEntry 局部代码检查通过，架构检查通过。全项目风格检查另保留 `Assets/Scripts/Common/SafeAreaLayout.cs:56` 的 OX007，属于本轮开始前已存在的未跟踪文件，不在本次命名修改范围。
- Unity 编译完成，Console error 为 0。没有执行游戏流程回归；此轮针对命名、引用和 GUID 验证。

迁移计划、原始 CLI 移动回包、GUID 对照、调用脚本变更清单及编译/检查输出保存在 [Library/GameCLI/NamingMigration](../../../client/Library/GameCLI/NamingMigration)。Library 为本地证据目录，不作为发布资产。
