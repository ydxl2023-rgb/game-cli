# 补齐第1轮／英雄总第4轮：原过程与 UI 动态独立审查

审查者 `completion_media`；**第4轮原过程／UI动态整批结论：failed，依赖路径 blocked／incomplete，不签整体通过。** 最终状态见文末“第4轮整批收尾”，前文保留各时点原始结论与失败，不以续证覆盖。本人未参与实现、不操作Unity、不补录、不修改产品或用户档。原方法／原表／原UI包判据见 [准备记录](UI-DYNAMIC-PREPARATION.md)。

候选：`client/Library/GameCLI/HeroSystem/completion/candidate-total-04.json`，SHA256 `6eac1af6125321e38e0e6e937bc2dc498b9d49bcf5b01eb9451775cf3ec3dab6`，9339项。唯一批次根为 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-122958-party-hero-completion-batch/`，下列路径均相对此根。补齐第1轮／总第4轮已开始；旧069三轮不改，下轮最多总第5轮。

## 已接收媒体与审查范围

已实际重算下列MP4与manifest哈希，MP4均等于manifest，`captureKind=window-video`、status=closed、exit=0、decodeExit=0；438×780，逻辑1080×1920、实采438×779后补偶数高度，失焦未最小化。scan与inspect缓存均在本批忽略目录 `media-analysis/<ID>/quick`，不是JPG逐帧录制。按analyze-video先scan+读索引与聚合图，再选相关区间inspect。R05聚合图#16无法明确按钮断行文字时，按最小证据原则提取24.608秒完整帧1张，其余为0张。

|ID／原片目录|MP4 SHA256／manifest SHA256|实际审片与边界|
|---|---|---|
|`R03-legal-sixth-then-dynamic-pool-window-video`|`e2b365520fa1ac4c89bcd7d98dc19376bda9ec409c2bfb267235c4b8a970a2cd`／`9d9b71b29b3338e82d91e5b4d9b1823f40b1f8aedebf45ec335a4ea19b9198f3`|25.960秒；timeline22格，inspect11.8–24.9与24.9–25.95。真实走到招募入口、127旧招募演出及结果、确认后动态三候选可见；不是动态抽取证据。|
|`R04-probability-level-info-and-reopen-window-video`|`d06ce98e3b735d1b76670564f634c17c2e7ba59161f6dec7337fbfe4e9f60eef`／`b5021bbcca7c27ce96f467e4450fe7d18229173d0e488da82a286e4f161f34f9`|27.551秒；timeline24格。只看到主页面→招募说明，后续停在说明模态；独立运行者已报工具寻址问题。不能按文件名签概率／等级／重开，作为partial保留。|
|`R05-natural-first-dynamic-paid-reveal-window-video`|`ffbcbdab3c25200b962346e394d8b4bded383c70420147c1b3c4af2144dfa051`／`b0a8dfee2b62dc13e5eda767b57fc99acfd6209c2598435dc746afea3a4b483d`|25.431秒；timeline23格，inspect10.5–23.5与23.05–24.65。三候选轮转／灰态、结果卡爆开及品质光、首次获得页、回到待确认结果、再回主招募和Home可见。|
|`R07-three-unit-fixed-two-continuations-window-video`|`394d7af3dfe4d646ece224e2b2077e25f5b794fa6fdce0f0ca19e366e4c4f5c9`／`044f46415c0cc1e0005cd6120d874bfd9c7c664e5f10e33d2bc92cc127326060`|17.670秒；timeline24格，inspect12.7–16.75。隔离3倍首招及两次续招，结果碎片+30、续招300→240显示、二人／一人Calling和抽完新池可见；均迅速跳过，不能证明二／一人完整自然演出时序。|
|`R09-actual-abandon-cancel-and-confirm-window-video`|`de1fb57952e239ff612aa7be517b1c50c91818e5ce4cd381551ec7ee9d97900d`／`bc4be00356365a3acb7af105e931caf3525e9acdcf5797cf3e123ea3c93fa98c`|38.925秒；timeline两图共47格。只见首招skip／结果→约13.6秒直接换池，后半维持新池。没有看到警告确认／取消，不能按片名签取消分支。|

以上有效可见过程不等于相应用例的全部功能通过。精确扣费／发放／事务／持久化由独立功能验收签。R05中23.258秒仍为Calling结果光，23.362–23.777为获得页，23.881–24.401回到待确认结果，24.504后主招募；这支持两阶段展示层级，不能仅凭画面证明收据防重。

R01原capture在Domain Reload窗口时guard拒绝，R02被旧paid模态按设计input=false阻挡，R06跨域录制／工具失败：原失败材料保留，不签整段通过。若有同候选工具续证，按新唯一索引单列，不能覆盖失败或宣称已执行未走到的业务。

## 当前集中缺陷（整批继续）

|编号|预期／实际／影响|精确媒体证据|
|---|---|---|
|UI04-01|原CallHeroSpine为三个223×360槽，模型应在各自展示区域保持本人身份／比例，不遮主页面等级经验／说明。实际主招募三模型被放大到覆盖上半页，左右互相重叠，人物大面积越出各槽且遮顶部内容；Calling小卡尺寸正常。影响新动态主页面及旧三人主页面，属于产品UI缺陷。|R03 `media-analysis/R03/quick/event-atlas-0024900-0025950ms.jpg` #02–16（24.967–25.908秒）；同片11.8秒旧三人；R05、R07全片主页面亦持续复现。|
|UI04-02|原CallChangeBtn文字区124×54、font40、单行三字“换一批”。产品绿按钮显示“更换英”／“雄”两行，第一行紧贴上边，明确破坏原按钮单行关系；续招橙按钮保持单行。应沿原布局与明确文案处理，不能只以真实点击成功签UI通过。|R05 `media-analysis/R05/quick/full-frame-000024608ms.png`；相同片段区间图#15/16、R07二次／三次招募前主页面亦可见。|
|UI04-03|从Home打开主招募时出现不透明大白矩形，覆盖上半页面，只有已抽勾选仍在其上；随后恢复人物。原页面切换／门动画没有这种白占位依据。只判已观察的瞬时白闪，不从抽样伪造持续时长或归因。|续证R12 `media-analysis/R12/quick/event-atlas-0009100-0011500ms.jpg` #03（9.414秒）有白块，#04（9.572秒）已消失；timeline-01 #17（9.4秒）亦见。附近日志9.218秒ClickButton、9.35秒IsButtonReady、9.493秒Observe，无screenshot调用。|
|UI04-04|145配置接入后，副本入口地图名册抛IndexOutOfRange，页面部分打开并挡住StageClick，无法完成真实集结／技能／结算链。此项是产品阻断，不能只归为驱动等待StageClick超时。只读核 `BattleMapRosterView.Show`：Array.IndexOf(modelIds,id)后直接取portraits[modelIndex]，未覆盖新145的实际资源映射。|续证B02第二片2.6–17.593秒副本选择页持续；`B02-original-live-error-console.json`首条原错误定位BattleMapRosterView.cs:142，调用链UIBattleEntry.InvalidateRoster→BattleSystem.RefreshExplorers／RefreshEntry。独立功能运行者已确认实际145 modelIndex=-1。|
|UI04-05|145实际医院服务可以到账并在重启后完成，但完成时原恢复反馈 `HomeHospitalWorldView.BeginRecovery` 按旧heroIds索引heroPoints，145缺索引而抛异常。HP账本成功不能代替原恢复表现完整。|132040 `B03-original-live-error-console.json` SHA256 `928f131b557d2feffee9851323e8710da166174dea90da6c165b31ecc3a99300`，实际堆栈HomeHospitalWorldView.cs:158→HomeHospitalRuntime.Tick:113。已只读核实际BeginRecovery；本轮不修改产品。|

当前没有要求实现者中途修改或为本缺陷重录，后续统一收齐。

当前媒体身份与已读聚合图／索引哈希保存在本批 `media-analysis/independent-media-index.json`；登记有效媒体身份不等于相应用例passed。后续新材料追加该索引。

## 同候选第4轮工具续证

续证根 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-123936-party-hero-completion-batch/`；`round-continuation.json` SHA256 `8a9a7ac80ae598d191bdc053bb76a5270b28c98acfe0be80ea1c7c1e53c76d7b` 声明round4／sameFrozenCandidate，保留与原输出的链接。运行者只修正独立工具寻址／跨Stop分段，未更换产品候选或后端。原失败仍保留；旧有效R03/R05/R07/R08不重跑。

