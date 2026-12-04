# 本批集成记录

M 为共享存档、配置、资源及Unity唯一集成者；无Git提交、推送或发布。

## S2

- 从A/B隔离worktree取最小diff，新增文件先校验交付SHA，再同步；主共享HomeVillage/HeroCollection由M按机制语义合并。
- 沿用目标HomeVillage.Snapshot→规则校验/修改隔离候选→Commit：先PlayerPrefs完整JSON与Save，再更新建筑/英雄投影。参考development ShopEntity.ConfirmPurchase先复核选择、库存、余额、溢出后提交；原HeroProxy.RequestCallHero只发useDiamond/multipleCall、成功ack先记录结果再显示。产品必要差异是离线结果和收据在本地原子提交。
- M增每额外英雄金币，只在真实新拥有或旧档缺字段时初始化；Restore每次从已提交钱包更新同一HeroEntity，不按配置补满。保留primary旧字段及存档键。招募调用新增事务身份重载，旧三参数入口仍明确产生一次新操作；结果确认匹配pending身份。
- 后续招募使用用户批准本地三候选权重/转换规则；结果肖像、职业、碎片数和图标按实际结果，而非固定139。保持原页面分区/原Calling和生命周期。UnityCLI Metadata预览26/26字段，无issue。
- 业务值写入源表均用UnityCLI excel dry-run后正式set/insert，原始JSONL存Library。已安装Excel接口无法定位不存在的列，源码已核BuildTable/ResolveField；新增列标题/类型使用暂存工作簿结构扩展，逐个既有单元格值不变断言与前后哈希留存，随后业务值仍全走UnityCLI。不将该结构扩展称为CLI原生加列能力。
- 导表沿用tools/town/export-scene-config.ps1→现e2cs→正式检查→复制生成物。首次环境仅系统.NET10，使用已安装D:/sv_client/Tools/dotnet8并仅本进程DOTNET_ROOT/PATH后成功。没有手改生成C#/bytes。
- 校验目标CommonText.Get实际仅int；修复A/B新增多参误用为string.Format(CommonText.Get(id),args)，保留已有语言查表机制。compile请求完成不等于无错，每次另读Console。
- 首轮完整code检查发现M新增internal方法位置和B初始化分组空行问题，已修；code-s2-03 passed，policy oathx-code/10，SHA256 7e6d5aa9c2bbc590fb9c3c1859008f72661a9144e8069b3f77dec3efec409d51。architecture-s2-01 passed，静态覆盖限制保留原报告，未称动态行为已证明。
- 图标先复用本地已导出精确FGUI对象，无下载/重提取。RESOURCE-MAP-recruit记录sourceId、parentAssetId、package/itemId、源hash和Unity GUID。资源目录SQLite缺失，但原PNG/对象JSON存在；没有据检索脚本报错推断原资源不存在。

当前059尚待R独立运行。062业务已同步但原英雄交易行UI仍补齐中，不能宣称U1/UI已通过。063仍未正式实施。

## S2 装备候选冻结

059已由R独立签收6/6并done。062已集成真实选定英雄、独立个人钱包、实例交易/替换、唯一归属派生属性和原ShopHeroDeal纵向列表；31源对象到Unity GUID映射已核。原FGUI根pivot/列表整数居中及固定文本wrap已按源字节修复，未用截图试偏移。最新M业务smoke `development/20261204-124627-equipment` 两人真实制作/交易/属性通过，业务及Stop Console0，S0原档恢复哈希一致；专项前置仍为声明夹具，不替代最终自然入口。

code-s2-equipment-03 passed；architecture-s2-equipment-02 passed，保留静态覆盖限制。`s2-equipment-candidate-01/manifest.json`冻结后移交R独占；M暂停Assets/config写入、导入、生成与Play，A/B仅离线。MW-062尚未独立签收，MW-063仍不实施。

D062-UI01按R缺陷回路修复：原Common/ItemTier底图精确复用Common/Icons/shop_title_1及其GUID；恢复原69×42/69×37逻辑尺寸、继承.75缩放、原字体/粗体/描边与“{0}级”格式（文案先源表导出）。不改五配方经济/归属/事务。source字段Level仅在当前五首级均等于原Tier1的范围复用，不推广到其他阶装备。v7增量与源证据见B/D062-UI01-fix-v7。M实际画面10级完整可见，两人交易smoke及业务/Stop Console0、原档恢复通过；candidate02差异由diff-candidates输出逐文件SHA，交R按影响复验。候选02期间M再次停止所有Assets/config写入及Unity操作。

