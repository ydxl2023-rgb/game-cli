# 消费者原区域与根pivot独立复核（R2）

2026-12-08，`/root/inn_media_review`，M提出疑点后独立只读核原二进制、读取schema与当前native场景/源码。未操作Unity，未写产品/冻结输入；这是原过程保真缺口，**不是已通过的新候选**。原始数值、文件SHA、计算及1920/2400示例在`client/Library/GameCLI/InnSystem/final02/r2-hero-area-source-review.json`。

## 确认的原始机制

原`UIConsumableShopView.AddHero`直接在ShopScene.heroArea的x..x+width、y..y+height随机，按原人物根pivot放置。原ShopScene为720×590；heroArea为x83/y440/554×72，原package relation记录也被保留，不能把它自动说成native任意百分比。

R2以现只读decode_ui.load_package读取`consumable_fui.bytes`，SHA256 `4ce52d6174ebe09a754fd14cd8fdd4763c3df2b0a0934d61d75a73be61621106`。ShopHero（nl42g）raw SHA `119a180a22cdbb6da457a72669b48dc18acde10fa805366c95fdc18909afe7eb`，block0 offset34，头部字节`00000092000000eb00013f0000003f63d70a01`。按本地实际`GComponent.ConstructFromResource`读取顺序，得到146×235、无limits、存在pivot，pivot=(0.5,0.8899999857)，asAnchor=true。

既有decoder.component只读子节点block2，未解组件根block0，因此旧source-ui的ShopHero缺根pivot不意味着原值为零。实际`GObject.xMin/yMin`在asAnchor时分别为x−width×pivotX、y−height×pivotY，说明AddHero赋x/y的点就是原根pivot。映到native向上Y应为(0.5,0.11)，当前Bind强制(0.5,0)改变了人物脚部/倒计时相对锚点，不能作为原等价实现签收。

## 当前二次百分比不等价

当前原生Room使用已有响应式高度0.352×viewportHeight，宽为1080；Diners锚(.08,.08)～(.92,.42)，其Viewport/Content全伸展；Bind再取局部x的.12～.88、y的.05～.25。

因此有效随机pivot横向为Room宽的.1808～.8192，向上Y为Room高的.097～.165。原heroArea归一横向为83/720～637/720（.115278～.884722），向上Y为78/590～150/590（.132203～.254237）。当前随机宽只有原归一区域83.0%，高度只有55.7%，不是轻微像素差异。

1080宽下，当前x195.264～884.736；原范围按宽适配应为124.5～955.5，左右各多缩70.764。1920高时Room高675.84，当前向上Y65.556～111.514；按原区域归一为89.348～171.824。此比较证明当前任意双百分比未沿原区域，不独自决定全房间重新缩放。

## 修复与适配边界

M已明确采用在**既有响应式Room内**按原ShopScene720×590归一heroArea作为容器锚：x83/720..637/720，native向上Y78/590..150/590；Bind使用容器完整范围采样，并保留根pivot(.5,.11)。人物、文字与Spine继续现统一宽适配，不扩Room或按不同分辨率缩放人物。

这是对现响应式房间的source-driven技术适配，不能冒称与原FairyGUI关系在每个高度完全同一算法。原区间、维度和root pivot成为正式制作输入，不再由两组任意百分比近似。没有新的经济/恢复产品规则或外围系统开发。

后续新候选需原生作者保存/Metadata迁移，独立几何核实际容器锚、根pivot与Body原0.6，1920/2400及代表安全区真实点击和多人遮挡/脚部关系，动态VM增删仍正确。现final02可保留不受本项影响的真实自然业务、冷图修复等证据，但本项未修之前不能签完整原过程/UI。最终合批候选完整自然链由主R按当前用户要求运行。
