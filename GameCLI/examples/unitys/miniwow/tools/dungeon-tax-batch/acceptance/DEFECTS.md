# 本批缺陷与差异复验

2026-12-06，R维护。开发自测发现与独立验收发现分别标明；没有实际复验不改passed。

| ID | 等级/分类 | 候选/真实触发 | 预期/实际 | 责任与状态 | 影响复验/原始证据 |
|---|---|---|---|---|---|
| D-GOLD-EXPORT | P1，产品配置导出缺陷，由M开发首链及R独立oracle发现 | candidate02，当前真实五英雄副本事件成功集结，原号角3→2，开战前独立检查冻结report | 原Excel普通Gold5/精英15；正式导出FightModelConfig Gold全部0，冻结敌Gold0，被oracle拒绝。e2cs Utility.TryFullFillClass缺long scalar分支，非resolver遗漏字段 | M源列改受支持int并正式重导，账本/participant保持long；**R candidate04独立自然三场通过此项：税21/22%、5/7人、2/3人路线、实际Gold5/15及逐人守恒** | `NATURAL-C04-LEDGER.json`：350=280+70、495=390+105、480=380+100；真实税点、税70手领及各事件奖均有R原生交互。旧151126开发失败/Gold0 report原始证据保留，不计通过。 |
| D-TAX-ENTRY | P1，原入口导航目标错误 | candidate03，M已真战斗两胜一负、回村真交税62、手领60330后tracked60431；实际TaskClick发Guide1025001/Navigate60020，30秒仍无UIHomeTax | 原GuideManager以entrance.transform.position导航，center仅供体积；错用TransformPoint(center)形成PathPartial，原点为PathComplete | M按原方法修复。**R candidate04真新档原生导航→报告→实际领70→60431手领通过；60330领奖前四条税仍pending/balance0，正常Return/重进后实际交税，未重复net** | R162929原生射线、旅迹、逐人账、完整前后快照与059录像；新档同时自然覆盖60002/60017/60019。原152243阻塞、M155037续档及恢复证据保留，不把M自测替代R通过。 |
| D-PREVIEW-IDENTITY | P1，可见异常 | candidate03开发战斗视频0.729/0.872秒 | 90001预览出现巨大黑棕贴图矩形，未见稳定终态 | A/M在candidate04按原scale195换算1.95并复用Inn PMA材质绑定；**R稳定2.25秒截图及scan→inspect复验：黑矩形消失、90001野猪可辨，此项修复通过；另见布局缺陷** | R162929 `034-random-stable-native-preview.png`；观看副本`random-first-tax21`、inspect0.7–4.7秒十六格。预览不扣费由原before/preview项数相等独立核验。 |
| D-PREVIEW-LAYOUT | P1，原稿偏差 | candidate04原入口稳定2.25秒，白色标题覆盖野猪/横幅 | 原Name为深棕、左上、auto宽高，04为白色居中Wrap；原201001.Transform[0]=58.95上移未应用；Boss应插在n20横幅前的原层级也相反 | **R最终05独立184050修复复验通过**：深棕UpperLeft/Overflow/PreferredSize，模型(540,-967.575)/1.95，sibling2在banner3之前；1920/2400 full/safe及2160/2340原生指针、预览不扣费、map null/迟到清理均通过。04仍保留其历史未通过结论；05自然新档条件另验 | 184050六原PNG/六布局JSON、viewport-candidate05-review接触表；1920full和2400safe两片先scan各一atlas+txt已全阅。标题/野猪/横幅分离、说明可读，无需完整帧升级。 |

以下是工具缺陷/适配，不归产品通过或失败：

