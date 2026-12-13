# 英雄总第6轮：原过程与 UI 动态独立审查（最终媒体通过）

审查者 `completion06_media`，未参与产品实现。**最终 UI 媒体 passed=true。** 功能、规范及最终原档恢复由独立审查另签。 本报告追加总第6轮用户要求的剩余范围，不覆盖069三轮、总第4/5轮原记录。候选仍为 `68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb`，9429项。产品、配置、资源候选未变；收尾工具 DLL 变化与各 attempt 边界下列保留。

本人只读已有原片和原生旁证；未操作 Unity、档案或产品/工具。仅写本报告、分析产物及 root 授权的媒体控制 JSON。媒体 gate 的 passed 只签该片明确列出的过程代表，不代表整个用例所有边界通过。未发现本范围新确证的产品可见缺陷；历史工具错误原记录保留，最后三段原片已关闭媒体必验缺口。

## 当前覆盖

|范围|实际可签部分|仍未签部分|
|---|---|---|
|B03 医院|145本人真实流程及绿色 +713；已付款身份重载后实际 Home|业务防重/持久化由独立功能签；不从截图代签|
|B03 旅店|170359已见145本人入店、生产、飞币、17金币及闪电+5反馈、正常重载Home|此前工具输入遗漏和125先消费原记录保留；本次同paid/防重由原生功能交叉|
|B03 铁匠|170359已见制作、选145、预约、真实走柜台、飞币、属性与装备成功反馈及离开清理|此前ScrollBuyers错误owner原记录保留；精确0.5提交/2等待与账本由原生功能交叉|
|B08|132/155本尊、1x/2x 多段动画、cast/hit、idle 与结果可见|精确.467重置及累计1.134由同片 native 交叉，不从抽样测毫秒|
|B09|alive隐藏/恢复、170359实际隐藏中关闭；173609真实152原怪致死、倒地、血条消失与持续死亡|历史HideDelay工具失败保留；最终死亡原片与同actor/renderer原生HP1→0交叉闭合|
|B10|153有序链光、161同侧反馈，两速；170359实际161活根光中断及清理|精确root身份/Transform由原生旁证；紧邻友方短段长度/旋转不从像素测定|
|B11|Normal及170359原冻结Curve/Scattered隔离投射可见；实际152声音调度、PCM/DSP/listener/停止由已有B09原生记录独立交叉闭合|不签静音MP4听感，不因未另开声音片重复补录；代表范围按原声条目同key/.5/0限定|
|B12|157两子skill/play/精灵两速及清理复用；173609原结果Return、同冻结终局再开及再次Return|真实按钮/结果关闭可见；accepted pointer与原ReturnTown callback交叉，不以End代签|
|Q05|125实际Buff_9词段与解释泡、逐层关闭；自然129依据未变旧片及原生身份单列|本片不打开129详情，也没有Stop/Play画面；不按文件名补签完整重启可见过程|
|Q06|30份正式原片：旧27直接复用、新3已独立审，UI媒体覆盖通过|rawQ06先读旧报告属落盘时序，原记录保留；离线最终三签不再重跑|

## 原作依据与产品差异

已读根/产品/client AGENTS、产品 Skill、workflow第6节、analyze-video、战斗开发/验收 Skill、group-battle约定、共享开发规范、development README、MATRIX、总第5轮报告及 PLAYBACK-TOOL-DIFFERENCES。实际定点原作方法与哈希在同名 JSON 的 sources 中，范围仅本批：BattleCharacterEntity.Attack、ChainLightningBullet.Fire/LoadParticle、SpriteBuff.Trigger、BattleScene.Action；UISkillDetailCom/UIUtils 的原 href；BuildingHeroStateHealing/Rest 到达后使用服务；BuyEquipmentProcess 到达飞币→0.5秒Sell及BuyEquipmentWait2秒/中断清理。

原作动画数组串行，Hide只关renderer，cast/hit/damage/sound各自时钟；链闪电从上一终点接下一目标。服务不得以最终账本替代真实行走/反馈。157委托身份、selectors和子Play按冻结报告及正式资源映射交叉。该隔离播放器跳过自然集结且不提交收益；与自然入口及合法链证据分开。没有重新做全FGUI/全源码/全资源审计，没有实施或刷新 development 源基线；未变原UI依据沿总第5轮保留。

## 原片与实读位置

