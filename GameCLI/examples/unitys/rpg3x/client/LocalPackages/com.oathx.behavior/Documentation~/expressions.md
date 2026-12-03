# 表达式与战斗方法

行为树依赖 rpg3x 的 `com.oathx.expression` 0.2.0。沿用原库的编译缓存、方法注册、Query/Command 权限、短路和命令元组语法；数值已迁移为共享 `f64`，没有浮点中转。miniwow 原包不变。

## 两种节点

| kind | 名称 | 行为 |
| --- | --- | --- |
| 7 | ExpressionCondition | expression 必须产生 Boolean，只允许 Query；true 成功、false 失败 |
| 8 | ExpressionAction | expression 可以调用 Command；Boolean 决定成功/失败，其它返回值默认成功 |

`expression` 保存公式或方法调用文本。`resultKey` 仅用于动作节点，可把结果写回已声明的 Boolean、Fixed、Integer 黑板键；Integer 必须为精确整数。没有 resultKey 时结果可被丢弃；不支持 Vector/String 黑板输出。

例如，黑板已声明 fixed 类型 `attack`、`multiplier`、`computed`：

```json
{
  "id": "calculate",
  "kind": 8,
  "children": [],
  "parameters": [],
  "expression": "attack * multiplier + 5",
  "resultKey": "computed"
}
```

普通公式可以直接读标量黑板变量。变量名需符合表达式标识符语法，方法调用可以嵌套；条件可使用 `&&`、`||`，运行时短路，但创建时仍检查所有分支的权限与类型。

## Actor 已开放的方法

`ActorExpressionBinding(actor)` 为每棵树创建独立引擎。数字参数中的 ID、等级和数量必须是精确整数，不会静默截断小数。

| 方法 | 分类 | 返回 |
| --- | --- | --- |
| HasProperty(propertyId) | Query | Boolean |
| GetProperty(propertyId) | Query | 当前 finalValue，Fixed |
| SetPropertyBase(propertyId, value) | Command | Boolean，缺失属性返回 false |
| HasSkill(skillId) | Query | Boolean |
| GetSkillLevel(skillId) | Query | Fixed 表示的整数等级，缺失技能报错 |
| SetSkillLevel(skillId, level) | Command | Boolean，调用现有 ActorUtility |
| ResetSkillCooldown(skillId) | Command | Boolean，调用现有 ActorUtility |
| GetFriendCount() | Query | Fixed 表示的整数数量，不包含自己 |
| GetEnemyCount() | Query | Fixed 表示的整数数量 |
| DispelBuffs(maxCount) | Command | Fixed 表示的实际移除数，沿用现有驱散规则 |

引擎还提供 `min/max/clamp/abs`。`GetProperty` 对不存在的属性报错；需要可选读取时先用 `HasProperty` 与短路条件判断。本文方法参数使用项目配置 ID，不绑定任何示例 ID 为产品数据。

```csharp
var binding = new ActorExpressionBinding(actor);
var service = new BehaviorService();
if (service.TryCreate(definition, binding, out var tree, out var diagnostics))
{
    actor.aiAgent = new BehaviorAIAgent(actor, tree);
}
```

普通自定义 Action/Condition 仍可以通过 ActorExpressionBinding 的可选 leaves 参数组合。群体宿主可以实现相同 IBehaviorExpressionBinding，注册自己的群体查询/命令；通用 behavior/expression 包不会反向依赖 Battle。

## 开发 AI 与人类编辑器

- `IExpressionEngine.GetFunctions()` 返回方法名、Query/Command、返回类型及有序参数类型，均为独立只读元数据。
- `Compile` 解析并缓存；`Inspect(program, variableTypes)` 仅推导变量与类型，**不会执行任何宿主回调**。
- `BehaviorService.Validate` 检查树结构和字段，`TryCreate` 进一步编译表达式并检查变量/类型/权限。不要用 Update 测试一个准备发布的命令配置是否合法。
- Unity 菜单 `Window/Oathx/Behavior Tree` 中选择 ExpressionCondition/ExpressionAction，编辑 Expression 和 Result key。Actor 方法目录由项目 Editor 适配自动提供。
- Editor 使用 `ActorExpressionBinding.CreateValidationBinding()` 提供签名，回调若被意外执行会直接报错，不创建虚拟角色或修改真实战斗。
- 方法白名单由宿主 Register 明确控制；不支持反射、成员访问或任意 C# 脚本执行。

## 执行边界

表达式动作是同步一次性动作，一次激活执行一次；需要跨帧 Running、取消和 Exit 清理的移动/施法仍应使用普通 IBehaviorAction。方法调用不是事务：前面已成功执行的命令，不会因后续除零或命令失败自动回滚。建议每个有副作用的动作只配置一个命令，参数使用 Query 或纯公式。

字面量解析向零截断；乘法向负无穷取整，除法向零截断；溢出和除零报错，节点进入 Error。算术采用带范围检查的整数运算，乘除会用 BigInteger；黑板表达式桥接也会复制和转换数值，不承诺零分配。错误通过节点快照和创建诊断返回。

尚未开放尚未实现的技能施放、伤害、Buff 创建和导航命令。现有 Add/Set/Reset 方法能力不代表已完成这些玩法。
