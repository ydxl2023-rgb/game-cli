# 旅店 heroArea 与 ShopHero root pivot：只读复核及草稿

结论：final02的两层百分比随机范围与原heroArea不等价，且强制root pivot丢失原组件头(.5,.89,true)。这是未批准的缩窄及对齐遗漏，非逐像素打磨。M已确认按本地响应式Room必要适配修正，不扩版、不动三层Spine、不增加列表/加载框架。此处只有草稿；final02正式输入、Unity与用户档未改，R仍在验收。

## 实际原方法与未被旧索引解码的组件头

- 原`UIConsumableShopView.OnInitialize`从真实scene读取heroArea；`AddHero`将ShopHero直接加入scene，并分别在heroArea.x..x+width、y..y+height完整采样，随后按scene中线镜像及按Y排序。没有再次缩窄百分比。
- 页面`ConsumableShopPage.scene`实际引用package11ubzqaa、idnl42l，ShopScene原720×590；不能按名称误选另一个package下同名ShopScene。实际heroArea=(83,440,554,72)，边界x83..637/y440..512；原关系raw[(3,false),(7,false)]为水平中心、上沿关系，不是percent尺寸关系。
- 旧source-ui解码器只读child节点，未读组件自身block0。原consumable_fui.bytes中ShopHero block0 offset34：width146/height235、limitsFlag0、pivotFlag1、pivotX=.5、pivotY=.8899999856948853、asAnchor=true；raw `00000092000000eb00013f0000003f63d70a01`。
- 本地保存的`tools/first-battle/fidelity/exact/GComponent.reference.cs.txt`第1381～1404行实际按width/height、可选limits、可选pivot及asAnchor读并调用SetPivot。`GObject.reference.cs.txt`xMin/yMin实际在asAnchor时分别减width*pivotX、height*pivotY，所以原AddHero.x/y指这个近脚部pivot，不是左上角。转换至Unity自底向上的pivot应(.5,1-.89)≈(.5,.11)，不能强设(.5,0)。R2已独立读取相同二进制及schema并核实一致。
- 原ShopScene/ShopHero的overflow=0；原scene没有当前nativeRoom的矩形mask约束。上述原包、参考reader与业务方法SHA、完整header和数字表见workspace/hero-area-review/EVIDENCE.json；read_root_header.py可只读重复提取关键header。

## 精确边界与当前约束

final02原生Room anchors=(0,.648)..(1,1)，宽W等于逻辑Canvas宽，高H=.352×逻辑Canvas高；当前Diners范围x.08..92W/yBottom.08..42H，Bind再采样其局部x.12..88/y.05..25并把rootpivot改为(.5,0)。合成实际pivot边界为：x=.1808W...8192W；距Room顶y=.835H...903H。横向仅原归一范围宽度的约83%，纵向仅约55.7%；pivot语义还不同，不能用“都在地板附近”宣称等价。

|逻辑Canvas|Room|final02实际pivot x / 顶距y|按原区域归一建议pivot x / 顶距y|
|---|---|---|---|
|1080×1920|1080×675.84|195.264..884.736 / 564.3264..610.28352|124.5..955.5 / 504.01627..586.49166|
|1080×2340|1080×823.68|195.264..884.736 / 687.7728..743.78304|124.5..955.5 / 614.26983..714.78671|
|1080×2400|1080×844.8|195.264..884.736 / 705.408..762.8544|124.5..955.5 / 630.02034..733.11458|

以上是已冻结anchors推导的逻辑Canvas几何，不冒称实跑屏幕测量。实际CanvasScaler/安全区由R读取真实Rect互证。

若机械按现units=1.5保留原Top_Top固定像素，原pivot范围是x124.5..955.5/y660..768，rootpivot(.5,.11)。1080×1920当前Room只高675.84，部分Body与条会被mask裁掉；最靠下bar到806.775，Body到783.375，不能不改约束就称此坐标可直接使用。另一方面，不应为此扩大Room或变更三层Spine布局。

M采用的技术适配：将原完整heroArea按原ShopScene宽高归一映射至当前响应式Room；x anchors83/720..637/720，yBottom anchors1-512/590..1-440/590。然后在完整局部0..width/height取样，保留原(.5,.11) rootpivot。它是针对当前Room尺寸/mask的明确响应式差异，**不是原Top_Top关系的等价重现**。原Body/字体仍按现uniform1.5×原0.6，未整体拉伸人物或字体。

此映射在1080×1920时完整Body envelope约x9.3..1070.7、顶距273.691..601.867；bar约x46.5..1033.5、顶距505.291..625.267，均在既有Room mask中。2340/2400推导也在mask内，详细数值见EVIDENCE。原area中心83+554/2=360恰为scene.width/2，故Bind按area局部中线镜像仍严格对应原scene中线。新Y映射保留相对前后排序，沿final02已修的实际VM身份移除，无需再次修改共享列表。

## 最小草稿及集成条件

`workspace/hero-area-review/minimal.patch`及同目录四份文件来自当前正式输入，INPUTS.json含前后SHA：

1. inspect_source.py仅追加ShopHero root block0 pivot提取，按实际GComponent schema读取，不更改共用decoder或其他组件。
2. source-ui.json仅在实际ShopHero组件补pivot字段，原source/child/资产哈希保持；这是下一候选的作者输入修正，不能在R验收final02时覆盖。
3. MiniwowInnSystemSetup按页面真实package/id解析scene，读取heroArea并归一制作Diners anchors；新来源、anchors与nativepivot先在dry阶段实际解析并进入原始作者报告，先于导入/销毁；DinerTemplate保存原转换pivot。继续AssetDatabase/PrefabUtility正式制作及Metadata，不手写Unity YAML。
4. UIInnDiner删强制rootpivot与二次percent，改完整area采样；保留final02Image就绪/解绑、原0.6朝向、Y排序与VM bool检查。其他方法/业务/世界/Excel不动。

草稿未编译、未原生制作或动态签收。M集中合入前需再次核INPUTS哈希，更新制作输入/冻结依据并执行page dry/apply、真实rootpivot/areaRect/Body-bar几何核对、编译及代码/架构检查。R影响复验关注实际不同身份在完整区域的出现、脚部/条位置、左右朝向、前后遮挡、边缘mask及1920/2400代表尺寸；无需为随机命中边界挑seed，边界可由原生矩形和实际模板尺寸几何互证。不得用仅画面居中证明随机范围完整，也不为本修复重复无关自然链。
