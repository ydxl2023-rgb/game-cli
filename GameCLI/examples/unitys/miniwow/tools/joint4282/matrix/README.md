# MW-082 主线物品复核

本页记录开发侧核查。结论只适用于已安装配置、工程中的原始资料和列出的历史交易。历史轮次与当次整体验收结论保持原样。

## 可复跑范围

在 Miniwow 目录用 Python 3.10 以上及 openpyxl 执行 `python tools/joint4282/matrix/audit.py`。仅读原件并重建本目录六张结果表。原始表为 `research/config-study/tables`，原作代码锚点相对 `research/code-study/managed/decompiled/HotUpdate/Zombie`，客户端锚点相对 `client/Assets/Scripts/Systems`，历史文档相对 `tools`。

- [任务](tasks.csv)按 tbchaptertask 顺序核 114 章 754 位，比较 tbtask、propTask.xlsx 和正式 bytes 的条件源码、参数、目标、奖励序列、QuestValue、章界和导航。62202 保留批准改绑。113 和 114 后继均为 0，64221～64227 未派发。1～113 章 747 位含 4 个空奖励，799 笔物品。114 章仅保留 7 笔 70001×10000，不能计入可得量。
- [逐笔奖励](grants.csv)逐槽记录 806 笔、34 种主线物品、4 笔 AutoUse，核显示表、原效果、图标、边框及 meta。任务自动领取与物品自动使用是两个独立字段。历史列按段区分自然档、辅助档、分段代表证据，41～113 的 [418 项生产逻辑与实点边界](../../mainline-chapters-41-113/DELIVERY.md)仍有效。未将模型预算 418 万金币当作同一角色到账。
- [物品及关键消耗](consumers.csv)含上述 34 种及另 5 种关键消耗。人工阅读的[业务映射](routes.csv)配合源文件锚点、实际导出关联和[历史交易摘要](../consumer/verified.json)。[关联](links.csv)中的连续行号以闭区间 a..b 表示。output 包含备选池、回收和返还，input 包含阈值及专用定义。字段命中只作导航，供给与效果以业务交易为准。[哈希](inputs.csv)记录读取的正式输入，76024 全原表检索只列命中表。没有运行原服或访问外部服务。
- 开发源码索引检查仍为 stale，未刷新。参考 development 的 GamePlugin.ReadConfigFiles、TryGetExcelFields 以 IConfigData.GetName 匹配静态表，目标 GamePlugin.Parse 严格解码校验，XRes.LoadBundleAsync(string, Action<AssetBundle>) 取包。参考 UIRewardEntry.Unref 释放嵌套绑定，展示端不结算。产品保留原有离线事务、专用奖励展示及运行时配置，不修改模板、装配或包。

## 领取、展示与恢复

原 TaskProxy.TaskReceiveRequest 第 138～176 行从回包分离 HeroActiveEffect 和普通展示。产品 TaskEntity.Claim 拒绝未完成、重入和重复领取，接收器缺失或拒绝保持可重试。HomeVillageEntity.Grant 在同一候选写入整批经济结果及任务收据，已存在收据直接确认。TaskCollectionEntity.ReconcileRewards 仅对已完成且有收据的中断应答续接。UIChapterTask.ShowPreview 由圣印 DefID、英雄 ShowType 或普通物品分路，预览无发奖。HomeRewardView.PlayTaskRewards 排除英雄专页的重复散落。新 RecruitEntity.TryGetActivation 按配置表实例建共享索引，发放和演出用同一查询。脚本验证非零 AutoUseItemID 唯一、主线只匹配 30138，另三笔为圣印。具体变更的窗口验证与独立验收另记。

### 76024 缺少可达消费者的原作依据

- [MW055 R6](../../mainline-chapters-15-26/independent/R6.md) 00062、68、72、76，62102、62104～62106 各给 6，库存 6→12→18→24。另四个非主线任务各 2 单列。原表独立数值 76024 只命中 tbitem、tbtask 与 tbmonster 属性区间。196 个 tbheroequip 的 616 项 FormulaCost 与 BlacksmithCost 逐项一致，均不用此材料。
- tbitem 文案称 20 级紫装通材，Jump 1000017 导向副本。原配置另有 Decompose 返 70001×100。CfgItem 的 Display 和 ShowAble 分开解码。UIBackPackView.ShowData 使用 ItemProxy.GetItemsByShowType 两重载，均要求正库存且 ShowAble。此项 Display=true、ShowAble=false、UseAble=false，原表全部 97 项带分解值的物品均未设 ShowAble。
- UIBackPackView.OnRenderItem 会设 operate=true，但此物品无法进入该列表。UICommonItemBubble.Refresh 只有 operate 且分解非空才可进入 UIItemDecomposeView → ItemProxy.RequestDecomposeItem。UIForgeView.ShowItemBubble 未传操作开关。另两处显式开启的 UICraftItemView、UIRelicDetailView 没有 76024 成本。无证据支持开放分解、改造配方或追加兑换。保留库存，标为原作可达性待决。四件图纸实际消耗均未减少它，113 章末仍有 24，不阻断已核主线。

### 英雄、图纸、圣印

