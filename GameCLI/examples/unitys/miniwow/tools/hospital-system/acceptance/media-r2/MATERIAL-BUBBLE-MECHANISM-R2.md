# 医院缺料物品泡与来源独立核对 R2

2026-12-09，主 Agent 单独要求后只读审阅。实际方法与资源解码/哈希见 `MATERIAL-BUBBLE-SOURCE-R2.json`；没有写实现或运行 Unity。

## 原输入、状态与操作

`UIConsumableShopView.OnClickMaterial` 对实际 `CraftCost.Cost` 查库存；库存0调用按钮上方 `ShowCommonBubble(itemId,btn)`。其调用 `UIUtils.ShowArrowsBubble<UICommonItemBubble>(Common/CommonItemBubble,target,Vector2(width/2,20))` 后 `Refresh(itemId,jump:true,need:0)`，默认 operate=false。

`UICommonItemBubble.Refresh` 通过原 `TbItem.Data(itemId)` 取 Name、Desc、Icon、Quality、Jump，显示图标/品质框、名称、描述和拥有数量。operate=false 不增加合成或转换来源；这六个药材 UseEffect=NoEffect、UseAble=false，也没有英雄碎片或拆解操作。`cfg.Jump.Count>0` 显示获取途径列表，并从 `JumpInfo.Desc` 本地化来源名。

六种真实配方依次为材料77001–77006→药品77101–77106。六个原 `tbitem.Jump` 都只有 `{Id:1022001,Desc:商人}`；物品描述中的探索难度不等于原物品泡实际跳转目标。原 `OnClickJumpBtn` 对 JumpInfo 调用 `GuideManager.StartGuide(jumpInfo.Id,null)`，随后 Close；**没有购买、发物品、扣货币或直接选择探索地区**。

文字核对纠正：R2 初次终端输出中文字节显示异常，错误把来源Desc写为“集市”。主 Agent 指出后，R2以Unicode escape重读六项均为 `\u5546\u4eba`（商人）；原解码JSON保存原值未改。此报告与对UI实现者通信已修正。来源标签应复用现CommonText TEXT_AUCTION_NPC30226，不替换原文。

实际 `GuideManager.StartGuide` 读的是 TbGuideTask，非 TbGuide。1022001（Group1022，Weak，NeedSave=false）ShowMain→1022002 Navigation(`AuctionHouse_60019/Collider`)→结束。StartGuide 仅检查guide存在及组不在guideTrigger；Navigation复用现玩家路径/入口箭头，不增加物品资格。

`UIUtils.ShowArrowsBubble` 使用原全屏 Top `Common/ArrowsBubblePage` 外层持有泡；`UIArrowsBubble.Show/RefreshPosition` 以目标上下半屏选泡方向，横向 clamp 在根画幅内，箭头指向当前实际按钮。关闭关闭外层组件。

## 当前目标可复用机制与必要差异

目标正式 TaskGuideConfig 已有1022001 `ShowMain()`→1022002 `Navigate(60019)`。`ContextGuideRequested`→TaskSystem→TaskGuideRunner→HomeResidentGuide→真实导航→ShopOpenRequested 是已有合法路径；Widget不查询具体System代跳。

目标 `ShopEntity.IsAvailable` 要求60101已Claimed。`GetOffers` 按当前Tier筛正式ShopGoods；现在仅6001出售77001、6006出售77011、6011出售76001。因此医院首档77001可在集市资格和实际offer均满足时提供来源导引。77002–77006没有当前合法市场货物，原来源说明可以保留，交互须真实锁定且重检当前资格，不能制造商品/奖励或为泡新增未来探索/高档市场系统。这是当前产品范围必要差异，不冒称原代码已有逐药材锁定。

目标 HomeBuildingItem 现有六材料 NameTextID254002/4/6/8/10/12、DescriptionTextID254003/5/7/9/11/13、HpMaterial_1–6路径；可正式源表补来源字段，不需要第二套道具账本。

## 原资源与几何

`CommonItemBubble`（ui://g1d8o2bxraa1bk34iq）496×400；实际有来源 bg1 496×360，无来源 bg0 496×280。共同九宫格背景 `extracted-resources/fairygui/Common/images/common_bg_13_2.png`；箭头 `common_bg_13_3.png`。原itemCom(7,8)154×157缩放0.8，名称(161,34)字号36、拥有数(162,91)字号22、描述(31,163)441×77字号22。获取途径背景 `common_bg_6_6.png` 位于(23,242)452×50；jumpList(23,306)454×52。

`CommonItemJump` 的来源标题(8,0)、前往文字链接(396,0)、分隔 `common_line_1.png` 在Y49；没有应凭空新增的大型按钮皮肤。`CommonItem`品质0/1/2/3/4对应原 `common_bg_21/22/23/24/25.png`；六材料品质0/1/2/3/4/4。所有所列单图实际存在且已哈希，不是整屏截图。

## 尚待动态验收

下一候选需真实无料材料点击开泡，图/名/描述/拥有数与实际材料一致；首档来源前往应关闭医院/泡并真实导航已开放集市，前往本身无经济变化；高档来源和未开放集市拒绝且有真实原因；普通关闭、连续换材料、1080×1920/2400及安全区没有失效按钮引用、越界或残留。当前源码/资源研究不代替这些交互通过。
