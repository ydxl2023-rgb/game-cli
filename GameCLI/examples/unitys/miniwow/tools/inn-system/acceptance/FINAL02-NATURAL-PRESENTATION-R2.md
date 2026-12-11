# final02 自然链独立表现复核（R2）

2026-12-08，独立辅助验收 `/root/inn_media_review`。未参与实现，未调用Unity/Play/制作/存档恢复，未使用computer-use，未改产品或冻结输入。本报告确认下述已观察范围；heroArea/root pivot及多人深度/列表边界仍需后续候选，**不签完整UI、MW-064或MW-022 done**。

候选 `client/Library/GameCLI/InnSystem/final02/manifest.json`，6712文件，SHA256 `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。scope `client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-132722-party-inn-final-natural-main-nonprimary/`。合法同档输入SHA `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`；只读检查主R的final-natural-scope-result、candidate-after及restoration-summary，记录输入未改、候选未改、当前保护的原生命名空间恢复true；R2没有独自执行或替代主R的逐值恢复签字。

## 方法与原始证据

沿final01已读规范、原方法/目标框架清理路径及共享静态审查，不重复无变更全审。按analyze-video quick/ui-motion，两片分别先scan全部4张时间轴聚合图和索引，再inspect制作10～20秒、冷加载13.5～16.5秒、回城出店34～46.4秒，总7张聚合图；本轮无完整帧提取。分析图及索引从helper缓存复制到本scope每段`analysis/`，可独立复查。原始帧未改，只沿既有encode_capture.py按时间戳编码和D3D11垂直翻转。

|审片副本|长度/尺寸|SHA256|
|---|---|---|
|`media-r2/01-crafting/final02-crafting.mp4`|48.36秒，720×1280|`df35297e06f84cc540a2f0fe83ddfcc0f24a75a490c8267b21197cd085c5b876`|
|`media-r2/02-loop/final02-loop.mp4`|46.40秒，720×1280|`af986d8b3186f204cac440e0990744bd78a0a74b5aa3e86c176ccbd30c6d6123`|

实际逻辑视口1080×1920；视频源存储720×1280，不冒称原生1080p。review-video.json保留编码器最初输出名review.mp4，之后只将派生视频改为上表唯一basename以避免helper缓存冲突；scan/inspect、最终哈希索引以改名后路径为准。该说明不是原始视频重录。

## 可签范围

`media-r2/audit-presentation-r2.py`仅离线读取实际trace/Cells并生成`presentation-data-audit-r2.json`。594条trace、95.979秒，5个访问：129/133各两餐、主125一餐。首付费样本帧200/202/439/673/675，每餐本人钱包−17、77111库存−1、旅店收入+17。五例均有Dining时对应Shape不可见样本，完成首样本232/233/461/701/702均已Departing且模型可见。

五例的同一个InnRecoveryIn实例在英雄Moving期间分别推进到1.608/1.684/1.638/1.733/1.709秒，原时长1.75秒，之后均采到该实例自然清除。主125反馈+100，非主129/133反馈+5；主与非主单位未混用。说明出店反馈不再阻挡实际再次出发，也未因开始移动立即取消。采样不声称捕获精确结束毫秒。

MEDIA-R2-01在本轮首次冷加载129/133范围复验通过：制作片约14.4秒129首次显示正确蓝Body，约14.8秒133显示正确绿Body，无final01不透明白块；两者并存，倒计时独立，然后分别消失。原始Cells帧229对应129=`hero_20029_body`、133=`hero_20033_body`，progress分别0.9275/0.8468；下一次Cells帧233已没有Diners。视频显示较小原比例人物/独立短条，没有用同一主形象替代消费者。主125本轮用餐发生在关页以后，因此不将其签成主英雄页面冷图复验，也不把相近完成的两人样本夸大为完整列表Clear边界测试。

MEDIA-R2-02：实际复读final02作者BuildDiner→Place，Body沿source.heroIcon的256×273、scale0.6，cdBar沿原104×25/x21/y210；镜像只改scale.x符号。作者、UIInnDiner及source-ui三文件SHA均与冻结候选一致。录像与源码相互支持原比例修复；像素精确运行尺寸仍由主R独立原生Geometry检查补证。本轮没有把静态104值虚签为独立测得的运行Geometry。

## 保留问题与复用边界

MEDIA-R2-03实际Y排序修复及按VM引用删除已在`MEDIA-FIX-STATIC-R2.md`独立检查，无新确定源代码缺陷；本自然片没有3消费者重叠、重开或Clear场景，因此本轮不关闭其完整动态范围。

另见`HERO-AREA-R2.md`及`final02/r2-hero-area-source-review.json`：原ShopScene.heroArea与ShopHero根pivot来自原二进制；现final02仍用双百分比缩窄随机区域、根pivot(.5,0)，与原区域及(.5,.11)不等价。M决定保留当前响应式Room内source-driven归一区域的技术适配；后续须正式作者保存、原生几何和多人实跑。该缺口不使已验证付款/出店/冷图修复失效，但在修复复验前不能给完整原过程/UI签字。

本报告不覆盖容量3/六档/零秒/未来食材/自动生产并发/完整重启迁移/其他系统竞争/2400安全区；由主R当前矩阵及后续差异范围签收。完整最终合并候选自然链仍按用户要求由主R运行一次，历史失败和有效未受影响证据均保留。

所有R2衍生文件及所引用原始证据SHA在scope `media-r2/INDEX-R2.json`。R2只写报告和离线分析文件，不持有或恢复用户存档。
