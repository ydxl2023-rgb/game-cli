# 下一能力批次独立验收

2026-12-06。R 未参与产品实现，只维护外部观察器、明确声明的验收输入和本报告。目标为 `examples/unitys/miniwow/client`，不是 UI Studio 派生任务。没有提交、推送或发布。

**独立结论**：A 固定关卡、B 英雄事务/人数/实际技能播放及新增获得页生命周期、D 对话/自然前缀及真实升级在下列明确范围通过。C 和连续第四至六章 incomplete，桌面Inspector目视 incomplete；不能把专项结果代签完整批次或自然章节，MW-061/028/029/031 不建议 done。最终候选05零漂移，用户档完整7值已恢复，Unity已停止并明确交回M。

## 候选和复用依据

- 最终候选05 manifest：`client/Library/GameCLI/MultiPartyBattle/next-capability-candidate-05/manifest.json`，6225 文件，SHA256 `88cf811791cf0d308dedf3128b9e79ed94f515ff0ec810df18a150f4cbd7c197`。代码、源Excel/正式导出、资源/meta、Packages、ProjectSettings 均逐文件冻结。
- 04→05 精确仅 `FightRuntime.cs`、`UIFight.cs`：冻结 report.stageId 传入唯一 ShowLane 调用，标题读原 NameTextID。无配置、预制、资源、报告类型或持久化变化。[精确差异](../candidate04-to05.json)及[A的22个未变方法字节哈希](../a/room-stage-title/unchanged-methods.json)支持复用未改变的动作、结算、收据和清理证据，标题单独实际复验。
- 03→04 仅 BattleEntrySystem 原历史进度重放；04两参数首次派发实际复验，不用旧“重启后完成”替代同Play观察。02→03 的结算未来任务查询、请求同类型更名、获得页两个原生锚点修复分别有精确差异及定向复验。
- 首抽自动部署原13行修复/AD01–AD07独立7/7保留，适用范围仍为原首抽0→1，不扩大到所有新英雄。[保护证明](../first-call-baseline-preservation.json)。旧多人33项、058/062/063专项只复用已证明未变机制，不计作本批新增自然章节。
- [最终精确复用审计](reuse-final-candidate05.json)逐候选列出差异；对early-d-01用HEAD+保留tracked.patch离线还原原Recruit源码并验证其manifest SHA，再比较9个实际对话/完成方法体字节，全部相等，支持60644第二参数有效证据复用。不是仅凭文件清单推断未变。

下述 run 均以 `client/Library/GameCLI/MultiPartyBattle/acceptance/` 为根；原始 CLI 在各 run 的 `unity.jsonl`。完整输入来源、前后账本、收据、原帧 manifest、Console、恢复和候选零漂移均随 run 保留。数字结果由业务账本证明，不从压缩录像推导精确余额。

## 能力矩阵

