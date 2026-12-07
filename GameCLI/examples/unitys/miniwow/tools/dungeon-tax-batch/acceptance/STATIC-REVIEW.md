# R 静态复核记录

2026-12-06。本记录不代替独立交互、编译、视频、Inspector或自然来源验收。当前开发候选仍在验证，最终冻结后另核文件哈希。

本次逐方法读取 `HomeVillageDungeon.cs` 的 `RecordRandomAssembly`、`CancelRandomAssembly`、`SettleRandomFight`、`SubmitHeroTax`、`ReceiveTax`、`ClaimRandomEvent`，以及 `HomeVillageEntity.SettleFight`、`HomeTaxRuntime.Tick/StopRoutes`、`HomeSystem.Tax` 的打开、关闭、领取与报告回调、`UIHomeTax.Invalidate/OnReceive`、`UIHomeTaxReport.Invalidate/Unref`。

已见的实现机制：随机费用和冻结assembly沿HomeVillage同一Snapshot/Commit；重入同attempt不再扣号角；随机终局读取已接受assembly，按胜利路唯一敌实例击杀Gold计算，以冻结slot分配余数，以冻结税率逐人取整，net与pendingTax同次提交；取消不退款；不同事件不会因相同201001被固定首通过滤。税交付以heroId和receiptId拒绝错人或重复；领取扣余额、加玩家金币、计数及领取收据同次提交；事件奖另按event状态手领。固定分支仍单独处理passedStages及首奖。

税导航沿HomeScene原税点和现有Actor路径，到点Waiting并等待原0.5秒表现才发提交事件；探索不在Home的英雄暂不提交，集结/战斗占用时停止本模块路线。页面沿UISystem既有加载回调和类型数组关闭，关闭取消任务导航并释放facility展示；报告行由既有VList增删并在Unref释放。

这些静态阅读没有证实：真实加载和迟到回调、运行时终局身份、冻结后换位、完整重启兼容、真实税点竞争、实际资源释放或所得税页面可达。`HomeNpcSelection.GetNavigationPosition` 从体积中心改回原transform位置的影响必须用最终候选前六章自然导航和税页复验，不能只依据本记录签收。

外部只读观察器已同步把 `actualTarget` 改为读取真实 `GetNavigationPosition()`，另存 `volumeCenterWorld`，避免诊断仍把碰撞中心当实际导航目标。外部DLL preview-r10离线编译exit0；这是工具编译，未操作Unity，也不构成产品通过。

页面边界175839超时后复读目标实际重载：`com.oathx.widget.extension/Runtime/Scripts/UISystem.cs`的泛型/Type `LoadAsyncWidget`均用实际request对象与loadingMap身份检查，`CloseWidget(Type[],…,immediate)`逐类型移除当前UI请求；`com.oathx.widget/Runtime/ResourceManager/UIResourceManager.cs`的两个LoadAsync均进入BeginLoad，同地址底层请求合并、保留消费者数组，CompleteLoad先移除底层loading再顺序通知。**关闭UI请求并不启动第二个底层同地址加载**，新B可排队但须等原底层资源A完成。外部测试修订遵守该机制，不能把B等待被门控的同地址加载当产品失败，也不应为验收要求增加重复加载器。

最终05复核：04→05两manifest仅4文件变化/6339完全相同，无增删。两个Home源只删事件类、转发与订阅：R在内存补回这三块并恢复各自CRLF/BOM，精确复现04两个原SHA，见dead-api-reverse-reconstruction.json，证明活TaxClick/导航/OpenTax/税收据路径没有其他改变。重新搜索正式生产及可执行工具无该事件发送方；实际UIHomeHospitalEntry.OnTaxClick→ReqHomeResidentVisit60020→HomeSystem.OnResidentVisit/OpenTax与任务到达→OpenTax(residentGuide)均已读。

入口修复逐读原UIBossEntranceView.InitBoss、UIUtils.ShowSpine：原Transform[0]进入localPosition、只有scale乘1/unitsPerPixel；目标作者继续沿既有1.5画布映射，不把相机缩放套到position。实际ContentSizeFitter.HandleSelfFittingAlongAxis只用SetSizeWithCurrentAnchors改变size；原Name颜色/UpperLeft/autoBoth与Boss/n20/Name序由解码输入及源证据对应。R读取05实际RepairLayout/PreviewPosition/ApplyBattleNameStyle和PrefabUtility的保存/卸载finally，外部原生观察确认字段/层级。Editor作者未被runtime168源风格扫描覆盖，人工阅读与M review单列；静态/编译/实际视觉互不替代。
