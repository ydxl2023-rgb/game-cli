# MW-070 补齐第2轮／英雄总第5轮独立终稿

**结论：failed／必需验收未完成。第5轮已结束，不自行追加第6轮。** 产品实现与本报告所签证据范围分开；本轮未确证新增产品视觉缺陷，仍有必需消费者和原生可见过程未完成，不能签完整交付。

冻结候选 `candidate-total-05.json`，SHA256 `68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb`，9429文件。唯一业务Session为 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-144432-party-hero-completion-batch`，UTC06:44:53.148903开始；按32失败／受影响项选择，23项相关输入未变复用。原计划、raw case-results、所有错误、原MP4及旧069／total04证据不改。

机器终稿：[VERDICT-TOTAL05.json](VERDICT-TOTAL05.json)。55项复核账本：[REVIEWED-CASES-TOTAL05.json](REVIEWED-CASES-TOTAL05.json)。三类清单：[DEFECTS-TOTAL05.json](DEFECTS-TOTAL05.json)。引用路径与SHA：[EVIDENCE-INDEX-TOTAL05.json](EVIDENCE-INDEX-TOTAL05.json)。复核结果为47项通过、7项未完成、1项失败；这里包含23项原有效证据复用及停止后的只读Q检查，不冒称55个handler都在本轮实际执行。

## 已取得的有效结论

合法第六人→动态招募、概率／等级／说明、首次获得层→结果→主页面、已拥有／新获与1／3倍率、完整三／二／一候选Calling、稀有弃池取消／确认／今日抑制、满级展示、pending真实Stop／Play恢复及ACK、刷新取消／付费、主页面可见实际到期换池，相关功能证据收齐。R11实际是detached拒绝边界，未产生R11原片；原计划将其影响理由写成Calling取消／释放属于说明错误，原计划hash保留，不能据R11功能passed签UI。

R02原handler仍在旧reconcile_pending.py断言失败。已只读逐字段核本轮真实before／完整重启／ACK后数据：旧pending完整保持；ACK只清四个pending字段，同时恰好生成一笔免费Initial池，级别0→1、免费3次、1800000ms期限及随机状态均与该笔来源回执对应，其他招募／历史字段精确保持。未修改的原被动账本复核器再核其他字段通过，本次没有额外支出或奖励重发。因此独立功能复核passed，原工具失败仍保留，见Session内 `R02-independent-readonly-postcheck.json`；不是按“旧工具”名称自动豁免。

129自然整链已取得真实首升：精确复用第4轮13胜／780经验原档及13个真实冻结来源，本轮只新增一场实际胜利60，累计14场／840经验，实际level2／star1。随后同一129展示升级属性、真实部署、新战斗、结算、回城与完整正常Stop／Play，E01／E04／E09／E10功能通过；原13与新增来源均未挑seed、注入经验或重新制作8+8前置。

Session内 `NATURAL-14-PROVENANCE.json`列完整来源与SHA。`natural-final-preferences.json`与战斗后检查点逐字节相同，SHA256 `7060a4f461eec811ae259cfc3f8abe6ce13b60fbb6a188abcdaf396083fb77f3`；129为2级／840、14条真实到账回执。该档是临时验收自然链，真实用户原档另已精确恢复。125只是既有Buff9说明代表，未代替129成长。停止后Q05那个最终合并href／再次重启handler没有执行，不将E10或旧L证据冒作该handler已运行。

145本尊真实部署、地图名册、集结、HUD、本人技能／护盾、结算返回功能及媒体代表通过，旧UI04-04未复现。医院实际Actor13／原模型20045付费50、同visit重启、HP712→1425、世界派遣／离场／返回Waiting已发生；这些有效旁证保留，独立媒体不能在现有原片确指本人“+713”反馈字形，因此该反馈未完成，不能只因Console无越界签彻底通过。

B05当前独立数值消费者144／144通过；这是实际当前resolver／snapshot／converter／正式配置消费者的隔离准则，覆盖原27语义、8速度及109闭包准则。23触发、8条件、7结束、2叠加、18原修正属性与其他基础消费者的证据范围保持原定义；不是全部类型笛卡尔组合，也不是原生可见播放。旧686仍只是字段相等行数。B06／B07等相关生产源未变的有效旧速度／报告兼容证据按精确候选差异复用，未重算旧v2／v3／v4数值或原报告。

## 产品修复、工具失败与缺证分开

独立媒体 [UI-DYNAMIC-TOTAL05.md](UI-DYNAMIC-TOTAL05.md)确认主招募本尊模型比例与顶部标签、单行“换一批”、T07实际到期无旧白矩形的修复代表通过。未变化的href字形／滚动／遮挡／层级返回／尺寸安全区L代表按精确文件差异复用，不扩大为全英雄／全帧穷举。

本轮没有新增已确证产品视觉缺陷。下列失败／缺证不伪造产品Bug，也不能写passed：

|范围|实际事实与结论|
|---|---|
|B03旅店|实际入店／扣17与后续NoFood等待有记录；工具先导航开关页再等待短Dining阶段，未完成所需同visit重启／恢复。按工具窗口与证据缺口归类。|
|B03铁匠|串行位于上述旅店等待之后，没有既有独立继续入口，因此未执行。属于工具编排导致未验，不是旅店产品阻断铁匠；没有临时拆handler或再开业务补证。|
|B08／B09|内部房间／完成／typed不提交状态通过，但原B08两倍率MP4全为Login／Loading，没有132／155或战斗HUD。标量visible=true未验证实际整条展示链，媒体不签多动画／多cast／Hide等可见过程。|
|B10|共同可见前置失败后原runner仍自动排队到B10 speed1；root要求停止。只保留已生产报告／内部状态与中断原文件，不签Lightning播放。|
|B11／B12|尚未进入执行。旧投射物、原157委托子skill／Play／精灵、倍率／重放不重抽及音频samples推进／清理均未闭合。|
|Q05|未执行最终合并href与重启流程；E01–E10已完成的129自然业务链独立有效。|

同一冷Login隔离播放原片不可见的确切根因未明。正常自然战斗和145实际业务战斗可以显示，不能把隔离工具状态与录像不一致直接断言为机制／模型产品故障。没有音轨或实际样本推进证据时也不签听感。

## 中断与安全恢复

原exec收到Ctrl+C直接退出1，Python／FFmpeg消失，未执行Python finally，不能写成正常finally完成。B10末 `capture.json`仍为recording、退出码未知，原MP4缺moov并无法正常解码；保留原文，未补成closed0、未重封装或更换录制后端，见Session内 `B10-interrupted-original-video-readonly-validation.json`。

随后仅挂接同一144432输出、原typed-backup与fresh063614，复用原成熟Session CLI及restore_latest清理；未构造新Session、未Play、未继续业务。End／EndTrace完成、测试房间释放，正常停用持久化并恢复完整7值namespace与typed双镜像。UTC2026-12-13T07:14:46.3488537Z已Stopped／unpaused，无active backup，Console error0，冻结9429项changed=[]。原进程和录制器均无残留，Unity lease已归还root。原始中断与每步清理均在Session内留档。

## 停止后的只读Q检查

Q01直接读实际正式bytes与原JSON，57英雄／3420等级／100招募等级／41池及指定FightPlay字段通过，正式导表／源表读回／原生绑定证据沿冻结delivery-index引用。Q02清理后Console error0并核正式编译证据，不清Console。Q03独立直接执行本地CodeVerify，对实际337份非生成源码的code／architecture均exit0、error0；Q04候选绑定人工规范签已完成，实际复核原方法／原FUI、当前改动方法、七处关键序列化目录及静态review分支，不声称手工逐行读完全部337文件。

Q01–Q04这些检查没有新Unity调用／Play／业务；Q06由独立媒体签failed，Q07由真实清理恢复记录签passed。原Q handler未到执行这一事实与上述离线完成方式在55项复核账本中分列，不回写raw case-results。

## 用户追加的有界重启诊断

第5轮停止且原档恢复后，用户另行明确“重启看下又没损失”。root亲自正常关闭原PID75308并以同路径打开PID66688，复用同一B08冻结report作1倍6秒有界诊断；不Resolve、不奖励、不改候选／工具，不重置4／5轮或据此签整批通过。root报告fresh071653保护的完整7值／typed双镜像已精确恢复、Stopped／unpaused／no backup／Console0、9429项无漂移；原片及记录单独位于Session下 `user-requested-editor-restart/`。

独立媒体附录 [UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.md](UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.md)确认9.429秒原片仍全程Login／Loading，无132／155／HUD／动作。原MP4 SHA256 `10ef98c7ecf06cd9e91ba42c3875843b6b9a0795be0deaee852c31429ed977d1`，closed0／decode0。因此正常重启未消除这次同报告隔离显示问题；不据此确定根因，也不将它改记为第6轮或补齐全部原生验收。root随后再次精确恢复fresh071653，UTC07:19:57.2809823Z为Stopped／unpaused／no backup／Console0，9429项仍无漂移。原第5轮结论仍为未通过／未完成；root没有后续业务自动授权。