|判据|独立结论与代表输入|原始证据及边界|
|---|---|---|
|A01 原配置/怪物/Boss/技能/资源|passed：101003、101004 的原配置、原地图/模型与首奖；Boss8000001按现有v3效果消费|03实际完整战斗 `20261206-110334-party-natural-fixed-battle`、`111052-party-natural-fixed-battle`；每关3路全胜，逐身份/HP有序账本各91效果，另有v3公式/技能审计。开发78/78不是R结果。固定最小编队及未知普通掉落不恢复的既定边界保持；未选池成员不冒称已实际出现|
|A02 两参数真实通关/取消/负局/速度|passed（本批变更范围）：两关合法6英雄真实完整通关/原首奖；7英雄138实际换位/正常与倍速同冻结报告；负局原失败及修复前后分别保留|03两胜源档均未注入装备、个人钱包或资源；02负局 `103947` 发现A04未来任务查询缺陷。05 `124523` 两标题短跑没有结算，不重复充当完整胜利|
|A03 固定关卡隔离/旧报告/重复|passed：真实A101003→B101004后再投A事件；实际A/B已存在结算与集结收据拒绝；format3/4、规则2/3、format5原字段/值和规范Capture往返|05 `20261206-125300-party-fixed-boundaries` 的 `actual-stageA-after-stageB-and-duplicate-receipts.json`、四份 `actual-archive-roundtrip-*.json`；aggregate精确不变。FromObject内存Single/Double误判的124523工具失败保留；改用实际SerializeObject→Parse检查持久JSON，未放宽原ID/HP/动作/版本字段|
|A04 失败/立即新场/退出/清理|passed：101004真实Gather后声明单模型故障→正常所有权清理→立即新Gather/Back；真实进入房间后Return→新B→旧A完成/关闭/载入回调拒绝|05 `125300`，`load-fault-scoped-result.json`、`interruption-scoped-result.json`、`fixed-boundaries-scoped-result.json`；原预期注入错误单独保留，后续原Play/重启Console0；Runtime/房间/资源归基线|
|A05 首次派发历史进度|passed：60543/60756两组同Play后派发立即Completed/progress1，重复TaskChanged两次不改aggregate/tasks|04 `20261206-114628-party-dispatch-observation`、`115139-party-dispatch-observation`；真实手领60435/60644触发章界。前置任务状态为声明夹具，不是自然章通过|
|A06 实际房间标题|passed：三路101003为3.碎石坡、101004为4.林间岔路；速度切换后保持，取冻结report身份|05 `20261206-124523-party-fixed-boundaries` 的两组 `title10100*-actual-room-headers.json`、前后速度和原图；独立观察器只读实际Text，不调用ShowLane。录像scan/inspect已读；未把入口/总结果标题代替房间标题|
|B01 第6名真实取得|passed（实际发生的一条合法链）：当前自然第三章输入实际5英雄，既有5哨实际依次139/143/143/139/127，第6名127合法取得|02 `20261206-101430-party-natural-prefix`，regularCount3→8，哨5→0，归属5→6，部署仍4。前4各转10碎片。本次命中不能证明有限5哨保证；未扩池、选种子、保底或赠资源|
|B02/03 AutoUse事务/重复/恢复|passed：30127/30138参数；真实60753事务激活138，初星1、库存不留30138、regularCount不增、不自动部署；重复/错误收据及溢出原子拒绝|02 `101956-party-detached` 的12项明确脱离live事务；`102555-party-activation-ui` 真实领奖/未确认完整Stop/Play恢复/原生确认/重启不重发。初始任务就绪为声明夹具，不是自然60753到达；后续加载/双pending另列|
|B04 实际装备人数|passed：60540/60755的HeroEquipmentLevel(1,0,1)分别5→6/6→7，由最后一个实际交易触发；7人不足/取消/重启|02 `103052-party-equipment`、`103510-party-equipment`、`104626-party-equipment-insufficient`。初始归属/装备/钱包就绪为明确夹具；最后交易actual。个人钱包-113/铁匠待收+113，玩家库存不变，不冒称自然装备资金来源|
|B05 部署/容量/观察/获得页|passed（已执行范围）：真实部署6/7及60754目标7，容量沿现有6/7；新增奖励不自动上阵；获得页两个锚点修复视觉关闭|02两人数交易run、04实际升级容量7、`120129-party-reward-queue-ui` 127新→138重复展示/2400安全区重启；03 `111954-party-reward-adaptation` 六组几何/1920及2400安全区真实确认，scan/0–3.5s inspect确认只有中央3图标、左边缘无残图。归属/装备/部署/累计招募分别检查，不混用|
|B06 原初星138实际战报与播放|passed：原1380101→2003801，换位后同attempt面对3活敌命中3互异目标；实际模型hero_20038、火系源粒子/3弹道/HitTimes .533、每目标冻结结果消费|04 `121506-party-random-targets` 实际Swap报告不是detached；05 `124523` 外部172帧实际样本，3目标血条均至原报告0，正常→2倍速不重抽。另一1/3上限、5活敌组是脱离live泛化参数测试，明确不称自然波次。没有提前解锁2/3星技能|
|B07 获得页加载失败/关闭失效|passed：真实60753提交后声明null资源清理加载所有权、保留全部业务事务/Home恢复，正常重试原页可确认；实际持有加载→正常Return→释放真实资源，迟到不建页/不访问已销毁实体，重进恢复同一pending|05 `20261206-130859-party-reward-lifecycle` 两组scoped-result均通过。只对一个资源使用外部UILoader故障/延迟适配器，其他资源走原loader且释放前恢复原adapter；完整重启不重发，原Play奖励queue/实例自然清理后Console0。一次预期Unable to load UI resource完整栈独立保留，明确清为后续业务基线，不吞普通错误|
|B08 付费pending与激活pending优先/恢复|passed：paid Call先显示，ResultClose不再次收费/改paid receipt，关闭Call主页面后同Play显示pending138；合法未领奖60112号角先播，原视频结束→自动领奖→TaskClaimed继续激活队列，实际确认/重启不重发|05 `20261206-131535-party-reward-priority` 两参数；组合是明确声明fixture，paid Call字段/收据取本轮真实自然draw0，pendingHorn取原实际已付费观察，激活队首取实际60753提交。60112最初Active/progress0、无完成/领奖receipt，实际结束后Claimed/progress1、只新增60112原10金币/receipt60112，regularCount8不变、激活队首不变。不能拿“已领奖旧task+强塞pendingHorn”的矛盾输入证明缺陷；合法间接自动领奖链已有效，不添冗余推进调用。额外 `132205-party-reward-priority` 读全10金币奖励自然清理后原Play Console0及完整重启|
|D01 对话/导航|passed：60432原铁匠3036、60644原狮鹫3041，两原NPC、原句/立绘、中断/重启、末句才完成、手领奖励；60002仅一个导航所有者|02自然前缀 `101430` 与早期第二参数 `093005-party-dialogue60644`（early-d-01候选）。对话/路由依赖逐文件精确复用，第二参数是独立夹具，不签自然第五章|
|D02/03 奖励/材料/账本|partial：真实10010微光10及60432铜30/微光15手领、重复拒绝与原Play奖励自然清理；60437原30/15及6011铜锭商品来源已核配置|自然前缀 `101430`。自然没有到60437，未把未领任务奖或夹具当材料来源；7份需84铜/35微光，原奖60/40，缺24铜有真实6011商品每铜10金币。自然7英雄装备资金仍依赖C；旧062/063未变边界定向复用，不声称全自然供应链通过|
|D04 真通101003→升3|passed：实际两关胜利续档659359…真实原生升级支付玩家金币3000、村庄2→3/容量6→7，其他钱包/库存/装备待收/收据/部署/归属不变|04 `20261206-120837-party-natural-upgrade`。升级后typed SHA `f7aa11e1a4a918a0eb71ea3eff9c6c99b4113effbb496c5f9832bf498fc28597`；仍60330。集结60543不代替通关，058旧规则夹具不代替本次真实资格|
|C01 准备/业务|preparation only / incomplete：已核原事件身份/入口、201001五波、map_11、TaxPoint及税页原方法/资源/接口归属|[C-PREPARATION](../C-PREPARATION.md)。正式随机副本和税事务未落地；发现、号角取消/失败、随机波次、金币分账税率、未知掉落裁剪仍待批准，不能签MW-061|