R01重启前原片 `R01-latest-and-old-migration-window-video/capture.mp4` SHA256 `be9d1f1b67a98082a26bdc3e37940a6aa2ca06d59a0ec456a086c83327743cc2`，manifest `9e40c6ee0898d1d020145f4e28de399b096715a769e53baf88576dd8b9f9fb33`；重启后片SHA256 `a4277f3fa52c07de6f43e4e3a6ee2dd7dd175bc4a74c92c34b8e1dcd5a35e5ae`，manifest `fb5f3c57068b0adb260d6ad5ed0d824f34f331d7bbfb67b6e03a47f6d4fbc37c`。两段2.875／2.717秒均scan后读各13格及索引，前片Home→Login，后片Home可见且走帧，没有Domain Reload窗口录入；存档迁移／重启精确性仍依功能旁证。

R02重启前片SHA256 `81512be515e1d86e10a5aac7651661ea75868961a6faf511f5f57ac82dba98b2`，manifest `b782a66a8e3107e1c6addd4e83363726f1ec122802b75e4c57f11caa36be03cf`；scan读12格，2.209秒是旧127冻结结果。重启后3.759秒片scan读16格及索引，0–3.007秒仍同一127结果，3.1秒起结果确认后回主招募。没有重新完整Calling演出，可见恢复顺序成立，业务不重扣／不重发不能只凭图签。

