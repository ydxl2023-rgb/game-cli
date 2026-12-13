# MW-070 原过程与 UI 动态独立审查准备

2026-12-13；审查者 `completion_media` 未参与产品实现，只读参考资料和候选媒体。本文件是判据与来源记录，所有运行项均为 **not-run**。正式补齐第1轮／英雄总第4轮尚未开始；最多再补齐第2轮／总第5轮，069旧三轮及原报告永久保留。

当前没有正式候选清单、整批原 MP4 与操作时间映射，不能签通过。`PREFLIGHT-MEDIA.md` 只证明此前最短工具链，不证明070新增机制。本人不操作 Unity、不录制、不换采集后端、不修改产品代码／Assets／源表／用户档。

## 实际读取的来源

已读根及产品 AGENTS、产品 `skills/miniwow-project/SKILL.md`、共享 `development-rules`、`AUTHOR-STYLE.md`、开发流程第6节、070计划第4/7节、共享战斗开发／验收 Skill、产品 group-battle 约定与 `analyze-video`。开发者的 completion 契约和历史证据索引只用于定位；下列结论来自实际方法与原包读取。

下列源码相对 `research/code-study/managed/decompiled/HotUpdate/`，均为原客户端反编译 C#，不是服务端实现或原服运行观察。

|实际方法／原字段|读到的机制与判据|
|---|---|
|`Zombie/HeroProxy.UpdateCallPool/RequestCallHeroInitData/RequestCallHero/RequestHeroCallRefresh`|ACK更新池、等级、经验、期限、免费额度、倍率及钻石价；概率按当前正权重归一。Calling使用请求前仍可抽的候选列表，结果来自ACK；先禁用新英雄自动弹出，Calling关闭后启用。不能从此推导原服候选生成器。|
|`UIHeroCallMainView.Show/Refresh/RefreshFirstCallBtn/RefreshAgainCallBtn/OnSecond/OnClick*/FlyExp/OnHide`|三槽主页面、已抽状态、哨子首招／钻石续招、余额颜色、倒计时。刷新门动画开始后约0.5秒刷新内容；结束撤mask。5个经验图先散开0.3秒，再飞等级标0.5秒，等级标0.8秒后1.2倍脉冲。关闭恢复主UI／镜头，停止两个timer并销毁展示骨骼。|
|`UIHeroCallingView.OnShow/Play/DoLooping/OnHide`|3人和非3人两页；起灯2秒，6轮加速、1轮减速并停在冻结结果；1秒后爆开，再1秒后品质结果光／底环，3秒后关闭。轮转同时改变非当前卡灰态。点击背景跳过，Kill序列／清效果，显示结果后允许新英雄页。|
|`UICallHeroSpine.heroId/probability/multiply/Load/Destroy`|自己的原FightModel idle、品质背光、职业、姓名色、概率、已抽控制器和3倍标；异步结果须仍属于当前cfg。资源未装只能明确自己的原BodyIcon差异，不能借模型。|
|`UIHeroCallRefreshView`、`UIHeroCallLevelView`、`UIHeroCallLvUpView`、`UIHeroCallResultView`|免费次数及灰态／钻石不足、原四池概率行、当前和下一等级／满级、升级后概率变化、结果实际星级及碎片。结果关闭后才出现招募等级提升提示。|
|`UINewHeroView.Refresh/OnRenderSkillItem/CloseView/OnHide`|获得页使用当前星级、已学和后续推荐技能、实际品质与Limit；队列逐个展示，关页清骨骼。145原Limit=false，不能制造限定活动。|
|`UISkillDetailCom.Refresh/FormatLevelDesc`|当前与后续说明分别注册onClickLink，刷新时两块滚动回顶；等级／解锁星数和颜色读实际成长。|
|`UIUtils.OnClickTxtDescLink`、`UICommonDescBubble.Refresh`、`UIArrowsBubble.RefreshPosition`、`UIArrowsBubbleView`|href定位具体SelectionShape矩形，矩形中心／上沿作为锚点，打开向上CommonDescBubble并读取Language(href)。屏内限位、箭头随实际词段；嵌套时外点先关最上层，父层随后关闭；整层隐藏清子气泡。href不是Buff实例ID。|
|`HeroData.GetLevelExp/UpdateExp/UpdateLv`、`UIHeroArchiveDetailView.OnShow`、`UIHeroDetailView`|经验为累计区间，Update接服务端值。Archive源码有经验显示但末尾有覆盖赋值；不能照抄为负／0除0。原HeroDetail及StarCom无经验条，产品新增经验显示必须注明本地布局差异。|
|`Battle/BattleCharacterEntity.Attack/FireBullets`|Animations顺序串行，粒子／Hide／命中／声音并行；动画段结束回battle_idle。命中粒子在HitTimes，数值在HitTimes+DamageTimes；按实际effect数使用HitTimes末项fallback，最后加AdditionalTime。FireTime数受实际effects数量限制，Team一次交有序selectors。|
|`Battle/ChainLightningBullet.Fire/LoadParticle`|先等FireTime[index]，逐个有序目标从上一终点连向下一目标，各段等EjectTime；StartOffset和EndOffset按各角色dir，长度/3×dir横缩放及atan2旋转，独立粒子生命周期。不能用直飞弹替代。|