## 连续内容与经济

自然前缀确实从第三章合法5英雄输入执行修铁匠/手领/3036/60432/普通招募，实际停在第四章 **60330 Active**。同候选自然前缀typed SHA `ecc3fb76ca167cb2d410605e6d5fc7599e0e16f1e18ce0152752cc47aabb3dfc`。后续03真实两关和04升级续档保留，但跨候选修复续跑不能拼成一次最终自然章节通过。

MW-028/029的自然第四至六章均 incomplete；MW-031要求真正新档在同一最终候选连续前六章，本轮没有执行，不能用第四章检查点、旧首三章或能力夹具代替。第7名138的合法原奖励链能力已通过，尚未自然走到60753；138初始个人钱包0，不能无授权赠款装备。

玩家金币、英雄个人钱包、铁匠待收、税金、事件奖励各自记账。真实修铁匠玩家21010→19910；10010材料独立手领；60432才发30铜/15微光。真实127取得不是保证；真实升级支付3000有独立账本。没有以夹具填平C未决经济链。

## 代码、架构、原作与静态限制

05全项目code-candidate05、architecture-candidate05通过，实际Unity编译/保存/Console0原始证据由M冻结交接：`integration/20261206-122733-148642.json`、`123027-315646.json`、`123027-714800.json`。首次CLI编译operation canceled保留，不算成功。当前code规则 oathx-code/12（155手写运行时文件）0 error、7 review；架构 oathx-architecture/1（202文件/11系统）0 issue。[M人工复核](../REVIEW.md)逐条说明提示，不宣称0issues或全预处理分支通过。

