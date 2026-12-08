# 旅店配置机制与最小合并

2026-12-08开工阶段，B先做只读研究和配置工具输入，当时尚未写Excel或正式导出。此句描述研究阶段，不是当前交付状态。现M已完成最小源表修改、正式e2cs导出和原生资源制作，final01已冻结6710文件；R独占Unity，并已独立通过200级/1050Goods/150批准修正/150零秒的纯配置审计。完整业务和UI验收仍由R继续。B本次收尾只读核文件并更新未冻结报告，未操作Unity、Computer Use、源表或产品源码。

已读根/产品AGENTS、Miniwow项目技能、用户列明的计划/路线第3～6节/流程/依赖审查/既有旅店与成长、购装和税金交付。采用Oathx旅店开发/验收、共享规范、源码学习CONFIGURATION/SYSTEMS/FRAMEWORK/AUTHOR-STYLE及Core/Entity/Widget/Widget Extension。实际执行漂移检查：stale，559索引文件；没有刷新基线。旧文档定位仅作导航，以下核对了实际消费方法。

|实际原方法/数据|开工实现与缺口（非当前签收状态）|状态/提交所有者与配置接口|验收依据|
|---|---|---|---|
|`ConsumableProxy.GetGoodUseValue`（329行）按ResponseEffect长度−Goods数+原顺序取恢复|旧`BuildingEntity.GetService`只取首项；原6档首项索引−1，旧导表记−1并拒绝|本次批准仅旅店六档为5/5/15/50/80/100；`HomeBuildingGoods`保留原数字ID、Order、MaterialID/ProductID/BasePrice，150行由−1改5。医院未批准项不改|200级、1050旅店商品均逐条与原表比对；1/11/21/31/41/51机制代表及0秒服务实跑由R签|
|`GetGoodPrice`（337行）`Mathf.RoundToInt(CraftPrice*(1+PricePct/100f))`|原`CheckGoodsNumAndPrice`（386行）预筛只看基础价，不能照抄为最终支付|最终加成价格由Entity在到店提交时重验。源表BasePrice/PricePercent已有完整值；不另存最终价|本人不足、加成价高于基础价、价格中点取整；绝不能扣玩家钱包或出现负本人币|
|`GetGoodUseTime`（318行）`item.Time−CutCdSec`|高等级首食物实际0秒，不设至少1秒|`HomeBuildingItem.UseSeconds`与`HomeBuildingLevel.CutSeconds`消费；已付费deadline和冻结恢复值归唯一村庄事务|51..200共150条0秒组合，无负秒；0秒实际服务、到达付款/完成防重由R验|
|原`OnFinishUseConsumable`直接消费服务端stamina，无本地整数舍入算法|主英雄百分比与非主英雄dispatch原整数单位不能混用|用户2026-12-08新增批准：非主恢复量=`CeilToInt(capacity*recoveryPercent/100f)`，与原dispatch.stamina相加并截到唯一上限；capacity=5时5%与15%均恢复1。主英雄仍按原百分比状态增加并截到100。该整数规则是本地批准，不能宣称原服务器算法|R覆盖小容量/低比例、上限截断、恢复前后唯一dispatch状态以及真实再次出发；不能重建dispatch或投影填满|
|现Explore.InitialPower对主英雄按`FloorToInt(percent*InitialPower/100)`取得原单位|31级15%/51级5%恢复后，原单位仍可能为0；只按percent≤0触发自动Rest会停死|M已将自动耗尽判断沿相同配置换算原可用单位，保留主percent真值。低档主英雄须再次真实付费服务，直到原单位可出发；cap5时31级两餐到30%、51级四餐到20%，不是补100%|B发现并复读源码修复；规则Probe明确声明夹具，R独立验证31/51主英雄低档多餐、本人累计付费与再次出发|
|原`tbbuildinglevel`60017001..60017200|现Excel已有全200级及全部Goods；不能重建覆盖成长新增铁匠/图标字段|每级PricePct=3×(等级−1)，容量均3；1..10/11..20/21..30/31..40/41..50/51..200分别1/2/3/4/5/6食物；第6种为77016→77116；51后不继续滑动配方|原表全量读，不将代表等级当作自然升级全部通过。地图条件是现有唯一Explore地区输入，未来地区来源尚未自然完成|
|`UIConsumableShopView.OnClickMaterial`（460行）Craft ACK成功后开始3秒条及0.5秒原料飞行|手动1原料→1成品沿已批准适配；不能把3秒动画结束当第二次经济提交|既有`HomeInnSetting.MaterialCount=1/OutputCount=1/CraftSeconds=3`；新增`FlightSeconds=0.5`，Widget只表现；提交归村庄聚合|库存提交与飞行/进度条分别核对，关页清表现不撤销已经落盘的制作|
|`RequestGetAutoCraft/RequestSetAutoCraft`（278/290行）、`tbglobal.AutoProductionQty=10`|客户端原方法只有开关协议，没有恢复服务端生产算法|新增`AutoTargetCount=10/AutoBatchSeconds=3`。每3秒一批1:1、按原顺序补到目标、缺料暂停补料继续、关页继续、退出不追产是2026-12-08本地批准规则；工作所有权/提交归M实现|自动目标、节拍、并发提交复核、持久开关/工作归属、退出不追产，由R独立实跑，不以本配置工具签运行通过|
|`UIConsumableHero.SetHero`使用`tbhero[heroID].BodyIcon`|现RecruitHero仅6人，没有主125；不能用未必存在的RecruitHero读取所有身份|复用已有57行`BlacksmithHero`身份展示表，追加`BodyIconPath`；当前可拥有7英雄复用正式BattleEntry/Images原BodyIcon资源，无复制图片、无新增身份真值|125/127/129/133/138/139/143原图路径与实际资产逐一匹配。其余50人的Body资源未导入，不伪造可用路径；未来配置时随真实资源补齐|
|原`BuildingHeroStateRestQueue.OnEnter`分别提示满员/缺钱/缺货，Rest到店复核并开始消费|不能把UI数字容量3称为真实消费者|语言表16条稳定常量，30515..30530；RestWait/Rest点由HomeScene序列化Transform绑定，不重复存Setting坐标|UI名单/服务头像/反馈必须由真实英雄ID投影；容量、等待、补货唤醒及身份由R数据+视频互证|
|`BuildingGameMode.HandleNotification(TriggerEnterBuilding)`→`BuildingPlayer.ReceiveResAnim`→`BuildingProxy.RequestReceiveBuildingGold/OnReceiveBuildingGoldNotice`|真实玩家进入范围、StoreRes>0及未在领取时触发；不是消耗品内页即时提币|现医院`HospitalSystem`和`UIHomeHospitalEntry.FlyIncome`已有同源5金币表现，可窄复用；每0.1秒起飞、每枚0.25秒二次Bezier，0.5秒时请求提交，不等最后0.75秒。Inn沿唯一村庄事务扣待收/加玩家币/落领取收据，之后真实`ReceiveBuildingGold(60017)`观察|重复/迟到/卸载不重发；飞行开始之后新增营业额保留在待收。世界金币、实际账本和收据互证；内页按钮若保留须继续原到店过程，不能在页面覆盖世界时隐藏执行|