## S3

R已签收候选02装备工单，059/062数据库done，063正式in_progress。M完成060和39行部署容量源表合并/导出、B9个代码SHA规范化内容等价集成、shared多奖励与actual granted清单原子结算、所有成员assembly归属验证。060 style-v8仅格式/注释差异，code-s3-battle-02与architecture-s3-battle-01通过。原生装配两轮写前/路径问题已完整记录并回B：旧英雄实际Town目录、raw UIBattlePassage非View消费者；v9/v11分别改精确Town复用与实际UIFight.passage。新增SourceBattleParticle用实际7程序，待真实验证。

A运行时v2已合3既有最小patch+6新文件；M单写null部署字段/三个事务wrapper/HomeHeroes转发后return。已取消101002assembly-only，新Gather消费真实成员与062属性。编译/Console0；全code当前仅A六个expression-body filter待v4修，完整原生部署UI尚未装，不宣称多人/101002/UI通过。用户原档仍保持保护，M尚未开启本阶段Play。

## S4 冻结与 S5 独立移交

上述S3条目是当时状态。随后A v4修六筛选表达式、v5修Unity fake-null、v6保留原分数格尺寸、v7在Fancy组件前初始化Viewport/Scroller并禁Snap；M补启动前MetadataSyncFactory注册两项Fancy同步器。真实402入口失败及修复证据保留，未重建最小页。A v8按原ForceGather/OnBreak及现FightRuntime接管机制区分被动派遣与显式旅程，保留其他资格门禁。

B v13只规范原生粒子审计中已证实的序列化表达差异，原v12失败报告保留；实际native-battle-audit.json通过36材质/37采样/19play/六Town模型/15槽位，ShaderUtil无消息，不等于运行UI签收。B v14按原CommonItem归属修奖励卡；M先预览UIFight GUID d898d1567ff28f34db8c35e494ff9be1内两个本批误生成节点的GlobalObjectId，再仅修奖励区、执行定向audit，不重跑全页面/Shader/资源生成。顶部临时Scroll保留自然生命周期。

M真实连续联调 `client/Library/GameCLI/MultiPartyBattle/development/20261204-153409-party`：原字节保留的自然60321检查点，无改玩法字段；真实402入口、139卡点击形成2/1/1，关闭重开保持，真实选101002/集结/出发/三路完整战斗，实际完成后首通81001×3及70008×100，回城及完整Stop/Play保持名单和同一attempt。actual battle-four.png可见同路两模型；victory-reward-audit.json逐卡实际sprite/数量/拥有层级ok，3秒后Scroll inactive。地图入口使用明确Open系统边界，因此本运行仅M集成自检，不能替代R最终自然I01。

此前 `150425-party` 与 `153115-party` 的业务成功/观察器或域重载失败原始日志不删除、不计完整通过；最终已修观察器Vector2自引用为标量DTO，域切换只对幂等SetResolution作有记录的有限重试。`153409-party` result passed，业务/停止后Console0；原档保护复核SHA256 `4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`。

最终code-s4-joint-07 passed，architecture-s4-joint-03 passed；后者之后仅观察器Graphics DTO改标量，不改系统依赖。最初未带.NET8的检查失败原输出保留；正确检查进程单独使用本地.NET8，没有改变UnityCLI.NET10运行环境。development源索引仍stale559，未刷新基线掩盖漂移。

候选 `s4-party-candidate-01/manifest.json` 共6060文件，SHA256 `e541a2bf68a7e73e1dada81bf5d76000d025985c7ab292273eabdc572e4603b6`；对已签062候选02差异在 `equipment02-to-party01.json`（419新增、35变更、0删除）。060/063数据库review。R独占Unity后M/A/B停止Assets/config写入、导入、生成及Play，只作离线证据整理；必须以独立逐项结果及最终自然链路决定done，当前仍仅059/062累计12/33独立通过。新增用户三份文档已单独纳入未提交基线并保留，见Library内documentation-baseline-addition.json；不提交、推送或发布。

