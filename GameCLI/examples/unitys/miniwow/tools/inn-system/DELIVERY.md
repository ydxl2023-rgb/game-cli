# MW-064 完整旅店系统交付

2026-12-10后续布局增量已完成：旅店与医院的不足整排居中及原间距按原作修正，独立10/10、30实际尺寸case通过，见[对齐交付](../consumable-alignment/DELIVERY.md)。本文件完整系统签字保持原候选含义；业务规则未改，旧旅店安全区价遮/Arrow边界未在本增量处理。

**完整旅店独立验收通过：35/35必要判据、功能/原过程与UI动态/代码规范三类签字全部通过，无开放必需缺陷。** MW-064已done，旧MW-022按首章四任务自身定义单独done；数据库于UTC10:33:00.857Z追加原进度/证据收口，保留历史，见[状态收口](TASK-CLOSEOUT.json)。本轮只交付旅店，不代表完整探索、后续系统或章节完成。

## 支持清单与配置边界

|能力|交付行为|
|---|---|
|食物、原料、等级|旅店60017全1～200级、1050条Goods及全部机制类型；原顺序、多档配方、RoundToInt等级价格、Time−CutCdSec减时、容量与恢复，0秒不强设1秒。完整列表、详情、库存、地区条件文案。|
|手动与自动生产|手动1原料→1成品即提交经济，后续0.5秒飞料/3秒表现；实际产物分别计数。自动按原配方顺序逐种补10，每3秒1批1:1，缺料暂停补料继续、关页继续、开关/工作所有权持久化，退出不追产，并发提交复核库存和目标。|
|逐英雄真实服务|真实探索耗能→回城→RestWaitPoint→占名额→RestPoint到达复核→本人支付、食物、收入和deadline同事务→恢复→原隐藏/出店反馈→再次探索。原容量3有真实消费者；满员/缺货/本人不足等待，释放/补货唤醒。|
|身份、单位、生命周期|本人头像/身体/倒计时/反馈一致；主energyPercent/100，非主唯一dispatch.stamina/capacity，付款未到店不发生。普通关页保留已付费服务；卸载/重登按原deadline完成，无重收费或重建dispatch补满。|
|仲裁、收入与任务|探索/治疗/集结/购装/税沿现有实际所有权；取消旧旅店路线先清理再安装新动作。柜台0.5秒成交、原动作等待与独立反馈保留。旅店真实收入范围入口、原飞币后领取及唯一收据；按实际产物CumulativeBuildItemTimes，完成点UseCostItem(60017)，通用观察/手领，无任务ID专用完成分支。|

后续相同机制的重复等级/食品/任务由现Excel接口配置；未来地区食材自然来源与地区解锁仍由相应系统交付。高档/资格边界均明确标为夹具，不冒称自然取得；本轮没有批量配置章节或开发完整探索/医院/英雄系统。

本地批准差异：首版手动1:1/提交后3秒表现；51级起六档按原Goods顺序5/5/15/50/80/100%，1～5档保持原尾对齐；自动10份/3秒/退出不追产；非主整数恢复CeilToInt(capacity×percent/100)并封顶，主英雄保持百分比。原服务端算法缺失处不冒称原服事实。

## 正式源码、配置、资源与接口

InnEntity拥有规则/访问/服务调度，InnSystem编排时钟、事件、UI与通用观察；HomeVillage Snapshot/Commit保持库存、个人钱包、收入、行动力和收据的唯一原子所有者。HomeInnRuntime/WorldView只管真实导航、隐藏、出店和独立反馈；Widget/VM/Metadata沿现框架，System不持VM。没有第二套钱包、库存、恢复钟或英雄AI。

- [机制与批准差异](MECHANISMS.md)、[逐英雄恢复/取消/迁移契约](RECOVERY-CONTRACT.md)：供后续探索读取唯一状态和复用接口，不启动下一系统。
- [完整配置交付](configuration/DELIVERY.md)、[138代表消费者增量](configuration/FINAL03-CONSUMER138-DELIVERY.md)：正式Excel先dry/write，再正常e2cs；1～200级及1050条正式导出。新增既有138只补第四旅店消费者，原MaxHeroes6/六槽六标记不变；其他48表/schema不变，语言原文件保留。
- [资源与原生交付](a/DELIVERY-FINAL03.md)、[107项GUID索引](a/RESOURCE-GUID-INDEX-FINAL03.json)：106既有GUID保持，新RawHead138经AssetDatabase导入。原三层Spine、Body/倒计时几何、实际根轴点、完整人物区域与原棕色价格底色保留；响应式差异明确记录。未手写YAML、meta或生成代码。
- [开发检查与工具失败](DEVELOPMENT-REVIEW.md)、[缺陷修复史](DEFECTS.md)：原产品缺陷/无效测试失败与原候选均保留，按影响复验。

