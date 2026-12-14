# MW-034 三店交谈与装备接入

HEAD 1464eb3c96b43ec5e1dba4bd82552664d87393e8 上叠加工作区已有修改。开工实时查询 MW-034 为 planned，定义 SHA256 5e75229b754dd6a461db7308dad1c7344d7cfc6b2662f448de436e59dc918ea1。原定义覆盖 61082、60859、61088、60869。此次补齐真实 NPC 与入口，其他装备机制复用。此页是开发核对，未独立签收。

## 原始依据和修改

- 原始路径为 research/code-study/managed/decompiled/HotUpdate。Zombie/StoryManager.GetCurrentUnfinishedMainTaskID 在有待领奖时不选交谈，否则取章数组首个进行中任务。Zombie/BuildingInteractiveModule.TriggerSetEntranceBubble 核对建筑和 NPCTalkID，Zombie/UIBuildingEntranceBubble.OnTalk 点击后 ConversationManager.StartConversation 按组和原行序加载。UIConversationView.ShowLine / EndConversation 通过完成回调提交 TaskProxy.RequestTaskFinishTalk。GuideManager.Navigation 到达显示箭头。导航不等同于交谈成功。
- MW-034 修改 RecruitEntity.FindStep，以 GetChapterTasks 的状态优先和原序取首项，只对已建成的装备商店交谈增加当前主线核对。该入口沿用本地已建成一级、前置已领和未提交的规则。RecruitSystem.OnNavigationFinished 让玩家在真实到达后点击交谈。手动移动走原取消，迟到回调按 action 身份拒绝。HomeSystem 刷新时把已提交村庄与任务状态传给 UIHomeBuildingEntries。原三店按钮保留 Metadata，交谈态换图和文字，导航时显示 OperationArrowRenderer，失去资格撤销导航，结束隐藏箭头。保持其他居民原流程。
- 现有 RecruitSystem.OnContinue 调用 HomeVillageEntity.ExecuteRecruit / RecruitEntity.Execute 检查进行中、前置、建筑和重复凭据，在真实末句或整组跳过后提交。ReportProgress 按 completed 实际记录报告绝对值 1。两项 AutoClaim=0，奖励手领。未新增档案、测试入口或按任务 ID 的业务分支。原网络请求由已存在本地事务代替。
- 使用 tools/recruit/original-layouts.json 中 BuildingEntranceBubble/TalkButton，78×77 放大 1.5，原文字“交谈”。原图 extracted-resources/fairygui/Building/images/hub_button_15_1.png 与 Widgets/Home/Images 对应原件 SHA256 均为 c404c43c58848bf3d88b6da528fb63177c532f54d0d6b8b1aff1f4796979067d。复用 UIHomeOpening 的 OperationArrow 原效果 e_ui_jiantou_1。立绘使用原 tbconversation.FullBody 的 PNG，保存在既有原生导入器允许的 Recruit/Portraits。两行方向均 0，无附图。原交谈点击转向、导航到达时机、字号及箭头动态仍须以运行证据核对。
- 源码漂移返回 stale，未改基线。参考 development/GamePlugin.ReadConfigFiles 的 IConfigData/字段装配，目标沿用正式导表。目标 XEntityManager.QueryEntity、UIWidget.Ref/Unref/Send、UISystem.TryGetWidget/OpenWidget/CloseWidget(Type[] 与 Type) 分别负责实体、绑定、页面回调及 loadingMap 取消。未另建加载或事件框架。

## 配置、门槛与经济

|位置|原任务与真实入口|手领和后续|
|---|---|---|
|8-2|60980 已领，60016，61082 → 1023003，点 ArmorClick，3039 裁缝，原 3039001|70001×800、76005×8。原 1023004 仍指升级按钮，交谈期间不能以该按钮代交谈|
|8-3|60859，1044001，槽 0、阶≥1、品质≥0，1 人|70001×10|
|8-4|60859 已领，60003，61088 → 1000002，点 AccessoriesClick，3040 珠宝匠，原 3040001|70001×10、76007×16|
|8-5|60869，1045001，槽 2、阶≥1、品质≥0，1 人|81001×3|
|10-1～4|61084、61090 各升 2 级，1023003/1023005 → upgradeBtn。61087、61093 各槽阶≥1、品质≥1，5 人|1044001/1045001 各按原序经过 0.4 秒、推荐、制造、0.5 秒、交易、推荐、英雄列表及交易列表。两次末节点同键保留|

