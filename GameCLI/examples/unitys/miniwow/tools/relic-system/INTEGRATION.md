# MW-079 业务集成记录

2026-12-30，第二阶段。数据库状态 in_progress。开发自测，不计正式验收。未操作用户正式存档、未进入 Play、未录屏、未发布。113 后继保持 0。

## 数值来源和决策

- [正式工作簿](../../config/propRelic.xlsx) 由 [配置工具](configure.py) 从产品研究表投影数值。UnityCLI 没有建簿操作，使用项目既有 Python 建簿方式。先预览，再新建，逐工作表执行 UnityCLI excel validate，8 张均成功。语言表外语列非空记录为 0，本次模块独立 e2cs 导出未替换语言表。后续全量导出入口为 [export-scene-config.ps1](../town/export-scene-config.ps1)。仅模块导出做过实测，全量导表脚本没有执行。
- RelicSetting 1、RelicPool 2、RelicDefinition 46、RelicLevel 1426、RelicStar 276、RelicSet 16、RelicSetEffect 96、RelicAttribute 57，共 1920 行。[安装核查](verify-installed.py) 对照源簿、研究数值、正式 bytes 及生成类与 meta 的存在性。保留原数值键，套装档位采用套装 ID × 1000 + 最低星级作为投影索引。
- 2026-12-29 和 12-30 用户确认的本地规则见 [阶段记录](README.md)。补充确认了普通碎片和材料每次 1 个，整件重复按合成数量转换，只有满星后的多余碎片可以按 1 比 1 换成对应品质残片。服务器实现未证实。
- [双池概率矩阵](probabilities.csv) 给出 100 种分支的精确分数与小数百分比。每池 23 个整件、23 个普通碎片和 4 种材料。实际外层合计各 10002，每池概率和严格为 1。说明来源保留在 research/config-study/tables/tblanguage.json 的 RelicMap_Info，原说明数值与实际表不一致。
- 第一池 23 件从 11～30 级累计支付 220 个 190003，配置返还 270 个。已按 2026-12-30 用户确认保留全部 [460 行返还差异](reset-differences.csv)，其他返还项与累计消耗一致。重置费为 70008 × 100，冷却 86400 秒。本地实现按藏品系统共享冷却处理。套装按完整成员中的最低星档取效果，当前等级与当前星级分别取对应档位，不叠加历史档位。这两项实现口径仍待正式复核。
- 开服采用首次创建档案时初始化的探索日界。旧档缺失时仍按现有探索迁移逻辑处理。每日任务池按建号日，成长试炼按原活动周期。未修改时钟。

## 机制与实测范围

|模块|已实现与核查|剩余|
|---|---|---|
|1024、抽取和支付|正式双池按 ID 建索引。实体校验任务收据、开服日、持有、价格、余额和请求版本。第 17 天实测池 1 开放、池 2 拒绝|未实测 22 日自然解锁、府邸入口及点按|
|库存与养成|合成、共鸣、单次及批量升星、满星转换、重置扣返和冷却。批量请求对选中不同藏品各升一次，整单成功才入账。地图用真实 unlockedAreas 判断|未实测全部地图与满级入口、原批量交互和显示|
|属性及战斗|参照已有 ManorAura 和 CalculateEquipment，按职业匹配，合并同类型，快照冻结。[五职业与狩猎测试](attributes/README.md) 和配置试验分别核查计算、合成、套装、升级、升星、重置及重启|未进行真实窗口战斗、全部效果的独立动态复核|
|80010|首抽与先十连两条路径均使活跃目标完成。领取后跨进程重开无重复。日常门槛 30/60/90 未变|未实测动画中断、跨零点实点与领奖 UI|
|90041/42/43|当前等级至少 3，目标数量 1/3/5，按实体去重|未取得当期达标领奖证据|
|90044/45|当前等级至少 5，目标数量 1/3。旧档实升 5 级，确认过期不计|同上|
|90046/47|精确品质 0，目标数量 3/5|同上|
|90048/49|精确品质 1，目标数量 1/3|同上|
|导航和支线|核对 9009001～9009006 的表和导出。150002 可读取 relicDrawCount 及库存，不派发，不发奖|未接实点引导、弱引导遮罩和手指，不代签 037/040/081|