R04续证5.296秒scan22格，另inspect2.65–3.2读14格及索引：2.1–2.369秒说明模态，2.5秒关闭；2.728–3.158秒等级概率模态四行78/66、14/20、8/11、0/3%，符合原1→2级Drop表；3.2秒关闭，3.6秒回Home、4.8秒重新打开招募。popup在屏内、close可见，未见遮挡；原作者curTxt／nextTxt确为黄色255/217/0，不把其原配色误判新缺陷。该片补上旧R04工具未走到的路径，旧失败不删除。

R06续证采用明确隔离重复／首次拥有及1／3份价值输入，重启前与后分段。当前已读true1前2.712秒／后13.009秒，后片约9.8秒进入主招募、11.4秒Calling skip、11.9秒石盾帕克重复+10结果、12.8秒回招募；true3前2.716秒已为招募续招页面。不把前片本身只有停用画面当结果证据。后续R06各段按索引继续追加，原122958失败不覆盖。

续证媒体身份与聚合图／索引哈希统一保存在续证根 `media-analysis/independent-media-index.json`；录制时已closed／exit0／decode0／文件哈希一致后才登记。该索引只说明已接收身份，实际已读范围以本文为准。

R06 true3after13.546秒scan22格：11.7秒Calling skip，12.1／12.239秒结果+30，12.8秒回主页面；false3after13.550秒scan24格：11.3秒Calling、11.7秒结果+20、11.8–12.3秒新20037获得页、12.9秒回主招募。分别支持重复三份与首次三份的可见反馈，非自然获得声明。false1前片仅重启准备，已scan；false1后和false3前等同类短段没有重复细查，不将媒体登记当全部字形或时序审查。

续证R09 Star警告分支27.471秒scan13格，实际全片仅Home，未走到招募入口。独立运行者确认install后漏 `open_call`，ChangeClick不可见，属于工具遗漏；该片 **incomplete**，不是产品取消失败。普通无Star直接换池复用原有效可见过程，警告取消／勾选确认仍待同候选整批末工具补缺；不消除原失败或新增轮次。

R10满级显示片4.801秒scan22格：冻结结果确认后回招募、约3.7秒打开满级等级概率页、4秒关闭、4.5秒回Home。R12片39.840秒scan两图48格并inspect入口9.1–11.5：只进入已有已抽候选的续招状态，功能记录为 `Real recruitment entrance did not expose DrawClick`，没有真正执行新付费pending／完整重启，故该路径incomplete。片名不作为覆盖证据。

