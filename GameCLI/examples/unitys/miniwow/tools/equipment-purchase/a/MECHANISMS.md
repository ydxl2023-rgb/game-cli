# 英雄购买装备：原流程、当前缺口与最小原生制作依据

2026-12-07，A 只读研究交接。M 负责公共实现/存档/Excel/原生制作，R 独立验收。本目录不修改正式 C#/Excel/assets，不操作 Unity、不操作用户档、不执行 Git。用户最新要求是“不得简化原作流程，并补充”；历史首级交付中的即时装备属于当前缺口，不能当作获批产品差异。

## 已读规范与证据边界

已读根、产品、client 三层 AGENTS，miniwow-project 与 runtime-conventions，development-rules、AUTHOR-STYLE、development README/SYSTEMS/FRAMEWORK，Oathx index 及 Actor/Home development、各自独立 acceptance、widget/avatar。依据优先级沿用户最新要求→项目规范→目标实际框架。源码漂移检查原始输出保存在 `development-drift.json`：stale，files559、changed196，退出1；没有刷新基线。此次重读实际原方法及目标调用方，不把索引视为完整审阅。

原作资料位于产品 `research/code-study/managed/decompiled/HotUpdate/Zombie/`，为反编译客户端证据，不是服务器算法或已运行原作。目标位于 `client/Assets/Scripts/Systems/`。本研究未执行编译、视觉或交互验收。

## 原方法／输入／状态／提交 → 已有目标机制 → 必需补全

