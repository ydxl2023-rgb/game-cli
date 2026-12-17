# 交付与证据索引

本次只接 MW-050 和 MW-053 的领地助威部分，同步开放至 33-5。没有接入线上服务、外部分享、真人账户、真实付费或末章派发。原始服务端不可得，数据生成与胜负采用本次确认的离线规则。原端微信求援有支付状态分支，本地邀请不要求首充，购买卡片只用现有游戏内钻石。

## 收尾记录 · 2026-12-17

[独立终审](independent/R6.md) · [连续业务验收](independent/R5.md) · [59 项逐位回执](PROGRESS.md) · [共同轮次](ROUNDS.md) · [本机证据](EVIDENCE.md)

**独立终审通过本批范围。** 2026-12-17 已写入并逐单回读 MW-050 done（24 项证据）、MW-053 planned（23 项）、MW-056 planned（36 项）。MW-053 仍保留末章与竞技场联验，MW-056 保留后续整批工作。任务库 78 项无缺失、变更和悬空依赖。摘录见 client/Library/GameCLI/ManorPlunderCheer/task-readback-R6.json。原三轮、追加专项和两轮收尾均已结束。Unity 停止、未暂停，无活动备份或录制进程，未提交或发布。

### 实际完成范围

- 正式配置从 62811 之后接通 59 项至 33-5。辅助连续链 59/59 实领，其中本次收尾新增 32 项。16 次进入月影湖 103015～103030，均三路胜。第 4 区切换、15 人入驻、旅店与医院 31 级、3051 对话、圣印之塔 16～70 分别核验。完整重启后仍为 259 条章节收据，第 33 章五项全领，跟踪为空。
- MW-050 与 MW-076 联验见 [祝福、采集](independent/media-main-f-R5.md) 和 [抢夺、领取、重启](independent/media-main-h-R5.md)。63302 消耗金币 200 和 83116 × 2，Aura 29→30。采集松果 18 只计 63011。9014 引导进入领主 26 的点 36，攻守 141/66。工人 3、4 出发时 62908 为 0，获胜后 83056 增 10、计数变 1，手领再得金币 10，重启后无重复。
- MW-053 限本地领地助威。复用 R2 胜例，[离线败局](independent/media-manor-R6.md)实测失利不分成，重启结果唯一。64224 未派发，保留第 114 章联验。
- 自然验证沿用既有证据，未新增无补给新档。R5Main 从 R4Main/00020 直接接续，沿用历史资源与升星辅助，不能证明自然经济。另测助威升级用 2340 木材，支线不合入主线。隔离进程 125 项含平局、保护和容量，使用测试领主池，未在真实界面凑齐 50 人。
- 全局规范保留 3 条历史错误和架构未完整覆盖项，五个变更系统专项通过。旅店附近历史补货气泡与引导箭头互遮，短暂任务底板先于文字出现，见独立记录。未外推全部分辨率或所有原作帧完全一致。

### MW-056 最新辅助接续点

产品下 client/Library/GameCLI/Continuous/Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00283.json，SHA256 caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9。第 33 章五项已领，入账后经重启实读。后续首项 63303 未配置开放。先核真实用户存档、来源摘要与父链，在受保护副本接续。保留已领战役 1、未战 2，秘境 1-2 暂离 70062×20 和各领主在途状态。玩家无未结战斗、招募、上架、领地派工或待领奖励。R6 为专项独立分支，不替换本末点。未运行后续集中配表。

## 查阅顺序

