# C06 真实画幅、第六药与安全区边界 R2

物理画幅/横拖详情/非空尺寸往返子项通过；模拟inset子项工具前提不成立，已退R补验，不能签H44完整通过。C06正式manifest 2f9364eef9cef7a978b19e10f417ef105e1676c488091f57e5e2fc89ccfd9b42。

## 可见与实际操作

有效212257原帧1189/98.56秒，1192份size/SHA一致。scan全四图后inspect48.2–51.1、69.3–74.0、92.3–96.3秒，共七图；另只看两张必要原生PNG（061的1080×1920、158的1080×2400）核全屏边缘与详情小字。捕获源固定720×1280，在高于1920屏幕时裁去顶部；这不是产品裁切，原生2400 PNG顶部货币/医生/患者完整，报告不拿裁切录帧代全2400画面。

实际商品从首药侧横拖后第六药完整出现，金色瓶盖/折线瓶身原图正确；真实选择后详情为“特效药剂”、恢复生命100%、使用时间10秒、英雄消费价格3712金币，原生首图库存8、2400图库存6，匹配实际消费期间账本而非固定假数。第一药在横拖后位于左侧mask外属于正常横向裁切；可见五个产品和六个材料的11个屏内按钮均真实拥有top raycast（七组几何逐核）。原材料制作飞料/共享进度、auto开关、回Main再开医院可见，实际pointer账本佐证每次相应操作。

真实屏高1920→1920标签safe→2160→2340→2400→2400标签safe→1920。每次控制前均真实139患者，Body/倒计时/Progress由原绑定，身份仍139；全链正常逐期限完成后仅声明健康50再触发下一次，未伪造同visit永远存活。2160控制前0s患者实际在，控制末自然完成患者0，不把末态说成仍非空。1920往返后患者/商品列表正常重绑；详情内容、返回、自动和点击层级符合运行屏幕。

## 必须保留的模拟安全区工具缺口

run_boundaries.py在ApplySafeArea(true)后才open_hospital。EquipmentReviewObserver.ApplySafeArea只遍历当时已存在的SafeAreaLayout/HomeSafeArea实例，不保存全局模拟状态；SafeAreaLayout新页OnEnable→ApplyScreen读实际Screen.safeArea全矩形。现场1920的full/safe Patients几何完全相同，其余regions同样；原生PNG和actual.safeArea无实际医院inset证据。标签safe=true不能充当已应用证明。

这是验收工具前提错误，未发现产品缺陷。已请求R：先真实开医院，再对当前page Apply，保存返回归一化矩形与当前region锚点/边界，重复第六药/原料/auto/back；泡在实际创建后核其safeRect。原片/索引保留，后续有效新片单独复验，不能用本段标签safe关闭inset项。

## 输入与范围

声明未来51级/未来77002..6各11，九份最高药全部真实制作，伤员仅139健康50于前次完成后声明；未编辑钱包/药/seed/任务。媒体仅vflip/TSV VFR，原件不改。实际图/文字与API数量/身份/几何分开，R2不操作Unity。R报告scope exit0/Console0/精确恢复，不能自动免除上述独立工具scope缺口。全部七组实际几何、recipes、源hash、原生PNG和审片时窗见CANDIDATE06-ADAPTATION-MEDIA-INDEX-R2.json。
