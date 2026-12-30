# MW-030 主线能力和递归关系

2026-12-30 开发核验。基线 1cc5c2d1b，沿用工作区已有的 12 月 29 日工单种子及审计程序。保留 [12 月 3 日能力规划](../../development-tasks/CHAPTER-CAPABILITY-PLAN.md)、[12 月 18 日审计](../../mainline-dependency-audit/README.md)、[补单依据](../../development-tasks/AUDIT-FOLLOWUP.md)及其历史时点。新的[校验清单](snapshot/validation.json)对应联合签收前的只读查询，数据库后续回读由联合交付单列。MW-030 原进展和完成证据均为空，未发现历史专项验收轮次。

## 四项验收条件的开发核验

1. **位置归属通过。** [逐位表](snapshot/tasks.csv)按 tbchaptertask.TaskId 的真实数组顺序，逐一匹配 TaskChapter、Task、原表、已有[源 Excel 证据](../../joint4282/matrix/tasks.csv)和 PostgreSQL 的 original_task_ids。六批整段拼接完全一致。054、078、055、056、052 分别有 63、33、88、145、418 位。057 保留末章 7 位，未派发。113 和 114 后继均为 0。共 754 位、43 类、5 种参数形状、15 组。
2. **机制与配置分列通过。** [能力优先级](snapshot/capability-priority-queue.json)按首次出现排组和条件，保留首次位置、生产者、原始运行依据、适用范围和未派发位置。[机制工单](snapshot/mechanism-work.csv)涵盖早期系统、增量、后续系统交付和旧集成项。[章节内容](snapshot/chapter-content.csv)列纯配置范围及终验。071、073 是资源铺量，另见[全工单](snapshot/tickets.csv)。无新增主线机制缺口。首个 ForgeAnyEquipment 的 63828 为配置证据，业务实测为 [MW-051 打造及重启](../../mainline-chapters-41-113/evidence-reuse.csv)，不能推算到每次领取。三类仅末章首次出现的条件有独立机制实测，尚缺正式派发。
3. **批次依赖、范围和证据通过。** 六批保留实时 definition.scope、acceptance、depends_on 和 completion_evidence。历史辅助、自然、静态及分段实测以各批证据限定。057 仍待验，未提前生成通过证据。全库 87 单，64 done，12 planned，6 in_progress，4 review，1 blocked。057 递归前置 80 张，当前直接未完 053、083，间接未完为 14 张早期单。030 是维护单，依赖 025，未改成 057 的直接前置。
4. **递归维护通过。** [入口明细](snapshot/entries.csv)含 1,045 条引用，章节 754、每日 18、活动 267、支线 6。去掉每日两池重叠 7 位及活动 20、21 的各 91 位，纳入 754 主线、11 每日、85 试炼、6 支线。[原任务边界](snapshot/task-boundary.csv)覆盖 tbtask 1,397 条，另有其他活动 91 条和四类入口以外 450 条。每次重跑实时查询整张表并与本地完整定义比对，核依赖闭包、环和悬空引用，不固定工单数。新增主线缺口必须先建正式单再更新映射。[本次边界](snapshot/issues.csv)均有现存正式归属。

## 如何追到生产者

