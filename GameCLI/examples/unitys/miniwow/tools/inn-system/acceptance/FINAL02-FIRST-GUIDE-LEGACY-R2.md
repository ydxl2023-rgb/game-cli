# final02 四任务与旧档迁移独立复核（R2）

2026-12-08，`/root/inn_media_review`。只读审主R封闭的 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-142114-party-inn-final-independent-matrix-batch/01-first-guide/`；未参与实现、未调用Unity/制作/存档、未使用computer-use、未读取该批当前活动scope。候选final02 manifest SHA `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。**本范围的四任务与旧档经济/防重通过；R01原RestPoint出生过程未观察到，仍待最小补证。不据此签完整MW-022/MW-064或整批原档恢复。**

## 输入、录像与方法

首章输入SHA `e9a82d368de3ec44de06ad83d03d604044410860aa9f2dcef5b002341bc20592`，明确为从既有实际自然证据重建的60107前检查点，前18项本轮未重新全跑。后续购买、制作、付款、领奖由本轮真实UI完成，不把“重建前置”描述成全新自然首章。

两段原始录制均有done与成功VisualCapture.End，629/96帧；R2重算两份raw-manifest全部731文件的size/SHA，均一致。前段632条业务trace/39.488秒，后段旧格式重启93条/7.739秒。实际成功Stop/Play分别在06:27:13.397/13.803 UTC，后段开始观察06:29:47.891 UTC；原4秒deadline已自然过去，不延时造Dining。

沿现encode_capture.py按真实时间戳编码，仅垂直翻转，原帧720×1280、逻辑视口1080×1920。派生文件从review.mp4改为唯一名后scan，原始帧未改：

|视频|长度|SHA256|
|---|---|---|
|`media-r2/01-guide/final02-first-guide.mp4`|39.12秒|`582d844323692381d683a34b5d71d1d3321c18cf58e22fc8b7de94f2a975e65c`|
|`media-r2/02-restart/final02-first-guide-old-restart.mp4`|8.00秒|`603372dc4088de23e4989ca4925967171a8d823d25804eb0c4e0e842f968f597`|

按analyze-video quick/ui-motion先scan并阅读3张时间轴图/索引，再inspect制作26.5～32秒及重启后0～2.5秒，共5张聚合图、0完整帧。原始及图集SHA索引在本scope `media-r2/INDEX-R2.json`，未复用旧run动态结论。

## 四任务及实际付款

独立读取四个actual-hand-claimed-state，60107/08/09/10各progress1/Claimed，收据按顺序新增；最终追踪60111。真实RepairClick将60017从未建→1，玩家库存金币18960→18680；本人英雄钱包未被建筑修复代扣。画面真实未建页、修复后原旅店房间、任务提示与回城导航可见。

真实UIShopPurchase.ConfirmClick以库存金币−10购买鱼原料1，随后60108实际领奖得到鱼50，共51。并非注入材料完成任务。原生ClickRecipe(77111,true)射线命中Select、accepted，提交时原料51→50、成品0→1、innCrafts0→1、按产物crafts[77111]=1；视频约27.2秒开始制作表现、材料飞行/进度与产物可见。未将表现结束当再次经济提交。

真实ClickHero(125,HeroRestClick)射线命中、accepted；选择当下未扣本人钱包或食物。本人125从实际Home位置走至RestWait/RestPoint，frame1940首次Dining时正处RestPoint(-19.59,35.1613922,-5.33)：英雄本人499950→499933，成品1→0，收入0→17，餐次仍0。只有完成后才出现60110进度；没有UI投影代付或直接任务完成调用。首次60110特殊允许沿批准范围，未把这一例推广为所有满行动力英雄资格。

## 旧格式原截止时间与防重

`CapturePaidLegacyArchive`读取本次实际已付款服务，将其序列化为旧格式：不含inn结构，旧innRestEndTicks=`639323080358186368`，startTicks=`639323080318186368`，差40000000 ticks=4秒。R2逐项比较旧档与首次付款实际状态：heroGold、heroGoldById、全部items、innRevenue、innMeals、innCrafts完全相同；没有补钱/补食物、退款、延长deadline或另造付费记录。

本轮正常退出到Login，安装该明确旧格式档并完整Stop/Play。后段所有93样本均本人499933、食物0、收入17、crafts1、meals1、行动力100；唯一餐收据为`legacy-125-639323080358186368`，visit endTicks保留原值，没有第二次收费或多次记餐。旧格式没有paidGold字段，迁移visit.paidGold为0；证据证明“费用此前实际扣过且未重扣”，不虚称旧档存有17的该字段。

随后真实领奖60110，进度1/Claimed、任务收据唯一新增；最终自然检查点保留相同餐收据、按产物制作次数1。上述是本轮保存/重新加载后防重观察范围，不虚签未执行的任意多次重启。

## R01观察缺口与可保留结论

oldrestart trace首样本frame113已经Complete；本人125 actor位于出口offset(-20.6225681,35.3,-5.47745943)，Shape active/visible=true，InnRecoveryIn挂TownVisitor、文本+100、elapsed已经0.989秒。随后同一实例推进至1.471秒，之后自然不再出现；其中实际采样有1.5秒间隔，不把最后采到1.471误说成动画只播1.471。画面确认出口英雄与恢复反馈，但录像/trace均没有捕到原RestPoint出生/隐藏→首次出店动作。

因此这条证据支持“旧paid档实际恢复完成、出店模型显示及身份反馈”，不能单独关闭R01启动出生过程。已退主R：在Login先装只读观察/录制再ClickStart，对同一原deadline保留档最小补证；不延长原4秒、不重跑未受影响四任务。此项是缺少启动阶段动态证据，不据此宣称发现新产品故障。

## 索引与恢复责任

R2复算脚本`media-r2/audit-first-guide-r2.py`及`first-guide-data-audit-r2.json`保留原指针/命中、四任务快照、实际付款、旧格式逐项一致与首个重启样本。所有引用SHA在`media-r2/INDEX-R2.json`。

此scope仅正常ReturnLogin；整个批次仍需主R最终finally按最新保护执行停用/持久化、双备份及完整原生命名空间逐值恢复。R2没有把单scope返回登录或历史恢复报告当成本批最终恢复。
