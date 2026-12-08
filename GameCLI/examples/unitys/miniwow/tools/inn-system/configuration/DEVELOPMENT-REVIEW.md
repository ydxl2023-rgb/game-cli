# B开发复核与规则探针交接

2026-12-08，仅本系统开发复核；B是实现参与者，不是R独立验收者。未操作Unity/Play，不将源码结论、声明夹具或生成工具检查签作实际运行通过。

已实际审阅`InnEntity.ReadPower/Migrate/Request/Arrive/Advance/CheckService/Craft/AdvanceProduction/SetAutomatic/Cancel`、`HomeVillageInn`事务入口、`InnSystem.StartMeals/UninstallInn/UpdateMeals`及现Explore行动力读取/推进、医院/税/购装/集结占用调用方。使用实际源码并区分原客户端ACK与本产品唯一Snapshot/Commit，没有靠类型清单倒推通过。

确定发现并交M修复的业务缺陷：原自动休息条件对主英雄直接判百分比≤0，而Explore实际按floor(percent×5/100)消费。31级首档15%或51级首档5%用餐后，百分比大于0但实际探索单位仍0，自动恢复停止形成断链。M已按当前Explore同一配置换算可用单位再判耗尽；主英雄百分比真值不改、非主直接用native stamina，低档需多次完整到店/付费/恢复，不能填满或重建dispatch。此项源码修复已复读确认，R仍须在31/51代表输入复验。

自动生产当前实际结构：工作ID/产物/deadline与开关在村庄同一存档；首次排工作后未来3秒才提交，提交时重新核目标和原料，再排下一批；手动先把待制产物填到10时，过期自动工作跳过该产物并按原顺序选下一种，不能多扣发。关页只释放Widget；Start/Uninstall经ResetInnOnlineWork清未提交在线工作而保留开关，不用退出时长追产。上述是当前源码路径的开发复核，真实节拍、并发及退出仍由R实跑。

旧档Migrate仅在inn记录缺失时创建新记录，保留innRestEndTicks原deadline、实际已扣库存/本人币/待收及计数；旧全局crafts只迁到原先唯一产物，完成后mealReceipts防重。付款在第二段RestPoint的ArriveInn中同事务扣本人币/食物、加收入、冻结恢复/截止；完成只恢复唯一行动力/计数并进入Leaving，不再收费。原请求/关页、未到达和表现截止不作为第二经济提交点。

按M明确授权，B已更新正式Editor `MiniwowInnProbe.VerifyRules`及对应私有辅助，删除旧“Rest立即扣费/InnAction.Complete/单一旧deadline完成”的失效断言。它直接使用production Request→ArriveInn(GoingToWait)→AdvanceInn→ArriveInn(GoingToRest)→AdvanceInn截止→Leaving/Complete；到达通知和过期时间是明确规则夹具，不代表真实导航或真实等待。覆盖不足/重复/取消/医院占用、各产物计数、自动目标与手动重叠/缺料补料/停用不追产、迁移deadline及账本/收据、31/51主低档多餐与cap5非主5%/15%均ceil1。finally释放临时实体，并在嵌套finally中恢复原村庄key值/原不存在状态、Save和精确断言，避免清理异常绕过保护。

更新发生在M发出“暂缓Assets写入、准备早期R独占”消息到达之前，已立即告知M/R此时间顺序。此后B停止Assets修改。无InnAction.Complete旧引用、无超过120列代码行的本地文本检查已完成；B没有编译或执行该方法，须M统一编译后冻结、由R独立核验断言和原始结果。旧公共PrepareReplay仍是历史入口，R应沿本次合法输入及自身保护工具，不拿旧历史checkpoint替换用户原档。

收入原流程、原挂点、.5秒提交及两种原金额反馈的实际方法见MECHANISMS；已向A/M提示内页快捷领取不能隐藏世界过程。当前Inn的ReceiveBuildingGold(60017)已实际按collectionReceipts.Count报告，前期“需核观察”的检查建议已随代码集成闭合，不继续当未修缺陷。
