# B 最小补丁交接

仅隔离准备，未修改正式文件、未操作 Unity。M 同意本轮 orders 为 Entity 内 transient 单一 List，覆盖此前 CONTRACT-REVIEW 中“可能持久 pending”的建议；经济状态仍只由 HomeVillageSave 持久化。订单不设15秒经济超时。

在 `D:/sv_client/game-cli/GameCLI` 执行 `git apply --check --ignore-space-change examples/unitys/miniwow/tools/equipment-purchase/b/workspace/blacksmith-purchase.patch` 已通过；该命令仅检查，不合入。必须先比较 BASE-HASHES.json，使用最小patch合入，禁止整文件覆盖。base/modified是审阅副本。

## 实际接口

- `CapturePurchases()`：detached数组，包含 committed 后2秒等待中的动作；修改返回对象不改订单。
- `HasPurchase(int heroId)`：含预约与已成交等待，供禁止自动探索/新购买使用。
- `CancelPurchase(string purchaseId)`：仅精确释放，取消A不动新B，已成交释放不回滚。
- `CancelPurchases(IEnumerable<int> heroIds = null)`：部署涉人或全部会话清理；普通 `Cancel()` 仍只UI选择。
- `CompletePurchase(HomeVillageSave next,string purchaseId)`：0成功，只改候选账本；精确pending、未committed、库存/英雄/职业/个人余额重校验。
- `MarkPurchaseCommitted(string purchaseId)`：**仅在 Home Commit(next) 成功后同步调用**，随后单次发 `BlacksmithPurchaseFinished { purchaseId,heroId,result=0 }`。不能在Commit之前标记。失败则释放该预约、发终局错误一次；不得每帧重试业务意图。
- 成功后 Runtime 保留订单以阻止该英雄重新探索，原2秒等待结束后 CancelPurchase 释放。中断只释放表现/订单，已Commit经济不回滚。

## M 集成依赖

M 提供公共 `BlacksmithPurchaseFinished` 事件（purchaseId string、heroId int、result int），Home 聚合完成方法、世界路线/柜台到达及反馈、Explore busyHeroes、集结前/部署取消、2秒后释放和税/探索归属清理。本补丁不碰这些共享文件。

M 先改源表再导出 `TEXT_BLACKSMITH_PURCHASING`（预约接受：“正在取货，英雄将前往柜台购买”）和 `TEXT_BLACKSMITH_BUSY`（同英雄或同实例已预约：“英雄或装备正在交易中”）。具体本地化措辞由M按原页处理；补丁没有硬编码UI文案。

System已：订阅完成事件；普通关页仅清UI；OnSessionClosing/OnDetive全清订单；预约成功关闭确认/刷新并显示PURCHASING，不发SOLD或Task观察；完成成功才Fire HomeVillageChanged（既有OnVillageChanged负责绝对任务观察/刷新）并SOLD；完成失败仅刷新并报错。页面已关闭时结果反馈走既有UIHome.ShowFeedback。

reservation目前仍通过 ExecuteBlacksmith 的既有同步边界接受；M须在业务意图入口拒绝Fight/gather接管时的新购买。跨来源购买价格冻结在订单；最终只使用该本人钱包，不拿玩家/税余额垫付。原Sell对旧装备回架逻辑完整沿用。

## 证据与限制

参考原作与框架已读范围见上一级CONTRACT-REVIEW/source-hashes。此次只对两个原Blacksmith文件做隔离补丁；base与modified SHA256在BASE-HASHES及OUTPUT-HASHES。git apply --check成功不等于C#编译、代码/架构检查或实际流程验收；因未写正式文件/操作Unity，这些由M合入冻结后执行，R独立复验。
