# MW-057 最终章前置联合收尾

2026-12-18，基线 3fb3a6684。仅操作 examples/unitys/miniwow/client。本次直接开发，范围与轮次按当次授权。历史正式证据保留，后续改动按实际路径判断复用范围。[离线总表](index.html) · [轮次](ROUNDS.md) · [独立验收](REVIEW.md) · [阻断](BLOCKERS.md) · [末章交接](HANDOFF.md)。

## 最终数据库回读

九单原为 blocked。按联合 R3 判定 6 单 done，3 单 blocked。逐单 --get 核对，78 单 --check 无缺失、定义变化或悬空依赖。--ready 已执行。053、057 前后完整查询文件哈希不变。首次追加中文备注遇到默认编码错误，经原进展前缀、状态、定义及并发检查后仅更正本次备注，核对完整 UTF-8 尾注。原始回读见 raw/readback-final.log、after-*.json、after-ready.txt、after-check.txt。

|工单|状态|新增实测或核查|限制与影响|
|---|---|---|---|
|MW-034|done|196 配方、616 成本、54 等级核表，复算历史交易|无，沿用批准气泡差异。装备前置可用|
|MW-036|done|7 日展示核表，R1sign 手动打开、长屏关闭，无领取|无，未测试支付或点击测试领取。查看契约可用|
|MW-037|blocked|实领 30/60/90 分箱，助威、抢夺、集结、塔、参战、招募、采集和扫荡有真实收据|藏品抽取和原 TurfWar 引导未完成。61431 可用，整单仍为直接依赖|
|MW-039|done|7 项核表、周期 30 例；实领 145 和重复转片 10，重启保留|无，未逐日等待七天。签到前置可用|
|MW-040|blocked|85 行、15 组、5 阶段，周期 23 例；90002、90006、301 实领|藏品等级和品质 9 行、原 TurfWar 导航待接。61423 可用，整单仍为直接依赖|
|MW-042|blocked|实跨日、第 8 场扣票 1、两个活动各计一次，隔离周界防重|真实跨周缺证，64226 待 053 实发。接口就绪，阻断 053 及 057|
|MW-046|done|重放重复及零券拒绝，区域 6 实战 206001 回城|无，R6 冻片不作动态通过依据。搜索与结算可用|
|MW-071|done|主城 129 点击语音，隔离死亡、逃跑及 Close 停音|资源无缺件，未产生真实逃跑事件或逐人听验。既有资源可用，新增逃跑机制归 070|
|MW-073|done|资源哈希、材质和引用，206001 扣费、战果及返还|无，206005 未自然抽中，仅按共享机制覆盖。随机副本资源可用|

开发与追加三轮共 8 个受保护会话。主分支取 MW056-R3B 00061（1f4320af9be0），辅助历史档，按各次 source 串联至 R3end。另用 assisted 071941 的 00028（7a9214fa6cc4）独立检查英雄首次入队。来源和上次提交哈希见 runs.json，各检查点道具净变化见 transactions.csv。阶段奖实收依次为 83008×5 与 70047×5、83008×10 与 70047×5、83008×15 与 81001×2。本批没有新增辅助补给或构造前置。末次规范化 typed SHA-256 为 165f1dec23c18c1e508ee310f5a9acc6eabd1371ca70c1b905a5b8a40229709b，完整命名空间为 2148bac48b1b949cb9e4a6067215738a025169663ee3777b3a961f5fec3a629e。首尾相同。无活动备份、无录制进程。Unity 停止且未暂停。

## 每日任务与成长试炼

原始来源为 research/code-study/managed/decompiled/HotUpdate/Zombie 下的 TaskProxy.RequestDailyTaskInit、GotoTaskGuide、TaskReceiveRequest、RequestDailyTaskProgressReceive，UIDailyTaskType2View.OnInit、RefreshTasks、SetBoxes、ApplyProgress。对照 research/config-study/tables 下 tbdailytask、tbprogresstask、tbtask、tbtaskunlock、tbfeatureunlock 和原活动表。客户端请求不能证明服务端规则。保留已批准的本地 UTC+8、旧档首次可用日起算、箱子一次收齐和活动独立账本规则。

development/SevenDayLoginSystem 以 QueryEntity<T> 取实体，页面按激活生命周期安装及卸载。产品沿用实体和页面分工。目标 XEntityManager.QueryEntity<T>() 缺失会抛错，故不新增隐式依赖。DailyTaskSystem 在 61316 收据生效后安装，页面真正呈现才发 OpenSystem(1)，与主线 61431 观察分开。OnGoto 复用任务定义、HomeMainRequested、ContextGuideRequested 和 TaskSystem.OnContextGuide，去掉旧三类限制。无引导或未接藏品的日常行保留目标但不提供空跳转。原 9004001 进入世界后引用 TurfWar，不能凭同名领地操作断言完整导引。

