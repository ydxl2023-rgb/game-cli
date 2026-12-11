# Candidate14 独立规范、原作与职责增量审阅

结论：candidate14 在本报告与保留的08/09/10/11/13报告合并覆盖的C01、C03、C04、C05静态范围通过。本次提示泡边界适配及后续方法顺序修复未留确定规范或职责缺陷。真实功能、字形与原过程UI、运行生命周期、C02程序集身份及最终档恢复不由本报告签署；C13-V01视觉失败及首轮规则失败原件保留。

审阅者`code_review`，2026-12-10，独立于实现者与Unity操作者。本人未操作Unity、未改产品/Excel/用户档/数据库/公共执行源；只保存审阅报告及Library证据。原C13正式签字、C12失败草案、C14首稿和纠正记录均不删除或改写为通过。

## 候选身份与精确复用

- `client/Library/GameCLI/ExploreSystem/candidate14/manifest.json`：8096项，SHA256 `ade623e8da11cb2ea7668a0c89889398341329a5273ad2f3f4711e3484e601a5`。本人独立逐文件核hash零漂移，34条政策快照与原源liveSHA也零差。
- 相对13恰8项：ExploreBigMapAreaView.cs、ExploreBigMapView.cs；新显式纳入冻结的原UIExploreBigMapAreaCom.cs、UIArrowsBubble.cs、tbadventureyield.json；MECHANISMS、world-ui/MECHANISMS及freeze_candidate.py。没有正式Excel/导出、Native/prefab、材质/共享shader、VM绑定或业务参数变化。
- 与M204506 early逻辑输入只差AreaView：两个private方法位置和LF→CRLF。本人逆移动Awake/Update并规范化LF后，SHA精确匹配early的`b500ecf102538989eb2bc0e66ec06410e36ea41d142f88ae12d11c97ce72f73f`，不能称raw bytes相同。其余输入逐项相同。
- 合并实际手写范围仍93源/15个Editor，详见`scope-candidate14.json`。此次只新增两运行时源的精确增量审阅；旧文件按受影响方法与实际调用方阅读，新字段/方法完整读，不称本轮把93源全文重读。原总基准与六项初始dirty规划边界沿13及08保留，不用后来HEAD缩减已审范围。
- C13的HP/旧单位、Freeze/单次Commit、医院/Inn/Graveyard、D14旧报告防重、云材质/时钟、普通根/Backdrop、区域与seed等未影响静态结论按SHA复用。原193等级/20区域/223事件等CFG子证只能依原件精确重绑，不称本轮重跑全配置。此次新冻结的yield原表实际21条、ID0..20，SHA `1b02381e5860943ba703daf7fcf26070677aef51159ae41ea1676c037c146a0b`；无新运行时消费者或奖励，原111/166/218不被新解释为单次掉落，批准各1规则不变。

## C01：当前通过报告与失败边界

|原件|独立核对|
|---|---|
|code-after-method-order.json|passed，273 sources/44744行/5292成员文档化，逐sourceSHA零差。10条reviewRequired及其源码与13完全相同，沿08逐项人工判断；不称零提示。|
|architecture-after-method-order.json|passed，327 sources、13系统，逐sourceSHA零差。不能覆盖任意反射/动态运行。|
|compile-method-order.json|completed、waited=true、isCompiling=false，UTC12:48:28.3871861。原CLI没有sourceSHA，不据此冒签C02或实际DLL已装载。|
|console-after-method-order.json|原件error0，UTC12:49:10.3743556，仅该时刻原记录，不表示本人运行过产品。|

不能引用首轮`code.json`作为passed：它有三条OX007，SHA `b01b8b5ce7278c07154e3cfa570450ddea6e4fc721eee4aaeef6ae3db85a0609`。此前我的首稿把私有Awake/Update当作可前置生命周期，这一规范判断错误，现明确撤回。development-rules第160/161行仅生命周期override前置，普通public必须先于private；当前两个私有Unity消息已整体移至public FitHint之后、private Countdown之前，body不改，当前通过报告与人工顺序核验一致。失败原件、首稿原字节及纠正草案均保留，不能把它们静默替换为新报告。

此次两源新增代码全部≤120列，字段仍在全部方法之前、缓存追加于旧字段末尾，XML与返回/参数职责正确。没有Editor增量；旧15个Editor只按其已审依赖复用，不能把273 runtime扫描称为全Editor自动规则覆盖。