| 原方法与行号（产品相对路径） | 确切事实 | 目标沿用与补全 |
| --- | --- | --- |
| `UIEquipmentDealView.cs:346 OnClickDealBtn` | 以所选装备实例取 defId/Price，校验 **英雄个人 Gold**；足够才 `DealWithHero`。callback关闭页面；Resting/Healing/Dead 给“稍后自动前往”提示。此刻没有 `SellEquipment`。 | 现 `BlacksmithSystem.OnAction:234` 直接 ExecuteBlacksmith，`BlacksmithEntity.Sell:329` 即扣个人钱包、移库存、装备、累计次数，是缺失世界交易过程的实际断点。应把意图登记与最终提交分开，保留现单聚合事务，不另建钱包。 |
| `ForgeProxy.cs:131 DealWithHero` | `DealingEquipments.Add(meta.id, hero)`，`heroData.dealing=true`，callback，按装备类型找建筑，再发 DealEquipment。`GetEquipBuilding:105`查 Global.EquipBuildingMap。 | 冻结装备**实例ID**、heroId、recipe/建筑和合法价格输入，防止页面后续换选改变已受理对象；不能以“立即装备后补走路”倒置顺序。目标将待购买放既有 HomeVillage 聚合及已有保存流程，M决定最窄持久字段，不复制 Proxy 单例。 |
| `BuildingHero.cs:332 HandleNotification(DealEquipment)`；`BuildingHeroAI.cs:239 GotoBuyEquipment` | 仅匹配英雄接收。正在探索则 `SettleDelayModify`并排 GotoTransfer；继而排 GotoRebirth、GotoTax、GotoBuyEquipment，均参数3.5。`BuildingHeroStateBase.GetPriority`：Transfer9、Rebirth10、Tax20、Buy99、Wait100；已在Rebirth1/Healing2/Rest3/Gather4的动作不会被99打断。 | 现 HomeExploreDispatchRuntime 与 HomeTaxRuntime 已拥有真实角色路线；同一Actor不能同时被两个 Tick重写。购买先让已存在的返回/恢复/交税完成，再取得路线；不为本修复复制全部高级AI/养成。已有真实 Return、恢复、税收继续由原所有者完成。 |
| `BuildingHeroStateBuyEquipment.cs:37 OnEnter` | 找 Point_{targetBuildingID}；存在则依建筑类型显示 GotoBuyEquipmentBubble，再 `hero.MoveTo(point.position, BuyEquipmentProcess, moveSpeedTimes)`。点不存在则隐藏气泡、LogError、结束状态并SelectAction；原代码此分支未明显清Dealing字典，不能据此称“成功”。 | 复用 HomeScene.CalculateActorRoute→ActorEntity.FollowRoute→ActorPhase.Waiting和距离检测。Point_60002须原生序列化绑定；禁止运行时GameObject.Find，不能用玩家建筑入口/碰撞体中心替代柜台。失败不扣费、不装备，实际解除未提交预约并报错。 |
| `BuildingHero.cs:620 MoveTo / :824 UpdateMove / :853 MoveFinish` | 基速3.2，购买倍率 **3.5**→11.2世界单位/秒；倍率≥1.5播run，动画Speed=3.5/1.5；低倍率walk。UpdateMove沿原Nav路径，距离<.15推进点；MoveFinish恢复idle、动画Speed1、moveSpeedTimes1，再回调。 | 目标ActorEntity现基速3.2、FollowRoute无速度参数，SetCarryingResource只处理搬运，不应借它伪装购买加速。最小扩现有移动速度/动作表现接口，恢复时归一；ActorShape已有run常量，当前大多数英雄序列化walkAnimation=walk，须在购买移动状态切run及2.333333动画速率，不能全局改英雄永久跑动。 |
| `BuildingHeroStateBuyEquipment.cs:126 BuyEquipmentProcess` | **真实到达后**立刻FlyGoldAnim；参数moveSpeedTimes设1。通过同timer延迟.5秒，PopupMoneyCom，调用ForgeProxy.SellEquipment(装备实例,hero)，清targetEquipMeta，隐藏购买气泡，排BuyEquipmentWait并结束GotoBuyEquipment。 | 购买状态持有到达后计时，.5秒后交给现HomeVillage唯一聚合原子提交；个人钱包↓Price、铁匠待收↑Price、库存实例移出/旧装备返架、装备归属/次数/任务观察同一提交。点击/受理/走路/第一枚飞币均不能提前发任务完成或收入。 |
| `ForgeProxy.cs:141 SellEquipment / :149 OnSellEquipment` | Sell只发HeroEquipSetHeroRequest；成功response更新heroMeta、移Dealing和CurBuildingStorage，发SellEquipment(hero,equipDef,beforePower,afterPower)。失败不是装备成功；dealing先清。 | 本地已有授权离线事务代服务器回复，保留其经济校验和原子保存。动画是表现，不得凭动画完成直接写UI/伪造交易收据。失败、中断、重启按M的持久购买约定恢复/撤销，保证只提交一次。 |
| `BuildingHeroStateBuyEquipmentWait.cs:12 OnEnter` | timer2秒后FinishState并SelectAction；OnBreak停timer。 | 提交后保留柜台等待2秒，之后才恢复已有正常动作/探索意图。关闭交易页面不等于取消已受理购买。 |
| `BuildingHeroStateBuyEquipment.cs:145 OnBreak / :163 OnExit` | 尚有targetEquipMeta时隐藏bubble、hero.dealing=false、通知BreakHeroBuyEquipmentAction(装备实例)、清meta；StopMove、停timer；OnExit停timer。ForgeProxy:96移Dealing。BuildingHero.OnDispose关闭mountComponents，原飞币每枚OnComplete Dispose。 | 取消/离场只清该购买持有的路线、速度、气泡、延迟和飞币，不动他人税路线。生命周期沿HomeRuntime/UISystem卸载；不能靠全局取消代次、另建加载器或场景重开来规避。 |

原作返回/交税状态队列已明确存在；本地恢复语义须记录为产品适配，不能冒称客户端自动提供持久事务。尤其“.5秒时提交完成但2秒Wait尚未结束”与“还没到柜台”必须区分；不能重启回放经济操作。

## 原坐标、身份及现有资源

`scene-bindings.json`和`scene-bindings.raw.jsonl`由只读脚本从正式Scene展开父链，均未写Unity。场景 `client/Assets/Scenes/Home.unity.meta` GUID **e16c68617223c404ca3f8004f6872337**。

| 对象 | 身份／坐标 | 原来源及用途 |
| --- | --- | --- |
| `RecoveredBuildingScene/RoadPoint/Point_60002` | Transform fileID **2111337437**；GO **2111337436**；world/local(-2.06,35.3,26.14)，祖先TRS均identity；见Home.unity:90080/:90095。 | 原场景提取 `extracted-resources/_unmapped/assets_data_scenes_building_sdc_6c9ebbdb5a4bd3e3c8f4d0cec71c420f/Transform/1023__4a6d1e3d0c19.json`，原PathID1023；prefab对应 `_subassets/Transform/-506803676612680359__c7812f80f33e.json`，坐标逐值一致。它是场景内对象，**没有独立.meta GUID**；引用身份为Scene GUID+fileID。 |
| `RecoveredBuildingScene/BuildingRoot/WeaponStore_60002/Bubble` | Transform **2056243307**；GO2056243306；world(1.81,38.8,27.06)，已有HomeNpcSelection.titleAnchor绑定，Home.unity:86469/:88391。 | `BaseBuildingController.cs:58`实际tipsPoint=obj.Find("Bubble")。复用同Transform，不能用GetTitlePosition已有额外down.5代替原坐标。飞币终点(1.81,37.8,27.06)；金额挂点(1.81,39.3,27.06)。 |
| 英雄TipsPoint | `BuildingHero.cs:518` tipsPoint=导航GameObject.transform，故为英雄脚点，而非头顶HP挂点。 | 飞币起点 actor.position+(0,1,0)，购买意图bubble+(0,2.1,0)，成功后的power/equipbubble+(0,2.4,0)。目标复用既有Hero→Actor映射及ActorEntity权威position。 |