|对象|实际用途和凭据|
|---|---|
|30138|[60753 自然段](../../mainline-chapters-11-14/independent/c3-media.md) 48.844 秒手领，49.495 出现奥术科恩，49.710 关闭。英雄 138 从无到一，物品余量 0。已有 138 时按 RecruitResult 转 31138×10，不重复授予同一任务。|
|31127|[60974 的 243 号记录和 262 号收据](../../mainline-chapters-01-10/independent/r3-functional.md)实领 20，127:1 实扣 15 专属、0 通用，升到二星。[0258 片](../../mainline-chapters-01-10/independent/r3-media.md) 8.938 秒战力 346→373。未持有时合成读 tbhero.UnlockChip=10，原碎片说明称 30，已持有升星读 HeroStar 2001。保留配置门槛。|
|210301、210311、210321|[实际成本](papers.csv)每张图纸一次，另扣 30 银锭、对应专料 12 和村金 162。MW055 R6 00065、69、73 各打造与成交一次，英雄 125 获实例 62、63、64，个人价每件 885。需要另筹银锭与个人钱包，属经济节奏。|
|310411|[63002 领取](../../mainline-chapters-27-40/evidence/delivery.csv) Plunder-R3Main 00185→186 图纸 +1，76039 +12、76041 +4。187 图纸 1→0，专料分别减少 12、4，成交后 125 穿戴实例 99。另需 76025×30、村金 619 是配方值。个人价 3474。四件均为非 AutoUse 图纸。取消、锁定、容量、重复、短缺及重载见[装备隔离](../../equipment-system/isolated/README.md)。|
|610102、620102、630102|[61507](../../statue-system/independent/R1.md) 09、10 激活装配实例 2（10102）。[62001](../../mainline-chapters-15-26/independent/R5.md) 00081 发实例 7（20102），R6 重启后 00006 装配使 62002 从 1 到 2。[62201](../../mainline-chapters-15-26/independent/R9.md) 00039 得实例 13（30102），00041 装配使 62202 达 3。三者均有 task 来源，区别于塔同定义，113 末档仍装配，物品无余额。|

### 关键消耗与持续来源

- **70043 与 70044**　2,000 行部位强化用 70043。1,600 行圣印晋升用 70044、分解返 70043。原文案与配置冲突，按 tbglobal、tbtotem、UIDecomposeStatueView 和交易。statue-R3-refund 实返 208 和 0，重启不重复。61801 强化耗 20，62401 发 100 后强化余 60。[MW080 160447](../../mw080/ACCEPTANCE-R1.md) 辅助材料实点 70044 从 150 到 145，实例 2 定义 10102→10103，强化材料不变。自然投放未证。原 90311～90316 属活动 20、21，每组前三个各 500、后三个各 1000，非试炼 5；据点战个人箱另 10 条。未引入扩展活动，主线装配和累计强化不要求晋升。
- **83035**　原 tbpay 3105 发 2，权益 8 持续 7 天每日 2。UIManorFatigueView 走 ManorProxy.RequestFatigueRecover。产品按每瓶减疲劳 5、下限 0，拒绝零量、超量和不足。日界按 UTC+8 自动归零，不产药水。阈值 0、10、20、40 对应速度 120%、100%、50%、5%。[原领地验证](../../manor-resource-system/DELIVERY.md)的成功消费是隔离样本，不主张自然获得，不增付费扩展。
- **70005**　全 3,420 行是英雄累计经验阈值。HeroData.GetLevelExp 减前一累计阈值显示区间。实际狩猎结算按英雄和来源去重，零经验怪按批准规则取 60，60023 Lv1 映射村庄。113 末档 52 条来源实记 3120，领取时升等 0，背包无此 ID。另有 [MW070](../../hero-system/completion/DELIVERY.md) 英雄 129 十四胜 840 跨 800 升 2，真实 HP 480 保留、上限 490，重启验证。不能把两档合并。
- **70049**　tbglobal.MaterialShopFreeRefresh 和 ShopSetting 初建或迁移给 1，以起点每 86400 秒补至 1。0/8/16 自动补货不消耗也不补该额度。原说明提领地搬运，采用 UIMarketShopView 与 ShopProxy 实际请求。历史取消和免费号角后仍为 1，确认后 0，重启 0。[第三轮](../../shop-market-system/acceptance/FUNCTION03.md)过期确认不扣、重新确认仅一次、再次不足。钻石刷新表为空，不推断价格。
- **70070**　UIManorDungeonMainView 和 WorkerEventView 以该 ID 展示局内 AP。普通开局 300，每步含回头扣 3，陷阱减、泉水加，救援和守卫按分支支付。扫荡使用保存记录。[Mystic-R3Entry](../../manor-mystic-realm/independent/R3.md) 02～12 六步扣 18，陷阱 16+26+15+15，余 210，重启保持，库存一直 0。
- **190003、190004**　主线七笔分别 50 石和 21 卷。两池每次非免费抽 1 卷，竞技场兑换 5002、5003、商店 406 等见关联。1,426 条等级消费与原表一致。[MW079](../../relic-system/INTEGRATION.md) 原档 21 卷加免费 1 次共 22 抽，付 5/5/10/10/20 石升级后重置返 50，再启冷却仍在。[材料合成](../../relic-system/ACCEPTANCE-R2.md) 200 金和 10 石换 190002×2，取消不变。复用[收尾结论](../../relic-system/closeout/ACCEPTANCE-C1.md)，不重复签收。

其余消耗按 consumers.csv 逐项关联。素材池出现、付费权益、周期产量和自然经济充分性分别判定。以上未识别需新增消费者或补给的主线硬性缺口。历史无法证明的来源不当作自然补给。旧档交易仅覆盖各自版本和列明边界，本次自测及正式独立复核另行记录。
