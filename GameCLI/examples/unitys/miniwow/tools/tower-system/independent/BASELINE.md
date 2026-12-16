# 圣印塔独立验收基线

2026-12-16，工作区 HEAD `70fe67c2a773572fab125ae317fc9c801059c578`。这是冻结前核对的参考事实与判据。尚无候选判定，不消耗正式轮次。验收者未运行 Unity、操作存档或工单。范围按[整批要求](../../development-tasks/NEXT-TOWER-SYSTEM-PROMPT.md)、[工作流](../../development-tasks/DEVELOPMENT-WORKFLOW.md)、[自动弹窗](../../continuous-01-14/INPUT.md)和用户本次决定。

## 来源和复核结果

原包 wxecf0e106809a477d 的反编译入口在 research/code-study/managed/decompiled/HotUpdate，下文业务方法位于 Zombie，另查同层 GuideManager 和 zfoocs。原表取 research/config-study/tables 下 JSON。对原表逐行读取，按引用计数并比对集合。以下为此次读到的文件 SHA256。

|原表|SHA256|
|---|---|
|tbdungeon|2a91f45a615beb757b4a6a293d2a05751985e6ab81e77fc0f78757adbc6593b2|
|tbdungeonchapter|441f21fd62b4f387d7bd3bb887c73b57f414c31cb8d336dafc7812a2ff73fc7d|
|tbdungeonheros|cdd92fb4dcbb850947175551660a1168cd2307f85b3bdd839ac2282d1eed1f16|

- 层 1～1410，ID 10001～11410，在该版原始顺序连续。每层 Heros 引 5 个不同敌方记录，全表 7050 个引用与敌方主键逐个对应，均有 tbhero。57 种英雄，Lv 均 1，Star 4～13，Power 2180～308927449，每条 40 个属性，共 282000 项。前两层英雄序列分别是 128/158/166/154/143 与 125/180/159/178/141。复查对手属性、技能和模型均按同一实例取值，面板战力只作显示依据。
- 章节 1001～1005 分别显式列出 1～30、31～60、61～90、91～120、121～150 层。Scene 前两组 map_0，后三组 map_1，PointType 依次 0/1/2/2/2，Icon 与 BattleIcon 为 Dungeon_map_1、Dungeon_map_1_1。151～1410 没有显式映射。塔页实际用四段背景，选人固定 Background/Dungeon_map_1_1，战场用 BossBattleScene。未发现这些方法循环使用章节表。核 150→151、末层和不可重挑战，禁止凭行数截断或虚构轮转。
- FirstReward 1372 层为 70008×10，14 层各 50，另 14 层各 100，10 层为 70043×5800。Reward 与 Condition 全空，Functions 全为空列表，NextReward 11 层为空。UIDungeonDetailView.OnShow 首格直接解引用空 Reward，需检验产品能显示真实预览且不伪造 100% 奖励。首层 NextReward 为 71004、19 层。预览共 21 种序列，逐层权重和 10000，90 种物品通过 tbitem 的 Tier、Quality.value 对应 tbtotem，每组恰有 5 个候选。

## 原方法与产品差异