## 证据

运行目录均相对 client/Library/GameCLI/RelicSystem。原始日志按 48 小时规则保留，失败和待审证据按项目约定延后处理。正式验收、录像和 PTS 均为 0。未启动用户存档切换，无用户存档恢复验收结论。

- 正式客户端源码经 UnityCLI 编译，Console 错误 0。离线复验使用项目 tools/sqlite-save/compile.ps1，MINIWOW_OFFLINE 程序集 MVID 为 402ab8aa-d557-4830-aff3-42949b653518。离线工具通过反射调用真实业务入口，注册实际实体时绕过 Unity Editor 原生日志回调。没有模拟触摸。分区按 tools/save-memory/generate.ps1 与 tools/sqlite-save/mapping.py 重建。
- [检查点测试](storage/RelicCheckpointChecks.cs) 通过 tools/save-db/save_db.py stage 从 MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json 生成隔离目录。历史依据见 [第 113 章复核](../mainline-chapters-41-113/REVIEW.md) 及 [既有检查点哈希](../performance/phase2-oathx/cfg23a/analyze.py)。输入 SHA-256 为 7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55，查验 exactTyped、exactNamespace、backupActive 后再导入，未改原文件。该历史档自身使用过辅助资源，不宣称自然经济通关。
- storage-0352928287bd44d6a4a3e70731ad4d84 目录，-Checkpoint 五进程 55 条断言。未额外补给。第 17 天保留原 21 张卷轴，免费、付费、两次十连共 22 抽，未确认重传、收据重启、余额不足、80010 领取及再启动通过。随机获得 20008，按 5/5/10/10/20 支付，190003 从 96 到 46，再重置返还 50。重升一级后重启冷却仍在。试炼真实过期，未因后续达标补入封存奖励。
- storage-58485342c7854e1793e291c1744f832a 目录，-Assisted 23 条断言。先十连，再免费单抽。GM 真实接口补 190003 × 220 和 190002 × 10。实体逐级升到 11，再扣 100 个 70008 重置。190003 净增 50，190002 净变化 0，重复请求拒绝。
- storage-0ba1e2ac8d04404e9e5a905230e647eb 目录，[空库测试](storage/RelicCatalogChecks.cs) 和 SQL 中断测试共 53 条断言。配置试验使用预置测试余额，直接调用池与配方，未经过日期和章节门槛。双池单抽和十连、缺行旧库、回滚、跨进程收据、满星转换、套装、属性替换、星级保留及冷却通过。此证据不能证明第 22 天门槛已实测。
- catalog-final/attributes.log 使用合成整件池，260 抽覆盖 46 件，五职业结果一致。英雄 125 在狩猎事件 1 的生命、攻击、护甲从 100/20/8 到 1889/524/213，有战斗回合，旧战报不变。没有向用户存档写入英雄或战果。
- catalog-final/code.json 代码检查通过。2 条 OX016、11 条 OX017 和 307 条 OX020 提示。养成新增 5 条 OX020 对应缺地图集合、缺批量清单、缺返还、缺转换产出或缺成本时拒绝扣费。catalog-final/architecture.json 未通过，10 条条件编译覆盖限制，另有既有 MiniwowStore.cs 第 17 行引用 TaskSystem 以计算旧存档键。未更改历史键值、未调整规则。
- [9 组结算测试](tests/README.md)、[5 组养成测试](progression/README.md) 在更新地图条件和存档校验后重跑均通过。正式版未启动 Play，未签收。

## 只读复核与修复

2026-12-30 10:46 至 11:10，本段约 24 分钟，未合并更早阶段耗时。独立只读复核发现以下三项。尚无正式验收结论，未用任何轮次。

