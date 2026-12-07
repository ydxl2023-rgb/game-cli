# M 集成输入（A 隔离交付）

最终只需合三个新文件（不要覆盖本目录 version01）：

- `workspace/Scene/HomeEquipmentPurchaseView.cs` → `client/Assets/Scripts/Systems/Home/Scene/HomeEquipmentPurchaseView.cs`
- `workspace/Scene/HomeEquipmentPurchaseResult.cs` → `client/Assets/Scripts/Systems/Home/Scene/HomeEquipmentPurchaseResult.cs`
- `workspace/Editor/MiniwowEquipmentPurchaseSetup.cs` → `client/Assets/Editor/MiniwowEquipmentPurchaseSetup.cs`

本目录未写正式资源/C#/Excel，也未操作Unity。M负责合文件、Unity编译/制作、Console，R独立验收。`version01`仅留早先接口版本作最小差异参考，最新以workspace为准。

HomeScene由M添加private `[SerializeField]`：`HomeEquipmentPurchaseView purchaseView`、`Transform equipmentCounter`、`Transform blacksmithTitlePoint`。作者通过现已安装场景表10002定位Home，绑定原Point_60002与WeaponStore_60002/Bubble，保留Scene GUID，复用现PlayerInputCanvas（1080×1920，MatchWidth0）及现sceneCamera，不新建相机或Canvas。原PlayerInputCanvas排序/锚点/Scaler不变；若R发现购买气泡与其他Widget层级冲突，按原BubbleLayer顺序最小调整，不以改变全局Canvas替代。

停止且独占Editor后，M向 `client/Library/GameCLI/EquipmentPurchase/setup.request` 写JSON：`{"dryRun":true,"resultPath":"Library/GameCLI/EquipmentPurchase/setup-plan.json"}`；读取ok后相同队列dryRun=false、resultPath=setup-apply.json。也可现工具直接执行Install(true/false)。队列仅注册EditorApplication.update，不在domain reload自动制作。原生写入经AssetDatabase、SerializedObject、EditorSceneManager；PNG/动画既存资产保留GUID，原场景节点不移动。作者重建它自己所有的场景表现子树并更新对应HomeScene引用，不修改其他节点。

`imports.json`选中5张原作派生PNG，均已在`ui-assets/`备妥：购买气泡背景/武器图、原反馈红底/徽章、原BuyEquipmentBubble箭头按flip1做水平镜像。其余框、金币、星、tier、对话背景和装备图复用已有正式资产，具体GUID/原透明补边哈希见`resource-inventory.json`。`source-ui.json`现扩为7组件（含CommonEquipment/ItemTier）；`equipment-source.json`仅核当前正式5配方，原Quality0/Tier1/Star1，不扩其他商店和高级养成。

运行契约：

1. `Present(heroId, actorPosition, walking, arrivedSeconds, price)`由M每帧调用；arrivedSeconds从**真实抵达柜台**开始计时。walking=true气泡跟hero脚点+y2.1；到达后保持到.5s；飞币是原10次/.1s、每枚.25s二次Bezier，首枚在到达+.1秒出现。MoneyFloat=到达+.5+.1秒开始，完整`in`为1.75秒（直到到达+2.35）；用原4小币/数值文本和已安装原曲线，不是静态字。此View不提交钱包/任务/库存。
2. `Remove(heroId)`只销毁该Hero购买路线表现，不删成功反馈。sameHero新purchaseId在Present前先Remove，防止复用旧飞币冻结端点。
3. M真实提交成功当次调用一次 `Complete(int heroId,int recipeId,BlacksmithAttributes before,BlacksmithAttributes after)`。实际前后值须在提交前/后从同一聚合捕获；View只投影base+equipment攻/血/甲，**不推导CombatPower**。完成反馈独立6秒：2秒原PowerUp艺术资源承载明确的属性文字，随后4秒原装备气泡（原图/普通品质框/10级/1星/真实图标/原夸赞）。它自己用Time.deltaTime推进，并通过原生序列化的现有ActorShape.transform继续跟随移动Hero，因此2秒Wait结束Remove不会杀后4秒反馈。
4. `Clear()`用于Home解绑/所有权退出，清所有购买与成功反馈；OnDisable调用Clear。R核场景重开/迟到，不把隐藏临时表现当成持久业务取消。

必须的产品CommonText（M已通知已导表）：TEXT_EQUIPMENT_ATTRIBUTES="攻击 {0}→{1}  生命 {2}→{3}  护甲 {4}→{5}"，TEXT_EQUIPMENT_PURCHASE_PRAISE="这才是像样的装备！"。tier复用TEXT_BLACKSMITH_EQUIPMENT_LEVEL。属性文字较原服务器战力更长，保留原徽章与红底/原HanYi字体颜色，扩为可换行矩形/红底；这是明确的必要离线展示差异，见MECHANISMS补充。

注意独立时钟：提交+.5s后BuyEquipmentWait2s，与成功反馈2+4s是两个生命周期，不能把整个View.Remove放在提交后2s来清result。Complete重复调用会重启该Hero成功反馈，M只在精确purchaseId首次成功当次调用。结果本身不记收据，不会反向改变经济。

剩余验证：A只做隔离源检查，未执行Unity编译/原生制作/Inspector/实跑。作者的BuildClip直接复用当前同程序集内部MiniwowBattleMapCellSetup.BuildClip，完整消费MoneyFloat.in所有kind0/2/4和ease5/26；需要M正式Editor程序集编译后确认。R应特别观察完整2秒/4秒、个人钱包/待收时点、税/探索路线、两Hero结果独立、原Canvas顺序、气泡原定位和动态背景宽度。