HomeVillageEntity.ActivityCandidate 复制可变活动状态，Commit 在同一份村庄数据中落盘。ObserveDaily 改为带行 ID 提交给 TaskEntity.Apply，使招募、PVPTimes 与助威通过当前严格匹配。采集按一次到账传 (-1,0)。竞技场按已校验战报结算，塔在 FinishTower 退役正确报告后计挑战，取消 pending 不计。抢夺只计玩家作为获胜攻击方，助威只计自己支持的其他获胜方，秘境只在有效记录扫荡完成费用和回放入账事务中计。防重沿用原交易修订号、资源点结算与活动行封顶。未增加第二份收据或回填历史参与。奖励与主线状态独立。

试炼用原期内计数和实体状态投影。新增塔、圣印件数和全槽等级、领地与佣兵等级，成功采集、抢夺、参战同笔写入。保留旧 equipped JSON 键。现有活动内可用来源覆盖 76/85 行，理论 140 分超过 120 分终档。其余 9 行归藏品。原生制作由 MiniwowPageGuideTargetsSetup 的显式请求完成，先预览后应用。六个预制体含秘境双扫荡、圣印页签与升级、领地背包和升级、英雄当前页原图反馈、工人首行动态引导。英雄当前页仅确认选中，不切换页面。原生回执见 raw/targets-True.json 与 raw/targets-False.json。静态绑定不替代实际引导全链。

## 正式检查与证据边界

官方 tools/town/export-scene-config.ps1 通过，143 份当前导出与安装 bytes 一致。原语言表仅导表器改写文档时间，核对压缩包其余条目后还原原件。113 章末指针 0，1～113 共 747 位置。原表既有 114 静态七行，未开放。无新增配置、无手写生成代码或 YAML。源码漂移 stale，未刷新。核查实际 SevenDayLogin、当前实体查询、活动事务及资源卸载，无需沿用旧示例业务。

全项目手写代码检查通过。架构正式结果 incomplete，9 份条件编译文件，复用现有符号补查，空符号、UNITY_EDITOR、DEVELOPMENT_BUILD 各覆盖 662 文件、22 系统，无诊断。Unity 编译与错误 Console 见 raw/compile.json、console.json。程序集与隔离边界见 raw/periods-final.log。资产及来源检查见 raw/a、raw/b。新增证据见 [运行索引](runs.json)，原始录像、逐字段差异、用户镜像、CLI 和素材索引仅保留本机。历史输入含隔离辅助，不主张自然连续通关。本批未补资源、未改时钟、未派发 114、未做真机。

## 历史证据定位
## A 组历史核对和当前差异

原作均取 HotUpdate/Zombie 反编译与 research/config-study/tables，不推断服务端实现。reference SevenDayLoginSystem.OnActive/OnDetive 沿用订阅、页面分工及卸载，不沿用空发奖逻辑。目标 QueryEntity<T> 查找失败抛异常，UISystem.OpenWidget<T>(Action<T>,Transform) 等待当前加载身份，CloseWidget(Type[],Action,bool) 逐项移除 loadingMap 请求。HomeVillageEntity.Snapshot 深拷贝，Commit 写入 PlayerPrefs 后发布，未增加平行存档。源码漂移 stale 保留。

