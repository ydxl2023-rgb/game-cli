# 医院 MW-065 原机制与实施对应

2026-12-09；研究起点 HEAD `2dff1db267cb2ac656acf1f73d04632cfff99708`。本文是实际定点源码/配置审阅与实施契约，不是独立运行验收。开发和验收以 [完整计划](../development-tasks/NEXT-HOSPITAL-SYSTEM-PLAN.md)、本次用户原指令及最新实际源码为准；旅店、医院历史首级报告按其范围保留，不能作为本次全部通过。

当前实施已按candidate09完成，独立功能/原过程与UI/规范三签及48/48结论见[最终验收](acceptance/FINAL-ACCEPTANCE-R.md)，工单和原档收口见[交付记录](DELIVERY.md)。下文各早期候选叙述保留其当时状态，不覆盖最终结论；未刷新stale来源基线，也未声称全来源逐行审阅。

## 已读范围与证据性质

原反编译根：`research/code-study/managed/decompiled/HotUpdate/Zombie/`。本轮逐方法读取 `BuildingHeroAI`、`BuildingHeroStateGotoHealing`、`BuildingHeroStateHealingQueue`、`BuildingHeroStateHealing`、`BuildingHeroStateBase`、`ConsumableProxy` 全文；`BuildingHero.HandleNotification/OnInitialize/OnDispose`、`BaseBuildingController.GetExecuteHeroOffsetPos`、`HeroData.UpdateHp/UpdateStamina`、`HeroProxy.GroupQuickRecover/OnDeployHero` 的消费及释放分支。另核原治疗/复活状态差别。UI 的完整组件与资源补充由 [UI机制](UI-MECHANISMS.md) 维护。未运行原作，没有原服务端经济、HP恢复或生产公式源码。

development 漂移检查仍 `stale`，559项索引；没有直接刷新哈希。已实际核对 development `ShopEntity.SelectProduct/ConfirmPurchase/CancelPurchase`、`ShopSystem.OnActive/Refresh/ConfirmPurchase/OnDetive`、`UIShop.Invalidate/OpenPage/CancelLoad/Unref` 及目标包的 `UISystem.OpenWidget<T>(Action<T>, Transform)`、`LoadAsyncWidget` 泛型和Type重载、`CloseWidget(Type[], Action, bool)`/`CloseWidget(Type, Action, bool)`、`XEntityManager.Startup/CreateEntity/AddEntity/QueryEntity/TryGetEntity/DestroyEntity/Shutdown`、`Initialize`、`XEntity.Destroy`、`XCoroutine.Run/StopCoroutine`、`XPluginUtility.FireEvent/PostEvent`。索引不是全源码逐行审阅。

## 原方法 → 输入/状态/提交 → 目标机制及差异

