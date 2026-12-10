# candidate07 最终代码规范独立签署 R3

2026-12-09。**passed，限实际已审代码规范、职责、配置及迁移静态契约。** 本报告是最新规范类别结论，不代功能/UI/动态适配、Inspector实际操作或用户存档恢复签字。R3未参与实现、未写产品/Excel/资源、未操作Unity/Play/存档。

## 完整候选与当前检查

manifest `client/Library/GameCLI/HospitalSystem/candidate07/manifest.json` SHA256 `84050d88e3a3852ec332ff77545a17197e851785661495d6a1535b05e8bf0042`。独立逐6820文件+6项规范依赖核实际字节/哈希，差异0；`candidate07-manifest-check.json`。

独立实算06/07双manifest，严格3项：SystemSetup作者、consumable-layout.json、UIHospital.prefab。所有运行时C#/VM、Excel/配置、PNG/原素材、Scene/三反馈组、泡/三个cell/页面meta、框架包及6policy依赖不变。另核6份真实before副本SHA均与C06manifest一致，页面meta/泡/cell当前仍完全相同；原生BindOnly报告保原主prefab GUID `80bd7395187bb844eb03bfee7e8effc3`。`candidate07-delta-verification.json`。

独立重跑正式code全项目237源、Hospital16源、architecture288源均passed/0error；额外两Editor作者0error/1既有OX015制作用查询review，人工接受同此前。规则oathx-code/13及policy SHA不变。预审作者SHA和本次所有检查报告sourceSHA全部与最终源匹配，0 mismatch。原规范缺陷H-R3-01/H-R3-02及H-R2-12静态清理契约在未变相关源继续闭合；规范类别无开放阻塞。

## 实际原生布局机制与必要性

继承 `CANDIDATE07-PRE-FREEZE-R3.md` 的实际UGUI源码审阅：VerticalLayoutGroup→HorizontalOrVerticalLayoutGroup的min/preferred插值与正surplus按flex分配，LayoutUtility有效组件/priority规则、既有ApplySections及SafeAreaLayout.Region.Apply。没有添加runtime尺寸分支、第二布局更新器、CSF或公共适配修改。

H-R2-14触发是1920实际inset下原ProductPanel剩218.48，无法容纳原50头区+264药品行。当前作者把原固定/弹性段置于同一个SafeArea父区，用显式LayoutElement保证Products min/preferred314；Room前景min0/preferred671.4074/flex.352，Products flex.648，固定最小链976。目标UGUI公式的四组静态计算在预审记录，冻结后的Inspector序列化LayoutElement值与之匹配。不会靠LowerLeft负surplus向上溢出或缩整页来维持画面。

SafeArea仅注册ConsumableSections前景owner，其后代不再重复单独映射；材料/详情固定段保留。患者/等待前景迁RoomSection，沿原heroArea比例；TaskVisible迁HeaderSection保原125相对偏移。该分离对应实际价格裁切与患者/任务避让，保留原装饰Room/牧师/背景位置，不修改业务/VM来掩盖布局。

## 真Prefab字节、装饰及Metadata检查

真实before SHA `dfb09b56f92d6f7a5e5bc3d52e9508f82eb6c3f45d1ac7fe266e3eab87b50155`，after SHA `4773a567f18e9adcf45c0c9b1ce13bca849bde1e39a75a0797592e0644305cba`，分别匹配C06/C07manifest；after副本与当前资源字节相同。独立解析前后原生记录：12个共用record变化、48删除/79新增（正式作者重建列表/等待文本/开关小件及新增布局段）；完整共用record diff保存在 `candidate07-prefab-scope.json`，不把原生制作简写成只改三个数字。

- 原Room GameObject及其所有非Rect组件（含原Mask）记录精确不变；Room Rect除移走旧Patients/WaitingStatus子引用外精确不变。RoomSpine/Priest/CounterSpine各自GameObject、Rect及组件记录全部精确相同；PageBase整组记录相同。未改原素材、Spine序列化输入或比例。公共cell/bubble及其meta仍为C06原字节。
- 原生31项主VM Metadata字段顺序和Sync类型完全相同，全部targets/components均实际存在，无0或悬空引用。Patients和WaitingStatus明确指向`UIHospital/ConsumableSections/RoomSection/...`，TaskVisible指向`.../HeaderSection/TaskVisible`，商品/材料/详情映射跟随新真实父链；31项解析路径完整保留于报告。VM源与生成契约未变，Metadata沿正式GenerateAt制作。
- 新前景SafeArea目标精确只有`UIHospital/ConsumableSections`，子区无重复映射；不把原Room纳入此映射。RoomSection的实际值min0/preferred671.4074/flex.352，ProductsSection实际min=pref314/flex.648，与已审源码/JSON一致。

这些是实际序列化数据、GUID/源字节和绑定路径复核，不宣称R3操作Inspector或完成真实布局测量。上下96/64代表安全区的患者Body/倒计时、TaskVisible合法可见状态、六档滚动首尾价格、返回/顶层raycast及尺寸往返仍由R/R2独立运行和审片。

## 证据复用与边界

完整200/1050源/导出、批准六档/0秒、Sprite导入范围/PNG/GUID、旧语言1736行、健康/本人钱包/同事务/迁移/自动与动作仲裁等，依对应未变manifest输入复用此前R3方法审阅。价格Python仅预览，Native原表+Mathf原式是精确运行判据；不改产品迎合预览。原方法阅读边界、工具限制、历史失败/撤回与报告纠正仍见REVIEW-R3及C02/04/05/06报告。

读取集成方candidate07-post-native-compile/console/assembly-coverage：编译完成、错误Console0、runtime288/editor126无源晚于程序集；这些不是R3发起的Unity操作。规范静态通过不能关闭H-R2-14的实际画面门禁，也不代R功能矩阵、R2 UI/原过程或本轮用户原档精确恢复。
