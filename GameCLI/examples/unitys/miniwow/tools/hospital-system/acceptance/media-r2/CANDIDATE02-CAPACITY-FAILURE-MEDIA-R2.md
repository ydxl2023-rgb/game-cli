# candidate02 多人页面失败保留 R2

独立输入候选candidate02 manifest SHA ec3b0798d6e91e381a51b5ea86ed28732165fbd74c04537eb894bcc678f13cbb。运行20261209-195944-party-hospital-boundary。只读审查，R2未操作Unity/未修改交付。

本段为声明等级11、未来花材77002及四人健康的边界输入；四份77102药实际点击制作，不是自然获得第二档花材，也不证明后续地区来源已交付。590个原源文件独立SHA零差异，源41b206daa69e48b589ab13af3545f252，587帧，派生50.80秒。720×1280 JPG帧源保留，沿TSV VFR及单vflip，未删等待；编辑器Screen读数909×707不冒充本段原生竖屏/适配验收。

先读全片2张scan图与txt，随后inspect30.5–35.7秒一张图及txt；32.28秒一张必要完整帧核实际患者进度与缺图。实际可见三个不同患者Body叠于医院原展示区域，三个绿色进度/8s、8s、9s；候诊对白、原金币+129表现、真实返回世界再打开；之后进度消退患者出院。API核其身份127/133/139治疗，129为Full等待（该轮不是139等待），满员三人后第四人实际接续。四人每人129、药4→0、健康20→100、唯一收据；这是功能账本结论，非视频直接读出的四人ID。

同时实际画面明确失败：第二档药位是大白块、第二档花材位白块，首档药瓶和小白花正常；32.28秒完整帧可直接复核，不是文字日志推断。capacity-current-console.json totalCount136，XRes.Load/Widget资源无法加载Sprite，非observer异常。独立检查12个图meta：tier1 Sprite/Single，tier2–6均Default；详见CANDIDATE02-ICON-IMPORT-FAILURE-R2.json。物理PNG存在不等于Load<Sprite>成功，lowercase日志不证明路径错误。完整UI验收failed，待正式Importer修复新候选复验，不能以该轮业务passed覆盖Console缺陷。

实际非空页面关闭与重新打开探针另读8个保留旧page/cell引用：currentModelIsNull true、oldModelSubscriptionCount0，旧page三表[0,0,0]、production false、flightHandles0。真实关闭路径的静态Unref修复及非空cell解绑已证实；本轮关闭时没有活跃双飞料，不能用flight0签双飞料中断释放。presentation批次因本缺陷停在首错，尚未执行。

195739先前余额断言漏收据387属于外部工具断言失败，195944已使用完整守恒式；两个run不合并成功。此报告保留195944真实产品失败，等待candidate03多档实图/Console和未执行UI矩阵。
