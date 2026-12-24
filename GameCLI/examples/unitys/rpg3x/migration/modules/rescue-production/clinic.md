# 医院救援与 NPC 投信

任务按 propTask.xlsx 的 TaskChapter.TaskIDs 推进。新增救援流程时使用独立任务编号和未占用的 letterId。1、5、6、8、9 为任务邮件，7 为审批邮件，2 到 4 是经营邮件。CollectMail 的 mailType 设为 Task 时，收信后等待玩家点击「开始任务」，由任务回执推进并自动导航。普通通知不设置该字段，沿用收信自动完成流程。

| 环节 | 第一章示例 | 配置 |
| --- | --- | --- |
| 救援 | 59005 | patientX/Z 指定伐木场石拱门中间的伤员坐标，standX/Z 和 standRadius 指定靠村内的包扎点。移动伤员时同步调整首封信和任务描述。useItemId 对应首封信奖励的绷带 1000022，按 propItem 的 UseSkill 调用技能 30012。移动中断不扣道具，完成后扣一卷。 |
| 救援后对话 | 62018 | FinishTalk 的 speech 先显示感谢气泡，再按 dialogue 顺序播放。读完后进入医院灭火任务 59004 |
| 修复前拾木 | 59031 | CollectRepairWood 的 Target 同时定义全村修复木材费用，旧档按 skipIf 跳过 |
| 通知伤员 | 62020 | FinishTalk 的 guideAfterRepair 指向医院。医师到岗后自动走到 rescueTaskId 的 standX/Z；最后一句读完再进入 AdmitGuest。已入院的存档通过 skipIf 跳过 |
| 入院 | 59027 | AdmitGuest 的 careTaskId 指向末尾的 TreatGuest。伤员自行走到该治疗任务的 entranceX、entranceZ，按 walkSpeed 前进。无需村长陪同 |
| 送信 | 59028 | CollectMail 填写 facilityId、walkSpeed、deliveryRadius 和信件内容。发送人须有可行走的 NPC 站位。省略 deliveryRadius 时沿用直接投箱的剧情信 |
| 采药 | 59029 | GatherHerb 用 pickupX、pickupZ 放置宁神花，进入 pickupRadius 自动俯身采集，duration 配置持续秒数，当前为 2 秒。移动打断后需要重新采集。服务端按花的位置校验，Rewards 发放宁神花 77001 |
| 制药 | 59030 | BrewMedicine 用 deliveryProductId 选中药房配方，村长点击交付材料后交花，costs 消耗一株花，Rewards 发放微效药剂 77101 |
| 出院 | 59009 | TreatGuest 设置 walkOut 后，治疗结束从门口走到医师身边，再由服务端检查药剂、扣除并结算一次 |
| 致谢 | 59032 | FinishTalk 在付费动画结束且村长靠近后展示 dialogue。读完最后一句才推进到招募，旧档按 skipIf 跳过 |
| 招募 | 59006 | ReceiveFreeHero 以 careTaskId 的完成回执为前置。招募时用 patrolX、patrolZ 指定首个巡逻点，speech 在新英雄头顶显示一次。途中遇敌先应战，战后继续前往村口。刷怪由独立守村任务触发 |
| 备柴与点火 | 59021、59022 | 林区只留修医院所需的两块木板。砍够三份木材，点火用两份。 |
| 寻找口粮 | 62027 | 点火后加伦提起旅店地窖里的存粮。 |
| 旅店储粮 | 59003、62001 | 先灭火。helperRecruitId 指定共同伐木的英雄。repairWood 为 12，修好发放 4 份食物和 10 金币。 |
| 食物危机 | 62025 | 旅店修好后加伦投递任务信 9，提醒村长为存粮吃完后做准备。 |
| 播种 | 62026 | SowCrop 引导打水、修田和播种。已有小麦时直接进入守村。生长期由 CONST_HOME_FARM 的 growMinutes 配置。 |
| 守村 | 62019 | DefendVillage 读取 raidGroupId，按 propWorldSpawn 的 3 组刷出一名近战怪。仅本波怪物计入任务，检查点保存归属和胜负，重登不会重复生成 |
| 首单 | 62012、59033、62016、62013、62017 | 顾客投信后亲自砍树，将木材交到废墟旁堆场，等待取货、付款和村长对话 |
| 自动采木 | 62010、59018 | 修复伐木场再招工。62014、62015 暂时移出章节，恢复收银时将两项按顺序加回 TaskIDs |

送信、采药、制药和治疗通过 admissionTaskId 指向入院任务。已出院的旧存档通过新增任务的 skipIf 跳过这段流程。恢复时，未投递的信从 NPC 站位重新出发，已投递的信以村庄信箱中的记录为准。行走进度不写入存档。

## 验收

