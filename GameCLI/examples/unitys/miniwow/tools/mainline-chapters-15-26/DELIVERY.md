# MW-055 与 MW-046 交付

## 2026-12-17 MW-055 专项更新

[修复与复验记录](REPAIRS.md) · [隔离证据索引](matrix/MW055-repairs.csv) · [代码与架构](matrix/MW055-repair-checks.json) · [工单回读](matrix/MW055-repair-readback.json)

本次只处理 MW-055。第 11、12 轮补核动态引导、地图退出、召集提示、招募升级和历史领取缺片。第 10 轮结论是当时的状态。以下原件及已有 88 项主链收据不变，前置阻断保留。

## 第 1～10 轮历史记录

2026-12-16，基线 44466fb7。联合验收 10/10（原 3 轮，追加 3、3、1 轮）。辅助链已完成至 62610，整单仍缺独立验收证据。两单均 blocked。第 27 章未派发，未开发领地。未提交、推送或发布。

|范围|已验证|未通过或未验|
|---|---|---|
|正式配置|88/88 原章顺序，承接 5、新接 83。末位 62610，26→0。62202 保留三枚圣印要求，按本次批准复用装配引导 1031001。62610 领取后完整重启仍在第 26 章，无后继派发。|无新增配表缺项。|
|历史档接续|四项旧档补 61505、待领手领、全领迁移。第 16～25 章 73/73，第 26 章 10/10，新增实领 83/83。|第 15 章 5 项为历史承接。新增中补库存前 10 项、库存辅助 31 项、再补两名英雄后 42 项。没有新档自然贯通结论。|
|联动|矿井 2～12、竞技场累计 7、付费强化 2、塔 15 层及一次激活后扫荡、三枚圣印、三店 6 级、墓地复活、村庄 7 级、12 人部署、三槽白绿紫蓝装、区域 3、旅店和医院各 21 级。|62202 导出为 1031001，已实装三枚并领奖，任务前往的动态引导未实点。R9 选区后的地图返回未实点，R10 从存档恢复主城并领取。|
|副本与搜索|16 场静态核查，202001 败战未计紫胜。202004 紫胜交税 156，胜前三次付费搜索、胜后一次。202003 蓝胜交税 210。62102、62107、62302 均实领。|关联的资源不足、取消、重复、恢复和画面仍缺完整证据，MW-046 保留 blocked。|
|独立复核|四档章页、模拟安全区、榜单切换、业务检查点和各轮媒体报告。R7～10 激活 Unity 后恢复更新。|R2 部分缺片，R5 的 61912、62001 领奖缺画面，R6 五段视频停滞。召集提示遮字和招募升级概率断行仍需处理。|

[十轮 88 项汇总](matrix/MW055-summary10.csv)逐位核对收据，含历史 5 项。保留[六轮](matrix/MW055-summary.csv)与[九轮](matrix/MW055-summary9.csv)快照。末档为本机 client/Library/GameCLI/Continuous/MW055-R10/20261216-135621-c287b33f/checkpoints/00034.json。第 26 章已全部领取，重启后仍无追踪任务。既有前段辅助、画面缺失、异常分支及 MW-078 依赖未消除。按授权在第 26 章停止。

## 交付索引

- [原始机制与导表](SOURCES.md)、[88 行](matrix/tasks.csv)、[引导](matrix/guides.csv)、[奖励](matrix/rewards.csv)、[经济和前置](ECONOMY.md)、[辅助差异](assistance.json)。
- [副本机制与资源](DUNGEON.md)、[16 场原生资源索引](dungeon-assets.json)、[唯一轮次与视频、CLI、恢复索引](ROUNDS.md)。
- [R1](independent/R1.md)、[R2](independent/R2.md)、[R3](independent/R3.md)、[首轮审片](independent/media-R1.md)、[二轮审片](independent/media-R2.md)、[第三轮审片](independent/media-R3.md)。
- 本机 client/Library/GameCLI/MW055 保留 export5.log、mine-expansion-plan.json、mine-expansion-apply.json、compile4.json、errors4.json、check-1797420773294-*、check-1797420943222-full.json 和工单快照。四系统代码检查通过。全项目 3 条既有错误及 22 条人工项，架构 9 处条件编译与旧版一致，未签全项目通过。Unity 编译完成，末次 Console 错误 0。原六次与追加七次保护恢复逐值和完整命名空间一致。原档与 MP4 仅在忽略目录。

第三轮快速分支检查点为本机 client/Library/GameCLI/Continuous/MW055-R3-fast/20261216-115256-e664f1e1/checkpoints/00004.json，未补给最近点为 MW055-R2/20261216-114129-211c57e8/checkpoints/00025.json。补录分支不取代这两个起点。后续需要独立授权的验收额度。不得把本批未验部分计为通过。

- 追加轮独立报告 [R4](independent/R4.md)、[R5](independent/R5.md)、[R6](independent/R6.md)，媒体报告 [R4](independent/media-R4.md)、[R5](independent/media-R5.md)、[R6](independent/media-R6.md)。

- 第二次追加 [英雄辅助差异](roster7.json)、[R7](independent/R7.md)、[R8](independent/R8.md)、[R9](independent/R9.md)、[R7 媒体](independent/media-R7.md)、[R8 媒体](independent/media-R8.md)、[R9 媒体](independent/media-R9.md)。

- 第十轮 [独立复核](independent/R10.md)、[媒体](independent/media-R10.md)、[末三项与时间戳](matrix/MW055-R10-20261216-135621-c287b33f.csv)、[逐级费用](matrix/MW055-R10-facilities.csv)。

## 工单写后回读

tasks-db.mjs --check 共 78 项，missing、changed、dangling 均为空。下列定义哈希、依赖及原任务顺序与开工读取一致，旧进度保留。

- MW-046 blocked，依赖 MW-061, MW-072，本次更新。
- MW-055 blocked，依赖 MW-078, MW-070, MW-072, MW-076, MW-077，本次更新。
- MW-078 blocked，依赖 MW-054, MW-032, MW-033, MW-035, MW-038, MW-041, MW-070, MW-072, MW-076, MW-077，仅回读。
- MW-042 blocked，依赖 MW-060, MW-063，仅回读。

第六轮收尾已对照 pre6、post6 快照逐项回读。046、055 仅追加记录及证据、更新进度时间，042、078 全字段一致。postcheck6.json 仍为 78 项，三项差异列表为空。ready6.json 留本机。R6 的 39 张 PNG 中仅 0275-encounter-settlement.png 可佐证此次副本结算，含紫色副本条件勾选和全体获得 670，其余 38 张为过期画面。详见第六轮独立媒体报告。
第九轮收尾核对 pre9、post9、postcheck9.json 与 ready9.json。046、055 已追加进度与证据，定义哈希、任务顺序、依赖和状态逐项一致。042、078 全字段未变。78 项定义 missing、changed、dangling 均为空。157 项候选复算一致。

第十轮收尾对照 pre10、post10、postcheck10.json、ready10.json。046、055 已追加进度及证据，定义、依赖、任务顺序及 blocked 状态原样保留。042、078 全字段一致。78 项定义无缺失、变更或悬空引用。R10 末章 10/10 和重启主城无主线追踪均有画面。右侧任务红点归属未核，左侧居民对白存在互遮。英雄 138 一笔未付治疗在重启时重新排队，未见重复扣费。未再开放或实跑后继章节。