旅店升级原条件共有MapId×15、ChapterTask×4、GuildLevel×1。`60017011`需要61428（切区任务），方向不可倒置。开工时`BuildingEntity`仅识别6/7/8；final01已识别MapId并消费唯一未来解锁集合接口，缺源保持locked。15条旅店MapId的DescriptionTextID引用原地区完整“到达{地区名}”句式，UI不再把区域ID查询为任务ID。显示描述不授予地区解锁；高等级声明输入与自然合法链区分，不扩成完整探索/建筑系统。

配置加载实际核对reference与target `GamePlugin.ReadConfigFiles/TryGetExcelFields/GetConfigTypeName`：继续cfgBundle→TextAsset→IConfigData→生成的public static readonly Excel字段。M按源表先改后正式e2cs完成配置安装，没有手写Config生成类或bytes，也没有更改加载框架。

## M执行入口

`collect_contract.py`只读原表和当前源表，生成`contract.json`与`level-goods-matrix.json`。`merge_source.py`默认只生成`planned-actions.json`（目前176项），不修改Excel；M在共享Editor排队后运行`--apply`，逐项执行正式UnityCLI Excel dry-run/write。新列的三行e2cs schema沿既有成长批次已记录的header-only fallback追加，业务数据仍由CLI写入。该脚本保留原3源表字节备份、SHA、完整单元值快照、每笔CLI原始结果，完成后核对非目标已有值未变。

不运行`tools/hospital-ui/build.mjs`全表重建：它会删除成长批次增列/铁匠配置。既有正式导表入口`tools/town/export-scene-config.ps1`包含`hospital-ui/verify.py`；本次仅放行这150条有批准依据的5恢复并保留医院−1检查，再接入本目录`verify_export.py`，没有关闭旧验证。

