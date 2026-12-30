# MW-082 消费端复核

2026-12-30。范围为开发期历史原件复读及内存业务自测。本记录不计入新独立验收轮次。未操作 Unity、个人库或任务数据库写入。与主操作者本次实点分开。复核过程中未发现这里需要修改的主线消费规则。

## 可复算证据

在产品根目录用 pwsh 7 执行。第一条读取 [48 份历史原件及其 SHA-256](verified.json)，按当前 Task、Totem 导表重算，脚本会在缺档或断言失败时报错。第二条执行 16 项内存断言，不加载任何玩家存档。编译仅输出单个测试程序、展开源码和日志，无独立工程或性能构建。

~~~powershell
python tools/joint4282/consumer/receipts.py
& tools/joint4282/consumer/unit.ps1
~~~

本次单元输出在 client/Library/GameCLI/Joint4282/consumer-5f8d99227b11440ba777e466363643cc，inputs.json 记录源文件、导表、引用和工具哈希，result.log 为原始结果。Assembly-CSharp.dll 的 SHA-256 为 a77787fa595300c89808a064c8654e9fc594e17d41fecf1a2a9ab66be1492487。脚本前后校验输入一致。对正式程序集用反射调用 GrantExperience、Advance、ApplyRefresh、AdvanceManorDay、SpendManor。恢复药水的判断和扣减直接抽取当次 ApplyManor 的 Recover 分支编译到内存用例，未调用外围 ApplyManor 的解锁、提交、保存或 UI。集市以当次报价字段构造独立确认，经验输入为用例输入。跨日用方法的时间参数，不修改机器时钟。JSON 往返只证明内存序列化，不替代完整重启。

开发参考源码漂移检查返回 stale，未刷新基线。development 的 ShopSystem.ConfirmPurchase 经 XEntityManager.GetSingleton().QueryEntity<ShopEntity>() 获取业务实体后确认和刷新，目标 XEntityManager.QueryEntity<T>() 缺实体时抛错。产品 ShopEntity.ApplyRefresh 由 HomeVillageEntity 在个人库存、时钟、商品世代的同一候选上处理，离线用例复用其实际方法，不使用 development 示例代币或服务。未变更资源、依赖、事件或持久化定义。

## 实际交易与限制

表中编号相对 client/Library/GameCLI，完整目录和哈希见 [verified.json](verified.json)。各历史分支分别核算，不能把不同分支相加证明自然经济。

