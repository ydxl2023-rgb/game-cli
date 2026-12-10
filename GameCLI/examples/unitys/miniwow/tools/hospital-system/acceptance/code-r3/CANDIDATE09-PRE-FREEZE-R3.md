# C08修复阶段与candidate09冻结前预审 R3

2026-12-09。尚未最终签署。R3仅只读产品/目标包/原反编译，写本目录；没有Unity、产品或存档操作。

## 失败输入与格式修正

最初作者7fbd的额外Editor检查0error仅证明当时源码语法规范；实际native dry随后发现测量用CommonText lookup把直接`{0}：{1}`当语言键，String.Format(null)失败，未写资产。失败源/JSON由集成保留在candidate08-native-dry-failure01。

修正fe799沿实际CommonText.Get的int.TryParse分支后，R3额外检查发现881行OX019/121列及OX010赋值后return缺空行；原件candidate08-pre-freeze-style-final.json保留，已退开发。根仅改格式为当前1036cd96231f09c40f55b27282f0439cc911a7759376bb67442d15be5b037867；candidate09-pre-freeze-style.json两Editor0error，1既有人工接受World作者OX015。C08保留未接受/未Play规范失败阶段，不覆盖manifest或冒称通过。

## 作者/API/职责审阅

实际读取当前GraphicBounds、DescribePatientFloor、原生列表/患者/等待创建与清理以及目标UGUI Text.GetGenerationSettings/preferredHeight、ContentSizeFitter.HandleSelfFittingAlongAxis、ScrollRect.content/viewport/OnDisable。Native TextGenerator沿正式字体与宽度设置测量，using释放；候选串只用于证据，不写入产品。CommonText测量lambda与现Get语义一致，固定格式和语言键分开正确。

GraphicBounds显式GetComponentsInChildren<Graphic>(true)包括inactive模板和任务状态，逐Graphic.GetWorldCorners→owner.InverseTransformPoint，再以真实Shadow/Outline effectDistance经该Graphic.TransformVector展开，不把Body0.6缩放当1、不忽略Progress/Countdown描边。患者带底=Task完整上界−患者最低外延+1原像素；保原X范围与原随机带高度。原Consumable n36箭头y179+高23×1.5=303，商品头50+303→min353；布局JSON不改，沿同原生固定/弹性机制。

WaitingFeedback是右侧独立纵向Clamped ScrollRect/RectMask，复用原WaitingStatus Text/正式字体25、Wrap、CSF.PreferredSize，Text成为content，原占位Content删除。CSF按实际Text.preferredHeight驱动高度，ScrollRect管理拖动/边界/OnDisable注销；Text不拦射线，透明拖动surface只占右侧92高，不占Task横向区域。关闭仍走已有主Widget解绑/销毁，未增加运行时资源库、计时或清理系统。native-write实际报告patient min[-115.2,-41.77499]/max[115.2,230.325]、Task max[500.925,125]、floor168.275、Waiting left502.425/width542.575/height92/font25、七行PreferredHeight203/最长单项width450；R3只读原件，不代实测。

## 同患者实例尺寸往返窄修

已独立读原UIConsumableShopView.AddHero：两次均匀Random、按X选朝向、按Y排序；原参考不含本产品Task避让/响应式同cell尺寸恢复，不能伪称照抄原有算法。

实际对照备份旧UIHospitalPatient.Bind及当前源：旧在Bind仅一次取绝对room.width/height，随后resize不重绑，曾在大屏取得的高Y会超出缩短随机带。当前仍只在Bind随机两次，把归一化随机点存RectTransform.anchorMin/anchorMax同点、anchoredPosition=0。固定sizeDelta/pivot保持；parent宽高改变时锚点自然跟随，分布与同parent内uniform位置等价，无新adapter/Update/代次或随机重播。朝向用anchor.x>.5，与原parent横向中点等价；同parent Y排序改anchor.y，正高度下与实际Y保持单调，原前后遮挡次序保持。

Bind前框架SyncScrollRect.Add先设置parent/transform再Ref，所以该点由本次实际父区持有；RefreshPatients保留存活VM，resize无需二次Bind。LateUpdate、Unref、VM、业务Entity/System、钱包/库存/治疗clock均未改。

当前只有源码静态结论；最终需新manifest、作者/患者SHA、真实Prefab字节/Metadata/ScrollRect和范围复验。R仍须真实同cell2400→1920inset及返回、任意随机极值/Task条、七条滚动内容、选中箭头完成实测，R3不能静态代过。
