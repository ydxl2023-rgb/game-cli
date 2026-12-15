# 首次联合交接前的表现修正

2026-12-15，在 bab4d35e 工作区核对 [MW-054 R3 媒体记录](../../mainline-chapters-01-10/independent/r3-media.md)。重看本地 `client/Library/GameCLI/MW054/r3-media/20261214-105718-late-*` 下的 event-atlas 和原尺寸 full-frame。以下时间均为上轮片内时间。

|片段|原尺寸帧|核对区间与问题|
|---|---|---|
|0006-talk-60016|0.503 s|0–1.3 s，等待框互遮，左边有残框|
|0491-equip-127-110111|23.403 s|21.3–26.6 s，裁缝成交后等待框遮住末字|
|0882-equip-133-110121|25.267 s|23.5–27.9 s，饰品成交后同类遮挡|
|0280-recruit|17.935 s|16.7–18.8 s，新英雄与结果同时显示人像、姓名和两行关闭提示|

## 世界反馈

原 `research/code-study/managed/decompiled/HotUpdate/Zombie` 的 BuildingHeroStateRestQueue 和 BuildingHeroStateHealingQueue 都在 OnEnter 缺货时调用 Say，参数为 −1，退出或中断时 DisableChatCom。BuildingHero.CreateChatBubble 使用 Common/ChatCom，UIChatCom.SetContent 设置内容。原元数据见 `extracted-resources/fairygui/Common/Components/ChatCom.json`（q2mybk3419）。MiniwowHospitalWorldSetup 从旅店读取相同 speechTemplate。两种提示的字样相同，单凭画面无法区分来源。此前只让旅店与成交检测重叠，医院直接启用气泡，两个来源都没有避让其他等待提示。

原 BuildingHeroStateBuyEquipment.BuyEquipmentProcess 在飞币后 0.5 秒 SellEquipment，转 BuyEquipmentWait。该状态 OnEnter 等待 2 秒，OnBreak 停计时。本次沿用成交规则以及 HomeEquipmentPurchaseView.Complete 的属性、装备图标与短句生命周期。没有改变导航、动作、成交、穿戴和清算。

本地按可读性要求处理冲突。PlayerInputCanvas 是叠加画布。HomeEquipmentPurchaseView.LateUpdate 先记录当前属性或成交图文的真实矩形，随后旅店与医院分别按执行顺序 100、110 调用 TryReserveSpeech。整条等待提示在 Screen.safeArea 内且不与已显示矩形相交时才显示并占位。每帧从头计算，冲突解除后仍在等待的提示按原挂点重现。等待状态和浮字计时独立。移除时立即隐藏，再销毁实例。未增加全局注册表、时钟或按英雄区分的优先级。多个等待框长期重叠时，靠后的会等到位置空出才显示。

## 招募层级

原 HeroProxy 的 HeroCall 响应和 UIHeroCallingView.OnHide 先开 HeroCallResultPage 再启用新英雄弹出。UINewHeroView.CloseView 按队列展示，队列空后关闭。UIHeroCallResultView.OnShow 读当前结果，OnHide 处理升级和列表刷新。对应 `extracted-resources/fairygui/Hero/` 内 HeroCallResultPage.json（y07xbk34h0）和 NewHeroPage.json（k25zbk34ey），均为 720×1560。未取得原作同屏逐帧依据。分层隐藏依据本批要求。

沿用 development ShopSystem 的窗口就绪回调与即时关窗。目标 UISystem.OpenWidget 经 NotifyOpenWidget 先 SetTopWidget 后回调，TryGetWidget 查当前栈，CloseWidget(Type[], immediate: true) 逐项移出当前栈并清理加载所有权。UIRecruitCall.prefab 的 ResultCloseClick 是 ResultVisible 子节点。新英雄页就绪后隐藏整个结果层，村庄刷新也重新读取栈状态。最后一条奖励确认并关窗后才恢复结果和点击入口。加载失败保留原结果。沿用 RecruitEntity.AcknowledgeReward 与付费结果独立的身份核对，未改收据、招募、碎片或货币。

## 检查边界

源码漂移检查为 stale，已按相关实际方法复核，未刷新共享基线。六个手写文件经仓库 Release CodeVerify（本机 .NET 10 启用 Major roll-forward）解析 2771 行、269 个成员，问题 0，规则 oathx-code/13，SHA256 为 `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。git diff --check 无错误。未改资产、VM 字段或绑定。全量检查、编译、实点、重启、录像与独立结论由本批统一记录，此处只记录修正及局部静态自查。
