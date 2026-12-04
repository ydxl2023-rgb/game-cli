# Fight / Home 原作风格审阅

范围：29个手写C#文件。按当前工作树继续修改，未重置已有改动；不修改Core、GamePlugin、Config、场景或资源。

依据：`skills/oathx/references/development/AUTHOR-STYLE.md` 的 LoginSystem.Active/ReqLogin（直接顺序编排和就近结果处理）、LogicSystem.LoadSystem/UnloadSystem（复用调度）、GamePlugin.Load/Unload（持有者成对生命周期）的已核对映射；另读 development-rules、rpg3x/AGENTS.md 和 battle-render.md 最新覆盖条款。这里不是将旧登录流程原封套用在战斗状态机；旧玩法六状态和异步卸载是明确产品要求。

全范围统一英文多行summary；按职责补充控制分支后空行，不改变表达式语义。纯注释格式调整不宣称删除防御编程。实质精简集中HomeWorld的重复错误处理、透传方法及无跨调用用途字段。

## 逐文件核对

|文件（相对Systems）|审阅及结果|
|---|---|
|Fight/Battle/ActorExpressionBinding.cs|保留显式方法注册及验证绑定，验证时拒绝执行是编辑器边界要求；只调整注释/分组。|
|Fight/Battle/ActorUtility.cs|原有 Try + bool、就近返回已符合原作；保留技能等级和BUFF所有权语义，只调整注释。|
|Fight/Battle/BehaviorAIAgent.cs|保留 Stop/Reset 与运行状态判断，它们控制真实行为树生命周期；注释/分组。|
|Fight/Battle/FightFrame.cs|不可变帧及数组复制属于已确认帧协议，不换为可写DTO；注释。|
|Fight/Battle/IActor.cs|保留集中数据接口及单一Input契约，不拆Set；注释。|
|Fight/Battle/IActorFactory.cs|保留创建/自定义释放边界，世界独占Input释放；注释。|
|Fight/Battle/IAIAgent.cs|已有最小AI契约，不删方法；注释。|
|Fight/Battle/IBuff.cs|已有BUFF实例数据契约，不改变效果归属；注释。|
|Fight/Battle/IInput.cs|保留手动意图与AI适配及Dispose所有权，避免旧输入继续移动；注释/分组。|
|Fight/Battle/ILogicWorld.cs|保留Startup/Update/Shutdown及工厂角色接口，不恢复Runtime；注释。|
|Fight/Battle/IPropertyModifier.cs|本轮仅格式审阅，不新增属性操作或改变公式；注释。|
|Fight/Battle/ISkill.cs|保留数据接口，技能操作仍在ActorUtility；注释。|
|Fight/Battle/LogicWorld.cs|保留输入排序/待帧、不可重入、集合修改边界、对称友敌及清理错误汇总；这些是确定性和释放契约，不以少代码为由移除。注释/分组。|
|Fight/Battle/MasterActor.cs|保留最小角色类型和继承关系；注释。|
|Fight/Battle/Property.cs|保留修饰器快照和源撤销、稳定排序，未改变属性公式；注释/分组。|
|Fight/Battle/XActor.cs|保留Input移交、快照、全量验证后提交属性和Buff到期逻辑；注释/分组。|
|Fight/Render/ActorShape.cs|保留采样插值/RotateTowards/持续动画参数，避免回退手动转向及行走流畅度；注释/分组。|
|Fight/Render/IRenderWorld.cs|保留资源生命周期与帧消费接口；注释。|
|Fight/Render/XFightRenderer.cs|保留fightId/连续tick和Dispose检查，不能容忍乱序帧；注释/分组。|
|Fight/World/PlayWorld.cs|保留旧六状态、取消重入和finally释放；Update是统一同步推进错误边界，供HomeWorld复用。注释/分组。|
|Home/HomeCamera.cs|Awake/OnDisable/Update/LateUpdate归入public方法后的private组，序列化标记分行，注释/分组；不改手势/相机行为。|
|Home/HomeEntity.cs|Restore失败候选释放与Destroy finally是Entity资源边界；保持revision判断和已有hero身份，只调整注释。|
|Home/HomeJoystick.cs|OnDisable/OnApplicationFocus归入public方法后的private组，序列化标记和自动属性分行，注释/分组；不改触控所有权。|
|Home/HomeLogicWorld.cs|保留方向直移与点击寻路分流、局部避让/动画宽限及初始帧，不改算法；注释/分组。|
|Home/HomeRenderWorld.cs|保留加载完成/卸载等待以及回调后取消检查，避免晚到资源复活和相机未恢复；注释/分组。|
|Home/HomeSceneBindings.cs|保持纯序列化绑定，不接管更新；注释。|
|Home/HomeSystem.cs|保留私有InstallHome/UninstallHome成对方法（development-rules明确要求），异步closed前保留句柄；注释。|
|Home/HomeWorld.cs|删除Step和OnRenderFailed透传私有方法，直接logic.Update与事件绑定Fail；steeringDirection改局部，去掉home赋值别名；移除Advance重复catch，复用PlayWorld.Update已有同一Fail边界。保留空logic判断、请求关联、关闭卸载和输入替换状态；注释/分组。|
|Home/MasterActorFactory.cs|保留创建角色并安装Input的具体工厂职责；空Destroy是契约实现，本工厂没有额外资源，不伪造清理。注释。|

## 验证

- `dotnet run --project runs/20261204-logic-world-merge/Tests/Tests.csproj`：退出码0，CORE 27项及Home逻辑42项通过（包含确定性帧、直移不寻路、暂停/关闭、Input更换、异常清理）。
- `dotnet run --project runs/20261204-world-lifecycles/PlayTests/LifecycleTests.csproj`：退出码0，28项通过（旧状态、晚到取消、加载/推进错误、重入关闭与部分启动失败）。
- 上述是既有测试，没有新增镜像实现的测试。完整CodeVerify、架构检查及真实Unity运行由主Agent统一执行；本审阅不声称那些已通过。
- 未修改手动移动、寻路参数、属性公式、渲染采样、协议及帧序号业务行为。HomeWorld.Advance只由PlayWorld.OnFightUpdate进入，外层PlayWorld.Update已负责Fail/Close，因此删除内部相同catch并未丢失错误边界。

本范围CodeVerify最终复验：29文件，issues为空；修复方法重排期间HomeJoystick类括号错误后，HomeCamera一并通过语法检查。
