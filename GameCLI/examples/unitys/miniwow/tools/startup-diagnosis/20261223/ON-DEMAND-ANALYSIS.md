# 大厅按需加载分析

2026-12-23，用户要求优先分析大厅依赖与按需加载。仅静态审查及场景 YAML 只读提取；未写 Unity 代码或场景。已撤回的配置并发优化保持撤回。

## 确认的提前加载与初始化

Home.unity 包含 56 个 TownRuntime/RecruitHero*，其 Visual、父对象及所有祖先均在序列化场景中激活。
场景共有 66 个 Spine 组件，引用 66 个不同 SkeletonDataAsset；56 个在上述招募英雄之下。
HomeScene 的 actors 序列化数组有 62 个绑定。
可复查原始结构提取 home-actor-eager-refs.json；这是场景源文件事实，不代表某个当前存档实际需要展示 56 个英雄。

调用链：

1. HomeRuntime.Reconcile 加法加载 Home.unity。
2. HomeScene.CreateActorDefinitions 按整个 actors 数组创建定义，HomeEntity.InitializeActors 为每个定义创建逻辑 ActorEntity。
3. HomeScene.Initialize 遍历全部绑定，HomeActorBinding.Bind 调用 ActorShape.Bind。
4. ActorShape.Bind 显式调用 animationView.Initialize(false)。Spine SkeletonRenderer.Awake 本身也调用 Initialize(false)，SkeletonRenderer.Initialize 调用 skeletonDataAsset.GetSkeletonData。
5. Initialize(false) 会跳过已有效的实例，因此不将 Awake 与 Bind 误算成重复全量解析，但每个预置激活实例仍需完成初次初始化。
6. ActorShape.SetPresentationVisible 只改变 MeshRenderer.enabled，没有释放模型引用或骨骼；单纯隐藏并不能实现按需加载。

这里存在确定的提前装载与初始化边界。仍未测得其占原 5.24 秒反序列化的具体比例，不声称这解释旧会话全部异常。

## 建筑与效果

HomeOpeningScene 序列化持有酒店/医院多个阶段、铁匠初始/一阶/二阶、饰品店初始/建成、护甲店初始/建成等场景对象。
RefreshBuildingModels 根据建筑等级与开场状态逐个 SetActive，场景仍保留所有版本及依赖。
HomeBuildingWorldView 直接持有 constructionSmoke、upgradeGlow 和 upgradeAudio；HomeOpeningScene 也直接持有火焰、清理烟雾、水效果等阶段性资源。
这些是后续按需拆分候选，不能删除尚未触发但原业务仍需使用的演出。

## 建议的改造顺序

1. 先拆英雄表现。场景只保留挂点、导航和稳定 ID；角色逻辑继续由 HomeEntity 与存档维护。根据当前实际大厅展示需求加载对应角色 prefab，未出现的招募英雄不提前实例化与初始化。
2. 调整 HomeActorBinding 的职责：逻辑出生定义不再要求已存在的 ActorShape，表现就绪后独立绑定已有实体；卸载表现不重置实体位置、路线、治疗、探索或消费状态。
3. 再拆建筑阶段与一次性特效。首屏只加载当前存档所需版本；在业务切换的前置阶段预加载下一版本与演出资源，保持原有到达、等待、成交、切换与特效时序。
4. 复用 XRes.LoadAsync 的既有入口与资源索引，不新建资源/缓存框架。按已读取 Bundle Skill 与项目资源所有权规则核对实际持有、失败、关闭与迟到回调。现有 XBundleManager 加载期间的 IncRef/DecRef 不是可直接假定的业务长期持有接口，实施时还须明确 prefab 实例的完整所有权。
5. 同步修改正式原生资产制作脚本与场景引用，通过 AssetDatabase/UnityCLI 保留 GUID；只把对象 SetActive(false)、把资源分包却继续在 Home 中直接引用、或换一个同样装载全部英雄的资源目录，都不能达到目标。

## 必须测量的完成条件

同一存档、同一 Editor 状态与焦点条件，分别记录进入 Play、配置就绪、点击进入、Home 场景完成和大厅可操作的时刻。
对照整段等待、实际加载 SkeletonDataAsset 数、实例数与内存，不用单项配置解析或预热后的同步 OpenScene 代替。
验证首屏无缺人/闪人，招募首次出现、治疗与探索回城、建筑切换、加载中返回登录和重进不丢状态、不创建迟到对象、不泄漏资源持有。
当前结论为按需改造的具体依据与范围，尚未实施或承诺提速秒数。

本次未创建临时工程、构建或运行工具；现有诊断证据仍在 48 小时内并用于待复查问题，保留。D 盘结束剩余 119.18 GiB，本次回收 0 GiB；其他 native23 输出未操作。