原FUI读取沿 `tools/first-battle/fidelity/exact/decode_ui.py`，结果 `source-ui.json`（5个原组件、原控制器/transition/字体/几何）与 `source-ui-summary.json`。`resource-inventory.json`记录原UI URL、源图、source/padded SHA256、现有正式候选GUID；缺失项不伪称已导入。`inspect_inputs.py`只读原包/正式PNG，写本目录JSON。

| 组件/图 | 原参数及当前可复用项 |
| --- | --- |
| GotoBuyEquipmentBubble `ui://vl61mvdh8vydbk3404` | 67×64；底图shop_bg_8，内部两子项均(19,0)；Type0武器/1防具/2首饰，本修复武器60002只用0。shop_icon_10需按offset(20,12)补为67×64后保持原矩形，不能将裁剪30×40直接拉满。上述原PNG均在extracted-resources/fairygui/Building/images，当前formal哈希匹配清单为空，需M原生导入选中依赖。shop_icon_11/12只需登记来源，不据此新增其他商店。 |
| BuyAnimIcon `ui://vl61mvdhu3wzbk340a` | 父35×35，loader在(-8,-7)、50×50。FlyGoldAnim通过 **TbItem(TbGlobal.CoinsId).Icon**动态赋图。原tbglobal.json:126 CoinsId70001；tbitem70001.Icon=ui://CommonIcon/big_gold，**不是SmallIcon**。正式Common/Icons/big_gold.png GUID **4d0ff2f603df57e43af12d32a30f47b9**匹配原补透明PNG；可复用。 |
| MoneyFloatCom `ui://vl61mvdhkfi2bk33ys` | 112×35；本流程Show(0,Price)，正价显示+Price；gold默认FangZhengLanTing24/#FFD900、黑描边2，autoBoth，四枚small_gold及原`in`(总1.75秒)；源码PopupMoneyCom先等待.1秒才Show并挂building.Bubble+y.5，即到达后约.6秒开始。small_gold正式Common/Icons GUID **0b5bc198875720f45adcf39d238084e5**。原`in`含缩放、位置、透明变化；不得只用一行静态+价代替。 |
| 飞币轨迹（不是clip） | 原FlyGoldAnim timer每.1秒一次共10次，每枚线性t0→1时长.25秒；二次Bezier mid=(start+end)/2+y2；每帧用当前场景相机投影世界点。到达时冻结两端并令英雄朝end方向。不要误复用医院“5枚币”的数量参数。 |
| HeroPowerUpBubble / BuyEquipmentBubble | 成功回复后BuildingHero.ShowBuyEquipmentBubble先显示原HeroPowerUpBubble2秒，按before/afterPower显增/减/不变，再显示装备bubble4秒（默认），内容“这才是像样的装备！”及真实装备图。原材质/几何与controller记录于source-ui；静态文案走产品CommonText。不能用任意+战力数字伪装原作真实数据；从现有战斗属性解析器取得前后值，没变化按原PowerUp0显示。原外观图common_title_22_0/common_title_23暂未找到formal哈希匹配，需原生导入；通用对话底图可复用现Home/Story GUID见inventory。 |
| 字体 | 原StartGame.cs:45/46注册FangZhengLanTing并设默认；:47注册HanYiJingKai。正式Common/Fonts/fangzhenglanting.ttf GUID **abf46940d0d2f24458e1104e0c89f6b3**；hanyijingkai.ttf GUID **f0261b5b4ae2eb4498743adeb8b3e50d**。各label按source-ui.textFormat原值，不统一白色居中Wrap。 |

## 最小原生制作与集成建议（尚未实施）

