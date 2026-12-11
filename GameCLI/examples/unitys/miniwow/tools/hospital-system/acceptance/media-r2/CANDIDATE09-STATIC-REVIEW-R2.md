# C09 独立冻结、运行时代码与原风格复核 R2

独立静态/人工规范与原风格机制子项passed，仍待实际媒体关闭H15/H16及同cell缩放/等待滚动，不提前完整UI签。正式C09 manifest d7355a07b9f2b59d9dfcbb8354e0818e98364c4e61c66a44ab20af783b538d81。

## 独立范围

6820files+6policy逐size/SHA零不符。独立C07→C09差分严格三路径：医院作者、主UIHospital.prefab、UIHospitalPatient.cs；经济Entity/VM/Scene/Excel/配置/PNG/cell/bubble/JSON布局/policy无变。C08只完成native而规范两格式error未接受/未Play，不能按C08通过替代C09。根提供旧Patient修改前原字节，R2自行核SHA12b9bd59…96fb01a与C07/C08 manifest都一致，不以反构造文本当旧源。

实际旧C07主prefab副本4773a567…4305cba匹配原冻结；新1be63c4e…c60b608。独立YAML 479→488 records，424共有原文逐字一致，7共有变、48删57增；包含原生动态模板重建及局部等待ScrollRect，不声称只有七行改动。完整原前后records见CANDIDATE09-PREFAB-DELTA-R2.json，源全hash见FREEZE-HASH-R2.json。

## 原机制与必要差异

原UIConsumableShopView.AddHero387–405已再次实读：两次float Random在heroArea取X/Y，右侧翻转，按Y设置前后层；原流程没有Task避让。旧实际UIHospitalPatient.Bind两次Random.Range(0,room.rect.width/height)绝对位置、半宽朝向、绝对Y降序，Unref/LateUpdate语义原样。

C09新Bind仅把两次uniform随机结果存为anchorMin/Max归一值、anchoredPosition零；朝向仍等价x>.5，排序仍同父局部Y降序（同父高度正，归一Y与实际Y顺序一致）。没有额外随机调用、重播Bind/服务、经济提交或持久化字段。如此真实同cell高→低resize会按同随机锚点重投影到当前floor，而不留旧绝对坐标；原X全域/随机Y带高、朝向和Y层次保留，Unref清sprite及LateUpdate加载显隐逐字不变。这是适配修正，不声称原作已经做归一化响应式。

作者新productHeight从原n36.y+sourceSize推导303外延，ProductsSection原50top合最小353，保箭头原图/坐标与水平mask。PatientFloor实际遍历inactive原生Graphic、Outline/Shadow外延，不用inactive bounds helper零值；用原Task所有状态完整top减实际patient最低外延再加1原像素(1.5UGUI)抬整随机带。原X和Y带高不缩，患者最低像素高于Task顶，同时RoomSection mask继续防出区。

原多英雄等待文本/VM/字号25保留；等待区放Task右侧，按实际taskGraphic最右+1原像素得到x502.425、宽542.575、高92，原生ScrollRect/Mask+原Text content/PreferredSize承载7行。作者用正式字体与正式英雄名/5种原等待文案TextGenerator测最长单行450与7行203，未把样例字写到产品。此为原UGUI必要可读性适配，真实滚首尾、滑区外指针和患者避让还要实际验证。

## 人工规范签署

新Patient全部方法和作者改动/新增GraphicBounds、DescribePatientFloor、waiting内容/原生scroll/模板调用上下文已逐行实读。既有UIWidget Ref/Bind/Unref、SyncVisible、ScrollRect、VerticalLayoutGroup+LayoutElement实际接口语义沿既有R2阅读与本地UGUI原码，不新增通用框架、接口或生命周期系统。新逻辑医院局部，注释和原生Editor资源绑定契约完整；作者finally卸载、原Template/字体/图/Mask与原材质方式保留。该人工风格passed仅对实际本轮与既有明确源范围，不把全hash声称全历史源逐行重读，不代R3工具签。

源漂移未刷基线，旧错误/失败与更正全部保留。现只审冻结后的闭合真实新片，H14原价格在C07实际关闭；H15选中箭头与H16任务遮患者、加同cell缩放/多等待滚动需C09原生图和实跑trace后才能最终passed。
