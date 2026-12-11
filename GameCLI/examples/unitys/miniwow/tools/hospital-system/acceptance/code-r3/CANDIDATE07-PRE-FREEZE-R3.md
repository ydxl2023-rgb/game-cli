# candidate07 冻结前医院布局独立预审 R3

2026-12-09。**当前静态预检查passed，不签未冻结候选。** R3只读作者/JSON/README、真实C06 prefab副本及目标UGUI源码，未操作Unity/产品。额外现有CSharp检查器核SystemSetup：0error/0review，原件 `candidate07-pre-freeze-style.json`（含源SHA）。

## 实际框架与尺寸机制

已实际读安装目标 `com.unity.ugui@1.0.0` 的VerticalLayoutGroup四个Calculate/Set方法、HorizontalOrVerticalLayoutGroup.CalcAlongAxis/SetChildrenAlongAxis/GetChildSizes、LayoutUtility.GetLayoutProperty；对照现有MiniwowUiAdaptationSetup.ApplySections、产品SafeAreaLayout.Region.Apply。沿现成原生组/元素，不新写布局更新器、不增加CSF或公共适配补丁。

同纵轴UGUI先按min/preferred插值，只有正surplus且存在flexible才按权重分配；负surplus不会通过LowerLeft/GetStartOffset变成向上溢出。当前UpperLeft、ControlHeight=true、ForceExpandHeight=false与显式LayoutElement的min/preferred/flexible匹配机制。LayoutUtility按有效组件priority取非负值，section自身LayoutElement提供其固定或弹性指标，业务子页显隐不取消其父section段位。

## 当前作者与配置人工审阅

从C06真实prefab副本核SHA `dfb09b56f92d6f7a5e5bc3d52e9508f82eb6c3f45d1ac7fe266e3eab87b50155` 与source-copies记录一致；实际Header80、MaterialPanel底260/高170、ProductsVisible y=-50/高264、Details y=-15/高175、TaskVisible偏移125。JSON保原bonus190、gap7等，只增加原几何参考1920、HeaderGap25、商品弹性比.648，不是运行时对各分辨率特判。

固定最小链实际计算为80+25+190+7+314+15+175+170=976；商品min/preferred314正好保50头区+264原行；Room min0/preferred671.407407、flex.352；Products flex.648。独立按目标UGUI公式复算：1920full可用1660→Room675.84/Products322.16；1920上下96/64后可用1500→Room524/Products314；2400full可用2140→844.8/633.2；2400同inset可用1980→788.48/529.52。这是静态分配计算，不是实际测量或点击通过。

BindConsumableSections建立唯一ConsumableSections前景父区并按原顺序复用/创建section；Header/Bonus/Product/Details/Material迁入，设显式局部锚和原生最小尺寸。TaskVisible迁HeaderSection、保125相对偏移。页面每次BindOnly先复位MaterialPanel底260和Details原偏移，避免复跑把上次新父下局部0当成原锚输入。section按顺序SetAsLastSibling，不另建每屏模板。

SafeArea注册先删除这个新父及其后代的旧独立映射，再仅注册新父；产品Region.Apply仍保已写offset，子段继承同一安全区。读取C06旧regions确认原装饰Room不是该映射目标；作者没有移动或修改Room的固定锚、Mask、三层Spine及PageBase。相关原native记录仍须冻结后逐项实际比对。

患者/WaitingStatus迁新的透明RoomSection前景，沿原heroArea归一比，新的RoomSection RectMask2D统一控制前景边界，Patients旧内层mask移除；原装饰Room继续原等比位置。该分离对应真实inset商品价裁切及患者区不能被抬Header遮住的问题，不用缩整页/移动装饰牧师解决；没有改业务、VM、计时、物品图/文字/商品卡模板。

## 需冻结/实际验收补证

本次只确认源码、原生布局机制和输入计算没有新规范/职责阻塞。尚未冻结，不把作者存在当prefab已保存、Inspector组/引用有效或实际几何正确。等待正式manifest：额外作者/JSON输入SHA匹配、原生Prefab精确差分/GUID和VM Metadata覆盖核验；验证原Room/Mask/三Spine/PageBase及非本次cell/场景/经济源不变。

R/R2须在真实1920/2400 full/inset往返检查非空六档药品首尾/价、患者Body和倒计时、合法可见TaskVisible、前景Mask、返回和最上层raycast；2160/2340做约定几何核查。静态“最低倒计时底比Header顶高约30.5”等数值不能代替随机患者实际画面或交互。现报告无最终UI/功能签字。
