---
name: development-rules
description: GameCLI Unity C# 开发强制规范。编写、修改或审查本仓库的 Unity 组件和业务系统，以及创建系统 skill 时使用，落实字段、序列化、UGUI 绑定、英文注释和返回值约定。
---

# GameCLI 开发规范

这些规则来自用户明确确认的工程约定。开始 Unity C# 工作前必须读取，提交结果前必须逐项核对。后续系统 skill 必须引用本规范；独立 agent 同样遵守。用户后续明确修改规则时同步更新本文件，避免保留相互矛盾的要求。

## 用户原作风格优先

用户指定原始参考代码时，必须先读 [原作风格实施基准](../references/development/AUTHOR-STYLE.md) 并核对具体源码方法。采用原作简短、直接的业务方法、Try/bool/out、就地处理结果和框架生命周期；不要默认加入多层校验、状态字段、通用包装及层层 try/catch。新增复杂度必须能对应当前明确需求和框架实际缺口，不能只以“更健壮”解释。

原文件的格式差异与用户后续具体修正以基准中的对照表处理；已明确的换行、空行、成员顺序和命名约定保持。测试通过不代表设计符合原作，交付前必须另外人工核对职责和代码必要性。此项是当前编写约束，不是待实施建议。

## 先参考工程，再编写代码

- 本次对话确认的要求、适用范围、工具覆盖及历史方案替代关系集中在 [已确认约定台账](../references/development/CONFIRMED-CONVENTIONS.md)。新增约束必须同时更新对应 Skill、检查实现/测试或明确的人工验证项，不重复复制整份台账。

## 事件、启动封装与业务标识

- 应用事件统一使用 `XPluginUtility.FireEvent`（立即派发）或 `XPluginUtility.PostEvent`（排队派发），禁止在业务代码和 UISender 中直接调用 dispatcher.DispatchEvent。统一入口不意味着改变时序；已有同步交接不能机械改成排队。GameUISender 是 GamePlugin.cs 内独立适配类，Send/Post 分别使用上述入口，不注入无用途的 dispatcher。
- 有初始化事务的系统采用成对私有方法 `bool Install<业务名>()` / `void Uninstall<业务名>()`。例如 OnActive 订阅后直接 `return InstallHome();`，OnDetive 取消订阅后调用 `UninstallHome();`。禁止用无业务后缀的 Install/Uninstall 隐藏父类方法；真正的 override 保持框架契约。没有安装事务的纯订阅系统不为形式增加空方法。
- Install 的 bool 表示当前同步步骤是否接受/完成；若内部启动异步操作，不表示资源就绪。实际就绪沿用 Runtime 状态及确认的系统事件。取消协程、关闭所属 UI、释放 Runtime 集中在配对卸载方法，不能只改命名却遗漏清理。
- 固定业务目的地使用枚举，配置读取、实体结果和事件载荷保持同一类型。配置文件可保存枚举名称，在读取边界转换；不能在分派时使用字符串白名单、ToString 或字符串常量代替枚举。动态协议文本不机械枚举化；展示文案另走语言表。
- 自动检查对应 OX024–OX030，实际识别范围及人工边界见 [规则说明](../../../clis/code-verify/RULES.md)。不能为了消除 review 隐藏变量名、移动文件或增加无用途包装。

- 每次 Unity 实现或重构前必须读取 [development 源码学习入口](../references/development/README.md) 与任务对应章节，执行其中的源码漂移检查，并阅读实际参考方法及目标包重载。记录沿用机制和必要产品差异；不得在已有配置/系统/UI/资源机制之外自行另写一套。文档过期先更新结论，再刷新哈希基线。全量索引不是全量逐行审计。

- 涉及 GamePlugin 的职责、启动顺序或命名时，读取 [GamePlugin 参考标准](../core/references/game-plugin-standard.md)，再核对目标工程及其框架实现。参考工程事实、用户已确认约束、待实施改进建议必须区分，不能把任一当前实现整体当作已批准模板。

- 先阅读目标模块和相邻实现，遵循现有目录、命名、组件生命周期与调用方式。不要用个人偏好替换工程风格。
- 以用户最新确认的规则为准：本次已确认采用私有字段，不再采用公开自动属性、公开 getter 或显式字段加公开属性的形式来暴露 UI 引用。
- 所有使用 com.oathx.* 框架的 skill 集中在 `skills/oathx`；每个系统或展示模块使用独立的 `skills/oathx/system/<系统名>/`，其下分别维护 `development/SKILL.md` 与 `acceptance/SKILL.md`，共享规范集中维护于本文件，系统特有要求留在对应 skill。框架模块也各自独立成目录，不混入业务系统实现。
- Windows 命令必须使用已安装的最新版 PowerShell 7，即 `pwsh.exe`；不使用 `powershell.exe`，除非用户明确要求兼容测试。

## 禁止擅自增加业务防御状态

用户明确删除 LoginSystem 的 requestTimeout、pendingRequestId、deadline 及对应 Update、回复关联判断。后续不得以超时恢复、迟到消息或已有测试为理由重新增加这套状态，也不得改名或移到辅助类继续保留。登录按协议结果直接衔接 Host → Login；协议已有 requestId 只作为消息字段构造，不在 System 中额外跟踪。超时、重试或请求关联机制只有用户明确要求时才加入。此约束不删除已确认的服务器认证、SQL事务和资源释放职责。

验证：人工核对 LoginSystem 无计时/请求追踪字段和对应 Update；检查其发送只构造消息、接收直接处理协议 code。旧超时/迟到过滤测试不再作为本业务验收要求。