## S5 候选01退修与候选02

R候选01未签收，原始独立结果在acceptance/SUMMARY-PARTY-01.json。真实自然前缀已走普通移动招募127、合法139同路、101002胜利、回城重启与60329真实领取；发现尺寸裁切、任务奖励缺依赖、HUD首人身份配队总HP三缺陷，随后源码/正式配置审查又发现10项文本True被导表为false。旧战斗证据不再按未变规则复用。原材料身份纠正为76001铜锭/76002微光碎片，原商店不存在76002；用户已明确批准原10010最小取得链，详细决策在MATERIAL-SOURCE-DECISION.md。

M已源表→正式导出→最小源码补丁→窄原生迁移完成5项集成，未修改生成C#/YAML、未重建整页、未重导既有Shader/世界模型。具体修复、制作错误保留与M定向运行见FIXES-PARTY-02.md；source字段及三item原显示定义、原图资源/当前GUID均有精确映射。新增UI经验三文档未修改。

候选02共6091文件，SHA256 `c58c2e86d72a57e1deb53449d7728d0a7c5d746e31fca4312723ae4ccc544aa3`；相对01差异31新增/25变更/0删除。M真实尺寸/10010与修后多人战斗/回城/完整重启自检通过，业务/停止Console0、原档一致。060/063重新review。R收到清单及明确独占移交后已编译外部observer并启动--complete自然I01；M/A/B现暂停所有Assets/config写入、导入、生成、Play，只作离线记录，不为文档延迟交接或R实跑。

## S5 候选02集中发现与候选03

R-live本轮完成候选02全部可执行动态，R-video审8段装备+6段技能/故障/中断/旧档动态，R-static并行核频率与兼容证据。候选02封证31/33通过，I05装备UI失败、I06待收口；新增10010七项全过。三项装备UI集中在DEFECTS-PARTY-02.md：完整交易文案越框、交易态误示制造材料且隐藏买家钱包、列表/卡片重复偏移导致第五配方点击屏外。原始失败与工具前置错误都保留。

B在原隔离区一次准备12文件最小包，M接回明确租约后统一合入、窄原生保存三个现prefab、正式生成14字段Metadata；不改源表/配置/资源/经济/战斗/存档，不重建页面。原生工具误把运行时添加的主Widget当成资产必需组件，首次Catalog保存前被拒绝；M读实际UISystem.CreateWidget后只纠正名称+Metadata守卫，独立R-static复核。Inspector选择重绘无Save，Console0。完整记录见FIXES-PARTY-03.md和Library/integration-equipment-batch-03。

候选03共6095文件，SHA256 `6b0851df76e4396651c63eb0fd68bc14b1207b6a72519447fd50984d8de31f85`；相对02新增4、变更8、删除0。代码/架构最终03报告passed；M205914仅真实交易集成自检通过，不计独立通过。R-static核6095/6095、14字段和原11引用顺序、原资源GUID均正确，原I01/战斗精确差异复用。

R已取得候选03独占并完成五配方实际打造、第五项普通拖拽、两个职业拥有者真实交易、材料/112金币不足拒绝、取消/重开/modal拦截、七组尺寸几何和稳定录片。211611/handoff明确Play停止、Console0、S0原档恢复、6095无漂移并归还M；R-video继续离线连续审片，未全部闭合前不提前签收I05/I06或done。

## S6 最终收口

R-video候选03全部10段复片独立通过，三项UI缺陷逐项关闭；R最终SUMMARY-PARTY-03签收33/33、补充10010七项及U1–U6，failed0/incomplete0。SUMMARY-060/062/063分别完整签收，062旧S2摘要原样保留。M实际核验摘要SHA与record-progress守卫后将062/060/063标done，059仍done；最终数据库--check无缺失/定义漂移/悬空依赖，四工单--get均done，--ready仅记录不启动范围外任务。

M最终只读核6095文件无漂移和S0原档SHA一致；用户并行七份规范文档快照未变，旧异常变化档及S0备份保留，来源未知不伪归因。Unity/录制停止、Console0，HEAD基线不变，未提交、推送或发布。交付支持范围及本地规则/未实施父章见DELIVERY.md。