| 原实际方法和调用 | 输入、状态及提交 | 目标沿用和必要差异 |
| --- | --- | --- |
| `BuildingHeroAI.SelectAction/Healing`；`BuildingHero.HeroFinishExplore` → `ExploreComeback` | 真正退出探索后恢复世界英雄，先传送点返程，再排复活/税/售物/恢复/后续探索。派遣状态只决定后续是否继续探索。 | 沿现 Explore/Home Actor/NavMesh 与逐英雄所有权；医院不得制造探索收益/伤害、重建派遣或抢先实现狩猎。 |
| `BuildingHeroStateGotoHealing.Check/OnEnter/OnBreak` | `hp/maxHP ≤ .8`，当前未完成任务60104是例外；普通英雄先向 HealingWaitPoint+半径2随机偏移行走；Break停止移动。`Group≥0`可直接切Healing。 | 沿真实等待点与到达，不把部署槽等同原临时Group，不把60104例外推广给所有英雄。取消只清自己当前路线。 |
| `BuildingHeroStateHealingQueue.OnEnter/OnBreak/OnExit` | 医院不存在/未建、满员、缺库存、本人金币不足分别保留反馈；可用时进入Healing。Break和Exit取消Chat。 | Hospital规则给类型化waitReason，Home投影原ChatCom；无FIFO证据，不保证先进先出。 |
| `BuildingHero.HandleNotification` 的 `HeroFinishUseConsumable/ConsumableNumChanged/HeroGoldChange` | 服务结束、成品库存改变唤醒等待者；本人钱包变化只唤醒自己；通过force同优先级重入重新检查。 | 在既有更新/事务通知重检资格、容量、成品和个人余额；可见反馈和真实唤醒都验，不只轮询数字。 |
| `BuildingHeroStateHealing.OnEnter/OnBreak` | 先IncreaseShopPeopleNum，走HealingPoint；到点重新查库存和价，再StartUseConsumable；失败ReduceShopPeopleNum并回GotoHealing。Break停止移动。 | 将预留和已付款分开；未到不扣费，失败释放预留。实际Home附属routeOwner+visit/hero/phase验证到达，Snapshot/Commit替代未知服务端ACK。 |
| `ConsumableProxy.StartUseConsumable/OnStartUseConsumable` | buildingId+heroId拒重复消费者；ACK更新英雄status、Shops、StartTime/EndTime、timerSignal并发开始通知，建筑收入加ack.addGold。 | 身份、药、本人最终价、收入、冻结恢复比例和deadline同一村庄候选Commit；不新建健康、库存或钱包。输入重检不能只靠按钮禁用。 |
| `ConsumableProxy.GetGoodPrice/CheckGoodsNumAndPrice` | 显示最终价 `Mathf.RoundToInt(base×(1+PricePct/100f))`；原选择遍历Goods，找到库存及本人基础价足够即停。 | 沿原Goods顺序；支付必须复核实际最终价，不能利用原预检基础价缺口透支。价格不从玩家修复资金扣。 |
| `ConsumableProxy.GetGoodUseTime/GetGoodUseValue` | 基础物品Time−CutCdSec；ResponseEffect按当前商品数量尾对齐。六档时原最旧项索引−1。 | 保留零秒；1～5档尾对齐；六档按用户2026-12-09批准5/5/15/50/80/100，保留原负索引来源和批准差异。 |
| `ConsumableProxy.AfterRequestData/FinishUseConsumable/OnFinishUseConsumable` | 登录恢复status=Healing/Resting的已部署消费者和原时间；到期请求结束，ACK移除消费者/容量，更新hp与stamina并通知实际差值。 | 已付deadline重登/卸载后继续，收据防重复；HP只按医院AddHeroHp更新。ACK同时携带stamina不证明医院有固定行动力恢复，医院不能复制旅店效果。 |
| `ConsumableProxy.OnFinishUseConsumable(List<HeroExtendMeta>)/OnDispose/OnDeployHero` | 快速恢复ACK对应HeroExtendMeta，停原timer、减名额、移除对应人；Dispose停所有计时；未部署者释放本地消费者。 | 本轮保留当前已批准的占用/取消契约；不新增原服务端快速恢复业务。页面关闭只清显示；真实系统/会话关闭清未提交工作和路由，已付deadline保留。 |
| `BuildingHero.HeroStartUseConsumable/HeroFinishUseConsumable` | 医院开始Warp到InHealingPoint+半径1.5随机偏移、建Healing行为泡；完成先开HP MoneyFloat，再Warp到HealingPoint+医院原offset、Finish Healing、SelectAction、清行为泡。旅店使用隐藏/显示分支不同。 | 医院三点/出院顺序独立还原；模型隐藏按本产品既有要求由Home原绑定投影，不能把旅店点位或stamina图标当医院。独立恢复浮字不阻塞后续探索或随新visit截断。 |
| `BaseBuildingController.GetExecuteHeroOffsetPos` Hospital分支 | 15位置序列，x=(index%3−2)×.5+rand(−.1,.1)，z=−floor(index/3)×.5+rand(−.2,.2)，再绕Y轴45°旋转。 | HomeScene原点上计算值，保留区别于旅店正z、不旋转的偏移。 |
| `BuildingHeroStateBase.GetPriority/BuildingHeroAI.CheckNextAction` | 小值高优先：Rebirth1、Healing2、Rest3、Gather4、Transfer9、GotoRebirth10、Tax20、Buy99、BuyWait100、GotoHealing970、HealingQueue971、GotoGather980、Rest1000/1001、Explore1010；force允许同优先覆盖但仍检查CanBreak。 | 沿现各拥有者协同。治疗预留末段/付费高于税购装，等待路线较低；失效旧路线在新动作安装前清理，不建第二AI。保留柜台0.5秒成交、2秒动作及独立反馈。 |
| `BuildingHeroStateGotoRebirth/Rebirth` | IsDead独立路径，GraveyardPoint到达后EnterGraveyard；不是医院治疗。 | 医院拒绝死亡资格；本轮不签复活/死亡狩猎链。 |
| `ConsumableProxy.CraftConsumable` | 请求只有buildingId/itemId；成功回调后客户端3秒生产进度与0.5秒飞料。 | 1原料→1药即时提交是既有批准本地规则，表现不再扣发。自动每3秒一批、每种10、顺序/暂停/关页/退出政策来自本轮明确批准，不伪称服务器源码。 |

