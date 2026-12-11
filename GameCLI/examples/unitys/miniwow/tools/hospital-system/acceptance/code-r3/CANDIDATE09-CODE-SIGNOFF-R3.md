# candidate09 医院最终规范独立签署 R3

2026-12-09。**passed，限实际审阅的代码规范、职责、配置及迁移静态契约。** 本报告取代candidate07作为最新规范类别签字；不代R功能、R2原过程/UI动态、真实同实例适配/滚动、Inspector操作或用户原档恢复。R3没有参与实现，没有产品/Excel/资源写入，没有Unity/Play/存档操作。

## 完整候选、差异与当前检查

manifest `client/Library/GameCLI/HospitalSystem/candidate09/manifest.json` SHA256 `d7355a07b9f2b59d9dfcbb8354e0818e98364c4e61c66a44ab20af783b538d81`。独立逐6820个文件及6项绝对规范依赖核实际字节/哈希，差异0；`candidate09-manifest-check.json`。

独立比较manifest：07→09严格3路径——SystemSetup作者、UIHospitalPatient.cs、主UIHospital.prefab；08→09严格作者和Patient两路径。Entity/System、其他runtime/VM、Excel/配置/consumable-layout JSON、PNG/素材、cell/bubble/meta、Scene三反馈组、包和policy6均未变。6份C07实际before备份逐SHA相符，非主Prefab仍原字节；C08原生成功Prefab副本精确等于C09最终Prefab。`candidate09-delta-verification.json`。

