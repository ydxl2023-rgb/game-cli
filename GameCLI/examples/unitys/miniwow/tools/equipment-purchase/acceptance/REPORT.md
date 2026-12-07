# 铁匠原作购买流程独立验收

2026-12-07，R独立验收。候选04：6373文件，manifest SHA256 `bc8b2ebaa92f93acd8c2ca9764b6892fb23bd4a928d7924449dda7a7ae458d9c`。本报告替代旧即时销售对“原购买流程”的结论；历史副本、税金和唯一新档六章证据按精确依赖保留。本轮没有重开六章、重复首三章专项、改任务数据库、修改产品实现或Git提交/推送/发布。

**最终状态：本批“铁匠原作购买流程及声明范围回归”独立验收通过，overallAccepted=true；当前无未处理确认产品缺陷。** 这是当前购买流程范围，不是equipment04真新档六章或全医院系统签收。各runner的`productAcceptancePassed=false`是它们只执行声明范围的约束；此总体判定合并真实字段/账本、代码与方法复核、媒体、精确复用、清理和用户档恢复，不单凭自动断言。机器总表见RUN-INDEX.json。

## 有效真实链与最终差异复验

输入来自本轮最新用户保护档副本，原chapter4-4：货架已有法杖110004实例1，139/133本人钱包均500072，铜18、微光20。每批开始均检查真实Stopped及完整native七项与本轮保护源一致；任何不一致应重新捕获，不将本目录固定为未来用户档恢复源。测试链与原用户档分离，未赠币/补材料/选seed/重置招募。

| 范围 | 实际输入及关键结果 | 原始运行及复用条件 |
| --- | --- | --- |
| 139原4-4 | 110004实例1、Actor10；真实到达frame692，715提交，原owner时钟0.5024278；500072→499959；原2秒动作/2+4秒反馈自然退役，427样本 | 104831，候选01；经济、原资源/路线挂点的有效范围保留，01原速度和多余modal不签 |
| 133原4-5 | 精确承接139真实检查点；原UI制造110003实例2；frame857到达/881提交，0.5265583；500072→499959；手领60434/60435，进入chapter5/tracked60437 | 105504，候选01；与139共两笔独立实际路径/实例，不把旧速度冒称最终原速度 |
| 取消A后真实新B | 原UI部署取消133/实例2，未成交经济不变；新purchaseId真实到柜台，0.513608原子成交113；无额外阻挡成功modal，三行属性完整；350帧及原表现自然清理 | 110928，候选02；成交后重启原工具失败保留，精确提交档由122616补齐；不重卖 |
| 原到达0.5秒内取消 | 实际到达后0.1056758正常Return，完整Stop/Play无旧订单、未扣钱；真实91移动帧11.2/run2.33333325，到达idle/1 | 112440，候选03；03→04 Actor、UI、资源、取消部分精确未改，四Home服务改动由04复验 |
| 自然Returning→Tax→Buy | 保留同dispatchId和真实Transfer终点，32帧9.6/run2；税51帧11.2/run2.333，购75帧同倍率；frame1120税0.51269263、1121才柜台路线 | 112934，声明待税/返程输入，非自然新收入；独立motion/queue audit |
| 中断探索Recalling→Tax→Buy | 未完成事件不计数、不扣能；原出口恢复一次，真实37帧11.2/run2.333到原Transfer；frame729税0.503258169，730柜台 | 113401，声明Executing边界；真实原调用链/路线，不称完整自然探索来源 |
| 已付费用餐优先 | 原UI实际付17并消耗餐食1；明确aggregate竞争预约125/斧110001实例2；101真实用餐帧无税/购；1470服务结束→1498同收据税0.506474257→1621柜台0.5106143；本人499916→499786，原2秒动作及2+4反馈释放 | 115619，候选04；独立rest账本审计；声明90/72/18待税条目，非自然税收入证明 |
| 普通Tax被新购重进 | 普通280移动帧3.2/walk1；原税钟>0.3时原UI新订单；frame1347新钟false/0且仅一次重进、首实际到达0；1371税0.5197858→1372柜台，随后83帧11.2/run2.333 | 120317，候选04；原renderer标志只隐藏一帧，不用来签持续隐藏运动 |
| 未付费医院让Tax/Buy | 原UI真实制造斧与药；既有NavigateHospital意图和声明Traveling/health20/待税输入；税frame262→购370→真实医院末角(-26.63,35.1613922,-2.43)979才扣药1/本人50；原5秒疗程恢复100HP | 120854，候选04；独立hospital audit。医院待收+50与铁匠+113分账；不是指针直接走医院的声明 |
| 不足、缺视图、已成交重启 | 139本人112<113原UI拒绝；正常Destroy本测试实例购买view后预约失败且经济不变，整场景重载恢复；精确02真实提交档完整Stop/Play保持一次、无临时订单 | 121849/122138/122616，候选04；不制造正向成交，不反复卖139/133 |
| 原显示开关/真实订单竞争 | 139原UI预约实例1，48真实帧仅Visual子树隐藏，Actor/Shape同步移动17.3703距离；frame942恢复实际位置；同人同件/他人同件/同人另一真实新造件均Busy92130116；A取消后B不同ID，旧A Complete30613/Mark=false/Cancel=false，在B实际装路后再次拒绝；正常Return取消B，无成交 | 124957，候选04；109真实Home样本，独立display/order audit。price−1与无货架为真实CompletePurchase对detached候选的负例，不冒称活档中途改钱/移货 |