## 健康与效果契约

目标主英雄现有 `HomeVillageSave.healthPercent` 是整数百分比，容量100；非主由Hero提供唯一 `recruit.health[heroId]` 同单位。本轮治疗只增加获药的恢复百分比并封顶100，记录真实增量；钱包仍沿现主heroGold/非主gold所有者，不复制账本。0是非存活资格，不能作为医院复活输入。不能把低健康意图一概变成强制回满。

原HeroData是 `long hp` 与属性Health上限，客户端以 `(float)hp / max` 比较门槛；当前百分比保存不能无损表达任意战斗HP。未来战斗接入须明确HP→百分比的舍入/损失和返回边界，或由Hero迁移到唯一更精确值；医院不得自建第二HP真值，尤其不能静默使用旅店stamina的Ceil算法。原UpdateHp的timestamp是服务端同步顺序保护，当前离线单事务不能照搬成无消费者版本跟踪。

## 全等级数据与正式导出差距

本节保留开工时的差距记录。**当前正式源表/导出已完成150条医院六档修正、自动字段、原料来源/阶/品质和缺失地区条件文案补齐**；实际200级/1050商品校验见下文及独立R3报告。以下“待修/需要加入”不是当前未实施列表，完整运行结论由最终独立矩阵取代。

直接读取原 `tbbuildinglevel.json/tbitem.json/tbglobal.json` 与当前正式 `Assets/Data/Jsons/Excels/HomeBuilding*Config.bytes`，不是根据目录条目推断：医院已导入200 Level、1050 Goods，全部CostEffect、Capacity=3、BuildSeconds=0；原Goods数在1/11/21/31/41/51级分别到1/2/3/4/5/6，51～200有150条最旧药恢复−1待本轮批准修正。77101～77106全为AddHeroHp，Time=5/11/12/13/14/15，基础价50/99/273/508/960/1485；200级PricePct597、CutCdSec5，因此首药服务0秒，其他6/7/8/9/10秒。

1级修复280金币、价50、5−1=4秒；2级PricePct3、最终52、仍4秒；11级升入成本580且依61428；51级依MapId6；更高MapId查唯一地区接口，不以当前选区或第二套地区真值解锁。实际未来地区/来源未交付的自然门槛保持；声明代表输入仅验机制。

正式源 `config/propHomeBuilding.xlsx`；沿 `tools/town/export-scene-config.ps1` → 项目e2cs → task/expression/hospital/shop/blacksmith/explore/dispatch/recruit/tax/growth/inn校验 → 正式C#及bytes复制，保留所有共享行。当前 `HomeHospitalSetting` 只有CraftSeconds3/FlightSeconds.5，需要本轮在源Excel加入批准自动字段；不要运行旧整本build覆盖已合入旅店/建筑成果。`tools/hospital-ui/verify.py` 原只批准旅店150项，原医院−1约束及旧README是历史事实，必须按本轮医院批准修订，保留原始负索引及两系统各自批准来源；不能只改bytes绕过。

固定反馈先CommonText源表再导出。旧医院文档中的“Home拥有医院UI/主英雄唯一服务/不支持升级自动/六档待定”只描述旧轮，不是本轮职责标准。最终配置、原生资源、完整候选及真实验收另由本轮交付索引留据。

## 本轮框架结论纠正