## 本地展示先改配置表

商品、价格、奖励、限购、开放条件、展示顺序等可配置内容，包括本地演示数据，必须先修改产品 Excel 源表，再导表、接入 Entity 和 Widget。固定展示文案使用 propCommonText 的稳定 ID。禁止在运行时代码、预制生成器或手写 JSON 中临时拼装样例，禁止缺表时回退到硬编码值。验收时核对源表、导出数据与运行时展示，模板交付时携带对应配置包。

## 系统代码目录

所有系统统一按职责存放手写代码：

```text
<System>/
  <System>System.cs
  <System>Entity.cs
  OtherLogic.cs
  VM/
    VM<System>.cs
    VMItem.cs
  UI/
    UI<System>.cs
    UIItem.cs
```

- `VM/` 存放该系统所有 ViewModel，包括页面 VM 和列表项 VM；不再与 UIWidget 混放。
- `UI/` 只存放 UIWidget 实现，包括页面和列表项 Widget。
- 通用 UI 展示组件（如 Currency）沿用公共目录：UIWidget 放在 `Systems/Common/UI/`，VM 放在 `Systems/Common/UI/VM/`，不为其单独建立系统代码目录。
- 其余代码均放在系统根目录，包括系统逻辑、实体、数据类型及辅助代码，不另建 Components、Data 等子目录，除非用户明确要求例外。
- 本规则用于后续新建和整理系统；一次任务只迁移明确要求的系统，不自动批量搬动其他历史模块。
- 迁移通过 Unity AssetDatabase/UnityCLI 保留 `.meta` GUID；同步维护 SKILL 路径、源码包清单及工具引用，不手改自动生成代码，不改变 VM 字段顺序或 Metadata 绑定。

rpg3x 已确认目录例外：世界集成统一放 `Systems/World/`，公共基类 `PlayWorld.cs`，每种世界一个子目录如 `World/Home/`；System/Entity 留在所属系统目录。取消 IPlayWorld，保留 PlayWorld。新增世界沿用该目录结构。

## 类型、文件与资产的职责命名

- 自有类型、源码文件和资产按稳定的业务或工具职责命名，禁止用工单编号作为前缀或名称主体，例如 `MW024BattleNumberProbe`、`TASK-123-Health.shader`。工单编号用于任务记录、提交说明、历史证据和报告目录。
- 本规则同时覆盖运行时代码、`Assets/Editor` 制作/检查/采集工具、长期保留的测试探针和 Shader 等正式资产；不能因处于 Editor、名称含 Probe 或暂未发布而保留工单命名。临时工具完成后清理或归档，转为长期工具时按职责命名。
- C# 文件名与主要类型名一致，重命名同步更新构造函数、代码引用、反射/CLI 类型字符串、制作与回归脚本及当前使用文档。禁止保留旧工单名的兼容包装类。Unity 资产通过 AssetDatabase/UnityCLI 移动，保留 `.meta` GUID，并核对材质、预制和动态加载引用。
- 第三方、自动生成源码和不可改写的原包资源保留来源命名；历史原始日志、截图、哈希清单与源码快照保留原样，当前可执行脚本必须更新。不能通过添加自动生成标记或挪入第三方目录规避检查。
- `verify code` 的 OX031 在整项目自有 Assets 范围检查文件名和 C# 类型声明，包含 Editor、探针及 Shader 文件，指定 `--system` 仍执行。已知工单前缀、排除项和预处理分支边界见[规则说明](../../../clis/code-verify/RULES.md)；是否准确描述职责、其他工单格式及 Shader 内部标识由人工复核。

## 字段与序列化

- 业务系统之间禁止直接引用具体系统类型，包括字段、属性、局部变量、参数、泛型加载/查询、类型转换和实例/静态方法调用。不得以“使用时查询”或辅助方法包装绕过隔离；跨系统通过约定事件通信，系统装配和加载卸载由统一管理层负责。
- 交付同时执行 `gamecli verify code --project <ID> --system <目录名>` 和 `gamecli verify architecture --project <ID>`。前者检查编码风格，后者检查系统依赖；编译或运行通过不能替代架构检查。架构检查的静态覆盖限制必须随报告保留。

- 手写 C# 每条声明只允许定义一个变量。字段和局部变量即使类型相同也要分别声明、各占一行，禁止用逗号合并。
- Unity 生命周期方法、嵌套序列化类型及其每个字段都必须有英文 XML `<summary>` 注释。每组字段声明与下一组注释之间留一个空行。

- UI 引用和内部状态使用 `private` 字段，不对外暴露字段或包装属性。VM 的 `[Binding]` 字段适用下方专门规则，可省略 `private`（C# 类字段默认私有）。
- 字段、局部变量和参数使用小写字母开头的 camelCase，例如 `loading`、`loadingText`、`downloadPercent`、`launcher`。禁止 `m_Loading`、`_loading` 等前缀和下划线命名。
- 需要 Inspector 绑定的字段使用普通 `[SerializeField]`，禁止 `[field: SerializeField]` 和序列化自动属性。
- 纯运行时状态保持私有，仅在确实需要持久化或 Inspector 配置时才添加序列化标记。
- 类和方法沿用工程的 PascalCase 命名。

```csharp
/// <summary>
/// Status message displayed during loading.
/// </summary>
[SerializeField]
private Text loadingText;

/// <summary>
/// Whether progress updates target the download panel.
/// </summary>
private bool downloading;
```

## 场景配置引用

