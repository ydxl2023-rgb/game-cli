# 新增拥有英雄的服务选择资格

这是第4轮整批结束后、唯一集中修复期间的开发记录，不代签功能或原UI动态验收。仅修改 `UIInn.RefreshHeroes` 与 `UIBlacksmith.RefreshHeroes` 及后者既有调用签名，未修改实体时钟、支付、deadline、归属、模型、源表或其他作者；未操作Unity。

已实际读取 `HeroResources.WorldReady`：正式HeroResource.WorldReady与RecruitHero ActorID/Model/SkeletonPath构成资源资格，初始主英雄沿已有分支判定；该检查已由 `InnEntity.Request` 与 `BlacksmithEntity.ReservePurchase` 作为实际业务入口使用。此次页面复用同一个方法，不增加heroId分支或另一套资源资格。英雄页仍显示真实ownership，资源未就绪者不进入新的旅店/铁匠选择名单。

旅店仍读取同一次真实Snapshot。普通新选择筛选WorldReady；若该owned英雄已有非Complete的真实visit，则保留原英雄行，等待/取消/已付Dining/Leaving和deadline展示不被过滤删除。已结束且仍无世界资源者不重新提供服务入口。原Dining列表按实际visits建立的路径保持不变，既有VM行按身份删除/保留/追加，不清空整个列表或重建服务。未补原图、借模型或调用另一套恢复。

当前 `BlacksmithSave` 和 `HomeVillageSave.Snapshot` 实际没有pending字段，不伪造该字段。已接受待办由 `BlacksmithEntity.CapturePurchases()` 返回，包括committed后仍等待的原counter动作；未确认选择使用已有selectedEquipment/selectedHero。页面新选择筛选WorldReady，同时保留这些实际待办英雄的旧行。原confirm、Cancel、ReservePurchase/Commit和个人钱包/装备处理未改，资源尚未就绪的后续新交易仍由原Entity检查拒绝。

静态oathx-code/13检查两个文件issues=[]，diff--check通过；原始静态输出为忽略目录 `client/Library/GameCLI/HeroSystem/completion-experience/service-consumer-code-check.json`。实际Unity编译、root正式图配置、旧已付服务/待办回归及新增145服务消费者，由主Agent统一候选验证，不在本文提前标passed。