目录全名、输入/trace/账本/Console/候选/恢复SHA见RUN-INDEX.json。独立旧兼容复核详见legacy-review/REPORT.md；独立媒体按analyze-video完成scan→必要inspect，见media-review/REPORT.md与INDEX.json。

## 原账本、自然来源与声明边界

| 账本 | 原顺序两笔前 | 实际变化 | 两笔后 |
| --- | ---: | --- | ---: |
| 玩家金币70001 | 19929 | 火枪制造−67，两任务各手领+10 | 19882 |
| 铜76001/微光76002 | 18/20 | 火枪原制造−12/−5，已有法杖复用 | 6/15 |
| 139/133本人钱包 | 各500072 | 各柜台成交−113 | 各499959 |
| 铁匠待收 | 0 | 两笔各+113 | 226 |
| 税余额、收据与领取记录 | 原完整值 | 本两笔原顺序购装均不变 | 逐值相同 |

500072是本次用户保护源原有资金，不在本轮重新认证为自然副本所得。税点竞争使用明示当前档派生条目或既有收据的未交边界；90=72+18、个人净收入不再发、税只入余额不自动领取。Hospital50、Inn17、铁匠113各自独立，本人付款不从玩家金币代付。所有声明夹具只验证竞争/取整/取消/重启；未拼接为自然新档章节通过。

本轮自然实际位置只到chapter5入口，用户原档仍恢复原4-4。历史dungeon-tax candidate05唯一真新档连续前六章及MW-028/029/031的既有独立事实保留原报告，不把它改称本轮candidate04新档实跑，也不重标工单done。

## 原作依据与必要目标差异

实际原方法是ForgeProxy.DealWithHero只预约；BuildingHeroAI.GotoBuyEquipment先按适用状态Transfer/Rebirth/Tax，再Point_60002；BuyEquipmentProcess抵达立即原10币/0.1间隔、0.25Bezier，抵达0.5秒才Sell；原金额稍后动画，BuyEquipmentWait2秒，成功属性2秒后装备泡4秒。原BuildingHero基速3.2，3.5倍率=11.2、run时间倍率3.5/1.5，自然返回3=9.6/run2，停止idle/1。原ShowHeroModel只开关heroModel子树，不是禁用整个逻辑Actor。

目标沿用ActorEntity唯一推进、ActorShape投影、HomeScene原NavMesh/Point/tips、Explore/Tax现有owner和HomeVillage唯一Snapshot/Commit。订单只保存在BlacksmithEntity运行时orders；提交重检具体purchaseId/实例/本人余额/税/服务/返程，再一次落盘；原存档没有第二钱包或购买订单。税、购买、医院仅保留自己的临时路线，不额外造取消代次、loader或AI框架。精确方法/重载/卸载review见MECHANISMS.md、IMPLEMENTATION-REVIEW.md及legacy独立报告。

离线没有原服务器beforePower/afterPower权威算法，所以显示实际攻/血/甲前后值，不伪造CombatPower。原客户端未成交临时预约会话退役丢弃，已落盘保留一次；旧装备回架沿已有行为。原探索延迟服务端报告缺失仅保留已真实提交事件，不为打断制造收益。医院仍是现有Traveling/Healing两阶段，未补原全治疗队列/末段行走AI；已付费Healing的优先级代码审读与实际疗程有证，未声明额外新收据在Healing中插入的动态专项。