- 每日跳转与正式操作界面缺失，仍保留屏蔽。未提供界面源文件附件，没有用临时页面替代。没有真实点按、动画中断、引导、录制、逐帧比对或性能验收。
- 异常持有记录。已在 SQLite 反序列化后检查定义、品质、等级和星级索引。空库复测使用正式 ID，另对分离的内存样本验证合法记录和四种异常。
- 第 3 天前达标后离线至过期可能漏结算。到期首次封存按变更前的持有状态计算。先进行藏品交易时，封存和交易共用候选事务，已封存的活动不再改动。此处按实际持有判断，不要求第 3 天登录。复测覆盖到期后新增不计入，未取得提前达标后离线的正向实档样本。

复测程序集 803a2597-f307-4523-a31e-6e7af6873adc。storage-57e17064488e43d7af0f3d5e8fe9f843 空库 58 项和 storage-078c826f2b8c44bd90d890bff8ec2e3b 旧档 55 项均通过。后者抽到 30006，升至 5 级，验证过期封存、重置和重启冷却。post-review/code.json 指出 OX007，调整校验方法与构造函数的顺序后 UnityCLI 编译及 Console 零错误。post-order/code.json 通过，OX016、OX017、OX020 分别为 2、11、308 项提示。post-order/architecture.json 仍为 10 条 OXA_CONDITIONAL、1 条历史 OXA001。任务库核对 87 项，无缺失、变更或悬空依赖。仅更新 MW-079 进度。章节表和运行时 113 后继为 0，未派发 114。Unity 已停止，未启录。

### 本段临时输出清理

- D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicSystems9abe26c879d942d19999d90752b24130 已核对路径、链接、文件范围、跟踪、进程和独占读取，移除 57 个临时文件共 19741019 字节。保留 post-review/offline-compile.log。
- C:\Users\Admin\AppData\Local\Temp\RelicProgressionTests-4cde4b22d9ff43868416a04514dc0dfb 已回收 148273 字节。
- C:\Users\Admin\AppData\Local\Temp\RelicProgressionTests-2df14f1ee9144a7b84c919fad30c1fcf 已回收 149289 字节。
- C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-929425ff0f4946fa9076a607cbe2224e 已回收 146007 字节。
- 清理后 D 盘约 95.19 GiB，C 盘约 116.48 GiB。保留未满 48 小时的测试输出、待审隔离库、未结缺陷证据和历史检查点。未动用户档及备份。

## 2026-12-30 11:20 至 11:27 追加复验

资源 inventory.py 重跑，30/30 个包、51 个图标、36 个动画与控制器归档文件和视频校验通过。没有导入原作 UI。正式验收 0/3。

### 旧键兼容与分支检查

- 再次运行 development 源码漂移检查仍 stale，未刷新基线。依据 development/client/Assets/Scripts/Systems/Login/LoginEntity.cs 的 StorageKey.For 调用和本工程 HomeEntity.OpeningStorageKey，改为 TaskCollectionEntity.ChapterStorageKey 在本模块按原直接成员表达式生成键。MiniwowStore 仍读取相同的历史键。初次编译 CS0161 已修复。离线空库 59 项通过，包含与 save_db.py 旧键的逐字校验，见 storage-bf2c4081678c4e00bb375439c433497a。旧档 55 项通过，见 storage-de9f5d22aa92438bafe2b59832b4129e。
- Unity 编译后 Console 0 错误。key-final/code.json 通过。key-final/architecture.json 的 OXA001 已消除。默认扫描因 10 个 OXA_CONDITIONAL 仍为 incomplete。参照 random-dungeon-resource-rollout/symbols.mjs 增加 [构建分支补查](symbols.mjs)。用原分析器对 684 个文件、22 个系统检查默认、UNITY_EDITOR、DEVELOPMENT_BUILD、UNITY_EDITOR 加 MINIWOW_OFFLINE、仅 MINIWOW_OFFLINE 五组条件，均零问题。见 key-final/symbols.json。补查只证明静态分析结果，不替代构建与正式签收。

