# final03 完整旅店独立验收逐判据封底

R独立签收：**35项必要判据全部通过；功能、原过程/UI动态、代码规范三类分别通过。MW-064具备done条件。** 该结论只覆盖完整旅店；不代表探索或后续章节完成，不开始下一系统。旧MW-022按自身首章四任务范围另行通过，不替代MW-064。

最终候选final03，6725文件，manifest SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。实现者M/A与独立验收R/R2/R3职责分离，R未改产品代码。逐项原始证据、适配与来源限制如下；条目数量不替代各子判据。

|ID|判据|实际证据|边界|
|---|---|---|---|
|INN-01|正常入口、锁定/未建、真实修复|final03 natural；q1 locked+12guards；final02 first-guide真修复280|锁定/未建负例声明；锁定可正常未付费等待，不要求无visit|
|INN-02|同源主英雄探索耗能回城付费恢复再出发|final03 01-natural / independent-final-supported-natural-ledger.json；R2 FINAL03-NATURAL-HANDOFF|原未改337-60756检查点，未补鱼币能量/未挑seed|
|INN-03|同源非主英雄完整循环|同01-natural，125×1/129×2/133×2/138×1，共6餐/8真制作/820样本|正式138已有本人18，非主唯一dispatch.stamina，不重建补满|
|INN-04|实际耗尽自动服务及手动适配|final03 natural后续129/133真耗尽再服务；first-guide真主60110；partial-wait|首章例外不推广；已有非零手动wait不被被动Explore抢走|
|INN-05|容量3真实占位、第四人满员、释放|172014/01-formal-capacity补测，最大3/138 Full/any3完成后真craft第四份→133完成|声明第四实际owned138初始Home/不足；非FIFO，04原固定身份工具失败保留|
|INN-06|缺食物等待、真实补货唤醒|final02 refill-arrival-race；final03容量补测；q1 actual-health|真实鱼制作；NoFood期间不收费；实际RestPoint到达才消耗|
|INN-07|本人不足与合法收入唤醒|final03 05-formal-poor-income：13818<22，真实battle净71/税19，本人89→67付22|玩家领取85不补贴138；同visit补钱来源为真战斗净收入|
|INN-08|到达前库存/资格/钱包复核、取消/迟到|final02 refill race；q1 actual-health真实到达；12detached arrival-poor/unack；final03 retired-owner|钱包16负例仅detached声明，不赠钱；资格0/100明确夹具，不称自然死亡治疗|
|INN-09|所有权、死亡/确认、满、无native、重复|q1 independent-detached-qualification-guards12；final02 rules/实际cancel|已拥有但无native按原初始满拒绝；临时Group/部署不作为原机制以外额外拒绝资格|
|INN-10|本人支付/食物/收入/状态同Commit|final03 natural逐样本审账；poor-income；50%补测；q2医院分账|未到店不扣费；不由玩家代付|
|INN-11|真实deadline/唯一完成/迟到防重|natural全6餐；paid-unload；legacy-startup；retired-owner；rules重复receipt/arrival|所有paid完成后才结束natural且独立float清空|
|INN-12|多档列表详情库存制作与恢复|final02 recipes11/21/31/41/51；low31/low51；final03 poor80/50%补测|未来等级/原料仅配置夹具；真实5/15/50/80/100恢复类型分别保留|
|INN-13|51+六档修正与1～200|final02配置1050audit/实际runtime1050quote；final03 14-recipes200；06auto六各10|5/5/15/50/80/100为本地批准；不是1050次真meal/自然高等级取得|
|INN-14|RoundToInt等级加价与Time-CutCdSec|1050quote生产运行；实际27/22/17/32/42/1238本人付款与详情|原浮点/round；不基础价预检导致负钱包|
|INN-15|零秒到达付款完成|final02 low51真4次42/5%/0秒至20%并实际出发，1050quote150零秒|不强设1秒；极短阶段以实际账本/receipt而非漏采帧推断|
|INN-16|主百分比/非主原生整数/封顶|low31两餐至30、low51四餐至20；50%实付主60→100实际+40，129原1→4实际+3|非主Ceil容量百分比并封顶为批准规则；无dispatch重建|
|INN-17|手动1:1、实际产物统计、拒绝|natural8craft；recipes各prod；rules缺料/未开放；q1锁定未建|提交即经济完成，0.5飞料/3秒表现不二次扣发|
|INN-18|自动原顺序/目标10/3秒所有权|final03 06：49auto+1manual六各10，R2独立输出均>=deadline，min3.0072s|持久开关/唯一work；没有离线补产|
|INN-19|自动缺料补料、关页重开|final02 auto-refill真实鱼+声明未来料3；final03 06关闭继续|未来材料补料明确fixture，原鱼/钱包未赠改|
|INN-20|自动手动消费交错、关闭取消未提交|final03 06两餐并行库存守恒；final02 auto-refill；rules目标9→10复核/关闭work|操作基于现库存/目标；无重复/负库存/超过10继续auto|
|INN-21|退出/重启/独立卸载自动不追产|final03 07 Login前已挂trace，旧deadline超145秒后新work与首新deadline；卸载无产再附加|开关true但工作清理；不把迟读正常在线批误判离线追产|
|INN-22|普通关页不取消paid、重开真实身份|natural关页继续；172014/02-three-diners同帧非空Clear/重开当时Dining匹配|不要求重开旧3人仍未到期；原08窗口误断言失败保留|
|INN-23|paid返回Login/完整StopPlay/独立卸载|first-guide原paid档；final03 09 startup/11paid-unload|原deadline/本人币食物收入不重扣；不依赖开页|
|INN-24|旧innRestEndTicks迁移|first-guide实际付款后仅序列化旧schema；final03 09同步town-ready捕原RestPoint出生|保原deadline/已扣经济；paidGold0避免重播，legacyreceipt唯一，不退款补满|
|INN-25|医院/探索召回/税/购装/集结仲裁|final03 02handoff/03actualExit/12competition/13gather；q2医院；精确旧召回依赖|普通服务优先；明确聚合并发预约不是自然购装UI，原物理召回/可见飞币按未变依赖复用|
|INN-26|收入原领取与重复防重|final02 income-repeat85真原范围/飞币；final03 poor/health另领取账本|玩家/本人/收入/税/材料分账；collectionReceipt原额唯一|
|INN-27|原四任务与通用参数完成点|first-guide60107→60110真修/买鱼/制作/主选择/付费/手领→60111；InnSystem.ReportProgress实际源|产物分开CumulativeBuildItemTimes；UseCostItem60017只完成餐次；无taskID特判或直接完成|
|INN-28|真实Wait/Rest/隐藏/出店/再出发|natural逐样本与R2视频；09同步RestPoint出生；03Exit真多点到达|原出店warp偏移与独立in2不阻挡下一动作，float自然清空|
|INN-29|多人真实身份/身体/倒计时/深度/释放|final03自然1920；原08三人2400+补测131同帧native3/2/1/0，非空Clear|原完整heroArea/pivot.11/Body.6/bar156×37.5三层Spine，Y排序/VM身份删除|
|INN-30|1920/2400/安全区真实点击、中间几何|final02 UI1920/2400full/safe射线与2160/2340geometry；final03自然1920+多人2400|旧单RT720×1280视频不证明2400比例，原生PNG/geometry和当前720×1600补证分别界定|
|INN-31|分段录制与scan/inspect互证|R2全主14及容量/多人/可见柜台最终报告索引；R3资格/医院/50最终报告和1810原文件索引|所有原manifest/file SHA，疑点先scan时间索引再inspect，不以offscreen节点冒称可见counter|
|INN-32|当前代码/架构/编译/Console/人工规范|FINAL03-CODE-CONVENTIONS-R.md；final03-verify-current-source-report；final03-final-gates-r|209源code/260architecture源SHA当前一致；实际compile成功/取消失败分记，动态/生成静态外事项另验|
|INN-33|购装.5成交/动作wait/独立反馈及受影响边界|current02/12真实到counter/.5/清反馈；R2原未变可见过程依赖，q2医院/03Exit|当前counter相机离屏限制明确；不以旧片签新绿色品质/新Inn守卫|
|INN-34|最新用户完整原生+typed精确恢复|50 finally UTC10:00:54.9608263Z；最终只读门r02 UTC10:26:27.8562258Z，native7/typed3精确、Stopped/unpaused/Console0|双副本byte/hash一致；native7名称/类型/值与typed3解码逐值一致；activeBackupfalse/Stopped-unpaused/Console0|
|INN-35|最终候选/交付接口/三类签字/单系统结束|FINAL03-ACCEPTANCE-R.json/.md、R2容量多人/可见柜台、R3资格医院50、最终用户原档门全部通过|MW064完旅店；MW022分立四任务；不开展探索/章节/Git提交推送发布/原服|

