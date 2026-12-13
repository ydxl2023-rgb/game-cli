# 补齐第2轮／英雄总第5轮：原过程与 UI 动态独立审查

审查者 `final_media`，未参与本轮实现。**第5轮原过程／UI动态整批：failed，必验可见播放与服务反馈仍 incomplete／blocked，不签整体通过。** root已要求停止共同可见阻断后的重复调用，唯一运行者停止业务并完成停用／精确恢复；B10中断片退出码未知，按文末原始事实保留。本报告只审现有原片，不要求补录、不新增会话或第6轮。本人未操作 Unity、产品或用户档；第4轮已 failed 关闭，069原三轮和全部原始记录保持原状。

冻结候选 `client/Library/GameCLI/HeroSystem/completion/candidate-total-05.json` 实算 SHA256 `68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb`，9429文件。只接收独立运行者在同一候选、唯一输出目录内的 `closed` / `captureKind=window-video` 原 MP4。审查使用现有 analyze-video 的 scan 聚合图及时间索引，然后 inspect 关键或缺陷区间；不换后端、不生成录制 JPG 序列、不补采集。

## 实际源码与原 UI 判据

26份定点实际方法、阅读范围及哈希见 [来源小索引](UI-DYNAMIC-TOTAL05-SOURCES.json)。根／产品／client AGENTS、产品 Skill、共享 development-rules、development README及 FRAMEWORK / SYSTEMS / CONFIGURATION / AUTHOR-STYLE、战斗开发与验收 Skill、group-battle约定、070计划第7节、071边界及第4轮最终报告均已阅读。源码漂移检查再次为 stale、559文件，未刷新基线，不声称完整源码审计。

- 原 `HeroProxy` 以 ACK 更新候选、冻结结果、等级经验、期限、倍率和价格；本地候选／经验规则按用户批准差异核对，不能冒称原服算法。
- 原主招募三个 `223×360` 槽、自己的 FightModel idle 与品质背光；实际修复采用原 PPU 一次投影、去重复父 Graphic，静态原 Body 走独立 GameObject 显隐，Image.enabled 归 SyncSprite；是否可见正确仍须原片验证。
- 原 Calling 保留灰态轮转、加速／减速到冻结结果、爆开、品质光／底环及跳过后结果，关闭停止序列／销毁效果。Result 关闭后才打开招募升级提示。
- 原技能详情分别保留当前与后续说明 href，按具体词段定位并读 Language(href)，为语言解释气泡。旧链接代表不能扩大为全英雄全词条。
- 原 BattleCharacter.Attack 的多动画串行，Hide／粒子／命中／声音并行；命中与数值时钟分别为 HitTimes、HitTimes+DamageTimes。Lightning 按冻结 selectors 顺序从上一终点接到下一目标，FireTime 后逐段 EjectTime，长度／3及方向控制缩放，不能用直飞弹代替。
- 原 BuffPlay 按本人挂点／方向装配；循环粒子随 Buff 销毁。157父委托需核实际选中子技能／Play及本人20057模型，不以配置存在或房间账本代签可见播放。

本人使用已有 decode_ui.load_package/component **直接读取原始 bytes**，核 Hero 的 CallHeroSpine／CallChangeBtn／CallingHero／主招募／Calling／Result／HeroDetail／SkillDetail，及 CommonDescBubble 的几何、关系、控制器、gear和transition；原Hero包 SHA256 `59b8019f98083562b67d299f2fbca6a8e47a0d27351223631031cf4eb456b182`，Common包 `0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202`。这是原UI资源阅读，不是原服运行观察。

## 本轮审片边界

待唯一输出目录与最终 cases 交付后，记录每个原MP4／manifest哈希、关闭及解码状态、逻辑／实际采集尺寸、实际读取聚合图与索引、关键 PTS、夹具身份和可见结论。工具失败、产品缺陷、证据缺口分别登记；账本／rooms／finished不能替代可见过程。音轨无听感签署，仅接受可核原生 AudioSource 调度／samples与停止清理旁证。

必验重点：主招募修复及3→2→1 Calling／结果取消恢复／实际到期换池；真实13胜780检查点继续129第14胜首次升级→属性／href→部署新战斗→结算返回→完整重启；145本尊部署／集结／技能／结算回城及医院／旅店／铁匠受影响反馈；多动画／Hide／Lightning／投射物／157委托与精灵／倍率／回放／中断清理。高星、经验、时间、材料输入分别明确隔离，不挑seed、不冒称自然。

## 未变证据复用