development源码漂移仍stale，559文件/196变化，原输出保留、未刷新；库存与hash检查不冒称全源码逐行审阅。目标XEntity生命周期、RemoveEntity不自动Destroy、Newtonsoft13.0.2实际重载、Spine三个真实时钟乘法均有方法核对。

## 媒体、尺寸与静态检查范围

12视频经原raw-manifest逐帧SHA和真实frames.tsv核验后VFR编码，先scan并读全聚合图/索引，再必要inspect。最后124957全片5.68秒：确认关闭后world前往泡移动，约4.9秒Return至登录，无成功反馈；泡不证明人物隐藏或Actor/Shape继续，后者由109帧trace独立审计。Rest页面遮挡world、Hospital镜头只见局部，税/柜台精确次序依实际owner与账本；不从气泡或剪片反推。部分视频源720×1280，不能冒称原1080像素测量。

123534原生1080×1920/2400各full与**声明模拟安全边距**真实Forge/Close指针；2160/2340静态快几何。六PNG的原模板三行96→187、480→802、40→40完整，preferredHeight在rect内且screen bounds完整。字幕夹具使用真实已售反馈文本，不重卖，不签其2秒寿命。safe文件只记录normalized anchors，不是物理设备Screen.safeArea；该run未逐尺寸采CanvasScaler。实际完整1080链与本批静态Canvas配置分开留证，不能由PNG倒推Scaler。124957实际`actual-current-native-canvas-configuration.json`记录Screen1080×1920和7个CanvasScaler（含PlayerInputCanvas）均reference1080×1920/MatchWidthOrHeight/match0，只证明该时点，不倒签123534每尺寸Scaler。

M移交的code检查172份、architecture221份/11系统、Unity编译与Console0分别保留，R查阅其原输出；实现者人工review与R实际字段/账本/媒体review分开。无全量Inspector目视、Player构建或服务器算法覆盖声明。Home/Actor通用模板无关业务项不适用。

## 缺陷修复、工具失败与恢复纪律

确认产品缺陷均已退回M集中修复：01额外成功modal/属性右裁；02原实际运动基速错误；03已付费Rest仍继续交税。04实际服务竞争复验通过。01/02不是完整候选通过，03失败证据不删除。

工具限制原样保留：01 TaskClick被成功modal挡住，未重复销售；02重启EnterClick过早被射线拒绝，提交档精确续验；03运行时追加外部Python使traceback行文字被linecache读取新版，加载执行未变，后续已封存source-at-start；122908默认JSON的Unicode转义不被CLI参数解析接受，未运行几何，123534用literal UTF-8后通过；120317renderer-only probe只有一帧隐藏；124121域切换token/截图超时在业务前失败且恢复，124957域繁忙时保留token失败但只读恢复成功后首次执行业务；computer-use的`@oai/sky`缺失，两次import未操作任何UI；独立display离线审计首版未处理Return后null owner而报TypeError，补正确空owner判定后重审原字节通过，没有重跑业务。失败不计产品通过，也不反复发不确定业务意图。

唯一原用户恢复源：`client/Library/GameCLI/EquipmentPurchase/20261207-current-user-protected/typed-after-normal-return.json`，SHA256 `4d6970b59c764502f40cf801b8fc9301103560e8d5f1ffe9319ed65cdad5d8bc`；双备份归档SHA256 `2163ae35b50137620849975f098988a4ed6362c03388fae2cac35f858becf8e5`。开始前真实namespace守卫确保仍是此最新状态；历史1321/0857/184623不参与恢复。

每次正常Return→Runtime0/Login→安全停用/缓存与typed恢复→Stop→完整native七项逐值相等、生产JSON原字节及无活动MW024 backup。R最后独立只读核验于2026-12-07T04:56:53Z：CLI actual Stopped/unpaused、完整native七项逐值等于本轮protected stopped source、双备份hash均2163…、无活动backup、候选6373逐文件匹配且manifest不变；见FINAL-STATE.json和FINAL-NATIVE-NAMESPACE.json。17个保留运行的恢复均重新逐值核对同一源；M自己的终检另保留，不拿M记录代替R此原始证据。