MW-022自身60107～60110四任务单独通过：实际修复280、买鱼、制作、首次主英雄实际选择/本人付17、截止完成与通用观察、真实手领至60111。final02首章证据的11个实际业务/任务/配置源与final03逐文件SHA精确一致，当前自然链/同步旧paid启动/世界修复另验；原RestPoint出生、付款/旧deadline/收入/收据不重扣已补足。它不代表完整MW-064或后续探索/章节。

原失败保留：04固定身份/FIFO假设、08串行时窗、q1底层Close与缺药混淆均由最小必要差异补证，不改原scope passed=false。R04是真实产品旧路线覆盖新购装路线，开发修复后当前02/03独立复验；R01出生/出店、R02有限所有权、R03独立float和立即下一动作均已关闭。

最终用户档只来自本次唯一20261208-030725Z保护及mirror。50最后finally UTC10:00:54.9608263Z恢复；R02最终只读门UTC10:26:27.8562258Z仍native7名称/类型/值、typed3解码逐值精确，双副本byte/hash一致，activeBackup=false、Stopped/unpaused、Console0，6725哈希不变。canonical SHA `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`；typed原件SHA `4c6c2ecb7fcea31cf73979b2d81ce2e936e065fb80513de5f07907b1e6ed015a`。未用历史测试checkpoint覆盖新进度。

源码漂移仍stale559/196，相关实际方法/目标重载和清理已审，未刷新baseline掩盖变化。实际编译、静态检查、原生作者、动态范围分别记录，取消的初始compile请求仍是失败；Library旧DLL/PDB/RSP/observer不是正式源码交付。未来地区/高等级声明夹具不冒称自然取得，旧在屏柜台只按精确未变方法/资源/挂点复用，不代签新Inn守卫或新绿色品质。

完整结论见[独立报告](FINAL03-ACCEPTANCE-R.md)、[机器判据](FINAL03-MATRIX-R.json)与[原始证据索引](FINAL03-INDEPENDENT-EVIDENCE-INDEX.json)。原计划矩阵/阶段性0/35及后续限定进度完整保存在[MATRIX历史](MATRIX-HISTORY-BEFORE-FINAL03-CLOSEOUT.md)。