### 试炼九项目标与重置

storage-8e56715a26c34cceacec86cbab69311a 试验发现 GM 不支持 180001，未修改白名单。改用抽取券后在全新检查点副本复验。storage-00439d5ee19548dc8fb9fbab21f87ead/assisted.log 共 59 项通过。辅助补给 190004 × 100、190003 × 360 和 190002 × 10，使用正式池 1 随机完成 61 抽。首十连达成 80010。五件分别升至 11、5、5、3、3 级。本次随机持有已满足目标，未触发碎片合成。

调用原 CaptureTrial 对实际持有做只读到期计算，90041～90049 九项均达标。11 级重置后 90043 由 5 降至 4，90045 由 3 降至 2，其他七项保持达标。扣费与 270 返还通过，重复请求拒绝。已封存的过期奖励没有新增，未改时钟、活动或任务状态。未覆盖活动期领奖及自然第 22 日。

### 临时项目与证据

新建旧键隔离测试临时构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicKey079c1285500876747a1b30cf855bfca2357
新建试炼投影隔离测试临时构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicTrial079c1bbc79e412048eb89f60f039ad8005b

上述两个临时构建经路径、进程、锁、链接、跟踪与文件范围核对后已移除，分别回收 19728249 和 19731837 字节。保留新鲜日志、未结证据及隔离副本，未动用户档。D 盘剩余约 93.48 GiB。

## 2026-12-30 11:30 至 11:40 抽取、属性预览和经济链路复验

按 development ShopEntity.LoadCatalog 的机制在目录构建时组织只读数据。沿用现有 RelicDrawPool 的两层抽取区间，保留精确分子和分母、单次产量与重复整件转换量，不从说明文案反推概率。RelicChances 返回缓存的不可变行。TryQuoteRelic 与提交共用 Price，按当日免费状态、收据和库存读取，不占用次数。PreviewRelic 用 VillageWrite.Relic 隔离候选、执行同一配方并调用 BlacksmithEntity.CaptureAttributes 计算已持有英雄的属性。只能预览当前可支付的单件养成，不支持批量属性预览。均为业务接口，尚无正式页面调用。development 漂移检查仍为 stale，211 项变更，未刷新基线。

本轮在 Continuous 下检查 3471 个检查点文件，含 63213 字样的 896 个候选具有相同的探索起始日和试炼周期，不能充当第 22 日或活动期证据。候选筛选不代表每份存档均通过收据核验。实际复验使用上文指定的第 113 章检查点和原文件哈希，日期按客户端读取为第 17 日。下列路径相对 client/Library/GameCLI/RelicSystem，离线程序集 MVID 为 a83c0a35-4af8-4e89-8c9f-e69fd54538a1。

|运行|断言|结果|
|---|---:|---|
|storage-ec5e249e56e04b2086ba00f3fab91eaa|61|空库、事务回滚、正式双池和精确概率对照。以整数交叉相乘核查 probabilities.csv 中全部 100 行和重复转换，验证同一池多次读取不重建。|
|storage-12787aa2c847458abf1fb6a526297226|77|未额外补给。预览免费、十连、锁池、非法请求、待确认、材料不足和重启。30005 实升 1 至 5 级及重置，预览与重新读取的英雄 125 属性序列化值一致。预览不扣费、不改版本，过期版本和重启冷却均拒绝。|
|storage-aac9097759be40e4a6efad977c834cb7|113|辅助用例，三进程。GM 累计补 190003 × 580、190002 × 230、190004 × 200、190009 × 175。通过随机抽取取得碎片，双件各升一星，30004 单件升至满星，验证第 2 至 5 星属性预览。重复选择、重传、满星混入批次均拒绝。满星后 3 个多余碎片兑换 3 个 190006，重启保留。原档地图 6 开放，地图 7 未开。升至 19 级后即使材料足够也不能升 20 级，余额、星级与版本均保持。|
|storage-7f6ee1f6c21c42a98ccf3b55690a5c5d|31|独立 -Economy 用例，无额外补给。聚落 16 级，406 扣 1500 个 70008 得 5 卷，428 扣 40000 个 70001 得 2 卷，419、437、447 非当前档位拒绝。竞技场 5002、5003 分别扣 60、40 个 70042，得 1 卷和 5 共鸣石。两次十连后重启，再免费单抽及 9 次付费单抽，库存 29 至 0，累计 30 抽。|

