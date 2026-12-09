# Home 职责迁移交付

基线 `331c4d73`；用户指定一个实现子Agent完整迁移，主会话仅最终独立审查。未提交Git、推送、使用computer use或启动其他系统。原先统计/评审文档保持原样，最终结果以本文件和FINAL-CANDIDATE为准。

## 最终归属

|归属|已交付|
|---|---|
|Hero|HeroEntity/HeroCollectionEntity：身份、属性、个人钱包、恢复投影；治疗与招募授予剥离|
|Building|BuildingEntity、通用BuildingService；升级资格/扣料规则|
|Hospital|HospitalEntity承接逐英雄治疗请求/开始/完成、药物制作规则|
|Recruit|RecruitEntity.Rewards承接首次招募、激活英雄/已有碎片、相同receipt；居民资格判断归业务|
|Task|VillageTaskObservations承接配置任务观察和既有首招领取适配|
|Opening|开场规则/Widget/VM/对白/剧情/资源及prefab；保留原Home协调，不造OpeningSystem|
|Tax|独立TaxSystem/Entity/Save、原收入/报告UI及VM/资源；FunctionSystem10012，整会话消费者|
|全局Common|ViewportSafeArea、OperationArrowRenderer：去Home耦合的展示工具|
|Home|真实主世界、导航/角色/场景/相机、入口编排、唯一村庄Snapshot/Commit/Restore、通用HomeRewardView|

Home手写C#由58份变40份。UIHomeHospitalEntry/VM更正为UIHomeBuildingEntries/VM；TownActorBinding改HomeActorBinding。现有职责符合者保留，未按名字机械搬空Home，也未把业务规则扔Common。原生移动160条文件/目录相关记录，保留83个旧GUID；完整映射见FINAL-FILE-MAPPING，旧清单是统计阶段事实。

## 真实回归和证据

原始证据在 `client/Library/GameCLI/HomeStructure/runtime-review`，完整CLI为unity.jsonl；每个测试快照均与受保护用户原档分开。EVIDENCE-INDEX逐项列本地路径/hash，MEDIA-INDEX含原帧TSV、MP4、采样索引与精度边界。

|范围|实际验证和结果|
|---|---|
|装配/旧档|真实登录，Tax10012 active，5个移动主prefab缺失脚本0；旧format5 JSON与Capture往返相等，重复完成通知不变|
|税关页真实投递|未经编辑的合法旧自然检查点；4英雄实际走税点，页面未打开，余额0→70，实际提交收据；最终Console0|
|税领取与世界奖励|实际入口/ReceiveButton/CloseClick，70税余额归0、玩家金币+70、collection+1；关页后HomeRewardView队列/实例/释放正确；重复真实收据无效且整档不变|
|自然新档Opening|正常新档，视频跳过确认→实际输入取水→拍卖操作→10水→旅店扣5→医院扣5→清梁→救人→AwaitRecruit；未填库存或改seed|
|自然首次Recruit|真实Continue/RecruitClick/领取确认/对白，英雄125授予与ack、任务60004→60101|
|自然Hospital|真实建造、商店购买药草、CraftClick成药；本人500000→499950、药1→0、收入+50、健康20→100；默认初始金币是产品配置，不是测试注入|
|激活/重复规则|合法60753奖励前自然检查点，真实TaskClick授英雄138并同事务receipt、真实UIHeroReward关闭；重复claim整档不变；已有英雄转10碎片仅声明脱离快照夹具，live不变|
|Inn关联|2400实际导航/HotelClick打开Inn，BuildingService/移动Hero消费者、原生关页，Console0；复用已有完整旅店证据，不声称本轮重新实现旅店|
|P1 ShowMain修复|真实Tax页打开后，声明夹具启动表1006001；实际已安装runner到1006002且Leader手指可见，真实射线点击后到1006003且Upgrade手指可见，没有升级/修改任务|
|Tax关/重开/返回|真实打开后立即HomeMainRequested关闭、随后帧无迟到页、重开后原生关闭成功，显式关闭runner node0；Tax当前同步Config，不能冒称异步在途实测。正常Return→Login、全Runtime退出、最终停用|
|完整重启|Stop→Play独立真实检查点，deployment/passedStages/fightReceipts/lastFight/assemblies/receipts及英雄138相等，见p1-full-reentry-contract|

最终静态检查：candidate2-code passed/216份sources；candidate2-architecture passed/267份sources，命令各exit0，CHECK-SOURCE-AUDIT逐项raw SHA与当前文件相等。本机仅.NET10，通过DOTNET_ROLL_FORWARD=Major运行现有.NET8检查器，未安装或修改SDK。Unity原生编译完成、最终Stopped/unpaused/Console0；git diff --check退出0（仅已有换行提示）。静态检查不覆盖全部反射/动态回调/运行时导航/序列化过程，已以真实装配、原生资产、旧档、指针和状态快照补验。

实现过程曾发现临时MonoScript导入GetClass为空，ForceUpdate原生导入恢复；通用奖励转移后Opening SafeAreaLayout遗留一个null region，已原生删除该失效引用并重跑最终税/开场链；初次错误Console与工具早点击失败均保留，不以清Console当修复。主审P1指出ShowMain被Tax无条件取消guide，已区分用户关页与程序性交接，按上表复验。

## 用户原档与媒体

保护源为本轮最新`20261208-135749Z-user-protected`及mirror，native7/typed3双备份/hash。最终按正常Return→所有Runtime退出→typed与全部原生命名空间恢复→Save→Stop；7项逐值相等，canonical SHA256 `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`。无活动backup，USER-RESTORATION可复核。未用任何历史旅店/Battle备份覆盖新进度；恢复后未Play。

真实逻辑分辨率1080×1920及1080×2400；录屏按原采集器缩720×1280/720×1600，不冒称视频原生1080。按analyze-video先scan时间轴/索引，主审细查税领取。4段代表视频保留原始TSV；编码JPEG时基量化约0.04秒，TSV为精确时间依据。激活片初版B帧重排使容器duration短报22.84秒，禁B帧修正版25.60秒/383帧与TSV25.547秒跨度一致；新索引/scan以corrected片为准，不重录或扰动原档。

FINAL-CANDIDATE冻结正式当前文件、旧路径删除、源码/config/asset及规范索引；DLL/PDB/RSP仅Library临时检查产物，不是交付。尚由主会话进行最终独立签署，实施子Agent不自签独立验收。Unity独占交回主会话；本系统迁移至此，不开始下一目录。