- 业务代码中的场景查找、加载及切换必须通过场景配置表取得路径；使用导表生成的稳定别名查询，例如 `Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path`。
- 禁止把 `Assets/Scenes/...` 写成业务字符串或 `const` 替代查表。先建立产品 `propScene.xlsx` 并导表，在依赖系统启动前完成配置加载；缺表、缺条目或空路径明确失败，不使用硬编码后备路径。

## 动画名称常量

- 手写 C# 中的动画名称必须定义为 `const string`，禁止在字段默认值、动画查找、播放调用或资源制作代码中直接散落字符串字面量。
- 同类动画名集中放在使用类声明之前的命名常量类型中，例如在 `ActorShape` 之前声明 `ActorAnimationNames`；运行时代码、编辑器制作代码及相关验证复用这些常量。
- 常量遵循字段命名规范并添加英文 XML 注释。需要序列化的动画映射仍可保留，默认名称引用常量；不要通过修改第三方代码或手写场景 YAML 落实此规则。

## VM 绑定字段格式

- `[Binding]` 或 `[Binding(typeof(...))]` 必须独占一行，字段声明放在下一行，禁止属性与字段声明写在同一行。
- VM 绑定字段保持私有语义和 camelCase 命名，但不强制显式声明 `private`；允许省略，沿用所在 VM 的统一风格。不要把省略 `private` 误判为公开字段，也不要为此强行补写关键字。
- 每组英文注释、Binding 属性、字段声明之间保持紧凑，不同字段组之间空一行。
- 此规则仅针对 VM 绑定字段，不放宽组件 UI 引用的序列化和封装规则。格式调整不得改变字段名称、类型、顺序及 Sync 类型，以免影响生成代码和 Metadata。

```csharp
/// <summary>Close the dialog.</summary>
[Binding]
ButtonClick closeClick;

/// <summary>Available server categories.</summary>
[Binding(typeof(SyncFancyGridScrollView))]
VList<VMServerGroupItem> groups;
```

## UGUI 组件与引用绑定

展示业务数据或响应用户操作的页面、商品卡和列表项优先使用 UIWidget、VM 与预制 Metadata。演示数据和正式数据走相同绑定流程。动态列表先核对已有的 VList、SyncScrollRect 和 Fancy 列表能力；原生布局组件负责尺寸与排列。

- 图片 VM 字段优先使用 `string` 资源路径，交给现有 SyncSprite/SyncImage 和统一 UILoader 加载。不得为了同时接受路径与 Sprite 默认声明为 `object`，也不在业务 System 中先加载 Sprite 再赋给 VM。只有运行时生成图片等确实没有资源路径的场景才考虑直接 Sprite，并明确理由。

- 页面资源按所属系统归档到 `Assets/Data/Widgets/<系统>/`。该系统的分页、伴随 Widget、弹窗及专属图片、动画均放在同一系统目录内；独立 Widget 类或独立数据库模板不改变资源归属。带配套资源的子页可以保留同名子目录，例如 `Assets/Data/Widgets/Loading/Loading.prefab`。独立复用的小预制统一归入 `Assets/Data/Widgets/Common/Micros/`，包括物品槽、奖励、货币栏、头像/快捷入口、商品卡与可选标记；若只有一个 prefab（及其 .meta），没有配套资源或子目录，直接存放在 Micros/<名称>.prefab，不创建同名目录；包含多个预制、Parts 或专属图片、动画、材质时，才保留模块目录并随模块管理。共享字体等公共资源可继续位于 Widgets/Common。禁止再为小预制建立 Widgets 下的同级模块目录，也不生成到 Assets/Resources/UI。

通用 UI 图标统一存放于 `Assets/Data/Widgets/Common/Icons/`。货币、道具、头像、入口、红点和状态标记由各系统及 Micros 引用同一资产。导入前先核对图片内容、Sprite 导入设置和子资源标识。迁移时保留主资产的 .meta，合并副本后更新 GUID 引用、配置路径、动态拼接路径及生产脚本。系统专属背景和动画帧随所属系统管理。发布模板时按实际依赖收录公共图标及其 .meta，并验证独立安装后的路径。
- Micros 只规定 Unity 资源位置，不改变代码归属：通用组件仍在 Systems/Common/UI 及 VM 子目录，商品卡等业务组件仍在所属系统 UI/VM。已有同名旧皮肤保留 GUID，不以迁移覆盖或替换；当前旧 Micros/ItemSlot.prefab 与新 Micros/ItemSlot/ItemSlot.prefab 并存。
- Widget 的 `[Config]`、CLI 生成目标、模板 scripts 中的资源路径必须一致使用该目录。初始化新工程时建立此目录；迁移现有资源使用 Unity AssetDatabase/UnityCLI 保留 `.meta` GUID，并核对场景、Metadata、序列化引用和资源加载。
- 路径或代码迁移时同步数据库当前标准模板与源码包，重新计算源码 SHA256；保留历史版本用于回滚，不覆盖模板布局。AssetBundle 发布前重新生成资源索引并构建资源包，不能复用旧路径的构建产物。

- 根据当前 prefab 的实际层级、组件和展示需求实现功能。先检查资源，不凭节点名称假设组件类型，不复制旧界面字段来代替当前设计。
- 固定 UI 引用全部通过序列化字段绑定，禁止 `transform.Find`、`Require<T>("路径")`、全场景搜索等运行时查找绑定，也不添加自动查找兜底。
- 组件通过实例方法对外提供操作，内部 UI 引用不暴露给调用方。引用该组件的一方同样使用私有序列化字段；跨系统操作提供明确的方法入口。
- 修改字段名称或序列化方式时迁移已有引用，保存并核对实际场景或 prefab 中的引用，不能只让代码编译通过。
- 区分 prefab 资产与场景实例绑定；交接时准确说明保存在哪一层，不能把场景绑定描述成 prefab 已绑定。
- 使用现有 UnityCLI 工具链进行资源生成、组件绑定和保存；生成 prefab 先 dry-run，再正式生成。不要手写或拼接 Unity 资源 YAML。