上述数字是各次实际运行断言数，含跨进程重复前置检查，抽取随机结果会改变后续断言数。不是正式验收，未取得活动期领奖、自然第 22 日、地图 7 和 8、实际 UI 操作、战斗录制或动态独立验收证据。未修改用户正式档。正式轮次 0/3。未进入 Play 或启动录制。

首次报价测试的局部函数作用域和 OX006 五条参数注释已修复。最终 Unity 编译 Console 错误 0，preview-final/code.json 通过，preview-final/architecture.json 因 10 个 OXA_CONDITIONAL 仍为 incomplete。preview-symbols.json 对 684 个文件、22 个系统的五组条件复核均为零问题。独立抽取逻辑 9 组通过。

### 输出清理

C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-c3268130b47e4773a7f9529f4957a2ab 已由测试脚本移除，回收 149359 字节。

新建抽取预览隔离测试临时构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicQuote0793dd4e981ba254189b75fdf4a93dca738

经路径、链接、进程、锁、文件范围和 Git 跟踪检查后移除上述构建，回收 19745925 字节。D 盘约 93.24 GiB。保留新鲜日志、待审隔离副本、用户存档与历史检查点。

## 目标模式下的藏品资源对照

2026-12-30 11:45。运行 python -B -X utf8 tools/relic-system/roster.py 生成 [46 件逐项对照](roster.csv)。通过 ID 连接研究表、已导出的定义、套装、概率和图标清单。逐项核实名称唯一、描述非空、碎片名与整件对应、图标同源和文件哈希。两个池各 23 件，16 个套装覆盖全部 46 件。保留描述长度和哈希供核对，不在审计表内重复整段文案。

当前 LanguageConfig 以完整字符串核对时，藏品名称和描述均为 0/46。TaskRewardDisplayConfig 中碎片 ID 也为 0/46。此处仅表明现有显示配置覆盖情况，不代表库存不存在，也不能据此增加发放渠道。正式 UI 未接，验收仍为 0/3。

## 2026-12-30 11:44 至 11:50 公共文本接入

- 按本工程 ShopGoods 和 CommonText.Get 的文本键约定，依次接入 46 个藏品名称、46 个碎片名称、16 个套装名称、3 个同品质残片名称。[标签脚本](labels.py) 对公共源表的隔离副本逐行执行 UnityCLI excel insert 的 dry-run 和写入，保留原行与顺序。追加后 validate 通过。Unity 域重载期间重复检查出现一次 unauthorized，编译完成后复查通过，新增 0 行。
- 沿用 development 的配置导出方式以及本工程 tools/e2cs/Language.cs 的 ConvertLanguageText 和 GenerateLanguageXlsx。既有 8 张藏品表中，RelicDefinition 追加 NameTextID、FragmentNameTextID、ConvertNameTextID，RelicSet 追加 NameTextID。UnityCLI 不支持追加列，沿用 configure.py 的工作簿生成方法，先逐格检查原数值，再生成候选并通过 UnityCLI 校验两张变更表。仅同步安全比对后的三本源表和四组生成文件，未手工修改生成代码与 bytes。
- 证据根目录 client/Library/GameCLI/RelicSystem/TextStage，含 cli.jsonl、export.log 和完整导表输入输出。原有 4460 条公共文本、9513 条语言记录不变。新增 111 个数字键对应 110 个新增语言条目。全部 4571 条公共文本按 CommonText.Get 规则核对，数字引用均可解析，旧表空值 16066013 保持原状。最后一条 TEXT_RELIC_MATERIAL_190008 可解析。任务表验证保留既有 5 条未解引导引用，未修改任务文件。
- 正式安装后 verify-installed.py 通过 1920 行，roster.py 通过 46 件名称、碎片、套装及转换文本关联。Unity 编译 Console 错误 0，编辑器未进入 Play。未建立临时 Unity 工程或性能构建，保留导表证据。D 盘剩余约 92.83 GiB。
- 描述仍只有审计哈希。碎片名称通过 RelicDefinition 读取，未向任务奖励表增加发放途径。UI 展示与操作尚未实测。正式验收 0/3。
养成条件隔离构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicAvailability0797b1cc763f07e4c458c0bac275f259265

