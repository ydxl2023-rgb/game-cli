# MW-059 独立验收报告

2026-12-04，R。候选01 SHA256 `fafb424adfab2ba8a251bf7007e2f0bdd99887b8239fa3f81786ddb04db91ebc`，5587个冻结文件。**MW-059的R01–R06为6/6 passed，0 failed、0 incomplete。** 062尚未验收，063仍不得正式实施；这不是整批33/33通过。

验收使用当前候选实际Unity运行、正式UI射线、存档及结果观测；未修改产品代码。已独立核对原方法、目标规则及框架重载，见S1-REVIEW.md。后续三候选和重复转换是用户批准的本地规则，未称恢复原服务端算法。

|用例|结果|当前证据结论|
|---|---|---|
|R01|passed|Unmodified retained natural60321 save, actual Horn pointer after declared position-only staging; two normal UI requests yield127 then143, whistle3→1/count1→3, unique receipts, natural reveal and true result clicks. Also current candidate first-call139 then normal duplicate139 verified from retained unpaid60219.|
|R02|passed|Declared seed8+one-whistle fixture actually read back before operations. Real draw spends1→0/count1→2, duplicate139 gives10 pieces; acknowledged zero-stock Draw and a new token reject without ledger or PRNG mutation. Fixture changes inventory/PRNG only, not ownership/progress.|
|R03|passed|Same accepted token and new token while pending reject; acknowledged old token never charges. A new real Draw accepts a fresh token; stale old acknowledgement cannot clear the newer pending result. Boundary token injection is marked separately from pointer evidence.|
|R04|passed|Unpaid real Close leaves transaction ledger unchanged and restores input. Committed duplicate result survives full Stop/Play with exact same pending token/result/PRNG/items. Unacknowledged result Return→Login→Home retains exact ledger; result acknowledgement clears presentation only. Legacy pending139 with no token also acknowledges without another cost.|
|R05|passed|Source candidates143/127/139, approved equal local weights and TranslateChip=10 are explicit local rules. Seed4 live draw creates unique127, seed8 live draw adds31139×10 while retaining one139; continuous real requests also produced143. Portrait/trade/piece icon and visible+10 match actual result; no duplicated hero instance.|
|R06|passed|Actual free129/133 via TaskClick/dialogue from serialization of retained observed60113 state; normal count stays0, call receipts empty and whistles unchanged, full restart preserves. Existing old count1, ownership, balances and reward receipts survive migration/restart; original guaranteed first139 rechecked, normal next call increments separately.|

## UI与资源

已看当前实际127/143/重复139结果画面，身份、职业、碎片图标与数值对应；原三候选、Calling及结果结构沿用。1920/2400 full/safe代表实跑与真实关页重开、2160/2340几何通过。动态原Calling记录27次状态变化、约12.11秒自然结束；关闭后stage/light/owner/particles/rawImages均空，HUD与输入恢复。原始画面、几何、射线和业务状态分开保留。详见UI-REVIEW-059.md。

新增3个碎片图标源PNG→目标PNG→GUID逐项一致，原包/FGUI itemID/manifest映射在RESOURCE-MAP-recruit；此前21项已安装复用资源源hash与目标全部一致。没有同名对象替换、AI图或整屏覆盖。已安装原始对象复用，未宣称本次重下载或重算全部原包CRC。详见RESOURCE-REVIEW-059.md。

## 测试输入与失败记录

R01使用未改动的MW026独立自然60321检查点，库存3哨子，实际做两次招募。原Horn在该玩家视角投影到屏外；专项测试用现有PlaceAtResident60004只调整测试玩家位置，再由真实射线点原入口，未改任务/库存/归属。它不替代最终I01实际走到入口。

数值边界明确从该档复制，仅将哨子设1或2、PRNG置指定种子，实际进入后断言输入已加载。免费英雄以历史真实auto-claimed-60112观测保存的save/tasks序列化恢复，Enum按当前声明映射，值未编造；这不是新档自然重跑。

两次早期验收脚本问题均保留原始：Return后实体缓存导致换档未生效；完整Stop/Play后未再次调用既有SetResolution导致Editor运行背景值重置而不走帧。仅改外部验收脚本，后续每次换档重载并断言输入、每次Play复用已有环境预检。它们不列产品缺陷，不把其失败改写通过。

补测旧pending/动态那轮出现4条无堆栈原生“Release of invalid GC handle…previous domain”错误，原始console.json保留。不能据此认定具体产品方法或外部观察器根因。相同冻结候选在不加载外部观察程序集的新Play重新执行旧pending确认、真实新抽/自然动画、未确认Return重开与关页，进入前、运行后、Stop后Console均0；该干净轮作为当前Console门槛证据。最终I06仍须在最终候选核对。

## 终检与交还

每轮finally恢复当前用户原档，最终S0 SHA256 `4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`一致；5587冻结文件changed=[]，Editor两Play旗false，最终Console0。共享Unity已明确归还M。原始CLI/输入/前后状态/截图/哈希在Library，逐项索引见SUMMARY-059.json。

本结论仅允许M按059完整定义收口；062独立通过之前，063依赖门槛仍未满足。不执行058或027/028/029整章，不宣称101002已实战通过、多人编队已通过或父章节自然验收完成。
