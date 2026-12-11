# 铁匠原流程独立验收：候选01

2026-12-07，R独立执行，未修改产品代码/Excel/资产/数据库。**候选01尚不签收**；两条真实交易的导航、时点、账本和清理已通过独立审计，额外成功阻挡弹窗及属性越屏已退M集中修复。未完成项如实保留，旧前六章自然来源报告不改写。

候选manifest：`client/Library/GameCLI/EquipmentPurchase/candidate01/manifest.json`，6373正式文件，SHA256 `6bbb6460902b4a175d4655da4ce641558edaa11fe43e02d1251972639fd2d7b8`。两次执行前后逐文件哈希一致。M提供172运行时代码静态pass、architecture pass、Unity compile success、原生制作ok及Console0；这些API/静态结论不冒充Inspector目视。

## 真实输入和完成位置

来源是本批新保护的当前用户4-4档，`20261207-current-user-protected/typed-after-normal-return.json` SHA256 `4d6970b59c764502f40cf801b8fc9301103560e8d5f1ffe9319ed65cdad5d8bc`。接手首先读实际run status为Stopped并比较完整native7；基础与新观察器均按候选01实际程序集重新编译，未使用旧FollowRoute签名DLL。

源中法杖实例1本来在货架，复用它而未再次制造。139/133原有本人钱包各500072，本轮只签原样来源与本人扣款，不把这笔既有余额重新宣称副本自然收入。两条链之间工具曾被候选额外成功弹窗挡住TaskClick，保留原失败；未重买139，使用同候选实际成交checkpoint原字节SHA256 `184d7c73fb239c5bce0c0d9026d2bd78abd7a88cf5f56b6e121bff824cfd75b1`精确续行，原60434手领→真实制造枪→133购买→60435手领。测试副本最终chapter5/tracked60437，未重跑前六章，未改工单状态。

| 实际链 | 英雄/Actor | 预约/到达/成交frame | 成交时实际arrivedSeconds | 唯一实例与本人账本 |
|---|---|---|---|---|
| 原110004法杖 | 139/10 | 571/692/715 | 0.5024278 | instance1，500072→499959 |
| 原110003枪 | 133/7 | 739/857/881 | 0.5265583 | instance2，500072→499959 |

两者真实不同起点/路线均到原Point_60002，经NavMesh所得端点`(-2.06,35.1613922,26.14)`；原点绑定`(-2.06,35.3,26.14)`未移动。共427/426逐实际帧样本：预约、行走及到达后不足0.5秒经济不变；首次提交精确扣本人113、铁匠待收+113、同一实例移交、sold和任务进度同次更新。实际committed及原2秒等待自然退役，6秒成功反馈owner自然清空，原Play立即Console错误0。时点以真实owner字段为准，未靠外部推Update或镜像计时证明。

完整账本见`CANDIDATE01-RESULT.json`：铁匠待收0→226；两本人各扣113；玩家金币19929→19882，恰为枪制造-67、两任务手领各+10；铜18→6、微光20→15，只有枪制造成本；税条目/余额/领取收据全等；村庄新增手领收据仅60434/60435。没有拿玩家金币代付英雄装备，也没有赠资源。

## 发现与退回

- EP-01，实跑：关闭铁匠页后成交，`BlacksmithSystem.OnPurchaseFinished`额外调用`UIHome.ShowFeedback(SOLD)`弹阻挡确认框。原作OnSellEquipment只驱动世界Power/装备泡；新增必关步骤不符原流程。首run原TaskClick连续未受理的工具失败完整保留。最终候选应保留世界反馈并移除此成功fallback，失败仍明确反馈。
- EP-02，实跑/视频：1080×1920的红色属性反馈向右越界，生命/护甲尾部被裁。Setup保留原n9.x64/Power.x89却把宽扩340/300，原root仍305×80，实际root屏幕x约575.9使右界超1080。analyze-video先scan及索引、再inspect13.2–22.9秒；聚合图#07–#09有疑点后只提17.696秒一完整帧确认。须在原305宽内排完整真实属性并适配高度，不能删值或全局缩放。
- EP-03，M/B原方法复核：自然Returning旧终点仍英雄ReturnX而非原Transfer/speed3。R未执行此参数，不将旧Home返程算来源Transfer通过。
- EP-04，M/B原方法复核：正在Tax的新购物订单应force重进Tax3.5、原0.5时钟归零。候选01未实现此差异，R未签竞争通过。

## 影像与证据

首run `client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-104831-party-equipment-purchase-current-chain`；精确续run `.../20261207-105504-party-equipment-purchase-current-chain`。各保留原始unity.jsonl、完整业务/typed、真实指针before/after、帧JSONL、时间戳GPU帧manifest、原Console及恢复。首run曾出现domain更新的CLI旧token/取消，保留为工具证据；没有重放任何已受理购买。

派生视频只按真实frames.tsv时间戳VFR编码并做观看垂直翻转，逐帧源哈希未变。139视频356帧/22.9829559秒，SHA256 `269693957001d98b094820f18ffe864d230f1351f416c230359ac8848e09c42f`；133视频351帧/22.930748秒，SHA256 `a5095ee4440d8093bfd2612c48d646d6aec9ce810921670bb732cc40dfcf6202`。位于`client/Library/GameCLI/EquipmentPurchase/acceptance/media-candidate01-hero139`及`...-hero133`。139的scan/inspect/full-frame证据已复制到其`analysis-preserved`，133全片atlas及txt均读。可见行走前往泡、到柜台飞币/入账、2秒属性→4秒装备泡，但EP-01遮挡及EP-02裁字使完整UI项失败；压缩图不用于伪造精确源码时长。

两次结束均正常Return→Runtime0/Login→typed恢复/fingerprint→Stop，完整native7逐值等本批保护源，无活动backup，正式候选无变化。首run异常文件在写入瞬间曾被M看到长度1，关闭后五份均是完整可解析JSON；另存`closed-file-and-tool-failure-diagnostic.json`说明，未覆盖原失败。

## 最终候选尚需完成

按实际修复范围覆盖Returning/Recalling/税抢占、行走及0.5秒窗取消、新A→B隔离、途中与成交后Return/完整重启、余额不足/无路或资源故障、角色服务竞争与自然清理；1080完整表现及2400/安全区真实点击，2160/2340几何。最终至少一件真实UI购买不得再多出成功确认框，完整属性与原2+4反馈都须可见。夹具只用于声明边界，不能替代自然来源；不机械重跑旧六章或已通过经济专项。
