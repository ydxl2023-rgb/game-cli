# 剩余命名整理交付

基线`a23204ff`。唯一实现子Agent完成，主会话最终独立审查；未提交/推送Git，不使用computer use，不开始其他系统。

## 已完成

- 医院UIHomeHospital/VMHomeHospital→UIHospital/VMHospital，预制同名保留GUID；5个ReqHomeHospital请求统一ReqHospital，Repair请求从Home入口主文件归医院主UI。
- BuildingService基线已正确，本轮无共享数据类型需要重复改名；Config.HomeHospitalSetting和存档字段未改。
- Explore六份、HomeVillage三份partial按主类名.职责.cs整体改名；全部27份含VM核对合规，HomeSystem.Settlement保持。
- 原Common/HomeFacilityEvents实际14声明：会话3/设施2/导航3/集结3/医院3，分别归HomeSessionEvents/HomeFacilityEvents/HomeNavigationEvents、Battle/BattleGatheringEvents、Hospital/HospitalWorldEvents；跨系统事件类型/载荷/时序保持。
- 空Scripts/Systems/Town唯一旧作者迁移命令已退役、原文归档，当前路径和GUID无有效引用后原生删除；Data/Scenes/Town保留。

INVENTORY/MAPPING记录原计数与对应，NATIVE-MOVES保留12项旧新路径/GUID，SOURCE-EQUIVALENCE证明266份原Scripts正文按批准更名/请求搬移等价、14事件声明等价、12GUID一致。当前作者/工具36项适配，历史冻结材料恢复保留；见MECHANISMS与TOOL-EDITS/HISTORY-RESTORATION。

## 窄运行与检查

输入为前轮真实合法检查点`HomeStructure/runtime-review/final-full-restart-input.json`原文，来源/hash单列input-origin；药草/金币/seed/任务未补值。1080×1920真实医院场景指针→原导航→UIHospital打开，CraftClick使药草52→51、药0→1、crafts1→2；真实关闭/重开/再关，Metadata实际VMHospital、24字段/目标与classGuid前后一致。1080×2400真实Inn入口开关，复核共享BuildingService与Hero消费方加载。

真实Map→Stage→Gather→队伍实际集结Ready→GatherBack取消，FightRuntime退出；观察到BattleGatheringStarted/SceneAvailable/Ready各1，实际runtime/view共享场景绑定成立。HomeFacilityPresentationChanged18、HomeResidentNavigationFinished2、HospitalNavigationRequested2、HomeFacilityOpened1；正常Return→HomeSessionClosing1与所有Runtime退出。未以人工成功通知冒充消费者，未为改名重跑长开场/首招/付费全链；正式方法等价复用上一轮完整有效业务证据。

最终`final2-code`passed（220 sources）、`final-architecture`passed（271 sources），真实命令exit0，CHECK-SOURCE-AUDIT逐项raw SHA当前全等；Unity原生编译完成、Console error0、Stopped/unpaused。`git diff --check`exit0，仅一份当前作者脚本既有EOL提示。检查器首次并行自身build占用失败，已串行新文件重跑，不误读旧passed；本机.NET10以DOTNET_ROLL_FORWARD=Major运行现有.NET8检查器。静态检查外的反射、Metadata、导航、事件消费者和清理已窄实跑，不能把此轮称为重新验收所有玩法。

两段短视频由同步真实原始帧选取连续末16/18秒，先analyze-video scan，再看时间轴聚合图/索引，与制作/重开和集结取消快照互证；完整原帧及TSV保留。逻辑1080×1920/2400由既有采集器输出720×1280/1600；JPEG时间基量化约0.04秒，原TSV为准确时间依据，未加速。Inn早段完整帧仍在原记录，本次短片主要覆盖集结。

## 原档与交审

本轮最新用户原档在`20261209-020406Z-user-protected`及mirror重新双备份（native7/typed3），不是复用前轮保护。结束正常Return→Runtime清空→typed和完整namespace逐值恢复→Save→Stop；7项全等、无活动backup，canonical SHA256 `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`。USER-RESTORATION保存核对结果；恢复后未Play。

最终候选见FINAL-CANDIDATE，原始CLI/编译/运行/媒体见EVIDENCE-INDEX与MEDIA-INDEX。所有DLL/PDB/RSP只在Library或被忽略；本轮工具不是产品运行代码。早期工具尝试的Play限制/导入响应取消/未安装观察模块/错误居民ID等原始CLI失败保留，均无产品修改或经济注入；成功链与Console0另有证据。Unity独占归还主会话，最终独立签署由主会话负责。
