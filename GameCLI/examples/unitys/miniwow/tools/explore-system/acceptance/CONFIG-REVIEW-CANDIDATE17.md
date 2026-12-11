# Candidate17 配置静态子签精确复用

结论：candidate16 的独立配置子签可精确复用到 candidate17。本次独立重算冻结文件和既签依赖，并审查唯一运行时条件对配置的影响；没有重新全表逐列验收，不把实现者审计当独立签字。

审阅者 `/root/code_review16`，2026-12-11（本地日期）。未操作Unity/导表、注册表、用户档或数据库；未改产品、冻结源或16报告，只新增本报告、代码报告和Library审计。

## 身份与精确复用

- manifest17：8100项，SHA256 `81eadb4f9cdeb941d7118f3d086b502c856778980fa45251efabca17cb22425e`；全部live SHA及长度零漂移。34政策当前/冻结/16逻辑源相同。
- manifest16仍为 `fb7e42bce77eb4be9902814644844c26a3d67208388ed451ae618b4b25cb81bf`；16正式配置报告SHA `3adc247c311d33e82738e45557ad367e784d37846c1e9aa833075ee4b0d7b3ff`。13全表工作经14/15/16精确复用的原件链保留。
- 485条消费依赖、9外部源与实际历史原字节副本、212资源内容/meta/GUID全部逐项相同。
- 233项Excel/正式导出/生成Config、6702项Native/材质/Metadata等、114项VM源相对16逐路径零差；各组重叠，不相加当总量。没有配置、资产、绑定增量。

## 本次四项逻辑差

|路径|配置影响|
|---|---|
|UIHomeBuildingEntries.cs|只给旧开场patientWaiting增加原有!built并澄清注释。built仍读原配置BuildingID的Level>0；没有新规则/存档/服务查询或奖励消费者。逆两处替换后全文精确回16SHA。|
|BuildingHeroStateHealingQueue.cs|原只读反编译来源显式纳冻结，SHA `fa8675aabce2e69a96ff7eaabf0fb47fa2df1a548ec8d1090afb127dbf2acf57` 与已有code-index相同；新增来源不等于新增运行时资产或业务。|
|MECHANISMS.md|区分旧global开场泡和正确退场的visit caption，记录原状态提示及必要产品适配，明确新候选待运行复验。|
|freeze_candidate.py|仅加入上述一份研究源。独立移除该行后SHA精确回16；本人未执行冻结。|

实际读取正式VillageSetting[1]：HeroID125、BuildingID60018；HomeOpening[1].PatientBubbleTextID30044→CommonText30044.Context1565044777→Language同原句。没有改文本ID/内容、医院建造/资格、80%/60104例外、价格、库存、HP、收据或deadline。正式visit等待原因与caption由未变Entity/WorldView持有，Widget没有成为服务权威。

## 保持的旧配置子签边界

4stage/20area/19原关卡门槛，193等级/80事件、五品质权重与原duration，223发现中221 Unsupported边界，20怪物/攻击播放，十级圣所10～19容量/10秒免费满实际HP/70001×81加速，号角价格/上限/恢复，旧906/1857文案保真及当前907/1858，原yield21行与批准三材料各1，212资源来源和GUID均按同SHA继续有效。六本源Excel/19表、2505业务记录、19295字段的完整逐列工作发生于13，本轮不冒称重做。

本次没有原生prefab、场景、Sprite、材质、Shader、Metadata或VM修改；新增研究源保持原字节，不构成新服务端规则恢复。静态身份不能签自然关卡/区域获取、高等级实际服务或所有原作业务。

## 证据和未签范围

新证据位于 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate17-r01/`，含8100逐项、485/9/212复用、233/6702/114路径组、精确逆差分及检查源身份。代码/职责/原方法详见同候选代码报告。16报告及旧失败原件保留。

未建提示与真实治疗中提示的实际画面、CLR、移动/经济/恢复、防重与最终合法核心链、用户原档保护及最终精确恢复不由配置子签署；运行验收期间本人未读注册表进行输入比较。本报告不完成MW-066/MW-041，也不改变MW-032历史。