- R2-P05补读原`BuildingHero.CreateChatBubble→UIMainView.GetBubbleLayer`、`UIManager.ShowViewAwait→HideTopView→GRoot.RemoveChild`：医院Screen替换Main时连同世界Chat隐藏，关回才恢复；`Say(...,-1)`的持久等待本身合理。目标已存在`HomeFacilityPresentationChanged→HomeSystem.facilityPages→RefreshWorldMarkerCover`，沿该实际所有者传`facilityPages.Count == 0`到HomeRuntime/Scene和医院世界反馈根的原生序列化CanvasGroup，仅调alpha。没有新页面代次/状态/事件，不停根触发OnDisable.Clear，也不清治疗、等待或反馈时钟；医院患者Widget属于另一根不被隐藏。世界金币/HP浮字在隐藏期间自然Tick，到期不因重新开Main重播。原生作者只给医院世界根增绑CanvasGroup，不更改Hero、钱包、药品、服务或任务。最终须多等待者开/关页、内部患者及无经济重播实际复验。

  上项是candidate05首次修复，不能作为最终P05关闭结论。R/R2逐实际trace纠正原片为Inn NoFood，医院visits无等待，故医院独组不足。只读Scene初次文本解析还漏了stripped UIActorJoystick实例；R2以PrefabInstance/Transform父链证实摇杆同在PlayerInputCanvas，不能把公共Canvas认作只有反馈。candidate06改为HomeScene私有序列化三CanvasGroup引用，分别在已有Hospital/Inn/Equipment反馈根上原生绑定，沿同一facilityPages只调三组alpha；不重挂层级、不改公共Canvas/摇杆、不改Inn/购装View源码或任何业务。HomeHospitalWorldView首次新增的单独显隐接口撤回为场景统一投影，原Tick全保留。后续重新制作旅店或购装世界根后，应重跑医院世界绑定入口更新实际三根引用；不安装无关系统。C05原Scene字节已按冻结SHA保存在Library供C06逐record比较。

- 原图字节相同及meta存在不证明Sprite可加载。candidate02实际多档页面暴露原2～6档TextureImporter为Default；已实际读目标`XRes.Initialize(Local)→InitLocalSourceFromDirectory`及`DoLoadAsync→AssetDatabase.LoadAssetAtPath(path,type)`，路径归一小写只是加载入口行为，不应改正式路径或加替代图。沿当前`MiniwowHospitalWorldSetup.ImportHealthIcon`的正式TextureImporter/SaveAndReimport方式修Single Sprite，保PNG/GUID。新增`InstallItemIcons`从VillageSetting唯一BuildingID/GoldID及HomeBuildingGoods收集医院真实13项，不遍历改写共享34物品；旧有效Sprite不重导，不新增加载器。candidate04记录13原生Sprite成功、10meta变化和无关资源零漂移，实际XRes/UI/Console由R/R2复验，不扩签Player或Bundle构建。

- candidate01独立复核补正：实际`UISystem.FinalizeCloseWidget`对`cacheWidget:false`仅`Unref→Destroy`，不会调用`Deactive`；因此页面自有飞料/进度必须在真实`Unref`路径显式清理。development `UIShop.Unref→ClearPages`提供沿用参考。目标`SyncScrollRect.UnSync`并不遍历实际ScrollRect的cell；沿其已存在`VList.RemoveAt→SyncScrollRect.Remove`按VM身份逐cell解绑，再交`base.Unref`，不新增列表或修改框架。Deactive仅复用页面表现清理以保留已有缓存语义。此修复由独立R/R2实际关闭留引用探针复验。

- development Shop确认时重新校验余额/库存/溢出并消耗选择一次，沿其实体规则职责；demo余额和即时商城不成为医院本人支付/世界过程替代。ShopSystem的旧lambda订阅、IsActive镜像与同行回调不符合当前规范，不照抄。
- UIShop内部子页XRes加载有自己的generation，因为不是UISystem主页面加载；医院主页面的loadingMap已由目标UISystem拥有，CloseWidget(Type)先移除请求，迟到回调不创建，不能机械复制UIShop代次。
- Widget `Invalidate(ShopEntity)`的强类型实体输入沿用；System不接触VM。实际关闭数组重载只逐个发出关闭，不代表动画结束。
- XEntityManager按Type.Name注册唯一实体；CreateEntity不会自动调用不存在的Initialize方法，Startup读取Initialize特性添加组件；多英雄仍由现集合持有，不为每英雄注册重复HospitalEntity。QueryEntity缺失会抛，TryGetEntity才表示普通未找到。
- XCoroutine.Run同步进入首个yield前代码，StopCoroutine仅取消其指定操作；业务deadline归存档，场景反馈归Home；不可用协程回调存在与否作健康权威。FireEvent同步、PostEvent排队，不改变现交接时序，不额外镜像系统生命周期。

医院技能为 [开发](../../../../../skills/oathx/system/hospital/development/SKILL.md) / [独立验收](../../../../../skills/oathx/system/hospital/acceptance/SKILL.md)。实际验收仍须逐项重放计划第5节，不以本文静态研究代签。

