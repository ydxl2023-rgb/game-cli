# final03 两闭段独立功能、过程和媒体复核（R2）

范围：`20261208-161700-party-ix-b3/01-natural`、`02-handoff`，以scope-progress已经passed且候选无漂移为闭段门禁。候选6725文件，manifest SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。不读取当时活动03/04段；未Unity、未computer use、未改产品/运行工具/用户档。

结果：自然主/非主业务链及已付费独立反馈通过本段复核；原INN-R04同帧交接后僵住的功能缺陷在本候选中关闭。两人旅店身体加载与价格原色在实际1920视口可见正确。三人深度/Clear、安全区及2400尚不由这两段签署，继续归对应后续闭段。整系统不据此done。

## 原始证据及方法

四份已停止录制原manifest共1431文件逐文件大小/SHA核对通过，实际视频帧分别503、397、322、197，共1419帧。仅在R2目录制作按真实frames.tsv时序、vflip校正的审阅MP4，原帧未修改。依analyze-video先4scan读6时间轴聚合图及时间索引，再代表inspect自然11.5–19.2秒、交接17–24.96秒，共8聚合图。自然13.022秒因价格对比度、16.573秒因实际身体/条完整性，各取一完整帧；未提取其他帧。

审阅输入、图/索引和审账原件索引：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-161700-party-ix-b3/media-r2/CLOSED01-02-INDEX-R2.json`，SHA256 `18bd74e9e2151e72f5458d635d135dd128aee50fa2fc039a848b485991c9fb36`。

独立计算脚本`audit-closed01-02.py`与`closed01-02-data-audit-r2.json`均位于该media-r2。不是只接受runner的passed，也没有重新执行产品行为。R另交的independent-final-supported-natural-ledger作为互证，R2直接重算了原trace。

## 功能与真实状态

自然段820样本/95.1264498秒，源是原未改合法337-60756自然检查点，actual input guard及provenance保留。trace SHA `d9f5864735f8019af34333e02640ffd9edb4d3b36d4b46128ab72381a58cf580`。8次真实1鱼→1成品，6餐完成：125一次、129两次、133两次、138一次。结束鱼46/成品2；138由18支付17剩1，没有由玩家或他人代付。

六次各自付款均在真实RestPoint(-19.59,35.1613922,-5.33)到达后：本人钱包−17、77111−1、收入+17同样本；每餐deadline恰4秒，原UTC到点后才出现唯一完成收据和恢复。全部经历GoingToWait、GoingToRest、Dining、Leaving、Complete。125恢复100百分比；129/133/138恢复5/5整数。实际探索dispatch有事件执行/序列前进、耗能降为0、回Home、本人恢复及新dispatch再次出发；129/133第二餐之前的完整耗尽过程在同一trace内，不把最初已为0的等候截点冒称刚发生的耗尽。

首次付款frame依次254(129)、261(133)、756(125)、828(138)、1056(133)、1062(129)；对应Complete frame330、331、783、858、1094、1098。Dining中实有Shape隐藏样本；出店Complete已恢复显示并Departing。首次Dining所在投影帧可以尚未隐藏，不将一帧投影滞后误报成未隐藏。

每餐InnRecoveryIn均挂本人TownVisitor/RecruitHero身份，文本125为+100，其余+5。即使后续Actor已经Moving，同一float实例仍持续1.60–1.75秒采样范围并自然消失；最终所有已付费visit Complete、全部float清空才结束trace，没有遗留尾部138或129收据未结。各反馈身份与实际付费、恢复一致。

## 原INN-R04交接修复

这段先真实购买铜矿、制作110002的实例8，再声明隔离的129 Home1/5未付费等候夹具；鱼、所有钱包、食物、收据及seed与实际制作后源一致。该夹具不是自然探索的声明。frame179为原生取消英雄等候射线，before确GoingToWait/Moving，after Complete且未收费；同帧通过已有正常aggregate购装预留，result0/price113。并非同时点击购装UI按钮。

原trace直接证明frame180新柜台owner安装两点导航，末点(-2.06,35.1613922,26.14)，Actor6 Moving、速度11.2；没有被旧旅店清理改成当前位置单点静止。frame203 Actor6真正到同末点Waiting、owner.arrived=true/arrivedSeconds0；此前不收费。frame209在arrivedSeconds0.638394535（首个>=0.5的采样）才committed，本人500087→499974，玩家钱包不变，实例8实际装备于129。该功能缺陷关闭，旧final02失败证据继续保留。

原过程只读数据也保留：frame204–214实际coins活跃，成交时money+113；attributes在209–227显示，等待结束后的equipment反馈228–268仍存在，最后302自然清空visuals/results。交易等待、独立反馈不被一次购买order清理抹掉。

媒体边界：交接视频相机一直停旅店，实际柜台投影坐标在屏外；画面能看到取消/关页及世界活动，不能冒称画面实见柜台飞币和字样。对应原购装未受改动的有效过程媒体可按原范围复用，数据证明本次该身份的真实执行。此处不把offscreen原生节点活跃等同可见UI签字。

## UI动态与代码边界

自然第一视频scan/inspect实际看到原料飞行、库存随提交刷新；129/133真实身体进入、倒计时2s到1s、分别移除，未见白块。完整帧16.573秒两身份身体轮廓、进度条均在Room内，三层原Spine表现保留，正文与原桌台遮挡可见；没有把两人样本扩称三人深度或完整区域随机采样验收。

13.022秒完整帧能清晰读价格17，n30棕底、n33深棕价签与原浅色字体恢复对比，MEDIA-R2-05在本段实际1920视口修复。身体0.6/原bar104源像素与heroArea/pivot的静态/正式保存证据另见FINAL03-STATIC-NATIVE-R2；这两段未采原生sibling/父区域全几何，不足独立关闭三人全排序、2400/安全区、Close/Clear重绑、主英雄冷加载。

代码本次未再修改；R2此前已经签路由退役顺序、颜色作者、wrapper与1507保存对象的静态审阅。实际功能与媒体仅签上述范围，不代替整体代码规范、最终Console、用户原档恢复及其余必需矩阵签字。
