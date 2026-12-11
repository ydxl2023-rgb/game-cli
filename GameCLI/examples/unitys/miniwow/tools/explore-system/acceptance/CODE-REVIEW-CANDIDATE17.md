# Candidate17 独立静态代码与职责审阅

结论：candidate17 的 C01、C03、C04、C05 静态增量通过，未发现本轮确定的未闭代码规范或职责缺陷。与 candidate16 已签且逐SHA保持的范围合并使用；本报告不签真实CLR、新候选像素/动态、完整合法核心链或最终用户档恢复。D17原失败保留，修后未建/已建两种显示仍由独立R复验。

审阅者 `/root/code_review16`，2026-12-11（本地日期），独立于实现者及Unity操作者。未操作Unity/CLI/Play、窗口、录屏、注册表或数据库；未修改产品、候选、规则和既有报告，仅新增本报告、配置报告及专属Library审计。

## 候选身份与精确增量

- manifest17：8100项，SHA256 `81eadb4f9cdeb941d7118f3d086b502c856778980fa45251efabca17cb22425e`。本人独立重算全部live长度与SHA，零漂移；34政策当前源/冻结文本/16逻辑源相同。
- manifest16仍为 `fb7e42bce77eb4be9902814644844c26a3d67208388ed451ae618b4b25cb81bf`。逻辑差恰四项：唯一运行时源 `UIHomeBuildingEntries.cs`；新增显式冻结原 `BuildingHeroStateHealingQueue.cs`；MECHANISMS；freeze_candidate.py。没有移除，不把政策快照目录迁移当成业务变化。
- 当前Widget SHA `0166400a8a280c79b03108d25c97e70aa815726120709cb7cea2e61108e011de`。独立逆替换新增`!built &&`与字段注释后，整个文件精确回到16字节及SHA `481220764517f825addc28e579774384504734f8c561cf5d9f01bfea21ca349e`；开发前快照同SHA。净增24字节，除此没有隐藏方法/成员/判断改动。
- 原冻结工具只新增一个研究源输入。独立删除该唯一行后SHA精确回到16的 `ad61d08131dbcc40f102b177bffa4652258f60964525c524083d604e3df4a08b`；本人未执行冻结工具。新增研究源SHA `fa8675aabce2e69a96ff7eaabf0fb47fa2df1a548ec8d1090afb127dbf2acf57` 与既有反编译code-index相符，不是新增产品资产。
- 已签93份手写范围中仅此Widget改变，其余92份逐SHA复用；本轮读完整当前Widget、精确差分及相关原方法/调用方，不声称重新全文审查93份。16正式代码/配置报告SHA分别保持 `39c56bc7e96285126ee64166a98132eca7cf9b7d6e8e5b2670f7ba0adf460545`、`3adc247c311d33e82738e45557ad367e784d37846c1e9aa833075ee4b0d7b3ff`。

## C01：最终检查与人工规范

|原件（opening-patient-repair17-development01）|独立核对|
|---|---|
|code.json|passed；273源、44774行、5295成员均有文档；所有source SHA同当前/17。policy `oathx-code/13`及规则SHA `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b` 同当前规则表。|
|architecture.json|passed；327源、13系统；所有source SHA同当前/17，issues空。|
|compile.json|实际原件已completed、waited=true、isCompiling=false，UTC `2026-12-10T19:14:45.6850474Z`；不是仅引用先前running状态，也不由此签实际CLR。|
|console-error.json|UTC `19:15:23.5847921Z`，error总数0；仅该时刻原件。|
|editor-after-compile.json|UTC `19:15:23.6633513Z`，Stopped、unpaused、无Playmode transition；不推定后续R运行状态。|

code/architecture原件SHA分别为 `a8259d8404577d9e64b9b351bf70e707ed6cba714b4a1f8a883313b97815b6ef`、`a353c541ec186a1d50ddea76fd1403dd311f863212d3a205135fce3008b82b24`。原件副本保存在新审计目录。16及以前无效/失败工具轮仍保留，没有重新标为通过。

10条人工reviewRequired与16逐对象相同，所涉源码SHA未变，沿16及08逐项判断：配置失败出口、Editor/Player分支、Actor外部初始化、空随机事件/格、缺解锁条件、Invalid/Unsupported消费者、角色集合/场景初始化、缺奖励接收者均有已签语义。本次不消提示也不称零提示。仍保留默认预处理、反射/接口/动态调用等自动检查边界；273源规则扫描不冒称全Editor完整风格覆盖。