R按原实际方法/目标重载检查ShowLane/OpenRooms/Prepare/CapturePlayback/OnUnload、HomeVillage奖励候选Commit/Acknowledge、Recruit Restore/Show/Close、TaskEntity只对真实Active实例上升投影。UIResourceManager LoadResource终止/空资源、UISystem loadingMap请求身份/Close与两UILoader重载均直接核源码，测试门控仅是外部故障适配器，不进入正式Assets/包。development索引仍stale559/196，未刷新哈希冒称全部审阅。

Inspector实际Selection/Repaint、Metadata类型/GlobalObjectId/引用、GUID与Console已核；**桌面Inspector目视incomplete**：computer-use标准import被可信RPC模块目录边界拒绝，未改信任或绕过。不拿原生引用检查、编译或UI画面代替Inspector目视。反射、生成目录、第三方、非Editor构建和动态视觉仍受静态覆盖边界限制。

## 录像与工具失败

所有原帧在各run的 `*-raw-manifest.json` 中含文件SHA；`encode_recording.py`逐帧验hash，按真实frames.tsv时间戳作垂直翻转观看副本，无原帧改写。`Library/GameCLI/NextCapabilityBatch/acceptance/media-candidate02-*`、`media-candidate03`、`media-candidate04`、`media-candidate05` 各段有 `video.json`、`scan.json`、聚合图及txt索引。先scan读图/索引，再只inspect相关疑点。

- D60432奖励9.8–14.5s inspect确认原铜/微光纹理与自然消失。
- 获得页03适配0–3.5s inspect确认1920→2400原3图标/锚点；04实际Swap6.2–8.5s inspect确认popup交换、预测刷新和Back。
- 05实际101003 12–15.5s inspect确认三路正确关名、138原火系施法/三目标命中与速度切换；101004 9.2–10.2s inspect确认实际三路标题。完整三路通关录像仍引用03原有效证据。
- 05获得页两组loading failure/真实迟到资源、两组paid Call/Horn优先及最终Horn补证均scan读图/索引；132205额外7.7–10.5s inspect可见确认后的原金币飞行及自然消失。业务观察记录playback true/queue0/tracked7/rootChildren9→自然false/queue0/tracked0/rootChildren2，原Play立即Console0，未先重启清掉异常。
- 两次102310/102541观察器Vector3自引用无效运行保留；124003启动桥取消、124209脚本RestoreUser未先Return、124523内存浮点审计、125838启动外部观察器加载取消、130241注入Console消息含栈校验误判均明确是工具失败，已安全恢复，不计产品通过。
- MiniwowHomeProbe.SetResolution会新增GameView尺寸，后续外部R环境适配只读已存在实际1080×1920并设runInBackground/QueuePlayerLoopUpdate；不重复AddCustomSize。CLI endpoint随domain更新，读到Login真实就绪后才载外部观察器。没有重试业务意图。

## 用户保护与最终交接

每个测试前重新捕获当时最新状态、完整native namespace、Play时typed/runtime，双备份及hash；停止态typed明确N/A，不为捕获而Play。初始0857业务档保护封装SHA `d37db8c7ca010e5355766d0268967e47b60b7f5adfb1f06f295cc37234f219be`；完整native7值SHA `7258e8615d9ae43871bf7179848094944533d258164023a324cf747f608b5eef`。新捕获archive含时间戳所以archive SHA不同，但业务值和完整7值与原档逐项相同；每次恢复结果均与当次新捕获逐项相等，最终直接使用1321捕获目录，不用自然测试续档或历史S0。

恢复顺序为结束录制→正常Return安全停用/持久化→确认Login及Home Runtime归零→恢复引擎session缓存并Save→正式typed Restore/Fingerprint→Stop→完整7值逐键相等/双备份hash/无活动backup→候选6225零漂移。最终 `20261206-132205-party-reward-priority` 全部通过；05:26:50 UTC只读再核Stopped/nontransition、Console0、完整native7值等于最新1321捕获及0857初始用户捕获、无活动backup、05候选6225零漂移，已明确交回M且不再Play。

[最终交接](FINAL-HANDOFF.json)保留最新恢复目录、目标namespace SHA与实际状态；[原始证据索引](RUN-INDEX.json)逐run区分有效专项、保留失败及工具无效运行，列CLI/账本/收据/视频scan/inspect SHA。报告不建议把任何未满足完整定义的工单改done。
