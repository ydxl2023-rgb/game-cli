# final03 资格与医院竞争独立复核（R3）

2026-12-08，`/root/inn_residual_review`。独立于实现者，仅审已闭合的`20261208-173123-party-ix-q1`三段和`20261208-174715-party-ix-q2/01-hospital`。未调用Unity、未使用computer use、未改正式产品或运行工具。候选final03/6725文件，manifest SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。

本报告签以下限定功能及对应可见过程通过；不签整系统、不替代主R最终用户档恢复及代码规范终签。原资格/health/recovery输入均明确声明边界，不把它们说成自然死亡或治疗来源。源码漂移检查仍stale/559，未刷新；实际复读InnEntity.Request/CheckService/CanVisit、HeroEntity.RequestTreatment/BeginTreatment、HomeVillage.Execute/BeginHealing、HospitalSystem.OnPatientArrived及外部observer具体方法，不以文件索引冒称全源码审阅。

## 锁定入口与12项声明规则

q1/01真实HotelClick首射线命中并accepted，frame505；旅店未打开，Home显示“完成并领取医院修复任务后开放旅店”。源PNG为1080×1920，录像为720×1280缩略，实际点击点(398.7432,1088.151)。前后玩家库存、主及全部个人钱包、收入、crafts/meals、行动力和领取收据一致；任务chapter/tracked/status/save/tasks/available字段不变。UI多出CloseFeedbackClick是正常反馈，不误报状态漂移。

正常返回Login后执行12个外部detached guard，实际调用生产聚合API，逐项数据独立重算：主死/未确认、非主死、拥有但无native行动力消费者（默认满）、未拥有、主满/非主满的请求均拒绝且完整快照相同；到达前死亡/本人不足16<17/未确认均回未付费等候，start/end为0、无餐收据、库存/本人币/收入/行动力不变；锁定及未建拒绝制作和自动开关。typedBefore与typedAfter逐键值精确相同。CreateRulesFixture的1000币等合成值仅限detached负例，不算合法正向业务来源，也不声称这里发生真实导航。

## 实际到达前资格撤销及恢复

q1/02共272个真实世界样本。129持有原声明Home1/5手动访问，实际等候NoFood；真实UI制作一份，鱼48→47、成品0→1。frame302获得GoingToRest，304只声明health=0；frame312真到RestPoint(-19.59,35.1613922,-5.33)重检后回GoingToWait/Busy，317回Waiting/Busy。本人500087、food1、stamina1、餐数及无餐收据保持，未到店收费或死者消费均未发生。

318声明把原health100恢复，319同visit再次获得名额，325真到RestPoint才本人500087→500070、food1→0、旅店收入+17。原4秒deadline到期376进入Leaving，377出店Complete，native行动力1→5、实际反馈gain4，一张原visit收据，主及其他个人钱包不变。恢复health是资格夹具，不是自然治疗；非主health未在Snapshot投影，具体0/100写入由归档SetHealth源码与原始CLI参数证明，投影的经济/行动力/访问在该同帧操作仅时钟变化。

从hungry走入旅店时另发生原收入领取51：玩家金币21371→21422、旧旅店收入51→0且独立collection receipt=51。这不是129补贴；资格拒绝以制作后/领取后reserved基线比较，最终用餐收入为17，不能错误声称hungry到final收入只+17。

## 医院真实行走、付费与已付旅店互斥

q1/03保留原failure：正常制1药、治疗后药0，后续即使声明recovery=Idle，Heal拒绝仍有缺药前提，不能单独归因已付旅店。尾部工具尝试点底层UIInn Close，但实际HospitalSystem.OnPatientArrived正常OpenHospital覆盖上层，等待30秒超时；原错误和Console0保留。该段支持其真实医院→旅店先后账本，但缺药负例及错误关闭方式不签。

q2仅补上述前提和关闭栈，370个真实样本：医院原料50→48，两个真实CraftClick分别1原料→1药，未补药/本人币；Traveling401–432阶段药2和本人499922保持，旅店有food1但Waiting/Busy不收费。433实际医院端点(-26.63,35.1613922,-2.43)才消费药1、本人499922→499872、医院收入50，恢复阶段Healing。465医院疗程结束，health100、recovery Complete后才允许GoingToRest；493实际RestPoint才付17、food1→0、收入17，保持医院收入50分账。