原表实际读取：`tbhero[145]`（FightModel=`hero_20045/hero_20045`，AttackPlayId=2004502，品质4，初始3星，MaxLevel60，Limit=false）、`tbherocalllevel`、`tbherocallpool`、`tbglobal.HeroCall*`、`tbskillplay`下表代表及 `tbheroskill`全部Description链接。13种原href为Buff_1/2/3/4/6/7/8/9/10/11/12/13/14，其中1390101含多种链接，适合验证分别命中；不把数据扫描当消费者运行。

## 原 FGUI 实读

使用现有 `audit_original_ui.package` 与 `decode_ui.load_package/component` 直接读取原 Hero／Common bytes，无重提取、无Unity写入。Hero包SHA256 `59b8019f98083562b67d299f2fbca6a8e47a0d27351223631031cf4eb456b182`；Common包SHA256 `0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202`。

- HeroCallMainPage为720×1560；三张CallHeroSpine为223×360，位置(22,700)/(249,700)/(475,700)；首招与续招由state控制器切换。CallHeroSpine品质控制器只改nameTxt色，五色为fff5e4／4fec18／01d0ff／fe4ef1／ffa627；call切已抽标记与概率，multi切3倍标。
- HeroCallingPage有count两页，三槽默认(131,899)/(360,899)/(587,899)，非3人页通过GearXY调整前两槽、GearDisplay隐藏第三槽；单人沿同一非3人页。未从此摘要假设一个新居中布局。
- Refresh主面板(44,583,632,394)；Level面板(21,437,677,680)，list(117,630,487,276)；LvUp list(10,659,700,256)。按既定1080宽1.5换算与锚点关系审查，非逐像素复刻。
- HeroDetailPage及HeroDetailStarCom直接子节点均未见expBar，后者有levelText／属性／升星／碎片区。CommonDescBubble为310×70，文字区(21,19,268,32)，有独立arrow；CommonCheckBox有确认／取消／当日勾选节点。可变文字应沿实际内容及屏内空间适配。

## 同一整批候选的媒体检查清单

与 `MATRIX.md` 对应，所有项先为not-run。普通缺陷继续无关项目，整批收齐后统一返修；不能逐点修复／重交冻结候选。