|单|原始机制及历史缺口|当前实现和补救|证据、差异及末章影响|
|---|---|---|---|
|034 A/F|ForgeProxy.GetFormulas、DealWithHero、SellEquipment 及 tbheroequip，原两店遮挡、取消、双击及重启缺证|BlacksmithEntity.CompletePurchase 校验旧槽、货架、职业、锁、钱包及已提交，CountEquippedHeroes 按部位、最低阶及品质去重。沿用077与051。Q13/Q20修复后实际普通及服务中预约可读，批准气泡轻微交叠保留|Closure03/20261218-090315-56fa7df8 片1 68.60–78.77及154.30–163.30秒，店各扣67收113，00012→13重启。screen-ring/20261215-083312-4202c31d 订单35ba193e，139钱包500585→500472，双收仅+113。closure-trade/20261215-094917-ef30c315取消及实换两槽，quality-qa5b-store/20261215-133651-02f9f353 35.097–36.250秒，00001→03个人-185，村金+185。演员销毁瞬时帧未证，不将服务覆盖外推所有状态。第8章四项已领，未发现末章必需装备缺口|
|036 A/F|ActivityProxy.RequestFirstRechargeInit + tbfirstrecharge/tbpay、61194开放，旧错页、呈现前取消和重启缺证|FirstRechargeSystem.Observe 等到当前实例画面后手动提交 OpenSystem(4)，自动只记弹窗。正式版原价6元未购首日不发奖，Editor/开发包用户指定测试福利见 tools/quality-01-14/20261216-gm5.md，与支付、主动查看分离，本批不领福利|first-history/20261215-054412-e4795067 007错页，016取消后进度0，020–035呈现及重启，044另领10金，055–058已领重启。assisted/20261215-063204-4a1b5201 00030→32金114004→114014。未发现末章查看阻断|
|039 A/B|UISignSevenDayView 与 ActivityProxy.RequestSevenDaySignReceive、tbglobal七项，原缺真实领取、跨日、英雄激活|HomeVillageEntity.TryReceiveSevenDaySign 同次提交物品、英雄和日收据，ActivateSignReward 首得145或已有转31145×10，本地零点累计实际登录、全领结束|assisted/20261215-070505-4f2e30bd 00001→02钻1340→2340，61421达成。070714-02693c75 00001→02重启后章奖另+10。MW056-SideR4-63406 的真实旧档第3日仅首日已领。30项隔离通过，未声称全七日自然走完，补跨日实领及英雄反馈后复核|
|040 D/E/G|UITaskActivityView、TaskProxy.TaskReceiveRequest、ActivityProxy.RequestTrialOfGrowthReceive 分离单项和阶段。旧只5类消费，缺日后储存和阶段实测|HomeVillageEntity.GrowthTrial 按获胜楼层、圣印配置五部位等级及装配、领地和佣兵等级投影，达标以原JSON键 equipped 兼容保存，过期不回读新状态。竞技场、采集、抢夺按实际提交累计，PVPTimes 使用当前任务身份。13类76行，另藏品两类9行18分无独立生产方，理论余140分覆盖120档|assisted/20261215-071511-5a02107a 00001→03，手动105、90001实收83001×2/70008×100/81001×10，61423另领10金。隔离日历23项及旧档只读投影33行和85行截止校验。导航需核90050、90065、90081末端，90032原跳TurfWar及藏品玩法独立，整单不冒签|

本机证据相对 client/Library/GameCLI/Continuous。tools/mainline-final-prerequisites/raw/a/history.json 有14组历史原片、CLI、检查点、恢复哈希和按场读回的余额及任务状态，分段辅助不拼接。check_a.py 对照原表及 Excel 和已安装 bytes，check.json、hashes.json 留 1052 件，3店54建筑等级、196配方、616成本、2×7日、85条15组5阶段、87引导节点和22项展示。导出一致不等于动态引导终点可达。seven-day-sign.log、growth-trial.log 来自各自 CalendarCases.csproj。trial-read.log 用 DLL C95DC98E671882D56284FBB284400936AE3AFC56B67B7986284EE57123FBF8EF 读取 MW056-SideR4-63406/20261217-123050-f15c0145/checkpoints/00003.json，SHA256 50785F03ABA6DF6868241CE4FA66E1886CED25A66806E41BE4AF56CB4AD39A46，隔离无发放、无写档。读回塔20/40/60有真实胜利，80起无，领地2，佣兵1。

