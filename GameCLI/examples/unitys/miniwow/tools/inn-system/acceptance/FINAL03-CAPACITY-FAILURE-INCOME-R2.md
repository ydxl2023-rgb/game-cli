# final03 容量失败分类及本人收入唤醒独立复核（R2）

范围为已关闭的`20261208-161700-party-ix-b3/04-formal-capacity`、`05-formal-poor-income`，候选SHA `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`，各scope后均6725文件无漂移。不读当时活动06/08段，不Unity、不computer use、不改产品/活动工具/用户档。

结论：04原超时是工具固定身份先后假设错误，不能登记为产品缺陷，也不能把该scope改成整体通过；四消费者补货收口仍须补验。05原138钱包18不足22，真实战斗取得本人净收入71、交税19后付22恢复4/5的链路，通过本段独立功能与可见过程复核。

## 04原失败保留与独立分类

原`original-scope-failure.json`完整保留。707个原trace样本覆盖69.7712367秒，不靠超时文字判定产品。初始125/129/133均GoingToRest，实占名额3；138 Waiting/Full。所有样本GoingToRest+Dining占用从不超过3。

|真实事件|frame|相对首样本秒|经济结果|
|---|---:|---:|---|
|125实际RestPoint付费|95|0.206|本人−17、食物−1、收入+17|
|125到deadline完成、138获释放名额|140|4.178|125唯一完成收据，138 GoingToRest|
|138实际RestPoint付费|150|5.287|本人18→1、第2份食物−1、收入+17|
|129实际RestPoint付费|214|11.562|本人−17、第3份食物−1、收入+17|
|133到店复核NoFood|218|12.184|本人/食物/收入无额外扣改，GoingToWait|
|133回等待点|225|12.942|Waiting/NoFood，未付费|

三实际付款均在(-19.59,35.1613922,-5.33)发生，各4秒原deadline后唯一完成。最终125/138/129三新收据，三人钱包各−17；133原钱包499997不变、startTicks0、无收据。食物3→0、fish不变、crafts不变；133实体实际已走回等候点，私有route/waypoint完成，不是被停止在新路线途中。原末态无购装owner劫持，也没有无故收费或填满133行动力。

实际InnEntity.CheckService按GoingToRest/Dining统计服务名额；Arrive在真实到店时重新检查库存并扣本人款/食物。名额不预扣库存，原计划也不承诺严格FIFO。125先完成时，138已在近等待点，比仍从出生点走来的129/133更早到店，符合已有机制。工具`formal_capacity`却等待固定125/129/133全完成才补第四份，133因此一直缺货，65秒超时。独立审计没有发现该超时对应的产品故障。

有效证据已覆盖原容量3/第四人Full、释放唤醒、到达复核NoFood、身份/钱包/收据归属；剩余完整验收须按“任意真实三人完成→真正制作第四份→仍等候的真实身份本人付款完成”执行。不修改本次原failure或悄悄减项。

04媒体逐哈希核715原文件/712帧，scan读3张时间轴图及索引，画面角色真实行走后等待，约16秒后稳定到结束。此段没有打开旅店用餐页，不能据它签身体/倒计时或三人UI遮挡；决定失败分类的是实际业务/实体/私有路线原件。

## 05本人金币来源、税与同一visit唤醒

正式声明输入的138原钱包18、food3、fish46从真实旧源逐值保留，其他个人钱包和任务收据及原dispatch seeds未改。独立校验输入SHA `f7633376a0dc0fcfabf65138bec8fe666342e3f220e0b9613465eeecacdc585c`、原源SHA `1763d1fac5684982dfa191b0e8f38b2d6f9ff031f8ec6f345dbacd0ce3eed4d4`，完整原生命名空间其他键不变。level11、Home deficient138及其正式Actor12属于声明夹具，不称自然升到11级。

初始138 Waiting/NoGold，18不足当前最终22；真实选择器native拖动后清楚显示本人18、行动力0/5、等待状态。持续等待期间，全部个人钱包、鱼/食物不变。玩家物品70001增加85来自正常进店领取原旅店收入85，新增唯一collection receipt互证；这笔玩家库存收入没有补到任何英雄个人钱包。

随后原生随机地图入口、组队、原战斗实播及胜利返回均有原CLI/report和录屏。原finished report attempt `450d659714144fb987c88f29acfd0652`、event `5081afc82b5344f4bc9599e9f6aa6f44`；138实际在lane20100102/slot2，同队129。R2从原各round/action/effect的health0反算20个实际击杀敌人，原gold合计180；该两人lane分配138 gross90，实际税条目net71+tax19=90，终局个人18→89，没有grantedRewards注入。该report就是原terminal.save.lastFight，与独立税审账互证，非测试方自行增加一笔金币。

840个有效原trace样本114.4756567秒：frame812真实胜利净收入后138钱包89，但visit Busy等待，原税条目submitted=false；回城实际交税后，frame913原同一visit GoingToRest，frame953在真实RestPoint本人89→67、77111的3→2、旅店收入+22，同一事务样本。付款前该battle138税条目已submitted=true，符合既有税优先仲裁。未到店不扣。

此餐原3秒deadline，低档恢复80%，非主容量5按已批准整数上取整恢复4；frame974 Leaving、975 Complete，唯一meal receipt、本人dispatch4/5并再次Departing。同一个原NoGold visit唤醒，不是取消后重建新服务或重置钱包。

05三段媒体共839原文件/830帧已逐哈希核：18.64秒缺款UI、77.88秒原地图/集结/战斗/返回、16.44秒真实交税及回店。先scan读5图+索引，再inspect缺款10–15.7秒读1图；读取原1080×1920 PNG `083-actual-formal138-personal-wallet18-rejected.png`验证本人18及身份，未提取新完整帧。实见原战斗、三路胜利及回城过程；税/店精确金额和世界坐标取真实状态互证，不能仅凭缩略图猜金额。回店时页面关闭，不以此签138在旅店页的冷加载身体。

## 原件索引及签字边界

独立脚本/审账：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-161700-party-ix-b3/media-r2/audit-closed04-05.py`、`closed04-05-data-audit-r2.json`。两scope分开quick分析，04为3图、05为6图，均未抽取新完整帧；合计1554原文件已核。媒体索引`CLOSED04-05-INDEX-R2.json` SHA `0327fa47e91fe720bb306e040f134ff2a238f6431b675e93d781f10f9b20e13f`。

功能签05完整缺款→真实收入/税→本人用餐及04已实际发生子项；过程/UI仅签上述可见范围；代码沿此前已签InnEntity到达复核/本地批准规则，不在验收阶段改产品。04完整四人收口仍未通过，最终独立验收、其他矩阵及用户原档精确恢复尚由R统一签字。
