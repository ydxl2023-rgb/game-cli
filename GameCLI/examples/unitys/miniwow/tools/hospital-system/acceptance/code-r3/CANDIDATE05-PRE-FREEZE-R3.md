# candidate05 冻结前独立预检查 R3

2026-12-09。**预检查passed；不是候选签字**。尚无冻结manifest，本结论只覆盖 `candidate05-pre-freeze-style.json` 保存哈希的6份当前C#。R3未操作Unity或产品。

## 当前风格检查

以现有同一CSharp检查器独立检查两份Editor作者及受影响的HomeSystem/HomeRuntime/HomeScene/HomeHospitalWorldView：6 sources、0 error、2 review。`MiniwowHospitalSystemSetup`新增图标导入方法的OX018已补空行；当前源码已满足H-R3-02修正，但须待冻结后哈希确认再正式闭合。

既有WorldSetup OX015是停止Editor原生制作范围查询，沿candidate02/04人工接受；HomeScene OX020是Initialize实际依赖/场景绑定缺失拒绝，不是新增可见性检查。未为通过工具降规则或修改检查器。

## P05纯显示调用路径与必要性

实际读 `HomeSystem.OnFacilityPresentationChanged/RefreshWorldMarkerCover`：继续用现有facilityPages集合表达设施页替换Main，RefreshWorldMarkerCover新增一次 `GetRuntime().SetHospitalPresentationVisible(facilityPages.Count == 0)`。没有新增事件、可见状态镜像或跨具体业务System引用。

HomeRuntime方法在实际IsReady下交给当前Scene；HomeScene转交序列化hospitalView；WorldView的私有[SerializeField] CanvasGroup visibility仅赋alpha为1/0。不会SetActive(false)、Disable组件、调用Clear、移除visit或float、改健康/钱包/库存/自动工作/任务/deadline。原HomeVillageRuntime.Tick→医院Tick及WorldView.Tick仍推进真实路线和独立浮字时间；显示被遮盖时不暂停或重播业务。

WorldSetup仅在医院专属HospitalWorldPresentation根原生Get/Add CanvasGroup，默认alpha1、interactable=false、blocksRaycasts=false，SerializedObject绑定新私有visibility。原生Add/引用保存沿已有制作机制，不运行时搜索、不手改YAML。医院反馈本来是非交互显示，这个窄字段/方法是遮盖此层的实际需要，不另加展示调度框架。

Alpha隐藏不会触发WorldView.OnDisable/Clear，所以既有独立浮字可以在设施页后按原时间结束，回Main后不会补播被遮盖期间的全部动画。具体是否透出/误挡、设施之间切换/返回时恢复，以及真实序列化引用非空须由原生绑定证据和R/R2实测；纯源码预检查不代签这些行为。

## 后续门禁

冻结后需核完整manifest、实际delta和6policy依赖，并核本报告6源SHA是否同最终输入；若原生制作带来Scene差异，需核场景仅为医院CanvasGroup/visibility引用等实际必要变化。编译、Console、实际资源/运行证据仍由集成和独立R提供。当前没有确认的新规范/职责阻塞项；不在未冻结时签candidate05最终规范。
