# MW-059 缺陷与环境/工具记录

候选01，独立验收R。最终R01–R06通过；当前未发现待修产品缺陷。本文件保留真实失败，未将失败轮的Console或输入有效性改写为通过。

|记录|候选/用例|事实与证据|处置|
|---|---|---|---|
|H059-01，测试视角前置|R01真实Horn入口|自然60321检查点中玩家在别处，Horn投影x1796超出1080，射线hits空，未发生扣费。`20261204-110755-s2-two-calls`及`110921-059-entry-diagnostic`|原世界入口需要到达其视角。S2用现有仅位置夹具定位再真实射线，明确不代替最终自然导航|
|H059-02，验收换档缓存|边界脚本首轮|Return保留实体缓存，RestoreUser仅写Prefs；写入1哨子但实际仍3，不能按预期1判业务。`20261204-111553-059-boundaries`|只修外部脚本：换档后完整Stop/Play并先断言真实库存/种子已加载；后续有效轮`112129`通过|
|H059-03，验收重启环境|边界脚本第二轮|R的full_restart未再次执行既有SetResolution，完整Play重置runInBackground，桥接仍工作但页面/采集不走帧；Console0。`20261204-111818-059-boundaries`|只修外部脚本，每次Play复用Session原有viewport/背景设置；没有改产品或影片，后续通过|
|ENV059-04，原生域消息|旧pending/动态补测|`20261204-113139-059-legacy-pending-dynamic/console.json`有4条无堆栈“Release of invalid GC handle…previous domain…skipped”。业务、27帧态变与清理观测均正确，但该轮不能作Console通过证据|日志保留；不认定具体产品或外部观察器根因。同冻结候选在无外部观察程序集的新Play复做旧pending、真实抽取、自然动画、Return重开/关页；`114011-059-clean-domain-recheck`新Play、运行后、Stop后均Console0，采用该干净轮。最终I06仍须实查|
|H059-05，Console清理调用时机|干净域复查准备|首次尝试在Edit Mode调用ClearConsole被CLI明确拒绝，未进入业务/未修改数据。`20261204-113844-059-clean-domain-recheck`|移到Play后；保存新Play前后原始Console（本次本来已0），不借清日志隐藏错误|

各目录均位于 `client/Library/GameCLI/MultiPartyBattle/acceptance/`。所有轮次finally恢复用户档并保留原始CLI。R未修任何产品源码、配置、prefab或资产；产品缺陷如后续发现仍交M派回开发。