## 类成员声明顺序

- 字段和属性集中声明在类开头，必须位于构造函数之前，禁止穿插在方法之间或放到构造函数之后。
- 统一顺序为：字段与属性 → 构造函数 → 方法。多个构造函数连续放置；构造函数区域之后只编写方法。
- 方法区域必须按“生命周期重写方法 → 公共方法 → 私有方法”排列。`OnActive`、`OnDetive` 等生命周期重写方法必须放在方法区域最前面，通常按激活、停用顺序排列；这里的“最前面”不改变字段、属性和构造函数在前的规则。
- 普通 `public` 方法必须位于 `private` 方法之前，不得交错排列。存在普通 `protected` / `internal` 方法时放在公共方法之后、私有方法之前。同组内按职责组织，调整顺序时连同 XML 注释和特性整体移动，不改变方法逻辑。
- 没有显式构造函数的类，字段和属性仍必须位于第一个方法之前，不为满足顺序添加空构造函数。
- 调整声明位置时保留字段和属性各自的相对顺序，尤其不得改变 VM 绑定字段顺序或 Metadata 契约。

## 数据存储键

- 数据存储键统一采用 `系统.类名.变量名` 三段格式，各段全部小写，以英文句点分隔，不使用项目名前缀或额外下划线。
- 例如 Login 系统中 LoginEntity.selectedServer 的键为 `login.loginentity.selectedserver`，recentServer 的键为 `login.loginentity.recentserver`。
- 业务代码不得手写存储键字符串。统一调用 `StorageKey.For<TSystem, TEntity>(entity => entity.property)`，通过类型信息和表达式中的 MemberInfo 反射生成键；系统段取系统类名去掉末尾 System，类名和成员名取真实声明名称，最后 ToLowerInvariant。
- 读取和写入使用同一生成接口；不执行或编译属性表达式。只接受实体的直接公共实例字段/属性，不接受嵌套路径或运算表达式。
- 当前 Login 已删除旧大小写键的兼容读取，只使用统一生成的小写键。不得擅自重新加入大写旧键或手写备用键。

## 状态类型

- 有限、明确的业务状态必须定义为 Enum，属性、参数、赋值和判断统一使用枚举类型及命名成员，禁止以 int 和魔法数字表达状态。
- 仅服务于某个实体的枚举与该实体放在同一文件中；枚举类型和成员使用 PascalCase，并提供英文注释。
- 外部数据转换为枚举时校验合法值；不能因为类型是 Enum 就默认所有数值有效。已有持久化或协议数值应保持兼容。

## 实体职责（所有系统强制遵守）

- Entity 保存业务数据，并封装校验、修改、查询、条件判断和状态计算。不得把实体降为公开数据容器，将操作规则分散到 System、UI、VM 或静态辅助类。
- System 负责生命周期、事件监听、时间/异步调度、通信编排与结果通知；按需获取 Entity 并调用方法。Entity 不直接打开关闭 Widget、加载卸载系统、发网络请求或派发应用事件。已有明确授权的本地持久化随实体修改方法一起完成。
- 仅需简单读写的数据可用公共属性；涉及校验、状态联动或保存的修改必须封装为方法，对外属性只读。禁止用统一 Set/Get 包装替代有意义的业务操作。
- 实体拥有的 List、Dictionary 等集合保持私有。查询提供业务方法、真正只读的视图或独立快照；元素本身可变时也必须复制或限制写入，不能只给集合加 private set 就认为已经封装。输入集合须验证并复制，禁止调用方在验证后绕过实体改写内部数据。
- 状态计算返回业务值或独立的变化快照，由 System 决定通知。查询不得依赖 UI 按钮状态；执行操作前必须由实体复核当前数据，不能信任过期展示快照。
- UI/VM 只承担展示与交互。局部滚动位置、分类显示标题、异步句柄、订阅和 Widget 引用属于展示/流程状态，不为形式统一塞进 Entity。无业务实体需求的 Launch、Loading 不强行新增 Entity。
- Entity 不输出本地化文案或资源显示逻辑；系统/展示层按业务状态转换。新增或修改系统时，同时检查调用方、源码包及验收规则，禁止保留直接改写内部集合的旧入口。

## 方法与属性语法

- 不使用 `=>` 表达式体方法或表达式体属性。采用传统 `{ ... }` 方法体，或符合该类型封装约定的属性写法（显式 `get` / `set` 访问器）。
- 纯数据类型的成员使用公共 camelCase 自动属性，不使用私有 readonly 字段搭配简单取值方法。仅包含读取、赋值，没有其他操作的数据使用属性，不额外编写 Get/Set 方法对。属性声明后换行，再写 `{ get; set; }`，沿用既有实体风格。
- 纯赋值初始化使用对象初始化器，不编写只执行 `this.xxx = xxx` 的传参构造函数，也不为了区分参数与成员添加显式 `this.`。确有初始化行为的构造函数（例如恢复本地数据）可以保留。
- 形参必须使用能描述输入角色且与成员不同的名字，禁止使用 `this.member` 区分同名形参。例如使用 `FightFrame(int sourceFightId, long frameTick, RenderCommand[] renderCommands)`，方法体写 `fightId = sourceFightId;`、`tick = frameTick;`、`commands = System.Array.AsReadOnly(renderCommands);`。同步更新 XML 参数注释和命名实参。自动检查 OX031 将方法或构造函数中与形参同名的显式 `this.member` 报为错误。
- 赋值后还需保存、同步、通知等操作时，使用传统方法体，将赋值及后续操作封装在同一个方法中。禁止拆成“外部属性赋值，再调用保存/同步方法”，避免调用方遗漏必要操作。
- 此类数据可通过 `{ get; private set; }` 属性对外只读，修改必须调用业务方法。例如 LoginEntity.selectedServer 只读，SelectServer(serverId) 统一执行校验、赋值和保存。
- 实体数据属性不属于 UI 引用，不受“UI 引用不对外暴露”的限制。

