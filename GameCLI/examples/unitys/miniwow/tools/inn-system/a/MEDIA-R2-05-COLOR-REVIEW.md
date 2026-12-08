# MEDIA-R2-05：原Image颜色遗漏，隔离五行增量

结论：Picture遗漏原imageColor是确定来源丢失，导致浅色价格文字落白底；采用原字段修复，不改文字为黑色掩盖问题。A已读R2独立报告、实际277原生截图及原包方法；只在workspace准备增量，没有写正式输入或调用Unity。M负责本轮统一集成/编译/正式page制作，R负责新候选复验。

## 具体证据与真实路径

R2报告`tools/inn-system/acceptance/MEDIA-05-PRICE-COLOR-R2.md`；原JSON `client/Library/GameCLI/InnSystem/final02/r2-price-color-source-review.json`，SHA `3b6598442dcca2c2a810a97fb24a31e4a01a33a31ef3ae2bde23c9abb742e7c3`。它保留final02实际n33 Image2651204404124637740和n30 Image3415593720407326049的m_Color=(1,1,1,1)。

原生截图根`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-142114-party-inn-final-independent-matrix-batch/17-ui/`：277-actual-inn-1920-full.png、303-actual-inn-2400-full.png、316-actual-inn-2400-safe.png，尺寸1080×1920/2400。A已直接读取277原图，证实白底价格几乎不可辨；三个原图和R2JSON的SHA见PICTURE-COLOR-AUDIT.json，不把聚合图代替原图。

实际`BuildRecipe`将Consumable.n30框与n33价格条交给本Inn作者的Picture；原source-ui n30=[167,143,97,255]，n33=[126,99,55,255]，对象alpha均1。原price文本=[255,245,228,255]，Caption已经正确使用，故缺的是底图Tint，不是业务价格或语言。

## 原字段、默认值与alpha所有权

原decoder `decode_ui.py`按GObject公共数据读独立alpha，再在kind0/block5颜色标志为真时读四字节imageColor；A重新对实际原包逐个读取了全部Picture调用所用子节点，与已审snapshot的alpha/imageColor完全相同。

原`GImage.Setup_BeforeAdd`先调用GObject公共setup，再按颜色标志把`ByteBuffer.ReadColor()`赋_content.color；ByteBuffer实际为r/g/b/a字节顺序。GImage→Image→NGraphics保存Tint；NGraphics默认Color.white，GObject默认alpha1。为核到实际渲染层，A只读下载公开FairyGUI固定commit798fc47e的NGraphics/Image/ByteBuffer/GImage到本workspace source-reader，provenance记录URL/SHA；GImage SHA与项目已保存参考完全相同。未调用原作线上服务。

原对象alpha与颜色alpha是分层因素：DisplayObject/NGraphics接收context.alpha×自身alpha，目标现BuildClip(kind4)已经沿CanvasGroup.m_Alpha动画。M据此选择最终**只补RGBA五行**，不把独立source.alpha永久乘进Image.color，避免与既有对象alpha动画形成重复所有权。本轮16实际实例的对象alpha全部1、RGBA alpha全部255；不会宣称已经接入或验证未使用的非1对象alpha组合。缺imageColor时按实际原默认white，非猜测/业务兜底。存在时逐字节Color32转Unity Color，包括原RGBA.a；不改任何父CanvasGroup或文字。

三个调用是GLoader/kind4（成品icon、原料icon、恢复n6），旧snapshot不解码其可选loader颜色，不能只因缺字段就猜白色。A按实际GLoader.Setup_BeforeAdd继续解析原block5，在showError/playing/frame后读颜色标志，三个全部false，因此本批采用white有实际原包依据。见LOADER-COLOR-READ.json。

## 全部影响面与最小差异

`workspace/media-r2-05/PICTURE-COLOR-AUDIT.json`枚举16个实际Picture实例（包括world四币循环和产品/材料共用调用的展开）：仅page成品n30/n33两实例由white变原棕色，其余14个原RGBA均white、对象alpha1；world七实例全部相同。Money/恢复的原CanvasGroup轨道继续使用原值。原页面另四个带imageColor的装饰子节点不经此helper，不在这次重建范围。

|实际节点|预期Unity Image RGBA|
|---|---|
|ProductTemplate/Select/n30|167/255，143/255，97/255，1|
|ProductTemplate/Select/n33|126/255，99/255，55/255，1|
|其他14个实际Picture实例|1，1，1，1（不变）|

最终增量文件`workspace/media-r2-05/color-increment.patch`仅五行，基于已审`hero-area-review/MiniwowInnSystemSetup.cs`，同目录完整作者是heroArea版本加这五行，SHA `87d75d76930abdece37239ec80b37b1e944492f376d8fe1a2ae8fcf1902900d1`。代码只读取source.imageColor、默认white、显式Color32及Image.color赋值，没有新增方法/框架、运行时状态、纹理或语言值。

`DERIVED-INPUTS.json`记录base作者、派生作者与increment SHA，并引用原heroArea/representative-consumer两份共10文本文件INPUTS的原哈希；它们全部保持未改。M应先合原10文件再应用此增量，或在同一作者上合并对应五行，不能用早期正式作者或旧workspace覆盖heroArea。最初六行草稿额外乘source.alpha已废止，废止SHA被记录，不能误合。

## 集成及R影响复验

只有UIInn的两个实际Image颜色需要正式page作者重制；world、UIBattleEntry、其他页面无颜色变化需求，不为本修复重建它们。继续原Sprite/GUID、几何、价格公式、任务/库存/付款/恢复，源码编译与page dry/apply由M集中执行。新原生检查应确认两Image真实m_Color等于原RGBA除255、原price文字/原Sprite及GUID保留、Console；R在1920/2400及代表安全区真实列表/详情复验可读性，复用未受影响的付款/库存/恢复证据，不把旧失败改写成通过。

Picture原XML summary/param/returns仍准确，新增局部值不改变返回语义，未增加void提前返回。最终动态与原生保存结果待新候选，不以A这份隔离草稿代签。