- [争夺规则与数据归属](CONTEST.md)说明领主、工人和资源的独立身份、离线时钟与唯一结算。原协议 ManorCollectRequest、ManorLootRequest 和 ManorHelpJoinRequest 分流在本地事务中完成。助威确认只建立待选择状态。
- [原始页面、图集、模型与转场](UI.md)说明素材和绑定顺序。制作工具为 MiniwowArenaSetup 的 Manor、Plunder 部分。沿用 UIWidget.Send 的即时请求，ManorSystem.OnRequest 先结到期再校验，UIManor.Respond 消费结果。参考 development 的 VMShopGroup 和目标 SyncScrollRect.Sync，列表仍用 VList 绑定现成预制。返回本人地图和注销时不修改工人归属。与原端不同，邻居和仇人各自滚动，邀请入口放在本地领主行。
- [章节与关卡](CHAPTER.md)、[59 项条件矩阵](conditions.csv)、[月影湖原生资产](lake-assets.json)、[三份旧档各两次恢复](restore/result.txt)分别记录配置、前置、引用和迁移。后续首项 63303。第 114 章 64224 仅验证激活后条件，不算自然通过。
- [事务验证](isolated/README.md)、[共享轮次和实跑索引](ROUNDS.md)分别记录非 Unity 边界验证与真实点击。客户端从现有 GamePlugin.ReadConfigFiles 和 Excel 静态只读字段装配。正式 Excel 经 tools/town/export-scene-config.ps1 调 e2cs 后安装。导表前核实旧语言表外语列均为空，原件备份在本机 ManorPlunderCheer/before.xlsx。
- development 源码漂移为 stale，未刷新基线。复用 RuntimeSystem 与既有 HomeReady、HomeSessionClosing 时钟管理和 CloseWidget 清理，未另建服务端、计时器或列表框架。

## 仅执行只读复核

在产品根用 pwsh.exe。运行验证脚本需要本机保留的基线与原始研究材料。敏感存档和录制文件不纳入 Git。

~~~powershell
python -B -Xutf8 tools/manor-plunder-cheer/checkpoint050.py
python -B -Xutf8 tools/manor-plunder-cheer/chapter.py --verify
python -B -Xutf8 tools/manor-plunder-cheer/dialogue.py --verify
python -B -Xutf8 tools/manor-resource-system/tables.py --verify client/Library/SceneConfigExport/output --installed
python -B -Xutf8 tools/manor-plunder-cheer/lake_config.py --verify
~~~

## 第四轮结束时记录

**整体验收未通过。** [专项台账](ROUNDS.md) · [独立复核](independent/R4.md) · [59 项核验](PROGRESS.md) · [本机录像与恢复](EVIDENCE.md)。下文第三轮记录保留供追溯。

- 自然验证仅沿用历史成果。辅助链沿用 R3Main/00224，未新增注入。累计实领 27/59，收据总数 227。新通过 63014～63016，剩 32 项，未验证到 62908 实领、重启。未运行末章。
- 独立分支补齐打飞、插队、召回。助威撤空保留双方战力，防守木材奖励首帧有图。打飞裁切、插队入口越界仍需处理。集结点击处理约 5.87 秒，原片有停画和切页露底，耗时来源未定。实际助威失败、同态钻石奖励、多人保护与满额等仍缺证。历史全局代码与架构问题保留。
- 四组测试数据均与用户真实档隔离，已逐值恢复。只读终检通过。专项授权已用完。

### 第四轮 MW-056 辅助止点

client/Library/GameCLI/Continuous/Plunder-R4Main/20261217-082439-53f3972f/checkpoints/00020.json，SHA256 ac40f7d75032e516953e43daf39c378f28f4f8eeea046b1b8ddb9ae54ba3d086。接在下文 R3 父链之后。30-14 的任务 63017 进行中，月影湖已过 14，第 15 关仅进入集结。末点未重载验证。接续前核对用户最新档、父链、阵容和集结回执，校验在途数据，避免重复派发。未见已扣券待结探索事件、招募待结、待上架或领地待领奖励。战役和秘境 run 均与 Campaign-R2Main/00020 一致。保留战役 1 已领、2 未出战和秘境 1-2 暂离 70062×20。

### 专项工单回读