- T-OPENING-START：R155423唯一新档在实际Movie阶段VideoPlayer prepared/paused/frame-1，15秒无实际走帧。旧VideoStartupGuard只覆盖UIRecruit；已加可选名称，默认行为保持，R显式覆盖Opening。155423原失败、phase-Movie、typed原字节和sole-fresh marker保留，用户完整恢复；160243从同一Movie字节继续后实际走帧并自然完成开场，未注入完成事件。
- T-EXACT-ABSENCE：155948原Movie字节仅有village键；旧RestoreUser覆盖而不删除用户原task/opening键，完整typed断言拒绝，尚未ClickStart/抽取。工具改为恢复源的真实缺失键后逐字节安装，原输入未改、没有PrepareReplay重置。155948完整恢复d51ad270…/7值/无backup/Stopped。
- T-CHAPTER2-DIALOGUE：160243已自然完成首章并Return/重进，真实领取60212/60217；60218Active/pendingHorn0。新简化runner遗漏哨子前原对话动作而等Fracture100秒。对照既有有效second_conversation补Continue/Brother/Horn等真实按钮流程，以原章2typed SHA d00f3ba1ed7a2e95b6b476c52027e121980b755007d6e62830b8317ecf7b6d17交161407继续；不重建、不重放已领前缀。160243用户档完整恢复d51ad270…/7/无backup/Stopped。
- T-DIALOGUE-SCOPE：161407真实完成第二章60218/60219/60220（普通招募1、原139），60321通用对话工具在任务导航尚未呈现对话时点击了附近HornClick，打开普通招募而未Draw，120秒后工具等待失败。原有效章3工具仅等3037文本后Continue；新工具已限定60321/60432/60644只处理Continue，Brother仅60217。typed SHA63fc368188543d17917ac446d56048fab59b39e3436a167c57e022fb4cdacd2b交162109从已完成章2继续；没有再次招募或重领前缀。用户完整恢复/无backup/Stopped，未据此认定原导航产品缺陷。
- T-OBSERVER-MODULES：r12外部编译新增原生Video/Audio观察恢复方法时，先前csc命令缺VideoModule/AudioModule引用，compile失败原证据保留；r13从同版CoreModule目录补真实引用后exit0，r14新增只读页面生命周期及外部门控恢复后亦exit0。均未编译或修改正式产品。

- T-REWARD-QUEUE：旧PartyReviewObserver.TaskRewardPresentation硬转Queue<Config.Task>，产品已沿原奖励队列支持Queue<HomeReward[]>。新DungeonTaxReviewObserver用IEnumerable和奖励数组读取，DungeonReview.parsed路由；旧raw保留。TaskRewardFlowReviewObserver原本已泛型无关地读Count/IList，不需改产品。
- T-REWARD-ROOT：税领取飞行奖励尚活跃时，当前rootChildren包含临时孩子，不能充当自然清理目标。新外部RewardFlowSnapshot按实际仍存活、直属root的rewardInstances扣除临时孩子得到rootPermanentChildren；后续runner使用此数。r04外部DLL已离线编译。已启动r03进程不热改；如发生超时，保留实际已提交业务/原Play Console，不重试领取、不算产品失败。
- T-UTF8-SELF-CHECK：初次inline oracle工具自检按Windows GBK读UTF8原表失败，随后显式utf-8-sig修正。仅工具自检，未操作Unity；记录在oracle-selfcheck.json。

R后续只读核验 `020-random-paid-and-frozen.json`：attempt `42ca496206b84e48a538c8758e08691a` / event `a19ad085cb1745f2bea6d2c4f99d874e`，已创建49个敌实例的冻结Gold均0，号角2。原文件SHA `dd2a1d1250406626d56e7f12b228cb6c267b6b69450f28c7a3b5bab35d3970a5`。当前candidate03正式bytes的30085..30089为5、30090/91为15。记录见 `gold-defect-raw-inspection.json`；该次检查只对应静态导出，candidate03随后实际开发链的范围见下段，完整税链仍未通过。