tbfeatureunlock 1008 和 1006 均需 60972，HomeBuildingCondition 10081 和 10061 一致。tbbuildinglevel 和 HomeBuildingCost 各店首级 1100 金，二级再 1100 金且 PassedBoss 101004。两店共 4400 金。ForgeProxy.GetFormulas/GetEquipBuilding、BlacksmithEntity.GetRecipes/Forge/CompletePurchase 沿用店铺、实际实例、价格、职业和钱包校验。HomeEquipmentPurchaseRuntime.Tick 在真实到柜后按配置成交。VillageTaskObservations.ReportProgress 读 CountEquippedHeroes，对拥有英雄去重并按槽、阶与品质统计，进行中可回落。

|配方|材料与制造金币|英雄付款|
|---|---|---|
|110011 粗布外衣|76001×12、76003×5、67 金|113|
|110021 铜质戒指|76001×12、76004×5、67 金|113|
|110111 亚麻外衣|76001×18、76006×8、67 金|185|
|110121 青铜戒指|76001×18、76007×8、67 金|185|

若白品各做 1 件、绿色各做 5 件，需铜锭 204、76003 和 76004 各 5、76006 和 76007 各 40、制造 804 金，英雄付款合计 2076。61082 奖励 76005 不能抵 76006。61088 和 60979 分别补 76007、76006 各 16，仍各缺 24，未扣其他库存。铜锭可经商品 6011 每件 10 金或探索事件 4；后两类对应 201001、201002 的白绿随机副本，各消耗 83008×1，原事件配置 ConsumerAvailable 均真。FightMaterialDrops.Freeze/Assign 按实际战斗冻结权重抽取并分配，物资需回村缴税和领取，不保证指定场次数。ExploreHornSetting 每小时回复 1、容量 20，购买 100 个 70008 换 1、每天限 10。以上为静态路径与算术，自然耗时、资源不足和持续循环未实跑。

## 证据与验收边界

产品根执行 python -X utf8 tools/mainline-chapters-01-10/shops/prepare.py 生成 [原表行及立绘哈希](dialogue.json)。集成者独占停止中的 Editor，--apply 调原生导入和 UnityCLI Excel 的逐行 dry-run/write；编译后 --bind 通过 MiniwowConversationSetup 独立预演再保存。tools/recruit/verify.py 保留旧行校验，增加两条交互、对话文本、原图哈希等价的逐字节比较。开发侧已回读八行、正式导出值、语言反查、原始 PNG、三组三类引用和箭头组件，静态通过。

- client/Library/GameCLI/MainlineShops/20261214-174403 记录两个原生肖像与八对 Excel 请求。20261214-174706 为 shop-entrances-dry/apply.json。client/Library/GameCLI/MW054/compile3.json、console3.json 和 export5.log 见集成者记录。
- MW-077 历史三轮保留。见 [原第三轮功能报告](../../equipment-system/acceptance/round03/functional-review.md)，armor/ring 侧店白装成交 0.515/0.550 秒，113 金及重启、四种画幅和安全区有历史证据。旧报告结论与 [后续批准说明](../../equipment-system/STATUS.md) 不变。
- 本次自然链需在 60432、61082、61088 分别走到 ForgeClick、ArmorClick、AccessoriesClick 后再点 ContinueClick。中断不得写凭据，重复点击只结算一次，重新进入、待领、已领及章界检查同一原档。白绿各槽任务人数、英雄钱包、交易到账与同一存档恢复仍需独立验收。此记录不能作为 MW-034 done 依据。