1. UIMainView.OnClickTaskBtn 区分前往和手领，TaskProxy 更新 status 1 提示、2 才入 FinishedChapterTasks。PlayerProxy.IsMeetCondition 的 ChapterTask 查此集合，Dungeon 比较 curDungeonId 大于目标，功能位另由 OnFeatureUnlockNotice 加入并广播、按 ShowPopup 排队。原服通知到达先后不可由表推定。按已领取核本地开启，实测达成待领、领取、重开。UIMainTabsCom 的 Tabs/2 先判 1039 Trial（61501），UIPlayModeView 虚拟列表 0 为竞技场，1 为 1040 RunesTower（61506），锁态 2，开放显示当前层与持有量或已通关。1040 弹窗为“符文之塔”及 Function_7，入口为“圣印之塔”，奖励图标 71064/71065/71066。1021 在 61507 后，不能混用。
2. 15 章只派 61501、61502、61506、61507，保留 61505 定义，NextChapterID=0。61506 的 102001 是固定集结胜利，原表 map_1、序号 13、至少赢两路，奖励 70047×2 及 70008×100。单独手领 70001×2000。61507 需真实胜 10001，再手领 610102×1，AutoUse 的 GiveTotemEffect 产生 10102×1。StatueProxy 初始化读取 TotemMeta 的 long id、defId、inStatue 和 attrList。核库存归属、独立实例、未装配、失败全退、收据及重启，随机词条与装配强化留后续。ItemProxy 的通知更新余额，UIUtils.ShowRewards 只开公共奖励页。
3. DungeonProxy 通过 Group 获取 parties，再 SetGroup 发 DungeonHeroesChange。UIDungeonSelectHeroView 从全部英雄按战力降序，职业筛选只影响展示，空阵快捷取前五，非空快捷清空，手选可撤，依 Column 排序。空阵拒绝。开始锁点击并保存阵容、入战。DungeonBattleRequest.str 为空，响应有 idx、dungeonId、battleMeta，正常流程有 0.4 秒过渡和 1 秒等待。与 GroupBattle 的多路记录、税金、英雄消耗及 GM、领地秘境分开。
4. DungeonBattleController.Init 读取 BossBattleScene，正交半高 4.4×高/宽，双方从外侧各移 1.5，开场等待 0.2 秒，走入 0.6 秒再等 0.2 秒。按回合及动作回调推进，胜利庆祝后结束。UIDungeonBattleView 显示剩余回合，MaxRound=15，跳过初始半透明，开始 1 秒后可点。Jump 走 Finish，Quit 清理相机、粒子、场景、音乐与页面。原塔倍速 getter 恒 false，setter 空，产品沿用本地底座时单独检验倍速一致性。Finish 请求有 cancel 字段，普通调用未赋值。UIUtils.CatchError 仅 code=0 成功，非零用 Error_Message_编号，Finish 错误会退出。成功响应携 win、rewards、dungeonId、statsMetas、debug，胜利埋点读返回 ID 减一，更新待战层。结果页分胜利、功能开放、失败，查返回、调整、下一层、失败引导和伤害/承伤/治疗统计。返回触发 RefreshDungeonMainView，继续战斗保留音乐。
5. tblanguage.Dungeon_Info 明示免费逐层、不能重打、扫最新通关层、秘钥恢复与每日购买上限。UIDungeonKeyView 的 buyLimit 是剩余次数，按秒刷新，倒计时按毫秒差除 60000 最少 1 分钟，隐藏停计时。UIDungeonSweepView 读上一层，持有量整除成本，最少显示 1、单次滑条上界 1.1，Math.Round 中点取偶，加减夹紧，显示成本/持有，余额不足提示。DungeonProxy.RequestSweep 传 times，成功回调重算限值后按阶和品质降序显示 items。tbshop 404 为集市 1000 钻换 10 把，日限 12，12003 为限时商品，均与塔内购买分账。
6. 本次获准的本地规则为独立掉落表按预览权重抽组、同阶同品质基础圣印等概率。首层 71301/71302 权重 6819/3181，候选分别是 10100～50100、10101～50101（步长 10000）。挑战免费，胜利发首奖及一枚，失败免费重试。出战冻结战报，重启续播，结算才一次提交。末层胜利后只扫荡。每次扫荡 70047×1 换一枚，批量按实际次数。解锁不补，低于 10 每 3600 秒恢复 1，购买和奖励可超额，塔内 70008×100 买一把，每本地日 10 次。核满额后再消耗、离线、回拨、重启和跨日。上述抽取与恢复算法不声称来自原服。

## 交接后验证计划