额外独立当前Editor检查0error/1既有已接受WorldSetup制作用查询OX015；全项目code237、Hospital16、architecture288均passed/0error。规则oathx-code/13，policy SHA `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。预审作者及所有当前检查报告sourceSHA与实际源逐项相同，0 mismatch。原H-R3-01/H-R3-02/H-R2-12静态清理契约保持闭合；C08新增OX019/OX010格式错误在当前作者已闭合，规范类别无开放阻塞项。

## C08失败阶段与真实机制修正

初版作者7fbd的native dry把CommonText直接格式串当语言键，测量String.Format(null)失败，未写资产；源/JSON完整保留。修正fe799沿实际CommonText.Get的int.TryParse分支后原生成功，但R3检查发现121列及return前缺空行，C08已冻结为未接受/未Play规范失败阶段，未覆盖其manifest。

当前作者SHA `1036cd96231f09c40f55b27282f0439cc911a7759376bb67442d15be5b037867`。R3仅在内存撤销这两处空白，恢复SHA精确等于冻结C08的fe799；因此作者08→09是纯trivia，原生C08成功资产证据可按同一表达式/同一Prefab输入复用，没有重写或伪造旧源。失败阶段与最终通过没有混签。实际CommonText.Get、UGUI API及清理阅读详见 `CANDIDATE09-PRE-FREEZE-R3.md`。

## 必要作者/布局差异与职责

原Consumable n36箭头外延为(y179+height23)×1.5=303，超过原cell264；当前只由原数据扩大ProductsVisible可见区到303，头50+303使Products min/preferred353。既有原生min/preferred/flex机制和布局JSON不变，Room前景preference变为692.5926，由Room承担较矮视口收缩；不缩装饰、改卡图/字体或另造运行时尺寸分支。

原AddHero只两次均匀随机、朝向、按Y排序，原任务条没有可直接复制的避让算法。当前作者是明确的必要UGUI适配差异：GraphicBounds(true)涵盖inactive模板/任务状态，真实GetWorldCorners加本Graphic TransformVector展开Outline/Shadow，保Body实际0.6 scale及Progress/Countdown描边，患者随机带底从Task完整上界和Patient最低外延推导，保原X范围、原随机Y带高。

WaitingStatus原92高不能显示七条，且与左任务条重合。当前右侧原生纵向Clamped ScrollRect/Viewport RectMask、原Text作为content、Wrap/PreferredSize保留正式font25；Text不拦射线，透明拖动面只占Task右侧区域。沿目标Text.GetGenerationSettings/preferredHeight、LayoutUtility、CSF及ScrollRect现契约，没有新列表数据、展示轮询、时钟或清理系统。页面关闭沿已有Unref/销毁；ScrollRect.OnDisable注销布局/拖动，TextGenerator仅在Editor using释放；测量字符串只写报告，不写产品。

## 患者同实例响应尺寸窄修

已实际对照备份旧Bind及原UIConsumableShopView.AddHero。旧Bind按当时parent绝对宽高随机一次，缩小时旧高Y可超出新带。当前Patient SHA `11b0a211827ca5f4a1cc6eb1757b4e8444673bbe78acda19ec6374c7dd34435b`：仍两次均匀Random，只把点存同一归一化anchorMin/Max、anchoredPosition0；固定size/pivot保留，parent改变时同一实例自然跟随。

朝向按anchor.x>.5，与parent中点等价；同parent正高度下按anchor.y排序与实际Y单调等价。框架Add先parent后Ref，现列表刷新保留存活VM，所以不需resize再次Bind、随机重播、adapter或Update。LateUpdate/Unref/VM及业务Entity/System/经济/deadline均不变。此是静态调用/坐标契约，R仍须实际同cell2400→1920inset和回程验证，不把数学语义代实跑。

## 实际Prefab、Metadata和完整边界

真实C07 before SHA `4773a567f18e9adcf45c0c9b1ce13bca849bde1e39a75a0797592e0644305cba`；native成功after/当前C09 SHA `1be63c4e3eac8f359f23253fab56ecfcf92e13e0c1b6f595b9482dd73c60b608`，分别匹配冻结manifest。独立原生record审阅：7共用记录改变、48删除/57新增；完整diff在 `candidate09-prefab-scope.json`，并未简写为只改尺寸数字。

- 原Room GameObject/Mask等非Rect组件原字节相同，Room Rect除已声明前景子引用外相同；RoomSpine/Priest/CounterSpine及PageBase各自4记录精确相同。主GUID保留，cell/bubble/meta/PNG/素材不变。
- 31项主Metadata字段顺序/Sync类型保持，所有targets/components存在。Patients/TaskVisible指向原生前景；WaitingStatus新路径精确为`UIHospital/ConsumableSections/RoomSection/WaitingFeedback/Viewport/WaitingStatus`。唯一前景SafeArea目标仍为ConsumableSections，无重复子区映射。
- 实际ProductsVisible高303、Products LayoutElement min=pref353；Room min0/pref692.5926/flex.352。WaitingFeedback ScrollRect的content实际指WaitingStatus Rect5089546231599581333、viewport指8222187647050683845；horizontal0/vertical1/Clamped，CSF水平Unconstrained/垂直PreferredSize，正式font25/Wrap/文字raycast0。
- 已读native dry/write真实测量：Patient min[-115.2,-41.77499]/max[115.2,230.325]，Task max[500.925,125]，floor168.275；等待left502.425/width542.575/height92，正式字体25，七条preferredHeight203、最长单项width450。R3没有执行该原生测量。独立用此完整边界和原带高72/590复算1920上下96/64：Room485、随机带高59.18644；所有随机根端点的完整最低126.500006>Task顶125，最高457.786453<Room485。此为给定代表条件的静态极值，不冒称所有设备或实际绘制像素已测。

## 编译证据、复用与剩余签署边界

读取集成方candidate09-final-compile/console/assembly-coverage：编译完成、错误Console0，runtime288/editor126无源晚于程序集；R3没有发起Unity操作。当前完整200/1050源/导出、批准六档/0秒、Sprite/语言保留、本人钱包/健康/事务/迁移/自动/仲裁等依据未变manifest输入复用此前实际方法审阅；Python价格仍只预览，Native原表+Mathf原式是精确运行判据。

R/R2仍须同候选实际UI/原过程、选中箭头、合法Task条、七条滚动读完、患者随机极值及同实例尺寸往返、功能矩阵和本轮原档精确恢复。规范通过不替这些门禁签字。静态语法/符号检查的Unity程序集/反射/活动预处理分支限制，以及REVIEW-R3记录的方法阅读范围继续适用。