## C03/C04：纯显示缓存与坐标契约

实读AreaView当前完整源、MapView.UpdateMounts与相关投影调用。新Vector2 unviewedPosition只在Awake读取已有serialized unviewed对应RectTransform的原anchoredPosition，是页面实例显示缓存；不读写选区、解锁、任务counter、规则或存档，不把UI缓存变成平行业务真值。

每轮UpdateMounts先照原机制把实际world mount投影到overlay，再调用FitHint。FitHint仅处理activeInHierarchy的原泡，先恢复原AP，再通过`CalculateRelativeRectTransformBounds(viewport, rectangle)`测整个子Rect包围框，Clamp零偏移到合法水平区间，并用viewport.TransformVector转换世界位移。因每轮都从原AP开始，不累加前次偏移；当空间足够时offset=0，恢复原位。没有y clamp、缩字、换图、改原箭头资源或业务按钮挂点。

独立解析正式Native：20组件均绑定20个独立原Unviewed GameObject及Rect，各含root/翻转Backing/Caption共3个Rect；root403.5×76.5，Caption303×48、字体33、9字原文。包括负scale Backing在内的完整子Rect纳入实际SDK测量，未只测名义背景。Native与13完整SHA相同，未因此次源码适配重建对象或Metadata。

Clamp合法区间依赖泡宽不超过实际viewport宽，当前403.5低于批准1080逻辑宽；不扩大声称任意极窄或零尺寸父也能支持。该修复沿现有布局和序列化契约处理明确截字缺口，无通用layout框架或新状态层。

最终两源SHA：AreaView `a6e2a67ff7ff06936945048a7dd8926d71702b28dbe26ab536c021fb56c6a600`；MapView `0b54e358ca9572537d8a29b70628d28ddf09e80ccbea3cbd91d0fc504a4c9214`。逆差分重构及规范化证据保存在Library，不只依赖实现者描述。

## C05静态：原方法与必要产品差异

实际读原UIExploreBigMapAreaCom.SetData/ShowTipsBubble完整源：原泡只切ShowTips controller，没有自己的Fit。实际读原UIArrowsBubble.RefreshPosition完整方法，其已有视口Clamp及单独箭头定位；目标UIExploreRewardPreview.ShowItem也使用现有viewport投影与水平Clamp。因此此处明确是本产品响应C13-V01的边界适配，不假称原TipsBubble本身已有同一方法，也不声称复制了完整ArrowsBubble机制。

实际读本机Unity2022.3.61f1 UIModule.xml第473项双Transform重载：包围child找到的全部子Rect，并转换到root局部空间；CoreModule.xml第52860项TransformVector(Vector3)把局部vector转世界。新增消耗的原方法、本机重载及21条yield源SHA均入实际读取索引。只读源码漂移检查仍stale/559项/196变化，未刷新baseline，不能用索引代替具体方法阅读。

MECHANISMS及world-ui最终段已实际读，与上述适配/非原有Fit/不改业务/动态待验边界一致。yield只是把既有外部只读来源显式冻结，不新增消费者。

## 不签的动态范围与证据索引

SDK测的是Rect，不直接测TextGenerator字形；Caption使用HorizontalOverflow=1。仅Rect在屏内不能自动签所有字形完整，须R以实际preferredWidth、生成字符/行数、viewport和原生窗口录像互证。四大陆、双向边界、尺寸/safe往返、恢复原位及开关页仍由R对最终版本判断。M204506只标准纵屏、运行early源；它的source零差/正常finally/exact/Stopped原记录属于开发证据，不提升为本人或R的视觉、额外尺寸或最终源码运行通过。

原证据目录：`client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`，本次`audit-candidate14.json`、`scope-candidate14.json`、`actual-reference-reads-candidate14-addendum.json`与复制的current code/architecture/compile/console及首轮failed code。20个原泡绑定/Rect、旧原方法与SDK SHA见`acceptance/preparation/candidate14-hint-fit-static-before-freeze-r01.json`。首稿错误判断原字节保存在`candidate14-hint-fit-static-before-method-order-correction-r01.*`，当前纠正稿保留错误经过及准确源差分。

最终三签中，本报告仅提供上述精确版本的规范、原作与职责静态签字，不提前宣布MW066/MW041整体完成，不替独立功能/UI/程序集或完整档恢复结论。