所有路径相对 `client/Library/GameCLI/MultiPartyBattle/acceptance/`。30份正式原MP4已计算SHA256，与manifest一致；均closed、window-video、captureExit/decodeExit=0，实际442×786。每片先scan quick/ui-motion、读时间轴图与索引，后按需inspect；全批实际审读74张聚合图与7张必要完整帧，共155份jpg/txt/png分析产物哈希；最终只读3段新原片，旧27不重看。原片、manifest、具体SHA256、实际已读图像与方法来源在 [UI-DYNAMIC-TOTAL06.json](UI-DYNAMIC-TOTAL06.json)，不是只登记文件名即算审过。下表保留155828/160735历史结论，170359有效补齐见后节，不改写原失败attempt。

|attempt / 片段|实际观察与精确边界|
|---|---|
|155828 医院47.212s / 旅店47.584s / 铁匠47.585s|原三片主要Login/Loading，医院42.147s及铁匠42.100s仅瞬时裸Home；服务夹具错误131 dispatch导致Home初始化异常。三片保留为工具前置无效，不签服务、不设native共享阻断；该attempt未到B08–12/Q05。|
|160735 医院18.209s|真实Home→行走→医院生产→回Home；inspect7.1–9.1、15.8–17.5。16.574s完整原帧明确“+713”与楼上50反馈，按native挂点RecruitHero145/visit `9ebc0b0a5c5546d8b78babe5d230ed49` 对齐；18.125s不留旧+713。MP4 `3ec993c2…68841b`。|
|医院paid-restart4.803s|4.400–4.720s实际Home/HUD；同paid/费用防重由0021和native签，不声称另见第二次恢复动画。|
|旅店133.390s|4.3sHome、8–9.9s接近旅店，11.6–12.096s生产页面，12.9s返场景后长期等待。没有145用餐恢复；125实际付费与145 NoFood由功能明确，不把其过程转签145。|
|铁匠16.634s|4.1sHome、真实接近；12.4s页面，14.3–15.046s制作模态，16.3–16.55s英雄选择；错误owner寻址后停止，柜台交易全链未到。|
|B08 1x53.260s|2.300s显露实际战斗；inspect6.05–7.55与11.6–13.1，attack→attack、skill→attack与斩击/命中/护盾反馈代表；native首2003201@6.068、2005501@11.633。51.600s原结果，52.600sLogin收尾。|
|B08 2x29.002s|inspect3.9–4.8、6.78–7.5同模型/两段动作及反馈，native首3.922/6.798；27.700s结果，28.600sLogin。|
|B09 1x55.918s|inspect5.65–8.0与9.6–11.4，152/158分别消失与重现，HUD与伙伴保留；native2005201@5.802持续1.8、2005801@9.231延迟.8持续.9。54.400s结果，55.300sLogin。|
|B09 2x中断5.838s|4.185–4.900s152隐藏及斩击云，5.100–5.231s已恢复，5.400sLogin；未签隐藏中关闭或死亡。|
|B10 1x52.209s|inspect6.1–6.9真实蓝白链跨敌位，native153 selectors[-3,-1,-3,-1]；7.95–8.6同侧金白光/+77，native161 selectors[2,1]。8.153s最小完整帧核紧邻友方反馈；精确短段仍依native。51.100s结果，52.000sLogin。|
|B10 2x29.010s|inspect3.9–5.45，4.001–4.604s链光、5.107–5.408s同侧反馈；27.400s结果28.600sLogin。没有飞行中断。|
|B11 mixed46.627s|inspect5.2–6.2与10.0–12.95，紫/橙Normal投射移动与命中可见，45.300s结果46.400sLogin；实际输入无Curve/Scattered，gate failed/sharedNativeBlock=false，分类证据缺口。|
|B11 sound53.254s|2.300s起真实战斗、14.478–19.304s施放/护盾反馈，51.600s结果52.600sLogin；仅可见签字，不代签声音samples或听感。|
|B12 1x45.675s|157本尊20057；native1570104/play2005705@5.470、1570106/play2005704@20.579，对齐inspect5.45–7.1和20.55–22.1。6.308/21.455两张必要完整帧解决微小精灵身份，与buff_3/buff_2真实root交叉，未把盾当精灵。44.000s结果45.000sLogin。|
|B12 2x25.422s|同冻结两个子技能3.556/11.438，对齐inspect3.5–4.6和11.4–12.3；23.600s结果24.800sLogin。不重抽和对象等值由native签。|
|B12早关闭1x5.798s|2.300–5.195s实际入场，5.400sLogin；关闭早于首子技能/精灵出现，片内无重开，不按片名扩大。|
|B12重入关闭2x5.837s|真实再次入场，4.000–4.708s首子技能附属反馈，5.100s中断Login；两片合看有先关后重入，精确同报/资源清理由native签。仍不是产品Return。|
|Q05 5.295s|125详情实际点词段；inspect3.75–4.6、4.000s完整帧明确“护甲提升10%，最多叠加5层”，与Buff_9语言键一致；4.289s内泡关父泡留、4.504s父泡关、5.000sHome。0153明确自然grown129level2/累计840与125链接示例分离；本片没有129页面。|