```csharp
/// <summary>Player identifier.</summary>
public int pid
{ get; set; }

/// <summary>Currently selected server identifier.</summary>
public int selectedServer
{ get; private set; }
```
- 此规则不禁止事件回调、LINQ 等场景中的 lambda 表达式；不能将所有 `=>` 一概替换。UI 引用仍遵循私有字段要求，不因允许属性语法而对外暴露。

## 方法返回值

- 系统级别的类关闭 Widget 时，必须统一调用 `UISystem.CloseWidget(System.Type[] types, System.Action complete = null, bool immediate = false)`，由调用方通过类型数组明确传入要关闭的页面；单个页面也使用数组，禁止继续使用泛型单页关闭接口。同一次系统退出需要关闭多个页面时合并为一次数组调用，保留必要的关闭顺序和 immediate 设置。
- 关闭页面前必须显式声明局部变量 `System.Type[] widgets = new System.Type[] { ... };`，每个 `typeof(...)` 独占一行，再调用 `CloseWidget(widgets, ...)`；禁止在调用参数中内联构造数组，单个页面同样遵守。数组声明与关闭调用之间空一行。数组只包含该操作负责关闭的页面，不扩大到其他系统。

```csharp
System.Type[] widgets = new System.Type[] {
    typeof(UIServerSelect),
    typeof(UILogin)
};

UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
```

- `UISystem.OpenWidget<T>` 是异步页面打开入口，必须传入显式完成回调，禁止传 `null`。调用前在回调外检查 `IsActive()`，未激活则返回 `false`，不发起打开请求。页面就绪后的操作放在回调中；不能把即时返回值当作加载完成，也不能用回调中关闭页面代替调用前的激活检查。系统停用时在 `OnDetive` 中关闭页面。

- 自定义操作方法需要通过提前返回结束某个处理分支时，采用有意义的 `bool` 结果，不写 `void` 方法中的裸 `return;`。例如 `UpdateProgress` 完成当前面板更新后返回 `true`。
- 明确返回值语义：成功完成操作返回 `true`，存在正常的未完成或拒绝执行情况时返回 `false`；不要为了凑分支吞掉异常或伪造成功。
- Unity 生命周期、事件委托、继承重写等框架规定的签名保持兼容；不为这条规则修改固定签名。没有提前返回需求的显隐等简单方法可以保留 `void`。
- 方法返回结果时补充英文 `<returns>` 注释。

## System、Widget 与 UI 意图事件

