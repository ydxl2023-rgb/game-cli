# 医院救援与 NPC 投信

任务按 propTask.xlsx 的 TaskChapter.TaskIDs 推进。新增救援流程时使用独立任务编号和未占用的 letterId。1、5 为当前任务邮件，2 到 4 是经营邮件。CollectMail 的 mailType 设为 Task 时，收信后等待玩家点击「开始任务」，由任务回执推进并自动导航。普通通知不设置该字段，沿用收信自动完成流程。

| 环节 | 第一章示例 | 配置 |
| --- | --- | --- |
| 救援 | 59005 | dialogue 按顺序填写 speaker 和 text。点击最后一页才开始原有救援计时 |
| 修复前拾木 | 59031 | CollectRepairWood 的 Target 同时定义全村修复木材费用，旧档按 skipIf 跳过 |
| 入院 | 59027 | AdmitGuest 的 careTaskId 指向末尾的 TreatGuest。入院使用该治疗任务的 entranceX、entranceZ 和 walkSpeed |
| 送信 | 59028 | CollectMail 填写 facilityId、walkSpeed、deliveryRadius 和信件内容。发送人须有可行走的 NPC 站位。省略 deliveryRadius 时沿用直接投箱的剧情信 |
| 采药 | 59029 | GatherHerb 用 pickupX、pickupZ 放置宁神花，进入 pickupRadius 自动采集。服务端按花的位置校验，Rewards 发放宁神花 77001 |
| 制药 | 59030 | BrewMedicine 的 autoDeliver 使村长靠近医师时直接交花，costs 消耗一株花，Rewards 发放微效药剂 77101 |
| 出院 | 59009 | TreatGuest 等待医师返回，治疗结束时服务端在同一事务中检查药剂、扣除并结算一次 |
| 招募 | 59006 | ReceiveFreeHero 以 careTaskId 的完成回执为前置。招募成功后按 raidGroupId 触发一波袭击，省略该字段则不触发 |

送信、采药、制药和治疗通过 admissionTaskId 指向入院任务。已出院的旧存档通过新增任务的 skipIf 跳过这段流程。恢复时，未投递的信从 NPC 站位重新出发，已投递的信以村庄信箱中的记录为准。行走进度不写入存档。

## 验收

1. 在救援对话停留，确认不计时。点击对话框逐句读完再完成救援。
2. 医院修复后留在医师附近，确认直接交付并弹出求助信。另开隔离存档提前离开，观察医师投箱、返回。村长靠近邮箱后才能收到信。关闭信件不会接取，点击任务栏可以重新读信。确认接取后旧信隐藏按钮。
3. 检查住院超过治疗时长仍不出院。采花和制药各一次，检查花和药剂最终均被消耗，帐篷熄灯，加伦支付十金币。重复结算不再加钱。

实现沿用 UIHome.CreateNpcVisit 的面板、TaskSystem 的任务交互，以及 HomeSystem 的 VillageMail 协议。送信行为由 HomeWorld 按已完成的逻辑步推进，HomeDisplayWorld 播放行走及信封飞行。