Q05仅一个recording segment，`domainTransitionsRecorded=false`；完整Stopped→Play的0157/0158原生状态记录由独立功能签，本人不虚构重启像素，也不因其发生在录像外直接判重启功能失败。原候选总第5轮真实129成长/属性/部署/战斗与未变原href代表按精确版本复用，不重复全链或把不同候选拼成通过。

## 收尾与当前交接

155828正常恢复记录保留；160735已按Q07-actual-post-restore记录完成最新080424原档typed及完整namespace双镜像精确恢复，Stopped/unpaused、activeBackup=false，候选changed=[]。此处为只读引用，恢复由root执行，未用本轮新Console0覆盖前面错误。

随后root集中执行同候选170359收尾；其实际新增有效证据与用户停止边界如下。本媒体审查者没有启动或请求额外业务轮次。

## 170359新增有效子项与用户停止边界

本attempt的工具DLL为`c5daba07c128c0490f2e5984468a1baf82d08e9d85e8ebb05dd31aeeb201890e`，产品仍68751候选。已过的医院、B08两速、alive Hide、正常链两速、157两速/精灵与End重入，以及Q05均直接复用，未重复采集。170359只有以下7份正常closed原片。

|新原片|实际可直接复用的范围|
|---|---|
|B03 inn-visible，19.766s，`682c756d…59da70c`|4.2s实际Home→真实到旅店→11.5–12.525s生产→返场景→13.3–14.8s飞币。17.892s最小完整帧明确145本人闪电+5与楼上17金币，19.682s无旧+5。native唯一paid145/visit138dc96d132649ac82d446ad75fdbdd9、个人币1000→983、0/5→5/5交叉；较早+68是原营业额收集，未当本次17。|
|B03 inn-paid-restart，4.258s，`cbee3dac…999238`|4.100–4.175s正常重载至真实Home/HUD；同paid/start/end、无重付由原生功能签，不冒称第二次恢复演出。|
|B03 forge，31.596s，`86e2fba0…6032d1d`|制作模态13.3s→滚动选145→预约确认18.8–19.8s→20.3s返Home→本人真实柜台行走/飞币21.5–24.45s→24.636s属性反馈→27.4s装备icon/成功泡→离开与31.512s清理。inspect23.9–26.7、27.4–30.2；0042/43精确145挂点/装备4/配方110001与阶段交叉，0.5提交和2等待不靠稀疏图片量时。|
|B09 actual-hidden-close，7.345s，`60304742…955a10d`|inspect5.55–6.25：所选152已不显示，伙伴与HUD仍在至5.945s最后战斗画面，5.989sLogin。0051精确hero_20052 rendererfalse连续.150918s立即关屏，补齐隐藏中关闭；不是160735恢复后End。|
|B10 actual161-live-close，9.423s，`e71eda3d…b9f10d`|inspect7.65–8.25，7.969–8.009s同侧金白根光仍可见，8.049s即Login。8.009s必要完整帧核重叠友方活光，0062/64精确161根身份/Transform及连续.1007061s对齐，关闭后无残留。短根长度/旋转仍由原生交叉，不伪造像素测量。|
|B11 retained-Curve，3.751s，`d7e238b5…de26841`|scan+inspect2.05–3.1可见小箭弹升起/跨向目标/消失，3.2s隔离lane移除。0067为原play30044、BulletKind1、两组原start/end/control、FireTime.3/MoveTime.4、geometryResampled=false、sourceIsFightReport=false；0068/69及native用于精确身份/曲线路径。|
|B11 retained-Scattered，4.385s，`25c2bded…80413400`|scan+inspect2.05–3.7：2.264–3.122s多灰/橙弹扇出、移动与消失，4.0s隔离lane移除。0071/72原冻结队列及0073/native交叉；不从多弹外观反推BulletKind。|

Curve/Scattered两片明确是Login背景上中心单lane隔离展示，不签自然战斗HUD或完整生产入口；并非全片Loading的共同阻断。停止后本人仅只读审这两份已采原片，没有补录、修改采集或写停止control。此前全部已过gate保留。

用户最新要求立即安全停止在途170359，先集中修工具并验证，再统一剩余收尾。root正常上下文退出，`normal-stop-request.json`记录currentCase=B11、normalContextUnwind=true、processKillUsed=false，FFmpeg均正常封片。最新`Q07-actual-post-restore.json`确认090207原档完整7值、typed与完整namespace双镜像精确恢复，Stopped/unpaused、无backup，9429项候选changed=[]；final-console errorCount0。停止来自用户要求，不是产品失败，不能用末端Console0覆盖前述工具失败。

