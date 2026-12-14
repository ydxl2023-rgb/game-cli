# MW-075 第 3 轮独立规范验收

2026-12-14，独立复核人 review_code。**代码、架构及配置复用通过，终态 Console 零错误未通过**。本签不覆盖业务和动态画面。只读检查，未操作 Unity 或修改候选。

## 产品与工具边界

client/Library/GameCLI/ShopMarket/candidate03.json，观察器 review03，SHA-256 为 7a13ef20568e2c7eb435a81eb952c389200e1ee373e05adff148658838c031bf。独立逐文件复算 10837 项，差异 0。与 candidate02 比较，产品仅两份运行时代码改变，另有验收侧 cases.py 和观察器目录变动。在内存中仅逆转下列两个局部修改后，以 CRLF 还原的文件分别精确命中第二轮哈希。

- ShopSystem.OnRefresh，旧 SHA-256 为 c76dec7a038ba1a74a91f0397fc4774f8cbbec692b888b558f9dc0765acbc218。请求和确认仍调用对应实体方法。需要确认时单独弹窗，其他结果统一交给 ShowResult，成功清空反馈并发一次 HomeVillageChanged，失败显示对应原因且不发成功事件。
- UIMarketShop.ShowRefreshConfirmation，旧 SHA-256 为 80500de09f8d7d221a4affbf3e848ea78ede7a4eae31415c4c6c1f4092e726f0。仅在弹窗打开前清空旧 Feedback，保留防重复检查与原进场协程。未改确认、取消、额度和库存。

## 原始证据及复用

client/Library/MW075/build03.json 返回编译等待完成。独立读取 code03 下 code.json、architecture.json、naming.json，代码 352 文件仅有首轮未变文件的 10 项 review，架构 352 文件 14 系统无问题，命名无问题。生成器、预制体、VM、meta、源表、导出和交易实体均未变，沿用 CODE01 的来源与配置核查和 CODE02 的生成器及绑定核查。刷新反馈的实际可见性和本轮工具执行不复用旧签。

client/Library/GameCLI/ShopMarket/runs/20261214-035944-593337-round3 中 024-refusal-console.json 与 final-console.json 均返回 4 条相同的 Release of invalid GC handle，提示 previous domain，无栈、文件或行号。两次查询不能相加计数，无法由此定位产品代码。最终错误数为 4，不能签署 Console 通过。restoration.json 显示双镜像精确、无活动备份或录制进程、编辑器停止且未暂停。保留异常原件，不清空控制台或另起一轮。
