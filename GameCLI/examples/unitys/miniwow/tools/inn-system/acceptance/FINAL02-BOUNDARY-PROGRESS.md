# final02限定独立验收与退修记录

R独立于实现；尚未签完整MW-064、未关闭最终35项。当前Unity已于2026-12-08 UTC07:42:50后明确交M，R只做离线工具/证据工作。

候选`Library/GameCLI/InnSystem/final02/manifest.json`：6712文件，SHA256 `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。

## 实际完成的限定范围

|原始run/范围|R功能结果与独立复核|
|---|---|
|`20261208-132722-party-inn-final-natural-main-nonprimary`|同一合法输入，主与129/133实际耗能、回城、本人付费、恢复与再出发；594样本/8制作/5餐，逐样本全账通过。R2原过程报告FINAL02-NATURAL-PRESENTATION-R2.md。这5餐是当次实际总量，不是系统上限。|
|`20261208-140233-party-inn-final-independent-matrix-batch`|cancel-going、refill-arrival-race、rules通过；两实跑动态/账本见FINAL02-CANCEL-REFILL-R2.md。200级/1050条实际CaptureServices报价通过且typed原值恢复；离线全表审计含150六档修正/150零秒。|
|`20261208-142114-party-inn-final-independent-matrix-batch`|17范围中12项功能断言通过：first-guide、partial-wait、low31/51、recipes11/21/31/41/51、auto-refill、income-repeat、ui。每输入完整Stop/Play、真实实体加载守卫；原失败均保留。R2已签四任务/旧档经济与partial/low范围，12/16/17及配方媒体继续独立复核。|

首章真实60107～60110四任务手领、正常购鱼与制作、主英雄原生选择/到店本人−17/食物−1/收入17均成立。旧格式由同一次实际paid记录仅去新schema，原4秒deadline与六类经济字段未改；完整Stop/Play后仅新增legacy餐收据1、恢复100、不重扣。见FINAL02-FIRST-GUIDE-LEGACY-R2.md。由于旧重启观察从Complete、反馈elapsed0.989s才开始，该片不能签R01出生瞬间；下一候选在Login提前挂只读trace/录屏及已有同步TOWN_READY标记补证，不延deadline。

31级主英雄真实2×32/15%/各1秒→30%后再探索；51级真实4×42/5%/各0秒→20%后再探索。partial129原1/5真实缺食物等待不被被动探索抢走，原生取消后dispatch进入Moving，无扣款。见FINAL02-PARTIAL-LOW-R2.md。后者状态通过不等于实际走完世界出口；R04确认后，此过程仍需修后实体路径复验。

## 无效输入与工具/环境失败

|范围|实际原因与边界|
|---|---|
|140233/03-poor-owner|R错误新增未正式定义138 dispatch，HomeScene索引138失败，没有Home或NoGold业务。仅原真实138钱包18成立。|
|142114/02-capacity、13-retired-owner、14-paid-unload|旧夹具新增未定义139 dispatch，均在HomeScene:487索引139失败；不记旅店产品缺陷或对应范围通过。|
|142114/11-recipes200|就绪读与意图间Screen变942×295，实际点(433,1075)在屏外、foremost=null、原枪被拒绝，Console0；未开始配方业务，不盲重试。|
|142114/15-competition|工具缺arguments.hero；另实际铜0，Confirm虽接受指针但正常拒绝缺料，库存与shelf都未变。不能宣称已真锻造或已进入竞争。新工具走真实商店补缺铜后再制作。|
|152335长目录Gather尝试|source归档绝对路径263字符触Windows MAX_PATH，发生于任何Unity调用/测试档安装之前；保留原错误，改短证据模式名。|
|152417/ix-gr|过时OldRoadClick未找到，未接受Gather/未真实补货；另原工具“Gather无FightRuntime”断言假设错误，已读实际OnGather立即CreateRuntime.Prepare，推翻该理论风险，不改产品暂停机制。下一候选用现真实StageList卡片/滚动并核真实补货全窗口。|

当前正式MaxHeroes=6、原六槽保持；3只是final02身份配置/头像字典条数，不能混淆上限。下一候选仅加入已拥有138为必要代表消费者，不扩139、算法、槽位或章节。formal138输入安装前须独立核冻结正式导出确有138/Actor12；保存里添一条不是资格证据。

## 确认产品缺陷

INN-R04已真实复现并退开发，详见DEFECTS.md和run `20261208-153444-party-ix-route`。原生取消尚在GoingToWait的129后，同帧正常购装预留保留目标，但Inn旧清理覆盖新counter路线为原地单点，连续5秒/17样本Waiting不动，订单未成交。全部真实购料/锻造、取消指针、actual actor private route/waypoint、counter owner/endpoint、钱包/库存及同步录像保留。未伪造到达、时钟或经济提交。

修复必须沿原OnBreak先StopMove再新OnEnter机制，验证新的柜台路线实际走到终点后0.5秒成交及独立反馈；取消后探索也核实际世界出口，不能仅状态Moving。R2针对该原件离线复核待回报。

## 最新历史恢复门禁

 sole source为`Library/GameCLI/InnSystem/20261208-030725Z-current-user-protected/protection.json`及其完整native7/typed双副本。三个已结束批次/尝试均逐值比较，不用历史checkpoint覆盖用户原档：

|run|实际Stopped/unpaused UTC|恢复|
|---|---|---|
|140233|06:17:31.8987503Z|native7/typed exact，no activeBackup，6712未漂移|
|142114|07:19:55.2645213Z|同上，分类原件independent-scope-classification.json|
|152417/ix-gr|07:29:51.7965036Z|同上，工具分类原件independent-tool-classification.json|
|153444/ix-route|07:42:50.6076390Z|同上，随后M明确接租约|

完整native规范化SHA `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`；保护原native文件SHA `218b1fc07c0f4cab057d56b0c81fc5ccd40ae28095e268a5cc1c999efe5127cf`、typed文件SHA `4c6c2ecb7fcea31cf73979b2d81ce2e936e065fb80513de5f07907b1e6ed015a`。每次final gate仍须核当时最新原档，以上不能代签未来候选恢复。

## 下一候选必要未完集合

1. 同一合法输入主/非主完整链重放一次，纳入正式138实际额外交易，按真实总账审，全部paid Complete且独立float自然清完再停trace。
2. INN-R04修后购装同帧handoff、取消→Explore实际世界出口及相关税仲裁；保留原0.5秒/动作等待/独立反馈。
3. 正式138第四消费者容量3满员/释放；真实food3加实际鱼craft1。本人18<22等待，再实际138参战/净额收入/税后本人付费用餐唤醒。
4. 自动六档原序目标10/手动交错/关闭；退出不追产、完整重启从Login首schedule与首output采样；独立卸载/重装。
5. 三个真实10秒diners重叠、非空Clear/重开、实际2/1/0解绑；新heroArea/rootpivot/.6 Body、原104源像素×1.5的156×37.5 bar、Y排序。先设2400再Begin分段，结合1920自然链；复用未变chrome有效几何/点击。
6. 旧paid真实deadline从Login提前观察；同步已有TOWN_READY标记核初始化actor RestPoint，再正常render/出店与完整反馈；retired-owner/paid-unload以125/129/133三人干净声明输入重放。
7. 真锻造物的付费中税/购装优先级、真实Gather已接受后的自动真鱼补货整个窗口；200级入口尺寸稳定后实点六配方。
8. 当前最终代码/架构/实际Unity编译/Console、源漂移变化审查、正式Excel/资源/迁移/接口/独立三类签收、最终原档精确恢复。全部通过才能MW-064 done，MW-022按自身定义单独结论。

新工具均在`tools/inn-system/acceptance`，外部observer编译产物仅为Library测试依赖，不属于正式产品交付。未提交、推送、发布或调用原作线上服务；未使用computer-use。