M追加授权后，旧`tools/inn-ui/configuration.py`的旅店重建输入已同步六档批准映射、八列Setting、16新业务文案，以及DescriptionTextID和15条原地区完整条件句；本轮没有执行旧collect/build。业务文案由该模块单一维护，地区描述读取独立审定contract并核原表名字。新输入仍保留150条原responseIndex=-1的事实记录，在旧名`unresolved`的来源集合中明确标`resolved=true/recoveryPercent=5/resolution`；其余医院150条未解析。验证器兼容旧manifest原−1和新manifest明确5，仍逐一核原300负索引ID，不能因本地修正抹去原资料事实。

本次最小合并的schema-only openpyxl保存会将原G33/83008与G35/83003的空字符串写成空单元；已用备份内存往返定位，未把这种归一默认为可接受。`restore_empty_cells.py`只取本次backup两个原c节点恢复，保持其余worksheet XML原字节并重验原baseline；M独占执行，原失败与修复收据保留。

M完成两节点恢复后，B再只读调用原`verify_preserved`：三源表所有非目标已有字段值精确保留，原字段仅150个批准RecoveryPercent改变。报告`post-repair-source-validation.json`附本次源表SHA。此结论不免除正式导表/编译/运行/独立验收。

收入的原世界挂点：`BuildingGameMode`传PeopleBubblePoint+Y2.5，`BuildingPlayer.ReceiveResAnim`再减Y1，所以实际源为PeopleBubble+Y1.5；终点玩家+Y1，控制点是中点+Y2。原`BaseBuildingController`用餐开始在tipsPoint+Y0.5显示本次营业额，`BuildingPlayer`领取成功在玩家模型+Y2.5显示金额；均用`UIMoneyFloatCom.Show(0, value)`及原`in`转场，正数前缀+，完成关闭。原被动人数、待收标记和这两种金额反馈已提示A/M逐项核实，不能只有账本正确。B未修改相关产品源码或将检查签作运行通过。

`verify_export.py --output <SceneConfigExport/output>`逐条比较200级/1050Goods、成本/条件、原图标、已安装七人Body资源和16语言文案；不传--output时检查正式Assets导出。它不写产品，成功只代表数据/资源引用一致，业务、动态和代码验收仍由R完成。

固定文案的占位参数见`contract.json`。新增ID采用30515..30530并先检查当前占用，已有别名保持原NumID，禁止覆盖别的文本；导表语言保留按现有保护机制执行。原始源文件SHA保存在contract，不把哈希索引当作全源码审阅。

## final01正式输入与批准恢复接口

final01 manifest SHA256为`1671865a09f472511caaeb8da4b060af0fca8811767179689b19fc8833b10f91`。当前17份正式Excel、51份生成C#、49份正式bytes共117文件已只读核SHA与该manifest一致，索引见[FINAL01-CONFIGURATION-INDEX](FINAL01-CONFIGURATION-INDEX.json)。R的`configuration-final01-independent.json`已通过纯配置审计，并明确运行验收尚未因此通过。

用户2026-12-08明确批准的非主整数恢复为`after=min(capacity,before+CeilToInt(capacity*percent/100f))`；主英雄为`after=min(100,before+percent)`，仍用唯一百分比。实际反馈量为after−before。cap=5时5%/15%/50%/80%/100%分别为1/1/3/4/5原单位，上限截断后以真实增量为准。这是本地批准适配；原客户端只接收服务端整数，不提供该权威算法。主英雄按现Explore配置换算的可用原单位仍为0时，继续实际多餐，不填满、不重建dispatch；31级15%两餐到30%，51级5%四餐到20%的边界仍须R运行互证。

本候选已冻结condition contract/prepare/actions、layout build/rules、town exporter、hospital verifier、原生installer和ICON来源索引。两份直接传递依据`native-audit.json`及`hospital-ui/configuration-source.json`未在6710清单中；用途、当前只读SHA和覆盖边界见[FINAL01-SUPPLEMENTAL-INPUTS](FINAL01-SUPPLEMENTAL-INPUTS.json)。该补充只记录读取，不追加通过声明、不修改候选或冻结器、不使R当前有效自然链失效。若后续产品修复产生新候选，再由M纳入这两份依据。旧两空字符串修复工具作为历史原始附件保留。