## 世界实现及原生制作接口

`HomeHospitalRuntime`只投影当前visit，跟随现ActorEntity真实路线；失效身份/阶段及低优先被税/购装/旅店接管的路线在Home安装任何新动作前由RetireRoutes停止。实际末角+Actor Waiting后发`HospitalHeroArrived`，携带此Home附件、visitId、heroId、phase；无路/FollowRoute失败发arrived=false，业务方负责释放/重排，不伪造到达。Healing首投影Warp原InHealingPoint，Leaving真实Warp医院出口、启动独立浮字并立即交还后续动作；没有第二恢复钟。

`HomeHospitalWorldView`只持原ChatCom及MoneyFloatCom的场景本地实例，等待文本按当前waitReason，首帧恢复已付档不重播付款。收入用原Type0金币页和完整in；恢复用原Type2血量页和完整in2（原loader gear图标`ui://14pwp6qnnd8u1`→Function_13），不是Type1行动力图。当前单位为百分比，实际增量显示`+N%`而非冒充原long HP数；这是既有健康单位适配。浮字在每世界帧独立Tick，Visit Complete/下一探索不销毁它；Home退出统一清理。死亡、钱包或存档均不由View修改。

`MiniwowHospitalWorldSetup.Install(bool dryRun)`为集成方正式UnityCLI调用入口，先true再false。它从SceneConfig读取Home场景，核现有三原点与Home字段，检查已交付的原生共享Common/ChatCom与Common/MoneyFloatCom模板和完整in/in2；只克隆这两个**原作本就共用**的窄组件到医院专属HospitalWorldPresentation，并在其原health gear位置换原Function_13，保留现旅店对象/曲线不动。没有复制旅店背景或改其标题。原生AssetDatabase导入HP图，保存序列化Text/Camera/Canvas/全部实际Hero Shape引用和Home三点，报告GlobalObjectId/GUID。源码编写阶段未操作共享Unity、生成meta或写YAML；原生安装/编译/实跑须由集成与独立验收各留原件，源码存在不等于这些步骤通过。

原scene输入中三个点同父1326：HealingWaitPoint节点1280=`(-26.96,35.30,-0.87)`，HealingPoint1117=`(-26.78,35.30,-1.60)`，InHealingPoint863=`(-27.46,35.30,-5.86)`；实际安装报告读取原生world坐标，不拿JSON近似值替代绑定。

| 定点来源 | SHA256 |
| --- | --- |
| 原BuildingHeroAI.cs | b7900526a78d14cbe69e7373608d8647df0147bb8532a4a29c5d040104d59fd3 |
| 原BuildingHeroStateGotoHealing.cs | 1aec2c7be5d1184de765b615d62a7fc6674f15736f3eede92e3eedc6be81e15a |
| 原BuildingHeroStateHealingQueue.cs | fa8675aabce2e69a96ff7eaabf0fb47fa2df1a548ec8d1090afb127dbf2acf57 |
| 原BuildingHeroStateHealing.cs | 99c746463df2ea411a4672875b9cdfc9bed37455014b1bc3745eb675557d4f5d |
| 原ConsumableProxy.cs | a5dda1917fd010f0a7100fb2f52620350b50c8e9f5b5ae20553b368368e0ee19 |
| 原BuildingHero.cs | 90c2eb3efd88455751eec872c3de2f1a905f2d0a966d8c3128d293e2e124b971 |
| 原BaseBuildingController.cs | b65559d54d901d0c528e1753d9f5aa83ec6e37a97c5840891a2073451a184178 |
| tools/main-scene/scene.json | 2ee42ba4f4e64dcfddea8df668b1be45d4a032f7c328c1d374f71b6dbbaa3c0a |
| tools/inn-system/a/source-ui.json（仅共享原Common组件） | 8aa7499bd52be7ab7872c4e983275bb9ae04e53ecfcda3fc33ae62f3e807cf44 |
| extracted-resources/fairygui/FunctionIcon/FunctionIcon/Function_13.png | a7f4bfd011cb034ae4ed44ae29f06077a7a628c420f0fa7fad1230a0098bb144 |

## 当前配置实核与早期候选只读审阅

本节01～04及early01叙述是保留的过程证据。当前candidate01已采用修正后的WorldView方法顺序和零秒新付款反馈，并经正式导出与编译；独立验收进行中。原语言表1736条旧数据按稳定NumID及全部外语列精确保留，加入拥有数量格式后的当前表为1742条；独立原件为`acceptance/code-r3/preservation-and-sources.json`。不得将旧1741条阶段计数当作最新值。

