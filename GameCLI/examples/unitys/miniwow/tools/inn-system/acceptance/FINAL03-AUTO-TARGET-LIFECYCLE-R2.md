# final03 自动目标与退出生命周期独立复核（R2）

已关闭06-auto-target、07-auto-lifecycle，候选manifestSHA `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。功能通过所列范围；不签整系统或批末原档恢复。R2只读原件，无Unity/computer use，无产品/活动工具/存档写入。

06原trace1497样本/169.5093秒：level51及未来材料/初始产品是明确声明夹具，不称自然获得。真实自动工作按77111→77112→77113→77114→77115→77116原顺序补货，49个唯一workId、49批自动+1批原生手动=50次制作；各次真实对应原料−1/该产物crafts+1。最终六产品各10，第一档原料48→38/制作10，其他五档各12→4/制作8。没有把global innCrafts重复当每种产物次数。

自动期间frame229/230两名真实消费者零秒餐各本人付42、食物−1并完成恢复1/5，工作仍有同一owner；故第一档初始2+制作10−实际食用2=10。frame435真实手动射线accepted，库存8→9/原料40→39/global crafts+1；原自动workId与deadline均保持，随后仅正常自动补至10，没有手动清掉他人工作或重复扣发。每个原料/产物按完整前后库存、逐产品计数与实际两餐消费守恒。

每批自动产出均不早于其真实workEndTicks；相邻实际work deadline间隔最小3.0072007秒、最大3.5483544秒，符合三秒工作加正常帧调度延迟。独立观察快照的输出UTC差会因上一笔迟采出现2.647秒，不能把采样差错当提前产出；对deadline逐工作核对才是判断依据。这里没有改变clock/timescale或合成完成事件。

关页frame198后，原页重新打开frame234之前，frame223已真实自动产出，证明关页继续。达到六档10且work清空后，automatic仍开启5.7039秒未额外生产；之后原生关闭，最终false/无工作。缺料暂停/真实补料继续属于有效未变final02证据的对应范围，本段材料足够，不冒签一次新的缺料测试。

07正常ReturnLogin退出时持久automatic=true、workId=null/workEndTicks0、innCrafts3，旧在途未产出。完整Stop/Play重启、Login前外部只读trace已挂：229样本中frame80首Home存在且无work，frame82首次在线新工作，crafts仍3/库存与退出存档逐值相同。旧work `a64a58c9cef44dd18d5734c5b1321686`、deadline639323165466043290；新work `38adf6c6aeb64d8f859e5b2ea1d1febf`、deadline639323166949927086。首次新在线样本UTC639323166922533904，已经越过旧deadline145.649秒，仍没有补产。

首新产出frame121/UTC639323166952600838，晚于新deadline，crafts3→4，真实鱼−1/产品+1。首次业务查询的迟读没有被误当启动点。随后正常独立停用Inn：frame128无work且开关仍true，39个样本/4.6938秒crafts4不变；重新附加frame167先建新工作、crafts仍4，frame199才在新deadline之后产出。最终原生关自动，false/无工作。此退出不追产规则与已付费服务按原deadline结算分别验收，不互相替代。

媒体1974原文件逐大小/哈希核（1680+80+205实际帧，共1965），保留3条真实时序vflip审阅视频。先scan6时间轴聚合图+索引，再inspect手动/自动交界34–41.2秒及重启后原生开关19.8–22.44秒，共8图，未抽完整帧。实见六档列表、自动开关、关闭/重新打开、原料飞行/库存更新及真实Login退出/重启；精确三秒与经济守恒取原work/deadline/库存互证，不从压缩图猜数。

独立脚本/数据：本run `media-r2/audit-closed06-07.py`、`closed06-07-data-audit-r2.json`。媒体索引`CLOSED06-07-INDEX-R2.json` SHA `5f2308744a650b890a9239c998888fb79364cedfb7de251516c8c099fc2ad1b3`。当前批仍运行，本报告的ReturnLogin不是用户原档精确恢复签字；最终须R批末finally完整恢复并逐值核对。
