# MW-064：A final03表现与资源交付

当前final03独立验收中，动态仍等R/R2；本文件是开发侧资源/源码、原生制作及离线结果，不将MW-064标为done，不替代用户原档恢复或完整业务签收。A本次仅新增报告，未调用Unity或改冻结输入；final01/final02报告完整保留。

final03 manifest：6725文件，SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。本次原图颜色、完整heroArea/root pivot、138必要显示身份与品质、原有路线清理顺序修复均由M集中集成；范围止于旅店，没有开启下一系统。

## 实际资源集合

[RESOURCE-GUID-INDEX-FINAL03.json](RESOURCE-GUID-INDEX-FINAL03.json)按真实集合索引**107项**：旧索引100项，加本轮实际受影响引用中的6项既有地图资源及1项新RawHead138。新增列出的既有资源为旧125/129/133三张footer、原普通/Epic两个底框、UIBattleEntry；没有把地图全部未触资产重复铺入清单。合计106项既有GUID逐项保持，新正式资源仅RawHead138，meta随原生导入生成，未手写。

|关键正式资产|GUID|final03 SHA256|
|---|---|---|
|UIInn.prefab|9b7528150acee9f4d93f37830e94f51d|64ca3e65b54c42e9fda95182e75d82b2c399401bdb071eeebae96de50b4760ac|
|UIBattleEntry.prefab|5b233a1270a2bc64e9573a19c93355d8|482bafe0f823c7f23be02dae0821483e3f0bf07f12705c18e1d0364d76a042bc|
|RawHead138.png|ea795f413a62b5940bda195ee2441ded|20e8fe4241197c7e53ed57ff46b3df3d0b88c9275bc2ebb05006e2d048abfe3d|

RawHead138沿原`CharacterIcon/HeroHead/hero_head_20038.png`（packed113×128，源SHA `d91b4c9c7faffa7ead71b23ccacdd192c90ed387836efd2d824fd5793fd50133`），按原offset(60,43)恢复226×226留白；复用既有padding生成器与AssetDatabase。它与现160×160遮罩footer是不同原表示，未近似替换。原meta SHA、生成输入/正式输出一致、逐项GUID/文件/meta哈希及真实map引用都在索引中。

索引另有22份实际UI/VM/世界/地图/作者/目标Widget源码及5份制作输入哈希，全部逐项匹配final03 manifest；107项资产及其meta也全部匹配，零差异。源码/正式资产才是交付，旧DLL/PDB/RSP不作为正式内容。

## 交付行为与必要差异

旅店按原完整区域在既有响应式Room归一取样，保留原ShopHero root(.5,.89)转native(.5,.11)、Body原0.6缩放、倒计时条和Y顺序。该区域映射是适配现Room/mask的明确差异，非冒称原Top_Top关系等价。加载期只显示真实已加载本人图，解绑清理；Picture仅恢复原imageColor RGBA，原n30/n33棕色与浅色价格文字均保留，对象alpha沿原CanvasGroup/动画。

138仅补旅店必要消费者的显示能力：实际字典[125,129,133,138]，品质[1,1,1,2]；本人footer/raw/Epic底框来自已核原图。既有六槽/六标记与MaxHeroes6保持；四身份字典不是上限，未扩展完整探索或章节。原手动/自动经济、个人钱包及唯一行动力契约沿M交付。

## 已完成证据与限度

- A纯离线`final03-a-readonly01/checks.json`：119/119通过；同目录post-native-summary记录输入及输出SHA。
- M开发侧`final03-native-readonly01/checks.json`：127/127通过，包含官方只读prefab inspect、Stopped与Console0；这是开发侧原生结果。
- 完整UIBattleEntry前后均1507保存对象，仅排原六允许字段，其余全部字段/引用语义摘要一致；实际六个backings逐槽指原Frame，四身份/品质和六标记正确。没有靠Editor JSON的instanceID0签引用保全。
- UIInn原三层Spine不变；实际heroArea/pivot/Body/bar/mask和原色正确，64/64页面Metadata无issues。M官方inspect的Inn161节点/477组件/131引用、Map392节点/1191组件/321引用均valid、缺失脚本/引用0。

map作者首轮保护异常保留原始失败：EditorJsonUtility实际含MonoBehaviour包装，旧剔字段层级错误。M仅取实际层后仍剔同六字段，无Import推测修复或放宽；保存后全1507对象比较另证保全。详见[保存后核对](FINAL03-NATIVE-CHECK-RESULT.md)及[原始异常复核](MAP-IDENTITY-PRESERVATION-REVIEW.md)。全部原始证据路径/SHA已进入本次索引。

真实服务/等待/本人金币不足、完整重启、动态加载/遮挡/价格可读性和代表视口安全区仍由R/R2在本候选复验；上述数字不能代签动态或完整系统通过。后续重复内容通过原配置接口承载，不自动开始探索或批量章节。
