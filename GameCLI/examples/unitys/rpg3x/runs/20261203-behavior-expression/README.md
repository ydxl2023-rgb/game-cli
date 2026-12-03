# 行为树表达式接入验收（2026-12-03）

接入 rpg3x 独立 com.oathx.expression 0.2.0，数值使用共享 f64；miniwow 原表达式包未修改。behavior 增加 ExpressionCondition、ExpressionAction，支持黑板输入/结果写入、方法白名单和无副作用的静态检查。ActorExpressionBinding 开放现有属性、技能等级、冷却、友敌数量与驱散接口；编辑器自动加载相同签名目录。

## 验证

- acceptance/results.txt：外部程序集 36 项断言通过，包含定点边界、上下文隔离、Query/Command 权限、静态检查不执行回调、ReactiveSelector 抢占与 Exit。
- unity-edit.txt、unity-play.txt：真实 Actor 属性公式、ActorUtility 技能接口、实例隔离、编辑器 Expression 输入、Validate、Save 和 JSON 重载通过。
- BehaviorExpressionProbe.cs.txt：Unity 验收脚本归档；临时 Assets 脚本已移除，编辑器退出 Play Mode。
- code-report.json：18 个生产代码文件，0 errors；2 条已有人工审查项分别是 TrySetValue 的 null 失败返回与编辑器未完整草稿布局跳过节点。architecture-report.json 无问题。
- unity-compile.json、unity-console.json：移除临时脚本后的最终编译及错误日志。

## 范围

表达式动作是同步执行，不负责跨帧移动或施法。命令没有事务回滚；技能施放、伤害、Buff 创建和寻路命令不在本次范围。乘除使用 BigInteger，未承诺零分配，未开展大规模战斗性能或 Player/IL2CPP 跨平台验收。

接口、配置示例和方法目录见 ../../client/LocalPackages/com.oathx.behavior/Documentation~/expressions.md。