T02片13.545秒scan24格并inspect10.1–11.9读16格：10.334–10.569秒刷新popup显示免费按钮与50钻，10.686秒取消回原池，11.155–11.507秒再开，11.624秒后付费刷新为新候选，随后回Home。原Common包 `common_bg_15` 实图为灰黑边框，实际使用该风格，不将它误判为自创替代。免费次数与货币精确变化依功能旁证。

T06重启后4.795秒scan24格：0–2.998秒保留付费冻结结果，3.1秒ACK回招募，4.4秒回Home；支持pending优先的可见恢复。T07重启后25.973秒scan13格全为Home，没有打开招募页；功能可按其时钟／实体证据判定，但媒体侧 **未验证** 倒计时／到期门动画／候选自动更新可见过程。该缺口已交独立运行者在整批矩阵区分。

L02／L03／L05及B02初始片均已先scan、读timeline及索引。L02（2.259秒）仅英雄详情→125第一技能气泡，末两格1.978／2.175秒；L03（2.223秒）仅详情→125第二技能气泡；L05（3.765秒）仅Home→英雄列表→详情→第一技能气泡，未执行2400／安全区。L02–L06功能记录都在独立观察器序列化Unity Vector2.normalized时失败，没有实际href词段pointer结果，不能签内层语言气泡／滚动遮挡／确认结果／尺寸返回。原片的父技能气泡可见不等于href已验。L04/L06同一工具阻断的同类短片不重复细查，保留原始文件。

B02初始片6.847秒scan20格：约2.3秒打开英雄列表、3.6秒部署页、5.9秒配置切换、6.6秒回Home；只对该可见阶段负责，不能由片名认定已看145详情／真实战斗。后续战斗原片与原生对象身份尚待运行者交付。

B02后续 `B02-145-real-gather-skill-settle-return` 原片17.677秒scan20格及索引：Home→约2.5秒副本入口→2.6秒副本选择页，其后一直停在该页；功能记录 `Timed out: actual raycast available StageClick`。没有实际145集结战斗／技能／结算回城。当前B08/B09/B10/B12记录invoke异常，尚无新闭合播放原片，均维持媒体incomplete；不由表行、私有规则或片名签原生播放。

整批末分类更正：独立运行者对B02/Q02展开实际错误，确认为产品 `BattleMapRosterView:142` 越界（145 modelIndex=-1），因此B02真实业务链是failed，其依赖播放未发生才是incomplete。本人已只读核实际方法及原Console调用链；不修改候选。B08等外层反射异常仍须展开inner后分类，不能预先一概称工具错误。

## 第4轮第2次工具续证（132040）

