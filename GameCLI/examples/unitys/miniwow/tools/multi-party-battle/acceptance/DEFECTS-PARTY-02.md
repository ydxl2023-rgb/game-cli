# 联合候选02集中UI缺陷

R独立实跑与R-video闭合录像独立审查。候选`s5-party-candidate-02`，6091文件，SHA `c58c2e86d72a57e1deb53449d7728d0a7c5d746e31fca4312723ae4ccc544aa3`。历史候选01缺陷/错误轮保留；本页不修改产品或工单状态。当前业务E01–E06及真实I01保持有效，UI影响按本表重开，所有修复集中由M整合一次后复验。

|缺陷|严重度/影响|当前可复现输入/实际|期望/复验|
|---|---|---|---|
|D062-UI02 / V02-EQUIP-01|P2，I05/U4/U5；交易主要操作文字|201136真实打造的实例1→真实125买家→Sell modal。实际ConfirmText“出售并装备 · 113金币”font40、preferredWidth426、rect380，按钮420，截图字越橙色按钮。201434的1920full/safe、2400full/safe和往返1920均重现。|按既定原控件/文字规则完整可读且不出按钮；端点、安全区及往返真实Confirm/Cancel，个人币不足反馈保留。不得只裁字或缩略价格。|
|D062-UI03 / V02-EQUIP-02|P1，U1/U2/U4/U6；交易确认信息与实际扣款来源不符|同一实际Sell页仍标题“打造”、展示“消耗材料”和玩家打造资源；实际买家姓名/个人金币已写入vm.Cost，但原生Cost节点inactive、1×1、font1。因此用户确认卖给谁/扣谁的钱时看见的是另一事务的素材。|按原作交易实际消费者恢复买家、装备、个人钱包与价格/提交反馈；打造页保留材料。真实两职业/两个拥有者及不足/取消/成交刷新，确认页面对应当前意图。|
|D062-UI04 / V02-EQUIP-03|P1，I05/U1/U4/U5/U6；图纸/货架可见范围和点击|200818录像0.207–0.742及2.9–3.05仅露一排图标上半；201728实际1920初始normalized1，Entries viewport物理y[-196.5,488.5]，content[-198.5,488.5]；第一行卡y151..488.5，动作按钮y8.5..346，受底导航遮挡；第五配方110005的按钮完全y[-341,-3.5]、hit=false。顶部留大空白，不是列表滚动中间态。|核原布局/容器位置与三矩形层级，端点safe/往返图纸和货架完整有用区域、普通滚动能达全部五配方，文本/价格/动作与真实射线正常；不重造资源/列表系统。|

原始证据：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261204-201136-party-trade/actual-sell-modal-geometry.json`及`actual-sell-and-equip-confirmation.png`，同目录`equipment-trade-ui-raw-manifest.json`；201434各`equipment-modal-*-raw-manifest.json`及geometry/feedback；201728`actual-recipes-layout-before-selection.json/png`及raw录像。每段绑定同候选、初态、clock/frames.tsv、真实CLI、业务前后和原档恢复。

独立审片索引为`video-review-batch-02.json`，交易问题时间约5.539–6.271及6.710–6.857s，必要整帧5.832s与真实geometry共同证明；端点五片也一致。200818/201136/201434/201728的正常事务、原子拒绝、Cancel、modal下层拒点、回城及S0恢复通过，不因UI失败重做无影响业务。201434末尾脚本误二次finish的Edit-call拒绝保留，首次finish已恢复成功，不是产品异常。

冻结集结片出现的浅色板/分时控件过渡疑点OBS-01已由原GatherHeroPage/GatherHead.in实际Transition及TickGather时序解释，R-video关闭为非产品缺陷。模型加载失败的IndexOutOfRange仅来自明确注入modelId=int.MaxValue，正常捕获清理，不列此页自然产品缺陷。
