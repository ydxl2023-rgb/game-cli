# 本批缺陷与修复状态

|编号|发现及真实影响|修复/复验状态|
|---|---|---|
|A01|M原生安装dry-run阻断50003：A首轮14模型从旧50001模板复制，Boss技能ID/CD/系数/三击等字段不完整。旧72离线胜利检查未覆盖技能实际发生，不能证明技能|完整v3模板入02。78/78仅开发检查；R03两关实际完整战斗、原配置及v3公式/技能审计独立通过，05按精确差异保留；制作缺陷关闭，旧72不改为成功证据|
|A02|R提前读实际UI：配置有101003/4，但UIBattleEntry只绑定两关，不能真实点击新关|02沿原VList/SyncScrollRect补配置行；R03真实点击101003/4入口并完成两关，05两参数再真实进入、标题/模型/当前stage身份正确；新关入口缺陷关闭|
|D01|R真实60432奖励：30铜锭/15碎片已正确到账，76001缺HomeBuildingItem与reward映射，PlayRewardQueue索引异常，残留inactive RewardIcon；原Play即时Console保留|候选02沿原76001条目及RefreshRewardItems补齐，启用章节奖励预检通过。R在20261206-101430-party-natural-prefix真实领奖、自然清理后原Play Console0及完整重启通过；视频scan/奖励区间inspect确认正确纹理和自然消失|
|D02|R提前静态发现章3最后一项可先领，配置对话直接GetTask60432将访问未派发任务|M改查实际已派发Active集合，候选02与early-d-01同机制；R自然前缀独立通过，不临时派发未来任务|
|A03|新增行Title与原页Title重名，正式生成器无法唯一绑定page.title|沿旧Metadata保原页Title身份，行改StageTitle，row/page正式Metadata全量生成通过；R原生类型/GlobalObjectId/引用核对及真实两关列表操作通过，生成歧义关闭。桌面Inspector目视限制另列，不用引用检查替代|
|B01|品质牌准备脚本按同名rglob误取96方框|读原Hero controller，Epic2改card_3_0的236×112原牌；Excel/导表/索引已修，错误图未导正式工程。R127/138实际获得页及源图对照/审片通过，素材准备缺陷关闭|
|B02|制作工具硬拼FirstBattle旧英雄骨骼路径，Preview阻断127|改读正式RecruitHero.Model/SkeletonPath复用Town原GUID；原生Preview及R实际127新页/138新页模型通过，无重复目录，制作路径缺陷关闭|
|B03|Call页骨骼同名pivots导致全树ToDictionary重复键，尚未生成新prefab即中止|仅对Preview已证唯一的两个碎片控件精确Single取节点，原生获得页/Metadata生成通过；R127新→138重复页切换/重启/确认与队列清理通过，制作缺陷关闭|
|B04|人工规范复核发现ReqHeroRewardClose声明位于子页面，未按共享规范集中到系统主UI源文件；新请求名称也应含所属Recruit及动宾动作|已在03统一ReqRecruitCloseHeroReward并移主UI，声明/Send/Subscribe/参数同类型更名、payload/handler不变，旧位置patch被取代。R在20261206-111954-party-reward-adaptation的2400安全区真实新Close路由及重启通过，04资源/Recruit源码精确不变，继续有效；规范缺陷关闭|
|B05|R审片及原图确认138获得页1080×1920稳定状态，左边缘技能行额外露出被裁掉的紫色第四个半技能图标；首段0.6–1.0秒及重启0.2–0.55秒均可见，不是加载瞬态|原失败与事务/重启功能通过分别保留。原图20261206-102555-party-activation-ui/activation138-actual-model-and-initial-star-skills.png，SHA256 4a86c3a73837c082fef04d3ffd2a67446a64cbb6a80a99da9bb7ac8fc2a27a6c。03原生仅修图标1/2锚点，GUID/Metadata原字节不变。R完成六组几何/2400安全区Close/重启，并实际读03适配scan图索引及0–3.5秒inspect、04第二参数127新页/138重复页及重启关闭scan，确认1920/2400中央3图标/左缘无残图；视觉复验关闭，04/05资源精确不变|
|A04|自然6英雄真实101003完整负局结算后，BattleEntrySystem.OnFinished:341直接GetTask尚未派发的60543，TaskCollectionEntity:108抛KeyNotFoundException，阻断已持久化后的总结果页|原失败run20261206-103947-party-natural-fixed-battle、Console1及负局typed SHA256 22dfe63ec0e809a67504c47cc317887695a99a2c638d2f6d38af6c08e3c7cc75保留。修复已入03；R沿原字节真实FastClick成2/2/2，20261206-110334及111052分别101003/101004三路全胜，原首奖/总结果/回城/完整重启Console0，两轮7值恢复/候选零漂移；无未来任务派发，A04独立复验关闭|
|A05|R提出并由M/A核实：提前集结/通关后，同Play后续任务首次派发只触发TaskChanged，而BattleEntry只重报部署，已存passedStages/assemblies仅HomeReady重放；03真实章界手领60543当下0、重启才完成，证实遗漏|04仅BattleEntrySystem共用已有ReportProgress，无新状态/派发/假进度。R在20261206-114628及115139分别手领60435/60644实际触发新章派发，60543/60756当下Completed/progress1，重复TaskChanged两次aggregate/tasks精确不变，原奖励自然清理Console0/完整重启/候选零漂移/恢复7值；独立复验关闭，章界fixture不代自然章|
|A06|R审片确认实际101003/101004三路房间右上角始终1.山脚，入口/总结果名正确；原UIGroupBattleCom按battleCfg.BattleName，目标UIFight.ShowLane却固定TEXT_FIGHT_STAGE|原失败图/录像保留。05只传冻结report.stageId查原NameTextID，22个相关方法字节不变，无配置/资源改。R124523两关三路实际Text/原图/速度保持通过，并scan读图索引，10100312–15.5秒与1010049.2–10.2秒inspect确认3.碎石坡/4.林间岔路；标题UI独立复验关闭，功能通关/首奖/旧报告据精确差异保留|

R只报告，不修改产品。一般缺陷先收齐可达项，M集中合入并冻结新候选后按影响复验。新规则待定或证据不足仍记incomplete，不靠删除判据收口。
