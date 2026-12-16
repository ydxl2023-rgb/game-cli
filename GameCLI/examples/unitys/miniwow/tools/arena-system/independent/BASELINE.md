# MW-042 独立验收基准

准备阶段，未启动轮次。只取原作证据。原材料相对路径与 SHA256、原页面节点坐标、分数对应的可能名次与首次钻石合计见 [original.json](original.json)。代码为 HotUpdate 的 ILSpy 恢复版本。界面来自 cache106 的包及 ArenaSource 解码，核对 PlayMode、PvPArena 和背景三个 bundle、两份 fui.bytes 与 ui/source.json 的哈希，坐标取其组件解码。原提取 videos 五片是开场和抽取，未找到竞技场原作实录。动效时长取原代码，不作为实机观测。

| 要求 | 原件证据 | 对候选的影响 | 仍需证据 |
|---|---|---|---|
| 解锁 | UIMainView 初始化 UIMainTabsCom，后者 index 2 判断 Trial，PlayerProxy.IsFeatureUnlock 与 GetConditionDesc 显示“完成章节任务15-1”。TaskProxy 更新状态 1 时提示，2 加 FinishedChapterTasks。tbfeatureunlock 1039/1023 同依赖 61501，两者 ShowPopup，Function_7/26。tbtask 61501 领取 70041×1 | 第14章点击只提示，不能先打开玩法页。开放当日只领一张 | 锁定实点、收据时序、两个弹窗 |
| 试炼及排名 | UIPlayModeView 五项从索引0打开排名后关闭本页，未上榜小于0。UIPvPRankView 请求自身、前三、余榜、防守、结算时刻，战完或设防刷新。显示70001/70008 | 排名点头像用 UID 查阵容气泡，挑战信息显式传 robot 时提示“机器人无法查看”。不可一概隐藏。切页后清理旧绑定 | 同分、空位、列表回收、长 UID、返回顺序 |
| 挑战 | PvPArenaProxy、zfoocs 请求响应及 UIUtils.CatchError 非零提示并终止。ChallengeView 先查票，非碾压打开 Prepare，成功后关闭列表。Prepare/Adjust 选职业后战力降序，点卡片切换、点模型移除、一键清空、Column 排序、非空至多5，防守保存另走 SetDefendTeam | 原版 crush 由响应给出，缺 battleMeta 直接结果。批准本地全实战，不能加载失败直结。战报有效后一次提交，取消无费，重播无写入 | 迟到请求、资源失败、退回重开、进攻防守分离 |
| 经济 | ChallengeView 和 BuyCountView 消费 PvpRankChallengeStamina。70041 上限10，每次50钻买1，日10，先查剩余再购买，刷新10钻。商店 ShopType.PvP 的5001～5004分别兑换83008×1、190004×1、190003×5、190002×5，代币价20/60/40/160，日限10/5/50/10。ShopBuyView 有数量与总价 | 70042为代币。胜败分别给30/20代币和6/4个190003。商品飞袋0.6秒，结束特效、袋缩放与淡出 | 不足、满额、取消、防重、日切、重启及物品到账 |
| 结算 | RewardView 预览 tbrank 401001～401010、402001～402010 各覆盖1～1000，每秒倒计时，提示每日结算前十分钟不能战，错误627。500个 HistoryRank 奖励另表 | 按本地批准规则次日补足10，周一另周结，离线日周各补最近一期，历史逐档一次。1001名以后没有原表日周档 | 零点前后、结算窗口、登录补发与再次重启，禁止调时冒充自然验证 |
| 播放 | ArenaBattleController、CharacterTeam.Move、BattleUtility.BattleMetaToData。jjc_bg_6 蓝红旗圆场，投影宽8.8，双方各走5单位2秒，再等1秒。按回合和动作完成推进。BattleView 双方总血以 maxHp 合计起算、属性2 trueChange 更新，MaxRound 15，启动后显示跳过与1/1.5倍速 | 自身正向、对手反向，预备 battle_idle，清理旧 Spine。跳过先停播放，打开结果再释放战场、镜头、粒子、音乐 | 需战报快照、技能命中与帧序、正常倍速、退出及资源计数 |
| 战后 | ResultView 统计弹窗，点背景关闭，有历史奖再开 UpRank，退出清空并刷新排名。StatisticView 总览与分队英雄伤害、承伤、治疗比例。RecordView 倒序，本地时间，复仇只在非碾压防守败，RequestViewVideo 按 battleId 及 !attack 翻转，回放结果不列奖励 | 固定机器人无主动挑战，不能伪造防守失败。按场次读取，迟到A不能覆盖B | 两场重放、进程中断与恢复、相同结果反复通知 |
| 任务引导 | 61502/61801/62401 条件126累计1/4/7，64226 条件80独立3，四者 JumpType 1025003。GuideManager.GuideFinger 强制同层顶页，0.1秒重试10次，UIGuideFingerView 弱引导不显示四块阻挡，0.2秒解除动作挡触，点偏退出 | 1025003～12 顺序为 Tabs/2、list/0/enterBtn、排名挑战、对手4挑战、heroList/0～4、开战。原表第6步写 Prepare，但解码与代码的 playerList 实际属于 Challenge。最后 NextID=-1 | 真实可见行、滚动、取消、替换与输入恢复、激活基线、败局计一次 |

## 规则与边界

原表 1053 组均五人，Scope 800～1200，5265个引用均在1914条机器人英雄内，映射29名英雄，Lv18～25、Star1～3、Power 均3000。每条含19或22项属性，保留原值，防止再加成长。HotUpdate 业务未找到 PvpMatchConfig1～5、PvpRankCrushPct、ActualPvPBattleCount/Points 直接推导匹配或快结条件的依据。固定机器人、个人初始1000、两强两弱一较弱就近补、胜30败扣2、首战入榜同分按 UID 是批准的本地规则。首败998应排534且无历史奖，首胜1030前面有442名且同分13名，按 UID 排443～456，对应58～45钻，首个第1名累计950钻。

第14章止点不动。自然验收、静态审查和隔离交易分别判定。冻结后核唯一台账、版本与全量工具输出、编译和 Console、代表分辨率射线与 PTS、最新用户全档及原生命名空间双镜像恢复、停止状态与残留。未自然到达的入口、挑战、商店、任务、重启、跨日均需逐项标记 incomplete，不以配置通过代签。