|映射|必须在新原片观察的过程|
|---|---|
|R03–R12、T01/T02/T07|三候选主页面／已抽状态、概率与实际冻结候选，1/3倍标及成本、第二／第三次续招原价与80%价；3／2／1候选Calling、灰态与灯轮转、各实际品质背光／结果光、门动画、经验飞入。完整演出与跳过均回到冻结结果；新英雄获得页叠于待确认结果，先获得ACK后结果ACK，招募升级随后；刷新／概率等级／说明／满级／弃池确认及勾选取消状态正确。资源不足明确反馈且输入恢复；到期真实短窗口不吞pending。|
|L02–L06|已学、后续版本、升星预告／确认／结果／获得页所有共用技能入口；点具体href词段开对应语言，非链接处不误开，多href分别命中。父技能气泡保留，外点／返回逐层关；滚动／drag后命中正确，遮挡／裁切／屏外词不可穿透。1920／2400及代表安全区真实点击，2160／2340几何和尺寸往返后重开无残留／双响应。|
|E01/E04/E06–E10|真实狩猎事件执行／胜利／结束到账可见反馈，详情等级／区间经验／受限／满级与实际状态相符；新增经验区不遮原属性／升星按钮，不伪称原布局。实际HP与最大HP区分、升级不回血／复活；医院／旅店已付服务、忙碌反馈及退出回城不受破坏。账本原子性由功能验收签。|
|B01–B03、B12|145自己的原20045模型与技能、实际拥有／部署换位／入场／战斗／结算／回城，身份、血条与模型相符；不存在未拥有冒名或替身模型。正常／倍速／中断后恢复输入及renderer／粒子，旧异步回调不污染新场。|
|B08|原2003201：attack0.467→attack0.667，cast在0及0.467各一次，hit为0.1/0.567、数值加0.25、尾0.3；2005501：skill0.667→attack0.533、0.667发弹、hit1、尾0.5。动画串行与粒子并行、末尾idle、1x/2x与中断清理；不能凭单张聚合图没采到就判动作缺失。|
|B09|原2005201：skill_1 2秒、0隐藏至1.8，hit1.1+0.25；2005801：skill0.9秒、0.8隐藏至1.7、cast1.4、hit0.85。只隐藏renderer，HP/UI/资格保持，关闭／死亡／重用恢复正确。|
|B10|原2005301 FireTime0.4、EjectTime0.3；2006101 FireTime0.3、EjectTime0.3；二者hit均0.3/0.3/0.6/0.6/0.9/0.9，尾0.3。逐目标链连接／方向／长度／挂点／期限，动作末点须含实际晚命中再加tail；不能把链与伤害时点混成同一时钟。|
|B05/B11/B12、旧受影响|Normal／Curve／原旧Scattered、伤害／治疗／护盾／Buff归属、叠层／结束与血条反馈按本次差异复核，换位／倍速／回放／回城无错人或残留。不扩大全Shader像素矩阵；未变有效旧原片按精确版本范围复用。|

音效原表代表2003201／2005201／2005501／2005801均为 `A_Sfx_Tree_Impact_01`、Volume0.5、Delay0。analyze-video只分析可见画面，不签听感；音效资源绑定、实际调度和停止需独立运行者的原生AudioSource／调用证据，若无音轨／音频专项则保持听感未验，不能从画面或表行存在签“听到声音”。

## 原片接收与取证

独立运行者提供固定候选清单／哈希、实际录制manifest、原MP4绝对路径／SHA256、用例与操作时间偏移、起始状态及隔离夹具标识、逻辑尺寸／安全区／实际采集几何；manifest须为 `captureKind=window-video`、closed且解码成功。检查真实GameView、帧推进、头尾完整、无遮挡／过期／黑片，禁止JPG逐帧编码、换后端或自行补录。

按analyze-video先 `scan -Depth quick -Mode ui-motion`，读timeline atlas与同名时间索引，再只对相关变化区间inspect；通常3–6张聚合图，最多8张，最多2张完整帧且须明确未决问题。需要多段媒体时每段独立保持来源身份，缓存留既有忽略目录；同名capture缓存可能被替换，签字报告必须记录图哈希／时间索引，不能依赖可变缓存路径本身。

业务时点以原录制PTS与操作日志／实体观察为准；封片、完整解码、哈希和聚合图生成耗时单列，不把工具慢算作业务deadline或产品等待。当前没有正式媒体，未执行scan，不复用预检图冒充新扫描。后续追加候选UI动态报告，逐项passed／failed／incomplete／not-applicable；只签本人的原过程／可见UI范围。
