# 第四批第三步 · 领地战役与 62811

2026-12-17，Miniwow，基线 0d62b467。唯一工程 client。工单定义和依赖的开工读数在本机 client/Library/GameCLI/ManorCampaign 的 048、049、050、056、060、068、076 JSON 与 ready.txt。048、060、076 已 done。未实施领地抢夺、助威、联网、后续主线和 MW-056 整批配置。

## 玩家路径和规则

第 28 章领完 62810 后点 62811 前往，按引导从世界进入自己领地的战役。列表首关进入队伍，首次挑战要先选择并保存自己的 1～5 名英雄。主城必须有人上阵。再次挑战后可自行确认、取消或等待 30 秒超时。胜利后可以回列表领关卡物品，回主城手领主线金币。在队伍中查看战报和回放。

用户确认单人队长、其余玩家席位空置。无在线邀请、协助奖励和排行榜。20 回合按关卡原始击杀数判胜。没有额外扣费或主城扣血。原服数值和波次不可得，使用本地英雄实际属性、技能及关卡战力解算。原客户端的三人容量、等待和战报参数以及离线规则详见[原调用与事务](CONTRACT.md)、[战斗及回放](BATTLE.md)。

## 工程索引

- [正式 Excel 与生成链](tables/README.md)记录 500 行关卡和全局、物品、属性配置。Type 0 共 400 行，Type 1 共 100 行。修复 e2cs 将标量长整数导成 0 的问题，按官方脚本重新导出。四张表共 513 行逐字段核对。联动重导的 MysticRealmItem 中 70069 和 83023 名称键变化，按各自版本 LanguageConfig 还原后 31 项完全相同。
- [章节来源](conditions.csv)与[章节校验](chapter.py)核 62811 的原定义、正式 Excel 和安装数据。TaskChapterConfig 仅第 28 章变化，止于第 11 项，下一章仍为 0。任务观察使用 CampaignCompleteStage 的关卡参数和真实胜利记录。进队、确认、打开结算、领取关卡奖和回放都不能替代胜利。
- [原生页面及素材](ui/UI.md)和[解析索引](ui/source.json)对应 FGUI、图集和关键帧。MiniwowArenaSetup.Campaign 结合 Manor 场景和既有战场制作预制，原生操作见本机 ManorCampaign/ui-dry-run.json、ui-apply.json。原版战役同场实拍缺失，动态对照基于客户端调用、控制器和时间轴，独立复核使用本地运行原片。
- [隔离验证](isolated/README.md)使用真实业务代码与内存存储，覆盖旧任务三态、提前完成、战报上限、重复、错误、重建与数值。500 关均有静态核对和隔离解算、归档往返。生命周期夹具推进前五关。实机范围见[唯一台账](ROUNDS.md)，不据此推断 500 关均可由同一队伍打通。
- 原项目静态基线仍有 ViewportSafeArea 与 FirstRechargeSystem 三项错误及九项 OXA_CONDITIONAL，架构检查 incomplete。未修改共享参考基线。核对本批变更和原始 CLI 的独立结论见台账。

## 合并复核

|消费者|证据及核算口径|
|---|---|
|采集 62809|[资源系统第四轮](../manor-resource-system/DELIVERY.md)与[秘境章节](../manor-mystic-realm/CHAPTER.md)。62702 首次到账和 62809 激活后次数分开。在途 0，实收 70064×1 才累计 1，再重启和手领。各采集分支不累加。|
|秘境 62810|[独立第三轮](../manor-mystic-realm/independent/R3.md)与[原片边界](../manor-mystic-realm/ROUNDS.md)。秘境最高层、守卫胜败和扫荡按各自记录。难度 1 过首层手领 70001×10，第 2 层暂离与临时 70062×20 保留。原批约 31 ms 转场露底与 46 ms 部署卡加载保留，未复跑旧范围。|
|战役 62811|关卡 1 击杀目标 50，独立首胜记录。战役实际物品余额 70062 从 0 到 5、70064 从 1 到 2、70008 从 12962 到 12966。主线 70001 从 823487 到 823497。秘境中的 20 份未取出。|

**验证分层**　沿用 [BASE](independent/BASE.md) 的辅助父链，源为 Mystic-R3Entry/20261217-034552-cef66e36/checkpoints/00012.json，SHA256 6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e。战役未再添加物品、英雄或修改测试档。自然新档经济及自然招募全程未验证。受保护副本内的引导、选择、出战、领奖与重启均经游戏流程。不同分支独立，失败、中断和尺寸用例不计入主链。

## MW-056 接续

本机 client/Library/GameCLI/Continuous/Campaign-R2Main/20261217-044451-75994808/checkpoints/00020.json，SHA256 8bcc5da17a88672db13610b37537150711de4228d57423dc4db972e2e9bf45eb。这是 R2Main 回放后完整重启的第 20 点。主线状态 2，200 条收据末三条为 62809、62810、62811，无后继。保留真实战役队伍和编队 127、125、129、133、139，1 份战报，关卡 1 已领，关卡 2 可挑战。招募、待支付、竞技场、塔、铁匠铺、采集队列与战役待确认和待播放检查均为空，暂离秘境原对象相同。

第 21 点另打第二关，已胜未领，不用于章节接续。接续时先按 play.py 和 route049.links 复核文件、父链、未结事务和临时背包，保护届时用户档后仅加载第 20 点的隔离副本。不得把测试进度覆盖到用户档。

## 签收判断

按 MW-049 的能力增量与 MW-076 联验条款结案。采集参考 [R4](../manor-resource-system/independent/R4.md) 及 [62809 的实际到账](../manor-mystic-realm/independent/R1.md)，Mystic-Preflight5 的前往、派遣、到账、重启和手领在同一链。秘境 [R3](../manor-mystic-realm/independent/R3.md) 复用 R2 实战胜败与扫荡账本，[独立审片](../manor-mystic-realm/independent/media-R3.md) 覆盖费用不足、取消、救援、部署和过层。战役 [R2 业务](independent/R2.md) 和 [R2 画面](independent/MEDIA-R2.md) 通过，实跑第二关验证另一组参数和地图。三种观察分别以到账、过层、指定关胜利为准，覆盖原单要求的主要交互、防重与恢复。历史短暂显示问题和本批实机未覆盖项按各独立记录保留。未签自然全程、原服逐帧一致、全局静态零错误或真机全设备。

工单首笔事务因 PostgreSQL 未推断出备注参数类型已回滚。显式指定文本后，核原行并在同一事务更新。MW-049 已 done，证据 15→30。MW-056 保持 planned，证据 12→18。两单 --get 全行回读与预期相同。--check 共 78 项，missing、changed、dangling 均为空，--ready 已回读。原件为本机 ManorCampaign/post-049.json、post-056.json、db-check.txt、db-ready.txt。R2 清单回读一致，git diff --check 通过。Unity 停止且未暂停，Console 错误 0。无提交、推送或发布。