1. 前往伤员身侧，使用绷带时移动中断，确认绷带还在。重新包扎满 3 秒，确认消耗一卷，先显示感谢气泡再打开手术对话。
2. 医院修复后留在医师附近，确认直接交付并弹出求助信。另开隔离存档提前离开，观察医师投箱、返回。村长靠近邮箱后才能收到信。关闭信件不会接取，点击任务栏可以重新读信。确认接取后旧信隐藏按钮。
3. 检查住院超过治疗时长仍不出院。采花和制药各一次，检查花和药剂最终均被消耗，帐篷熄灯，加伦支付十金币。重复结算不再加钱。

实现沿用 UIHome.CreateNpcVisit 的面板、TaskSystem 的任务交互，以及 HomeSystem 的 VillageMail 协议。送信行为由 HomeWorld 按已完成的逻辑步推进，HomeDisplayWorld 播放行走及信封飞行。

## 复用到另一位伤员

在 propTask.xlsx 中新增独立的任务行，并把编号按顺序写进 TaskChapter.TaskIDs。每个实例使用自己的 rescueTaskId、admissionTaskId、careTaskId 和 recruitTaskId。每封任务信使用独立的 letterId。配置新的角色时，RescueHero 和 ReceiveFreeHero 的 heroConfigId 要一致。

- GatherHerb 的第一项 Rewards 指定采集资源，pickupX、pickupZ 和 pickupRadius 决定拾取位置与半径。BrewMedicine 的 costs 消耗对应材料，产出与 TreatGuest 的 costs 一致。
- TreatGuest 通过 facilityId 选择有医师的设施。用 entranceX、entranceZ、walkSpeed、duration 和 walkOut 设置出入院。Rewards 决定实收物资和付款动画。无奖励时不播放付款。
- FinishTalk 使用 facilityId、rescueTaskId、careTaskId 和 dialogue。每句用 speaker、text 配置。可省略此任务直接进入招募。旧档需要跳过时将 skipIf 指向招募任务。
- ReceiveFreeHero 的 raidGroupId 对应 propWorldEvent 的刷怪组，零或省略时不刷怪。raidMessage 为可选提醒。
- UIHome.prefab 的 deliveries 按资源 ID 绑定 icon 和可选 prefab。作为地面采集物时必须绑定三维预制，作为付款或交付物时绑定图标。未绑定的付款资源仍按表结算，但没有对应飞行图标。

新增同类情节时不在运行时代码里判断具体任务编号、角色名字或金币编号。需要新动作时再扩展条件处理。当前章节使用顺序任务，同一时间只有一位剧情病人。

## 交互前对话和任务路线

付款后的致谢是独立的 FinishTalk 步骤。招募邀请放在 propTask 的 ReceiveFreeHero 参数 dialogue 中。复用时为需要点击的活动配置有序数组，例如 `[{"speaker":"村长","text":"愿意加入巡逻队吗？"},{"speaker":"守卫","text":"我愿意。"}]`。点击交互按钮展示第一句，读完后重新检查当前任务与距离，再走原活动提交和结算流程。不配该字段的招募保持直接办理。

HomeWorld.TryTaskPoint 同时给终点光圈和任务栏前往提供目标，目标格受阻时在交互范围内查找可达位置。邮箱、最近的可拾取木板、采集点、火堆和设施分别从现有配置或场景取点。新建地点型活动应提供对应的位置和交互半径。光圈只在需要走动时显示，进入范围后由现场交互接替。

## 复活后的招募审批

调度规则 2 检查 HasHeroDied(senderRecruitId)、HasHeroRevived(senderRecruitId) 和支线未完成。加伦必须先战死，再从阵亡名单中移除。服务器按 HeroRevived 的 senderRecruitId 核对身份。跨天、村长或其他英雄复活均不能触发。存档升级到 28 时撤回没有战死任务记录的未批准申请，已获批或已完成的进度保留。首次复活插入申请和 followUps 列出的后续任务，由 TaskChapter.TaskIDs 决定执行顺序。完成后返回原任务。旧存档保留已招募的牧师，未领取的医院招募入口移至这条支线。

| 任务 | 规则 |
| --- | --- |
| 62021 | 加伦（招募记录 59006）完成复活后的恢复，再到邮箱投信。途遇村长可当面交付。7 号信使用 Approval，收件进入待批，批准后归入回执。 |
| 62022 | 伊芙按 visitorTaskId 引用 59019 的外观与站位，暂时不参与战斗。她投递 8 号任务信，送达后原路返回医院旁。 |
| 62023 | 接取后前往水井采集一株宁神花，使用 GatherHerb 的持续采集和移动取消规则。 |
| 59019 | 村长在伊芙身边点击任务按钮交付一株宁神花，服务端校验位置和库存后将伊芙加入队伍。 |

验收时分别在待批、已批准和已入队状态重登。检查重复复活不重发、审批不直接发放英雄、交付只扣一次、原主线进度保留。
