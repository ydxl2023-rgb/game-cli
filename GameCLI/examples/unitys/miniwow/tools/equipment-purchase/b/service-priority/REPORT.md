# 服务动作优先级：原事实、现有映射与最小协调

2026-12-07，B只读复核/隔离patch；正式文件未写、Unity未操作。R独占candidate03，本目录不是对03的直接修复。base/modified只供M审阅合入，hash和patch在同目录。

## 撤回此前泛称

此前把recovery!=Complete一律视为应先完成的“恢复”不准确，现明确撤回。原GetPriority区分：Healing2/Rest3（已进入服务动作）>Transfer9>Tax20>BuyEquipment99/Wait100>GotoHealing970/HealingQueue971>GotoRest1000/RestQueue1001。税/购物可以打断**低优先级走向服务**，不能打断已经开始的高优先级服务。不能以医院优先为由让购物永久等Traveling，也不能反向允许隐身交税/购物。

原GotoHealing.Check为hp<=80%或未完成主任务60104；GotoRest.Check为stamina<=0或主任务60110，不是要求每人必须恢复满才购物。GotoHealing.OnBreak/GotoRest.OnBreak停止其原移动，行为请求依旧可按队列重排。

## 实际提交与粒度边界

目标 `HeroEntity.RequestTreatment`只把持久recovery设Traveling，库存/余额仅为接受前检查，未消费；Home真实到院事件→HospitalSystem.OnPatientArrived→village.BeginHealing→HeroEntity.BeginTreatment才重检库存/个人钱包、扣药/个人钱、增加医院待收、设Healing和deadline。目标InnEntity.Rest在接受时已扣餐/个人钱、增加旅店待收并设deadline，故dining就是已开始服务。

本次最小现有映射采用：Traveling=未付费医院行走，可先被Transfer/Tax/Buy占用；Healing与dining=已有服务，先完成。Idle只表示未发起医院，不等于必须强制治疗；Complete是治疗完成。

**原流程粒度限制必须保留**：原Healing(priority2)状态的OnEnter本身还包括走到HealingPoint后才Request StartUseConsumable，Rest3同样含走到RestPoint。目标没有该末段/队列/服务器ack的独立持久阶段，当前Traveling→扣费Healing无法逐段一一对应。此patch只协调用户指定的现有Traveling/Healing与本批税/购物，不新增AI框架、队列、阶段或虚构“完全还原所有治疗/休息动作”。原ConsumableProxy.StartUseConsumable发送实际request，成功ack更新status、Shops与建筑收益，不能冒称本地BeginHealing等同已知原服务器付费算法。

## 静态可达问题

1. purchase Recall/Tick和Complete wrapper以recovery!=Complete拒绝，低优先Traveling也被放在Buy之前。
2. HomeTaxRuntime没查primary Healing/dining，可在已服务而隐藏模型时继续装Tax路线/交税。
3. HomeVillageRuntime把医院Traveling装路放在tax.Tick之后，可覆盖Tax实际Actor路线，而Tax字典仍保留旧endpoint，形成停滞。医院到达仅查Waiting，还可能把别人的税点/柜台Waiting当真正到院并扣费。

这些是静态可达路径，R正在Q02实测；未取得相应实跑失败录屏前不能称独立验收已复现。

## 最小patch所有权顺序

`service-priority.patch`仅改4个当前03源码副本：

- purchase Recall/Tick和Home Complete wrapper只对primary Healing或dining暂停/拒绝，允许Idle/Traveling进入原Tax→Buy链。已有订单不删除，不赠资、不退费。
- Tax遇primary Healing/dining：仅routes.TryGetValue证实自己仍持有该英雄TaxRoute时停该路线并Remove；没有TaxRoute就完全不碰Actor。不交税、不删pending receipt；服务结束后按真实位置重装Tax。已有税点/receipt/purchase动作身份机制不改。
- HomeVillageRuntime复用唯一traveling字段，仍只表示本场景安装了未付费hospital路线；新增hospitalDestination仅为实际NavMesh末角，不是生命周期镜像。
- purchase.Recall只清理旧购物/更新召回意图后，**dispatch/tax/purchase.Tick安装新路线之前**，若primary有Fight/gather/非Home dispatch/待交税/购物含Wait100，则先停止自己旧hospital路线，traveling=false。下一步dispatch→tax→purchase可接管，医院之后绝不再Stop新owner。
- 高优先工作完成后持久Traveling仍在，从当时Actor位置重装原hospital路线；只在traveling && Waiting且距冻结实际末角<=0.2时发HospitalPatientArrived。普通Waiting不是到院证据。
- RequestTreatment/BeginHealing/Inn付款代码未改；先购物后钱不足仍由原BeginHealing重检拒绝，不能假治疗/退款/重扣已付服务。没有改动正常服务deadline/完成规则。

只有持久Traveling期间为判断更高优先工作读取现有dispatch/pendingTax投影，没有增加每帧全村Snapshot或第二份服务状态。既有traveling在状态离开Traveling后复位，不停止已完成服务的新路线。

## 影响复验

R新候选最少核：

- primary Travel医院途中先出现pendingTax或新购物：先停旧医院，再真税/柜台；期间药/医院收益无变化；工作结束从实际位置恢复走医院，真到末角且重检足够才扣一次。
- primary已Healing或dining途中出现待税/购物：服务照常计时，税和购物无隐藏移动/提交；服务完各自从实际位置恢复。
- primary税点/柜台Waiting且持久Traveling：距离医院末角不符，不能触发治疗。税已有字典被更高服务暂停后恢复，不得旧endpoint挂住。
- 购物后钱不足：医院不假扣、不完成；恢复合法资金/药后按既有意图重检。完整Return/重启保持Traveling或Healing各自原持久语义，已开始服务不重扣。

已通过git apply --check（仅校验未合入）；未在Unity编译/实跑/看Inspector，正式验收仍由R在M新冻结候选执行。source/Excel无新字段要求，正式资产无需此patch改动。