|工单|原始契约|旧缺陷及后续修复|当前正式机制、配置及差异|原始证据及本次复算|对 MW-057 的影响及结论建议|
|---|---|---|---|---|---|
|MW-042|PvPArenaProxy.StartBattle 经 uid、heroIds 收到成功响应后提交，战报存在时按 BattleMetaToData 播放。tbtask 的 61502/61801/62401 累计 1/4/7，64226 激活后独立 3 次。|旧 R3 败场统计和浮条遮挡已在 Focused 复验，Insets 修遮罩，D-PRE 修长屏重绑，历史收尾补独立进程。|HomeVillageSave.SettleArena 核当前 revision、pending、票、UID、战报和 attempt，再同笔扣 1 票、入账、ObserveDaily 和 ObserveGrowthTrial。ArenaSave.Settle 胜负均计，participation 与按激活任务 ID 的 activeCounts 分离，VillageTaskObservations 回放。沿用批准离线机器人和本地日周最近一期。8 表核 1053 队、1914 模板、500 历史档、20 日周档及 10 步引导。|A/F/H。JointArena-R2-guide/20261218-083405-db1d0946 第2片 3.848～61.428，引导、实战、战报第1笔、票10→9、1030分、排名443。第3片3.632～23.501重启取消。mainline-history-closure/arena/evidence.json 三进程恢复。MW055-R6 辅助分支 00063→MW055-R12-62107 首读，源 c8bd888eefa1，日739965→739966，排名209，参与4不变，票3→10，代币130→430，收据401009。raw/b/periods/log.txt 用 R9 00210 脱离存储核日、周日、周一、周二、跳周、重复、回拨和反序列化，周一代币1825→3825，哨96→106。|实战和独立计数接口已具备。周一真实跨期未证，保持 blocked。后续合法跨周旧档核一笔周奖及重启防重，64226 正式派发后由 053/057 核 0→3、领取及退出，勿回填历史。|
|MW-046|LevelProxy.RequestAdventureRandomEventView/Refresh 分离查看与实际刷新。tbtask 62102、62107、62302 核区域2紫/付费/蓝。|R6 紫胜原片冻结，仅复用账本。R9 蓝胜及搜索有原片，R10 复原，072 有同机制取消。|ExploreEntity.AdvanceEvents 免费与时钟不计购买，SearchEvents 复核 60432/62101、当区资格、未集结、票余额和唯一订单。BattleSystem.ReportSearchProgress 仅按 purchases 和已结算胜利地区/品质分组，HomeVillageEntity.SettleRandomFight 按尝试收据去重。|A/E。R6 00058～60 已胜 202004 收据998ef35e9，第四单87→86。R9 00074～76 第五单91→90，00080 202003 胜收据720b352f；第3片177.600搜索，第4片62.500三路胜。R10 00034 五单一致。R11、12仅补任务领取画面。raw/b/periods/log.txt 生产程序集重试 Unavailable、零券 Insufficient 均五单无变化。|两组真实参数且共享 map_2，原片冻结事实保留，不重复抽指定结果。建议按同机制动态及区域2取消复核签收。|
|MW-071|tbhero 模型及声音组、BattleHeroEntity.Die/Flee 与 BuildingHero.OnClick。57 人上线、展示、战斗、技能及音效。|英雄页详情切换修预取，157 委托技能、竞技场补齐；后补20点击声和死亡、逃跑，158按批准用自身骨架和镐头。|UIHero.Deactive 清选择、链接和模型；HomeSceneInput.EndPointer 实际渲染器与UI阻挡核验；BattleLaneView.Apply 仅死亡首变且未复活或明确 flee 时播放，BattleLaneEffects.Close 停声。ExploreEventDetailView.SetHeroMotion 只在 158 缺原动作时创建临时循环。|A/B/F/G。HeroBatch2Arena 第1片16.800～28.300、HeroBatch3 第1片7.500～39.100 记录8续接重启。raw/b/heroes 重算 57/57、950 动作4750样本、44房间2508模型及4620播放绑定、582技能729效果575 Buff、35导出；模型脚本唯一非零源缺口为158 mining，批准替代另核121样本及恢复。Joint057-dev/20261218-104014-c98e01d8 帧415 129有效点击发声，帧425 map_30 隔离137静默、125死亡和显式逃跑均播放且关闭停声。|无必要资源缺口。原7人无退出声，8 AttackSound 无独立触发依据。没有本地自然 flee 来源，若新增逃跑规则归070。未证实际采矿落点；原首次列表异步卡图短暂晚于文字，Bind 反复预取命中增加缓存计数，Shutdown 清空，未据此认定重复纹理。按资源工单建议签收，保留这些限制。|
|MW-073|tb adventurerandomevent → battle → monstergroup → monster，23图223事件，动作、技能、弹道、声音、奖励和入口。|原R3已补受击派发、41房间；206005和后区未自然抽中，固定关后续增加3个共享播放房间。|FightRuntime.OpenRooms 按冻结报告加载，BattleLaneEffects.Close 清声音、弹道、效果。按当前113章止点和804固定关复算，未改原表及历史。|A/B。raw/b/dungeons 核223/223、23 Scene、446组、1561身份、126模型、126攻击播放、40弹道、31效果、0额外怪技能，44房间6种受击声。MW073R3/20261218-034614-3e1d4fb8 第3片0.716～79.586 206003 实战、111→112收据，第5片0.710～13.963重启；回读41房间328例和40弹道归零。206005与206003同 map_30 GUID、七模型顺序、攻击播放与音组。7～20区93种模型×攻击播放全与固定关资源表重合。固定末批 R1 888 份产品清单仅语言簿变更。|无新增必需机制，按代表性建议签收。未声称206005或地区7～20自然实战，固定关证据仅用于共享资产/播放。|
