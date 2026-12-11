# 多配方制作表现独立只读复核 R2

2026-12-09，按主 Agent 单独请求，R2 读取实际原方法与当前目标 UI；没有修改实现。本项是静态原机制结论，动态复验待下一候选。

原 `UIConsumableShopView.OnClickMaterial`（460–515）先查本次材料库存，成功响应回调内对共享 craftBar 显示、置0、执行 `TweenValue(max,3f)`；同时 **每次 new 一个 GLoader**，设置本次按钮图标、大小与起点，挂到 gcom，以独立 `TweenMove(npcPoint,0.5f)` 后 Dispose 本 loader。没有取消上一 loader，也没有禁用其他材料按钮。`ConsumableProxy.CraftConsumable`（184–196）每次成功 ack 独立调用此 callback。

因此 A 后不足0.5秒点 B 且二者成功，原机制有两枚独立飞料。当前目标 `UIHospital.PlayProduction` 新成功先 StopCoroutine(production)，共享一个 flyingMaterial；A 的成功已经济提交，但飞料会被 B 截断。此项为 R2-P02 原过程缺口，已退主 Agent。修复应保留逐次成功飞料的独立所有权与关页清理，不产生第二次库存提交。

原 craftBar 确实是同一个组件，不是每配方一条进度。参考恢复资料没有 FairyGUI `GProgressBar.TweenValue` 实现，R2 不推定其同目标 tween 覆盖细节，也不要求新增并行自动经济工作。批准自动生产仍为原顺序单一3秒工作；手动已提交批次的0.5秒飞料是展示资源。

另有原缺料显示差异待范围核对：原库存0调用 `ShowCommonBubble(materialId,btn)`，实际创建按钮上方 `Common/CommonItemBubble` 并 `Refresh(itemId,jump:true)`；当前目标失败只设置 Feedback 文案。此差异已告知主 Agent，尚未把文字反馈签为原物品气泡/来源交互通过。

后续动态须用至少两种合法已开放材料，在间隔不足0.5秒时分别真实点击，核两次即时1:1守恒、两枚实际对应材料图标从各自按钮飞向同一原制作点、单条3秒进度和普通关闭清理；不得用 API 计数替代目视飞料。