声音功能现由已录B09的实际原生记录跨case闭合，无需新增音频片。本人已只读核独立功能报告`170359/independent-native-closing-review.json`（SHA256 `cae3b19096067ec1527a9c3bc615d06bc47fcf7887f1a5d72a8dbfbced10e432`）：152原TreeImpact声条目.5/延迟0，同AudioSource nextSound0→1，9个PCM RMS正样本、最大.14748，DSP前进.14933秒、唯一listener未暂停且volume1/source未静音；同source关闭后playing=false/RMS0。125同clip完整.743秒自然到期及停止另有44个正样本，原wav哈希精确匹配。该报告同时核Curve2shot/48位置样本、Scattered6shot/216样本与原Single位合同、跨parentEnd及清理。本媒体只签前述实际可见投射/反馈，声音结论明确归独立功能旁证，不签听感。

截至170359停止时仍未闭合：B09死亡消费者（工具`HideDelay`键错误，无有效死亡原片）、157真实Return/terminal再开（未执行），以及依赖两者的整体Q06。B03、B10、B11本次有效过程直接复用，不机械重做。当时整体incomplete/passed=false；该历史失败/停止结论保留。其后用户仅授权下节最终4项范围。


## 173609唯一最终批：三段新增原片完成媒体闭环

用户准许仅B09/B12/Q06/Q07、51项复用的最后一次执行；原候选68751不变。本人只审以下3段已封window-video原MP4，旧27段直接复用，没有再取证、再录或重看。三片capture/decode均0、manifest与原MP4 SHA256实算一致。

|原片|实际观察|MP4 SHA256|
|---|---|---|
|B09-retained-real-hide-restore-then-original-death-speed1，26.421032s|inspect5.35–7.6：5.939–7.117s本人隐藏留原血条，7.264s恢复；inspect15.7–17：15.952s仍站，16.036–16.203s倒地，16.287s起本人血条消失、尸体持续至24s，无idle/复活。原生同actor/renderer和原怪HP1→0 frame997位于15.95263–15.99399s夹点，确认真实死亡；不是工具强制死亡。25.1s原结果、26.1sLogin。|5de79af7594d696633a08edee70beaa0e1996e7703842ef423891b2da73808b4|
|B12-157-original-terminal-return-pointer-speed1，4.800137s|2.144–2.8s原结果渐显；inspect2.8–3.45：2.800–3.246s三列原结果和蓝色“返回”按钮清楚可见，3.287s转Login。0018真实finalReturnButton topHit/accepted pointer及原ReturnTown callback交叉。draw_mouse=0，不声称片内鼠标可见。|7e746b2f132cbb62d0d0ecd3a68b5ebd3d16fc22b655bc997ab2c8e49bfb905c|
|B12-157-same-frozen-terminal-reopen-and-return-speed1，4.753092s|同冻结终局2.2–2.8s再次原结果渐显；inspect2.85–3.4：2.850–3.241s原三列结果/返回可见，3.280s转Login，无额外战斗阶段或残留精灵。0027同attemptId f96c4f2e05094b818e15de535a371b27、accepted pointer/ReturnTown交叉。|7c9c6f0cb8c65d68ac604c334b4a45f2df3c1a597a3e03117ec265f4c59f2514|

三份manifest SHA256依次为4a91fd085b6ee432af4b67785470d9f9ba6b749fd1bb64a3ae63fff956b36cd8、343527dcf2d29329dd31ea76f78326fe24bf9e5e7396bbbd3218df2404f82e17、17fddedf025d8f1ee52881b5d7a30992159671a72a364503a1018673e3782c2a。完整原路径、分析图索引和哈希在JSON。三gate均passed/sharedNativeBlock=false；未操作已停止的旧control。最终rawQ06若先读旧passed:false，保留该原时序记录，按最终文件离线核对三签，禁止为此重跑。

此前唯一有上限技术检查TECH-one-bounded-original-result-readiness-speed1仅确认结果UI/Return可见，MP4 SHA51fe3915e585939bd636fce71e1e7093dac0100ae86f33ba542ceab2ec5558c0；不是B12验收片，未计入正式30片。该技术检查的4条旧域GC Console记录保留且独立分类，不能以正式末端Console0改写。

最终媒体结论：B03、B08–12、Q05及Q06所需本批UI动态代表全部闭合，passed=true。仅签原片可见过程及列明的交叉边界；功能/规范/最终恢复由独立审查签。root通知173609已正常0exit，最新093525原档7值、typed及双镜像精确恢复、Stopped/unpaused/无backup/Console0；该通知只作交接，媒体审查者未代做或代签恢复。