1. M通过现UnityCLI/AssetDatabase给HomeScene绑定既有柜台Point及建筑Bubble；原节点不移动、不新建替代柜台。路径成功须由原NavMesh真实计算验证，静态坐标存在不等于可达。
2. 在现Blacksmith/HomeWidget资源归属内制作原购买气泡、BuyAnimIcon与MoneyFloat/成功气泡的原生子预制。采用既有UI加载/Metadata/序列化引用、原PNG透明补边和原transition；不手写YAML、生成C#或复制FGUI运行时。纯专属表现随原Blacksmith归档，通用金币引用Common/Icons。
3. 现 `HomeScene.CalculateActorRoute(origin,target)` 实际NavMesh.SamplePosition半径3、与玩家同filter、CalculatePath且PathComplete；`ActorEntity.FollowRoute(Vector3[])`复制corner、Update推进逻辑、Waiting到达；`ActorShape.Refresh`单向读Actor并在状态进入播动画。复用该链。`HomeVillageRuntime.Tick`现dispatch→tax（82/83），购买应在真实前置可用后独占同Hero路线；清理归现Home生命周期。
4. 现UIHomeOpening.Resources已经有原世界投影+Bezier+错峰图标，UIHomeHospitalEntry有协程收入飞币和解绑清理；可复用已核对的原生投影/动画制作方式，不能复用其业务来源、硬套医院5币或开场WaterCost。`HomeScene.ProjectOpeningPoint`实际只是sceneCamera.WorldToScreenPoint，可保留投影机制并用符合职责的窄接口，不新建另一套相机。
5. 目标框架 `client/LocalPackages/com.oathx.core/Runtime/XActionStateMachine.cs:215 SetState`会清旧再Push，同值不自动去重；:232清理调用leave。现ActorShape.Refresh先比较Enum.Equals再切状态，继续保留；离开购买移动恢复速度/动画，解绑释放本次effects。不要为了此次流程引入平行状态机/重复loader或生命周期镜像。
6. 价格和个人钱包/铁匠待收/实际库存/装备属性继续沿已有BlacksmithEntity.Sell与HomeVillageEntity.Commit；新必要时长/速度/气泡文案先产品Excel→正式导表，不散在UI；取消、重复点击、英雄/物件竞争、离场/重启只影响确切购买实例。R至少观察两位英雄、不同钱包/装备价、PendingTax与Return竞争、取消前后.5秒、提交后Wait和重开、不足/路径故障、迟到表现、队列清理与即时Console。

本交接仅形成查证及最小制作建议，不能宣称原生资源已安装、流程已修复或工单通过。自然来源/真实到达/个人钱包守恒和成功后任务观察仍须M实施后由R独立实跑。

## 同轮追加：成功反馈和隔离实现

按M后续明确指令，已在`workspace/Scene`与`workspace/Editor`准备原生表现/制作作者，完整接口与文件清单见INTEGRATION.md。仍未修改正式Unity工程，也未操作共享Editor。

原战力的数据链已进一步核实：`HeroData.cs:117`直接令CombatPower=HeroMeta.combatPower，`HeroProxy.cs:671`同为消息值；`HeroEquipSetHeroResponse`有beforePower/afterPower字段，ForgeProxy将其传给UIHeroPowerUpBubble。全HotUpdate检索CombatPower赋值和HeroCombatPower*消费没有找到本地原公式；TbGlobal字段存在不等于算法已知。目标BlacksmithAttributes只有攻/血/甲基础与装备值，当前fightModel.Power只是配置展示，不是可据此伪造装备后的服务器战力。

M明确采用必要离线差异：保留原2秒反馈阶段和原后续4秒装备bubble，前阶段用明确标攻击/生命/护甲的实际前后属性投影。没有将其相加/取攻击冒称原CombatPower。保留原PowerUp徽章/红底/字体与配色，属性内容扩展为可换行矩形；后续装备气泡保留真实图标、原品质框、Tier/Star和夸赞。当前5配方原tbheroequip均Ordinary0/Tier1/Star1，输入保存在equipment-source.json，未扩其他品质/强化。

成功反馈与购买Wait独立：View.Complete在实际事务成功当次开始2+4秒；Remove只清购买飞币/意图，不清成功反馈；Clear才释放全部。用现已绑定的Hero ActorShape Transform跟随，避免购买Wait2秒结束删掉后续装备bubble。Success动画没有任何钱包/任务提交职责。