根目录为 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-132040-party-hero-completion-batch/`，round-continuation SHA256 `c1dfccce82c916220f0b8d791d04c1df20d3f51c0158ec4343f5668238f9fd61`，round4／sameFrozenCandidate=true；候选manifest实重算仍为 `6eac1af6125321e38e0e6e937bc2dc498b9d49bcf5b01eb9451775cf3ec3dab6`。本次18个closed/window-video MP4与manifest已全部重算哈希，exit/decodeExit均0且等于manifest，登记在该根 `media-analysis/independent-media-index.json`。其中只有下列已读范围签可见过程，不以登记身份代表逐片通过。

|已读原片|可见过程、时间与判定边界|
|---|---|
|L02，7.378秒|scan21格并inspect5.8–7.15。125三个技能入口可开关；2.545／3.689秒原glyph指针命中BubbleDescription上的Buff9；139的6.034秒Buff12和6.624秒Buff4分别打开不同说明，6.325／6.89秒LinkDismissClick只关内层，7.11秒BubbleDismissClick关父层。实际内层文本分别匹配原Language：Buff12“特定技能根据自身充能层数，附带额外效果，最多叠加5层”；Buff4“持有者不可行动，回合结束后移除，无法叠加”。两者是语言说明，不是Buff实例面板。该代表可见与pointer旁证通过。|
|L03，6.300秒|scan22格。详情预告技能→内层；升星确认页→技能气泡；确认结果→技能气泡→内层；关闭后详情／列表／Home恢复。普通未命中／返回先后由同次pointer旁证核，不能以父气泡出现替代词段命中。|
|L03 obtained145／146，5.834／6.348秒|分别scan24／21格。自己的获得原模型／品质／星级／三技能入口、内层说明、外点逐层关闭和最终回Home可见。原145 Limit=false；原146 Limit=true（冰霜女巫），原128 Limit=false，不能把该限定代表误写128。这是明确展示夹具，不声称自然抽得。|
|L04，4.250秒|scan20格并inspect1.85–4.22。技能后续说明可滚动，2.6秒后内容位置改变；drag期间没有误开内层，随后可见词段开内层，外点收内层／父层；遮挡／裁切拒绝由真实最上层pointer与mask旁证核。未见穿透造成额外页面或残留。|
|L05，7.386秒|scan21格并inspect4.4–7.35；日志1.837秒1080×1920、4.526秒1080×2400。两端均实际打开技能及词段说明、关闭并返回，长屏关键内容仍完整，未见按钮越界或说明被裁掉。采集声明resolutionChanges=true，切换后保留周围灰边用于完整画面，不当作固定尺寸裁剪缺陷。|
|L06，9.431秒|scan24格；日志1.874秒2160、4.444秒2340、6.691秒回1920。各尺寸打开／关闭并重开技能气泡，返回列表／Home，无上一几何残留；回1920末段再次可用。原片只作代表几何／交互，不声称各高度重跑全业务。|
|E07，6.345秒|scan23格。满级英雄详情及属性弹窗、属性说明与滚动可见，回详情／列表／Home无遮挡残留。新增经验显示沿本地布局差异记录，不称原HeroDetail经验条；自然经验到账／升级来源仍未验。|
|B03 intake-after-restart／recovery，3.217／2.212秒|两片scan各15／13格；真实Home走帧，英雄移动／到院等可见但画面小，身份和业务以同次World旁证限定。Actor13、hero145、原20045骨骼；入院2.453秒还在移动且HP712/1425，2.857秒到院phase3、钱包1000→950、医院收入0→50。重启后同visitId/start/end/paidGold，recovery片1.881秒HP1425/1425、recoveredHealth713、phase5并离院。恢复反馈有UI04-05真实异常，整项不签通过。|
|B03 departure-return，63.554秒|scan三图54格、inspect7.5–17.8及55–63.55。2.6秒列表／3.7秒部署、7.6秒回Home；原英雄出发、在外隐藏、约58秒后由右侧返村的移动可见。World旁证显示Actor13实际原20045，7.728秒dispatch2且shape inactive，在外期间保持；62.366秒run且shape active，63.368秒dispatch0、Actor Waiting位于[-32.28,35.1613922,8.93]。明确隔离145所有权／半血／药物／个人钱包前置，不声称自然获得。原片MP4 SHA256 `3d3012df2cd500c972ad90a2280594bc37b13e1632ee6a11f2ccb808092cf66d`，manifest `fd12cda2c2145f70869ae3860a16c2ad8b47880fc949868ced257024e180084f`。|

L02原片SHA256 `feefa4993d6d7954aa726951944ea865eefd4b83d70367fe519bc7612c216eba`，manifest `b9b8190abcce585ce1bad34dafb3f856893328a19a82726d046b8d29bb6401d4`；L05原片 `7bf0fe5d77bf967125eb658596d269537127aa53a254f2e83c61493aa157a71a`；L06原片 `2be9630f5bfd8b6a13872f4a066ff44d3024957fba7af2aae122de249e52186c`。其余媒体及全部已读聚合图／时间索引哈希在本次media index，缓存共47个图／索引文件，本次未提完整帧。上述审查补上旧工具失败，不删除旧失败材料。

B07的四旧报兼容与v5狩猎属于独立功能／冻结数据证据，本次没有对应新播放原片，不据功能passed签视觉。B05纯数值144/144也不签native。B08已展开为生产FreezeLearnedSkills缺132正式ModelSkill；B09/B10代表受数据／UI图目录阻断，维持failed／incomplete的实际分类，不能删除HUD／换图绕过。B12此次仍被声明驱动cold-Login guard挡住native前，2.215秒片不能签157播放。R09／R12／T07此次工具Horn owner错误均只Home，仍未补上相应招募原过程。自然经验供给有47.050秒片，但E01医院60018导航工具遗漏后未得到自然XP，不签自然链。

## 157新增代表来源核对（续）

冻结前已集成的157仍属于本轮，不新增轮次。实际读取 `tbhero[157]`、`tbheroskill[1570101/04/05/06]`、`tbskillplay[2005702/3/4/5]`、`tbbuffplay[157010401/501/601]`、原 `BattleCharacterEntity.GetSkillPlayCfg` 与 `BattleBuff.Init/LoadParticle/OnDestroy`，并读 `DELEGATE.md` 的原资源链。父1570101为TargetOtherSkill20、Play0；三个子技能分别为1570104→2005705（土／buff_3）、1570105→2005703（风／buff_1）、1570106→2005704（火／buff_2）。三Play均skill1秒、cast0秒X=.24、hit.7秒、tail.3秒；普攻2005702为attack.4、castX=.443、hit.15、tail.3。原BuffPlay按父角色Down点和方向挂接，Loop粒子随Buff销毁。

后续须从新原片、冻结action和trace共同核157自己的20057模型、实际所选子技能／Play／selector、对应cast／hit及精灵替换，返回后同报1x/2x/重放不重抽。该输入为明确隔离原房间，不声称157自然拥有／实际部署，不以B05数值夹具或配置存在代签原生播放。

## 尚未满足的签字条件

|完整组|当前原过程／UI动态结论|
|---|---|
|招募完整事务与页面|failed／partial：可见三候选完整首招、获得层级、1/3份结果、2/1候选skip、等级概率开关；UI04-01/02/03未修，稀有警告／取消与完整新pending重启仍缺证。|
|刷新与时间|partial／incomplete：主动付费刷新／取消可见、pending恢复可见；真实到期时录Home，自动换池可见过程未验。|
|经验来源与消费者|incomplete：观察器序列化阻断自然链，未把detached经验结果当自然狩猎／升级UI通过。|
|原href与尺寸／遮挡交互|passed（已验代表）：132040补上125／139多href、升星确认／结果／获得、滚动／遮挡／长短屏／几何往返；原工具失败保留，不能扩大为全英雄全说明逐ID验收。|
|代表英雄与新增播放|failed／incomplete：145入口实际名册越界为UI04-04产品阻断；多动画／Hide／Lightning／157尚无有效原生原片，异常须展开。|
|完整链与收尾|incomplete：本人的整批UI动态签字未通过；功能／规范及用户档恢复由对应独立证据负责，不从最终Console单项覆盖中途错误。|

以上只汇总当前已收到证据，后续同候选工具末补继续追加；不能据未验项自行缩减070范围。

招募升级提示／稀有弃池取消／到期可见换池、真实经验升级消费者、145实际战斗回城、原多动画／Hide／Lightning／157委托及精灵、倍速／退出／旧受影响回归仍待对应新媒体和运行旁证。新字段或开发自测存在不能代签。音频只按原生AudioSource／资源旁证报告调度，不从静音窗口原片推导听感。

业务时间采用原录制PTS及 `clock.inputStartUnix` 对齐 `unity.jsonl`；哈希、封片、解码、scan／inspect耗时不计入业务deadline。R03已核UTC操作：入口点击约9.743秒，招募Click约11.476秒，结果确认Click约24.959秒；为工具返回UTC近似偏移，不伪称精确输入落帧。

## 第4轮整批收尾（134930当前批尾一次归档）

本节为最终UI动态状态，替代前文“待补”状态；不追加业务取证、不申请补录、不新增续证目录。补齐第1轮／英雄总第4轮已使用，原069三轮永久保留；集中修复后最多总第5轮，仅复验失败、未完成与修改影响项。UI审查与独立功能／规范签字分开，不将55个handler或144个数值预期当作全部动态用例。

本次根 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-134930-party-hero-completion-batch/`；round-continuation SHA256 `87020445f0c046dc06113d233f177fee16a09e20ab7c9412a373f2b5697f332c`。同一6eac候选未变。全部15个closed/window-video MP4与manifest均实算哈希匹配，exit／decodeExit均0；完整媒体身份与44个聚合图／时间索引哈希见本根 `media-analysis/independent-media-index.json`，SHA256 `0e28ac978bb846bb31ccfc42e600999953ef1e98644ffad02364c8eb90a693e8`。身份登记不等于逐片或整项通过；本节列出实际阅读范围。分析继续用原MP4 scan→聚合图与索引→相关区间inspect，本次没有提取完整帧。