- [任务](snapshot/tasks.csv)的 parent、children 是活动关联，system、recursive 和 producerTickets 是业务分支涉及的能力。originalRefs 按库内原任务 ID 反查，也会包含奖励来源和开放门槛。只有 [tickets](snapshot/tickets.csv) 的 direct、recursive 表示硬工单依赖。first 是工单第一个显式引用，未引用位置的基础工单留空。historical、history、preflight 字段保留原证据时点，当前结论看 proof、latestProof 和数据库状态。
- [系统](snapshot/systems.csv)含 56 组，[子能力](snapshot/features.csv)含 285 条，其中 27 组 134 条属于直接或支撑范围。通过 [43 类条件](snapshot/conditions.csv)、[516 条参数解析](snapshot/mechanisms.csv)、[地区](snapshot/areas.csv)、[建筑](snapshot/building.csv)追查资格。[开放](snapshot/unlocks.csv)80 条，18 项 HomeFeature 映射。[正式标量引用](snapshot/gates.csv)1,792 条，非主线为 6 支线及 10010、90513，后两者分别保留铁匠铺建造及教程战斗引用。featureCandidates 只是系统可用门槛，不能要求每项同时通过所有门槛。
- [导航和引导](snapshot/guides.csv)递归核正、负分支和 NeedSave，主线原 1,107 节点，正式 1,103，62202 沿用批准改绑。150005 的 1028007 正向指向不存在的 1028008，原表与导出各命中一次，属于同一缺口，归 MW-081。[外部条件](snapshot/external.csv)16 类 64 位，[延期目标](snapshot/deferred.csv)226 条，保留历史依据。1,260 个[配置明确文件](snapshot/assets.csv)均存在。运行加载和像素表现按各自签审范围引用。
- [物品](snapshot/items.csv)314 个 ID，[资源关系](snapshot/resource-edges.csv)724 条业务字段引用。按 grants 查实际任务和阶段，outputsSystems 查来源系统，inputsSystems 查消费系统，indirectInputs 按同记录投入递归并排除自身，legacyIndirectInputs 保留旧算法。resourceCandidates 为候选路径，包括门槛、退还及备选池，不能加总为实际消耗或初始供给。核对 [MW-082 的 226 份输入哈希](../../joint4282/matrix/inputs.csv)和 806 笔奖励槽位，34 件主线物品及 5 件关键消耗另有实际用途、客户端方法和凭证。76024 无可达用途依据，70044 和 83035 没有主线必需的补给缺口。
- 61431 经 61316 开放，当前页面呈现后按 OpenSystem(1) 观察。61423 经 61422 开放，90001 有效领取后记进度，单开页面和阶段箱不计。沿 [037、040](../../joint3740/ACCEPTANCE-R1.md) 追到 [079](../../relic-system/closeout/ACCEPTANCE-C1.md) 的 80010 与 90041～90049。1024 要求 63213 和开服第 2 天。原 RelicProxy.RelicDrawRequest 成功响应后处理，本地 HomeVillageEntity.TryDrawRelic 在候选中同笔提交库存、ObserveDaily 和 ObserveRelicTrial。试炼读 CountOwned 的实际等级和品质。两池、46 件见[明细](snapshot/relic.csv)，主线供 21 卷、50 石。150002 仅提供生产接口。
- [080](../../mw080/ACCEPTANCE-R1.md) 保留 80007、90032～90035 原链，WorldBtn 到领地，9004003 缺目标退出，采集和升级由玩家完成。80011 无跳转。90050、90065、90081 按原签审区分升品展示与真实达标。每日和试炼按各自周期核动作，80002 的集结扣费与主线同名条件的历史胜次不同。阶段门槛和奖励见[阶段](snapshot/stages.csv)。
- [042、082](../../joint4282/ACCEPTANCE-R1.md) 的真实周界与英雄激活证据通过。原 TaskProxy.TaskReceiveRequest 在回包按 HeroActiveEffect 分离展示，本地沿用发奖和持有状态的原子提交。开发参考 GamePlugin.ReadConfigFiles、TryGetExcelFields 使用 IConfigData.GetName 定位静态表。目标框架 XRes.LoadBundleAsync(string, Action<AssetBundle>) 负责包加载，本工具只读正式导出，不替代运行加载。源码漂移检查 stale，未刷新基线。未修改 Unity 或资源依赖。

## 复跑和业务自测

从 Miniwow 目录执行以下命令。第一条生成本目录忽略的 current/，使用临时目录运行工作区现有 mainline-dependency-audit/audit.py，保留该工具的历史输出。传入 `--snapshot 新目录名` 可另存快照，已有目录拒绝覆盖。第二条需要本机保留的各专项历史原件，重新执行其只读核验，将重算报告留在内存中与已有 CSV、JSON 按内容比较，不改写历史。

```powershell
python -B -X utf8 tools/joint83030/audit/maintain.py
python -B -X utf8 tools/joint83030/audit/recheck.py
```

本次重跑 379 个输入哈希和 24 个输出哈希相符，历史业务复算六组通过。079 免费抽、扣卷、重启归零。080 校验 20 片、9,255 帧、940 个手指样本、128 次有效点击，含命中和 PTS。037、040 窗口账本、重启及四档尺寸，另核 8 份隔离 SQLite 与 16 次历史进程的 200 项断言、85 条试炼投影及 3,654 条历史断言。042、082 核 8 次周期账本、英雄 138 和 60753 单份收据。以上是历史原件复算，不增加专项验收轮次。正式独立结论另见联合验收。

## MW-053 下一批

[数据库](snapshot/tickets.csv)显示 050、059、042 已 done，053 仍 blocked。保留 050/053 领地段 R6、[D-PRE 与 053](../../mainline-preflight-mw053/ROUNDS.md) 共 3/3，以及[历史收尾](../../mainline-history-closure/DELIVERY.md)的适用范围。下一批需另获第 114 章受控派发及末章独立验收轮次授权。先核 083、旧档、113 锁定预览和 113 已领全与未领两种合法检查点，核补发一次及防重。再按[末章契约](../../mainline-preflight-mw053/DELIVERY.md)实测。

- 64221 按地区 20 随机胜次历史，含激活前。64222 本人自采或防守到账，64223 本人进攻获奖。
- 64224 激活后仍在助威且受援方胜，撤回、败局及自己获奖不计。64225 常规招募每成功订单一次，重复转片也计，成本倍率不放大次数。64226 竞技场战报入账，胜负均计，准备、取消、回放不计。分别核 manor.activeCounts、taskCalls、arena.activeCounts 的 0→1→2→3、封顶、旧档、错参、防重、真实重启和指引。此三项正式联验后才可签 053。
- 64227 按激活后打造入库件数。七项各 3，每项奖励 70001×10,000。全领停止且无循环，复登保留已领并清空任务提示。057 最后验收，保留 081、084～087 独立边界。本次没有开启第 114 章。
