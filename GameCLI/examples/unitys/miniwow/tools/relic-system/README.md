# MW-079 开发与核查记录

**MW-079 已完成。** [收尾独立验收第 1/3 轮](closeout/ACCEPTANCE-C1.md) 八层通过，零阻塞。详见 [日期补测与修复](closeout/TIME.md)。原批 3/3 在当时因证据不足未通过，见 [独立验收与修复索引](ROUNDS.md)。首轮送审前的记录见 [实装与窗口验证](WINDOW-REVIEW.md) 和 [业务集成记录](INTEGRATION.md)。下文保留早期阶段的核查结果。

## 初始静态核查

2026-12-30。仅核查已有数据，未形成 Unity 候选。独立复核范围限数据库依赖和签收资格，正式验收 0/3。该阶段工单为 planned。076、056、075 均 done。037、040 仍 blocked。150002 的派发和奖励归 081。

在 Miniwow 目录运行 `python tools/relic-system/check.py`，依赖 openpyxl。读取 research/config-study/tables 和 config 下现有 Excel，不连接存档。检查失败时返回非零。数据来源另见 [历史审计](../mainline-dependency-audit/FINDINGS.md) 和 [批准范围](../development-tasks/AUDIT-FOLLOWUP.md)。

|项目|静态核查结果|未验证|
|---|---|---|
|1024|63213、ServerDay 2。第二池 ServerDay 22。每日任务池用 CreateDay 2|运行时开放时间与活动周期|
|双池|各 23 件，合计 46 件无重叠，外层各 10002，46 个独立碎片 ID，图标字段非空|实际资源、概率展示、交易和出货|
|养成|1426 行等级、276 行星级，按各自上限核索引。前五级 190003 用量 5/5/10/10/20，地图 1/2/2/3/3|重置、转换、套装、属性及战斗|
|主线|研究表与 propTask 七笔一致，190004 共 21、190003 共 50。113 后继 0|历史领取、存档与运行时派发|
|商店与竞技场|propShop 406/419/428/437/447 卷轴数量 5/2/2/2/2。propArena 5002 卷轴 1，5003 共鸣石 5|实际购买和扣费|
|任务|80010 目标 1。90041～45 等级参数 3/3/3/5/5，数量 1/3/5/1/3。90046～49 品质参数 0/0/1/1，数量 3/5/1/3。活动 5 有 85 个不同目标|实际计数、重放、到期、领奖|
|阶段与引导|每日 30/60/90，试炼 5/25/50/80/120。propTask 六节点成功后继连续，末端 -1|实点、遮罩、画面、录制|

2026-12-29 批准的归一化、每日一次免费不累积、十连扣十卷且保留免费、无额外保底、重复整件按合成用量转碎片（含同批重复）均为本地规则。未核实服务器实现。

development 源码索引检查返回 stale，未刷新。静态核查阶段没有编译、启动 Play、录制、存档读写、恢复演练或正式独立验收。不得据此签收。

## 2026-12-30 本地资源复核

在 Miniwow 目录运行 `python -B tools/relic-system/inventory.py`。依赖 Pillow、UnityPy 和 check.py 所用的 openpyxl。扫描本地普通文件，跳过目录链接和重解析点。校验方式参照 tools/prebattle-fidelity/recover-assets.py，未联网下载。

- [图标核查](icons.csv)记录 46 个藏品及对应碎片共用的图标和 5 个材料图标。51 个 PNG 均完整解码并通过 path-manifest.json 的 SHA256。抽取视频及 18 个动画和控制器对象的 36 个归档文件也通过 SHA256。
- [文件核查](cache.csv)按 DefaultPackage_106.202611191278.bytes 的大小、MD5 和 CRC 校验。25 个名称含 relic 的包和 5 个共享包全部匹配。缓存位于 client/Library/GameCLI/Continuous/cache106，清理 Library 会影响可用性。
- [依赖核查](dependencies.csv)记录 UnityPy 读取的容器路径和 AssetBundle 声明依赖。19 个特效预制体包、1 个含 FUI 和图集的包、4 个背景包和 1 个视频包均可读取。共享依赖涵盖材质、模型、动画、纹理和着色器。30 个包的声明依赖均能在集合内找到。
- 以上覆盖按包名检出的直接资源及声明依赖。未覆盖 FGUI 动态引用、跨包公共组件和字体的运行时加载，也未验证实际渲染或操作。抽取视频属于素材，不能代替实点录制。未改动 Unity 资源或用户存档，正式验收仍为 0/3。

## 2026-12-30 首阶段开发记录

首阶段状态为 in_progress，尚无可操作的正式入口。用户本轮确认 Miniwow 是代号，授权记录已写入 [项目约定](../../AGENTS.md)。本轮用户确认开服起点为首次启动游戏创建存档时刻。新档 HomeVillageEntity 构造时调用 ExploreEntity.InitializeAreas，记录首次建档的当地日界，ReadServerDay 按原有时区跨日。每日任务继续采用 createdDay，试炼采用独立 period。缺少历史时间锚点的旧档沿用 Explore 已有迁移口径，不能据此证明历史首次启动时间。

### 实现边界

