# MW-049 领地秘境与主线止点

2026-12-17，基线 4af4663d，运行工程为 Miniwow/client。范围为秘境、采集计数补验和 62703 至 62810。战役、抢夺、助威、62811 及 MW-056 其余章节均未开启。章节定义保留原顺序，28 章后继为 0。

## 入口与状态

- 领地开放且已领取 62701 后，世界入口 406 的领地右侧可进秘境。原 1074 的 ShowPopup 为 false。未探完时显示继续。原客户端 116017 红点来自服务端推送，未构造本地触发公式。
- [原请求、字段与通知](CONTRACT.md)对应 ManorProxy、ManorGameMode、ManorDungeonBattleController 及页面调用。[原组件与动态](UI.md)和[正式配置与资源](TABLES.md)分别记录原件、投影和使用端。没有原版秘境实拍，时序依据反编译客户端、FGUI、MovieClip 与资源包。Miniwow 的 MP4 只证明本地实际表现。
- 领地保存在 HomeVillageSave。村庄候选事务复制状态，验证版本和资源，再提交到同一份存档。整层地图和未消费结果、队伍、战报、临时物品与有效记录全部随档。战斗先冻结队伍和属性，结算核对 attemptId。扫荡开始即入账，工人战斗另付费。用户取消扫荡结果页不会再次发钱。
- 按用户确认采用 100 个难度，初始 300 点，每步 3 点含回头，逐步给储备经验。首次触发事件，宝箱按权重抽一项，陷阱和泉水取均匀区间，选择题等概率。按难度保存已成功通过的最高层，允许提前探索，扫荡不计任务。第十层按表支付并战胜守卫后进下一难度，最后一关结算。
- 原服没有完整扫荡白名单与抽取算法。按批准的材料及经验范围，使用 ManorGlobal 的 WokerExpItem、WoodItems 和 AuraTotalResources。29 种实际奖励保留 22 种，过滤徽记、商队指南和五种卡。立即结算，可选择覆盖记录，七日内可多次复用。逐次成功解救按来源场景重抽工人。按原 SweepRecords_Info 及用户最后决定，只保留成功解救实际花掉的行动力。失败、徽记支付、走路和守卫费用不计，每次扫荡限付一次徽记。

## 英雄开放

原 41 项普通招募保持不变，新增 16 名星耀同权 20，共 57 名，四池人数 5、10、17、25。保留等级品质权重，1 级星耀概率为零，2 级起可抽。新手初始阵容和用户持有记录不改。见[原件及章节](CHAPTER.md)、[绑定清单](hero-bindings.json)和[招募隔离验证](pool/README.md)。Unity 逐一核 57 个身份和 13 个房间。独立内存招募在一次 99 次普通招募中实际抽到 146 和 158，不能据此推定每名都已实抽或自然掉率。

## 章节证据与接续

[16 项原始条件](conditions.csv)与[逐项收据](independent/ledger.csv)按任务 ID 关联。每行给出所在分段、领取前后检查点、实测进度、到账差额和 SHA256。完整目录、录屏、帧数、原片末 PTS、控制台和耗时见[证据索引](independent/media.csv)。各段在本机 client/Library/GameCLI/Continuous 下。原片为对应目录的 recordings-000001/clip-编号/window-video/capture.mp4，旁边保留封片清单、时钟和采样时间。根目录保留 source.json、transactions.jsonl、actions.jsonl、unity.jsonl、protection.json、restoration.json 等原始记录。不得复制原档到版本库。

**自然验证**　本批没有从新角色无补给跑到 62810 的自然结论。未提高招募、掉落、战斗概率和采集速度。62703 的累计招募和 62802 的真实副本条件继承历史业务事件，不能当作本批新增自然样本。

**辅助验证**　按 [快测来源和差分](CHAPTER.md) 取 Manor-R3 末档，R4 是较早位置的分支。原链接 Mystic-Preflight、Preflight2、Preflight3、Preflight4、Preflight5 和 Entry，名称均带 Mystic- 前缀。前五段最后检查点分别为 15、12、33、4、35。62802 已可领，先于 62801 领取，派发原序未改。62809 由 1071001 前往，历史采集总数 2，派出工人后仍为 0/1，实际到账 70064×1 后才达标。重启、领取、再次登录均未重复结算。进入 62810 经 1059001～1059006 的世界、领地和两个入口按钮，难度 1 首层无战斗，实过出口才待领。手领 70001×10 后完整重启。

**旧档与隔离**　[恢复测试](restore/result.txt) 核 26 章末及 62702 进行中、待领、已领，保留旧任务和进度。Realm.csproj 核移动、重复、跨日、写失败、扫荡过期、卷轴、特殊道具过滤。BattleProbe 使用独立合成属性和正式解析器，实算 0/3、2/3、3/3，核已扣未确认恢复、过层、错误战报、重复确认、扫荡首次和二次徽记。最后一跑 998 项断言，次数随实际战报长度变化。原采集事务套件 77 项通过。独立夹具结果不等同于实机经济和自然获胜。

## 规范与边界

源码漂移输出 MysticRealm/drift.log 的 SHA256 为 C13348833854E01EAA152744975527CB34D22D36BA1D225CCED8FCCFE21A4A3C，196 项差异，与既有检查一致。保留共享基线。参考 development 配置读取、实体查询、UI 绑定与销毁分工，目标使用 XEntityManager.QueryEntity、UISystem.OpenWidget 回调、TryGetWidget、CloseWidget 和现有村庄存档事务。ReqManorExplore 定义在主 UI，固定页面、动作和节点使用枚举，存档保留协议数字。旧章节测试对历史缓存的哈希检查移到使用对应档案的分支，解决导入公共观察函数时依赖无关已缺失旧档的问题，实际使用的父档哈希仍逐段校验。

正式代码结果位于 client/Library/GameCLI/ManorResource。check-1797478683260 的 Manor、Home、Task、Battle 通过。架构报告有 9 条既有 OXA_CONDITIONAL，状态 incomplete。check-1797478701344-full.json 有三条历史错误，ViewportSafeArea:48、FirstRechargeSystem:96 的 OX007 和 FirstRechargeSystem:145 的 OX013，均不在本批变更内。Unity 编译、界面生成和 Console 原件位于 client/Library/GameCLI/MysticRealm。轮次、复核结论及未验范围见 [ROUNDS](ROUNDS.md)。

## 止点和工单回读

最后一段沿用 Preflight5/00035，在最终候选上从主线前往进入，手领金币从 823477 到 823487，收据 198 到 199。重启止点为 client/Library/GameCLI/Continuous/Mystic-R3Entry/20261217-034552-cef66e36/checkpoints/00012.json，SHA256 为 6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e。处于难度 1 第 2 层暂离，70062×20 仍在临时背包。仅在本机重新核验父链和未结事务后，以隔离副本接续。各战斗和扫荡分支不合并。

2026-12-17 同一事务追加 MW-049 的 11 条证据及 MW-056 的 8 条证据。MW-049 处于 in_progress，保留战役范围。MW-056 保持 planned。--get 回读核对原定义、原任务、依赖、负责人、旧记录及本次增量。--check 共 78 条，missing、changed、dangling 均为空，--ready 列表已回读。原件位于 client/Library/GameCLI/MysticRealm 的 pre49、pre56、post49、post56、updates JSON 及 db-check.txt、db-ready.txt。未改其他工单。
