# final02 取消与单份补货竞争独立复核（R2）

2026-12-08，`/root/inn_media_review`。只读复核主R封闭scope的原生指针、原始CLI、录像、实体与逐英雄账本；未参与实现、未调用Unity/Play/制作/存档、未使用computer-use，未改产品或输入。**只签本报告两个范围，不代签完整矩阵、其他系统理论竞态或整系统done。**

候选为final02，`client/Library/GameCLI/InnSystem/final02/manifest.json` SHA256 `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。batch为 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-140233-party-inn-final-independent-matrix-batch/`；仅读取`01-cancel-going`和`02-refill-arrival-race`，未读取活跃04的业务文件。两者使用同一声明边界夹具partial-home-manual-unpaid-wait，SHA `89415955d5d2a6377cc2f8bfb96b641f609cb3a6d6bf58460b7fe3d278a0351d`；不会冒称自然获得的低行动力前史。

## 封闭、媒体与方法

两scope均有passedScope结果、成功EndTrace及MiniwowBattleVisualCapture.End CLI；原始录制done存在，返回帧数140/214与frames.tsv一致。R2重算原始manifest全部143/217文件的大小及SHA，均匹配；再次确认trace SHA与分析开始一致。原始未修改。

沿既有encode_capture.py按实际时间戳编码、仅D3D11垂直翻转为审片副本，逻辑视口1080×1920、原帧/视频720×1280。派生review.mp4只改为唯一文件名后scan；review-video.json仍保存编码初始输出名，索引以最终文件名绑定：

|scope/视频|长度|SHA256|
|---|---|---|
|`01-cancel-going/media-r2/final02-cancel-going.mp4`|21.36秒|`9541f2d555f065171467a97ace1a741000dccc5d20f87eeb97cd308041d465a6`|
|`02-refill-arrival-race/media-r2/final02-refill-race.mp4`|27.04秒|`02adffc31046f8010241deb96ee68dfa8c06ce684e4e7cbc9afda1185e198a44`|

按analyze-video quick/ui-motion，两片先scan并看各1张全片聚合图与索引，再inspect取消9.5～14.2秒、关页后14.2～21.36秒、补货用餐19～27.04秒，共5张聚合图、0完整帧。所有聚合图及时间索引复制到对应scope的media-r2/analysis。没有复用其他run或候选的动态结论。

## 行走中原生取消：本范围通过

140条trace/21.324秒。实际`ClickHero(129,HeroCancelClick)`原生射线点(787.5,1137.5)命中HeroCancelClick，accepted=true，frame188。指针前129为GoingToWait/NoFood，Home actor=Moving，walk animation且有实际位置；CaptureRouteNotification对应同一visit `declared-manual-partial-home-wait-129`。不是先到达等候后再用页面数字代替行走中取消。

指针后同visit为Complete；本人129钱包始终500087，库存77111始终0，餐次始终3，所有在途visit的paidGold均0，未产生付费餐。frame189 dispatch已Departing，沿真实Home行走后frame248 dispatch phase2=Moving；保留其1/5行动力，没有新建dispatch填5掩盖断链。133独立继续NoFood等候，未被误取消。

画面约10.1秒出现真实英雄选择页，约12.5秒取消后条目改变，约13.7秒关页回世界；随后有Home角色路线位移、最终对应出发点Shape停用，和实际dispatch阶段一致。录像未打开探索地图，因此这里签**实际dispatch Moving与Home路线释放**，不虚签直接地图actor渲染或Executing阶段。主R可据实际实体数据复用此范围，不需要将画面小字当成经济凭据。

本例不能证明税/购装在理论同帧清理时所有迟到通知均安全，也不关闭那些专门的风险项；它仅证明这一原生取消→真实路线完成→实际探索Moving的执行结果。

## 单份真实补货与到达复核：本范围通过

214条trace/27.031秒。实际frame195两位129/133都为Waiting/NoFood；before craft frame257仍在真实等待点、库存0，钱包129=500087/133=500031、原料48、crafts3/meals3/revenue0。录制开头历史收入51在靠近柜台时正常领取为0，单份制作/新餐收入从领取后的before比较，未将历史领取误算新餐亏损。

原生材料条目ClickRecipe(77111,true) accepted=true。frame258即时实际经济提交原料48→47、成品0→1、crafts3→4；制作表现继续播放。frame259**两人**已GoingToRest，但库存仍1、两人钱包未变。说明唤醒与获得路线不提前扣费，也没有只唤醒一人掩盖到达竞争。

frame264仅129到达后Dining：其本人钱包500087→500070、食物1→0、收入0→17，同一访问保存paidGold17。133仍实际走向RestPoint，frame268到达后复核无食物转GoingToWait/NoFood，frame274回Waiting/NoFood；本人133钱包始终500031、行动力0、不生成用餐收据。没有负库存、第二份扣发或玩家代付。

frame300129实际完成，餐次3→4；frame301Complete，行动力1→5、recoveredPower4。最终仅一条新收据`declared-manual-partial-home-wait-129`，distinct paid visit只有这一个，crafts仅+1。实际129用餐Shape隐藏、完成后显示；原生Cells只有hero129的`hero_20029_body`，倒计时4s→3s→2s→1s，progress递增；完成后Diners空。视频约21.6～24.8秒可见同一蓝Body及独立条，约25.3秒消失，无白色占位。

恢复反馈挂RecruitHero129、文本+4；NoFood“该补货了！”实际speech归hero133及其visit，未错给已恢复129。视频可见材料/产品与收入飞行动效，业务trace证明只有一次经济提交，未将3秒表现结束当第二次产出。未从压缩视频声称精确3秒/0.5秒毫秒测量。

Explore在本scope按正常生命周期独立卸载以隔离补货竞争，因此不在这里签再次探索。实际赢家129只是一例，不据此宣称严格FIFO。三人容量/全列表清理/六档/零秒/安全区/heroArea修复仍各自独立验收。

## 原始与复算索引

batch的`media-r2/audit-two-scopes.py`为R2独立离线复算，输出`two-scope-data-audit-r2.json`，含完整阶段账本、指针/命中、实际Actors、收据及身份反馈。batch的`media-r2/INDEX-R2.json`收录本报告、两scope原始引用与所有R2衍生文件SHA。原档恢复仍由主R在当前保护会话正常收尾逐值签字；R2未读取或覆盖历史备份。