已付旅店期间外部仅声明health50/recoveryIdle以隔离守卫，不改变药、币、食物、deadline或行动力。正常RequestTreatment原始guardInputs为：本人125、Idle、health50、medicine1、gold499855≥price50、hospitalBuilt/ack为true、away=false、innServing=true。实际HeroEntity.RequestTreatment没有满HP拒绝分支；排除了缺药/钱不足/外出/未建/非Idle，剩余已付Inn服务明确阻止治疗。请求false，前后投影除utc/realtime完全一致，原用餐deadline未重设，534完成、535出店，仅一张receipt，主行动力60→100（实际+40），本人总支出50+17，其他钱包不变。最终health50是该明确夹具保留，不误说第二次自然治满。

546先关闭真实顶层UIHomeHospital，548再关闭UIInn；两个原生pointer accepted、首hit均CloseClick，页面观察归零，回Home acceptsInput=true。录像实际可见医院制作、世界移动、Inn制作后Hospital自动盖到上层、最后Hospital→Inn→Home两个关闭转场。医院支付与Inn付款准确时序、物理端点和0重复经济由原实体互证，不从缩略图估精确帧。

## 证据方法与边界

逐大小/SHA验证1544份原始录制文件：q1锁定167/164帧、资格290/287帧、医院711/708帧，q2医院376/373帧。沿既有encode_capture按真实frames.tsv做VFR编码，仅垂直翻转；源帧未改。analyze-video先scan阅读7张时间轴图与索引，再对锁定7.4–9.95秒、资格20–29.3秒、q2交接18.2–23.5秒和关闭32.8–35.05秒inspect，4张聚合图；未提取完整视频帧，另读已存在锁定原生PNG核清文案。

独立审计脚本/数据在各闭段`media-r3/`；索引为[FINAL03-QUALIFICATION-HOSPITAL-R3-INDEX.json](FINAL03-QUALIFICATION-HOSPITAL-R3-INDEX.json)，包含原始manifest、派生视频/图集/索引及哈希。q1和q2的最终full native7/typed恢复由主R保留完整finally原件；本报告不把单段ReturnLogin或历史恢复当成本次完整签字。正向治疗意图走现有HomeVillageAction.Heal聚合接口，实际世界医院入口和制作/关闭走真实UI；不发明不存在的治疗按钮或直接强制到达/付款。

## 50%恢复与整数向上取整补差

另审已闭合`20261208-175505-party-ix-natural`：历史构造名含natural，本次实际仅`run_recovery50.py`必要短scope，不是再次全自然循环。21级和初始Home/访问/行动力为声明边界；原钱包、鱼、已有dispatch其余字段及seed不改，不冒称自然升到21级。

独立245样本审账通过：两次真实材料指针各消耗一条鱼、产物+1，鱼48→46、crafts+2、meals+2；主英雄和129分别真实到RestPoint，每人付原等级加成最终27，主499922→499895、129500087→500060，其他个人钱包不变。第一份由129先到消费，主英雄到达时真实NoFood回等候；第二次实际制作再唤醒主英雄，没有按最初名额预留食物或擅自FIFO。

两餐冻结的recoveryPercent均50，原deadline差均20000000 ticks=2秒，完成收据只在deadline后增加。主英雄原60%最终100%、recoveredPower40/cap100，准确封顶；129原1/5最终4/5、recoveredPower3/cap5，验证批准的Ceil(5×50%)=3。129 dispatch除stamina外所有字段精确相同，包括dispatchId、seed、sequence和所有路线/时间字段；没有删除重建补满。原51收入另经真实领取使玩家金币+51、唯一collection receipt51，最终旅店收入54，未混成本人支付来源。

原始266文件/263帧哈希全部一致；review视频31.48秒/720×1280。先scan两张聚合时间轴，再inspect21.8–31.4秒一张聚合图，0完整帧。可见129与主英雄分别入房、2秒条及原恢复反馈，页面价格27可读，关页回Home。精确百分比、上限、实际gain和付款由账本互证，不从缩略字幕猜数值。

最终R3索引覆盖1810原始录制文件、9张scan和5张inspect聚合图，未提取完整视频帧。50%只签本机制与上述身份/来源；整系统签收及用户原档终签仍归主R整体验收。