candidate02独立R于195022在实际Unity/Mono内读取原表基价及PricePct，运行原`Mathf.RoundToInt(basePrice * (1f + percent / 100f))`，200级/1050条与实际服务报价全部相同。Python验证器的逐步float32数值仅作跨环境预览，不能作为Native实付精确期待：首药等级46/103/105/131/132/134/136的Native值分别118/202/206/244/246/250/252，而逐步float32预览为117/203/205/245/247/249/253。7条预览差异不代表源表、导出或产品公式缺陷；原失败期待和Native复核都保留于R的195022轮证据，未改产品舍入表达式。

正式导出后运行 [verify_export.py](configuration/verify_export.py)，本机原件`client/Library/GameCLI/HospitalSystem/configuration/hospital-complete-source-validation-04.json`（UTC10:54:29）数据与资源引用均passed：源Excel/正式bytes/原配置逐字段核200级、1050商品、200成本、21条件、13物品；150项六档修正及150零秒组合。1～6档等级数量分别10/10/10/10/10/150。13张正式金币/药材/药品图与提取原PNG的SHA相等，meta存在；9条新增CommonText按实际Get解析，8条语言键、1条纯占位格式直接值。原价float32输入的计算期望及代表矩阵在报告内，不把它们当运行时已付结果或独立签字。

原件01/02是验证器自身对null/精确空字符串及纯占位格式的错误假设，保留失败后按实际源/导出及CommonText.Get契约修正；不是产品失败，也未因此写回Excel。普通typed读取覆盖实际全部801行，另记录CommonText旧`dimension=A1:C714`元数据会截断streaming读取；新9行实际存在，未回退/覆盖源表。

early01期间只读核了`HomeVillageRuntime.Tick/Release`的旧路线先清/附件清理、HospitalSystem当前附件鉴别、Entity对arrived=false释放及HomeScene.LateUpdate逐英雄隐藏；实现与清理职责对应原机制。待归还后修复/复验两项：WorldView的私有OnDisable需放公共方法之后以符合当前OX007；零秒服务可能在两次世界投影间从GoingToHealing经Healing到Leaving，当前仅GoingToHealing→Healing触发的收入浮字会漏播，须在不重播恢复旧 paid 档的前提下覆盖该真实新付款。它们没有被本次纯配置passed豁免。early01冻结后本研究Agent没有改产品源码、Assets、源Excel或技能索引；实际早期链与最终完整签收由R另留原件。

## 真安全区与原选择反馈的补充核实

早期“先ApplySafeArea再打开页面”的测试被页面OnEnable重置，不能证明实际inset通过。R随后改为开页后施加并读取实际region；C06真实1920上96/下64的产品区只有218.48，原50头区+264商品行受裁切。C07沿已安装UGUI `VerticalLayoutGroup`/`LayoutElement`的min/preferred/flexible原生机制，把固定商品、详情、材料及弹性患者前景纳入唯一安全区父区，装饰Room、原Mask与三Spine保持原根和比例。它修好了价格，但完整原作反馈仍需核下面两项。

原`UIConsumableShopView.Refresh`选中末药并显示详情，`Consumable.n36`的`common_icon_5_1`在按钮down态显示。R2重新只读解析原FUI得到consumableList overflowByte=0（Visible）；原cell高176，箭头y179、高23，可伸出cell。目标1.5倍cell高264而完整外延303，不能只拿cell高当Mask高度。原位置和选择状态继续沿现VM/SyncVisible，作者从原`max(cell.height, n36.y + n36.sourceSize.y) × 1.5`取可见高，连50头区最小353。原包与方法/字段原件见[独立原选择证据](acceptance/media-r2/CANDIDATE07-ORIGINAL-SELECTION-ARROW-R2.json)。

另一个实际交集是合法TaskVisible与左低位患者Countdown：C07患者虽在RoomSection mask内，仍被任务条遮住。必须为任务条及患者完整外延分配前景空间，保留双方身份/状态，不能用隐藏任务、隐藏患者或改变治疗结果处理。此类UGUI必要几何适配与原机制分开记录，最终实际结论以独立短回归及三类签字为准；静态矩形和诊断exit0均不能替代画面及实际点击。