- 参考 development 的 ShopEntity.LoadCatalog 预先组织静态数据，XEntityManager.QueryEntity<T>() 要求实体已装配。实际库存和存档由项目 HomeVillageEntity.Candidate、Commit、MiniwowStore.SaveVillage 负责。源码漂移检查仍为 stale，211 项 changed，未刷新基线。
- RelicDrawPool 支持材料、整件和碎片分支，按整数累计权重抽样，品质分组再按成员权重选择。整批预检余额和溢出，首次持有从共鸣 0 级开始，重复整件转合成用量。单抽共享每日免费，十连保留免费，旧修订及待确认状态拒绝新请求。没有额外保底。
- HomeVillageEntity.TryDrawRelic 接收已建立的池和门槛参数，检查已领取章节收据、任务状态和开服日。提交时 ObserveDaily 接收实际抽数，TaskEntity.Apply 按目标封顶。确认只清除待展示状态。CaptureTrial 在活动期内按当前持有统计等级下限及精确品质，已领收据仍独立保留。到期使用既有封存机制。
- SQLite 沿用 section 表和版本 1 的可选行，未修改物理表结构。缺行表示从未抽取，未抽取档不写空行，拒绝未知分区版本。通过 save-memory/generate.ps1 与 sqlite-save/mapping.py 重新生成复制、比较及绑定。未读写用户存档。
- 待接正式 Excel、配置索引及调用方，当前没有产品入口调用 TryDrawRelic。未完成 UI、导航、养成、属性与战斗、支线接口和活动实测。隔离测试使用合成输入，不能作为正式交易或正式验收证据。

### 验证与复现

1. 在 Miniwow 目录运行 `python -B tools/relic-system/check.py`。已额外核查 client/Assets/Data/Jsons/Excels 中 TaskConfig、TaskChapterConfig、TaskGuideConfig、DailyPoolConfig、DailyStageConfig、GrowthTrialSettingConfig、GrowthTrialTaskConfig、GrowthTrialProgressConfig。七笔主线材料、六个引导后继与表达式、80010 及 90041～90049 类型和门槛、85 项活动目标顺序、阶段门槛和 113 后继均通过。
2. [隔离规则测试](tests/README.md)使用普通伪随机序列和合成池，直接编译生产结算源。没有注入正式抽取结果。详见运行记录。
3. 先用 `tools/sqlite-save/compile.ps1 -Variant <本次唯一目录名>` 编译 MINIWOW_OFFLINE 程序集，再用 `tools/relic-system/storage/Run.ps1 -AssemblyPath <该目录绝对路径>`。测试在新的隔离目录用两次 Mono 进程执行，初始余额由合成空库提供。直接调用抽取规则和 MiniwowStore.SaveVillage，不经过正式 UI、开服门槛、HomeVillageEntity.Commit 或每日观察。验证缺分区档、收据写入时 SQL 中断的全单回滚、重试扣一次、跨进程重开、按收据对账和关闭防重。旧用户整档迁移及精确恢复尚未实测。
4. 第二次隔离记录在 `client/Library/GameCLI/RelicSystem/storage-cd24080da2e14b70a2fc766a984be748/` 的 start.log 和 resume.log。上一版目录为 `storage-ff1fe6db8f9941fdb725e56f2f6c6cb5/`。原始日志按项目 48 小时规则保留。构建目录为 `D:\sv_client\game-cli\GameCLI\examples\unitys\miniwow\client\Library\MW-DB-20261222\RelicDraw8592d91631854f119334eab2f4b8ad80`。
5. UnityCLI 编译完成，Console error 0。首次代码检查报告 3 个 OX035 和 1 个 OX007，已修复。全量 verify code 复查通过，527 文件，302 条 OX020、11 条 OX017 和 2 条 OX016 待人工判读。VillageCopy 的 288 条涉及复制及比较时的空值保留，新增分区也需要保留缺失状态。verify architecture 未通过，672 文件、22 个系统。10 条 OXA_CONDITIONAL 和 1 条 OXA001，后者为既有 MiniwowStore.cs 第 17 行的 TaskSystem 旧存档键。未改动旧键或规避检查。证据在 `client/Library/GameCLI/RelicSystem/checks-receipt/`。

### 独立开发复核与修复

独立只读复核发现两项风险。第一，抽取达标后未打开活动页面就退出，导致到期封存漏记。现已在抽取候选内按开放日及目标参数同步未领奖资格，只有变化才分离试炼分区。活动过期后禁止从过期后的新持有反推。时间边界仍需正式实测。第二，分区已存在但为空或收据结构损坏时可能重新获得免费机会。现已在读取时校验分区内容，缺行仍兼容旧档。累计成功抽数由 relicDrawCount 提供，独立于每日任务封顶。未派发 150002。

本轮约 10:22 至 10:39，未启动正式验收，未操作用户档。第三次隔离库位于 `client/Library/GameCLI/RelicSystem/storage-a148eccd18c34c66a5d3ba0908a82ada/`，start.log 和 resume.log 记录两进程 10 项断言。离线程序集构建已清理 19,677,410 字节。上述结果只覆盖抽取算法与存储，未实测整套活动与页面。未执行其他工单。