## 2026-12-30 11:51 至 11:56 养成条件和批量总价

- 参照 development/client/Assets/Scripts/Systems/Shop/ShopEntity.cs 的 ConfirmPurchase 分类返回资格、余额和容量错误。本地按 RelicRecipes 当前配方、未确认收据、活动门槛、地图和版本核对。源码漂移检查 stale 211 项，未更新基线。
- QuoteRelic 和 QuoteRelicStars 为选择、确认时的只读查询，返回临时价格明细、返还、缺少的首个材料及数量、地图或冷却。不要在每帧遍历所有藏品调用。提交不接受界面提供的价格，按相同方法重新计算。批量升星按选中集合汇总后判断，仍以一次村庄事务提交。后续仍需正式界面展示、红点策略和交互验收。
- 离线程序集 55709c17-efcb-442f-8164-3ac743e337d3。storage-ccb8548d5a354d29a88d1baf80c319ba 空库 61 项。storage-c746d4f759514cfda19bff3219b02d7a 未补给旧档 86 项，核实合成缺口、未持有、非法 ID、过期版本、待确认、无共鸣等级和重启后冷却。storage-fcc91186c03c44a5a345d83e8df72374 辅助旧档 131 项，核实 11 级返还数、已持有、未满星、满星、转换数量、地图锁定及批量总价。GM 共补给 190003 × 580、190002 × 230、190004 × 200、190009 × 184。两件各需 20 颗升星石，剩 20 时分别可升级，批量显示缺 20，拒绝后库存和版本均保持。
- batch-quote/code.json 通过。Unity 编译后 Console 错误 0，未进 Play。batch-quote/architecture.json 因 10 个 OXA_CONDITIONAL 仍为 incomplete。batch-symbols.json 的五组条件均无架构问题。正式验收 0/3，未改变任何任务定义。
- 上述临时构建核实路径、进程、锁、链接及文件归属后移除，回收 19765119 字节。保留新鲜隔离输出与待审证据，未动用户存档和备份。D 盘剩余约 92.63 GiB。
竞技场战报隔离构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicArena079f251eea45b834151bf63ec6b99a29ff1

## 2026-12-30 11:56 至 12:01 竞技场正式交易与战斗属性

沿用现有 HomeVillageEntity.ChallengeArena、FightResolver.ResolveArena、ArenaRecord 和 FinishArena。development 参考只包含战斗框架，项目实际 v4 战斗规则、阵容和战报由本地配置提供，源码漂移仍 stale，211 项变更。没有替换结算、伪造战报或改动战果。

