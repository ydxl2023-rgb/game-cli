# MW-080 成长试炼末端核查

2026-12-30。原件版本配对与材料哈希见 [SOURCE.md](SOURCE.md)。下文方法默认来自 [HotUpdate/Zombie](../../research/code-study/managed/decompiled/HotUpdate/Zombie)，配置来自 [解码表](../../research/config-study/tables) 和 [正式导出](../../client/Assets/Data/Jsons/Excels)。本文为实现与静态核查记录，真实点击、播放时间、重启和业务收据需由本批运行记录证明。

## 共用入口与输入

活动 1059 的门槛为主线 61206，三行分属活动 5 第 3、4、5 组。UITaskActivityView.OnClickGoBtn 交给 GuideManager.StartGuide，三条链均以 ShowMain 开始。UIUtils.GetComByPath 先按前两段取窗口，GetChildCom 对列表位置按数字调用 ScrollToView、ItemIndexToChildIndex、GetChildAt。UIGuideFingerView.SetFinger 取控件中心或锚点，使目标遮罩在 0.2 秒后放行，弱指引关闭外围遮罩。

本地 TaskGuideRunner.Register 将导出 Weak 转为非强制 TaskFingerAction。TaskGuideTarget.TryShow 先检查 Button 的激活和可交互状态，必要时滚到可见位置，再用中心点首射线的点击处理对象验证命中。手指图形不拦截点击。TaskGuideMask 在最初 0.2 秒阻挡目标区域，区域外点击允许原操作并取消提示，拖动不当作点击。关闭目标会撤销监听及遮罩，允许本次点击在下一次 Tick 前结束。TaskFingerAction.Finish 只结束展示。三条链均不保存节点，失败分支为 0。

## 90050 · 9010001～9010005

1. UIMainTabsCom.OnInitialize 和 InitMansionFuncBtnsPanel 的 Tabs/1 展开府邸，MansionFuncBtnList/0 打开 LordMainPage。1020、1021 均需 61507，产品 HomeVillageEntity.statueUnlocked 要求两者都已解锁。
2. 原 ComponentTabs/3 有数据与界面矛盾。UIStatueMainCom.ChangeTab 只有装配、强化分支，原 UIStatueUpgradeCom 的 UpgradeBtn 已有 RequestTotemUpGrade 和 UpgradeStatueFinish 回调。沿用 [圣印既有授权](../statue-system/ui/README.md) 的第三个可见升品页签，保留原键 /3，绑定实际 Upgrade 和 Promote，避免落到强化页。
3. 基线 UIStatue.prefab 缺这两个 TaskGuideTarget。页面重建和旧版独立绑定此前为两套入口。现在 MiniwowArenaSetup.StatuePromotionTargets 在两条制作路径都使用同一 Guide，绑定到实体按钮并沿用现有指尖方向和大小。MiniwowPageGuideTargetsSetup 的 statueOnly 请求只处理本页。Unity 原生保存后回读本页 8 个静态键，保留原 6 个，使用原手指资源，无新增资源包。
4. UIStatue.ChangeTab 先选第一个已穿戴部位，空槽状态显示提示。Promote 校验材料和品质，HomeVillageEntity.PromoteTotem 校验同实例、版本和下一品质，扣对应 PromotionItemID 和 PromotionAmount。成功保留实例 ID、部位和阶数，更新定义与词条。缺料、满品不扣。BackClick 返回主城。90050 需 5 个装配实例，CountsForStatue 判 Tier ≥ 2 且 Quality 整除 2 后 ≥ 1。仅升品不一定增加件数。

## 90065 · 9002001～9002003

UIMainTabsCom 的 Tabs/0 打开 Hero/DeployHeroPage，UIDeployHeroView.OnClickPage 点击索引 1 才打开 Hero/HeroMainPage。9002003 直接寻址后者的 pageList/1。UIHeroMainView.OnShow 已选 1，OnClickPage 只处理 0 和 2。沿用 [既有交付](../mainline-final-prerequisites/DELIVERY.md) 的 Home 402 直达英雄列表和 Selected/TabIcon 点击，保留当前英雄列表并结束手指。此处存在入口顺序差异，未更改部署流程，未据此宣称原服路径跑通。

真实升星另选已拥有英雄，详情 UpgradeClick，发生技能变化时确认，结果页关闭后 BackClick、CloseClick 返回。HomeVillageEntity.CommitHero 按 HeroStar 当前星级读取费用，先扣专属碎片，勾选可用通用碎片时才补余额。成功升星分支同笔 ObserveGrowthTrial(HeroBreakthrougCount)，合成、取消或重复旧星请求不累计，目标 5 次。

## 90081 · 9015001～9015006

WorldBtn 需 1058 对应 62701，进入自己领地后按原 Wait(1.2)。1075 的条件是领地 1 级，实际 tbmanorfunction 的 Worker 行 Feature 为 None。原 UIManorMainView.SetFunctions 右侧仅有 Hunt、Worker，零基索引 2 超出范围。OnClickFuncBtn 只有 Worker 分支打开佣兵背包。保留 [历史原生绑定](../mainline-final-prerequisites/raw/targets-False.json) 的 rightFuncList/2 → bagBtn。下一步 list/0 只绑定名册第一项 ChooseClick，UIManorWorker.Unref 释放旧键。

原 UIManorWorkerBagView.RefreshView 按战力、品质、实例 ID 依次降序。旧 UIManor.Populate 在名册里也按派遣选中和忙闲优先排序，可能指到不同佣兵。已仅改名册排序，与原版一致。首行按实例 ID 进入详情，保留派遣列表与一键派遣排序。UIManor.Invalidate 只在首次展示或修订改变时执行 Refresh，Tick 不重排。

UIManorWorkerInfoView.OnClickUpgradeBtn 经 UpgradeWorker 校验上限与经验物品，发起 RequestUpgradeWorker。产品 upgradeBtn 走 TrainManor，按当前等级和品质扣 70062，提交等级和战力。沿用本地在途禁训和单次升级，未引入长按连升。后台计量读取所有佣兵最高等级，目标 5 级。依次关闭详情、名册、领地返回主城。

## 工程核查

参考 development 的 GameCliUguiImporter 先预览再原生保存、UISevenDayLogin.Bind／Invalidate 按业务标识处理点击与列表。核对产品 UISystem.OpenWidget&lt;T&gt;(Action&lt;T&gt;, Transform)、UIWidget.Ref(VM) 建立 Metadata 后 Bind、Unref(VM) 释放、TaskGuideTarget.BindKey 的复用和注销。产品保留既有 UIManorWorker 名册身份及生成器，未引入额外系统、订阅、表或存档。index_sources.py 返回 stale，含 UISystem、UIWidget 等，未刷新基线。

在产品目录执行 `python -B tools/mw080/check_terminals.py`。本次核对 14 个原始节点、导出动作和前后继、10 个手指位置的预制体及动态行绑定，通过。80011 原 JumpType 与导出 GuideID 均为 0，第 113 章 NextChapterID 为 0。静态检查不能证明运行中首射线、动画或交易。