MW-050 in_progress（16 条证据）、MW-053 planned（15 条）、MW-056 planned（28 条）。已核最新进展和独立报告引用。78 项定义无缺失、变更或悬空依赖。见 client/Library/GameCLI/ManorPlunderCheer/task-readback-R4.json。

## 第三轮结束时记录

**独立验收 3/3 未通过。** [终审结论](independent/R3.md)、[原片与恢复索引](EVIDENCE.md)、[59 项实测进度及战斗结果](PROGRESS.md)。210 个候选文件哈希匹配。业务和七份 Excel 经正式工具接入至 33-5。未开展 MW-056 全批内容，未派发末章。代码未提交。

|证据分类|本次可确认|边界|
|---|---|---|
|自然链|仅复用已登记历史成果|本次未开自然新档，不证明经济可自然满足。|
|历史辅助链|R3Main 末档任务收据共 224 条，新增已领 24 条。祝福 29、湖 14、三店 8、探索 4、203005 橙副本、橙甲、村庄 9 和 14 人入驻有真实业务证据。|63014 为 4/5，尚余 35 项未领。未验湖 15～30、地区 4、15 人、31 级设施、第 33 章对话和祝福 30、任务采集、塔 70、62908 导航至手领和重启。|
|历史检查点独立分支|实点本地搜索、置顶、访问、抢夺赢取、守点、失去未入库资源、卡片预估取消及确认、助威胜利与召回、重启防重。|分支不计入主线。打飞插队、刷新边界、长队列、多人保护和满额、极端倍率、平局、助威失败未完整实机验证。|
|隔离进程|116 项断言，含抢夺任务激活前后、实际助威胜败、三次连续助威胜利和存档重建。|不作为真实 64224 派发、引导或领奖证明。|

### 留存缺陷和后续核验

- 助威撤空唯一工人时受助方总力短暂归零。防守奖励图标晚一帧。原有打造完成提示与进度条存在短时不同步。详见审片和终审。未签署完整视觉一致。
- R3Queue 的移动点被观察器稳定性保护拦下。主线 310103 的只读命中与实点回执不一致，两处分别保留原始失败。历史全局代码检查 3 个错误，架构 9 处未覆盖，Manor、Home、Task 专项通过。
- MW-050 保持进行中。MW-053 仅助威范围，MW-056 仅登记止点。未向用户真实档写入任何辅助进展。复核双镜像、完整命名空间、Console 和原片摘要见 EVIDENCE。

### MW-056 辅助接续点

产品下 client/Library/GameCLI/Continuous/Plunder-R3Main/20261217-070546-b7651ef5/checkpoints/00224.json，SHA256 5102fcff619f4a80be079e078da55c80e0a72aa5dfc2ed0167589f6edefa0366。00222～00224 哈希相同。第 132 号英雄已穿实例 102 的 310102，待第 5 名。保留店内待收款 1019、货架和原探索记录。没有 310103 本次制作或销售成功证据。末点未重载验证，未结战斗、招募、上架、领地队列及奖励均已核对。战役 1 已领、2 未出战，秘境 1-2 暂离 70062×20，与输入一致。

复核时从历史 Campaign-R2Main/00020 经 assisted/delta.json、MainCheck/00013、R1Main/00006、R2Main/00034、assisted-stars/delta.json 到 R3Main/00224，见 ROUNDS 中各目录和本机 source.json、transactions.jsonl。两个资源增量都仅变更 village.items。后续需先复核真实用户档及父链、在途请求、实点定位和接续读回，保留 63014 的 4/5，不拼入其他分支。至此原三轮额度已用完。

### 工单回读

2026-12-17 已回读 MW-050 in_progress（13 条证据）、MW-053 planned（12 条）、MW-056 planned（25 条）。原有记录保留，tasks-db.mjs --check 共 78 项，无缺定义、无定义变更、无悬空依赖。回读摘录存于 client/Library/GameCLI/ManorPlunderCheer/task-readback.json。