|对象|实际证据和结论|
|---|---|
|30138|[自然链 C3](../../mainline-chapters-11-14/independent/c3.md) 及 [原片记录](../../mainline-chapters-11-14/independent/c3-media.md)。MW078 的 60644→60753 共三抽，先后新增 141、134、135，普通招募 3→6，一哨、160 钻。60753 手领 +10 金，自动激活 138 一星一级，物品余额零。原 191 的 pendingRewards 和 192 关层见旧审查，原 60753 落档时队列已空，60755 已装备 138。|
|31127|[历史专项](../../mainline-chapters-01-10/independent/r3-functional.md) MW054 的 243 给 20，262 令 127 升二星，唯一 127:1 扣专属 15、通用 0。后核 113 章档同键同值，未将该档辅助材料算成自然产量。|
|210301、210311、210321|[MW055 R6](../../mainline-chapters-15-26/independent/R6.md) 00061→62 领取 62102，00065、69、73 各扣对应图纸 1、76011 三十个及对应 76021～23 十二个。打造和出售计数均各加一，英雄 125 三槽实穿实例 62、63、64。|
|310411|[Plunder R3](../../manor-plunder-cheer/independent/R3.md) 00185→186 领 63002，00187 图纸 1→0、76039 17→5、76041 4→0，打造和出售计数各加一，125 防具实例由 95 到 99，MW052-R3-113 仍穿 99。两检查点间有医院和探索，故只对独立项目核差，76025 净减 29 不等于配方成本 30。村金净增 2855 与成交 3474 减成本 619 相合。旧提示提前见 [R3 画面](../../manor-plunder-cheer/independent/media-main-c-R3.md)，同机制 [R6 六次复验](../../manor-plunder-cheer/independent/media-main-R6.md) 通过。|
|76024|62102、62104、62105、62106 新增 6、6、6、6，四次打造均未扣，113 章仍为 24。原 UIForgeView.OnClickForgeBtn、GetMaxNum 校验 FormulaCost 及 Paper，不以描述替换材料。tbitem.Decompose 的 70001×100 仅是配置值，原 ItemProxy.GetItemsByShowType 两重载都要求 ShowAble，该材料为 false。UIBackPackView.OnRenderItem 的 operate=true 因此不可达。另两条显式可操作气泡 UICraftItemView、UIRelicDetailView 无该材料输入。ShowAble 与 Display 不同，原 UICommonItemBubble.Refresh 必须 operate 且有 Decompose 才给按钮。原 UIItemDecomposeView 算预览，ItemProxy.RequestDecomposeItem 成功后显示服务器返回物，不能据此发 2400 金。保留无可达用途的差异，通用背包扩展归 MW-087。|
|三圣印|原任务来源键 task:61507、task:62001、task:62201 在 113 章对应唯一实例 2、7、13，定义 10102、20102、30102，全部 inStatue 为真，610102、620102、630102 包内余额零。与同定义塔产物分开。|
|70043、70044|[分解与重启](../../statue-system/independent/R3.md) 中 1、4、5、6 合计 50+54+54+50，净返 70043×208、70044×0。MW055 R9 的 00111→112 实领 62401 的 70043×100，114 扣 40，部位一 10002→10003，强化累计加一。MW080 的 160423、160447、160511 三本实账显示 61507 实例 2 升品 10102→10103，70044 150→145→145，70043 保持 60。[该批升品精粹为隔离补给](../../mw080/DELIVERY.md)，原 90311～90316 和据点战宝箱不计当前主线自然来源。|
|70005|113 章档 52 笔实际经验收据，credited 共 3120，不进物品栏。该档未见单次入账触发升级，不能用就绪英雄等级证明经验升级。[原规则与消费者](../../hero-system/completion/EXPERIENCE.md) 对应离线 125 从 780+60 跨 800 升二级，累计 840 保留，重读拒绝重复来源和零经验。|
|70049|[集市专项](../../shop-market-system/acceptance/FUNCTION01.md) 的 070、073、078、095 复核，取消前后仍有 1，领免费品后 1，确认刷新后 0，世代 1→2，未另发物，重启保留。该专项旧隔离门槛见原报告。单元验证市场时段不补额度、86400 秒恢复 1、五周期不叠加、过期报价和空额拒绝、重读当期不再恢复。|
|70070|[秘境 R3](../../manor-mystic-realm/independent/R3.md) Entry 00002 初始 300，六步各 3，陷阱再扣 16、26、15、15，00008 至 12 均为 210，重启未回满。资源在 run.ap，未进通用包。战斗另扣和零额失败见同报告 Gate。|
|83035|tbmanorglobal.FatigueItem 每份耗 1 恢复 5，原 UIManorFatigueView.OnClickUseBtn 调 ManorProxy.RequestFatigueRecover。配置来源 tbpay 3105 和 tbprivilegecard 8 每次各 2，未推断免费来源。[实点拒绝](../../manor-resource-system/independent/media-R4.md) 与恢复成功分开。旧 77 项 isolated3.log 见跨日，未定位成功扣药断言。此次纯内存合成单位输入验证药量 2→1、疲劳 6→1，重读后再扣至零，再试拒绝。平行副本同日不变、隔日清疲劳不扣药。自然重置不需要购买药水。|

2026-12-30 查 Continuous 各运行 checkpoints 与 MW078、MW054、ManorResource、ManorPlunderCheer、ManorCampaign、RelicSystem、Joint3740 的 preferences、supply、shift、input 候选共 3708 文件，未找到可解析 home.homeentity.village.items 中持有正数 83035 的历史输入。此查找不证明所有历史都无该物品。未以合成单位测试冒充持药成功实点，也未通过个人库、付费、权益、补给或改档创造该样本。成功 UI 仍无本次证据。自然每日恢复和主线前进不要求使用药水。