唯一条件和英文注释符合命名、字段私有、成员顺序、空行与120列。没有新字段、VM绑定、事件、getter/包装、catch或状态层；业务规则未移入Widget，Widget只投影已有建造事实控制原提示显隐。

## C03/C04：D17来源与显示所有权

实读独立D17 `defect.json`及其原始 `actual-stable-speech-diagnostic-raw-copy.json`，二者SHA/路径相符。原raw SHA `b8b71daf6082a3dc30b5962244eb9288f54911804fd9c71b44442107366b0d8f`。其read-only同callback first/last均frame421、sameActualReferences、wholeSaved/threeTyped不变：125真实未到期Healing访次 `47c39c6a5e3e45558091b3d9082173ad`，其精确visit caption inactive/blank；匹配句子的活动Text实际位于另一个 `UIHomeBuildingEntries/PatientBubble/PatientText`，不是该visit caption。没有把global零绑定来源伪归为一个visit-owned组件，也不由诊断raw冒签修后像素。

旧Widget条件只看初招完成、主英雄存活且未满血，因此建成医院后仍可能显示“需要进医院”的旧开场泡。当前在既有条件前使用已经计算的 `!built`，注释准确改为开场修复所需；医院未建时布尔表达式与旧条件等价，建成后该旧泡恒不显示。`built`原已由同一配置BuildingID的Level>0取得，正式VillageSetting[1]的ID是60018，未另加visit查询或保存真值。

实际读 `HospitalEntity.Execute/Request/Advance/IsServing`：自动Request原就只在built且available时启动；原≤80%与firstTreatment仅主英雄例外、实际paid deadline/HP/收据均未修改。正式 `HomeHospitalWorldView.Present` 独立按精确visit身份保存视觉，只在Waiting且有waitReason时启用caption，其他phase关闭。等待Locked/Full/NoMedicine/NoGold/Busy仍由实体原因和既有WaitText投影。本次让开场修复泡与正式访次提示分工，不在视图推断或控制治疗业务。

`HomeSystem.OnVillageChanged → RefreshVillage → entry.Invalidate(village,tasks)` 以及打开回调后的同一路径维持原强类型实体刷新；`LateUpdate`继续使用原patientWaiting、map/facility覆盖及场景挂点，非新显示框架。没有改60104、服务价格/药效/资格、钱包、库存、截止、恢复单位、配置或资源绑定。

## C05静态：原方法与必要产品差异

实读原 `BuildingHeroStateHealingQueue` 全文：OnEnter在`!buildingData.IsUnlock()`时说同句；容量满/缺药/缺个人钱各有另句；可进入Healing时DisableChatCom，OnBreak/OnExit同样关闭。原机制是提示由当前队列状态拥有，进入实际治疗即退旧提示，不是任何未满血都持续显示。

产品必要差异是保留已经存在的开场Widget修复泡，以已建造事实结束其职责；正式队列/治疗caption继续由既有WorldView表达。原IsUnlock和产品built并非相同API，本报告不将二者偷换成完全同一条件。正式配置读取仍是HomeOpening[1].PatientBubbleTextID30044→CommonText30044→Language1565044777的同句，未把文案硬编码进新增代码。

实际核目标 `UIWidget.Ref/Bind`与当前强类型Invalidate调用；没有签名/Binding/Metadata更改，因此无需重建Metadata。reference的Entity/System/Widget职责和现有生命周期机制保持，未复制原Proxy/FairyGUI。本人再次只读执行源码漂移：stale，559项/196 changed，未刷新基线；相关实际方法已读，原source-index一致只证明身份，不替代阅读。

## 新证据与未签范围

新目录 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate17-r01/` 保存audit/summary、精确diff、实际阅读索引、原始缺陷同callback摘录、check-originals、漂移stdout/stderr和复现审计脚本。16既有签字及D17原失败未改。

本静态签不意味着修后实际UI已经通过。独立R仍须在17核未建开场提示保留、已建真实治疗时旧泡不显示且正式visit提示生命周期正确，并按影响核同frame存档无变。真实CLR、动态/像素、最终合法完整链、用户档保护及精确恢复由对应独立运行证据签署；本报告不完成MW-066/MW-041，也不改变MW-032历史。
