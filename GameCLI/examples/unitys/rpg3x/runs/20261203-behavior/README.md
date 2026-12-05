# Behavior v0.1 验证记录

2026-12-03，rpg3x Unity 2022.3.62f2。包、JSON、编辑器与 Actor 接入已实现；未提交推送。

## Runtime 独立验收

`acceptance/Acceptance.csproj` 引用独立 Runtime 程序集，经公开接口构造树。全部通过，原始输出见 acceptance/results.txt。

- Q32.32 最小单位、long 极值及 10,000 个种子随机 raw 值的精确 JSON 数值往返。
- Wait 时间边界、零时间不推进、终态保持、实例状态隔离、创建后修改源定义隔离。
- 非法类型/时长、断链/环/不可达、缺失文档字段拒绝。
- ReactiveSelector 抢占、Stop 幂等、Exit 异常清理恰好一次，Stop/Reset 当次清理失败保留 Error。
- 测试群体发布命令、三个角色消费、相同命令 revision 不变、成员退出撤销、两个群体隔离。

初次失败的定点 decimal 往返精度及 Wait 参数校验已修复。后续改为 BigInteger 精确格式化/解析，绑定 schema 显式注册并校验。

## Unity 编辑器与 Play Mode

- `unity-editor-results.txt`：真实 EditorWindow/GraphView 的创建、添加、Undo/Redo、连接、断开、删除、保存、外部文件冲突保护，全部通过。
- `unity-runtime-results.txt`：Mode=Play，Actor.Update、禁用/恢复、完成、解绑、Fight 输入帧驱动、RemoveActor 与 DestroyFight 清理，全部通过。
- `editor-observed.png`：实际窗口截图，显示 Sequence 的成功/运行/未进入分支。截图为固定步长测试实例快照，不冒充完整游戏战斗。
- 首次扩展探针误用了输入帧 0；现有 Runtime 第一逻辑帧为 1，修正探针后通过，没有修改 Runtime 帧协议。
- 临时 Assets/Editor 探针移除并归档为 .cs.txt，Unity 回到 Edit 模式。最终编译/Console 结果另存 compile.json、console.json。

## 静态检查

共享 CodeVerify 新包 Runtime/Editor 和 BehaviorAIAgent：代码 0 error、架构 0 issue。两项 OX020 review 保留：TrySetValue(null) 明确返回 false 不改状态；Editor 自动布局跳过草稿中尚未存在的节点。规则哈希见 rules-sha256.txt。

来源机制与区别见 reference.md。原项目其他未提交改动未纳入本次修改范围，原有 Fight 仅追加 AI 清理与程序集引用。

## 性能范围

.NET 9 Release，100 预热帧 + 1000 测量帧，单个持续 Running Action/实例：最终复测 100 实例约 0.008 ms/帧，1000 实例约 0.064 ms/帧；每次测量总分配 40 bytes（Stopwatch 对象）。不包含 JSON、快照、导航、编辑器或完整战斗；不是复杂 AI 或手机性能保证。

## 边界

正式群体管理、编队分配、Pathfinder 移动叶节点、技能和伤害业务未实现。库已支持这些能力的绑定和注册，当前群体通过测试宿主证明可用。未验证 Player/IL2CPP、移动平台或跨平台回放；不宣称整体战斗完成。