04→05两份冻结manifest对 Hero/Common及相关技能说明输入共816文件精确比较为0变化，来源小索引保留该路径哈希列表摘要与具体方法。旧第4轮132040的 L02–L06 已签代表过程可按 [第4轮原证据](UI-DYNAMIC-TOTAL04.md)及其 media-analysis/independent-media-index.json 复用；不重录，不将原工具失败覆盖。LanguageConfig本轮有变，单独限定为招募按钮文案范围；不以816项比较冒称全语言表未变。新自然129链仍需实际检查自己的属性／说明入口，不能以旧125／139代表替代成长消费者。

## 当前签字

**failed（必验视觉 incomplete），passed=false。** 招募三项原可见缺陷代表已修复，真实129首升与新战斗、145本人真实战斗可见通过；医院恢复反馈、旅店完整重启恢复、铁匠及必需隔离原生播放未全部得到可签证据。根因未明的可见前置问题不判成产品缺陷，不以静态装配／标量／rooms／finished通过豁免。唯一第5轮额度已使用，不自行追加第6轮。

## 第5轮实际审片记录

唯一输出为 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-144432-party-hero-completion-batch/`。round-start UTC `2026-12-13T06:44:53.148903+00:00`；candidate-before 为正确68751ecf、9429项、changed=[]，32复验与23复用一致。下表目录均相对此根；所有已签具体媒体身份／哈希和图像索引最终统一保留在本人的机器索引。

本轮共40份有效closed/window-video原MP4均重算与manifest匹配，exit／decodeExit为0；其中实际审读30片，106份聚合图／时间索引／最小完整帧产物留哈希，另登记30份cache.txt元数据，合计136个分析产物。身份登记不代表逐片可见通过。全部身份、实际已读范围与B10中断片单列于同根`media-analysis/independent-media-index.json`，SHA256 `b6a807237525de746ddba365f4bbd45b262520cbf18bb1e21a8c58582d350614`；轻量最终签字见 [UI-DYNAMIC-TOTAL05.json](UI-DYNAMIC-TOTAL05.json)。

|原片及实际阅读|已观察过程与边界|
|---|---|
|R02重启前2.215s scan12；重启后3.876s scan16|重启前后同一既有英雄结果保持，后片约3.103s起ACK回主招募。旧reconcile expected断言由功能审查区分，不据该外层assert判可见恢复失败；不以片中结果保持证明精确防重账本。|
|R03，24.385s scan23；inspect9.2–11、23–24.38各16格|真实Home行走到招募，旧三人本人模型大小正常、未遮顶部经验／等级／倒计时，Calling→爆开／品质光→结果→新动态三人池可见。9.903s旧主页面及23.625s新主页面均保持各自区域；所审入口／结果切换没有旧不透明白矩形。UI04-01代表修复通过，UI04-03仍须实际到期片。|
|R04，5.348s scan18|2.300s原说明模态、2.600s回主；2.872s等级概率模态、3.300s关闭；3.900s回Home、4.900s重开。关键控件在屏内，主模型未挡顶部。|
|R05，17.766s scan23；inspect15.4–17.65共16格|动态三候选完整轮转／灰态与结果光；15.694s起获得页、16.283s回待确认结果、16.872s回主招募、17.608s回Home。绿按钮“换一批”明确单行，UI04-02代表修复通过。首次获得与结果先后可见，不以此代签付款／拥有权事务。|
|R06四个after-restart-1，True1=12.051s scan24／True3=12.132s scan24／False1=12.589s scan23／False3=12.506s scan23|明确owned×multiple隔离输入，真实重启后从Home走入口→Calling skip→结果／首次获得层→主招募。三倍结果为同本人价值，主候选与3倍标／已抽标正常，单行换一批持续可见。重启前主段只登记来源，未重复精查；不能以其Home／Login画面判业务页缺失。各结果精确+10／+30／+20与事务由功能证据签。|
|R07，45.509s scan48；inspect23.2–34.3、35.5–44.6各16格|完整等待3→2→1 Calling，轮转／灰态、爆开和品质光／底环、自动转本人结果均可见；二人30.572s爆开、31.309s起绿光，一人40.935s爆开、41.539s起绿光，44.558s本人结果。主页面比例／3倍标／已抽标及续招300→240正常，整池用完后新池可见。|
|R09稀有确认4.256s scan19+inspect2.2–4.2共16格；当日抑制2.711s scan14|2.331s提示、2.592s勾选、2.722s取消回同池；3.244s再开时未勾选、3.506s勾选并确认，4.028s新池。same-day片2.300s直接换池。稀有英雄拥有／剩余候选为明确隔离输入；普通无Star片只登记身份，未重复同型过程精查。|
|R10，5.297s scan20|已有结果ACK后主招募，4.000s满级概率页、4.265s关闭，4.739s回Home；模态关键内容和返回可见。满级为明确边界输入，不是自然百级达成。|
|R12前10.969s scan23／后4.795s scan22|真实走到招募、10.800s二人Calling后封片；正常完整Stop/Play后，后片先恢复冻结新获得页，3.100s回待确认结果，3.700s回主招募，4.711s回Home。支付、freeze和重启间精确防重以同次功能证据限定，不从图片代签。|
|T02，13.050s scan22+inspect9.5–11.4共16格|9.748s刷新模态显示免费刷新与50钻；10.119s取消回同池，10.491s再开，10.987s付费后新池，随后回Home。主模型与顶部正常，未见旧白矩形。|
|T06后重启4.255s scan20|到期不能吞掉冻结待展示结果，0–2.655s保持本人结果，3.034s起ACK回主招募、4.100s回Home；精确pending优先／收据由同次功能证据签。前片仅登记身份。|
|T07后重启62.004s scan三图71格+inspect61.2–62.003共16格|真实主招募等待实际短窗口到期，61.758s仍旧池，61.809s切为新池背光、61.860s本人肖像加载完成；未出现旧不透明白矩形，顶部无遮挡。UI04-03真实到期代表修复通过。不从抽样声明门动画精确时序或零帧闪烁，不把封片／解码耗时算作业务deadline。|
|E01 resume13=3.255s scan16；part1=27.465s scan24+inspect25.8–27.46共16格|从原13胜检查点继续真实Home→地图、队员移动与狩猎状态可见。本轮新增源`cb4eb45a1c8f4a04aa7a236ca8f56bc9:2`，原怪40001，nativeFrame488／ticks639327419567680015，对齐part1 PTS约26.455s，amount=credited60、level1→2、health480。旧13来源／780复用，本轮仅1胜，累计840，不声称重跑14胜或从图中看到未发生的升级弹窗。|
|E09详情部署10.472s scan23；新战斗46.584s scan48|自己的129详情、属性／解释弹窗、实际部署可见；为解决atlas#08小字不清，仅提3.778s完整帧1张，明确影刃凯／1星／等级2、攻击82／生命490／护甲41、经验40/900，与累计840跨800阈值相符，新增经验区未遮升星。随后真实地图→集结→传送→三路原生战斗，44.300s结算、46.000s回Home。0257冻结成员为ownedHeroId129/modelId129/level2。本片未操作自身href词段；原href沿旧125／139有效代表单列复用。|
|B02列表部署7.385s scan21；战斗49.169s scan47+inspect10.7–15.6共16格|明确隔离合法145拥有前置，实际列表→部署换位→地图名册→集结→战斗HUD→本人20045战斗→结算→Home。13.291s起本人技能护盾、15.234s绿色反馈可见；0280为ownedHeroId145/modelId145、3星、skills1450101/2/3。47.100s结算页、48.700sHome。原MapRoster越界阻断未复现。第一片虽名detail，实际未打开145详情，不据片名补签。|
|B03医院入院后重启2.717s scan13／恢复2.175s scan14|Home实际角色行走、医院区域与返程可见。0293为本人145/Actor13/原20045、HP712/1425、个人币950、医院收入50、实际paid visit；0297同visit `ce5daa38eed54263873e018078634fcc` phase5、恢复713至1425、paidGold50保持。但4秒deadline在正常重启准备中跨过，恢复原片开始时已行走，最小0.950s完整帧仍不能确指本人+713反馈字形；该反馈可见范围 **incomplete**，不从账本或无异常代签。|
|B03探索50.181s scan38+inspect45–50.18共16格|实际列表／部署→Home、派遣离场与在外隐藏、48.426s起本人从右门返村，50.138s仍在返程可见。与0300真实原20045/Actor13及dispatch阶段旁证限定身份；明确隔离拥有、半血、药物和个人钱包前置，不声称自然取得145。|
|B08 speed1=54.335s scan37／speed2=29.008s scan23|两份原片全程只有Login／Loading原插画及末端“进入游戏”，没有本人132/155、战斗HUD、多动画或粒子。**视觉incomplete／blocked**；实际visible标量／rooms／finished不能替代原片。已通知独立运行者共同可见前置失效，不修改候选或工具、不重录，不以数值通过签UI。|
|B03旅店161.052s scan75+inspect7.5–11.2共16格|真实Home行走到旅店，8.232–8.476s金币流、10.427s旅店页及关闭可见；后续长期停在NoFood反馈。运行者实际145个人币扣17，但wait Dining放在开／关页后，错过短窗口并超时。只签所见入店／付款代表，未签同visit重启／服务恢复；铁匠串行部分未到，明确unrun。该超时不能直接判为产品服务失败。|

本节只签实际所见，不据文件名或功能passed签原生可见过程。B03金币流不代表完整恢复通过；B08没有战斗的两片不代表动画／粒子机制本身已证实有产品错误。

R11的实际handler为五种detached拒绝边界，**不存在R11原MP4**。原计划将R11影响理由描述为Calling取消／释放，是计划说明错误，不改写原计划hash。R11功能通过不能代签UI；实际skip依据R06，Calling时正常Stop/Play与恢复依据R12，未发生的其他关闭路径不虚构。

E10无单独原MP4。完整正常Stop/Play与精确自然链持久化按0270／0271／0272原生状态／来源记录登记，由功能审查主签；不虚构重启后的新画面验收，也不要求额外采集。

## 集中缺口与最终范围

|类别／范围|最终结论|
|---|---|
|已复验产品UI04-01／02／03|主模型正常比例／顶部不再遮挡、单行“换一批”、实际到期无旧白矩形，按R03／R05／T07精确代表通过；不声明全帧或全部候选ID穷举。|
|145战斗资源装配|实际地图名册／部署／集结／HUD／本人技能／结算回城通过，旧UI04-04未复现；未以换模型、删HUD或数值夹具代签。|
|医院反馈证据缺口|同paid visit正常重启与HP712→1425有原生证据；现有片不能确指本人+713反馈字形PTS，视觉incomplete。旧UI04-05不能由无异常单项直接签彻底通过。|
|旅店工具窗口／铁匠未到|入店／金币流可见；短Dining窗口错过与NoFood等待超时，完整恢复未验，铁匠未执行。保留原失败，未按一个超时制造多个产品缺陷。|
|B08共同可见前置|已审两档原片仅Login／Loading。多动画、多cast／hit、原生声音旁证均不签可见通过；工具标量检查未能验证实际整条展示链，根因未明。B08 MP4 hashes：speed1 `68a0b4365d2ac660d95b288ec3fdffa2f732218274f36cda3070eab03fd69962`、speed2 `ab8c1e290044dcbed24a2c95ca1c7440905bc15c8562e97fa6150f3d6bba3b4a`，与closed/window-video manifests一致、exit／decodeExit均0。|
|B09／B10|共同可见前置已失败后，原内存runner仍自动排队推进B09和B10 speed1，root要求正常停止。已产生原片只登记身份，不重复大范围扫描或由内部状态签Hide／Lightning／中断清理。相关可见消费者blocked／incomplete，停止中的B10不签完整。|
|B11／B12与音频|未到执行，旧投射物／157子技能与Play／精灵／重放不重抽／AudioSource samples与停止清理均未闭合；不复用旧Login片冒称已验，不签听感。|
|工具编排／证据分类|R02旧对账expected断言、R11计划影响理由错配、B03 Dining窗口、隔离可见标量与实际原片不符、共同阻断后的自动排队分别保留。它们不自动变成产品缺陷。原产品失败、未验、原MP4及raw case-results均不覆盖。|

本次没有新增已确证的产品视觉缺陷；**必验未完成足以使整批无法通过**。旧href／滚动／遮挡／尺寸等未变有效代表按前述精确差异复用；B05数值及Q静态检查由各自独立报告签，不作原生播放通过证明。

原片审查先scan聚合图和时间索引，再对关键／缺陷区间inspect。全轮仅为解决明确小字／反馈未决问题提取2张完整帧：E09 3.778s、B03医院恢复0.950s；均为既有原MP4分析，不是新采集。业务时点使用原PTS及clock.inputStartUnix；封片／解码／哈希／审片耗时不计业务deadline。

## 停止与安全收尾

唯一第5轮在B10 speed1按root指令中止。原exec收到Ctrl+C后直接退出，未进入finally；原Python／FFmpeg均已消失。B10末片的capture.json仍为recording、原退出码未知、没有正式closed manifest，因此不纳入有效closed审片，不将可解码性代替正常封片。原片及失败原文保留。

独立运行者随后只在同一144432输出挂接已有restore_latest进行清理，未构造新Session、未Play、未追加业务。本人只读核`Q07-actual-post-restore.json`／`final-editor.json`／`interruption-control.json`：2026-12-13T07:14:46.3488537Z已Stopped、unpaused，无活动backup；fresh `20261213-063614Z-current-user-protected/protection.json`的typed及完整原生namespace双镜像exact；冻结9429项changed=[]且仍68751ecf。final-console entries为空，此单项不覆盖前面的工具失败／证据缺口。

B11／B12及停止后未到的Q业务未执行，不用计划状态冒称通过。本次总第5轮已结束，原069三轮、04失败、05原始case-results／MP4／工具失败均保留；只如实交回未通过范围，等待用户决定，不自行追加轮次。