|原片／已读范围|实际可见及判定|
|---|---|
|R07，45.511秒；scan两图48格，inspect23.4–34.5、35.5–44.9各16格|真实三倍首招及两次续招，三人→二人→一人均等待完整Calling，轮转／灰态、爆开、品质光柱／光环、自动转结果可见。二人片30.772秒爆开、31.509秒起绿光；一人片41.115秒爆开、41.739秒起绿光，44.234秒结果。+30结果、续招300→240可见。补上旧R07迅速skip不能签完整演出的缺口；不以抽样签精确源码帧参数。主页面UI04-01／02仍失败。|
|R09稀有确认，4.796秒；scan22格、inspect2.2–4.75|原页剩余稀有者→提示→取消回同池→再次提示→勾选→确认换池。2.367秒提示，3.036秒回原池，3.538秒再开，4.039秒勾选可见，4.541秒新池。明确145／146／147拥有权及池输入隔离，先经实际招募ACK后进入剩余候选；不宣称自然抽得。|
|R09当日抑制，2.710秒；scan18格|同实际day声明输入，2.387秒由原池直接到新池，未出现警告模态；配合真实ChangeClick与前次已提交day旁证，签代表可见分支。普通无Star直接换池复用前面已审有效原过程，本次12.507秒片只登记身份，不重复精查。|
|R12重启前11.466秒scan23格／后4.805秒scan24格|前片真实Home行走到招募，10.348秒主池、11.3秒Calling；正常封片后完整Stop／Play，后片0–3.005秒恢复冻结既有英雄结果，3.2秒ACK回主招募，4.4秒Home。该次是既有英雄结果，不误称新获得页；新获得页层级复用R05。精确付款／收据不重发依独立功能原记录，不从画面代签。|
|T07重启后66.678秒；scan三图67格、inspect65.3–66.67|真实招募页面等待到期，66.274秒旧池切换时出现白矩形，66.363秒新池可见；补上之前全Home片的自动换池可见缺口。主模型持续挡住顶部等级／倒计时区，倒计时文本可读性仍受UI04-01阻断；不把后台时钟pass当文本UI通过。只确认换池与白闪，不从稀疏图推断门动画完整时序或把封片／解码耗时算入期限。|
|自然经验part2，122.220秒；scan四图92格|地图狩猎队移动／出入、剩余队员状态变化、Home→旅店制作→回地图的真实往返可见。约20.6秒离地图、21.5秒旅店，37.1秒离旅店、38.2秒地图，69.1秒再次回Home／旅店、86秒地图。不是英雄详情升级消费者展示。|
|自然经验part4，36.763秒；scan两图48格|继续地图狩猎，31.4秒回Home、32.3秒旅店，末段停在旅店。当前目录12份独立来源收据分别129／amount60／credited60／level1，未到14胜。原E01在再次craft时pointer.accepted断言失败；不能据此认定经验账本产品错误，也不签升级。E04／Q05的14胜前置未满足，E09无natural-grown、E10无natural-battled，均为依赖blocked／incomplete，不把后续KeyError计成多个新产品缺陷。part1／part3／supply只登记身份，不重复同类行程精查。|
|B11，47.181秒；scan两图34格|全片Login背景，无原生战斗或弹道。实际内部异常仍为生产FreezeLearnedSkills缺132 ModelSkill；录制closed不代表播放发生，旧投射物回归视觉incomplete／blocked。|
|B12，2.718秒；scan12格|全片Login背景。该次已越过旧cold-Login工具guard，正式BattleFightHud.Initialize→BindParty:181越界，ready=false／rooms=0，新增产品阻断UI04-06。不能签157本尊、实际child／play对应特效／精灵、1x／2x／重放。|