- 业务 `RpcServerCallClient` 接收方法统一返回 bool：接受/完成当前步骤为 true，拒绝/忽略/失败为 false；不影响广播或生成网络回复。保持发送声明及固定回调签名。详见 [RPC 协议规范](../rpc-protocol/SKILL.md#客户端-rpc-接收返回值)。

- 支持 bool 重载的 XEventModule 可直接订阅 `bool OnX(Request request)`，不增加业务 void 转发方法。true/false 表示同步操作接受/未执行，事件派发忽略返回值并继续广播；不代表异步操作完成。保留现有 void 回调兼容。rpg3x 已接入，其他包先核对实际签名。

- System 管理激活、订阅、业务校验、实体操作及窗口开关。主页面、弹窗和列表项的 VM 均由所属 Widget 绑定和修改。System 不读取或缓存 VM，不透过 Widget 注入按钮委托。
- `UIWidget<TVM>.Ref(VM)` 校验 VM 类型、建立 Metadata 绑定、订阅属性变更并初始化 VM，最后通过 `return Bind();` 返回子类的绑定结果。
- 页面、弹窗和列表项在 `protected override bool Bind()` 中连接按钮及完成当前 VM 的一次绑定。直接使用已就绪的 `vm`。无需自定义绑定时沿用父类默认的 `true`。仅当控件确实需要在基础绑定前执行逻辑（如注册自定义同步器）时才重写 `Ref`。
- `Active()` 负责每次打开时的入场动画、默认页签等展示复位。`Invalidate(entity)` 负责随后可重复执行的数据刷新。两者都应避免重复注册按钮。
- 需要业务处理的操作用具有业务语义的强类型 `IEvent`，优先通过 `UIWidget.Send` 同步派发，监听器在调用返回前执行。需要延后处理时显式使用 `Post` 入队，监听器在事件循环处理队列时执行。同步监听器如需卸载自身所属系统，通过排队的生命周期请求交由 Master 处理。应用通过 `new ResourceConfigure(adapter)` 向 `UISystem.Startup` 注入 `UISender`，发送端通过 `UIResourceManager.GetSingleton().GetSender()` 读取当前接口，由适配器转交业务事件总线；System 在打开窗口前 `Subscribe<T>`，在 `OnDetive` 先 `UnsubscribeAll()`，空一行再关闭窗口。纯显示交互可在 Widget 内完成。
- **本系统所有由 UI 发起的业务请求事件类型统一定义在主 UI 源文件**，例如商城主页面、商品卡、购买弹窗的请求均声明于 `Shop/UI/UIShop.cs`。UI 业务请求统一采用 PascalCase 的 `Req<系统名><动作>`，动作使用动词或动宾短语，例如 `ReqShopClose`、`ReqShopSelectProduct`、`ReqShopConfirmPurchase`。声明、发送和订阅使用同一类型，载荷只含处理该操作所需的业务 ID 或值。列表点击在视图将行索引转换成所展示记录的 ID。不要携带 VM、Widget、sender 或回调。领域通知仍由其业务模块定义。
- UI 请求继承共享的 `UIRequestEvent`（`Systems/Common/UI/UIRequestEvent.cs`）。每次操作新建请求。无参数按钮可直接绑定 `vm.CloseClick = Send<ReqShopClose>;`，带参数操作使用 `Send(new ReqShopSelectProduct { productId = id })`。统一入口按实际 Widget 类型填写 `sourceKey`。基类在创建时记录本地 `Time.frameCount` 到 `createdFrame`，反序列化时保留原值。入队后保持载荷不变。独立交付系统时包含此公共源码依赖，复用工程中已有定义。
- 实体变更后，System 向已打开的 Widget 调用强类型 `Invalidate(entity)`。Widget 将实体投影为文本、列表、图标及状态；重复刷新同一状态不会二次订阅、提交业务、打开页面或重播入场动画。没有业务实体的纯展示控件保留其显示 API。
- 验收覆盖按钮经事件触发业务、同一状态连续刷新、关闭再打开只响应一次。检查 System 和子窗口同时满足规则。

## 空行与逻辑分组

- 块 Lambda/匿名委托的 `{` 必须另起一行，禁止 `session => {` 或 `delegate(...) {`；块内沿用普通方法的缩进和逻辑分组。OX032 检测。简短表达式 Lambda（如 `x => x.id`）保持合法。
- 带块回调的独立调用（例如 `database.Transaction`）作为一个操作组，与同一块中前后相邻语句之间保留空行；位于块首/块尾不额外插入空行。OX034 检测，注释行不能替代空行。
- OX032/033/034 是 error，不允许降为 review。交付前必须执行当前版本代码检查并消除 error；修改检查器后运行 `python GameCLI/clis/code-verify/tests/layout_rules.py` 的正反例回归。自然语言的业务分组仍需人工检查，不能把静态通过等同于所有排版已正确。

```csharp
ServerHeroData result = null;

database.Transaction(session =>
{
    if ((long)session.Scalar("SELECT count(*) FROM server_hero") == 0)
        throw new InvalidOperationException("Login must initialize the player before entering Home.");

    result = Read(session);
});

return result;
```


- `if`、`else`、`for`、`foreach`、`while` 的执行语句必须另起一行并缩进；禁止 `if (condition) return false;`、`if (condition) throw ...;` 等同一行写法。单语句分支可以省略大括号，但不能省略换行。本文其他位置的内联代码只说明语义，不能作为代码排版范例。由通用检查器 OX033 检测，不再仅依赖历史专项脚本或人工检查。

- 手写 C# 代码行最多 120 列（包含缩进，Tab 按 4 列制表位计算），由规则表 `maxCodeLineLength` 和 OX019 检测。超长复合条件按 `||` / `&&` 分项换行，运算符放在续行开头；保留括号、短路顺序与逻辑。长参数列表和调用链按参数/调用步骤换行，不为缩短行宽改变业务逻辑。纯注释、行尾注释和多行字符串正文不计入代码行宽。

- 多行对象、集合或数组初始化的局部声明作为独立准备块，与同一语句块中前后相邻语句之间空一行；块首/块尾无需额外空行。注册同步器、构造 ResourceConfigure、调用 Startup 分属独立步骤。普通连续单行声明或赋值仍保持紧凑。

- 成员注释前必须与上一组成员声明保留一个空行，禁止字段声明后紧接下一成员的 `/// <summary>`。此规则适用于所有字段、属性、构造函数和方法，不仅限于 VM；类的第一个成员无需在开括号后额外插入空行。注释、特性和其对应声明属于同一组，组内保持紧凑。

- 获取 VM 或实体后立即单独检查有效性，再读取属性或调用方法。支持框架布尔转换的对象统一使用 `if (!vm)`、`if (!entity)`，bool 方法中返回 `false`；不要把 VM 检查藏在获取 Widget 的复合条件中，也不要链式调用 `QueryEntity<T>().Member`。
- Widget 内使用 VM 前的有效性检查与使用属于同一组；实体查询与判空属于另一组，两组之间空一行。方法内按“获取与校验 → 准备数据 → 修改/保存实体 → 刷新 UI → 后续操作 → 返回结果”分块，不同职责之间空一行。
- `OpenWidget` 完成回调中的 Widget 检查必须使用 `if (widget) { ... }` 正向包裹初始化逻辑，禁止以 `if (!widget) return;` 开头。在该块内调用 Widget 的页面方法，VM 判空由 Widget 负责。
- 框架规定的 void 回调保留签名，其中 VM 无效时可使用 `if (!vm) return;`，不要为了返回 bool 改变委托契约。自定义 bool 操作方法仍使用 `if (!vm)` / `if (!entity)` 返回 false，并向调用方传递失败结果。

- 执行赋值、保存、同步或其他操作后，`return` 之前必须保留一个空行，将处理过程与返回结果分开。此规则同样适用于前面是完整条件块的情况。
- 直接作为 `if` 分支的提前返回与条件保持紧凑；方法或分支内只有一条 `return` 时，不在开括号后机械添加空行。

```csharp
selectedServer = serverId;

PlayerPrefs.SetInt(StorageKey.For<LoginSystem, LoginEntity>(entity => entity.selectedServer), selectedServer);
PlayerPrefs.Save();

return true;
```

- 不同职责的操作块之间使用一个空行分隔，不把多个独立步骤紧贴在一起。
- 数据赋值完成后，与后续保存、同步、通知等操作之间必须空一行。例如 `recentServer = selectedServer;` 与 `PlayerPrefs.SetInt(...)` 之间空一行；`SetInt` 和 `Save` 属于同一持久化操作组，保持紧凑。连续赋值属于同一组，不要求每条赋值之间都空行。
- 例如 `OnDetive` 中的 `UnsubscribeAll();` 与关闭页面的 `CloseWidget` 调用之间必须保留一个空行，区分订阅清理和页面关闭。
- 同一逻辑组内保持紧凑，不机械地在每条语句之间插入空行。

## 固定文案与多语言

- 预制中的固定标题、按钮名、说明文字直接保存在 Text 等文本组件上，不为静态显示创建 Entity 属性、VM Binding 或 System 转发赋值。VM 只承载实际动态显示数据和交互；禁止按节点路径生成 label 加数字的占位属性。未接业务的倒计时和活动占位保留空文本，不把源工程 FID 或测试数值当成产品数据。
- 业务代码需要选择、格式化的固定文案，以及需要多语言的文本源，统一维护在目标产品的 `config/propCommonText.xlsx`（development 自身的源表位于 `examples/unitys/development/config/propCommonText.xlsx`），包括按钮、标题、提示、状态名称和带参数的完整句式；业务代码不再硬编码这些显示文本，也不另建系统专用文案表。
- 静态预制文案需要多语言时，由 UI 文本本地化组件按配置 ID 读取，不能因此添加 Entity → System → VM 中转。本地化组件未接入时明确标注尚不支持语言切换；已有源表条目可以保留作为本地化资料。
- 每条表内文案使用唯一且稳定的 `ID` 别名和 `NumID`。代码引用导表生成的 `Config.Excel` 别名常量，通过 `CommonText.Get(id, args)` 查询，不手写数字 ID，不直接依赖自动语言表的行号别名。
- `Context` 维护源文案；导表自动提取到 `propLanguage.xlsx`。不要将生成的语言表作为新增固定文案的源表，也不要手改生成的 C# 或 bytes 文件。
- 动态值使用 `{0}`、`{1}` 等占位符，整句放在表中，禁止在代码里拼接中文片段。实体只提供状态与数据，由 UI/系统选择文案 ID。
- 用户输入、服务端公告正文等动态内容不作为固定文案；英文代码注释、诊断日志、路径和内部标识也不属于界面文案。
- Excel 编辑使用 UnityCLI，先 dry-run 再写入。导表后验证每个 CommonText ID 都能解析到语言文本，尤其检查最后一行；编译并检查 Console。
- 当前导表器重建语言表，不保留已有外语翻译。导表前检查并备份已有翻译，禁止覆盖丢失；存在翻译时先实现保留/合并流程。本次 Login 迁移确认外语列为空。
- 后续新增和修改 UI 必须遵循本规则；历史系统的全量迁移按任务范围逐步进行，不能宣称未检查的 prefab 固定文本已完成本地化。

## 英文注释与默认参数

- 类、字段和方法使用英文 XML 注释，说明实际职责；带参数的方法补充有意义的英文 `<param>`，有返回值时补充 `<returns>`。
- 实现中的必要说明使用英文注释。注释必须与代码行为一致，不写空洞或过期说明。
- 默认参数禁止中文，使用英文，例如 `ShowUpdate(string message = "Downloading resources...")`。
- 不因为这条规则擅自翻译用户已编辑的 UI 文案或本地化资源；该限制针对代码中的默认参数。

## 验证与完成条件

- 代码交付执行 `gamecli verify code --project <ID>`，默认覆盖 Assets/Scripts 手写代码，不能只检查系统目录而遗漏 GamePlugin。`--system` 用于局部复查，仍检查共享 GamePlugin/RuntimeSystem；项目生成目录与报告中的排除项必须人工核对。
- 检测规则配置位于 [rules.json](../../../clis/code-verify/rules.json)，规则流程与覆盖边界见 [RULES.md](../../../clis/code-verify/RULES.md)。每次检查加载规则表并记录版本、哈希；新增反复出现的违规必须补充检测实现及正反例测试，不能仅追加文字约定。配置损坏或缺失时检查必须失败。

- 检查字段是否保持私有 camelCase（VM 绑定字段允许省略 private）、VM 的 Binding 是否独占一行、序列化是否使用普通 `[SerializeField]`、是否遗漏英文注释、是否存在中文默认参数或固定 UI 路径搜索。
- 代码或签名修改后执行 Unity 编译并检查 Console。引用变更后核对字段非空且指向正确对象；涉及显示和进度逻辑时验证实际 UI 行为。
- 注释或简单文案修改按影响范围验证，不机械重复完整运行测试。
- 保留任务范围外的用户修改。交接只陈述实际完成的检查，明确区分编译、编辑器验证和完整运行流程验证。

## 列表能力优先复用

新增列表前必须检查当前包的 SyncGroup、SyncScrollRect、FancyView 与 FancyGridScrollView 的实际绑定、模板和生命周期实现。固定异构条目组可用 SyncGroup 配合显隐；统一模板动态/虚拟列表优先用现有列表组件。只有具体、已验证的能力缺口才允许扩展，不按系统复制列表创建、销毁和绑定机制。SyncGroup 按直接子节点顺序绑定，不支持任意长度增删；必须保证顺序与数量，避免重复 Ref。

### OX020 参数判空

后续操作已能明确报告失败时，删除仅用于抛出 ArgumentNullException 的重复参数检查。必需参数由正常操作暴露错误。不要用提前返回、默认值或跳过操作掩盖调用方错误。检测器对参数与 null 比较后直接 return 或抛出 ArgumentNullException 的分支提示 review，包括 || 组合。可选输入、配置读取失败、正常生命周期状态等分支应能说明具体行为。构造时需要拒绝无效依赖、外部 API 明确约定异常类型等情形按契约复核。

### OX021 系统激活

RuntimeSystem.Active 统一处理重复激活。业务 OnActive 负责初始化，禁止再用 IsActive 或随激活和停用翻转的字段提前返回。检测覆盖直接继承 RuntimeSystem 的系统和方法顶层的简单判断。异步请求版本必须能指出具体的旧回调、替代请求和结果消费位置。

### OX022 事件订阅

Subscribe 的事件参数必须直接传入具名回调方法，命名为 On 加 PascalCase 动作或事件名，例如 Subscribe<EnterLocalGame>(OnEnterGame)。禁止订阅时使用 lambda、匿名委托和 Handle 前缀。检测器检查单参数 Subscribe 调用的语法和名称。

### OX023 分开实体查询与使用

调用管理器的 QueryEntity<T>() 后先用有意义的局部变量接收结果，下一句再操作实体。直接访问查询结果的成员、使用条件访问或将查询内联为方法实参均报错。

## 异步状态的依据

增加 generation、requestVersion 或 ready 字段前，先检查框架的取消和就绪契约。UISystem 已用 loadingMap 请求身份阻止关闭后的旧页面加载回调，业务页面不得重复维护同一取消计数。就绪信息可从当前 Widget/VM 取得时直接查询。场景 AsyncOperation 不可取消，跨场景加载与卸载的失效检查按具体调用链保留并说明。

## Master 常驻与事件调度

Master 由启动配置安装并常驻，监听登录成功、返回登录、系统激活及系统关闭事件。登录与返回仅切换业务系统，保持 Master 实例。业务事件通过配置 ID 表达目标，由 Master 管理边界解析类型并调用 dispatcher。参考 development 的 pending 用于延后激活和取消等待请求，禁止为此建立玩家登录阶段机或在 GamePlugin 再维护一套系统组合流程。Master 仅在插件退出时释放，业务开关事件不得关闭常驻 Master。InstallOnStartup 只决定启动时是否自动 Load，不限制业务系统后续卸载。

## 配置装配与系统自治

Launch 完成后由 GamePlugin 读取配置，InstallOnStartup 非 0 的系统自动 Load。系统的初始化、事件订阅、资源加载及释放由自身 Install/OnActive/OnDetive/Uninstall 负责。管理器按事件装卸系统，不替其他系统处理内部事务；不得重复手动加载已由启动配置装配的系统。

## 2026-12-04：删除重复生命周期状态

Master 不得再维护 homeRequested、homeCreated、closing、failed 等 Home 生命周期镜像，也不得换成枚举或转移到其他类。按事件直接调用 dispatcher 装卸配置系统，由系统和世界自身负责资源生命周期。Home 加载失败记录错误并返回可重试的 Login，不在 Master 缓存失败标记等待关闭。

注册/注销允许重复时，不另加 responseRegistered；一次性 Home 回复在 Update 消费时注销协议，避免在 RPC 遍历中修改订阅。PlayWorld 是否启动使用已有 state，不另加 started。当前本地流程不额外建立请求 ID 跟踪；未来远端需求以实际通信契约单独设计。

此修正覆盖先前 systems-style 审查中把 Master 四个字段判为必需状态的结论。审查应先检查框架已有职责，不以旧测试证明多余状态合理。输入历史、资源所有权和真实异步释放阶段需按实际用途区分，不机械删除所有 bool。

## 2026-12-07：状态回调显式 bool 结果

rpg3x 本地 Core 的 ActionStateNormal（进入/退出）、ActionStateUpdate 改为 bool，PlayWorld 及 Home 的状态回调同步改为 bool，拒绝处理用 return false，正常完成用 return true。禁止添加 void 适配层丢弃结果。UpdateMachine 返回更新结果，PlayWorld.Update 同步返回 bool；状态变更通知 ActionStateChanged 仍是 void 通知，不是可拒绝的操作回调。

进入回调 false：移除未完成的新状态，不通知其已进入；PushState/SetState 返回 false。退出先移除状态再调用清理，退出 false 表示清理结果失败，不回滚已释放资源；PopState 返回结果。ClearOrBlockState 继续清理快照中其他状态并聚合结果，空栈清理成功；SetState 在清理失败时不进入新状态。Update false 仅报告本次未处理，不隐式退出、重试或添加防御状态。回调自身可能切换状态，必须保留其实际状态结果。

验收覆盖拒绝进入、更新结果、失败退出、重入切换、关闭中的回调及实际 Home 重进；证据 runs/20261207-state-bool。此修改仅作用 rpg3x 的 LocalPackages，不自动修改 development 或其他产品。
