# 原生map-identities保护异常：实际根因与离线复核

状态：M保留首轮失败txt/Console、实际未保存UIBattleEntry，RawHead138已经由原生Import创建。A只读实际诊断原始JSON并记录结论，未改产品、未调用Unity或放宽字段。后续M修正实际JSON层级、原生保存与全保存对象核对分别作为新证据。

## 确定根因

`EditorJsonUtility.ToJson(roster)`实际是`{"MonoBehaviour":{...}}`，我的原草稿按扁平对象调用before.Remove(field)/after.Remove(field)，所以六个允许字段一个也没剔到。正常新增身份/品质引用被保护误报。此前对Import跨SerializedObject或instanceID变化的可能性只是假设；实际原始数据不支持以它们为本异常修复原因，不应据此新增生命周期状态或重排逻辑。

M原始结果`client/Library/GameCLI/InnSystem/final03-map01/roster-preservation-diagnostic.json`，SHA256 `fd3db457f11cb41ca7c3e32372ef4814802db04ca0473af63e338de0df8e7032`。A用不忽略JSON token类型的递归比较独立复核，真正进入MonoBehaviour后：

|字段|前→后|实际增量|
|---|---|---|
|modelIds|3→4|138|
|portraits|3→4|已核footer GUID8a97093dfb94ec44f9cc16d4e69befff|
|rawPortraits|3→4|原生RawHead138 GUIDea795f413a62b5940bda195ee2441ded|
|portraitQualities|3→4|2|
|backings|0→6|原6槽本地引用，在此JSON中都仅instanceID0|
|portraitBackings|0→4|原quality1底框GUID1951bdf...×3；原Epic底框GUID8045218...×1|

六字段中原三身份前缀都完全相同；从实际MonoBehaviour层仅剔**同一六字段**后，所有剩余JSON字段/类型/值差异为空。完整追加值、实际根层级、输入SHA和递归结果见`workspace/map-preservation-diagnostic/CONFIRMED-ROOT-CAUSE.json`。最小纠正是取实际MonoBehaviour对象后剔原六字段，不扩允许集、不忽略任何新字段、不靠重复重试。

`read_diff.py`仅离线读取JSON并输出新报告；它列出token类型差异、数组长度及新增元素，不改变输入，不按instanceID自动归一/豁免。早期RAW-EXACT-DIFF保留，最终CONFIRMED记录完整增量。

## 保护的证据边界

此EditorJsonUtility报告对资产引用可给GUID/fileID，但本地GameObject/Image引用在raw中都是instanceID0，因此即使修正后的JSON guard通过，也不能证明本地引用仍指同一真实节点。不得因guard通过就签“全部引用保全”，也不得因为Raw138已经缓存后第二次不导入就说首载Import问题修复。

本异常未保存prefab的事实由M保留其exact final02 SHA证明，原始失败不回写为通过。M保存成功后仍必须使用已捕获final02基线，对UIBattleEntry全部1507保存对象做逐对象/字段语义比较，仅排除同一六字段；核每个新backings确为对应原Frame Image、旧六槽与六marker、四身份/品质/RawHead GUID、原prefab GUID。A已准备final03-native-check离线读取器与immutable before基线，不能在新保存后重捕before。

目前只证明本次保护异常是JSON层级错误，不能代签Unity编译、成功原生保存、动态消费者、UI或用户存档验收。实际新保存后全1507对象比对结果应另立原始报告。