|范围|核验方法及签收条件|
|---|---|
|版本与安全|查唯一轮次、冻结清单和哈希、最新全档及原生命名空间双镜像。首次及重启先识别顶层自动弹窗与真实关闭射线。正常与异常均查封片、逐值和哈希恢复、Unity 停止未暂停、无活动备份或录制。不得改用户档、调时或 GM。|
|自然链和迁移|核合法 15-2 接续、61506 前往及实际胜利、手领弹窗、61507 前往、快捷上阵、首层胜利和两笔独立入账、重启挑战下一层、单扫多扫、再次重启及返回竞技场。已领、待领、进行中及新入章分别核 RestoreSnapshot、InstallTasks、AdvanceCompletedChapter。历史调整档、自然档、隔离测试分列。|
|任务和引导|tbtask 核到 22 个指定层和 62602 一次扫荡，含 61507/62001/62201/62601 对应 1/5/10/15 层。核既有通关、错层、失败、取消、重复、批量。tbtaskunlock 与 tbguidetrigger 未见对应直连。1004049～52 指向 ExploreBtn、等 0.8 秒、102001、Boss 列表首项。1035001～5 和 1035006～9 从 Tabs/2 进 list/1/enterBtn、challengeBtn，首组点 quickBtn 后 startBtn，后组直接 startBtn。1054001～4 同入口后 sweepBtn、sureBtn。GuideManager.StartGuide 和 GuideFinger 会替换弱引导并查挂点，核滚动、迟到、关闭、遮罩和输入恢复。后续章只验契约。|
|战斗与账本|核换位异血量、空阵重复及无资格、阵容保存。追踪实例、技能、目标和每次效果，核同报告不同速率、群伤再治疗、快照重播。核开战、提交前后、领取后、重启的余额与收据。A、B 后迟到 A 不覆盖 B。加载失败、中断再开、退出后查 Runtime、相机、对象数量与主城输入。|
|扫荡及边界|未通关不可扫，零余额和余额变化复核，取消无增量，单次、多次、连点、购买次数不足及钻石不足分别对账。末层保持最新已通关层。核全表候选及权重边界，随机样本只证明实际产物。|
|架构和配置|源码漂移检查返回 stale，未刷新基线。冻结后对改动核实际引用及目标包重载、事件与卸载、实体事务、Widget/VM、配置数字键、Excel 官方导出加载、原生资产链、全量映射、verify code/architecture 原始输出、编译和 Console。|

## 画面对照

本机 catalog.sqlite 不可用，改从 extracted-resources/assets/data/ui/atlas/main 和 client/Library/GameCLI/TowerSource/extracted-resources/assets/data/ui/atlas 的 PlayMode、Dungeon 直接读 FGUI 包。用 tools/fairy_catalog.py 的 Reader 核三个包 1pyb9685、9egwkz0j、4roaginu。原 MainPage 36 节点中 Tabs 位于 (130,1426)，TowerSource/components.json 只收录该节点。PlayModePage、PlayBanner、DungeonMainCom 及八张 Dungeon 页面节点名与坐标逐项相符。未在 extracted-resources/videos 找到塔原片。场景和特效可从本机 TowerSystem/battle/assets.json、effects-source.json 追源，待核实际表现。

- 原画布 720×1560。试炼 list (7,182)、卡片 668×229、enterBtn (487,127)。塔页四段 720×536 从 y=-50、486、1022、1558 铺开，主挑战 (188,1424)、扫荡 (567,1430)，另有楼内挑战、上层云雾和双方各五挂点。UIDungeonMainView 用我方 FightModel、敌方 Model，返回胜利从 bg2 跑入，move 在 1.25 秒开始移动约 0.708 秒，2.25 秒 hero_out 换挂点，完成恢复 idle。核重入释放和迟到加载。
- 选人 quickBtn (500,876)、startBtn (188,1255)，战斗 jumpBtn (589,1414)，结果 nextBtn 与 adjustBtn 同位按状态切换。扫荡 slider (171,824)、sureBtn (215,927)，钥匙 buyBtn (220,901)。按宽适配后看整屏、相邻帧、动效顺序、弹窗与穿透、文字及按钮状态。1920、2400 和安全区实点，2160、2340 快核几何。每段记录原片哈希、PTS、操作与业务事件。

按 passed / failed / incomplete / not-applicable 分项判定，分别标明产品缺陷、工具失败、未验和缺证。两单共用最多三轮，整批汇总后交开发，复验失败、未验及受影响项。原始数据、动态和静态证据分别签收。未经冻结与正式证据核验，不签任何完成结论。
