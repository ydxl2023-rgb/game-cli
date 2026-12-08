# final02 自动补料、收入防重与代表尺寸独立复核（R2）

2026-12-08，`/root/inn_media_review`。只读封闭batch `20261208-142114-party-inn-final-independent-matrix-batch` 的12-auto-refill、16-income-repeat、17-ui。未调用Unity/制作/存档、未使用computer-use。候选SHA `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。**12与16本功能范围通过；17只确认导航/代表几何，完整UI因MEDIA-R2-04/05未通过。**

## 原始与媒体边界

三scope均已成功结束录制/trace，原始done存在；R2逐文件重算raw-manifest的364/318/306文件size/SHA，均匹配。trace分别299/315/291样本。沿既有encode_capture.py按原时间戳编码、仅D3D11垂直翻转，原始未改；派生唯一basename后scan：

|视频|长度/尺寸|SHA256|
|---|---|---|
|12 `final02-auto-refill.mp4`|33.56秒/720×1280|`416b10a41dde78dafe39e34ab441a97ddc3aa39a212b3924e8c289ef45a48c63`|
|16 `final02-income-repeat.mp4`|52.16秒/720×1280|`be4bc27d17c1f63152cbb3715291798b0a684d275194a5d59eeec3817f8f5b89`|
|17 `final02-ui-sizes.mp4`|46.24秒/720×1280|`946c7aa6a44b815aec6e547124a2e9f6cb9baabe94bae7ca8107169f6bfc9640`|

按analyze-video quick/ui-motion先看6张全片时间轴聚合图/索引，再inspect自动补料20～33.5秒。另把R既有8张原生截图聚合成一张带索引的native-screens-atlas，合计8张聚合图、0视频完整帧提取。不是逐帧遍历，也未复用其他候选录像。

17-ui在同一次录制内改Screen高度，但MiniwowBattleVisualCapture在Begin分配的source/target RenderTexture不重建，全部303原帧仍720×1280；录像在高屏段有顶端裁切，**不能据其签原生2400整屏比例**。R现有1080×1920/2400 full/safe PNG完整，R2核其实际尺寸/SHA并聚合，结合原生Geometry与射线记录签代表尺寸，不将录像裁切误判为产品布局裁切。新heroArea最终候选仍建议设尺寸后分段Begin录制。

## 12：目标、缺料唤醒与手动/自动并发

该scope为声明等级/库存边界，未来77012补料明确fixture=true/naturalSource=false；不冒称未来食材自然取得。R2逐字段核补料前后：只77012+3，本人/所有英雄钱包、鱼77011、其他全部库存、收入/完成餐次/制作数均未改。

初始77111=10，两个真实消费者本人各付22消费后，自动生产以真实鱼补回10；crafts3→5，鱼48→46。缺未来料暂停期间无work、不空扣。frame373声明77012补3；374创建唯一77112自动workId。原生手动ClickRecipe77112在frame380 accepted，当时自动工作仍同一workId与deadline：材料3→2、产品0→1、crafts5→6；不是以关闭自动来回避并发。

后两个自动批次分别到实际deadline后提交，frame414/450产物1→2→3、材料2→1→0，crafts6→7→8；缺料后work清空，无第四次扣发。批次实采间隔约3秒，与3秒在线节拍相符，不从视频伪造精确毫秒。最终77111=10、77112=3，开关关、work=null。视频可见开关、进度和蓝色未来原材料真实飞行，材料/产物图分别更新；不用表现结束当第二经济点。

本scope覆盖缺料→明确未来补料→自动继续、手动与同一自动work并存、首档目标10；完整退出不追产、六档全目标与消费并发需其他专项，不据此全包。

## 16：原收入流程与重复进出防重

隔离正常其他时钟的声明边界，起始真实收入85。沿实际世界移动进入柜台范围领取，库存金币21422→21507、收入85→0，新增collectionReceipt恰好85；之后实际离开再进入，金币21507、收入0、收据完全不变，所有英雄个人钱包均未变。不是玩家钱包与个人钱包混账。

全片聚合图显示实际世界行走、柜台飞币/收入反馈及再次离开返回，与账本互证。该片未为0.5秒成交做单独高频精测，沿现原收入实现/既有有效时序证据复用；不把可见飞币当立即再次成交。此项只签本次实际重复进入无重复领取。

## 17：真实点击、三层原Spine与UI缺口

6份原生Geometry：1080×1920 full/safe、1080×2400 full/safe、1080×2160/2340 full。Upgrade/Rest/Close/Info/Auto代表控件边界都在实际Screen内；四组代表尺寸/安全区的Rest、关闭选择、Auto开关两次、普通关页均保留accepted原生射线和命中。1920与2400原生PNG显示完整页面、列表和选择页，safe偏移实际生效，不用UI投影替代真实点击。

6份Geometry均含实际RoomSpine/Innkeeper/CounterSpine，三者active且未culled、使用原Skeleton资源；录像可见原房间、老板与前景动态。背景Skeleton原bounds超出Room，依现mask裁切，未把其原bounds大于Screen当异常。该scope不含3人重叠原过程。

原生截图发现MEDIA-R2-05：Price浅色字、n33原棕色imageColor丢失导致白底难读。已独立核原包/实际作者/实际prefab，见`MEDIA-05-PRICE-COLOR-R2.md`，M已退开发。另MEDIA-R2-04原区域/rootpivot仍须新候选。因此不因主脚本passedScope而签完整价格可读性或完整UI。

## 索引和恢复

batch `media-r2/audit-auto-income-ui-r2.py`离线复算输出`auto-income-ui-data-audit-r2.json`；`AUTO-INCOME-UI-INDEX-R2.json`绑定三个scope、原生截图、缺陷报告和分析衍生物SHA。12/16/17输入分别SHA `022ce7711bc803c8e358b78e0ac24685df834d6999ea478b4b881ee59441d79d`、`00a36fce1dca9a905ca11876e8665f241e784aa3002060edf95d01270d0ae45d`、`ade3c5b850c07592fa3a72a6fdd26c2edfd608b3c40a333f5709678152585588`。

主R已另提供本批最终finally精确恢复结果UTC07:19:55，R2仅引用其归档恢复记录，不声称亲自操作原档。5个无效scope未当作产品失败或剪片补签；本报告不代签完整矩阵或MW-064 done。