- [竞技场实测](storage/RelicArenaChecks.cs) 在同一 113 章检查点的独立副本中执行。运行 storage/Run.ps1 -Arena -AssemblyPath 对应离线编译目录。首次 storage-894f75c795144b2384caaf7cc60779bb 缺少 MonoPosixHelper，测试进程 PATH 加入同一 Unity 版本的 EmbedRuntime，结束时恢复环境，未改正式压缩代码。
- storage-a44dace2b836434f82adc9a4c6d9d037，程序集 cf537b35-8468-45b5-bf86-2df8cd6f9ad3。三个进程 54 条断言。五人阵容 127、125、129、133、139，使用旧档既有决斗凭证，每次扣 1。竞技场第 8 场后，第一池正式抽取 60 次，其中 GM 补给卷轴 40 张，取得 30006、30004、30005、30001、20005、20003，激活套装 2。第 9 场后重启，验证两份归档内容不变、战报确认只成功一次。两个对手为 1041 和 1045，不比较伤害或胜率。
- [战斗属性差值](attributes/arena.csv) 来自真实归档。对照英雄等级、星级、技能、装备和基础属性均未变。按职业、当前等级、当前星级和套装独立重算，五人所有加成差值均吻合。[审计脚本](attributes/audit.py) 接收该运行目录，也可不带参数检查 [静态效果消费矩阵](attributes/consumers.csv)。57 项属性对应 28 种类型，6 种基础及百分比类型进入装备和基础数值计算，22 种经冻结快照进入战斗机制。矩阵记录代码引用，不代表每种特效均在两场战斗中触发。
- 两份原始报告 SHA256 依次为 AA35271D1944BE9200205154BF6EBFCDACAA548771F83934C01F998C5E3BDC27 和 BFA4501EAD92B90F021E0A727DCBDA5747D98142A5C6B86C752FFEB84D06E136。正式验收仍为 0/3，未执行窗口录制或 UI 操作。未动用户存档。
- 上述临时编译目录经过路径、链接、进程、独占读取、归属和跟踪检查后已移除，回收 19771249 字节。D 盘剩余 92.53 GiB，保留近期测试及未结证据。
图鉴状态隔离构建 D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicBadge079f6ffd7b758d04bb7a63ace2f086d1981

## 2026-12-30 12:01 至 12:05 图鉴状态、红点及套装复验

对照 RelicProxy.RegisterRelicRedDot、CanCompose、CanLvUp、CanUpStar。development RedDotSystem 以作用域刷新界面，本项目未安装其通用系统，沿用本项目实体标量查询，未另装全局管理器。漂移检查 stale 211 项。图鉴按池和品质一次索引，返回只读成员。100002 表示可合成或可升级，100003 表示可升星，100004 要求功能开放且满足十连卷轴需求。免费单抽不单独触发。ReadRelicSet 和实际战斗使用同一函数计算持有数与生效星级。以上是数据接口，尚未绑定视觉节点和页面刷新事件。

离线程序集 316681fd-37ee-422a-b744-759c73500dcf，运行目录相对 client/Library/GameCLI/RelicSystem。

- storage-7e7d7d30245144db88003f5131c4e685 旧档 94 项。21 张初始、10 张边界、0 张耗尽；持有 0 和 3 件以及重置后 46 件图鉴分组与资格对照，16 套持有数与星级一致。
- storage-a7ac76147a6c403ea06de9f1ad12ce07 经济用例 32 项。跨进程剩余 9 张、免费单抽尚在时 100004 不亮。
- storage-09fa71018f5840e2a54d51447d86238a 辅助旧档 125 项。补给 190003 × 580、190002 × 230、190004 × 100、190009 × 215。持有 10 件，30005 满星及地图 7 受限时两类单件提示与实际资格一致。
- storage-fab6f477a6c74bcbbe75afc939f8ca52 竞技场 48 项。补给卷轴 10 张，30 抽后持有 5 件，原队伍五人战斗属性提升，跨进程战报一致。
- badge/code.json 通过，Unity 编译 Console 错误 0，编辑器未在 Play。badge/architecture.json 仍有 10 个 OXA_CONDITIONAL，badge-symbols.json 五组补查零问题。正式验收 0/3。
- 上述临时构建在核对路径、进程、锁、链接、Git 跟踪和文件范围后移除，回收 19776993 字节。D 盘剩余约 92.44 GiB。保留新鲜日志、待审隔离副本，未动用户存档。
