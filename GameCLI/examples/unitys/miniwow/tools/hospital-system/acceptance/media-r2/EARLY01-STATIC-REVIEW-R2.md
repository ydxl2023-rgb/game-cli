# 医院 early01 独立静态与媒体准备复核 R2

2026-12-09，R2 `/root/hospital_media_r2`，独立于全部实现者。单写本验收目录，未修改产品、Excel或资源，未操作Unity。候选与已读目标源码哈希见[输入清单](EARLY01-STATIC-INPUTS-R2.json)。early01只是早期集成，不是最终医院签收。

## 已核机制与当前边界

已读本轮完整用户要求、根/产品AGENTS、共享development-rules、development README/SYSTEMS/CONFIGURATION/FRAMEWORK/AUTHOR-STYLE、Oathx索引、医院专属acceptance、项目规范、完整医院计划及工作流、Widget/Widget Extension和analyze-video。独立运行漂移检查仍stale559，未刷新基线；相关框架结论以实际目标重载核对，不将索引称为全源码逐行审阅。

实际读取原UIConsumableShopView的初始化/消息过滤/OnShow/OnHide/Refresh/RefreshDetail/渲染/材料点击/自动开关/AddHero/RemoveHero/Spine加载释放；UIConsumableHero的BodyIcon、StartTime/EndTime和计时条更新。目标UIHospital使用强类型实体输入、实际Goods顺序和productId、既有VList/SyncScrollRect、本人患者BodyIcon、冻结deadline。System不持VM，UI业务请求定义于主UIHospital并由Send创建新实例；没有新页面generation或独立经济时钟。原医院style和三层priest Spine未被旅店标题替换。

实际读取目标UIWidget.Ref/Unref/ReleaseBinding/Send/Post及UISystem.OpenWidget泛型、LoadAsyncWidget泛型/Type、CloseWidget数组/Type：框架loadingMap拥有关闭取消，主页面不得重复添加代次；Close数组的complete不代表动画结束。当前患者和药品列表需要实际增删/关开/冷图加载和Metadata检查，静态源码不能替代动态证据。

已读HospitalEntity的资格/到达/付款/截止/取消/自动/迁移、HomeHospitalRuntime的原三点/路由/出院/清理、HomeHospitalWorldView的独立浮字；实际库存、钱包、健康、服务身份和收入仍在原村庄聚合。整数百分比恢复没有套入旅店stamina的Ceil。此处仅说明代码机制，尚不签真实到达、原子性、重启或媒体通过。

## 原领取后玩家反馈缺口 R2-P01

明确原方法链：`BuildingProxy.OnReceiveBuildingGoldNotice`先取StoreResCount，清建筑待收后通知`PlayerReceiveBuildingStoreRes(buildingId,count)`；`BuildingPlayer.HandleNotification`不按建筑种类过滤，调用`CreateMoneyFloatCom(0,value)`。后者把原`Building/MoneyFloatCom`挂到玩家模型、Y偏移2.5；`UIMoneyFloatCom.Show(type=0)`显示`+金额`并播放原`in`，完成自清。

early01目标`UIHomeBuildingEntries.FlyIncome`已有5枚金币、0.1秒间隔和0.25秒弧线，并在0.5秒发实际领取完成；`HospitalSystem.OnIncomePresentationFinished`成功Commit后只报告任务与VillageChanged。`HomeHospitalWorldView.ShowCollection`虽已实现，却没有调用者。因此金币飞行和收入结果不能替代领取后玩家身上的原gold浮字。此项已退主Agent，须在实际领取成功后连接单向领域通知，由Home/runtime调用现有表现，不新增经济提交或改成交时点。修复后在真实收入段结合媒体与账本复验。

## 已知未决与签字状态

主Agent/开发侧已记录首次治疗例外接口、独立卸载未付访问、零秒付款浮字、首探索与出院阶段竞争、未来MapId描述和代码声明顺序等待处理项。R2不依据他人摘要签通过，也不在R实跑冻结期间修交付。

已独立审一段闭合失败媒体，见[early01媒体复核](EARLY01-MEDIA-REVIEW-R2.md)：医院原材料列表持续空白，真实链在制作前阻断。原过程/UI动态未通过，完整代码规范未签。后续每段先scan聚合图和时间索引，再inspect直接疑点，结合实际hero/visit/钱包/库存/健康/收入/收据。API观察、原生引用和视频目视分开表述，720宽Game View采样不冒称原生1080录像；合法主自然链和非主最小声明伤员链分别标明输入性质。
