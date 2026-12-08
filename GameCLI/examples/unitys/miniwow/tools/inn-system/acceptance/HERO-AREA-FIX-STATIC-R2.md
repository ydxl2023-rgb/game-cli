# heroArea 修复草稿独立静态复核（R2）

2026-12-08，`/root/inn_media_review`，只读复核A的`workspace/hero-area-review/minimal.patch`与四份完整草稿、实际正式基线/原source及原reader结论；未修改产品、运行Unity或执行会重写source-ui的inspect_source.py。四份正式输入仍与INPUTS.json前SHA一致，草稿后SHA全部匹配。证据 `client/Library/GameCLI/InnSystem/final02/r2-hero-area-fix-draft-review.json`，SHA256 `d0de52f64966bae63c8c6b7b82dd2c0e0c17597dc899fe17bd7e24fe5366ab79`。

没有发现本草稿新增确定缺陷，可以供M集成，不能据此关闭运行验收。静态确认：

- inspect_source按实际GComponent block0读取尺寸、limits/pivot flag、pivot/asAnchor，只给11ubzqaa/ShopHero实际id补pivot。JSON语义比较除新增该pivot外完全一致；不是重新解码覆盖原资源或刷新研究baseline。
- 作者从ConsumableShopPage.scene真实package/id解析ShopScene，取得83/440/554×72、原720×590；归一anchorMin=(.1152778,.1322034)、anchorMax=(.8847222,.2542373)，dry证据包含原区域、锚及nativepivot，早于apply制作。
- DinerTemplate正式作者保留nativepivot=(.5,.1100000143)。Bind删除强制(.5,0)及二次缩窄，完整采样容器局部0..width/height；第二参数为float，调用浮点Random.Range，不产生整数像素采样。区域中心恰为scene中线，局部中线镜像与原scene左右朝向一致，Y排序仍沿现机制。
- 草稿保留Image就绪后显示、Unref清图、Body0.6、独立倒计时、按VM身份删除和原有事件/资源清理；没有变更经济、服务调度、导航、存档或其他系统。

M已决定的适配是当前响应式Room内映射原完整区域；不等同原Top_Top固定像素关系，A报告已明确。R2未执行Unity编译，不把C#静态可读性当目标工程已编译。

正式合入后仍需AssetDatabase作者/Metadata结果、实际areaRect与根pivot/Body-bar尺寸，1920/2400及安全区，边缘mask/脚部关系、实际左右朝向、多人Y遮挡，以及增删/同帧移除/重开身份正确。随后的最终候选和独立动态证据另立索引，不回写final02的缺口或失败记录。
