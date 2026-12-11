# MEDIA-R2-05：食物价格背景遗漏原imageColor（独立缺陷）

2026-12-08，`/root/inn_media_review`。final02 SHA `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`，只读原包、实际作者及prefab、已封闭UI scope原生截图。未参与实现、未使用computer-use、未操作Unity/产品/存档。**确定原过程/UI缺陷，已由M退开发；不能签完整价格可读性或完整UI。**

实际截图根：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-142114-party-inn-final-independent-matrix-batch/17-ui/`。277-actual-inn-1920-full.png、290-actual-inn-1920-safe.png、303-actual-inn-2400-full.png、316-actual-inn-2400-safe.png均见食物价格浅白字置于白底条，实际难以辨认。R2把现8张原生1920/2400 full/safe及选择页截图聚合为`media-r2/native-screens-atlas-r2.jpg`；对应.json逐图记录原路径/尺寸/SHA，非视频抽帧或缩略视频冒充高屏原图。

独立证据 `client/Library/GameCLI/InnSystem/final02/r2-price-color-source-review.json`，SHA256 `3b6598442dcca2c2a810a97fb24a31e4a01a33a31ef3ae2bde23c9abb742e7c3`。R2用现只读decoder重新读取原consumable包的Consumable/nl42i：n33价格背景imageColor=[126,99,55,255]、n30商品框=[167,143,97,255]，alpha均1；price文本原色=[255,245,228,255]。与正式source-ui三子节点逐字段完全一致，不仅依据旧报告。

实际参考GImage.Setup_BeforeAdd读取独立颜色标志后`_content.color=buffer.ReadColor()`；GObject.Setup_BeforeAdd另读取对象alpha。两者是原资源表现语义，不能把Image颜色缺失解释为本地必要适配。M/A确认没有批准此差异。

当前MiniwowInnSystemSetup.BuildRecipe经Picture制作n30/n33；Picture仅设置sprite/type/raycast，未应用source.imageColor或alpha，Caption则正确用了原浅色文本。R2只读解析实际UIInn.prefab，ProductTemplate/Select/n33和n30的Unity Image m_Color均为(1,1,1,1)，与原棕色不同：

|节点|实际Image fileID|当前RGBA|原预期RGB|
|---|---|---|---|
|n33|2651204404124637740|1/1/1/1|126/99/55|
|n30|3415593720407326049|1/1/1/1|167/143/97|

本缺陷不是逐像素打磨：遗漏原着色直接破坏价格可读性。沿原字段做最小着色/透明度投影，复用原sprite/GUID/几何即可；需同时检查Picture其他旅店调用的原色/alpha语义，不能只硬编码价格棕色或把文字改黑掩盖来源丢失。

A在独立workspace准备基于heroArea草稿的增量，M集中合入/正式作者后再建新候选。必要复验为原生Image颜色、价格对比和1920/2400代表安全区实际列表/详情；其他未受影响的真实付款/库存/恢复证据保留。此报告记录原失败，修复证据另立，不回写此缺陷为通过。