旧innRestEndTicks付费档仅在inn结构缺失时迁移，保留原deadline、此前已扣本人币/食物、收入和收据；不退款、重收费或重建dispatch填满。旧global crafts只归历史首产物，不复制给每种食品。自动退出清未提交work与已付费deadline完成分别处理。

## 最终候选与独立证据

final03：`client/Library/GameCLI/InnSystem/final03/manifest.json`，6725文件，SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。相对final02有15变更/13新增/0移除，精确差异在同目录`diff-from-final02.json`。HEAD仍f6a811f6，保留原有路线/任务/规划和其他改动。

已通过的独立主/非主同一合法输入完整链：8次真制作、6餐（125×1/129×2/133×2/138×1），本人钱包、库存、收入、行动力与唯一收据逐笔守恒；138原18本人付17后余1。另有138真实18不足22→战斗gross90/net71/tax19→本人89付22的完整唤醒，非玩家补贴。5/15/50/80/100%实际恢复、主封顶和非主Ceil、零秒、容量any3+1、自动49批+1手动六档各10、重启/卸载/旧档/迟到所有者、竞争、200级列表及2400多人非空Clear/3→2→1→0均有实际或明确声明边界原件。

[最终独立验收](acceptance/FINAL03-ACCEPTANCE-R.md)、[机器签字](acceptance/FINAL03-ACCEPTANCE-R.json)及[完整35机制矩阵](acceptance/FINAL03-MATRIX-R.md)逐判据区分真实业务、detached规则和精确未变证据复用；[独立代码签字](acceptance/FINAL03-CODE-CONVENTIONS-R.md)、各R2/R3动态报告与[独立证据索引](acceptance/FINAL03-INDEPENDENT-EVIDENCE-INDEX.json)保留原始CLI/射线/实体/视频及哈希。当前counter镜头离屏的限制明确保留，原可见飞币仅按实际未变方法、资源和挂点的[独立复用审查](acceptance/FINAL03-COUNTER-VISIBLE-REUSE-R2.md)签署，新Inn边仍用当前实跑。

代码检查209手写源/架构260源通过，10review人工分类；原生127项与开发离线119项通过，地图1507保存对象除六允许字段外语义相同。真实compile成功及后续初始请求取消分别保留；最新三程序集覆盖当前源、独立Play和最终Console0另有原件。源码漂移仍stale559/196，未直接刷新哈希，不冒称全源码逐行审阅。未做Player/Bundle发布。

## 用户原档与结束边界

本次唯一保护`client/Library/GameCLI/InnSystem/20261208-030725Z-current-user-protected`及protection-mirror双副本。最终业务结束后正常停用/持久化并精确恢复：native完整7项名称/类型/值一致，typed3项由native解码逐值相同，双副本byte/hash一致，activeBackup=false。最后恢复UTC10:00:54.9608263Z，独立最终门UTC10:26:27.8562258Z，Stopped/unpaused/无transition、Console0、6725文件无漂移。原件`client/Library/GameCLI/InnSystem/acceptance/final03-final-gates-r02/result.json`。

native canonical SHA `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`，typed源SHA `4c6c2ecb7fcea31cf73979b2d81ce2e936e065fb80513de5f07907b1e6ed015a`。恢复源是本轮当时最新用户保护，不是历史测试检查点。早期保护未早于全部历史Assets写入，实际先后限制在独立报告保留，不虚构保护时间。

[88项开发/CLI索引](FINAL03-INPUT-AND-CLI-INDEX.json)与独立索引指向本机Library原件；视频、用户档和旧DLL/PDB/RSP不冒称Git正式交付。验收阶段未使用computer use、未Git提交/推送/发布/调用原服；验收后用户另行授权本地Git提交，具体包含及忽略范围见[Git交付范围](GIT-DELIVERY.md)。旅店结束后停止，不自动探索下一系统或配置章节。
