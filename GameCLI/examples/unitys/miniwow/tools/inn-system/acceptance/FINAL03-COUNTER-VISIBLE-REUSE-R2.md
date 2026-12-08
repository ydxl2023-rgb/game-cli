# 原可见柜台过程的精确复用边界（R2）

结论：现有证据足以复用原飞币/意向泡/收入字样的在屏表现，无需重录整链。当前02/12的新Inn仲裁、本人付款、真实到柜台及等待只由其当前数据证明，不从旧片继承；当前绿色品质框及Complete/LateUpdate变化不由旧片代签。

R2直接读取Git36c1e754原源码/场景，与真正执行旧视频的EquipmentPurchase/candidate03 manifest绑定。旧Home.unity原bytes SHA `b8d42dc8e1f32791c034bf1992295a37054f74670d47670698210a923b9c4666`精确匹配实际03 frozen，也与04相同；没有把04误称113401的运行候选。

当前Home场景有Inn变化，因此逐对象审原counter而非要求整场景不变。HomeEquipmentPurchaseView原sceneCamera、blacksmithTitlePoint、bubbleTemplate、coinTemplate、moneyTemplate、moneyAnimation、coinCount10、coinInterval.1、coinDuration.25、bubbleSeconds.5、moneyDelay.6十一字段逐值一致；五个实际所指camera/柜台Bubble/意向泡/金币/收入字样子树全部保存组件及child对象严格相等。本地引用fileID相同，包括柜台原2056243307挂点。其引用8个实际资源及meta/GUID均与原03 frozenSHA逐字节一致，含原金币、泡/字样组件脚本、字体、MoneyIn动画等。

当前Present/CreateVisual/Place/Remove/Clear五实际方法体normalize换行后与精确原03源码相同：原start/end挂点偏移、二次Bezier、十枚0.1秒间隔/0.25秒飞行、0.5秒泡、0.6秒money及原动画取样机制均保持。Complete/LateUpdate品质相关方法不纳入精确未变集合。

独立依赖脚本/原件`client/Library/GameCLI/InnSystem/final03/r2-counter-dependencies.py`、`r2-counter-dependencies.json` SHA `c22b4121041dc0383e03663d1127e9ede68526ad64de9d76bcb9f85c2d3d7bba`。脚本只读Git/资源，没有Unity调用。与M和R的依赖辅助分别核对，不只是引用其结论。

原在屏视频为`EquipmentPurchase/acceptance/independent-media/c03-recalling-tax/review.mp4`，SHA `aac21d80caf6d5b4a370d1fb6d4654fdb5637471e2c93c61c39c917f0708c864`，实际运行`20261207-113401-party-equipment-purchase-boundary-recalling-tax`/candidate03 SHA `5a631dc36eda708466980263a288d8097ffb02cd6dc92a40b4f66a7c2866428a`。原raw manifest SHA `06121bc419805d1f45be6db6ae1f8737d683a4f729acdf169dc4ce3665f79564`，222个原文件逐大小/SHA独立核对，219帧未修改。

本轮重新scan读时间轴图/索引，再inspect5.4–9.2秒，看到人物真实走到柜台、原金币向柜台飞、收入浮动和后续独立反馈，泡在随后显示；两个聚合图，无新完整帧。新分析副本保留`final03/r2-reused-counter-media`，避免旧通用review缓存被后续替换。

当前02/12均相机离柜台，相关离屏限制继续保留；其原trace证明新Inn释放→本人实际到点→0.5秒后成交→2秒等待→独立反馈自然清理。将当前新增功能证据与以上精确未变可见过程证据组合签署，可覆盖该原过程要求；不外推旧source Recall的Inn guard或新增品质显示，也不扩为整个探索系统验收。