candidate03后续M开发原始结果由R只读核验：`025-random-independent-conserved-ledger.json` SHA `8ce9019a95ed804b2b45322421967f6a762b1f33978f1a54a165d88aa26aa8a7`，attempt `874c6344897e4e158b0f07c0a73e8a36` / event `7e3605f7fc6d41c1817bafee253ca0cf`，税21%、两胜一负，300gross=238net+62tax；最终真实续档四条entry均submitted、tax.balance62、冻结敌Gold集合[5,15]、号角2。说明D-GOLD修复的导出/本次实际数据及数学链已获得开发实测和R原始证据复核，税入口/领取仍受D-TAX-ENTRY阻塞；这不是R独立交互签收或第二组参数通过。

每次产品修复集中合入后由M冻结新候选，R按影响复验，不编辑产品消除缺陷。其他未变能力按精确文件/方法和历史有效证据复用；不因上述工具适配重跑首三章专项或将跨候选局部拼接为自然前六章通过。

后续保留的工具适配与有效范围：

- T-ROOM-TEARDOWN：固定战斗frame4847仍有三房间/场景异步卸载，旧工具过早要求0；frame4861自然归0且同Play Console0。等待原异步清理，不强Destroy，不记产品泄漏。
- T-FIXED-AUDITOR：通用旧审计器只允许101003/4，首章101001/2被旧白名单拒绝；新自然工具只在该作用域临时接原已有效fixed auditor，结束恢复，并给各stage独立证据目录，未改产品或重放已领奖前缀。
- T-TASK-ORDER：138完整重启后的任务数组序列不同，全部42项ID/status/progress相同；按ID逐值比较，未伪造任务完成或重领。
- T-STARTUP-RESTORE：domain更新和后台窗口曾使普通读取暂不可用/视口仍969×715；工具改为observer/Environment恢复正常后台帧后等Login，读取最新endpoint，只重试只读观察，未重试play/领奖。尺寸正确时不重复SetResolution；启动前失败也无条件走restore_latest。170753未建typed backup的启动失败已以当次新保护原生typed文件恢复（避Win206大参数），原始恢复目录保留，7值逐值相等、Stopped/无backup。
- T-FIXTURE-LIVE-CACHE：171847 horn0实际拒绝通过，随后Return/RestoreUser仅更新prefs，HomeEntity存活缓存仍horn0而非新fixture6；实际输入校验及时拒绝。不同输入必须完整重启；同一six fixture链取消→故障→换位保持真实已消耗号角不补满。
- T-SWAP-AUDIT-BASELINE：172825实际E已三胜435=347+88，旧审计拿换位前paid.deployment要求终局全等。独立重审只用原party-observations第29条实际post-swap快照作收益前基线，费用/钱包/税/收据全不变、波次/Gold/税率冻结；actual-swap172825-independent-audit/RESULT.json通过。174440仅原已结算typed续交税/领取与事件手领，无重战或重抽。
- T-RESOURCE-COALESCING：175839税null故障和恢复成功，旧税A实际pending后Return正常取消UI请求；新B请求存在，但同路径底层UIResourceManager合并加载，测试仍扣住A而错误等待B先完成，40秒超时。实际loadingMap只有新B，原error仅声明的null。修订外部测试先确认取消旧request/排入B，再放行共享原资源，不能要求绕过原BeginLoad合并机制或修改产品加入重复加载器。失败run完整用户7值恢复、Stopped/无backup，不计整run产品通过。
- T-PAGE-FINALLY-BRIDGE：180641在安装声明输入后的完整重启，仅外部Assembly.LoadFrom/Environment桥接180秒读取超时，业务未开始；finally先读门控Snapshot也取消，阻断旧恢复调用。原Console0。R立即单独恢复，`180641/interrupted-recovery-181402`按180641自己的最新保护读取缓存/原typed恢复，7原生值相等、Stopped、无backup。恢复前只读native窗口截图后桥接立即可用；新runner在domain桥接前恢复窗口，并将门控观察失败隔离、强制进入restore_latest。恢复工具初次误用正常测试构造器因当前仍测试prefs而被verify拒绝，未执行Unity；修订为仅创建恢复会话/沿原恢复方法，不调用start/install或任何业务动作。原失败与恢复均保留。