关键媒体哈希如下，其余全部见机器索引：R07 MP4 `9a7161b4c3427410a776fe5589f11a21a111584712ccb5262452b1793ce3fc41`、manifest `de004f95c1ba9e7634164c8c13ce72567db5430ece7360fcfdb06ee92eb40827`；R09稀有MP4 `a6f0b6405385a4390d523fd44253e34849ed95801ba1a4ac54a6cd67c2c1ec29`；R12后MP4 `f29b5219e2d9d5147c19ab40c3d3c744e1df49fb7d42b42f27cd898d1d1b505e`；T07后MP4 `cd9dcd7af85206ef80c7db4525860e9a4ae45a5765dbb3f2079e35192f257dbb`；B12 MP4 `2488357f51e4545f85ab12a247b2191693e0f83fc08b438deb1ad70f2f2ca19b`、manifest `f73d334f1fe3b6b149b9ceaabcbd766a7e8c29d746b5944c8f366170da1f1b1d`。

### 集中交付缺陷与阻断

|类别／编号|最终结论与集中修复范围|
|---|---|
|产品UI04-01|主招募模型过大、互相重叠并挡住等级／经验／倒计时；新旧主招募皆受影响。原三个223×360槽及本尊身份应保持；完整Calling小卡不能替代主页面验收。|
|产品UI04-02|绿色弃池按钮错误两行“更换英／雄”，与原“换一批”单行关系不同；实际可点击不消除显示缺陷。|
|产品UI04-03|入口／到期换池不透明白矩形瞬闪，旧R12与本次T07均有原片。精确本次证据T07 inspect #12，66.274秒；#13，66.363秒已恢复。|
|产品UI04-04|145真实副本地图名册BattleMapRosterView:142越界。已见列表／部署／地图部分打开保留，真实集结／战斗／结算／返回依赖blocked。|
|产品UI04-05|145真实医院到账与重启继续、HP恢复已发生，但HomeHospitalWorldView.BeginRecovery:158旧heroPoints映射越界；服务原恢复反馈failed。实际145派遣出村／在外隐藏／返村可见代表仍保留。|
|产品UI04-06（本批尾）|157正式BattleFightHud.BindParty:181中Array.IndexOf(portraitKeys,modelId)后直接索引bodyPortraits／bodySizes越界，阻断正式HUD初始化。已只读核当前方法，不修改产品；`B12-original-live-error-console.json` SHA256 `c1c4c456f0d0c74ab508d3a7726999b6c2f2d662d1b89bddae3d5462801e5a68`与实际prepared driver一致。冻结157身份／子技能已生成不等于原生播放通过。|
|产品配置阻断（由功能审查主签）|B08–B11中缺正式132 ModelSkill／旧肖像目录，原异常展开后保留failed。多动画、Hide、Lightning、新弹道、原声音调度及受影响旧反馈仍未得到可签native过程，不换图、不删HUD、不改后端绕过。|
|工具缺口／依赖未完成|最初Domain Reload guard拒绝、旧paid模态等待、作者后缀／Horn owner／Vector2序列化等原失败永久保留；后续真正有效分支按本报告补上。自然14胜前置仍不足，当前craft pointer断言不能直接判产品Bug，相关消费者blocked／incomplete。不得重置次数或再开碎片续证。|

### 最终独立签字

**整批原过程／UI动态：failed。** 已验代表通过：实际3／2／1候选完整Calling及结果层级、1／3份结果反馈、稀有警告取消／勾选确认／当日抑制、pending重启恢复结果、主动刷新与到期实际换池；上述局部通过均保留UI04-01／02／03对主招募的影响。132040原href多词段、滚动／遮挡、升星／获得入口、尺寸／安全区与返回清理代表通过结论继续有效，不重录。原HeroDetail无exp条，本地新增经验区是记录过的布局差异，未将其伪称原样；自然升级及消费完整链未通过。145战斗、原医院反馈及native新播放存在上述真实阻断，不签整体。

本次只签原过程／UI动态，不替代独立功能／规范报告。`Q07-actual-post-restore.json`记录2026-12-13T06:05:51.0796377Z编辑器isPlaying=false、isPaused=false，typedAndCompleteNamespaceMirrorsExact=true、activeBackup=false；candidate-after为9339项／changed=[]且仍6eac。该收尾状态按运行者原证据登记，本人没有操作Unity或用户档。旧069报告、全部原失败、原MP4均保留；后续只进入集中修复与总第5轮针对性复验。
