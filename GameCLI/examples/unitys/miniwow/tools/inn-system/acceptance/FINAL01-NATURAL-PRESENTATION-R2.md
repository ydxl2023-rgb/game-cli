# final01 自然链独立表现复核（R2）

2026-12-08，独立验收辅助 `/root/inn_media_review`。R2未参与实现，未操作Unity/Play/存档/制作/导表，未使用computer-use，未修改产品或冻结输入。本报告只签下述已观察范围；**完整UI未通过，MW-064/MW-022均不能据此done**。主R继续功能边界及最终矩阵。

候选：`client/Library/GameCLI/InnSystem/final01/manifest.json`，6710文件，SHA256 `1671865a09f472511caaeb8da4b060af0fca8811767179689b19fc8833b10f91`。实际自然scope：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-122712-party-inn-final-natural-main-nonprimary/`，与early01严格分开。合法输入SHA `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`。

## 方法、原始依据与观察边界

已读根/产品AGENTS、产品Skill、旅店计划/验收矩阵、旅店专属acceptance、共享development-rules、development README/AUTHOR-STYLE/SYSTEMS/FRAMEWORK/CONFIGURATION、Core/Entity/Widget/Widget Extension及template-fidelity。源码漂移由R2再运行，仍stale（559文件）；没有刷新baseline，不宣称全库逐行审计。

实际核原 `UIConsumableShopView.AddHero/RemoveHero/OnClickMaterial`、`UIConsumableHero.SetHero/OnUpdate`、`BuildingHero.HandleNotification.HeroStartUseConsumable/HeroFinishUseConsumable`；目标核 UIInn/UIInnDiner/UIInnHero/UIInnItem、VM、HomeInnRuntime、HomeInnWorldView及InnSystem附件/事件、HomeVillageInn事务接口。框架实际核UIWidget.Ref/Bind/Unref/ReleaseBinding、SyncSprite.Sync、VList/SyncScrollRect路径与UISystem.loadingMap、OpenWidget/CloseWidget/TryGetWidget，未凭类型清单代替方法阅读。

复用现`encode_capture.py`按原帧时间编码，只作D3D11垂直翻转；源录制逻辑视口1080×1920，原存储帧及审片副本均720×1280，不冒称原生1080p视频。原帧和时间戳未修改。独立副本位于scope的`media-r2`：

|视频|实际时长|SHA256|
|---|---|---|
|`01-crafting-and-first-paid-service/final01-crafting.mp4`|57.48秒|`5f2db944a09b57cf55a136064d4aa69757ff35bb632a52800495debcf31dbd5a`|
|`02-depletion-return-second-meal/final01-loop.mp4`|44.60秒|`1673b34693e7ecd15440c86cb2ba71cb5fb95efa8b571e5ff82f1bbbb81c21e8`|

按analyze-video quick/ui-motion，两片各先scan两张时间轴聚合图与对应索引，再inspect制作14～23秒、主英雄进店50.5～55.5秒、第二循环回店30～44.6秒，共7张聚合图。仅为判定白块是否真实渲染提取21.019秒一张完整帧；未遍历或导出全片帧。分析图和时间索引已复制到每段`analysis/`，可脱离helper缓存复核。

初始两片同名review.mp4的并行scan发生helper按basename共用缓存冲突；保留工具失败记录，随后仅重命名派生视频、分别唯一目录重新scan。无产品或原始帧变化，不计产品缺陷。Frame capture、trace及CLI采样存在实际间隔；视频时间为近似对应，不从聚合图伪造精确提交毫秒。

## 独立确认的自然过程

`presentation-data-audit-r2.json`独立复核513条trace样本，103.389秒，5个真实访问。每餐首次支付样本本人钱包−17、食物77111−1、旅店收入+17；与实际RestPoint位置/阶段及逐英雄数据互证。完整经济守恒由主R另审，本报告不以观察采样代替事务代码证明。

- 主125及非主129/133均有Dining期间实际英雄Shape不可见样本；完成后模型重新可见。世界路线使用原等待点及RestPoint，视频可见真实走路、入店消失与出店；没有用页面数字代替动作。
- 129/133各有两餐，第二餐来自本轮探索耗尽后自动返回；主125同档真实耗尽后也完成一餐并再次出发。身份、个人付款、恢复及后续dispatch相互对应。
- R03影响项通过：Complete首样本分别为帧247/277/440/655/674，dispatch均已Departing；下一帧实际Moving时同一in2反馈继续推进。五例均观察到Moving时反馈elapsed≥1.5秒，原clip时长1.75秒；前四例还观察到自然清除，最后一例trace结束时推进至1.722秒，不将未捕获的最后清理虚签。源码确认Home清理独立反馈、不会因新访问销毁。
- 页面为真实旅店房间、老板与前景结构，原材料/产品、自动开关及手动安排入口可见；制作进度和鱼原料向老板飞行可见。付费身份Body/倒计时与实际Cells一致，129显示hero_20029、133显示hero_20033、主125显示hero_20025；没有用同一主头像代全部消费者。精确0.5秒/3秒配置与实际轨道由源码和主R时序数据补证，压缩录像只说明可见过程。

以上不涵盖容量3同时重叠消费者、六档/零秒、未来食材、自动生产并发、完整重启/旧档、其他系统竞争或2400/安全区。原三层Spine运行身份/track推进仍由主R实际Geometry/Spine观察与后续录像签收，不能仅凭本片美术外观宣称全部rig已验。

## 已退回开发的表现缺陷

|ID|证据与预期|状态与必要复验|
|---|---|---|
|MEDIA-R2-01|首片inspect14～23的#13=21.019、#14=21.604显示大块不透明白矩形，#15=22.189才显示133的Body；完整帧`analysis/full-frame-000021019ms.png`确认真实渲染且遮住老板/炉景。50.5～55.5的#05=51.773主125新进店重复白块，#06=52.091成为正确Body。trace/Cells在相邻实际捕获帧247对应133Dining、405对应125Dining，Body路径正确，排除身份配置错误。|已退M/A。A只读确认BuildDiner的Image初始sprite=null/enabled=true、SyncSprite异步赋图会先画白Graphic；当前没有本地差异批准。必须在修复候选按冷加载/新消费者/关页重开复验，不以热缓存遮掩，不需重跑未变的自然经济全链。|
|MEDIA-R2-02|原ShopHero.heroIcon为256×273并scale0.6；BuildDiner未沿用0.6，原cdBar宽104而target为root宽146。A已确认是遗漏，无批准的尺度差异；首片新Body明显占据更大房间区域。|已交M/A统一收口。按原组件比例修复后代表多人/高低屏复核，不逐像素抛光。|
|MEDIA-R2-03|原AddHero按Y排序sortingOrder；target随机Y但没有相应深度排序。A已确认遗漏；本自然片未形成3人重叠，不凭静态推断已观察错层。|原过程保真缺口待修/容量scope复验；保留实际VM身份的删除/重绑契约，不因改变sibling使SyncScrollRect按index误删人物。|

## 代码规范辅助复核

M的code-final01/architecture-final01原始报告为输入；R2再次逐源重算209份style源与260份architecture源SHA，均相同，见`static-report-candidate-check-r2.json`，没有以报告passed替代人工复读。R2未重新启动Unity或声称独立执行编译。

10个自动review逐项实际读取：资源加载null/空返回失败、Actor初始化失败、可选事件Locked/空cell、未来地区输入缺失保持未满足、Home演员安装失败/场景引用不就绪、Task缺奖励接收器均有明确失败语义；不属于只为抛异常的无用判空。GamePlugin的Editor条件分支以真实Editor编译为边界，未验Player/Bundle。UIHome动态单位“万”为未改历史实现，不宣称本次全UI语言迁移。

已审旅店System不持VM；Widget维护VM和展示选择，UI意图携带稳定productId/heroId；列表沿现VList/SyncScrollRect/Metadata；普通关页不结束业务时钟；Home反馈时长不产生经济或行动力提交。visit/deadline/work/receipt分别有跨卸载服务、在线生产并发和防重的当前需求，routeOwner使用真实附件引用，没有多余generation或并行钱包/AI框架。

本辅助规范结论仅覆盖上述文件/调用和10review，供主R整合完整代码规范签字；不冒称逐行审过全部209文件，也不覆盖生成器/第三方或inactive预处理分支。当前UI三缺口仍未关闭，故本报告不给完整原过程/UI通过签字。

原始及分析文件哈希索引：scope的`media-r2/INDEX-R2.json`；后续修复证据另立候选，不回写本次原失败。最终用户原档恢复与35矩阵由主R负责；本报告不持有或恢复任何用户档案。
